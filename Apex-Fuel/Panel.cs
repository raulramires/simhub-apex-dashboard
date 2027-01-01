using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Automation;

namespace Apex {
internal sealed partial class DashboardPanel : UserControl {
 static readonly Brush Accent=Paint("#CDFF38"),Muted=Paint("#A4BBCC"),White=Paint("#F6FAFF"),
  Line=Paint("#293743"),Dark=Paint("#091118"),Card=Paint("#121C25"),Active=Paint("#2B3B49");
 static Brush Paint(string hex){return PreviewData.Paint(hex);}
 static Thickness Gap(double top){return new Thickness(0,top,0,0);}
 static TextBlock Text(string value,double size=15,Brush color=null,bool bold=false){
  return new TextBlock{Text=value,Foreground=color??White,FontSize=size,TextWrapping=TextWrapping.Wrap,
   FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
 }
 static TextBlock Heading(string title){
  var t=Text(title,21);t.FontFamily=new FontFamily("Apex Display, Segoe UI");t.FontWeight=FontWeights.Bold;return t;
 }
 static Border Box(UIElement child,Brush fill,double radius=8,double padding=0,Brush edge=null){
  return new Border{Child=child,Background=fill,CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),
   BorderBrush=edge,BorderThickness=new Thickness(edge==null?0:1)};
 }
 static StackPanel Stack(params UIElement[] elements){
  var p=new StackPanel();foreach(var e in elements)p.Children.Add(e);return p;
 }
 static StackPanel Across(params UIElement[] elements){
  var p=Stack(elements);p.Orientation=Orientation.Horizontal;return p;
 }
 static DockPanel Pair(UIElement left,FrameworkElement right){
  var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);right.VerticalAlignment=VerticalAlignment.Center;
  p.Children.Add(right);p.Children.Add(left);return p;
 }
 static Border Divider(double top=0){return new Border{Height=1,Background=Line,Margin=Gap(top)};}
 static Button ActionButton(string label,Action run){
  var b=new Button{Content=label,MinHeight=41};b.Click+=delegate{run();};return b;
 }
 static Border Badge(string s){return Box(Text(s,13,Muted,true),null,6,6,Line);}
 static void Describe(UIElement field,string label){AutomationProperties.SetName(field,label);}
 static StackPanel Field(string label,FrameworkElement field){
  Describe(field,label);field.Margin=Gap(6);return Stack(Text(label,13,Muted,true),field);
 }
 static DockPanel Row(string title,string detail,FrameworkElement control){
  Describe(control,title);
  var left=Stack(Text(title,15,White,true));left.Margin=new Thickness(0,0,12,0);
  if(detail!=null){var note=Text(detail,13,Muted);note.Margin=Gap(4);left.Children.Add(note);}
  var row=Pair(left,control);row.Margin=new Thickness(0,20,0,20);return row;
 }
 static Border Page(string title,string subtitle,params UIElement[] rows){
  var note=Text(subtitle,13,Muted);note.Margin=Gap(4);
  var p=Stack(Heading(title),note);foreach(var e in rows)p.Children.Add(e);
  return Box(p,Card,14,22,Line);
 }
 internal sealed class Selector : Border {
  internal readonly Button[] options;
  internal int Index=-1;
  internal void Select(int i){
   if(i==Index)return;
   Index=i;
   for(int j=0;j<options.Length;j++){
    options[j].Background=i==j?Active:Brushes.Transparent;options[j].Foreground=i==j?White:Muted;
   }
  }
  internal Selector(Action<int> change,params string[] names){
   Background=Dark;CornerRadius=new CornerRadius(8);Padding=new Thickness(3);
   var p=Across();Child=p;options=new Button[names.Length];
   for(int i=0;i<names.Length;i++){
    int k=i;
    var b=new Button{Content=names[i],FontSize=13,BorderThickness=new Thickness(0),Padding=new Thickness(12,6,12,6)};
    b.Click+=delegate{Select(k);change(k);};options[i]=b;p.Children.Add(b);
   }
   Select(0);
  }
 }
 readonly ApexFuel plugin;
 readonly StackPanel body=Stack();
 readonly FrameworkElement[] pages=new FrameworkElement[5];
 readonly Button[] tabs=new Button[5];
 readonly TextBlock status=Text("",13,Muted),resolution=Text("",13,Muted),example=Text("",15,Muted),modeNote=Text("",13,Muted);
 readonly Image flag=new Image{Width=23,Height=17,Margin=new Thickness(13,0,0,0),HorizontalAlignment=HorizontalAlignment.Left,IsHitTestVisible=false};
 internal readonly TextBox driver=new TextBox{MaxLength=32},number=new TextBox{MaxLength=3,Width=88},
  low=new TextBox{Width=110},margin=new TextBox{Width=110};
 internal readonly ComboBox country=new ComboBox{ItemsSource=ApexFuel.Flags,SelectedValuePath="Key",Padding=new Thickness(49,0,26,0),IsTextSearchEnabled=true},
  laps=new ComboBox{ItemsSource=Enumerable.Range(1,10).Select(i=>i+(i==1?" lap":" laps")).ToArray(),Width=110,Padding=new Thickness(14,0,22,0)};
 internal readonly CheckBox share=new CheckBox(),persist=new CheckBox(),start=new CheckBox(),splits=new CheckBox();
 internal readonly DashPreview preview=new DashPreview{Width=1280,Height=400,ClipToBounds=true};
 internal readonly Button[] themes=new Button[ApexFuel.Themes.Length];
 readonly TextBlock[] ticks=new TextBlock[ApexFuel.Themes.Length];
 readonly UniformGrid palettes=new UniformGrid{Columns=5,Margin=new Thickness(-6,16,-6,0)};
 internal readonly DashPreview lights=new DashPreview{Width=1280,Height=400,ClipToBounds=true};
 internal readonly ComboBox scheme=new ComboBox{ItemsSource=RallyStyles.All.Names,Padding=new Thickness(13,0,25,0)};
 internal readonly ComboBox layout=new ComboBox{ItemsSource=RallyStyles.All.Layouts,Padding=new Thickness(13,0,25,0)};
 internal readonly Slider rpm=new Slider{Minimum=70,Maximum=100,SmallChange=5,LargeChange=5,TickFrequency=5,IsSnapToTickEnabled=true,Value=90,VerticalAlignment=VerticalAlignment.Center};
 internal Selector rallyDevice;
 readonly TextBlock percent=Text("",14,Accent,true);
 readonly Grid columns=new Grid();
 readonly Viewbox screen=new Viewbox{Stretch=Stretch.Uniform};
 internal readonly Selector shift;
 internal Selector devices,views;
 internal readonly Button save,reset;
 bool loading,compact;
 int current=-1;
 internal DashboardPanel(ApexFuel plugin){
  this.plugin=plugin;
  using(var input=typeof(DashboardPanel).Assembly.GetManifestResourceStream("Panel"))
   Resources=(ResourceDictionary)XamlReader.Load(input);
  FontFamily=new FontFamily("Segoe UI");FontSize=15;Foreground=White;Background=Paint("#0A1016");
  HorizontalContentAlignment=HorizontalAlignment.Stretch;VerticalContentAlignment=VerticalAlignment.Stretch;
  body.MaxWidth=1140;body.MinWidth=480;body.Margin=new Thickness(34,26,34,22);
  Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  SizeChanged+=delegate{((ScrollViewer)Content).HorizontalScrollBarVisibility=ActualWidth<566?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;};
  Header();
  shift=new Selector(i=>{RenderShift();Changed();},"Classic","Full red","Flash");
  pages[0]=DriverPage();pages[1]=FuelPage();pages[2]=RallyPage();pages[3]=OvalPage();
  body.Children.Add(Divider(21));
  reset=ActionButton("Reset changes",Restore);
  save=ActionButton("✓   Save changes",Save);save.Margin=new Thickness(10,0,0,0);
  save.Background=Accent;save.Foreground=Dark;save.BorderBrush=Accent;
  var footer=Pair(status,Across(reset,save));footer.Margin=Gap(18);body.Children.Add(footer);
  body.SizeChanged+=delegate{
   double w=body.ActualWidth;
   palettes.Columns=w<620?2:w<870?3:5;
   if(compact!=(w<825))LayoutColumns(w<825);
  };
  driver.TextChanged+=delegate{RefreshPreview();Changed();};
  number.TextChanged+=delegate{RefreshPreview();Changed();};
  country.SelectionChanged+=delegate{RefreshFlag();Changed();};
  margin.TextChanged+=delegate{FuelExample();Changed();};
  low.TextChanged+=delegate{Changed();};laps.SelectionChanged+=delegate{Changed();};
  foreach(var c in new[]{share,persist,start,splits})c.Click+=delegate{Changed();};
  Restore();Open(0);
 }
 void Header(){
  var logo=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,28 L20,0 31,0 11,28Z M18,28 L31,7 44,28 33,28 30,22 26,28Z"),Fill=Accent,VerticalAlignment=VerticalAlignment.Center};
  var apex=Heading("APEX");apex.FontStyle=FontStyles.Italic;apex.FontSize=28;apex.Margin=new Thickness(12,0,14,0);
  var title=Text("Dashboard",20,Muted,true);title.Margin=new Thickness(16,0,0,0);
  body.Children.Add(Pair(Across(logo,apex,new Border{Background=Line,Height=26,Width=1},title),Badge("v"+UpdateService.PluginVersion.ToString(3))));
  var nav=new WrapPanel{Margin=Gap(18)};
  string[] icons={"M2,15 Q2,10 8,10 Q14,10 14,15 M5,5 A3,3 0 1 1 11,5 A3,3 0 1 1 5,5",
   "M1,15 L11,15 M2,15 L2,1 9,1 9,15 M2,7 L9,7 M9,8 Q12,8 12,10 L12,12 Q15,15 15,11 L15,6 12,3",
   "M2,16 L2,1 Q5,0 8,2 Q11,4 14,2 L14,11 Q11,13 8,11 Q5,9 2,10",
   "M1,13 A8,8 0 1 1 15,13 M8,10 L13,5 M6,10 A2,2 0 1 1 10,10 A2,2 0 1 1 6,10",
   "M1,7 A7,7 0 0 1 14,4 L15,5 M15,1 L15,5 11,5 M15,9 A7,7 0 0 1 2,12 L1,11 M1,15 L1,11 5,11"};
  string[] labels={"Driver & theme","Fuel strategy","Rally","Oval","Updates"};
  for(int i=0;i<tabs.Length;i++){
   int k=i;var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(icons[i]),StrokeThickness=1.3,Width=17,Height=17,VerticalAlignment=VerticalAlignment.Center};
   var label=Text(labels[i],15,Muted,true);label.Margin=new Thickness(8,0,0,0);
   var b=ActionButton("",()=>Open(k));b.Content=Across(icon,label);Describe(b,labels[i]);
   b.Padding=new Thickness(4,14,4,14);b.Margin=new Thickness(0,0,20,0);b.BorderThickness=new Thickness(0,0,0,3);
   tabs[i]=b;nav.Children.Add(b);
  }
  body.Children.Add(nav);body.Children.Add(Divider());
 }
 internal void Open(int index){
  if(current==index)return;
  if(current>=0)body.Children.Remove(pages[current]);
  if(current==3){ovalSample.Source=null;ovalKey=null;}
  current=index;
  if(index==3)RenderOvalSample();
  if(pages[index]==null)pages[index]=UpdatesPage();
  pages[index].Margin=Gap(22);body.Children.Insert(3,pages[index]);
  for(int i=0;i<tabs.Length;i++){
   tabs[i].BorderBrush=i==index?Accent:Brushes.Transparent;
   var items=((StackPanel)tabs[i].Content).Children;
   ((System.Windows.Shapes.Path)items[0]).Stroke=((TextBlock)items[1]).Foreground=i==index?Accent:Muted;
  }
 }
 void LayoutColumns(bool narrow){
  compact=narrow;
  columns.ColumnDefinitions[0].Width=narrow?new GridLength(1,GridUnitType.Star):new GridLength(372);
  columns.ColumnDefinitions[1].Width=narrow?new GridLength(0):new GridLength(1,GridUnitType.Star);
  var right=(FrameworkElement)columns.Children[1];Grid.SetColumn(right,narrow?0:1);Grid.SetRow(right,narrow?1:0);
  right.Margin=narrow?Gap(18):new Thickness(18,0,0,0);
 }
 UIElement DriverPageContent(){
  var num=Field("Number",number);num.Margin=new Thickness(13,0,0,0);
  var names=Pair(Field("Driver name",driver),num);names.Margin=Gap(16);
  var select=new Grid();select.Children.Add(country);select.Children.Add(flag);
  var nationality=Field("Nationality",select);nationality.Margin=Gap(13);
  var sharing=Row("Share profile and theme","Apply to both DT8 and Waykron 7.",share);
  sharing.ToolTip="Turn off to use each dashboard’s own Dash Studio settings.";
  return Box(Stack(Heading("Driver profile"),names,nationality,Divider(19),sharing),Card,14,22,Line);
 }
 FrameworkElement DriverPage(){
  columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition());
  columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  columns.Children.Add(DriverPageContent());
  devices=new Selector(i=>{
   preview.Way=i==1;preview.Width=i==1?1024:1280;preview.Height=i==1?600:400;
   resolution.Text=i==1?"1024 × 600 px":"1280 × 400 px";preview.InvalidateVisual();
  },"DT8","Waykron 7");
  resolution.Text="1280 × 400 px";
  views=new Selector(i=>{preview.Race=i==1;preview.InvalidateVisual();},"Standby","Race");
  screen.Child=Box(preview,Brushes.Black,12,9);screen.MaxHeight=210;screen.Margin=new Thickness(0,7,0,7);screen.VerticalAlignment=VerticalAlignment.Center;
  screen.ToolTip="Sample dashboard data. Changes apply when saved with sharing enabled.";
  var dots=new DrawingBrush(new GeometryDrawing(Line,null,new EllipseGeometry(new Point(1,1),1,1))){
   ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,14,14),TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,14,14)};
  var stage=Box(screen,dots,0);stage.MinHeight=210;
  columns.Children.Add(Box(Stack(Pair(Heading("Live preview"),devices),stage,Pair(resolution,views)),Card,14,22,Line));
  LayoutColumns(false);
  for(int i=0;i<themes.Length;i++){
   int k=i;var item=ApexFuel.Themes[i];var colors=PreviewData.Sample.Colors[item.Key];
   var strips=new UniformGrid{Rows=1,Height=41};
   foreach(int j in new[]{0,2,4,7,8})strips.Children.Add(new Border{Background=Paint(colors[j])});
   ticks[i]=Text("✔",13,Accent,true);
   var name=Pair(Text(item.Label,13,White,true),ticks[i]);name.Margin=Gap(8);
   var button=ActionButton("",()=>{Theme(k);Changed();});button.Content=Stack(strips,name);
   Describe(button,item.Label);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   button.Padding=new Thickness(9);button.Margin=new Thickness(6,0,6,4);
   themes[i]=button;palettes.Children.Add(button);
  }
  var card=Box(Stack(Pair(Heading("Color theme"),Text(themes.Length+" palettes",13,Muted)),palettes),Card,14,22,Line);
  card.Margin=Gap(18);return Stack(columns,card);
 }
 void Theme(int index){
  for(int i=0;i<themes.Length;i++){
   themes[i].BorderBrush=i==index?Accent:Active;themes[i].Background=i==index?Paint("#1B2526"):Dark;
   themes[i].BorderThickness=new Thickness(i==index?2:1);themes[i].Padding=new Thickness(i==index?8:9);
   ticks[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
  }
  preview.Theme=ApexFuel.Themes[index].Key;preview.InvalidateVisual();
 }
 void RefreshFlag(){
  var choice=country.SelectedItem as Choice;if(choice==null)return;
  preview.Flag=flag.Source=PreviewData.Flag(choice.Key);RefreshPreview();
 }
 void RefreshPreview(){
  preview.Driver=driver.Text;preview.Number=number.Text;
  if(!preview.Race)preview.InvalidateVisual();
 }
 static StackPanel LitresField(TextBox input,string label){
  Describe(input,label);var unit=Text("L",13,Muted,true);unit.Margin=new Thickness(10,0,0,0);return Across(input,unit);
 }
 FrameworkElement FuelPage(){
  var info=Box(example,Paint("#1B2A36"),8,14);info.Margin=Gap(20);
  var history=Row("Keep fuel history","Use previous valid laps for the same car and track.",persist);
  history.ToolTip="Turning this off starts a fresh average and keeps saved laps on disk.";
  return Page("Fuel strategy","iRacing · DT8 and Waykron 7",history,Divider(),
   Row("Rolling average","How many valid laps to use for consumption.",laps),Divider(),
   Row("Low fuel warning","Set to zero to disable the alert.",LitresField(low,"Low fuel warning in litres")),Divider(),
   Row("Extra fuel reserve","Added to the TO ADD calculation.",LitresField(margin,"Extra fuel reserve in litres")),Divider(),info);
 }
 static bool Litres(string input,out double value){
  return double.TryParse(input.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)&&value>=0&&value<=200;
 }
 void FuelExample(){
  double reserve;
  example.Text=Litres(margin.Text,out reserve)?"Example at 2.7 L/lap  •  10 laps left  •  14 L in tank     →     TO ADD  +"+(13+reserve).ToString("F2")+" L":"Enter a reserve between 0 and 200 L.";
 }
 FrameworkElement RallyPage(){
  var fields=new UniformGrid{Columns=2,Margin=Gap(16)};
  var left=Field("Color palette",scheme);left.Margin=new Thickness(0,0,14,0);
  fields.Children.Add(left);fields.Children.Add(Field("RPM layout",layout));
  var sample=new Viewbox{Child=lights,MaxHeight=170,Margin=new Thickness(0,10,0,10)};
  rallyDevice=new Selector(i=>{
   lights.Way=i==1;lights.Width=i==1?1024:1280;lights.Height=i==1?600:400;lights.InvalidateVisual();
  },"DT8","Waykron 7");
  var tools=Pair(Text("RPM preview",15,White,true),rallyDevice);tools.Margin=Gap(12);
  percent.Margin=new Thickness(15,0,0,0);percent.Width=80;
  Describe(rpm,"Preview RPM percentage");modeNote.Margin=Gap(6);
  rpm.ValueChanged+=delegate{RenderShift();};
  scheme.SelectionChanged+=delegate{if(!loading){RenderShift();Changed();}};
  layout.SelectionChanged+=delegate{if(!loading){RenderShift();Changed();}};
  return Page("Rally","EA SPORTS WRC · DiRT Rally 2.0",fields,Row("Shift alert",null,shift),Divider(),
   tools,sample,Pair(rpm,percent),modeNote,Divider(14),
   Row("Countdown and GO","Map RallyCountdown in Controls and events. Press at the five-second call. GO follows the game clock.",start),Divider(),
   Row("Split differences","Compare WRC sectors or DiRT 1 km checkpoints with your best this session.",splits));
 }
 void RenderShift(){
  if(layout.SelectedIndex<0||scheme.SelectedIndex<0)return;
  lights.Layout=layout.SelectedIndex;lights.Scheme=scheme.SelectedIndex;
  lights.Level=(int)(rpm.Value-70)/5;lights.Mode=shift.Index;
  percent.Text=rpm.Value.ToString("0")+"% RPM";
  modeNote.Text=shift.Index==2?"Flash alternates red and black at redline. Preview paused.":"Move the slider to preview the lights. Shift alert starts at 100%.";
  lights.InvalidateVisual();
 }
 internal readonly TextBox ovalRed=new TextBox{Width=116},ovalShift=new TextBox{Width=116},
  ovalLimit=new TextBox{Width=116},ovalMargin=new TextBox{Width=116};
 internal Selector ovalUnits;
 internal readonly ComboBox ovalTheme=new ComboBox{Width=196,ItemsSource=ApexFuel.Themes,SelectedValuePath="Key",Padding=new Thickness(12,0,24,0)};
 readonly UniformGrid ovalSwatches=new UniformGrid{Rows=1,Height=17,Width=196,Margin=Gap(5)};
 internal readonly Image ovalSample=new Image{Stretch=Stretch.Uniform,Height=232};
 internal Selector ovalDevice;
 string ovalKey;
 void RenderOvalSample(){
  var choice=ovalTheme.SelectedItem as Choice;
  if(current!=3||choice==null)return;
  var key=(ovalDevice.Index==0?"DT8_":"Way_")+choice.Key;
  if(key==ovalKey)return;
  ovalSample.Height=ovalDevice.Index==0?232:300;
  ovalSample.Source=PreviewData.Oval(key);
  ovalKey=key;
 }
 void RenderOvalTheme(){
  var choice=ovalTheme.SelectedItem as Choice;
  if(choice==null)return;
  RenderOvalSample();
  ovalSwatches.Children.Clear();
  var colors=PreviewData.Sample.Colors[choice.Key];
  foreach(int i in new[]{0,2,4,7,8})ovalSwatches.Children.Add(new Border{Background=Paint(colors[i])});
 }
 readonly TextBlock limitUnit=Text("",13,Muted),marginUnit=Text("",13,Muted);
 bool imperial;
 static bool OvalNumber(string s,out double value){
  return double.TryParse(s.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value);
 }
 void ShowUnits(bool useMiles){
  imperial=useMiles;
  limitUnit.Text=marginUnit.Text=useMiles?" mph":" km/h";
  limitUnit.Width=marginUnit.Width=46;
 }
 void ChangeUnits(int index){
  bool miles=index==1;
  if(miles==imperial)return;
  double l,m;
  if(!OvalNumber(ovalLimit.Text,out l)||!OvalNumber(ovalMargin.Text,out m)){
   ovalUnits.Select(imperial?1:0);
   status.Text="Enter numeric pit values before changing units.";status.Foreground=Brushes.Salmon;return;
  }
  double factor=miles?1/1.609344:1.609344;
  ovalLimit.Text=(l*factor).ToString("0.##");
  ovalMargin.Text=(m*factor).ToString("0.##");
  ShowUnits(miles);Changed();
 }
 FrameworkElement OvalPage(){
  ovalDevice=new Selector(i=>RenderOvalSample(),"DT8","Waykron 7");
  Describe(ovalSample,"Oval color theme preview with sample race data");
  RenderOptions.SetBitmapScalingMode(ovalSample,BitmapScalingMode.HighQuality);
  var tools=Pair(Stack(Text("Theme preview",15,White,true),Text("Sample race data in metric units",13,Muted)),ovalDevice);
  var stage=Box(ovalSample,Dark,10,10);
  stage.Margin=new Thickness(0,10,0,16);
  Describe(ovalTheme,"Oval color theme");
  ovalTheme.SelectionChanged+=delegate{RenderOvalTheme();Changed();};
  ovalUnits=new Selector(ChangeUnits,"Metric","Imperial");
  foreach(var box in new[]{ovalRed,ovalShift,ovalLimit,ovalMargin})box.TextChanged+=delegate{Changed();};
  Describe(ovalLimit,"Posted pit speed override");Describe(ovalMargin,"Pit speed buffer");
  return Page("Oval","iRacing · Apex Oval DT8 and Waykron 7",
   Row("Color theme","Independent of the road dashboard. Caution and overspeed colors stay fixed.",Stack(ovalTheme,ovalSwatches)),tools,stage,Divider(),
   Row("Display units","Speed, temperatures, oil pressure and pit distance. Fuel stays in litres.",ovalUnits),Divider(),
   Row("Redline RPM","0 uses the car redline. The dial automatically scales to 9,000 or 10,000 RPM.",ovalRed),Divider(),
   Row("Shift cue RPM","0 uses the car shift lights. An override sets the marker and SHIFT alert.",ovalShift),Divider(),
   Row("Pit speed limit","0 uses the track limit. Clear overrides when changing tracks.",Across(ovalLimit,limitUnit)),Divider(),
   Row("Target buffer","Subtract this amount from the posted limit. Default is 2 mph.",Across(ovalMargin,marginUnit)),Divider(),
   Box(Text("These overrides apply to both Oval dashboards and persist across cars and tracks. The pit guide only displays speed. It never controls the car.",14,Muted),Dark,8,14));
 }
 void ReadOval(Profile next){
  int red,shiftAt;double limit,buffer;
  if(!int.TryParse(ovalRed.Text,out red)||!int.TryParse(ovalShift.Text,out shiftAt)||
     !OvalNumber(ovalLimit.Text,out limit)||!OvalNumber(ovalMargin.Text,out buffer))
   throw new ArgumentException("Enter whole RPM values and numeric pit speeds. Use 0 for automatic overrides.");
  next.OvalTheme=(string)ovalTheme.SelectedValue;next.OvalRedline=red;next.OvalShift=shiftAt;next.OvalImperial=imperial;
  next.OvalLimitKmh=limit*(imperial?1.609344:1);next.OvalMarginKmh=buffer*(imperial?1.609344:1);
  next.ValidateOval();
 }
 internal static string LastChecked(DateTime utc){
  return utc==DateTime.MinValue?"":"\nLast checked "+utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture);
 }
 FrameworkElement UpdatesPage(){
  var service=plugin.updates;
  var automatic=new CheckBox();var beta=new CheckBox();
  var check=ActionButton("Check now",()=>service.Check(true));
  var review=ActionButton("Review updates",()=>service.Review());review.Margin=new Thickness(8,0,0,0);
  var line=Text("",15,White,true);var versionList=Stack();
  var actions=new WrapPanel{MaxWidth=325};actions.Children.Add(check);actions.Children.Add(review);
  var row=Pair(line,actions);row.Margin=new Thickness(0,20,0,20);
  var page=Page("Updates","Review anytime. End the game or switch Replay to Live before downloading. Setup can restart SimHub for you.",row,Divider(),versionList,
   Row("Automatic checks","Every 24 hours while no game is running.",automatic),Divider(),
   Row("Include beta releases",null,beta),Divider(),Text("These options save immediately. Setup always asks before installing.",13,Muted));

  Action sync=delegate{
   review.Visibility=service!=null&&service.Available!=null?Visibility.Visible:Visibility.Collapsed;
   review.IsEnabled=check.IsEnabled=service!=null&&!service.Busy;
   beta.IsEnabled=automatic.IsEnabled=service!=null;
   if(service==null){line.Text="Update service unavailable.";return;}
   beta.IsChecked=service.Prefs.Beta;automatic.IsChecked=service.Prefs.Automatic;
   line.Text=service.Status+LastChecked(service.Prefs.CheckedUtc);
  };
  RoutedEventHandler change=delegate{service.Options(automatic.IsChecked==true,beta.IsChecked==true);};
  automatic.Click+=change;beta.Click+=change;
  page.Loaded+=delegate{if(service!=null)service.Changed+=sync;sync();};
  page.Unloaded+=delegate{if(service!=null)service.Changed-=sync;};
  sync();
  System.Threading.Tasks.Task.Run(()=>{
   string warning;var versions=UpdateService.Installed(AppDomain.CurrentDomain.BaseDirectory,out warning);
   Dispatcher.BeginInvoke(new Action(()=>{
    foreach(int i in new[]{4,0,1,2,3,5,6}){
     var v=versions[i];var item=Pair(Text(i==4?"Apex Dashboard":UpdateService.Names[i]),Badge(v==null?"Unavailable":"v"+v.ToString(i==4||v.Build!=0?3:2)));
     item.Margin=Gap(12);versionList.Children.Add(item);
    }
    if(warning.Length>0)versionList.Children.Add(Text(warning,13,Brushes.Salmon));
   }));
  });
  return page;
 }
 void Changed(){
  if(loading)return;
  status.Foreground=Muted;
  status.Text=plugin.warning!=""?plugin.warning:share.IsChecked==true?"Unsaved changes":"Unsaved changes · Each display will use its Dash Studio profile.";
 }
 internal void Restore(){
  loading=true;
  var p=plugin.settings;
  driver.Text=p.DriverName;number.Text=p.DriverNumber;country.SelectedValue=p.Country;share.IsChecked=p.Shared;
  Theme(Array.FindIndex(ApexFuel.Themes,t=>t.Key==p.Theme));
  laps.SelectedIndex=p.Laps-1;low.Text=p.Low.ToString();margin.Text=p.Margin.ToString();persist.IsChecked=p.Persistent;
  ovalTheme.SelectedValue=p.OvalTheme;ShowUnits(p.OvalImperial);ovalUnits.Select(imperial?1:0);
  ovalRed.Text=p.OvalRedline.ToString();ovalShift.Text=p.OvalShift.ToString();
  ovalLimit.Text=(p.OvalLimitKmh/(imperial?1.609344:1)).ToString("0.##");
  ovalMargin.Text=(p.OvalMarginKmh/(imperial?1.609344:1)).ToString("0.##");
  layout.SelectedIndex=p.RallyLayout;scheme.SelectedIndex=p.RallyPalette;
  shift.Select(p.RallyShift);RenderShift();start.IsChecked=p.RallyStart;splits.IsChecked=p.RallySplits;
  status.Text=plugin.warning!=""?plugin.warning:"Preview uses sample race data.";
  status.Foreground=plugin.warning!=""?Brushes.Salmon:Muted;loading=false;
 }
 void Save(){
  try{
   double warning,reserve;
   if(!Litres(low.Text,out warning)||!Litres(margin.Text,out reserve)){
    Open(1);throw new ArgumentException("Use 0 to 200 litres for the warning and reserve.");
   }
   var next=new Profile{Shared=share.IsChecked==true,DriverName=driver.Text,DriverNumber=number.Text.Trim(),
    Country=(string)country.SelectedValue,Theme=preview.Theme,Persistent=persist.IsChecked==true,
    RallyLayout=layout.SelectedIndex,RallyPalette=scheme.SelectedIndex,
    RallyShift=shift.Index,RallyStart=start.IsChecked==true,RallySplits=splits.IsChecked==true,
    Laps=laps.SelectedIndex+1,Low=warning,Margin=reserve};
   try{ReadOval(next);}catch(ArgumentException){Open(3);throw;}
   try{next.Validate();}catch(ArgumentException){Open(0);throw;}
   next.Save(plugin.configPath);plugin.settings=next;plugin.warning="";
   status.Text="Settings saved.";status.Foreground=Accent;
  }catch(Exception e){status.Text=e.Message;status.Foreground=Brushes.Salmon;}
 }
}
}
