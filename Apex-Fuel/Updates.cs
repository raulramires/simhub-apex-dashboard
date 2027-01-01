using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using SimHub.Plugins;

[assembly: AssemblyVersion("1.3.5.0")]
[assembly: AssemblyFileVersion("1.3.5.0")]

namespace Apex {
internal sealed class Release {
 public string[] Versions {get;set;}
 // Legacy clients require exactly five Versions and use bit 4 for the plugin.
 public string[] OvalVersions {get;set;}
 internal string Component(int i){return i<5?Versions[i]:OvalVersions==null?null:OvalVersions[i-5];}
 public string Sha256 {get;set;}
 public string Notes {get;set;}
}
internal sealed class Catalog {
 public Release Stable {get;set;}
 public Release Beta {get;set;}
}
internal sealed class Envelope {
 public string Payload {get;set;}
 public string Signature {get;set;}
}
internal sealed class UpdatePrefs {
 public bool Automatic=true,Beta;
 public DateTime CheckedUtc, LaterUtc;
 public string Skip;
}
internal sealed class Offer {
 public Release Release;
 public bool Beta;
 public int Mask;
 public string Summary;
}
internal sealed class UpdateService : IDisposable {
 internal const string BaseUrl="https://raw.githubusercontent.com/raulramires/simhub-apex-dashboard/main/";
 internal static readonly string[] Names={"Apex DT8","Apex Waykron 7","Apex Rally DT8","Apex Rally Waykron 7","Apex Dashboard plugin","Apex Oval DT8","Apex Oval Waykron 7"};
 internal static readonly Version PluginVersion=typeof(ApexFuel).Assembly.GetName().Version;
 static readonly JsonSerializerSettings Safe=new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None,MaxDepth=64};
 static readonly TimeSpan Day=TimeSpan.FromHours(24);
 readonly string home,settingsFile,cache;
 readonly Timer timer;
 readonly object gate=new object();
 readonly PluginManager manager;
 internal readonly UpdatePrefs Prefs;
 internal volatile string Status="Waiting for an idle check.";
 internal volatile Offer Available;
 internal volatile bool Busy;
 volatile bool playing,stopped;
 CancellationTokenSource active;
 bool manualCheck; // Only a user-initiated catalog lookup can run during gameplay.
 DateTime retry;
 WindowNotice notice;
 internal event Action Changed;
 internal UpdateService(PluginManager pm,string dir){
  manager=pm;home=dir;
  cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ApexDashboard","Updates");
  settingsFile=Path.Combine(cache,"preferences.json");
  try{if(File.Exists(settingsFile))Prefs=JsonConvert.DeserializeObject<UpdatePrefs>(File.ReadAllText(settingsFile),Safe);}catch{}
  if(Prefs==null)Prefs=new UpdatePrefs();
  if(!Prefs.Automatic)Status="Automatic checks disabled.";
  else if(!Due(Prefs,DateTime.UtcNow))Status="Automatic checks enabled.";
  manager.GameRunningOrProcessDetectedChanged+=GameChanged;
  timer=new Timer(_=>Check(false),null,20000,60000);
 }
 void GameChanged(PluginManager source,GameReaderCommon.GameData data,bool running){
  playing=running;
  if(running){
   lock(gate){if(active!=null&&!manualCheck)active.Cancel();}
   UI(()=>{if(notice!=null)notice.Close();});
  }
 }
 void UI(Action action){
  var app=Application.Current;
  if(!stopped&&app!=null&&!app.Dispatcher.HasShutdownStarted)
   app.Dispatcher.BeginInvoke(new Action(()=>{if(!stopped)action();}));
 }
 void Notify(){UI(()=>{var handler=Changed;if(handler!=null)handler();});}
 void Save(){
  try{
   Directory.CreateDirectory(cache);
   File.WriteAllText(settingsFile,JsonConvert.SerializeObject(Prefs,Safe));
  }catch{Status="Unable to save update preferences.";}
 }
 internal void Options(bool automatic,bool beta){
  lock(gate){
   if(Prefs.Beta!=beta){Available=null;Prefs.Skip=null;Prefs.LaterUtc=Prefs.CheckedUtc=DateTime.MinValue;}
   Prefs.Automatic=automatic;Prefs.Beta=beta;
   if(active!=null)active.Cancel();
   Save();
   Status=automatic?"Automatic checks enabled.":"Automatic checks disabled.";
  }
  Notify();
 }
 internal static bool Due(UpdatePrefs p,DateTime now){
  return p.Automatic && (now>=p.LaterUtc) && (now<p.CheckedUtc||now-p.CheckedUtc>=Day);
 }
 internal static Version Parse(string value){
  Version v;
  if(!Version.TryParse(value,out v)||v.Build<0)throw new InvalidDataException("Invalid version.");
  return new Version(v.Major,v.Minor,v.Build,Math.Max(0,v.Revision));
 }
 internal static string Hash(byte[] bytes){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
 }
 internal static Catalog Verify(string json){
  var e=JsonConvert.DeserializeObject<Envelope>(json,Safe);
  byte[] bytes=Convert.FromBase64String(e.Payload);
  using(var reader=new StreamReader(typeof(ApexFuel).Assembly.GetManifestResourceStream("ApexPublisher")))
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.FromXmlString(reader.ReadToEnd());
   if(!rsa.VerifyData(bytes,"SHA256",Convert.FromBase64String(e.Signature)))throw new InvalidDataException("Invalid publisher signature.");
  }
  var c=JsonConvert.DeserializeObject<Catalog>(Encoding.UTF8.GetString(bytes),Safe);
  if(c==null||c.Stable==null)throw new InvalidDataException();
  foreach(var r in new[]{c.Stable,c.Beta}){
   if(r==null)continue;
   if(r.Versions==null||r.Versions.Length!=5||r.Sha256==null||r.Sha256.Length!=64)throw new InvalidDataException();
   foreach(string v in r.Versions)Parse(v);
   if(r.OvalVersions!=null){
    if(r.OvalVersions.Length!=2)throw new InvalidDataException();
    foreach(string v in r.OvalVersions)Parse(v);
   }
  }
  return c;
 }
 internal static Version[] Installed(string dir,out string warning){
  var versions=new Version[Names.Length];
  warning="";
  versions[4]=PluginVersion;
  for(int i=0;i<Names.Length;i++){
   if(i==4)continue;
   string file=Path.Combine(dir,"DashTemplates",Names[i],Names[i]+".djson");
   if(!File.Exists(file))continue;
   try{
    using(var input=new StreamReader(file))
    using(var reader=new JsonTextReader(input)){
     reader.MaxDepth=80;
     while(reader.Read()){
      if(reader.TokenType==JsonToken.String&&reader.Depth==2&&reader.Path=="Metadata.DashboardVersion"){
       versions[i]=Parse((string)reader.Value);break;
      }
     }
    }
    if(versions[i]==null)throw new InvalidDataException();
   }catch{warning+="\nCannot read "+Names[i]+" version. Skipped.";}
  }
  return versions;
 }
 internal static Offer Compare(Release release,Version[] local,bool beta){
  if(release==null)return null;
  var o=new Offer{Release=release,Beta=beta,Summary=""};
  for(int i=0;i<Names.Length;i++){
   var next=release.Component(i);
   if(next==null||local[i]==null||Parse(next)<=local[i])continue;
   o.Mask|=1<<i;
   o.Summary+=Names[i]+"   "+local[i].ToString(3)+" → "+next+"\n";
  }
  return o.Mask==0?null:o;
 }
 internal static async Task<byte[]> Fetch(string relative,int max,CancellationToken token){
  using(var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,SslProtocols=System.Security.Authentication.SslProtocols.Tls12})
  using(var client=new HttpClient(handler)){
   client.Timeout=TimeSpan.FromSeconds(max>65536?60:12);
   client.MaxResponseContentBufferSize=max;
   client.DefaultRequestHeaders.UserAgent.ParseAdd("SimHub-Apex/"+PluginVersion.ToString(3));
   using(var response=await client.GetAsync(BaseUrl+relative,token).ConfigureAwait(false)){
    response.EnsureSuccessStatusCode();
    return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
   }
  }
 }
 bool InGame(){
  if(playing)return true;
  try{return Convert.ToBoolean(manager.GetPropertyValue("DataCorePlugin.GameRunning"));}
  catch{return true;}
 }
 internal void Check(bool manual){
  lock(gate){
   if(stopped||Busy)return;
   if(!manual&&(DateTime.UtcNow<retry||!Due(Prefs,DateTime.UtcNow)))return;
   if(!manual&&InGame()){Status="Check deferred until the game closes.";Notify();return;}
   Start(null,manual);
  }
 }
 static string GameSummary(Offer offer){
  return "Updates available.\n"+offer.Summary+"Close the game to download and review.";
 }
 internal void Review(){
  var offer=Available;
  if(offer==null||Busy||stopped)return;
  if(InGame()){Status=GameSummary(offer);Notify();return;}
  Show(offer);
 }
 void Start(Offer download,bool manual){
  Busy=true;
  Status=download==null?"Checking GitHub…":"Downloading Apex Setup…";
  manualCheck=manual&&download==null;
  active=new CancellationTokenSource();
  var token=active.Token;
  Notify();
  Task.Run(async delegate{
   Offer show=null;
   try{
    if(download==null){
     var body=await Fetch("Updates/catalog.json",65536,token).ConfigureAwait(false);
     var feed=Verify(Encoding.UTF8.GetString(body));
     string warning;
     var local=Installed(home,out warning);
     lock(gate){
      token.ThrowIfCancellationRequested();
      var offer=Prefs.Beta?Compare(feed.Beta,local,true):null;
      if(offer==null)offer=Compare(feed.Stable,local,false);
      Prefs.CheckedUtc=DateTime.UtcNow;
      Prefs.LaterUtc=DateTime.MinValue;
      Available=offer;
      Status=(offer==null?"Installed components are up to date.":"Updates available. Select Review updates.")+warning;
      if(offer!=null&&(manual||offer.Release.Sha256!=Prefs.Skip))show=offer;
      Save();
     }
    }else{
     var bytes=await Fetch(download.Beta?"Updates/beta/Apex-Setup.exe":"packages/Apex-Setup.exe",64*1024*1024,token).ConfigureAwait(false);
     token.ThrowIfCancellationRequested();
     if(!String.Equals(Hash(bytes),download.Release.Sha256,StringComparison.OrdinalIgnoreCase))
      throw new InvalidDataException("Apex Setup did not match the signed version list. Nothing was run.");
     Directory.CreateDirectory(cache);
     string exe=Path.Combine(cache,"Apex-Setup-"+Hash(bytes)+".exe");
     if(!File.Exists(exe))
     using(var f=new FileStream(exe,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
      f.Write(bytes,0,bytes.Length);
     }
     using(var locked=new FileStream(exe,FileMode.Open,FileAccess.Read,FileShare.Read)){
      using(var sha=SHA256.Create()){
       var actual=BitConverter.ToString(sha.ComputeHash(locked)).Replace("-","");
       if(!String.Equals(actual,download.Release.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
      }
      token.ThrowIfCancellationRequested();
      if(stopped||InGame())throw new OperationCanceledException();
      var psi=new ProcessStartInfo(exe,"--update "+download.Mask){UseShellExecute=false,WorkingDirectory=cache};
      psi.EnvironmentVariables["SIMHUB_INSTALL_PATH"]=home;
      Process.Start(psi);
     }
     Status="Setup opened. Review the selection, then exit SimHub to install.";
    }
   }catch(OperationCanceledException){Status="Check or download interrupted. Try again when idle.";}
    catch(InvalidDataException e){Status="Update verification failed. "+e.Message;}
    catch(Exception e){Status="Update unavailable. "+e.Message;}
   finally{
    lock(gate){
     active.Dispose();active=null;manualCheck=false;Busy=false;
     retry=DateTime.UtcNow.AddMinutes(30);
    }
    Notify();
   }
   if(show!=null)Show(show,manual);
  });
 }
 void Show(Offer offer,bool manual=false){
  UI(()=>{
   if(stopped||notice!=null||offer!=Available)return;
   if(InGame()){
    if(manual&&!Busy){Status=GameSummary(offer);Notify();}
    return;
   }
   notice=new WindowNotice(offer);
   notice.Closed+=delegate{
    var choice=notice.Choice;notice=null;
    lock(gate){
     if(stopped||offer!=Available)return;
     if(choice==1&&!Busy&&!InGame()){Start(offer,true);return;}
     if(choice==2){Prefs.Skip=offer.Release.Sha256;Status="Skipped this release. Review updates to reconsider.";}
     else Prefs.LaterUtc=DateTime.UtcNow.AddHours(24);
     Save();
    }
    Notify();
   };
   notice.Show();
  });
 }
 public void Dispose(){
  stopped=true;timer.Dispose();manager.GameRunningOrProcessDetectedChanged-=GameChanged;
  lock(gate){if(active!=null)active.Cancel();}
  var window=notice;
  if(window!=null)window.Dispatcher.BeginInvoke(new Action(window.Close));
 }
}
internal sealed class WindowNotice : System.Windows.Window {
 internal int Choice;
 internal WindowNotice(Offer offer){
  Title="Apex Dashboard updates";Width=530;SizeToContent=SizeToContent.Height;MaxHeight=640;
  WindowStartupLocation=WindowStartupLocation.CenterScreen;ShowActivated=false;
  Background=new SolidColorBrush(Color.FromRgb(12,19,26));
  var body=new StackPanel{Margin=new Thickness(24)};
  Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  body.Children.Add(new TextBlock{Text=offer.Beta?"APEX   /   BETA UPDATE":"APEX   /   UPDATES AVAILABLE",FontSize=20,Foreground=Brushes.GreenYellow});
  body.Children.Add(new TextBlock{Text=offer.Summary+"\n"+offer.Release.Notes+"\n\nSetup asks before installing. Close SimHub when ready. Local dashboard edits may be replaced. Setup backs up existing files.",Margin=new Thickness(0,18,0,20),TextWrapping=TextWrapping.Wrap,FontSize=15,Foreground=Brushes.White});
  var buttons=new WrapPanel();body.Children.Add(buttons);
  foreach(string label in new[]{"Later","Download and review","Skip this release"}){
   int id=buttons.Children.Count;
   var button=new Button{Content=label,Margin=new Thickness(0,4,8,4),Padding=new Thickness(10,6,10,6)};
   button.Click+=delegate{Choice=id;Close();};buttons.Children.Add(button);
  }
 }
}
}
