"""Build the two Apex Rally packages from the matching Apex standby templates."""
import json
import uuid
import zipfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
MODEL = 'SimHub.Plugins.OutputPlugins.GraphicalDash.Models.'
RPM = """var reached=$prop('CarSettings_RPMRedLineReached');
var limit=Number($prop('CarSettings_RedLineRPM'));
var rpm=Number($prop('Rpms'));
var pct=limit>0 && rpm>0 && isFinite(limit) && isFinite(rpm)?rpm*100/limit:0;
if(pct>=100 || reached===true || reached===1 || reached==='1' || reached==='True' || reached==='true'){
 var mode=Number($prop('ApexFuel.RallyShiftMode'));
 if(mode===2)return Math.floor(Date.now()/300)%2?7:0;
 return mode===1?7:6;
}
return pct>=95?5:pct>=90?4:pct>=85?3:pct>=80?2:pct>=75?1:0;"""
# -1 = other games, 0 = normal DiRT stage, 1 = marshal reminder, 2 = stationary or frozen finish.
# Keep all post-finish work out of the normal driving path.
FINISH = """if($prop('DataCorePlugin.CurrentGame')!=='CodemastersDirtRally2'){root.active=false;return -1;}
if(!(Number($prop('DataCorePlugin.GameRawData.CompletedLapsInRace'))>=1)){
 root.active=false;
 return 0;
}
var len=Number($prop('DataCorePlugin.GameRawData.TrackLength'));
var m=Number($prop('DataCorePlugin.GameRawData.LapDistance'));
var lap=Number($prop('DataCorePlugin.GameRawData.LapTime'));
if(lap>0 || (len>100 && m>0 && m<len-50) || $prop('ApexFuel.RallyStart')){
 root.active=false;
 return 0;
}
var stamp=Number($prop('DataCorePlugin.GameRawData.Time'));
var now=Date.now();
var rawSpeed=$prop('SpeedKmh');
var speed=rawSpeed==null || rawSpeed==='' ? -1 : Number(rawSpeed);
if(!isFinite(stamp))stamp=0;
if(!root.active || stamp<root.stamp || now<root.changed){
 root.stopped=false;
 root.changed=now;
 root.active=true;
}
if(stamp!==root.stamp || speed!==root.speed){
 root.changed=now;
 root.stamp=stamp;
 root.speed=speed;
}
if(speed<=1 && speed>=0)root.stopped=true;
return root.stopped || !(speed>1) || now-root.changed>=400 ? 2 : 1;"""

# Prefer the game's completed time. Never infer penalties from speed or distance.
TIMER = """var state=Number($prop('variable.StageFinish'));
var done=state>0;
var live=done?null:$prop('CurrentLapTime');
var t=live==null?0:timespantoseconds(live);
if(!(t>=0 && t<86400))t=0;
if(done){
 var result=Number($prop('DataCorePlugin.GameRawData.PreviousLapTime'));
 if(!root.done)root.reported=0;
 if(result>0 && result<86400)root.reported=result;
 t=root.reported || root.finish;
 if(!(t>0))return '--:--.--';
}else if(state===0){
 var len=Number($prop('DataCorePlugin.GameRawData.TrackLength'));
 var m=Number($prop('DataCorePlugin.GameRawData.LapDistance'));
 if(root.done || (len>0 && len!==root.len)){
  root.finish=0;
  root.len=len;
 }
 if(t>0){
  root.finish=0;
  root.beyond=false;
  if(len>100 && m>=len-50 && m<=len+200){
   root.finish=t;
   root.reported=0;
   root.stage=$prop('TrackNameWithConfig');
  }
 }else if(root.finish>0){
  var stage=$prop('TrackNameWithConfig');
  if((stage && root.stage && stage!==root.stage) || (m>0 && m<root.len-50) ||
     (root.beyond && m<=0 && len>0) || $prop('ApexFuel.RallyStart')){
   root.finish=0;
  }else{
   if(m>=root.len-50)root.beyond=true;
   // Without a completion flag accept only a result close to the crossing.
   var previous=Number($prop('DataCorePlugin.GameRawData.PreviousLapTime'));
   if(previous>=root.finish && previous-root.finish<2)root.reported=previous;
   t=root.reported || root.finish;
  }
 }
}else root.finish=0;
root.done=done;
var cs=Math.floor(t*100+0.000001);
if(root.cs!==cs){
 root.cs=cs;
 root.text=Math.floor(cs/6000)+':'+('0'+Math.floor(cs/100)%60).slice(-2)+'.'+('0'+cs%100).slice(-2);
}
return root.text;"""
BLACK='#FF000000'
STYLES=json.loads((ROOT/'Rally/Styles.json').read_bytes())
COLORS=STYLES['Colors'][0]
LAYOUT="""var v=$prop('ApexFuel.RallyLayout');
return v!=null && v!=='' && v!==false && v>=0 && v<6 ? Number(v) : -1;"""

