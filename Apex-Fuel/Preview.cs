using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;

namespace Apex {
internal sealed class PreviewData {
 internal sealed class Band {
  public int X{get;set;} public int Y{get;set;} public int W{get;set;} public int H{get;set;}
  public int Step{get;set;}
 }
 public Band[][] RallyDT{get;set;} public Band[][] RallyWay{get;set;}
 internal sealed class Cell {
  public double X{get;set;} public double Y{get;set;} public double W{get;set;} public double H{get;set;}
  public string Text{get;set;} public double Size{get;set;} public bool Left{get;set;} public bool Right{get;set;} public bool Inline{get;set;}
  public string Ink{get;set;} public string Fill{get;set;}
 }
 public Dictionary<string,string[]> Colors{get;set;}
 public Cell[] DT{get;set;} public Cell[] Way{get;set;}
 internal static readonly PreviewData Sample=Read();
 static PreviewData Read(){
  using(var reader=new StreamReader(typeof(PreviewData).Assembly.GetManifestResourceStream("Preview")))
   return JsonConvert.DeserializeObject<PreviewData>(reader.ReadToEnd(),new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None});
 }
 internal static BitmapSource Oval(string key){
  using(var input=typeof(PreviewData).Assembly.GetManifestResourceStream("Oval_"+key)){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.StreamSource=input;image.EndInit();image.Freeze();return image;
  }
 }
 internal static BitmapSource Flag(string key){
  using(var input=typeof(PreviewData).Assembly.GetManifestResourceStream("Flag_"+key)){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.StreamSource=input;image.DecodePixelWidth=160;image.EndInit();image.Freeze();return image;
  }
 }
 internal static Brush Paint(string hex){
  var brush=(Brush)new BrushConverter().ConvertFromInvariantString(hex);brush.Freeze();return brush;
 }
}

// A retained drawing scales with the panel. No timer or game data subscriptions.
internal sealed class DashPreview : FrameworkElement {
 readonly Typeface font=new Typeface(new FontFamily("Apex Display, Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
 readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
 string[] palette;
 internal string Driver,Number,Theme;
 internal bool Race,Way;
 internal int Layout=-1,Scheme,Level,Mode;
 void DrawLights(DrawingContext dc){
  var colors=RallyStyles.All.Colors[Scheme];
  bool full=Level==6&&(Mode!=0||Layout!=0);
  dc.DrawRectangle(full?ColorOf(Mode==0?colors[5]:"#CC0000"):Brushes.Black,null,new Rect(0,0,Width,Height));
  if(!full){
   var data=PreviewData.Sample;
   foreach(var band in (Way?data.RallyWay:data.RallyDT)[Layout])
    if(Layout==0||Level>band.Step)dc.DrawRectangle(Level>band.Step?ColorOf(colors[band.Step]):Brushes.Black,null,new Rect(band.X,band.Y,band.W,band.H));
  }
  double rail=Layout==4?Math.Round(Height*.13):0,edge=Layout==5?Math.Round(Height*.063):0;
  double speed=Way?104:72;
  const string ink="#F7FBFF";
  Label(dc,"2:12.23",0,rail+edge,Width,Way?100:68,Way?70:52,ink);
  Label(dc,"4",0,rail,Width,Height-rail,(Way?500:330)*(Layout>=4 ? .81 : 1),ink);
  Label(dc,"126",0,Height-speed-edge,Width,speed,Way?88:62,ink);
 }
 internal ImageSource Flag;
 internal int Draws;
 Brush ColorOf(string key){
  int index;
  if(int.TryParse(key,out index))key=palette[index];
  Brush b;
  if(!brushes.TryGetValue(key,out b))brushes[key]=b=PreviewData.Paint(key);
  return b;
 }
 void Label(DrawingContext dc,string text,double x,double y,double w,double h,double size,string ink,bool left=false,bool right=false,bool inline=false){
  if(string.IsNullOrEmpty(text)||size<=0||w<=8)return;
  var t=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,ColorOf(ink),1.0);
  if(t.Width>w-8)t.SetFontSize(size*(w-8)/t.Width);
  double top=t.Height+t.OverhangAfter-t.Extent;
  var origin=new Point(right?x+w-t.Width:left?x+(inline?0:10):x+(w-t.Width)/2,y+(left&&!inline?7:(h-t.Extent)/2)-top);
  if(Layout==1){
   // Center Out is the only preview with colored bands behind the text.
   dc.DrawGeometry(null,new Pen(Brushes.Black,size>100?8:4),t.BuildGeometry(origin));
  }
  dc.DrawText(t,origin);
 }
 protected override void OnRender(DrawingContext dc){
  if(Layout>=0){Draws++;DrawLights(dc);return;}
  if(Theme==null)return;
  Draws++;
  var data=PreviewData.Sample;
  palette=data.Colors[Theme];
  double w=Way?1024:1280,h=Way?600:400;
  dc.DrawRectangle(ColorOf("0"),null,new Rect(0,0,w,h));
  if(Race){
   foreach(var c in Way?data.Way:data.DT){
    if(c.Fill!="Transparent")dc.DrawRectangle(ColorOf(c.Fill),null,new Rect(c.X,c.Y,c.W,c.H));
    Label(dc,c.Text,c.X,c.Y,c.W,c.H,c.Size,c.Ink,c.Left,c.Right,c.Inline);
   }
   return;
  }
  double nw=Way?190:156,hh=Way?160:72;
  dc.DrawRectangle(ColorOf("7"),null,new Rect(0,0,nw,hh));
  Label(dc,string.IsNullOrEmpty(Number)?"00":Number,0,0,nw,hh,Way?112:54,"0");
  string header=Theme=="carbon"?"#191A1C":Theme=="arctic"?"#0A1C34":Theme=="british"?"#0A2521":Theme=="white"?"#1A2129":"#111921";
  dc.DrawRectangle(ColorOf(header),null,new Rect(nw+4,0,w-nw-4,hh));
  Label(dc,string.IsNullOrWhiteSpace(Driver)?"DRIVER NAME":Driver,nw+4,0,w-2*(nw+4),hh,Way?78:48,"6");
  if(Flag!=null)dc.DrawImage(Flag,Way?new Rect(842,20,160,120):new Rect(1162,6,80,60));
  Label(dc,"19:35",0,hh+4,w,h-hh-96,Way?216:156,"6");
  int[] edges=Way?new[]{0,344,480,606,850,1028}:new[]{0,432,600,752,1060,1284};
  string[] captions={"LAST RACE","FINISH","LAPS","BEST LAP","INCIDENTS"},values={"Spa-Francorchamps","P4","18","2:17.384","3x"};
  for(int i=0;i<5;i++){
   int x=edges[i],a=edges[i+1]-x-4;
   dc.DrawRectangle(ColorOf("1"),null,new Rect(x,h-86,a,86));
   Label(dc,captions[i],x,h-86,a,31,Way?18:20,"4");
   Label(dc,values[i],x,h-55,a,55,i==0?(Way?30:37):(Way?41:44),i==1?"7":i==4?"#FFBB59":"6");
  }
 }
}
}
