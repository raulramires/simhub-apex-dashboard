using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using SimHub.Plugins;

namespace Apex {
internal sealed class Choice {
 public string Key {get;set;}
 public string Label {get;set;}
 public override string ToString(){return Label;}
}
internal sealed class Profile {
 public bool Shared=true, Persistent=true;
 public string DriverName="DRIVER NAME", DriverNumber="00", Country="checkered", Theme="original";
 public int Laps=5, RallyShift=0, RallyPalette=0, RallyLayout=0;
 public bool RallyStart=true,RallySplits=true;
 public double Low=10, Margin=0;
 public string OvalTheme="original";
 public bool OvalImperial;
 public int OvalRedline, OvalShift;
 public double OvalLimitKmh, OvalMarginKmh=3.218688;
 public void ValidateOval(){
  if(!ApexFuel.Themes.Any(t=>t.Key==OvalTheme))OvalTheme="original";
  if((OvalRedline!=0&&(OvalRedline<1000||OvalRedline>10000))||
     (OvalShift!=0&&(OvalShift<1000||OvalShift>10000)))
   throw new ArgumentException("Use 1,000 to 10,000 RPM or 0 for automatic.");
  if(!(OvalLimitKmh==0||OvalLimitKmh>=10&&OvalLimitKmh<=200))
   throw new ArgumentException("Enter a pit limit between 10 and 200 km/h (7 to 124 mph), or 0 for automatic.");
  if(!(OvalMarginKmh>=0&&OvalMarginKmh<=16.1)||OvalLimitKmh>0&&OvalMarginKmh>=OvalLimitKmh)
   throw new ArgumentException("Use a buffer up to 10 mph (16.1 km/h) below the pit limit.");
 }
 [JsonIgnore] public string FuelOptions;
 public void Validate(){
  ValidateOval();
  DriverName=(DriverName??"").Trim();
  if(DriverName.Length<1||DriverName.Length>32)throw new ArgumentException("Enter a driver name of 1 to 32 characters.");
  if(!System.Text.RegularExpressions.Regex.IsMatch(DriverNumber??"", @"^[0-9]{1,3}$"))throw new ArgumentException("Use one to three digits for the driver number.");
  if(!ApexFuel.Flags.Any(x=>x.Key==Country)||!ApexFuel.Themes.Any(x=>x.Key==Theme))throw new ArgumentException("Select a flag and theme.");
  if(Laps<1||Laps>10||!(Low>=0&&Low<=200)||!(Margin>=0&&Margin<=200))throw new ArgumentException("Use 1 to 10 laps and 0 to 200 litres.");
  if(RallyPalette<0||RallyPalette>=RallyStyles.All.Colors.Length)RallyPalette=0;
  if(RallyLayout<0||RallyLayout>=RallyStyles.All.Layouts.Length)RallyLayout=0;
  if(RallyShift<0||RallyShift>2)RallyShift=0;
  FuelOptions=Low.ToString("R",CultureInfo.InvariantCulture)+"|"+Margin.ToString("R",CultureInfo.InvariantCulture);
 }
 public static Profile Load(string path){
  var cfg=File.Exists(path)?JsonSerializer.Create().Deserialize<Profile>(new JsonTextReader(new StringReader(File.ReadAllText(path)))):new Profile();
  if(cfg==null)throw new InvalidDataException();
  cfg.Validate();return cfg;
 }
 public void Save(string path){
  Validate();
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var output=File.CreateText(tmp))JsonSerializer.Create().Serialize(output,this);
   if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
public sealed partial class ApexFuel {
 internal static Choice[] Choices(string name){
  using(var reader=new StreamReader(typeof(ApexFuel).Assembly.GetManifestResourceStream(name)))
   return JsonConvert.DeserializeObject<Choice[]>(reader.ReadToEnd(),new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None});
 }
 internal static readonly Choice[] Flags=Choices("Flags"), Themes=Choices("Themes");
 internal volatile Profile settings=new Profile();
 internal string configPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PluginsData","Common","ApexDashboard.json");
 internal string warning="";
 void RegisterSettings(){
  try{settings=Profile.Load(configPath);}
  catch{
   warning="Check ApexDashboard.json. Save to replace the damaged settings.";
   try{settings=Profile.Load(configPath+".bak");}catch{settings=new Profile();settings.Validate();}
  }
  this.AttachDelegate(name:"DriverName",valueProvider:()=>settings.Shared?settings.DriverName:"");
  this.AttachDelegate(name:"DriverNumber",valueProvider:()=>settings.Shared?settings.DriverNumber:"");
  this.AttachDelegate(name:"Country",valueProvider:()=>settings.Shared?settings.Country:"");
  this.AttachDelegate(name:"Theme",valueProvider:()=>settings.Shared?settings.Theme:"");
  this.AttachDelegate(name:"OvalTheme",valueProvider:()=>settings.OvalTheme);
  this.AttachDelegate(name:"OvalImperial",valueProvider:()=>settings.OvalImperial?1:0);
  this.AttachDelegate(name:"OvalRedline",valueProvider:()=>settings.OvalRedline);
  this.AttachDelegate(name:"OvalShift",valueProvider:()=>settings.OvalShift);
  this.AttachDelegate(name:"OvalLimitKmh",valueProvider:()=>settings.OvalLimitKmh);
  this.AttachDelegate(name:"OvalMarginKmh",valueProvider:()=>settings.OvalMarginKmh);
  this.AttachDelegate(name:"FuelOptions",valueProvider:()=>settings.FuelOptions);
 }
 public string LeftMenuTitle {get{return "Apex Dashboard";}}
 public ImageSource PictureIcon {get{
  var icon=new DrawingImage(new GeometryDrawing(Brushes.White,null,Geometry.Parse("M 0,21 L 11,2 L 14,2 L 24,21 L 18,21 L 12,10 L 6,21 Z M 9,21 L 12,16 L 15,21 Z")));
  icon.Freeze();return icon;
 }}
 public Control GetWPFSettingsControl(PluginManager manager){return new DashboardPanel(this);}
}
}
