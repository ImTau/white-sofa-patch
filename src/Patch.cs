using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WhiteSofa {
    internal sealed class Patch {
        internal static readonly string[] Names={"DefaultEngine.ini","UDKEngine.ini","DefaultInput.ini","UDKInput.ini","cinematicas1.udk"};
        const string Storage="WhiteSofaPatch.Backup", NL="\r\n";
        static readonly Encoding Bytes=Encoding.GetEncoding(28591);
        readonly string root,backup;
        readonly string[] paths;
        public Patch(string folder) {
            root=Local(folder);
            paths=Names.Select(x=>Path.Combine(root,x.EndsWith(".ini")?@"UDKGame\Config":@"UDKGame\CookedPC\Hcpl",x)).ToArray();
            backup=Path.Combine(root,Storage);
        }
        internal static string Local(string path) {
            if(String.IsNullOrWhiteSpace(path) || !Regex.IsMatch(path,@"^[a-zA-Z]:\\") || path.IndexOf(':',2)>=0)
                throw new IOException("Choose a local game folder.");
            string full=Path.GetFullPath(path);
            if(new DriveInfo(Path.GetPathRoot(full)).DriveType!=DriveType.Fixed)
                throw new IOException("Use a local fixed disk.");
            for(string p=full;p!=null;p=Path.GetDirectoryName(p)) {
                try {
                    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
                        throw new IOException("Linked files or directories are unsupported.");
                } catch(FileNotFoundException) {} catch(DirectoryNotFoundException) {}
            }
            return full;
        }
        static byte[] Read(string file,int limit) {
            var f=new FileInfo(Local(file));
            if(!f.Exists || f.Length==0 || f.Length>limit)
                throw new InvalidDataException("Missing or unexpected file: "+f.Name);
            return File.ReadAllBytes(file);
        }
        static byte[] ReadGameFile(string f) {return Read(f,f.EndsWith(".ini")?2097152:21000000);}
        static void Idle() {
            if(Process.GetProcessesByName("Hippocampal").Length!=0)
                throw new IOException("Close Hippocampal first.");
        }
        internal string Inspect() {
            if(Intro.Hash(Read(Path.Combine(root,@"Binaries\Win32\Hippocampal.exe"),48000000))!=Intro.Game)
                throw new InvalidDataException("This game build is unsupported. No files were changed.");
            string h=Intro.Hash(ReadGameFile(paths[4]));
            if(h!=Intro.Stock && h!=Intro.Ready)
                throw new InvalidDataException("Unknown opening map. No files were changed.");
            return h;
        }
        public bool HasBackup {get{return Directory.Exists(Local(backup));}}
        static string Set(string body,string section,string key,string val,bool allowAdd){
            var lines=body.Split(new[]{NL},StringSplitOptions.None).ToList();
            var heads=lines.Select((s,i)=>new {s,i}).Where(t=>String.Equals(t.s.Trim(),"["+section+"]",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(heads.Length!=1)throw new InvalidDataException("Unexpected section "+section);
            int begin=heads[0].i+1,match=-1;
            for(int i=begin;i<lines.Count && !lines[i].TrimStart().StartsWith("[");i++){
                if(!Regex.IsMatch(lines[i],@"^\s*"+Regex.Escape(key)+@"\s*=",RegexOptions.IgnoreCase))continue;
                if(match>=0)throw new InvalidDataException("Duplicate setting "+key);
                match=i;
            }
            if(match>=0)lines[match]=key+"="+val;
            else if(allowAdd)lines.Insert(begin,key+"="+val);
            else throw new InvalidDataException("Missing setting "+key);
            return String.Join(NL,lines);
        }
        static string Pad(string body,bool defaults){
            var lines=body.Split(new[]{NL},StringSplitOptions.None).ToList();
            var pad=new Dictionary<string,string>{
                {"A","GBA_Jump"},{"B","GBA_Duck"},{"Start","GBA_ShowPauseMenu"},{"X","GBA_Use"},
                {"RightShoulder","GBA_Jump"},{"LeftShoulder","GBA_Duck"},
                {"LeftThumbstick","GBA_Jump"},{"RightThumbstick","GBA_Duck"}};
            var old=new Dictionary<string,string>{{"A","Jump"},{"B","ChangePosture"},{"X","Use"}};
            var seen=new HashSet<string>();
            int start=lines.FindIndex(x=>x.Trim()=="[Engine.PlayerInput]");
            if(start<0)throw new InvalidDataException("Unexpected player input file.");
            for(int i=start+1;i<lines.Count && !lines[i].TrimStart().StartsWith("[");i++){
                var m=Regex.Match(lines[i],"^([.+-]?)Bindings=\\(Name=\"XboxTypeS_(\\w+)\",Command=\"([^\"]*)\"\\)\\s*$");
                if(!m.Success)continue;
                string op=m.Groups[1].Value,key=m.Groups[2].Value,cmd=m.Groups[3].Value;
                if(!pad.ContainsKey(key))continue;
                string prefix=op+"Bindings=(Name=\"XboxTypeS_"+key+"\",Command=\"";
                if(op=="-"){
                    if(defaults && old.ContainsKey(key))lines[i]=prefix+old[key]+"\")";
                }else if(!defaults && old.ContainsKey(key) && cmd==old[key]){
                    lines.RemoveAt(i--);
                }else{
                    if(!seen.Add(key))throw new InvalidDataException("Ambiguous controller mapping. Clear the controller option to preserve bindings.");
                    lines[i]=prefix+pad[key]+"\")";
                }
            }
            if(seen.Count!=pad.Count)throw new InvalidDataException("Unknown controller layout. Clear the controller option to keep current bindings.");
            return String.Join(NL,lines);
        }
        internal static byte[] Config(string file,byte[] input,int width,int cap,bool controller){
            if(!new[]{1280,1920,2560,3840}.Contains(width) || (cap!=62 && cap!=120))
                throw new InvalidDataException("Unsupported display preset.");
            string s=Bytes.GetString(input);
            if(s.Contains("\0") || !s.Contains(NL) || Regex.IsMatch(s,@"(?<!\r)\n"))
                throw new InvalidDataException("Unexpected INI format.");
            bool defaults=file.StartsWith("Default");
            if(file.EndsWith("Input.ini")){
                s=Set(s,"Engine.PlayerInput","bEnableMouseSmoothing","false",defaults);
                if(controller)s=Pad(s,defaults);
            }else{
                foreach(var item in new Dictionary<string,string>{{"bSmoothFrameRate","TRUE"},{"MinSmoothedFrameRate","22"},{"MaxSmoothedFrameRate",cap.ToString()}})
                    s=Set(s,"Engine.Engine",item.Key,item.Value,defaults);
                foreach(var item in new Dictionary<string,string>{{"ResX",width.ToString()},{"ResY",(width*9/16).ToString()},
                    {"Fullscreen","True"},{"ScreenPercentage","100.000000"},{"MaxAnisotropy","16"},
                    {"UseVsync","False"},{"OneFrameThreadLag","True"},{"MinShadowResolution","160"},{"ShadowFadeResolution","256"}})
                    s=Set(s,"SystemSettings",item.Key,item.Value,defaults);
            }
            return Bytes.GetBytes(s);
        }
        static void WriteNew(string path,byte[] data){
            using(var s=new FileStream(Local(path),FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                s.Write(data,0,data.Length);
                s.Flush(true);
            }
        }
        static void DiscardStage(string path){
            // A cleanup error must never hide a successful swap from the rollback stack.
            try {File.Delete(path);}
            catch(IOException){} catch(UnauthorizedAccessException){}
        }
        static void Swap(string path,byte[] expected,byte[] value){
            string temp=Local(path)+"."+Guid.NewGuid().ToString("N")+".tmp";
            string prior=temp+".old";
            WriteNew(temp,value);
            try {
                // Indexers and other readers can briefly hold a newly installed file.
                // Check the old bytes again before every retry, including during rollback.
                for(int attempt=0;;attempt++){
                    try{
                        if(!ReadGameFile(path).SequenceEqual(expected))
                            throw new IOException("A file changed. Close the game and try again.");
                        File.Replace(temp,Local(path),prior);
                        DiscardStage(prior);
                        return;
                    }catch(IOException ex){
                        int error=ex.HResult & 0xffff;
                        if(File.Exists(prior)){
                            if(!File.Exists(path))File.Move(prior,Local(path));
                            throw;
                        }
                        if((error!=32 && error!=33 && error!=1175 && error!=1176) ||
                           attempt>=5 || !File.Exists(temp))throw;
                        System.Threading.Thread.Sleep(40<<attempt);
                    }
                }
            }
            finally {DiscardStage(temp);}
        }
        byte[][] Originals(){
            string[] digest=Encoding.ASCII.GetString(Read(Path.Combine(backup,"checksums"),512)).Split('\n');
            var bytes=Names.Select(n=>ReadGameFile(Path.Combine(backup,n))).ToArray();
            if(!digest.SequenceEqual(bytes.Select(Intro.Hash)) || digest[4]!=Intro.Stock)
                throw new InvalidDataException("Backup verification failed. Keep the backup and check your game files.");
            return bytes;
        }
        void Snapshot(byte[][] current){
            if(Intro.Hash(current[4])!=Intro.Stock)
                throw new IOException("Already patched without this tool's backup. Restore using the original tool first.");
            string stage=Local(backup+"."+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            for(int i=0;i<Names.Length;i++)WriteNew(Path.Combine(stage,Names[i]),current[i]);
            WriteNew(Path.Combine(stage,"checksums"),Encoding.ASCII.GetBytes(String.Join("\n",current.Select(Intro.Hash))));
            Directory.Move(stage,Local(backup));
        }
        public void Run(bool restore,int width,int cap,bool controller){
            Idle();
            string hash=Inspect();
            var before=paths.Select(ReadGameFile).ToArray();
            var after=new byte[Names.Length][];
            if(restore)after=Originals();
            else {
                for(int i=0;i<4;i++)after[i]=Config(Names[i],before[i],width,cap,controller);
                after[4]=hash==Intro.Stock?Intro.Build(before[4]):before[4];
                if(!HasBackup)Snapshot(before);
                Originals();
            }
            var changed=new Stack<int>();
            try {
                for(int i=0;i<paths.Length;i++){
                    if(before[i].SequenceEqual(after[i]))continue;
                    Idle();
                    Swap(paths[i],before[i],after[i]);changed.Push(i);
                    if(!ReadGameFile(paths[i]).SequenceEqual(after[i]))throw new IOException("Write verification failed.");
                }
            }catch{
                bool failed=false;
                foreach(int i in changed)try{
                    Swap(paths[i],after[i],before[i]);
                    if(!ReadGameFile(paths[i]).SequenceEqual(before[i]))failed=true;
                }catch{failed=true;}
                if(failed)throw new IOException("Rollback incomplete. Keep WhiteSofaPatch.Backup and use Restore.");
                throw;
            }
        }
    }
}
