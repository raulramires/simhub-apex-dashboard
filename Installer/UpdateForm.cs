using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static partial class Setup {
    internal enum Phase { Closing, Installing, Starting }
    // Only the confirmed selection reaches this path. Never terminate a process.
    internal static async Task ApplyUpdate(Func<bool> running, Action exit, Action install,
        Action reopen, Action<Phase> step, int timeoutMs) {
        bool restart=running();
        if(restart){
            step(Phase.Closing);
            exit();
            var timer=Stopwatch.StartNew();
            while(running()){
                if(timer.ElapsedMilliseconds>=timeoutMs)
                    throw new IOException("SimHub is still open. Check for a save prompt, then try again. No files were changed.");
                await Task.Delay(250);
            }
        }
        step(Phase.Installing);
        await Task.Run(delegate{
            if(running())throw new IOException("SimHub reopened. No files were changed. Try again from the Updates tab.");
            install();
        });
        if(restart&&!running()){
            step(Phase.Starting);
            reopen();
        }
    }

    static void StartSimHub(string exe,string arguments){
        var start=new ProcessStartInfo(exe,arguments){
            WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false
        };
        start.EnvironmentVariables.Remove("APEX_SESSION_EVENT");
        using(var process=Process.Start(start)){
            if(process==null)throw new IOException("Windows could not start SimHub.");
        }
    }
    static void RequestExit(string exe){
        var processes=Process.GetProcessesByName("SimHubWPF");
        try{
            if(processes.Length!=1||!String.Equals(processes[0].MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Setup could not identify a single matching SimHub instance. No files were changed.");
            StartSimHub(exe,"-exit");
        }finally{foreach(var p in processes)p.Dispose();}
    }

    internal sealed class UpdateForm : Form {
        static readonly Color Accent=Color.FromArgb(205,255,56),Ink=Color.FromArgb(9,17,24),
            Card=Color.FromArgb(20,31,41),Muted=Color.FromArgb(173,193,208);
        readonly CheckBox[] options=new CheckBox[7];
        readonly Label title,note,details;
        readonly Panel[] stages=new Panel[3];
        readonly Button apply,cancel;
        readonly string home;
        readonly EventWaitHandle session;
        readonly System.Windows.Forms.Timer poll=new System.Windows.Forms.Timer{Interval=500};
        bool busy,finished;
        Label Line(string text,int y,int h,float size,Color color,bool bold=false){
            var label=new Label{Text=text,Left=28,Top=y,Width=504,Height=h,ForeColor=color,
                Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),
                TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
            Controls.Add(label);return label;
        }
        Button ActionButton(string text,int x,int y,int w,bool primary){
            var button=new Button{Left=x,Top=y,Width=w,Height=44,FlatStyle=FlatStyle.Flat,Text=text,
                ForeColor=primary?Ink:Color.White,BackColor=primary?Accent:Card,
                Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand};
            button.FlatAppearance.BorderSize=0;Controls.Add(button);return button;
        }
        internal UpdateForm(string dir,int mask){
            home=Path.GetFullPath(dir);
            Text="Apex Dashboard updates";StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
            AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
            Font=new Font("Segoe UI",10);BackColor=Ink;ForeColor=Color.White;
            AutoScroll=true;
            Line("APEX   /   SETUP",20,26,10,Accent,true);
            title=Line("Choose updates",48,44,18,Color.White,true);
            details=Line("Setup also installs or verifies Apex Display Bold for this Windows user.",94,38,10,Muted);
            for(int i=0;i<stages.Length;i++){
                stages[i]=new Panel{Left=28+i*170,Top=137,Width=164,Height=4,BackColor=Card};
                Controls.Add(stages[i]);
            }
            int y=158;
            for(int i=0;i<options.Length;i++){
                if((mask&(1<<i))==0)continue;
                var box=new CheckBox{Left=28,Top=y,Width=504,Height=40,Checked=true,
                    Padding=new Padding(14,0,0,0),Text="   "+(DashNames[i]??"Apex Dashboard plugin"),
                    BackColor=Card,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
                options[i]=box;Controls.Add(box);y+=42;
                box.CheckedChanged+=delegate{RefreshChoice();};
            }
            note=Line("",y+10,98,10,Muted);
            apply=ActionButton("Update and restart SimHub",264,y+122,268,true);
            cancel=ActionButton("Cancel",28,y+122,114,false);
            ClientSize=new Size(560,y+194);
            cancel.Click+=delegate{Close();};CancelButton=cancel;
            apply.Click+=InstallSelection;
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
            var signal=Environment.GetEnvironmentVariable("APEX_SESSION_EVENT");
            if(!String.IsNullOrEmpty(signal)){
                try{session=EventWaitHandle.OpenExisting(signal);}
                catch(WaitHandleCannotBeOpenedException){if(Running()){Finish(false,"The update session expired. Check again in SimHub.");return;}}
            }
            RefreshChoice();
            if(session!=null){
                poll.Tick+=delegate{if(blocked!=session.WaitOne(0))RefreshChoice();};
                poll.Start();
            }
        }
        bool blocked;
        internal int Selection(){
            int mask=0;
            for(int i=0;i<options.Length;i++)if(options[i]!=null&&options[i].Checked)mask|=1<<i;
            return mask;
        }
        void RefreshChoice(){
            if(busy||finished)return;
            blocked=session!=null&&session.WaitOne(0);
            int mask=Selection();
            apply.Enabled=mask!=0&&!blocked;
            note.ForeColor=blocked?Color.Gold:Muted;
            note.Text=blocked?"End the game or switch Replay to Live to continue.":
                mask==0?"Select at least one update.":
                "Save your work first. Setup closes SimHub, backs up the selected files, installs the updates and reopens SimHub.\n"+
                ((mask&~16)!=0?"Local layout edits will be replaced. ":"")+"Profiles and device assignments stay in place.";
        }
        async void InstallSelection(object sender,EventArgs e){
            if(busy||finished)return;
            RefreshChoice();
            if(!apply.Enabled)return;
            poll.Stop();busy=true;
            int mask=Selection();
            Func<int,bool> selected=i=>(mask&(1<<i))!=0;
            foreach(var box in options)if(box!=null)box.Enabled=false;
            apply.Enabled=cancel.Enabled=false;apply.Text="Updating…";
            note.Text="Keep this window open. Setup will handle the remaining steps.";
            details.Text="Please wait while Setup updates the selected components.";
            string exe=Path.Combine(home,"SimHubWPF.exe"),backup=null;
            bool launched=false;
            try{
                await ApplyUpdate(Running,delegate{
                    if(session!=null&&session.WaitOne(0))throw new IOException("A game or replay started. No files were changed.");
                    RequestExit(exe);
                },delegate{
                    backup=InstallCore(home,selected(0),selected(1),selected(2),selected(3),selected(4),selected(5),selected(6),true,FontInstall);
                },delegate{StartSimHub(exe,"");launched=true;},step=>{
                    int stage=(int)step+1;
                    title.Text=new[]{"Closing SimHub","Backing up and installing","Starting SimHub"}[stage-1];
                    details.Text="Step "+stage+" of 3";
                    for(int i=0;i<stages.Length;i++)stages[i].BackColor=i<stage?Accent:Card;
                },45000);
                Finish(true,"Backup folder\n"+backup);
                if(launched){
                    details.Text="SimHub is starting. This window will close automatically.";
                    await Task.Delay(3500);
                    if(!IsDisposed)Close();
                }
            }catch(Exception ex){
                Finish(backup!=null,backup==null?ex.Message:"Open SimHub manually. "+ex.Message+"\nBackup folder\n"+backup);
            }
        }
        void Finish(bool ok,string message){
            poll.Stop();busy=false;finished=true;
            title.Text=ok?"Update complete":"Update stopped";
            title.ForeColor=ok?Accent:Color.FromArgb(255,170,92);
            details.Text=ok?"Selected components installed.":"Check the details below before trying again.";
            if(ok)foreach(var bar in stages)bar.BackColor=Accent;
            note.Text=message;note.AutoEllipsis=true;
            apply.Visible=false;cancel.Text="Done";cancel.Enabled=true;
            var tip=new ToolTip{AutoPopDelay=20000};tip.SetToolTip(note,message);
            Disposed+=delegate{tip.Dispose();};
        }
        protected override void Dispose(bool disposing){
            if(disposing){poll.Dispose();if(session!=null)session.Dispose();}
            base.Dispose(disposing);
        }
    }
}
