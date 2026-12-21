using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("White Sofa Patch")]
[assembly: AssemblyProduct("White Sofa Patch")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace WhiteSofa {
    internal static class Discovery {
        public static string Find(){
            var roots=new List<string>();
            try{
                string p=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
                if(p!=null)roots.Add(p.Replace('/','\\'));
            }catch(System.Security.SecurityException){}
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
            foreach(string root in roots.ToArray())try{
                var f=new FileInfo(Patch.Local(Path.Combine(root,@"steamapps\libraryfolders.vdf")));
                if(!f.Exists || f.Length>1048576)continue;
                foreach(string s in File.ReadLines(f.FullName)){
                    var m=Regex.Match(s,"^\\s*\"path\"\\s*\"([^\"]+)\"");
                    if(m.Success)roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            foreach(string library in roots.Distinct(StringComparer.OrdinalIgnoreCase))try{
                string dir=Patch.Local(Path.Combine(library,@"steamapps\common\Hippocampal The White Sofa"));
                if(File.Exists(Patch.Local(Path.Combine(dir,@"Binaries\Win32\Hippocampal.exe"))))return dir;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            return "";
        }
    }
    internal sealed class Window : Form {
        readonly TextBox path=new TextBox();
        readonly ComboBox size=new ComboBox(),cap=new ComboBox();
        readonly CheckBox pad=new CheckBox();
        readonly Label state=new Label();
        readonly Button apply=new Button(),restore=new Button(),browse=new Button();
        readonly int[] widths={1280,1920,2560,3840};
        readonly Color ink=Color.FromArgb(222,233,241),muted=Color.FromArgb(175,193,207),accent=Color.FromArgb(117,229,197);
        bool busy;
        readonly float scale;
        int Units(int n) { return (int)Math.Round(n*scale); }
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [STAThread] static void Main(){
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Window());
        }
        void Place(Control control,int x,int y,int w,int h){
            control.SetBounds(Units(x),Units(y),Units(w),Units(h));
            Controls.Add(control);
        }
        Label TextAt(string text,int x,int y,int w,int h,float pt,Color color,bool bold=false){
            var l=new Label{Text=text,ForeColor=color,UseMnemonic=false,
                Font=new Font("Segoe UI",pt,bold?FontStyle.Bold:FontStyle.Regular)};
            Place(l,x,y,w,h);return l;
        }
        void StyleButton(Button b,string label,int x,int y,int width,bool primary=false){
            b.Text=label;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
            b.BackColor=primary?accent:Color.FromArgb(46,65,81);
            b.ForeColor=primary?Color.FromArgb(14,39,39):ink;
            b.Font=new Font("Segoe UI",10,FontStyle.Bold);Place(b,x,y,width,38);
        }
        internal Window(){
            AutoScaleMode=AutoScaleMode.None;
            using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
            Text="White Sofa Patch"; ClientSize=new Size(Units(582),Units(504));FormBorderStyle=FormBorderStyle.FixedSingle;
            AutoScroll=true;
            MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
            BackColor=Color.FromArgb(19,29,40);ForeColor=ink;Font=new Font("Segoe UI",10);
            TextAt("HIPPOCAMPAL   /   THE WHITE SOFA",26,19,526,22,9,accent,true);
            TextAt("PC compatibility patch",24,42,526,43,21,ink,true);
            TextAt("Close the game before applying or restoring settings.",27,89,537,26,10,muted);
            TextAt("Game folder",26,128,520,23,10,ink,true);
            path.ReadOnly=true;path.TabStop=false;path.AccessibleName="Game folder";path.BackColor=BackColor;path.ForeColor=ink;
            Place(path,29,157,412,32);StyleButton(browse,"Browse",451,151,102);
            browse.Click+=delegate{
                using(var dlg=new FolderBrowserDialog{Description="Select the Hippocampal folder containing Binaries and UDKGame.",ShowNewFolderButton=false})
                    if(dlg.ShowDialog(this)==DialogResult.OK){path.Text=dlg.SelectedPath;RefreshPath();}
            };
            TextAt("Fullscreen resolution",26,205,250,22,10,ink,true);
            TextAt("Frame limit",308,205,235,22,10,ink,true);
            size.DropDownStyle=cap.DropDownStyle=ComboBoxStyle.DropDownList;
            size.AccessibleName="Resolution";cap.AccessibleName="Frame limit";
            var screen=Screen.PrimaryScreen.Bounds;
            foreach(int width in widths)size.Items.Add(width+" \u00d7 "+width*9/16);
            size.SelectedIndex=Math.Max(0,Array.FindLastIndex(widths,w=>w<=screen.Width && w*9/16<=screen.Height));
            cap.Items.AddRange(new object[]{"120 FPS","62 FPS (original)"});cap.SelectedIndex=0;
            Place(size,29,232,241,32);Place(cap,310,232,243,32);
            pad.Text="Apply revised Xbox controller bindings";pad.Checked=true;
            Place(pad,29,274,525,28);
            TextAt("Atmospheric effects stay on. Small shadows fade sooner.\r\nMouse smoothing is off. Backups stay in the game folder.",26,312,540,52,10,muted);
            StyleButton(apply,"Apply patch",29,372,242,true);
            StyleButton(restore,"Restore originals",310,372,243);
            apply.Click+=delegate{Run(false);};restore.Click+=delegate{Run(true);};
            state.ForeColor=accent;state.UseMnemonic=false;Place(state,26,430,535,68);
            FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
            path.Text=Discovery.Find();RefreshPath();
        }
        void RefreshPath(){
            path.Select(path.Text.Length,0);
            path.ScrollToCaret();
            apply.Enabled=path.Text.Length>0;
            restore.Enabled=apply.Enabled && Directory.Exists(Path.Combine(path.Text,"WhiteSofaPatch.Backup"));
            state.Text=!apply.Enabled?"Browse to the installed game's main folder.":restore.Enabled?
                "A local backup exists. Restore returns all five files to their first saved state.":
                "Ready to check the installed game and create a local backup.";
        }
        async void Run(bool undo){
            if(busy)return;
            if(undo && MessageBox.Show(this,"Restore the original map and four INIs? This replaces settings changed after the first backup. Saves are untouched.","Restore original files",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
            int width=widths[size.SelectedIndex],fps=cap.SelectedIndex==0?120:62;
            bool controller=pad.Checked;string root=path.Text;
            busy=true;apply.Enabled=restore.Enabled=browse.Enabled=cap.Enabled=size.Enabled=pad.Enabled=false;
            state.Text="Checking files and verifying changes...";
            string result;
            try{
                await Task.Run(()=>new Patch(root).Run(undo,width,fps,controller));
                result=undo?"Original files restored. You can launch through Steam.":
                    "Patch verified. Launch normally from Steam. Leave the game's legacy resolution selector unchanged.";
            }catch(UnauthorizedAccessException){result="No write access. Use a writable Steam library and close the game.";}
            catch(InvalidDataException ex){result=ex.Message;}
            catch(IOException ex){result=ex.Message.Length<140 && !ex.Message.Contains(@"\")?ex.Message:"File operation failed. Close the game and check the folder and backup.";}
            catch(Exception){result="Could not finish. Check the selected folder and keep any backup.";}
            finally{busy=false;cap.Enabled=size.Enabled=pad.Enabled=browse.Enabled=true;RefreshPath();}
            state.Text=result;
        }
    }
}
