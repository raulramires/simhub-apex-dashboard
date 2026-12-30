using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using SimHub.Plugins;

namespace Apex {
public sealed partial class ApexFuel {
 RaceResults results;
 void RegisterResults(PluginManager manager){
  results=new RaceResults(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PluginsData","Common","ApexLastRace.json"),k=>manager.GetPropertyValue(k));
  this.AttachDelegate(name:"LastRaceTrack",valueProvider:()=>results.Current.Track);
  this.AttachDelegate(name:"LastRaceFinish",valueProvider:()=>results.Current.Finish);
  this.AttachDelegate(name:"LastRaceLaps",valueProvider:()=>results.Current.LapsText);
  this.AttachDelegate(name:"LastRaceBest",valueProvider:()=>results.Current.BestText);
  this.AttachDelegate(name:"LastRaceIncidents",valueProvider:()=>results.Current.IncidentsText);
  this.AttachDelegate(name:"LastRaceStatus",valueProvider:()=>results.Status);
 }
}

internal sealed class RaceResult {
 public string Track="";
 public int Position, Laps, BestMs, Incidents=-1;
 public bool Dnf;
 [JsonIgnore] public string Finish="", LapsText="", BestText="", IncidentsText="";
 internal bool Prepare(){
  if(string.IsNullOrWhiteSpace(Track)||Position<0||Position>99||Laps<0||Laps>9999||
     (!Dnf&&(Position==0||Laps==0))||BestMs<0||BestMs>=6000000||Incidents< -1||Incidents>9999)return false;
  var inv=CultureInfo.InvariantCulture;
  Finish=Dnf?"DNF":"P"+Position.ToString(inv);
  LapsText=Laps.ToString(inv);
  BestText=BestMs==0?"--:--:---":string.Format(inv,"{0}:{1:00}.{2:000}",BestMs/60000,BestMs/1000%60,BestMs%1000);
  IncidentsText=Incidents<0?"—":Incidents.ToString(inv)+"x";
  return true;
 }
}

internal sealed class RaceResults {
 const string T="DataCorePlugin.GameRawData.Telemetry.",S="DataCorePlugin.GameRawData.SessionData.";
 readonly Func<string,object> get;
 readonly string file;
 readonly object gate=new object();
 RaceResult pending;
 bool writing,participated,finished,final,checkedOnce;
 Guid session;
 int index=-1,car=-1,checkedAt,lastState;
 string prefix,track,row;
 internal volatile RaceResult Current=new RaceResult();
 internal volatile string Status="Waiting for a race";
 internal RaceResults(string path,Func<string,object> read){
  file=path;get=read;
  try{
   if(!File.Exists(path))return;
   var saved=JsonConvert.DeserializeObject<RaceResult>(File.ReadAllText(path),new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None});
   if(saved==null||!saved.Prepare())throw new InvalidDataException();
   Current=saved;Status="Loaded";
  }catch{Status="Last result unavailable";}
 }
 double Num(string k){
  object v=get(k);double x;
  if(v==null)return double.NaN;
  if(v is bool)return (bool)v?1:0;
  if(v is string)return double.TryParse((string)v,NumberStyles.Float,CultureInfo.InvariantCulture,out x)?x:double.NaN;
  return Convert.ToDouble(v,CultureInfo.InvariantCulture);
 }
 int Int(string k,int fallback=-1){
  double v=Num(k);return v>=0&&v<=int.MaxValue?(int)v:fallback;
 }
 static string Two(int n){return n.ToString("00",CultureInfo.InvariantCulture);}
 // No per-frame standings reads. Look up the player's row only at the finish.
 internal void Tick(Guid id,int n,string name,int state,bool checkered,int clock){
  if(state<4||state>6)return;
  if(session==id&&index==n){
   if(final||state==4&&participated)return;
   if(checkedOnce&&lastState==state&&!(checkered&&!finished&&state==5)
      &&unchecked((uint)(clock-checkedAt))<(state==5?250u:500u))return;
  }
  checkedOnce=true;checkedAt=clock;lastState=state;
  if(n<0||n>98)return;
  if(id!=session||n!=index){
   session=id;index=n;car=-1;participated=finished=final=false;row=null;
   prefix=S+"SessionInfo.Sessions"+Two(n+1)+".";
  }
  if(!participated){
   if(state!=4||Int(T+"IsOnTrack")!=1)return;
   car=Int(T+"PlayerCarIdx");
   if(car<0||car>=64)return;
   track=(get(S+"WeekendInfo.TrackDisplayName") as string??"").Trim();
   if(track.Length==0)track=(name??"").Trim();
   if(track.Length==0)return;
   participated=true;
  }
  if(state==4)return;
  if(Int(T+"PlayerCarIdx")!=car)return;
  if(!finished&&Int(T+"IsOnTrack")==1){
   var flags=get(T+"SessionFlags");
   long bits;
   finished=flags!=null&&long.TryParse(flags.ToString(),out bits)?(bits&1)!=0:checkered;
  }
  bool scored=Int(prefix+"SessionNum")==n;
  bool official=scored&&Int(prefix+"ResultsOfficial")==1;
  if(!finished&&!official&&state!=6)return;
  if(scored&&(row==null||Int(row+"CarIdx")!=car)){
   row=null;
   for(int i=1;i<=64;i++){
    string p=prefix+"ResultsPositions"+Two(i)+".";
    int idx=Int(p+"CarIdx");
    if(idx<0)break;
    if(idx==car){row=p;break;}
   }
  }
  bool valid=scored&&row!=null;
  bool dnf=valid&&(official||state==6)&&Int(row+"ReasonOutId")>0;
  if(!finished&&!dnf)return;
  int laps=Int(T+"LapCompleted"),position=Int(T+"PlayerCarPosition");
  double best=Num(T+"LapBestLapTime");
  int incidents=Int(T+"PlayerCarMyIncidentCount");
  if(valid){
   int scoredLaps=Int(row+"LapsComplete");
   if(scoredLaps>=laps||official){
    if(scoredLaps>=0)laps=scoredLaps;
    int pos=Int(row+"Position");
    if(pos>0)position=pos;
    double time=Num(row+"FastestTime");if(time>0)best=time;
   }
   if(incidents<0)incidents=Int(row+"Incidents");
  }
  int ms=best>0&&best<6000?(int)Math.Round(best*1000,MidpointRounding.AwayFromZero):0;
  if(dnf&&position<0)position=0;
  var old=Current;
  if(old.Track!=track||old.Dnf!=dnf||old.Position!=position||old.Laps!=laps||old.BestMs!=ms||old.Incidents!=incidents){
   var next=new RaceResult{Track=track,Position=position,Laps=laps,BestMs=ms,Incidents=incidents,Dnf=dnf};
   if(!next.Prepare())return;
   Current=next;
   lock(gate){
    pending=next;
    if(!writing){writing=true;ThreadPool.QueueUserWorkItem(Write);}
   }
  }
  final=official&&valid;
 }
 void Write(object unused){
  while(true){
   RaceResult value;
   lock(gate){
    if(pending==null){writing=false;Monitor.PulseAll(gate);return;}
    value=pending;pending=null;
   }
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    string tmp=file+".tmp";
    File.WriteAllText(tmp,JsonConvert.SerializeObject(value,new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None}));
    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
    Status="Saved";
   }catch(Exception ex){Status="Save failed: "+ex.Message;}
  }
 }
 internal void Flush(){lock(gate){while(writing)Monitor.Wait(gate);}}
}
}
