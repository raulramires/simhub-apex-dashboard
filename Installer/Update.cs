using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// Review mode is entered only by the user's explicit "Download and review" action.
// Re-evaluate the installed versions after SimHub exits, before any backups or writes.
internal static partial class Setup {
    static readonly string[] DashNames={"Apex DT8","Apex Waykron 7","Apex Rally DT8","Apex Rally Waykron 7",null,"Apex Oval DT8","Apex Oval Waykron 7"};
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
    static Dictionary<string,object> ParseDashboard(byte[] bytes){
        return Json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
    }
    static Version DashVersion(Dictionary<string,object> doc){
        var meta=(Dictionary<string,object>)doc["Metadata"];
        var v=Version.Parse((string)meta["DashboardVersion"]);
        return new Version(v.Major,v.Minor,Math.Max(v.Build,0),Math.Max(v.Revision,0));
    }
    static string Relative(string name){return Path.Combine("DashTemplates",name,name+".djson");}
    internal static void Preserve(Dictionary<string,object> next,Dictionary<string,object> current){
        if(current.ContainsKey("Id"))next["Id"]=current["Id"];
        if(!current.ContainsKey("SettingsBuilder")||!next.ContainsKey("SettingsBuilder"))return;
        var before=(Dictionary<string,object>)current["SettingsBuilder"];
        var after=(Dictionary<string,object>)next["SettingsBuilder"];
        foreach(Dictionary<string,object> item in (System.Collections.IEnumerable)after["Settings"]){
            foreach(Dictionary<string,object> old in (System.Collections.IEnumerable)before["Settings"]){
                if(!object.Equals(item["PropertyName"],old["PropertyName"]))continue;
                foreach(string field in new[]{"Id","DefaultValue","Value"}){
                    if(old.ContainsKey(field))item[field]=old[field];
                }
                break;
            }
        }
    }
    internal static void PrepareUpdate(string dir,Dictionary<string,byte[]> files){
        for(int i=0;i<DashNames.Length;i++){
            if(i==4)continue;
            string rel=Relative(DashNames[i]);
            if(!files.ContainsKey(rel))continue;
            var current=ParseDashboard(File.ReadAllBytes(Path.Combine(dir,rel)));
            var next=ParseDashboard(files[rel]);
            if(DashVersion(current)>=DashVersion(next))throw new IOException(DashNames[i]+" is already current or newer. Check again.");
            Preserve(next,current);
            var meta=(Dictionary<string,object>)next["Metadata"];
            Preserve(meta,(Dictionary<string,object>)current["Metadata"]);
            files[rel]=Encoding.UTF8.GetBytes(Json.Serialize(next));
            files[rel+".metadata"]=Encoding.UTF8.GetBytes(Json.Serialize(meta));
        }
        if(files.ContainsKey("ApexFuel.Plugin.dll")){
            var current=AssemblyName.GetAssemblyName(Path.Combine(dir,"ApexFuel.Plugin.dll")).Version;
            if(current>=Assembly.GetExecutingAssembly().GetName().Version)throw new IOException("The installed plugin is current or newer. Check again.");
        }
    }
    internal static bool Running(){
        var instances=System.Diagnostics.Process.GetProcessesByName("SimHubWPF");
        foreach(var p in instances)p.Dispose();
        return instances.Length>0;
    }
    static void Review(Form form,TextBox folder,Button browse,List<CheckBox> boxes,Label info,Button run,Label instructions,int mask){
        form.Text="Apex  |  Review updates";
        folder.ReadOnly=true;browse.Enabled=false;
        instructions.Text="Choose updates, then exit SimHub when ready.";
        for(int i=0;i<boxes.Count;i++){
            bool enabled=i<DashNames.Length&&(mask&(1<<i))!=0;
            boxes[i].Enabled=boxes[i].Checked=enabled;
        }
        info.Text="Setup backs up replaced files. Custom layout edits will be replaced. Your profile, fuel history and dashboard IDs are kept.";
        var wait=new Timer{Interval=1000};
        bool queued=false;
        Action apply=delegate{
            try{
                wait.Stop();queued=false;
                if(Running())throw new IOException("SimHub reopened. Please exit it and try again.");
                var backup=InstallCore(folder.Text,boxes[0].Checked,boxes[1].Checked,boxes[2].Checked,boxes[3].Checked,boxes[4].Checked,boxes[5].Checked,boxes[6].Checked,true);
                MessageBox.Show(form,"Update complete. You can start SimHub.\n\nBackup folder\n"+backup,"Apex Dashboard");
                form.Close();
            }catch(Exception ex){
                MessageBox.Show(form,ex.Message,"Update stopped",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                form.Close();
            }
        };
        wait.Tick+=delegate{if(queued&&!Running())apply();};
        form.FormClosed+=delegate{wait.Dispose();};
        run.Text="Install selected";
        run.Click+=delegate{
            if(queued){form.Close();return;}
            var names=new List<string>();bool dash=false;
            for(int i=0;i<DashNames.Length;i++)if(boxes[i].Checked){names.Add(i==4?"Apex Dashboard plugin":DashNames[i]);if(i!=4)dash=true;}
            if(names.Count==0){MessageBox.Show(form,"Select an update first.");return;}
            string question="Install these updates after SimHub exits?\n\n"+string.Join("\n",names);
            if(dash)question+="\n\nThis replaces any local dashboard edits. Setup makes a backup first.";
            if(MessageBox.Show(form,question,"Confirm Apex update",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(!Running()){apply();return;}
            foreach(var box in boxes)box.Enabled=false;
            queued=true;run.Text="Cancel update";
            instructions.Text="Waiting for SimHub to exit, including its tray icon.";
            info.Text="Close SimHub normally to install. Close this window or select Cancel update to leave all files unchanged.";
            wait.Start();
        };
    }
}
