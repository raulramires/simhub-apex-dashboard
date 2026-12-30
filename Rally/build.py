"""Build the two Apex Rally packages from the matching Apex standby templates."""
import json
import uuid
import zipfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
MODEL = 'SimHub.Plugins.OutputPlugins.GraphicalDash.Models.'
RPM = """var reached=$prop('CarSettings_RPMRedLineReached');
var red=(reached===true || reached===1 || reached==='1' || reached==='True' || reached==='true')?4:0;
var limit=Number($prop('CarSettings_RedLineRPM'));
if(!(limit>0 && isFinite(limit))) return red;
var rpm=Number($prop('Rpms'));
if(!(rpm>0 && isFinite(rpm))) return red;
return red+(rpm*100>=limit*90?2:rpm*100>=limit*85?1:0);"""
BLACK='#FF000000'
COLORS=['#FF228B22','#FFFFCA01','#FFCC0000']

def uid(name):
    return str(uuid.uuid5(uuid.NAMESPACE_URL,'apex-rally/'+name))

def native(expr):
    return dict(Mode=2,Formula=dict(Expression=expr))

def item(kind,name,x,y,w,h):
    return {'$type':MODEL+kind+'Item, SimHub.Plugins','Is'+kind+'Item':True,
            'Name':name,'Left':x,'Top':y,'Width':w,'Height':h,'Visible':True,
            'RenderingSkip':0,'MinimumRefreshIntervalMS':0}

def text(name,width,y,h,size,sample):
    return dict(item('Text',name,0,y,width,h),Font='Exo 2',FontWeight='Bold',
                FontSize=size,Text=sample,TextColor='#FFF7FBFF',
                HorizontalAlignment=1,VerticalAlignment=1,BackgroundColor='#00000000')

def preview(w,h,items,level):
    im=Image.new('RGB',(w,h),'black')
    draw=ImageDraw.Draw(im)
    for j,i in enumerate(items):
        x,y,width,height=[i[k] for k in ('Left','Top','Width','Height')]
        if j<3:
            draw.rectangle((x,y,x+width-1,y+height-1),fill='#'+(COLORS[j] if level>j else BLACK)[-6:])
            continue
        font=ImageFont.truetype(str(ROOT/'Installer/Exo2-Bold.ttf'),i['FontSize'])
        s=i['Text']
        steps=[(i['SpecialCharsWidth'] if c in ':.' else i['CharWidth']) for c in s] if i.get('UseMonospacedText') else [font.getlength(s)]
        left=(w-sum(steps))/2
        _,t,_,b=font.getbbox(s)
        for c,step in zip(s,steps):
            l,_,r,_=font.getbbox(c)
            draw.text((left+(step-l-r)/2,y+(height-b-t)/2),c,font=font,fill='#'+i['TextColor'][-6:])
            left+=step
    return im

def build(device):
    base='Apex '+device
    title='Apex Rally '+device
    folder=ROOT/title
    folder.mkdir(exist_ok=True)
    stem=title+'.djson'
    src=ROOT/base/(base+'.djson')
    d=json.loads(src.read_bytes())
    w,h=d['BaseWidth'],d['BaseHeight']
    wide=w==1280
    d['Id']=uid(title)
    m=d['Metadata']
    m.update(Title=title,Author='Apex',DashboardVersion='1.0.0',
             Description=f'{w} x {h} | Rally timer, gear, speed and progressive shift lights')
    for settings in (d['SettingsBuilder'],m['SettingsBuilder']):
        for e in settings['Settings']:
            e['Id']=uid(title+'/'+e['PropertyName'])
    idle,rally=d['Screens']
    idle['ScreenId']=uid(title+'/Standby')
    rally.update(Name='Rally',ScreenId=uid(title+'/Rally'),BackgroundColor=BLACK,Items=[])
    keep={'ApexPalette','ApexBase','ApexPanel','ApexValue','ApexGear','ApexLabel'}
    vs=d['Variables']['DashboardVariables']
    vs[:]=[v for v in vs if v['VariableName'] in keep]
    vs.append(dict(VariableName='RallyShift',EvaluateOnlyOnce=False,
                   OverrideWithParentDashboardVariableWhenAvailable=False,
                   EvaluateBeforeScreenRoles=False,ValueExpression=dict(Interpreter=1,Expression=RPM)))
    items=rally['Items']
    for level,(edge,label,color) in enumerate(zip([0,190 if wide else 152,428 if wide else 342],
            ['Green edges - 85%','Yellow bands - 90%','Red center - shift'],COLORS),1):
        band=item('Rectangle',label,edge,0,w-edge*2,h)
        condition = f'[variable.RallyShift] % 4 >= {level}' if level<3 else '[variable.RallyShift] >= 4'
        band.update(BackgroundColor=BLACK,Bindings={'BackgroundColor':native(
            f"if({condition},'{color}','{BLACK}')")})
        items.append(band)
    timer=text('Stage time',w,0,68 if wide else 100,52 if wide else 70,'2:12.23')
    timer.update(UseMonospacedText=True,CharWidth=34 if wide else 44,SpecialChars=':.',SpecialCharsWidth=15 if wide else 20,
        Bindings={'Text':dict(native('[CurrentLapTime]'),FormatString=r'm\:ss\.ff')})
    gear=text('Current gear',w,0,h,330 if wide else 500,'4')
    gear['Bindings']={'Text':native('[Gear]')}
    speed=text('Speed',w,h-(72 if wide else 104),72 if wide else 104,62 if wide else 88,'126')
    speed.update(UseMonospacedText=True,CharWidth=41 if wide else 58,SpecialChars=':.',SpecialCharsWidth=16,
                 Bindings={'Text':dict(native('[SpeedKmh]'),FormatString='0')})
    items.extend([timer,gear,speed])
    for ext in ('.00.png','.ressources'):
        (folder/(stem+ext)).write_bytes(Path(str(src)+ext).read_bytes())
    for ext,obj in [('',d),('.metadata',m)]:
        (folder/(stem+ext)).write_bytes(json.dumps(obj,indent=2).encode())
    im=preview(w,h,items,3)
    im.save(folder/(stem+'.01.png'))
    im.save(folder/(stem+'.png'))
    if not wide:
        strip=Image.new('RGB',(1036,612),'#273641')
        for level in range(4):
            strip.paste(preview(w,h,items,level).resize((512,300),Image.Resampling.LANCZOS),
                        ((level%2)*524,(level//2)*312))
        strip.save(ROOT/'docs/images/rally-shift.png')
    with zipfile.ZipFile(ROOT/'packages'/(title+'.simhubdash'),'w') as z:
        for ext in ('','.metadata','.ressources','.00.png','.01.png','.png'):
            entry=zipfile.ZipInfo(title+'/'+stem+ext)
            z.writestr(entry,(folder/(stem+ext)).read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
    print(title,len(items),'items')

if __name__=='__main__':
    for device in ['Waykron 7','DT8']:
        build(device)
