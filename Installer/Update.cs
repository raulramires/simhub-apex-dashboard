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
}
