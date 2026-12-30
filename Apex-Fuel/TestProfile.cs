using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Globalization;
using Apex;

class TestProfile {
 [STAThread] static void Main(){
  AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
   string file=Path.Combine(@"C:\Program Files (x86)\SimHub",new AssemblyName(e.Name).Name+".dll");
   return File.Exists(file)?Assembly.LoadFrom(file):null;
  };
  try {Run();} catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
 }
 static void Assert(bool value){if(!value)throw new Exception("Profile check failed");}
 static T Field<T>(StackPanel body,int index,int side) where T:Control{
  return (T)((StackPanel)((UniformGrid)body.Children[index]).Children[side]).Children[1];
 }
 class RallyData:GameReaderCommon.StatusDataBase {
  public object packet;
  public override object GetRawDataObject(){return packet;}
 }
 static void CheckReplays(){
  foreach(string game in new[]{"EAWRC23","CodemastersDirtRally2"}){
   string root=Path.Combine(@"C:\Program Files (x86)\SimHub\Replays",game);
   if(!Directory.Exists(root))continue;
   foreach(string path in Directory.GetFiles(root,"*.telemetry.json")){
    var plugin=new ApexFuel();
    var sample=new RallyData();
    var data=new GameReaderCommon.GameData{GameName=game,GameReplay=true,NewData=sample};
    typeof(GameReaderCommon.GameData).GetProperty("GameRunning").SetValue(data,true,null);
    var timing=(RallyTiming)typeof(ApexFuel).GetField("rally",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(plugin);
    for(int pass=1;pass<=2;pass++){
     timing.Reset();
     int frames=0,alerts=0,starts=0;
     using(var input=new BinaryReader(File.OpenRead(path))){
      if(new string(input.ReadChars(4))!="FF01")continue;
      input.BaseStream.Position=10009;
      while(input.BaseStream.Position+5<=input.BaseStream.Length){
       int type=input.ReadByte(),n=input.ReadInt32();
       if(n<0||n>input.BaseStream.Length-input.BaseStream.Position)break;
       if(type!=1||frames++%3!=0){input.BaseStream.Position+=n;continue;}
       using(var stream=new System.IO.Compression.DeflateStream(new MemoryStream(input.ReadBytes(n)),System.IO.Compression.CompressionMode.Decompress))
       using(var text=new StreamReader(stream)){
        sample.packet=Newtonsoft.Json.JsonConvert.DeserializeObject(text.ReadToEnd(),game=="EAWRC23"?typeof(CodemastersReader.WRC23.WRC23TelemetryContainer):typeof(CodemastersReader.TelemetryPacket));
       }
       string before=timing.Delta,prior=timing.Cue;
       plugin.DataUpdate(null,ref data);
       if(before==""&&timing.Delta!="")alerts++;
       if(prior==""&&timing.Cue=="GO")starts++;
      }
     }
     Console.WriteLine("{0} {1} frames pass {2}, GO {3}, deltas {4}",game,frames,pass,starts,alerts);
    }
   }
  }
 }
 static void TestUpdates(){
  string repo=Environment.GetEnvironmentVariable("APEX_TEST_CATALOG");
  if(String.IsNullOrEmpty(repo))return;
  var now=DateTime.UtcNow;
  var prefs=new UpdatePrefs();
  Assert(UpdateService.Due(prefs,now));
  prefs.CheckedUtc=now.AddHours(-23);
  Assert(!UpdateService.Due(prefs,now));
  prefs.CheckedUtc=now.AddHours(-24);
  Assert(UpdateService.Due(prefs,now));
  prefs.Automatic=false;Assert(!UpdateService.Due(prefs,now));
  prefs.Automatic=true;prefs.LaterUtc=now.AddHours(1);
  Assert(!UpdateService.Due(prefs,now));
  var json=File.ReadAllText(Path.Combine(repo,@"Updates\catalog.json"));
  var c=UpdateService.Verify(json);
  if(Environment.GetEnvironmentVariable("APEX_LIVE_FEED")=="1"){
   var raw=UpdateService.Fetch("Updates/catalog.json",65536,System.Threading.CancellationToken.None).GetAwaiter().GetResult();
   var remote=UpdateService.Verify(System.Text.Encoding.UTF8.GetString(raw));
   Assert(remote.Stable.Sha256==c.Stable.Sha256);
   var package=UpdateService.Fetch("packages/Apex-Setup.exe",64*1024*1024,System.Threading.CancellationToken.None).GetAwaiter().GetResult();
   Assert(UpdateService.Hash(package)==remote.Stable.Sha256);
   Console.WriteLine("GitHub catalog and installer verified through the plugin HTTP client.");
  }
  var pkg=File.ReadAllBytes(Path.Combine(repo,@"packages\Apex-Setup.exe"));
  Assert(c.Stable.Sha256==UpdateService.Hash(pkg));
  pkg[0]^=1;Assert(c.Stable.Sha256!=UpdateService.Hash(pkg));
  var bad=Newtonsoft.Json.JsonConvert.DeserializeObject<Envelope>(json);
  var bytes=Convert.FromBase64String(bad.Payload);bytes[3]^=1;
  bad.Payload=Convert.ToBase64String(bytes);
  bool rejected=false;
  try{UpdateService.Verify(Newtonsoft.Json.JsonConvert.SerializeObject(bad));}
  catch(InvalidDataException){rejected=true;}
  Assert(rejected);
  string warning;
  var local=UpdateService.Installed(@"C:\Program Files (x86)\SimHub",out warning);
  Assert(warning=="");
  var reference=new Version[5];
  for(int i=0;i<5;i++)reference[i]=UpdateService.Parse(c.Stable.Versions[i]);
  Assert(UpdateService.Compare(c.Stable,reference,false)==null);
  for(int i=0;i<5;i++){
   var test=(Version[])reference.Clone();
   test[i]=new Version(0,0,0,0);
   var found=UpdateService.Compare(c.Stable,test,false);
   Assert(found.Mask==(1<<i)&&found.Summary.Contains(UpdateService.Names[i]));
   test[i]=null;Assert(UpdateService.Compare(c.Stable,test,false)==null);
   test[i]=new Version(100,0,0,0);Assert(UpdateService.Compare(c.Stable,test,false)==null);
  }
  var offer=UpdateService.Compare(c.Stable,new[]{new Version(0,0,0,0),null,null,null,new Version(0,0,0,0)},true);
  var prompt=new WindowNotice(offer);
  Assert(offer.Mask==17&&prompt.Choice==0);
  prompt.Close();
  Console.WriteLine("Live inventory: "+string.Join<Version>(", ",local));
  Console.WriteLine("Signature, tampering, payload, component selection, schedule, skip defaults and prompt passed");
 }
 static void TestResults(){
  const string t="DataCorePlugin.GameRawData.Telemetry.",s="DataCorePlugin.GameRawData.SessionData.";
  const string prefix=s+"SessionInfo.Sessions03.",row=prefix+"ResultsPositions04.";
  var path=Path.Combine(Path.GetTempPath(),"ApexResults-"+Guid.NewGuid(),"race.json");
  var dict=new System.Collections.Generic.Dictionary<string,object>();
  int reads=0;
  Func<string,object> get=k=>{reads++;object v;dict.TryGetValue(k,out v);return v;};
  var r=new RaceResults(path,get);
  var id=Guid.NewGuid();
  dict[t+"PlayerCarIdx"]=7;dict[t+"IsOnTrack"]=true;
  dict[t+"PlayerCarPosition"]=4;dict[t+"PlayerCarMyIncidentCount"]=3;
  dict[t+"LapCompleted"]=18;dict[t+"LapBestLapTime"]=137.384;
  dict[t+"SessionFlags"]=0;dict[prefix+"SessionNum"]="2";
  dict[s+"WeekendInfo.TrackDisplayName"]="Spa-Francorchamps";
  for(int i=1;i<=3;i++)dict[prefix+"ResultsPositions0"+i+".CarIdx"]=i;
  dict[row+"CarIdx"]="7";dict[row+"LapsComplete"]="18";
  dict[row+"FastestTime"]="137.3840";dict[row+"Position"]="4";
  dict[row+"ReasonOutId"]=0;dict[prefix+"ResultsOfficial"]=0;
  r.Tick(id,2,"Spa",4,false,0);
  reads=0;
  for(int i=0;i<100000;i++)r.Tick(id,2,"Spa",4,false,i);
  Assert(reads==0&&r.Current.Finish=="");
  r.Tick(id,2,"Spa",5,false,100000);
  Assert(r.Current.Finish=="");
  dict[t+"SessionFlags"]=1;
  r.Tick(id,2,"Spa",5,true,100500);
  r.Flush();
  var a=new RaceResults(path,get).Current;
  Assert(a.Track=="Spa-Francorchamps"&&a.Finish=="P4"&&a.LapsText=="18"&&a.BestText=="2:17.384"&&a.IncidentsText=="3x");
  dict[row+"Position"]=3;dict[prefix+"ResultsOfficial"]=1;
  r.Tick(id,2,"Spa",6,false,101500);r.Flush();
  Assert(new RaceResults(path,get).Current.Finish=="P3");
  id=Guid.NewGuid();
  r.Tick(id,2,"Spa",5,true,103000);
  Assert(r.Current.Finish=="P3");
  id=Guid.NewGuid();dict[t+"SessionFlags"]=0;
  r.Tick(id,2,"Spa",4,false,104000);
  r.Tick(id,2,"Spa",6,false,105000);
  Assert(r.Current.Finish=="P3");
  dict[row+"ReasonOutId"]=5;dict[t+"IsOnTrack"]=false;
  r.Tick(id,2,"Spa",6,false,106000);r.Flush();
  Assert(new RaceResults(path,get).Current.Finish=="DNF");
  Console.WriteLine("Results: 100000 racing frames with zero extra lookups, flag, classification, reload, early exit and DNF passed");
 }
 static void TestRally(){
  var r=new RallyTiming();
  Action<double,double,double,int> tick=(t,m,s,ms)=>r.Tick(true,false,"stage","car",1,1,4000,t,m,s,ms,true,true);
  tick(0,0,0,0);r.Arm();
  for(int i=0;i<5;i++){tick(0,0,0,i*1000);Assert(r.Cue==(5-i).ToString());}
  tick(0,0,0,5000);Assert(r.Cue=="");
  tick(.01,0,0,5100);Assert(r.Cue=="GO");
  tick(.7,4,0,5800);Assert(r.Cue=="");
  tick(40,995,0,0);tick(40.1,1000,40,0);Assert(r.Delta=="");
  tick(0,0,0,0);tick(39,995,0,0);tick(39.1,1000,39,0);Assert(r.Delta=="-1.00");
  tick(42.11,1100,39,0);Assert(r.Delta=="");
  tick(0,0,0,0);tick(41,995,0,0);tick(41.1,1000,41,0);Assert(r.Delta=="+2.00");
  r.Pause();Assert(r.Delta=="");
  Action<double,double> dirt=(t,m)=>r.Tick(false,false,"stage","car",0,0,4000,t,m,0,0,true,true);
  dirt(39.9,998);dirt(40.1,1002);Assert(r.Delta=="");
  dirt(38.9,998);dirt(39.1,1002);Assert(r.Delta=="-1.00");
  dirt(0,0);dirt(10,0);Assert(r.Cue==""&&r.Delta=="");
  dirt(10.7,2);Assert(r.Cue=="");
  dirt(0,0);r.Arm();dirt(0,0);Assert(r.Cue=="5");
  dirt(.016,0);Assert(r.Cue=="GO");
  dirt(.66,2);Assert(r.Cue=="");
  dirt(0,0);r.Arm();dirt(0,0);dirt(10,0);Assert(r.Cue=="");
  dirt(48.9,998);dirt(49.1,1002);Assert(r.Delta=="+10.00");
  Console.WriteLine("Rally countdown, start, split comparisons, restart and expiry passed");
 }
 static void Run(){
  TestRally();
  TestResults();
  TestUpdates();
  if(Environment.GetEnvironmentVariable("APEX_TEST_REPLAYS")=="1")CheckReplays();
  string folder=Path.Combine(Path.GetTempPath(),"ApexTest-"+Guid.NewGuid());
  var plugin=new ApexFuel();plugin.configPath=Path.Combine(folder,"profile.json");
  plugin.settings=Profile.Load(plugin.configPath);
  Assert(plugin.PictureIcon!=null && ApexFuel.Flags.Length==250 && ApexFuel.Themes.Length==5);
  var panel=(DashboardPanel)plugin.GetWPFSettingsControl(null);
  var body=(StackPanel)((ScrollViewer)panel.Content).Content;
  Field<TextBox>(body,3,0).Text="Test Driver";
  Field<TextBox>(body,3,1).Text="007";
  Field<ComboBox>(body,4,0).SelectedValue="jp";
  Field<ComboBox>(body,4,1).SelectedValue="carbon";
  Field<ComboBox>(body,8,0).SelectedIndex=2;
  Field<TextBox>(body,8,1).Text="8,5";
  ((TextBox)((StackPanel)body.Children[9]).Children[1]).Text="1.2";
  Field<ComboBox>(body,12,0).SelectedIndex=2;
  Field<CheckBox>(body,12,1).IsChecked=false;
  var save=(Button)body.Children[15];
  save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Console.WriteLine(((TextBlock)body.Children[16]).Text);
  var p=Profile.Load(plugin.configPath);
  Assert(p.RallyShift==2&&!p.RallyStart&&p.RallySplits);
  Assert(p.DriverName=="Test Driver"&&p.DriverNumber=="007"&&p.Theme=="carbon"&&p.Country=="jp"&&p.Laps==3&&p.FuelOptions=="8.5|1.2");
  Field<TextBox>(body,3,1).Text="abc";
  save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Assert(plugin.settings.DriverNumber=="007"&&Profile.Load(plugin.configPath).DriverNumber=="007");
  var w=new Apex.Window();
  w.Start(new double[]{9,7,2,3,4},3,true);
  Assert(w.Output=="3|HIST AVG");
  double fuel=80;int time=0;
  w.Tick(0,1,0,fuel,false);
  for(int i=1;i<=4;i++){
   for(int j=1;j<10;j++)w.Tick(++time,i,j*.1,fuel-j*.2,i==1&&j==5);
   fuel-=2;Assert(w.Tick(++time,i+1,0,fuel,false)==(i>1));
   if(i==2)Assert(w.Output=="3|MIX AVG");
  }
  Assert(w.Output=="2|3L AVG");
  w.Resize(1);Assert(w.Output=="2|1L AVG");
  w.Start(new double[0],10,false);Assert(w.Output=="0|10L AVG"&&!w.Persistent);
  var db=new History(Path.Combine(folder,"History.json"));
  db.Save("test",new double[10]{1,2,3,4,5,6,7,8,9,10});db.Flush();
  Assert(new History(Path.Combine(folder,"History.json")).Get("test").Length==10);
  Console.WriteLine("WPF save, validation, persistence and rolling average passed");
 }
}
