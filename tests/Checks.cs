using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

namespace WhiteSofa {
    internal static class Checks {
        static void Verify(bool ok,string why){if(!ok)throw new Exception(why);}
        static void Rejected(Action run){
            try {run();}catch(InvalidDataException){return;}catch(IOException){return;}
            throw new Exception("Unexpected success");
        }
        [STAThread] public static int Main(string[] args) {
            if(args.Length==0 || args.Length>2){Console.WriteLine("Supply the unmodified game folder.");return 2;}
            string work=Path.Combine(Path.GetTempPath(),"WhiteSofaCheck-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try {
                string from=Patch.Local(args[0]);
                var files=Patch.Names.Select(n=>Path.Combine(n.EndsWith(".ini")?@"UDKGame\Config":@"UDKGame\CookedPC\Hcpl",n)).ToList();
                files.Add(@"Binaries\Win32\Hippocampal.exe");
                foreach(string f in files){
                    string dest=Path.Combine(work,f);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(Patch.Local(Path.Combine(from,f)),dest);
                    File.SetAttributes(dest,FileAttributes.Normal);
                }
                string[] paths=files.Select(n=>Path.Combine(work,n)).ToArray();
                Func<string[]> hashes=()=>paths.Select(n=>Intro.Hash(File.ReadAllBytes(n))).ToArray();
                var original=hashes();
                var p=new Patch(work);
                Verify(p.Inspect()==Intro.Stock,"A clean opening map is required.");
                Rejected(()=>Patch.Local(@"\\example.invalid\share"));
                Rejected(()=>Intro.Build(new byte[16]));
                Rejected(()=>Patch.Config("DefaultEngine.ini",Encoding.ASCII.GetBytes("[Engine.Engine]\r\n[Engine.Engine]\r\n"),3840,120,true));
                var sentinel=Path.Combine(work,@"Binaries\Win32\test.sav");
                File.WriteAllText(sentinel,"untouched");
                using(var file=new FileStream(paths[3],FileMode.Open,FileAccess.Read,FileShare.Read)){
                    Rejected(()=>p.Run(false,3840,120,true));
                }
                Verify(hashes().SequenceEqual(original),"Partial write rollback failed");
                p.Run(false,3840,120,true);
                Verify(p.HasBackup && p.Inspect()==Intro.Ready,"Install failed");
                var patched=hashes();
                p.Run(false,3840,120,true);
                Verify(patched.SequenceEqual(hashes()),"Reapply changed files");
                foreach(var path in paths.Take(2)){
                    string s=File.ReadAllText(path);
                    foreach(string key in new[]{"ResX=3840","ResY=2160","MaxSmoothedFrameRate=120","MinShadowResolution=160","ShadowFadeResolution=256","MaxAnisotropy=16"})
                        Verify(s.Contains(key),"Missing "+key);
                }
                foreach(var path in paths.Skip(2).Take(2)){
                    string s=File.ReadAllText(path);
                    Verify(s.Contains("bEnableMouseSmoothing=false") && s.Contains("XboxTypeS_Start\",Command=\"GBA_ShowPauseMenu"),"Input test failed");
                }
                string backup=Path.Combine(work,@"WhiteSofaPatch.Backup\DefaultInput.ini");
                byte[] safe=File.ReadAllBytes(backup);
                File.AppendAllText(backup,"changed");
                Rejected(()=>p.Run(true,3840,120,true));
                Verify(hashes().SequenceEqual(patched),"Modified backup must not be used");
                File.WriteAllBytes(backup,safe);
                p.Run(true,3840,120,true);
                Verify(original.SequenceEqual(hashes()),"Restore mismatch");
                p.Run(false,1920,62,false);
                Verify(File.ReadAllText(paths[1]).Contains("ResX=1920") && File.ReadAllText(paths[1]).Contains("MaxSmoothedFrameRate=62"),"Fallback preset failed");
                Verify(File.ReadAllText(paths[3]).Replace("bEnableMouseSmoothing=false","bEnableMouseSmoothing=true")==File.ReadAllText(Path.Combine(from,files[3])).Replace("bEnableMouseSmoothing=false","bEnableMouseSmoothing=true"),"Controller off changed bindings");
                p.Run(true,1920,62,false);
                Verify(original.SequenceEqual(hashes()) && File.ReadAllText(sentinel)=="untouched","Restore or save mismatch");
                File.AppendAllText(paths[4],"!");
                Rejected(()=>p.Run(false,3840,120,true));
                File.AppendAllText(paths[5],"!");
                Rejected(()=>p.Inspect());
                Console.WriteLine("PASS  Guard checks, rollback, map digest, settings, reapply, tamper refusal, restore, alternate preset, save preservation.");
                if(args.Length==2){
                    Window.SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    using(var ui=new Window()){
                        ui.StartPosition=FormStartPosition.Manual;
                        ui.Location=new Point(-25000,-25000);
                        ui.ShowInTaskbar=false;
                        ui.Show();
                        Application.DoEvents();
                        using(var bmp=new Bitmap(ui.Width,ui.Height)){
                            ui.DrawToBitmap(bmp,new Rectangle(0,0,ui.Width,ui.Height));
                            using(var stream=new FileStream(args[1],FileMode.CreateNew))bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
                        }
                        ui.Close();
                    }
                }
                return 0;
            } finally {
                foreach(var f in Directory.GetFiles(work,"*",SearchOption.AllDirectories))File.Delete(f);
                foreach(var dir in Directory.GetDirectories(work,"*",SearchOption.AllDirectories).OrderByDescending(x=>x.Length))Directory.Delete(dir);
                Directory.Delete(work);
            }
        }
    }
}
