using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

class TestFlow {
    static void Assert(bool ok){if(!ok)throw new Exception("Update flow failed");}
    static void Scenario(bool open,bool stuck,bool fail,bool race,string expected){
        string events="";
        try{
            Setup.ApplyUpdate(()=>open,delegate{events+="exit ";open=stuck;},delegate{
                events+="install ";if(fail)throw new IOException("write failed");
            },delegate{events+="restart ";},step=>{
                if(race&&step==Setup.Phase.Installing)open=true;
            },0).GetAwaiter().GetResult();
            Assert(!stuck&&!fail&&!race);
        }catch(IOException){Assert(stuck||fail||race);}
        Assert(events==expected);
    }
    [STAThread] static void Main(){
        Scenario(true,false,false,false,"exit install restart ");
        Scenario(false,false,false,false,"install ");
        Scenario(true,true,false,false,"exit ");
        Scenario(true,false,true,false,"exit install ");
        Scenario(true,false,false,true,"exit ");
        // Allow the host to remain open briefly while it finishes saving.
        int polls=0;
        Setup.ApplyUpdate(()=>++polls<3,delegate{},delegate{Assert(polls>=4);},delegate{},
            step=>{},2000).GetAwaiter().GetResult();
        Assert(polls==5);
        Application.EnableVisualStyles();
        string signal=@"Local\ApexTest-"+Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable("APEX_SESSION_EVENT",signal);
        using(var game=new EventWaitHandle(true,EventResetMode.ManualReset,signal))
        using(var form=new Setup.UpdateForm(Path.GetTempPath(),112)){
            Button apply=null;
            foreach(Control c in form.Controls)if(c is Button&&c.Text.StartsWith("Update"))apply=(Button)c;
            Assert(form.Selection()==112&&!apply.Enabled);
            game.Reset();
            foreach(Control c in form.Controls)if(c is CheckBox)((CheckBox)c).Checked=false;
            Assert(form.Selection()==0&&!apply.Enabled);
            foreach(Control c in form.Controls)if(c is CheckBox)((CheckBox)c).Checked=true;
            Assert(form.Selection()==112&&apply.Enabled);
            var folder=Environment.GetEnvironmentVariable("APEX_RENDER");
            if(folder!=null)using(var image=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
                using(var g=Graphics.FromImage(image))g.Clear(form.BackColor);
                foreach(Control c in form.Controls)c.DrawToBitmap(image,c.Bounds);
                image.Save(Path.Combine(folder,"UpdateSetup.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        Console.WriteLine("Exit, restart, idle install, timeout, failure, reopen race, selection and session guard passed.");
    }
}
