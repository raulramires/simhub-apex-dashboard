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
 static void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 static void Draw(FrameworkElement panel,string file,int width=1040,int height=880){
  var area=new Size(width,height);
  panel.Measure(area);panel.Arrange(new Rect(area));panel.UpdateLayout();
  var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(width,height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
  bmp.Render(panel);
  var folder=Environment.GetEnvironmentVariable("APEX_RENDER");
  if(folder==null)return;
  var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
  png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
  using(var output=File.Create(Path.Combine(folder,"Native"+file+".png")))png.Save(output);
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
  Assert(DashboardPanel.LastChecked(DateTime.MinValue)=="");
  var localCheck=new DateTime(2026,12,31,22,15,0,DateTimeKind.Local);
  Assert(DashboardPanel.LastChecked(localCheck.ToUniversalTime())=="\nLast checked 31/12/2026 22:15");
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
  var reference=new Version[UpdateService.Names.Length];
  for(int i=0;i<reference.Length;i++)reference[i]=UpdateService.Parse(c.Stable.Component(i));
  Assert(UpdateService.Compare(c.Stable,reference,false)==null);
  for(int i=0;i<reference.Length;i++){
   var test=(Version[])reference.Clone();
   test[i]=new Version(0,0,0,0);
   var found=UpdateService.Compare(c.Stable,test,false);
   Assert(found.Mask==(1<<i)&&found.Summary.Contains(UpdateService.Names[i]));
   test[i]=null;Assert(UpdateService.Compare(c.Stable,test,false)==null);
   test[i]=new Version(100,0,0,0);Assert(UpdateService.Compare(c.Stable,test,false)==null);
  }
  var offer=UpdateService.Compare(c.Stable,new[]{new Version(0,0,0,0),null,null,null,new Version(0,0,0,0),null,null},true);
  var legacy=new Release{Versions=c.Stable.Versions};
  Assert(UpdateService.Compare(legacy,reference,false)==null);
  var prior=(Version[])reference.Clone();
  prior[4]=new Version(1,2,0,0);prior[5]=prior[6]=new Version(1,0,0,0);
  Assert(UpdateService.Compare(legacy,prior,false).Mask==16);
  Assert(UpdateService.Compare(c.Stable,prior,false).Mask==112);
  var prompt=new WindowNotice(offer);
  Assert(offer.Mask==17&&prompt.Choice==0);
  prompt.SetSession(true);
  Assert(!prompt.Next.IsEnabled&&prompt.Hint.Text.Contains("Replay"));
  prompt.SetSession(false);
  Assert(prompt.Next.IsEnabled);
  prompt.Close();
  var sample=UpdateService.Compare(c.Stable,prior,false);
  sample.Release.Notes="Apex Oval aligns the lap and temperature readouts on both displays. The DT8 tachometer now fits inside the screen. Apex Dashboard refreshes all ten Oval previews.";
  var dialog=new WindowNotice(sample);
  var pane=(FrameworkElement)dialog.Content;
  pane.Measure(new Size(554,690));
  Draw(pane,"UpdateNotice",554,(int)Math.Ceiling(pane.DesiredSize.Height));
  Click(dialog.Next);
  Assert(dialog.Choice==1);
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
  Assert(panel.preview.Flag!=null);
  Draw(panel,"Driver");
  Assert(((ScrollViewer)panel.Content).ScrollableWidth==0);
  int count=panel.preview.Draws;
  Draw(panel,"Idle");
  Assert(count>0&&panel.preview.Draws==count);
  for(int i=0;i<panel.themes.Length;i++){
   Click(panel.themes[i]);Assert(panel.preview.Theme==ApexFuel.Themes[i].Key);
  }
  var originalFlag=panel.preview.Flag;
  panel.driver.Text="Test Driver";panel.number.Text="007";panel.country.SelectedValue="jp";
  Assert(panel.preview.Flag!=originalFlag);
  Click(panel.themes[2]);
  Click(panel.devices.options[1]);Click(panel.views.options[1]);Assert(panel.preview.Race&&panel.preview.Way);
  Draw(panel,"Race");
  Draw(panel,"Compact",630);
  Click(panel.views.options[0]);Draw(panel,"WayStandby");
  Click(panel.devices.options[0]);Click(panel.views.options[1]);Draw(panel,"DT8Race");
  Assert(panel.preview.Race&&!panel.preview.Way);
  Assert(PreviewData.Sample.Way.Length>30&&PreviewData.Sample.DT.Length>30);
  panel.Open(1);panel.laps.SelectedIndex=2;panel.low.Text="8,5";panel.margin.Text="1.2";Draw(panel,"Fuel");
  panel.Open(2);
  Assert(panel.layout.SelectedIndex==0&&panel.scheme.SelectedIndex==0);
  Assert(RallyStyles.All.Colors.Length==6&&RallyStyles.All.Layouts.Length==6);
  for(int d=0;d<2;d++){
   Click(panel.rallyDevice.options[d]);
   for(int layout=0;layout<6;layout++){
    panel.layout.SelectedIndex=layout;
    for(int palette=0;palette<6;palette++){
     panel.scheme.SelectedIndex=palette;
     Assert(panel.lights.Scheme==palette&&panel.lights.Layout==layout&&panel.lights.Way==(d==1));
    }
   }
  }
  panel.rpm.Value=95;
  Draw(panel,"Frame");Assert(panel.lights.Level==5);
  Click(panel.rallyDevice.options[0]);panel.scheme.SelectedIndex=1;panel.layout.SelectedIndex=3;
  panel.rpm.Value=90;Draw(panel,"Rally");
  int idle=panel.lights.Draws;Draw(panel,"RallyIdle");Assert(idle>0&&panel.lights.Draws==idle);
  Click(panel.shift.options[2]);panel.start.IsChecked=false;panel.rpm.Value=100;
  Assert(panel.lights.Level==6&&panel.lights.Mode==2);
  Draw(panel,"Flash");
  Assert(plugin.settings.RallyLayout==0&&plugin.settings.RallyPalette==0);
  Console.WriteLine("Rally selectors, preview steps and idle drawing passed.");
  panel.Open(3);Draw(panel,"Oval");
  Assert(panel.ovalRed.Text=="0"&&panel.ovalShift.Text=="0");
  Assert(panel.ovalTheme.SelectedIndex==0);
  var samples=new System.Collections.Generic.HashSet<System.Windows.Media.ImageSource>();
  for(int device=0;device<2;device++){
   Click(panel.ovalDevice.options[device]);
   for(int i=0;i<5;i++){
    panel.ovalTheme.SelectedIndex=i;
    var bmp=(System.Windows.Media.Imaging.BitmapSource)panel.ovalSample.Source;
    Assert(bmp.IsFrozen&&bmp.PixelWidth==(device==0?1280:1024)&&bmp.PixelHeight==(device==0?400:600));
    Assert(samples.Add(bmp));
    Click(panel.ovalDevice.options[device]);
    Assert(Object.ReferenceEquals(panel.ovalSample.Source,bmp));
    Assert(plugin.settings.OvalTheme=="original");
   }
  }
  Console.WriteLine("All ten Oval previews loaded without saving or reloading unchanged selections.");
  panel.ovalTheme.SelectedValue="arctic";
  Click(panel.ovalUnits.options[1]);Assert(panel.ovalMargin.Text=="2");
  panel.ovalRed.Text="9100";panel.ovalShift.Text="8750";panel.ovalLimit.Text="55";
  Draw(panel,"OvalImperial");panel.Open(4);Draw(panel,"Updates");
  Assert(panel.ovalSample.Source==null);
  Assert(!File.Exists(plugin.configPath));
  panel.Open(0);Click(panel.themes[1]);
  Click(panel.save);
  var p=Profile.Load(plugin.configPath);
  Assert(p.OvalTheme=="arctic"&&p.Theme=="carbon");
  Assert(p.OvalImperial&&p.OvalRedline==9100&&p.OvalShift==8750&&Math.Abs(p.OvalLimitKmh-88.51392)<0.00001);
  panel.ovalRed.Text="11000";Click(panel.save);Assert(plugin.settings.OvalRedline==9100);
  Click(panel.reset);Assert(panel.ovalRed.Text=="9100");
  Assert(p.RallyPalette==1&&p.RallyLayout==3);
  panel.layout.SelectedIndex=2;panel.scheme.SelectedIndex=4;Click(panel.reset);
  Assert(panel.scheme.SelectedIndex==1&&panel.layout.SelectedIndex==3);
  var invalid=new Profile{RallyPalette=-1,RallyLayout=6};invalid.Validate();
  Assert(invalid.RallyPalette==0&&invalid.RallyLayout==0);
  Assert(p.RallyShift==2&&!p.RallyStart&&p.RallySplits);
  Assert(p.DriverName=="Test Driver"&&p.DriverNumber=="007"&&p.Theme=="carbon"&&p.Country=="jp"&&p.Laps==3&&p.FuelOptions=="8.5|1.2");
  panel.number.Text="abc";
  Click(panel.save);
  Assert(plugin.settings.DriverNumber=="007"&&Profile.Load(plugin.configPath).DriverNumber=="007");
  Click(panel.reset);Assert(panel.number.Text=="007");panel.low.Text="201";Click(panel.save);Assert(plugin.settings.Low==8.5);
  Console.WriteLine("WPF settings, validation, themes, reset and idle drawing verified.");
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
