using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Compression;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;

internal static partial class Setup {
    static Stream Resource(string name){
        var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(s==null)throw new IOException("Missing resource "+name);
        return s;
    }
    static byte[] Bytes(Stream s){
        using(s)using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}
    }
    static void AddDash(Dictionary<string,byte[]> files,string name,string id){
        using(var zip=new ZipArchive(Resource(id),ZipArchiveMode.Read)){
            foreach(var item in zip.Entries){
                if(item.FullName!=name+"/"+item.Name || !item.Name.StartsWith(name+".djson",StringComparison.Ordinal)
                   || item.Name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new InvalidDataException(item.FullName);
                files.Add(Path.Combine("DashTemplates",name,item.Name),Bytes(item.Open()));
            }
        }
    }
    internal static string Install(string dir,bool dt,bool way,bool rallyDt,bool rallyWay,bool plugin,bool ovalDt,bool ovalWay){
        return InstallCore(dir,dt,way,rallyDt,rallyWay,plugin,ovalDt,ovalWay,false,null);
    }
    internal static string InstallCore(string dir,bool dt,bool way,bool rallyDt,bool rallyWay,bool plugin,bool ovalDt,bool ovalWay,bool update,Action installFont){
        dir=Path.GetFullPath(dir);
        if(!File.Exists(Path.Combine(dir,"SimHubWPF.exe"))||!File.Exists(Path.Combine(dir,"SimHub.Plugins.dll")))
            throw new IOException("Select the SimHub folder containing SimHubWPF.exe.");
        if(!dt&&!way&&!rallyDt&&!rallyWay&&!plugin&&!ovalDt&&!ovalWay)throw new IOException("Choose a dashboard or Apex Dashboard.");
        var files=new Dictionary<string,byte[]>();
        if(dt)AddDash(files,"Apex DT8","DT8");
        if(rallyDt)AddDash(files,"Apex Rally DT8","RallyDT8");
        if(rallyWay)AddDash(files,"Apex Rally Waykron 7","RallyWaykron");
        if(ovalDt)AddDash(files,"Apex Oval DT8","OvalDT8");
        if(ovalWay)AddDash(files,"Apex Oval Waykron 7","OvalWaykron");
        if(way)AddDash(files,"Apex Waykron 7","Waykron");
        if(plugin)files.Add("ApexFuel.Plugin.dll",Bytes(Resource("Fuel")));
        if(update)PrepareUpdate(dir,files);
        foreach(var license in LicenseFiles)
            files.Add(Path.Combine("ApexLicenses",license),Bytes(Resource(license)));
        var backup=Path.Combine(dir,"ApexBackups",DateTime.Now.ToString(BackupFormat,CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
        var changes=new Stack<string>();
        foreach(string key in files.Keys){
            string path=Path.Combine(dir,key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(File.Exists(path)){
                string dest=Path.Combine(backup,key);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(path,dest);
            }
        }
        try{
            foreach(var kv in files){
                string path=Path.Combine(dir,kv.Key),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    File.WriteAllBytes(temp,kv.Value);
                    if(File.Exists(path)) File.Replace(temp,path,null);
                    else File.Move(temp,path);
                    changes.Push(kv.Key);
                }finally{if(File.Exists(temp))File.Delete(temp);}
            }
            // Font installation is the final step before backup retention and restart.
            if(installFont!=null)installFont();
        }catch(Exception e){
            var errors=new List<string>();
            foreach(var key in changes){
                string path=Path.Combine(dir,key),old=Path.Combine(backup,key);
                try{if(File.Exists(old))File.Copy(old,path,true);else File.Delete(path);}
                catch(Exception err){errors.Add(err.Message);}
            }
            throw new IOException(e.Message+"\n"+(errors.Count==0?"Changes rolled back.":"Check backup "+backup+"\n"+string.Join("\n",errors)));
        }
        // Only a completed update can retire earlier recovery copies.
        if(update && Directory.Exists(backup))TrimBackups(new DirectoryInfo(backup));
        return Directory.Exists(backup)?backup:"";
    }
    static readonly string[] LicenseFiles={"LICENSE","FLAG-LICENSE.txt","OFL.txt"};
    const int BackupLimit=3;
    const string BackupFormat="yyyyMMdd-HHmmss-fff";

    // Recognize existing Setup backups too. Leave custom files and links alone.
    static bool SetupBackup(DirectoryInfo folder,HashSet<string> allowed){
        DateTime timestamp;
        if(!Regex.IsMatch(folder.Name,@"^[0-9]{8}-[0-9]{6}-[0-9]{3}-[0-9a-f]{6}$") ||
            !DateTime.TryParseExact(folder.Name.Substring(0,19),BackupFormat,CultureInfo.InvariantCulture,
                DateTimeStyles.None,out timestamp))return false;
        var pending=new Stack<DirectoryInfo>();
        pending.Push(folder);
        bool found=false;
        while(pending.Count>0){
            var dir=pending.Pop();
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            foreach(var entry in dir.GetFileSystemInfos()){
                if((entry.Attributes&(FileAttributes.ReparsePoint|FileAttributes.ReadOnly))!=0)return false;
                string rel=entry.FullName.Substring(folder.FullName.Length+1);
                if(!allowed.Contains(entry is DirectoryInfo ? rel+Path.DirectorySeparatorChar : rel))return false;
                if(entry is DirectoryInfo)pending.Push((DirectoryInfo)entry);
                else found=true;
            }
        }
        return found;
    }

    static void TrimBackups(DirectoryInfo current){
        try{
            var root=current.Parent;
            if(root==null||(root.Attributes&FileAttributes.ReparsePoint)!=0)return;
            var allowed=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
                "ApexFuel.Plugin.dll","ApexLicenses"+Path.DirectorySeparatorChar,"DashTemplates"+Path.DirectorySeparatorChar};
            foreach(var license in LicenseFiles)
                allowed.Add(Path.Combine("ApexLicenses",license));
            foreach(string name in DashNames){
                if(name==null)continue;
                string file=Relative(name);
                allowed.Add(Path.GetDirectoryName(file)+Path.DirectorySeparatorChar);
                foreach(string suffix in new[]{"",".metadata",".ressources",".png",".00.png",".01.png"})
                    allowed.Add(file+suffix);
            }
            var folders=root.GetDirectories();
            Array.Sort(folders,(a,b)=>StringComparer.Ordinal.Compare(b.Name,a.Name));
            int kept=1; // Always protect this update, even after a clock change.
            foreach(var folder in folders){
                if(String.Equals(folder.Name,current.Name,StringComparison.OrdinalIgnoreCase))continue;
                try{
                    if(!SetupBackup(folder,allowed))continue;
                    if(kept<BackupLimit){kept++;continue;}
                    folder.Delete(true);
                }catch(IOException){/* Retry busy backups on the next successful update. */}
                 catch(UnauthorizedAccessException){/* Keep protected backups. */}
            }
        }catch(IOException){/* Cleanup must never turn a successful update into a failure. */}
         catch(UnauthorizedAccessException){}
    }

    [DllImport("gdi32.dll",CharSet=CharSet.Unicode)]
    static extern int AddFontResource(string path);
    const string FontValue="Apex Display Bold (TrueType)";
    const string FontKey=@"Software\Microsoft\Windows NT\CurrentVersion\Fonts";
    static string UserFonts(){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","Windows","Fonts");
    }
    // Avoid replacing a font file still held by a running Windows application.
    static string FontPath(string dir,byte[] bytes){
        using(var hash=System.Security.Cryptography.SHA256.Create()){
            string id=BitConverter.ToString(hash.ComputeHash(bytes),0,8).Replace("-","");
            return Path.Combine(dir,"ApexDisplay-Bold-"+id+".ttf");
        }
    }
    internal static void EnsureFont(string dir,Func<string> current,Action<string> register){
        byte[] bytes=Bytes(Resource("Font"));
        string file=FontPath(dir,bytes);
        bool exists=File.Exists(file)&&File.ReadAllBytes(file).SequenceEqual(bytes);
        if(exists&&String.Equals(current(),file,StringComparison.OrdinalIgnoreCase))return;
        if(!exists){
            Directory.CreateDirectory(dir);
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllBytes(tmp,bytes);
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        register(file);
    }
    static void FontInstall(){
        using(var key=Registry.CurrentUser.CreateSubKey(FontKey)){
            EnsureFont(UserFonts(),()=>key.GetValue(FontValue) as string,file=>{
                if(AddFontResource(file)==0)throw new IOException("Windows could not load Apex Display Bold.");
                key.SetValue(FontValue,file);
            });
        }
    }
    [STAThread] static void Main(string[] args){
        int mask=0;
        if(args.Length>0&&(args.Length!=2||args[0]!="--update"||!int.TryParse(args[1],out mask)||mask<=0||mask>127))return;
        Application.EnableVisualStyles();
        if(mask!=0){
            var home=Environment.GetEnvironmentVariable("SIMHUB_INSTALL_PATH");
            if(!string.IsNullOrEmpty(home))Application.Run(new UpdateForm(home,mask));
            return;
        }
        var f=new Form{Text="Apex  |  SimHub setup",ClientSize=new Size(560,554),StartPosition=FormStartPosition.CenterScreen,
            Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,
            BackColor=Color.FromArgb(17,25,33),ForeColor=Color.White};
        var header=new Label{Text="APEX   /   DASHBOARDS",Left=24,Top=18,Width=510,Height=42,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Color.FromArgb(205,255,56)};
        var instructions=new Label{Text="Close SimHub, then choose your SimHub installation folder.",Left=26,Top=66,Width=512,Height=26};
        var location=new TextBox{Left=26,Top=98,Width=398,Text=Environment.GetEnvironmentVariable("SIMHUB_INSTALL_PATH")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"SimHub")};
        var browse=new Button{Left=432,Top=96,Width=100,Height=30,Text="Browse…",FlatStyle=FlatStyle.Flat};
        browse.Click+=delegate{using(var b=new FolderBrowserDialog()){b.SelectedPath=location.Text;if(b.ShowDialog(f)==DialogResult.OK)location.Text=b.SelectedPath;}};
        var boxes=new List<CheckBox>();
        foreach(var text in new[]{"Apex DT8     1280 × 400","Apex Waykron 7     1024 × 600","Apex Rally DT8     1280 × 400","Apex Rally Waykron 7     1024 × 600","Apex Dashboard     Driver, themes, fuel, Rally and Oval","Apex Oval DT8     1280 × 400","Apex Oval Waykron 7     1024 × 600","Apex Display Bold     Install or verify for this Windows user"}){
            var box=new CheckBox{Left=28,Width=505,Top=148+new[]{0,1,2,3,6,4,5,7}[boxes.Count]*32,Text=text,Checked=true};
            boxes.Add(box);f.Controls.Add(box);
        }
        var info=new Label{Left=26,Top=420,Width=510,Height=62,Text="Existing Apex files are backed up before replacement.\nFuel history and device assignments are kept."};
        var run=new Button{Left=354,Top=486,Width=178,Height=42,Text="Install selected",BackColor=header.ForeColor,ForeColor=f.BackColor,FlatStyle=FlatStyle.Flat};
        run.Click+=delegate{
            try{
                if(Process.GetProcessesByName("SimHubWPF").Length>0)throw new IOException("Exit SimHub from its tray icon and try again.");
                string backup=InstallCore(location.Text.Trim().Trim('"'),boxes[0].Checked,boxes[1].Checked,boxes[2].Checked,boxes[3].Checked,boxes[4].Checked,boxes[5].Checked,boxes[6].Checked,false,boxes[7].Checked?(Action)FontInstall:null);
                string msg="Installation complete. Start SimHub."+(boxes[4].Checked?" Enable Apex Dashboard when prompted.":"")+(boxes[4].Checked?"\nOpen Apex Dashboard in the sidebar and save your profile.":"\nEdit your driver in Dash Studio.");
                if(backup!="")msg+="\n\nBackup folder\n"+backup;
                MessageBox.Show(f,msg,"Apex setup");f.Close();
            }catch(Exception e){MessageBox.Show(f,e.Message,"Apex setup",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        };
        f.Controls.AddRange(new Control[]{header,instructions,location,browse,info,run});
        Application.Run(f);
    }
}
