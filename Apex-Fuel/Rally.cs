using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using GameReaderCommon;
using SimHub.Plugins;

namespace Apex {
internal sealed class RallyStyles {
 public string[] Layouts{get;set;}
 public string[] Names{get;set;}
 public string[][] Colors{get;set;}
 internal static readonly RallyStyles All=Read();
 static RallyStyles Read(){
  using(var reader=new System.IO.StreamReader(typeof(RallyStyles).Assembly.GetManifestResourceStream("RallyStyles")))
   return Newtonsoft.Json.JsonConvert.DeserializeObject<RallyStyles>(reader.ReadToEnd(),
    new Newtonsoft.Json.JsonSerializerSettings{TypeNameHandling=Newtonsoft.Json.TypeNameHandling.None});
 }
}
public sealed partial class ApexFuel {
 readonly RallyTiming rally=new RallyTiming();
 void RegisterRally(PluginManager manager){
  this.AttachDelegate(name:"RallyLayout",valueProvider:()=>settings.RallyLayout);
  this.AttachDelegate(name:"RallyPalette",valueProvider:()=>settings.RallyPalette);
  // Resolve the palette once at load. Each band reads an existing color string.
  var palettes=RallyStyles.All.Colors;
  for(int i=0;i<6;i++){
   int step=i;
   this.AttachDelegate(name:"RallyColor"+step,valueProvider:()=>palettes[settings.RallyPalette][step]);
  }
  this.AttachDelegate(name:"RallyShiftMode",valueProvider:()=>settings.RallyShift);
  this.AttachDelegate(name:"RallyStart",valueProvider:()=>settings.RallyStart?rally.Cue:"");
  this.AttachDelegate(name:"RallySplit",valueProvider:()=>settings.RallySplits?rally.Delta:"");
  manager.AddAction<ApexFuel>("RallyCountdown",(m,s)=>rally.Arm(),null,false);
 }
 void UpdateRally(ref GameData data){
  var d=data.NewData;
  if(!data.GameRunning||d==null||data.GameInMenu||d.Spectating){rally.Reset();return;}
  if(data.GamePaused){rally.Pause();return;}
  bool wrc=data.GameName=="EAWRC23";
  var raw=d.GetRawDataObject();
  double time=d.CurrentLapTime.TotalSeconds,meters=d.TrackPositionMeters,length=d.TrackLength,split=0;
  int route=0,vehicle=0;
  var container=raw as CodemastersReader.WRC23.WRC23TelemetryContainer;
  if(wrc && container!=null){
   var packet=container.SessionUpdate;
   time=packet.stage_current_time;meters=packet.stage_current_distance;
   length=packet.stage_length;route=(int)packet.route_id;vehicle=(int)packet.vehicle_id;
   split=packet.stage_previous_split_time;
  }else if(!wrc && raw is CodemastersReader.TelemetryPacket){
   var packet=(CodemastersReader.TelemetryPacket)raw;
   time=packet.LapTime;meters=packet.LapDistance;length=packet.TrackLength;
   vehicle=(int)Math.Round(packet.MaxRpm*10);
  }
  rally.Tick(wrc,data.GameReplay||d.IsGameReplay,d.TrackNameWithConfig,d.CarModel,route,vehicle,
             length,time,meters,split,Environment.TickCount,settings.RallyStart,settings.RallySplits);
 }
}

internal sealed class RallyTiming {
 // Only retain best splits in memory. Never mix replay results with live runs.
 readonly Dictionary<string,double> best=new Dictionary<string,double>();
 static readonly string[] counts={"5","4","3","2","1"};
 internal volatile string Cue="",Delta="";
 internal bool Active;
 volatile bool waiting;
 int armed,started;
 bool wrc,replay,counting;
 string track,car,key;
 int route,vehicle,next;
 double length,previous,distance,sector,until,goUntil;
 internal void Arm(){if(waiting)Interlocked.Exchange(ref armed,1);}
 internal void Pause(){Cue=Delta="";waiting=counting=false;until=0;Interlocked.Exchange(ref armed,0);}
 internal void Reset(){Active=false;Pause();}
 void Compare(int marker,double value,double now){
  string id=key+marker.ToString(CultureInfo.InvariantCulture);
  double old;
  if(best.TryGetValue(id,out old)){
   double diff=Math.Round(value-old,2,MidpointRounding.AwayFromZero);
   Delta=diff.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture);
   until=now+3;
   if(value>=old)return;
  }
  if(best.Count>=2048)best.Clear();
  best[id]=value;
 }
 internal void Tick(bool isWrc,bool isReplay,string stage,string model,int routeId,int vehicleId,
                    double len,double t,double m,double s,int clock,bool start,bool splits){
  if(!(t>=0&&t<86400&&m>=-100&&m<1000000&&len>0&&len<1000000)){Reset();return;}
  bool fresh=!Active||wrc!=isWrc||replay!=isReplay||track!=stage||car!=model||
             route!=routeId||vehicle!=vehicleId||Math.Abs(length-len)>0.5||t<previous-.05||t==0&&previous>0;
  if(fresh){
   Reset();Active=true;wrc=isWrc;replay=isReplay;track=stage;car=model;
   route=routeId;vehicle=vehicleId;length=len;
   key=string.Join("|",wrc,replay,track,car,route,vehicle,Math.Round(len,1),"");
   previous=t;distance=m;sector=s;next=Math.Max(1,(int)(m/1000)+1);
  }
  if(t>=until||!splits)Delta="";
  // The games hold the stage clock at zero. Never predict the actual launch.
  if(start&&t==0&&m<5){
   waiting=true;
   if(Interlocked.Exchange(ref armed,0)!=0){counting=true;started=clock;}
   int elapsed=unchecked(clock-started);
   Cue=counting&&elapsed>=0&&elapsed<5000?counts[elapsed/1000]:"";
  }else{
   // A jumped start can move the clock straight to the penalty time.
   if(waiting&&start&&t>0&&t<.65&&m<5){Cue="GO";goUntil=.65;}
   else if(!start||t>=goUntil||m>=10)Cue="";
   waiting=counting=false;
  }
  bool continuous=t>0&&t-previous<1&&Math.Abs(m-distance)<100;
  if(wrc){
   // Match physical sector gates to 50 m, avoiding false indexes on mid-stage joins.
   if(continuous&&splits&&s>0&&s<=t+.1&&s!=sector&&m>100&&route>0&&vehicle>0)
    Compare((int)Math.Round(m/50),s,t);
   sector=s;
  }else if(m>=next*1000){
   int gate=next*1000;
   if(continuous&&splits&&distance<gate&&gate<len&&m>distance){
    double crossing=previous+(t-previous)*(gate-distance)/(m-distance);
    Compare(next,crossing,t);
   }
   next=(int)(m/1000)+1;
  }
  previous=t;distance=m;
 }
}
}
