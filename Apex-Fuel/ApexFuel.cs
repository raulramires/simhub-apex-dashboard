using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using GameReaderCommon;
using SimHub.Plugins;

namespace Apex {
[PluginDescription("Shared driver profile, rally telemetry, iRacing fuel strategy and last race results")]
[PluginName("Apex Dashboard")]
[PluginAuthor("Apex")]
public sealed partial class ApexFuel : IPlugin, IDataPlugin, IWPFSettingsV2 {
 public PluginManager PluginManager {get;set;}
 internal UpdateService updates;
 internal History db;
 internal readonly Window window=new Window();
 string game,car,track,layout,kind,key;
 Guid session;
 int number;
 bool active;
 volatile string sample="";
 public void Init(PluginManager manager){
  PluginManager=manager;
  RegisterSettings();
  RegisterRally(manager);
  RegisterResults(manager);
  updates=new UpdateService(manager,AppDomain.CurrentDomain.BaseDirectory);
  db=new History(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PluginsData","Common","ApexFuelHistory.json"));
  this.AttachDelegate(name:"Sample",valueProvider:()=>sample);
  this.AttachDelegate(name:"Status",valueProvider:()=>settings.Persistent?db.Status:"Session only");
 }
 public void End(PluginManager manager){if(updates!=null)updates.Dispose();if(db!=null)db.Flush();if(results!=null)results.Flush();}
 const string Telemetry="DataCorePlugin.GameRawData.Telemetry.";
 static double Read(PluginManager m,string prop){
  var value=m.GetPropertyValue(prop);
  if(value==null)return double.NaN;
  double v;
  if(value is string)return double.TryParse((string)value,NumberStyles.Float,CultureInfo.InvariantCulture,out v)?v:double.NaN;
  return Convert.ToDouble(value,CultureInfo.InvariantCulture);
 }
 static int RaceState(object value){
  string text=value as string;
  if(text==null)return value==null?0:Convert.ToInt32(value);
  int n;if(int.TryParse(text,out n))return n;
  if(text.EndsWith("Racing",StringComparison.OrdinalIgnoreCase))return 4;
  if(text.EndsWith("Checkered",StringComparison.OrdinalIgnoreCase))return 5;
  return text.EndsWith("CoolDown",StringComparison.OrdinalIgnoreCase)?6:0;
 }
 public void DataUpdate(PluginManager manager, ref GameData data){
  var d=data.NewData;
  if(data.GameName=="EAWRC23"||data.GameName=="CodemastersDirtRally2") UpdateRally(ref data);
  else if(rally.Active)rally.Reset();
  if(!data.GameRunning || d==null || data.GameReplay || d.Spectating || d.IsGameReplay ||
     !string.Equals(data.GameName,"IRacing",StringComparison.OrdinalIgnoreCase)){
   active=false;sample="";return;
  }

  string mode=d.SessionTypeName;
  bool race=d.SessionIsRace==true||string.Equals(mode,"race",StringComparison.OrdinalIgnoreCase);
  bool practice=d.SessionIsPractice==true||string.Equals(mode,"practice",StringComparison.OrdinalIgnoreCase);
  if(!(race||practice)||d.SessionIsQualifying==true||d.SessionIsWarmup==true||
     string.IsNullOrWhiteSpace(d.CarModel)||string.IsNullOrWhiteSpace(d.TrackName)){
   active=false;sample="";return;
  }
  double n=Read(manager,Telemetry+"SessionNum");
  int state=0;
  if(race){
   state=RaceState(manager.GetPropertyValue(Telemetry+"SessionState"));
   if(results!=null&&!data.GamePaused&&d.SessionIsTesting!=true&&n>=0&&n<99){
    try{results.Tick(data.SessionId,(int)n,d.TrackName,state,d.Flag_Checkered!=0,Environment.TickCount);}
    catch(Exception e){results.Status="Scoring unavailable: "+e.Message;}
   }
  }
  if(data.GamePaused || data.GameInMenu){window.Break();sample="";return;}
  double p=Read(manager,Telemetry+"LapDistPct"), time=Read(manager,Telemetry+"SessionTime");
  if(!(p>=0&&p<=1&&time>=0&&n>=0&&d.Fuel>=0&&d.Fuel<10000)){window.Break();sample="";return;}
  string config=string.IsNullOrWhiteSpace(d.TrackConfig)?(d.TrackNameWithConfig??d.TrackIdWithConfig??""):d.TrackConfig;
  var cfg=settings;
  if(!active||session!=data.SessionId||number!=(int)n||kind!=mode||car!=d.CarModel||track!=d.TrackName||layout!=config||game!=data.GameName||window.Rewind(time,d.CurrentLap)){
   game=data.GameName;session=data.SessionId;number=(int)n;kind=mode;car=d.CarModel;track=d.TrackName;layout=config;
   key=string.Join(" | ",game,car,track,layout);
   window.Start(cfg.Persistent?db.Get(key):new double[0],cfg.Laps,cfg.Persistent);active=true;
  }else if(window.Persistent!=cfg.Persistent){
   window.Start(cfg.Persistent?db.Get(key):new double[0],cfg.Laps,cfg.Persistent);
  }else if(window.Limit!=cfg.Laps){
   window.Resize(cfg.Laps);
  }
  bool blocked=d.LapInvalidated||d.IsInPitLane!=0||d.IsInPit!=0||d.Flag_FullCourseCaution!=0||d.Flag_OneLapToGreen!=0||d.Flag_Red!=0;
  if(race&&state!=4)blocked=true;
  if(window.Tick(time,d.CurrentLap,p,d.Fuel,blocked)&&cfg.Persistent)db.Save(key,window.Copy());
  sample=window.Output;
 }
}
internal sealed class Window {
 readonly double[] values=new double[10];
 internal int Limit=5;
 internal bool Persistent=true;
 int count,current,lap;
 double start,prev,fuel,time;
 bool skip;
 internal string Output="";
 internal void Break(){prev=-1;start=double.NaN;skip=true;}
 internal bool Rewind(double t,int l){return prev>=0&&(t<time-0.5||l<lap);}
 internal void Start(double[] saved,int limit=5,bool persistent=true){
  Break();Limit=limit;Persistent=persistent;count=Math.Min(saved.Length,Limit);current=0;
  Array.Copy(saved,saved.Length-count,values,0,count);Publish();
 }
 internal void Resize(int limit){
  Limit=limit;
  if(count>limit){Array.Copy(values,count-limit,values,0,limit);count=limit;current=Math.Min(current,count);}
  Publish();
 }
 internal double[] Copy(){double[] a=new double[count];Array.Copy(values,a,count);return a;}
 void Publish(){
  string label=Limit.ToString(CultureInfo.InvariantCulture)+"L AVG";
  if(count==0){Output="0|"+label;return;}
  double sum=0;for(int i=0;i<count;i++)sum+=values[i];
  Output=(sum/count).ToString("R",CultureInfo.InvariantCulture)+"|"+(current==0?"HIST AVG":current<count?"MIX AVG":label);
 }
 internal bool Tick(double t,int l,double p,double f,bool blocked){
  bool added=false;
  if(prev>=0 && (t-time>5 || l>lap+1 || t<time || l<lap))Break();
  bool line=prev>.85&&p<.15;
  if(prev>=0&&!line&&Math.Abs(p-prev)>.3)Break();
  if(prev>=0&&f>fuel+.01)blocked=true;
  if(l<1)blocked=true;
  if(line){
   double dist=1-prev+p;
   double level=dist>0?fuel+(f-fuel)*(1-prev)/dist:f;
   double used=start-level;
   if(!skip&&!blocked&&used>0){
    if(count==Limit){Array.Copy(values,1,values,0,Limit-1);count--;}
    values[count++]=used;current=Math.Min(Limit,current+1);Publish();added=true;
   }
   start=level;skip=blocked;
  }else if(prev<0&&p==0&&!blocked){start=f;skip=false;}
  if(blocked)skip=true;
  prev=p;fuel=f;time=t;lap=l;
  return added;
 }
}
internal sealed class History {
 readonly string path;
 readonly object gate=new object();
 Dictionary<string,double[]> rows;
 bool running,dirty,locked;
 internal volatile string Status="Ready";
 internal History(string file){
  path=file;
  if(!File.Exists(path)&&!File.Exists(path+".bak")){rows=new Dictionary<string,double[]>();return;}
  try{rows=Load(path);}catch{
   try{rows=Load(path+".bak");Status="Recovered backup";if(File.Exists(path))File.Move(path,path+".damaged-"+DateTime.UtcNow.Ticks);}
   catch{if(rows==null)rows=new Dictionary<string,double[]>();locked=true;Status="History unavailable - read only";}
  }
 }
 static Dictionary<string,double[]> Load(string file){
  var map=JsonSerializer.Create(new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None}).Deserialize<Dictionary<string,double[]>>(new JsonTextReader(new StringReader(File.ReadAllText(file))));
  if(map==null)throw new InvalidDataException();
  foreach(var a in map.Values){
   if(a==null||a.Length>10)throw new InvalidDataException();
   foreach(var v in a)if(!(v>0&&v<10000))throw new InvalidDataException();
  }
  return map;
 }
 internal double[] Get(string k){lock(gate){double[] a;return rows.TryGetValue(k,out a)?a:new double[0];}}
 internal void Save(string k,double[] a){
  lock(gate){rows[k]=a;if(locked)return;dirty=true;if(!running){running=true;ThreadPool.QueueUserWorkItem(Write);}}
 }
 void Write(object unused){
  while(true){
   Dictionary<string,double[]> snapshot;
   lock(gate){if(!dirty){running=false;Monitor.PulseAll(gate);return;}dirty=false;snapshot=new Dictionary<string,double[]>(rows);}
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    File.WriteAllText(path+".tmp",JsonConvert.SerializeObject(snapshot,new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None}));
    if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
    else {File.Move(path+".tmp",path);if(!File.Exists(path+".bak"))File.Copy(path,path+".bak");}
    Status="Saved";
   }catch(Exception ex){Status="Save failed: "+ex.Message;}
  }
 }
 internal void Flush(){lock(gate){while(running)Monitor.Wait(gate);}}
}
}
