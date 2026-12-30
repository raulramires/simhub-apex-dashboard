using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
 public int Laps=5, RallyShift=0;
 public bool RallyStart=true,RallySplits=true;
 public double Low=10, Margin=0;
 [JsonIgnore] public string FuelOptions;
 public void Validate(){
  DriverName=(DriverName??"").Trim();
  if(DriverName.Length<1||DriverName.Length>32)throw new ArgumentException("Enter a driver name of 1 to 32 characters.");
  if(!System.Text.RegularExpressions.Regex.IsMatch(DriverNumber??"", @"^[0-9]{1,3}$"))throw new ArgumentException("Use one to three digits for the driver number.");
  if(!ApexFuel.Flags.Any(x=>x.Key==Country)||!ApexFuel.Themes.Any(x=>x.Key==Theme))throw new ArgumentException("Select a flag and theme.");
  if(Laps<1||Laps>10||!(Low>=0&&Low<=200)||!(Margin>=0&&Margin<=200))throw new ArgumentException("Use 1 to 10 laps and 0 to 200 litres.");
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
  this.AttachDelegate(name:"FuelOptions",valueProvider:()=>settings.FuelOptions);
 }
 public string LeftMenuTitle {get{return "Apex Dashboard";}}
 public ImageSource PictureIcon {get{
  var icon=new DrawingImage(new GeometryDrawing(Brushes.White,null,Geometry.Parse("M 0,21 L 11,2 L 14,2 L 24,21 L 18,21 L 12,10 L 6,21 Z M 9,21 L 12,16 L 15,21 Z")));
  icon.Freeze();return icon;
 }}
 public Control GetWPFSettingsControl(PluginManager manager){return new DashboardPanel(this);}
}
internal sealed class DashboardPanel : UserControl {
 static readonly Brush Accent=new SolidColorBrush(Color.FromRgb(205,255,56));
 static readonly Brush Muted=new SolidColorBrush(Color.FromRgb(174,194,209));
 readonly StackPanel body=new StackPanel{Margin=new Thickness(28,22,28,32),MaxWidth=810,HorizontalAlignment=HorizontalAlignment.Left};
 static TextBlock Text(string s,double size,Brush color){
  return new TextBlock{Text=s,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,6)};
 }
 static FrameworkElement Field(string label,Control c){
  var panel=new StackPanel{Margin=new Thickness(0,0,16,12)};
  c.MinHeight=34;c.FontSize=15;c.VerticalContentAlignment=VerticalAlignment.Center;
  panel.Children.Add(Text(label,13,Muted));panel.Children.Add(c);return panel;
 }
 void Row(string left,Control a,string right,Control b){
  var row=new UniformGrid{Columns=2,Rows=1};row.Children.Add(Field(left,a));row.Children.Add(Field(right,b));body.Children.Add(row);
 }
 static ComboBox Select(Choice[] choices,string key){
  return new ComboBox{ItemsSource=choices,SelectedValuePath="Key",SelectedValue=key,IsTextSearchEnabled=true,MaxDropDownHeight=330};
 }
 static double Litres(string text){
  double value;
  if(!double.TryParse(text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value))throw new ArgumentException("Enter a number in litres, for example 2.5.");
  return value;
 }
 internal DashboardPanel(ApexFuel plugin){
  var cfg=plugin.settings;
  Background=new SolidColorBrush(Color.FromRgb(12,19,26));
  Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=body};
  var title=Text("APEX   /   DASHBOARD",24,Accent);title.FontWeight=FontWeights.Bold;body.Children.Add(title);
  body.Children.Add(Text("SIMDT DT8   •   Waykron 7",14,Muted));
  var share=new CheckBox{Content="Use one driver profile and theme on both displays",IsChecked=cfg.Shared,Foreground=Brushes.White,Margin=new Thickness(0,14,0,12)};
  body.Children.Add(share);
  var name=new TextBox{Text=cfg.DriverName,MaxLength=32};
  var number=new TextBox{Text=cfg.DriverNumber,MaxLength=3};
  var country=Select(ApexFuel.Flags,cfg.Country);var theme=Select(ApexFuel.Themes,cfg.Theme);
  Row("Driver name",name,"Driver number",number);
  Row("Nationality",country,"Color theme",theme);
  body.Children.Add(Text("Turn off sharing to use each dashboard’s own Dash Studio settings.",13,Muted));
  body.Children.Add(Text("Fuel strategy",20,Brushes.White));
  var persist=new CheckBox{Content="Keep fuel history between sessions",IsChecked=cfg.Persistent,Foreground=Brushes.White,Margin=new Thickness(0,5,0,9)};
  body.Children.Add(persist);
  var laps=new ComboBox{ItemsSource=Enumerable.Range(1,10).ToArray(),SelectedIndex=cfg.Laps-1};
  var warn=new TextBox{Text=cfg.Low.ToString(CultureInfo.CurrentCulture)};
  var margin=new TextBox{Text=cfg.Margin.ToString(CultureInfo.CurrentCulture)};
  Row("Rolling average (laps)",laps,"Low fuel warning (L)",warn);
  body.Children.Add(Field("Extra fuel included in TO ADD (L)",margin));
  body.Children.Add(Text("Disabling history starts a fresh average and leaves saved laps on disk. A warning threshold of 0 disables the warning.",13,Muted));
  body.Children.Add(Text("Rally",20,Brushes.White));
  var shift=new ComboBox{ItemsSource=new[]{"Classic","Full red","Flash"},SelectedIndex=cfg.RallyShift};
  var start=new CheckBox{Content="Countdown and GO",Foreground=Brushes.White,IsChecked=cfg.RallyStart};
  var splits=new CheckBox{Content="Show split differences",Foreground=Brushes.White,IsChecked=cfg.RallySplits};
  Row("Shift alert",shift,"Stage start",start);
  body.Children.Add(splits);
  body.Children.Add(Text("Map RallyCountdown in Controls and events. Press at the first five-second call. GO follows the game clock. WRC compares sectors and DiRT Rally 2.0 compares 1 km checkpoints while SimHub stays open.",13,Muted));
  var status=Text(plugin.warning,14,Muted);
  var save=new Button{Content="Save settings",FontWeight=FontWeights.Bold,MinHeight=38,Width=160,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,12,0,6)};
  save.Click+=delegate{
   try{
    var next=new Profile{Shared=share.IsChecked==true,DriverName=name.Text,DriverNumber=number.Text.Trim(),
     Country=(string)country.SelectedValue,Theme=(string)theme.SelectedValue,Persistent=persist.IsChecked==true,
     RallyShift=shift.SelectedIndex,RallyStart=start.IsChecked==true,RallySplits=splits.IsChecked==true,
     Laps=laps.SelectedIndex+1,Low=Litres(warn.Text),Margin=Litres(margin.Text)};
    next.Save(plugin.configPath);plugin.settings=next;plugin.warning="";
    status.Text="Settings saved for all dashboards.";status.Foreground=Accent;
   }catch(Exception e){status.Text=e.Message;status.Foreground=Brushes.Salmon;}
  };
  body.Children.Add(save);body.Children.Add(status);
  if(plugin.updates!=null)AddUpdates(plugin.updates);
 }
 void AddUpdates(UpdateService service){
  body.Children.Add(Text("Updates  /  Apex Dashboard "+UpdateService.PluginVersion.ToString(3),20,Brushes.White));
  var automatic=new CheckBox{Content="Check GitHub every 24 hours when no game is running",IsChecked=service.Prefs.Automatic,Foreground=Brushes.White,Margin=new Thickness(0,8,0,6)};
  var beta=new CheckBox{Content="Include beta releases",IsChecked=service.Prefs.Beta,Foreground=Brushes.White,Margin=new Thickness(0,4,0,8)};
  body.Children.Add(automatic);body.Children.Add(beta);
  body.Children.Add(Text("These options save immediately. Setup always asks before installing.",13,Muted));
  var check=new Button{MinHeight=36,Width=170,HorizontalAlignment=HorizontalAlignment.Left};
  var line=Text("",14,Muted);
  var review=new Button{Content="Review updates",MinHeight=36,Width=170,Margin=new Thickness(10,0,0,0)};
  var actions=new WrapPanel();
  actions.Children.Add(check);actions.Children.Add(review);
  body.Children.Add(actions);body.Children.Add(line);
  Action sync=delegate{
   check.Content="Check now";
   review.Visibility=service.Available==null?Visibility.Collapsed:Visibility.Visible;
   review.IsEnabled=!service.Busy;
   check.IsEnabled=!service.Busy;
   line.Text=service.Status+(service.Prefs.CheckedUtc==DateTime.MinValue?"":"\nLast checked "+service.Prefs.CheckedUtc.ToLocalTime().ToString("g"));
  };
  RoutedEventHandler change=delegate{service.Options(automatic.IsChecked==true,beta.IsChecked==true);};
  automatic.Click+=change;beta.Click+=change;
  check.Click+=delegate{service.Check(true);};
  review.Click+=delegate{service.Review();};
  Loaded+=delegate{service.Changed+=sync;sync();};
  Unloaded+=delegate{service.Changed-=sync;};
  sync();
 }
}
}