def geometry(w,h,layout):
    # Static rectangles, stored as [RPM step, x, y, width, height].
    if layout==0:
        # Six nested bands preserve the original drawing cost and black center.
        for j in range(6):
            a=round((428 if w==1280 else 342)*j/5)
            yield [j,a,0,w-2*a,h]
        return
    for j in range(5):
        if layout==1:
            a,b=round(w*j/10),round(w*(j+1)/10)
            x,y,d,t=w//2-b,0,b-a,h
        elif layout==2:
            x,y,d,t=0,h*(4-j)//5,round(w*.185),h//5
        elif layout==3:
            a=int(w*.065)
            x,y,d,t=j*a+4,5,a-8,h-10
        elif layout==4:
            a,b=round(w*j/10),round(w*(j+1)/10)
            x,y,d,t=a+3,0,b-a-6,round(h*.13)
        else:
            a,b=round(w*j/10),round(w*(j+1)/10)
            edge=round(h*.063)
            for top in (0,h-edge):
                for left in (a,w-b):
                    yield [j,left,top,b-a,edge]
            # Keep the corners owned by the horizontal strips.
            y=max(edge,h*(4-j)//5)
            x,d,t=0,edge,min(h-edge,h*(5-j)//5)-y
        for left in (x,w-x-d):
            yield [j,left,y,d,t]

def paint(step):
    return f"if([variable.RallyLayout]<0,'{COLORS[step]}',[ApexFuel.RallyColor{step}])"

def lights(w,h):
    for layout,label in enumerate(STYLES['Layouts']):
        children=[]
        for j,x,y,d,t in geometry(w,h,layout):
            band=item('Rectangle',f'RPM {75+j*5}% {len(children)+1}',x,y,d,t)
            band.update(BackgroundColor=BLACK,Bindings={'BackgroundColor':native(
                f"if([variable.RallyShift]>{j},{paint(j)},'{BLACK}')")})
            children.append(band)
        visible='[variable.RallyLayout]<=0' if layout==0 else f'[variable.RallyLayout]={layout}'
        yield {'$type':MODEL+'Layer, SimHub.Plugins','Group':True,'Repetitions':0,
               'Name':label,'Left':0,'Top':0,'Width':w,'Height':h,'BackgroundColor':BLACK,
               'Visible':layout==0,'Bindings':{'Visible':native(visible)},'Childrens':children}
    cover=item('Rectangle','Shift alert',0,0,w,h)
    cover.update(Visible=False,BackgroundColor=COLORS[-1],Bindings={
        'Visible':native('[variable.RallyShift]=7 or ([variable.RallyShift]=6 and [variable.RallyLayout]>0)'),
        'BackgroundColor':native(f"if([variable.RallyShift]=7,'{COLORS[-1]}',{paint(5)})")})
    yield cover

def position(obj,prop,rail,frame):
    obj['Bindings'][prop]=native(f"if([variable.RallyLayout]=4,{rail},if([variable.RallyLayout]=5,{frame},{obj[prop]}))")

def uid(name):
    return str(uuid.uuid5(uuid.NAMESPACE_URL,'apex-rally/'+name))

def native(expr):
    return dict(Mode=2,Formula=dict(Expression=expr))

def item(kind,name,x,y,w,h):
    return {'$type':MODEL+kind+'Item, SimHub.Plugins','Is'+kind+'Item':True,
            'Name':name,'Left':x,'Top':y,'Width':w,'Height':h,'Visible':True,
            'RenderingSkip':0,'MinimumRefreshIntervalMS':0}

def text(name,width,y,h,size,sample):
    return dict(item('Text',name,0,y,width,h),Font='Apex Display',FontWeight='Bold',
                FontSize=size,Text=sample,TextColor='#FFF7FBFF',
                HorizontalAlignment=1,VerticalAlignment=1,BackgroundColor='#00000000')

def finish_panel(w,h):
    wide=w==1280
    head=68 if wide else 90
    foot=head+10
    backdrop=item('Rectangle','Finish background',0,0,w,h)
    backdrop['BackgroundColor']=BLACK
    title=text('Finish heading',w,0,head,39 if wide else 47,'STAGE COMPLETE')
    title.update(BackgroundColor='#FF05080B',TextColor='#FF40F58A')
    result=text('Finish time',w,head,h-head-foot,182 if wide else 190,'7:32.02')
    result.update(Bindings={'Text':native('[variable.StageClock]'),
                            'Height':native(f'if([variable.StageFinish]=1,{h-head-foot},{h-head})')})
    if not wide:
        result['Bindings']['FontSize']=dict(Mode=2,Formula=dict(Interpreter=1,Expression=
            "return ($prop('variable.StageClock')||'').length>=10?176:190;"))
    warning=text('Marshal warning',w,h-foot,foot,51 if wide else 62,'STOP BY MARSHAL')
    warning.update(TextColor='#FF05080B',BackgroundColor='#FFFFCA01',Bindings={'Visible':native('[variable.StageFinish]=1')})
    return {'$type':MODEL+'Layer, SimHub.Plugins','Group':True,'Repetitions':0,
            'Name':'Stage complete','Left':0,'Top':0,'Width':w,'Height':h,
            'BackgroundColor':BLACK,'Visible':False,
            'Bindings':{'Visible':native('[variable.StageFinish]>0')},
            'Childrens':[backdrop,title,result,warning]}

def preview(w,h,items,level):
    im=Image.new('RGB',(w,h),'black')
    draw=ImageDraw.Draw(im)
    for j,x,y,d,t in geometry(w,h,0):
        draw.rectangle((x,y,x+d-1,y+t-1),fill='#'+(COLORS[j] if level>j else BLACK)[-6:])
    for i in items[7:12]:
        x,y,width,height=[i[k] for k in ('Left','Top','Width','Height')]
        if i['Name'] in ('Start cue','Split difference'):continue
        font=ImageFont.truetype(str(ROOT/'Fonts/ApexDisplay-Bold.ttf'),i['FontSize'])
        s=i['Text']
        _,top,_,bottom=font.getbbox(s)
        draw.text((x+(width-font.getlength(s))/2,y+(height-top-bottom)/2),s,font=font,fill='#'+i['TextColor'][-6:])
    return im

def build(device):
    base='Apex '+device
    title='Apex Rally '+device
    folder=ROOT/title
    folder.mkdir(exist_ok=True)
    stem=title+'.djson'
    src=ROOT/base/(base+'.djson')
    # Refresh shared standby typography while retaining Rally's independent palette.
    d=json.loads((folder/stem if (folder/stem).exists() else src).read_bytes())
    d['Screens'][0]=json.loads(src.read_bytes())['Screens'][0]
    w,h=d['BaseWidth'],d['BaseHeight']
    wide=w==1280
    d['Id']=uid(title)
    m=d['Metadata']
    m.update(Title=title,Author='Apex',DashboardVersion='1.3.2' if wide else '1.3.3',
             Description=f'{w} x {h} | Rally timer, gear, speed and progressive shift lights')
    for settings in (d['SettingsBuilder'],m['SettingsBuilder']):
        for e in settings['Settings']:
            e['Id']=uid(title+'/'+e['PropertyName'])
    idle,rally=d['Screens']
    # Rally keeps its existing standby screen, independent of iRacing results.
    idle['Items']=[i for i in idle['Items'] if i['Name']!='Last race']
    for i in idle['Items']:
        if i['Name']=='Telemetry status':
            i['Bindings'].pop('Visible',None)
    idle['ScreenId']=uid(title+'/Standby')
    rally.update(Name='Rally',ScreenId=uid(title+'/Rally'),BackgroundColor=BLACK,Items=[])
    keep={'ApexPalette','ApexBase','ApexPanel','ApexValue','ApexGear','ApexLabel'}
    vs=d['Variables']['DashboardVariables']
    vs[:]=[v for v in vs if v['VariableName'] in keep]
    for name,expression in [('RallyShift',RPM),('RallyLayout',LAYOUT),('StageFinish',FINISH),('StageClock',TIMER),('StartCue',"return $prop('ApexFuel.RallyStart')||'';"),
                            ('SplitText',"return $prop('ApexFuel.RallySplit')||'';")]:
        vs.append(dict(VariableName=name,EvaluateOnlyOnce=False,
                       OverrideWithParentDashboardVariableWhenAvailable=False,
                       EvaluateBeforeScreenRoles=False,ValueExpression=dict(Interpreter=1,Expression=expression)))
    items=rally['Items']
    items.extend(lights(w,h))
    timer=text('Stage time',w,0,68 if wide else 100,52 if wide else 70,'2:12.23')
    timer.update(Bindings={'Text':native('[variable.StageClock]')})
    gear=text('Current gear',w,0,h,330 if wide else 500,'4')
    gear['Bindings']={'Text':native('[Gear]')}
    speed=text('Speed',w,h-(72 if wide else 104),72 if wide else 104,62 if wide else 88,'126')
    speed.update(Bindings={'Text':dict(native('[SpeedKmh]'),FormatString='0')})
    timer['Bindings']['Visible']=native("[variable.SplitText]=''")
    gear['Bindings']['Visible']=native("[variable.StartCue]=''")
    cue=text('Start cue',w,0,h,270 if wide else 400,'5')
    cue.update(Visible=False,Bindings={'Visible':native("[variable.StartCue]<>''"),'Text':native('[variable.StartCue]')})
    cue['TextColor']='#FFFFCA01'
    cue['Bindings']['TextColor']=native("if([variable.StartCue]='GO','#FF40F58A','#FFFFCA01')")
    split_width=250 if wide else 310
    delta=text('Split difference',split_width,timer['Top'],timer['Height'],timer['FontSize'],'-1.25')
    delta.update(Left=(w-split_width)//2,Visible=False,BackgroundColor=BLACK,Bindings={'Visible':native("[variable.SplitText]<>''"),'Text':native('[variable.SplitText]'),
                 'TextColor':dict(Mode=2,Formula=dict(Interpreter=1,Expression=
                 "var c=($prop('variable.SplitText')||'')[0];return c==='-'?'#FF35EF77':c==='+'?'#FFFFCA01':'#FFF7FBFF';"))})
    # Keep the backdrop compact even for large signed split values such as +12345.67.
    delta['Bindings']['FontSize']=dict(Mode=2,Formula=dict(Interpreter=1,Expression=
        "var n=($prop('variable.SplitText')||'').length;return n<=7?%d:Math.floor(%d/(n*.61-.4));" %
        (timer['FontSize'],split_width-18)))
    rail,frame=round(h*.13),round(h*.063)
    for obj in (timer,delta):
        position(obj,'Top',rail,frame)
    for obj in (gear,cue):
        position(obj,'Top',rail,0)
        position(obj,'Height',h-rail,h)
        small=round(obj['FontSize']*.81)
        position(obj,'FontSize',small,small)
    if not wide:
        # GO spans two glyphs. Only Original (including standalone) and Segmented have narrow central lanes.
        cue['Bindings']['FontSize']=native("if([variable.RallyLayout]=4 or [variable.RallyLayout]=5,324,if([variable.StartCue]='GO' and ([variable.RallyLayout]<=0 or [variable.RallyLayout]=3),240,400))")
    position(speed,'Top',speed['Top'],speed['Top']-frame)
    # Native centered shadows only in Center Out. The split has its own black panel.
    # Bound the shadow surfaces to the readouts while retaining the screen center.
    widths=(300,440,200,440) if wide else (400,660,280,660)
    for obj,width in zip((timer,gear,speed,cue),widths):
        obj.update(Left=(w-width)//2,Width=width)
        obj.update(ShadowDepth=0,ShadowColor='#FF05080B',ShadowOpacity=1.0)
        radius=8 if obj in (gear,cue) else 4
        obj['Bindings']['ShadowBlur']=native(f'if([variable.RallyLayout]=1,{radius},0)')
    items.extend([timer,gear,speed,cue,delta,finish_panel(w,h)])
    for ext in ('.00.png','.ressources'):
        (folder/(stem+ext)).write_bytes(Path(str(src)+ext).read_bytes())
    for ext,obj in [('',d),('.metadata',m)]:
        (folder/(stem+ext)).write_bytes(json.dumps(obj,indent=2).encode())
    im=preview(w,h,items,6)
    im.save(folder/(stem+'.01.png'))
    im.save(folder/(stem+'.png'))
    if not wide:
        strip=Image.new('RGB',(1036,612),'#273641')
        for index,level in enumerate([0,2,4,6]):
            strip.paste(preview(w,h,items,level).resize((512,300),Image.Resampling.LANCZOS),
                        ((index%2)*524,(index//2)*312))
        strip.save(ROOT/'docs/images/rally-shift.png')
    with zipfile.ZipFile(ROOT/'packages'/(title+'.simhubdash'),'w') as z:
        for ext in ('','.metadata','.ressources','.00.png','.01.png','.png'):
            entry=zipfile.ZipInfo(title+'/'+stem+ext)
            z.writestr(entry,(folder/(stem+ext)).read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
    print(title,len(items),'items')

if __name__=='__main__':
    for device in ['Waykron 7','DT8']:
        build(device)
