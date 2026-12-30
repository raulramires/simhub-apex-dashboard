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
 static void Run(){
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
  var save=(Button)body.Children[11];
  save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Console.WriteLine(((TextBlock)body.Children[12]).Text);
  var p=Profile.Load(plugin.configPath);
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
