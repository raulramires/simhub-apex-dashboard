"""Generate native Apex Oval dashboards, artwork and portable SimHub packages."""
import hashlib, io, json, math, re, uuid, zipfile
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[1]
MODEL='SimHub.Plugins.OutputPlugins.GraphicalDash.Models.'
FONT=str(ROOT/'Fonts/ApexDisplay-Bold.ttf')
WHITE,MUTED,LIME,BLUE,GREEN,AMBER,RED,PANEL,HEAD,BLACK,GOLD,INK=['#FF'+v for v in
 'F7FBFF A6BBCB CDFF38 55D6FF 02F581 FFCA24 FF5348 0B1015 111921 05080B FFDA00 090D0D'.split()]
CLEAR='#00000000'
def uid(s):return str(uuid.uuid5(uuid.NAMESPACE_URL,'apex-oval/'+s))
def nc(expr,fmt=None):
    b=dict(Mode=2,Formula=dict(Expression=expr))
    if fmt:b['FormatString']=fmt
    return b
def js(expr):
    b=nc(expr);b['Formula']['Interpreter']=1
    return b
def v(name):return '[variable.'+name+']'
def value(name):return nc(v(name))
def choose(cond,a,b):return nc(f"if({cond},'{a}','{b}')")
def part(key,index,fallback='—',num=False):
    # Share one pit calculation and skip decoding outside pit lane.
    expr=f"var s=$prop('variable.{key}');if(!s)return {json.dumps(fallback)};"
    # Valid speed flag immediately precedes the 9-character ARGB border color.
    if key=='OvalPit' and index==16:
        return js("var s=$prop('variable.OvalPit');return !!s && s.slice(-12,-9)==='|1|';")
    if key=='OvalPit':
        expr+=f"var a=-1;for(var j=0;j<{index};j++)a=s.indexOf('|',a+1);var b=s.indexOf('|',a+1);var x=s.slice(a+1,b<0?s.length:b);"
        expr+='return Number(x);' if num else 'return x;'
    else:expr+=f"if(root.last!==s){{root.last=s;root.result=String(s).split('|')[{index}];}}return root.result;"
    return js(expr)
def item(kind,name,x,y,w,h,color=CLEAR,ms=0,**bindings):
    a={'$type':MODEL+kind+'Item, SimHub.Plugins','Is'+kind+'Item':True,
       'Name':name,'Left':round(x),'Top':round(y),'Width':round(w),'Height':round(h),
       'Visible':True,'RenderingSkip':0,'MinimumRefreshIntervalMS':ms,'BackgroundColor':color}
    if bindings:a['Bindings']=bindings
    return a
def layer(label,x,y,w,h,children,visible=None,initial=True):
    a={'$type':MODEL+'Layer, SimHub.Plugins','Group':True,'Repetitions':0,'Name':label,'Left':x,'Top':y,
       'Width':w,'Height':h,'Visible':initial,'BackgroundColor':CLEAR,'Childrens':children}
    if visible:a['Bindings']={'Visible':nc(visible)}
    return a
def rect(name,x,y,w,h,c,**b):return item('Rectangle',name,x,y,w,h,c,**b)
def text(name,s,cx,cy,w,size,color=WHITE,align=1,ms=100,**b):
    h=round(size*1.30)
    a=item('Text',name,cx-w/2,cy-h/2,w,h,ms=ms,**b)
    a.update(Font='Apex Display',FontWeight='Bold',FontSize=round(size),HorizontalAlignment=align,VerticalAlignment=1,TextColor=color,Text=s)
    return a
def art(name,cx,cy,d,**b):
    a=item('Image',name,cx-d/2,cy-d/2,d,d,**b);a.update(Image=name,AutoSize=False)
    return a
def png(im):
    out=io.BytesIO();im.save(out,'PNG',optimize=True);return out.getvalue()
def dial_scale(way):
    return 1.165 if way else .96

def dial_size(k):
    return round(200*k)*2

def hub_size(k):
    return round(132*k)

def artwork(device):
    # Only the needle and marker rotate. All tick labels are baked once.
    images={}
    for yellow in (False,True):
        prefix='Caution' if yellow else 'Race'
        k=dial_scale(device=='Waykron 7')
        r=200
        def create(radius):
            nonlocal im,draw,o
            o=radius*4;im=Image.new('RGBA',(o*2,o*2));draw=ImageDraw.Draw(im)
        im=draw=o=None
        def xy(x,y):return (o+4*x,o+4*y)
        def pt(a,d):return xy(math.cos(a)*d,math.sin(a)*d)
        def disc(d,c):draw.ellipse([xy(-d,-d),xy(d,d)],fill=c)
        def save(key):
            # Downsample the supersampled drawing directly to its final SimHub bounds.
            size=hub_size(k) if key=='Hub' else dial_size(k)
            images[prefix+key]=im.resize((size,size),Image.Resampling.LANCZOS)
        def label(s,pos,size,c):
            f=ImageFont.truetype(FONT,size*4);l,t,u,b=draw.textbbox((0,0),s,font=f)
            draw.text((pos[0]-(l+u)/2,pos[1]-(t+b)/2),s,font=f,fill=c)
        for limit in (9,10):
            create(r)
            if not yellow:
                disc(198,'#34434E')
                disc(196,'#0B121A')
                label('RPM × 1000',xy(0,-86),16,'#a6bbcb')
            count=(4 if yellow else 5)*limit
            for j in range(count+1):
                angle=math.radians(148+244*j/count)
                major=j%(count//limit)==0
                c='#090d0d' if yellow else '#f7fbff' if major else '#8498aa'
                lo=151 if major else 161
                draw.line([pt(angle,lo),pt(angle,171)],fill=c,width=14 if major else 8)
                if major:label(str(j*limit//count),pt(angle,130),26 if j==count else 30,c)
            save('Face' if limit==10 else 'Face9')
        if not yellow:
            create(r)
            for j in range(101):
                a=math.radians(148+j*2.44)
                draw.line([pt(a,175),pt(a,194)],fill='#0b121a',width=5)
            save('Cuts')
        create(r)
        end=178
        draw.polygon([xy(23,-7),xy(end,-1),xy(end,2),xy(23,8)],fill='#d31715' if yellow else '#ff4935')
        if not yellow:draw.polygon([xy(46,-2),xy(end,-1),xy(46,1)],fill='#ffccb7')
        save('Needle')
        create(r)
        end=194
        draw.polygon([xy(end-18,0),xy(end,-7),xy(end,7)],fill='#14191c' if yellow else '#ffffff')
        save('Mark')
        hub=66
        create(hub)
        if yellow:disc(hub,'#090d0d')
        else:disc(66,'#263744');disc(63,'#070c11');disc(59,'#16212c');disc(57,'#070c11')
        save('Hub')
    create(14);draw.polygon([xy(-10,-12),xy(10,-12),xy(0,1)],fill='white');draw.rectangle([xy(-2,-1),xy(2,14)],fill='white')
    images['PitPointer']=im.resize((28,28),Image.Resampling.LANCZOS)
    create(15)
    draw.line([xy(-13,-11),xy(-13,12)],fill='#02f581',width=10)
    draw.polygon([xy(-11,-10),xy(-3,-12),xy(6,-9),xy(13,-11),xy(13,2),xy(6,4),xy(-3,1),xy(-11,3)],fill='#02f581')
    images['RaceGreen']=im.resize((30,30),Image.Resampling.LANCZOS)
    return images

def dial(cx,cy,k,yellow):
    name='Caution' if yellow else 'Race'
    d=dial_size(k)
    start,sweep=148,244
    radius=186
    def arc(label,rad,thick,fg,bg,expr,**bindings):
        diameter=2*round((rad+thick/2)*k+1)
        a=item('CircularGauge',name+' '+label,cx-diameter/2,cy-diameter/2,diameter,diameter,
               Value=nc(expr),**bindings)
        a.update(MinValue=0,MaxValue=10000,Value=0,Steps=1000,MinAngle=start+90,MaxAngle=start+90+sweep,
                 StrokeThickness=round(thick*k),CircleGaugeColor=fg,CircleGaugeBackgroundColor=bg)
        return a
    # Both pre-rendered scales share the same angular sweep and gauge range.
    idle='#FFD2AE00' if yellow else '#FF22303C'
    lit=INK if yellow else LIME
    redzone='#FFC91A13' if yellow else '#FF942832'
    def level(key):
        return f'if({v(key)}>=[variable.OvalScale],10000,{v(key)}*10000.0/[variable.OvalScale])'
    a=[art(name+'Face',cx,cy,d,Image=choose('[variable.OvalScale]=9000',name+'Face9',name+'Face')),
       arc('red zone',radius,10,idle,redzone,'if([variable.OvalRed]>0,'+level('OvalRed')+',10000)'),
       arc('illuminated band',radius,10,lit,CLEAR,level('OvalRPM'),CircleGaugeColor=value('OvalBand'))]
    if not yellow:a.append(art(name+'Cuts',cx,cy,d))
    def rotation(key):
        return nc(f"{start}+({level(key)})*{sweep}/10000.0")
    # SimHub centers the Apex Display line box. Lift its visible capitals and digits.
    gear=text('Gear','5',cx,cy,round(100*k),138 if k>1 else 112,GOLD if yellow else LIME,ms=0,Text=nc('[Gear]'))
    gear['Height']+=gear['Height']%2
    gear['Top']=cy-gear['Height']//2-(7 if k>1 else 6)
    a.extend([art(name+'Mark',cx,cy,d,Rotation=rotation('OvalShift'),Visible=nc('[variable.OvalShift]>0')),
              art(name+'Needle',cx,cy,d,Rotation=rotation('OvalRPM')),
              art(name+'Hub',cx,cy,hub_size(k)),
              gear,
              text('Speed','297',cx,cy+114*k,round(198*k),76*k,INK if yellow else WHITE,ms=0,Text=value('OvalSpeed')),
              text('Speed unit','KM/H',cx,cy+166*k,110,20 if k>1 else 17,INK if yellow else MUTED,
                   Text=choose('[variable.OvalUS]=1','MPH','KM/H'),Visible=nc("[variable.OvalAlert]=''"))])
    return a
def central(w,h,left,right,bottom,yellow):
    way=w==1024
    x=w//2;cw=right-left
    ink=INK if yellow else WHITE;sub=ink if yellow else MUTED
    a=[rect('Center field',left,0,cw,bottom,GOLD if yellow else BLACK)]
    cy=242 if way else 200
    k=dial_scale(way)
    a.extend(dial(x,cy,k,yellow))
    inc=js("var n=$prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarMyIncidentCount');return n!=null&&n>=0?n+'x':'';")
    if yellow:
        # The corner keeps caution messages clear of the moving needle.
        flag_width=124 if way else 166
        a.append(text('Caution type','FCY',left+30+flag_width/2,18,flag_width,17 if way else 22,INK,0,ms=0,
                      Text=js("return ($prop('variable.OvalFlags')&512)?'ONE TO GREEN':$prop('variable.OvalFlag')===2?'FCY':'YELLOW';")))
        for i in range(3):
            a.append(rect('Caution stripe',left+5+i*7,7,4,22,INK))
    else:
        a.append(art('RaceGreen',left+24,26,30,Visible=nc('[variable.OvalFlag]=6')))
        a.append(text('Track flag','GREEN',left+117,26,146,16 if way else 18,GREEN,0,ms=0,
              Left=nc(f'if([variable.OvalFlag]=6,{left+44},{left+11})'),
              Text=js("return ['','YELLOW','FCY','RED','FINISH','WHITE','GREEN','BLUE','PACE LAP','ONE TO GREEN','GET READY'][$prop('variable.OvalFlag')]||'';"),
              TextColor=js("return ['#FFA6BBCB','','','#FFFF5348','#FFF7FBFF','#FFF7FBFF','#FF02F581','#FF55D6FF','#FFFFCA24','#FFFFCA24','#FFFFCA24'][$prop('variable.OvalFlag')]||'#FFF7FBFF';")))
    a.append(text('Incidents','2x',right-42,27,68,23,INK if yellow else AMBER,2,Text=inc))
    # Keep access notices away from the speed and gear.
    if way:
        # Preserve the incident counter's right edge, with a 4 px gutter even at 100x.
        a[-1].update(Left=right-59,Width=55)
        a.append(access(right-113,11,True))
    else:
        a.append(access(right-128,26))
    # Each column shares one centerline. Keep the Waykron corners clear of the dial.
    if way:
        inset,ty,tv,ly,lv=46,50,74,419,453
        label_size,temp_size,lap_size=17,27,43
    else:
        inset,ty,tv,ly,lv=60,146,184,288,326
        label_size,temp_size,lap_size=18,38,38
    for first,key,xx in [(True,'Air',left+inset),(False,'Track',right-inset)]:
        width=2*inset
        a.extend([text(key+' label',key.upper(),xx,ty,width,label_size,sub),
                  text(key+' temperature','23°' if first else '38°',xx,tv,width,temp_size,ink,ms=500,Text=temp(key)),
                  text(key+' race label','TO GO' if first else 'STINT',xx,ly,width,18,sub),
                  text('Laps to go' if first else 'Stint laps','32' if first else '18',xx,lv,width,lap_size,ink,ms=150,
                       Text=part('OvalLaps',1) if first else value('OvalStint'))])
        if way and first:
            # Count the characters after the separator without splitting the lap string.
            a[-1]['Bindings']['FontSize']=js("var s=$prop('variable.OvalLaps');if(!s)return 43;var n=s.length-s.indexOf('|')-1;return n<=3?43:n===4?36:28;")
    a.append(text('Shift and engine alert','SHIFT',x,cy+(166 if way else 162)*k,183 if way else 158,22,BLACK,ms=0,Text=value('OvalAlert'),
                  BackgroundColor=js("var a=$prop('variable.OvalAlert');if(a==='REDLINE')return '#FFFF3727';if(a!=='SHIFT')return '#FFFFCA24';return $prop('variable.OvalStage')===4?(Math.floor($prop('variable.OvalClock')*8)%2?'#FFFF3727':'#FFFFFFFF'):'#FFFF831F';"),Visible=nc("[variable.OvalAlert]<>''")))
    a[-1]['Visible']=False
    condition='([variable.OvalFlag]=1 or [variable.OvalFlag]=2)' if yellow else '([variable.OvalFlag]<>1 and [variable.OvalFlag]<>2)'
    return layer('Caution' if yellow else 'Green running',left,0,cw,bottom,a,condition+" and [variable.OvalPit]=''",not yellow)

def access(x,y,compact=False):
    a=text('Pit access','PITS CLOSED',x,y,100 if compact else 112,15 if compact else 16,WHITE,ms=0,Text=value('OvalAccess'),
           Visible=nc("[variable.OvalAccess]<>''"),BackgroundColor=choose("[variable.OvalAccess]='PITS OPEN'",'#FF047447','#FFC5181B'))
    a['Visible']=False
    return a

def popup(w,bottom):
    x=w//2;y=bottom//2;red='#FFFF5353'
    width,height,size=(420,182,104) if w==1024 else (370,154,92)
    top=y-height//2
    return layer('Brake bias change',x-width//2,top,width,height,[
        rect('BB backdrop',x-width//2,top,width,height,red),
        text('Changed setting','BRAKE BIAS',x,top+24,width,28,BLACK),
        text('New setting','57.2%',x,y+24,width,size,BLACK,ms=0,Text=part('OvalBB',0))],
        "[variable.OvalBBPopup]=1 and [variable.OvalPit]='' and [variable.OvalAlert]=''",False)

def pit(w,left,right,bottom):
    way=w==1024
    x=w//2;cw=right-left;hh=62 if way else 54;sy=180 if way else 144
    sep=170 if way else 212
    def p(i):return part('OvalPit',i,'')
    def barpos(i,offset=0):
        b=part('OvalPit',i,0,True)
        f=b['Formula'];f['Expression']=f['Expression'].replace('return Number(x);',f'return {left+30+offset}+Math.round(Number(x)*{cw-60});')
        return b
    a=[rect('FCY border',left,0,cw,bottom,BLACK,BackgroundColor=p(17)),
       rect('Pit background',left+5,5,cw-10,bottom-10,BLACK,BackgroundColor=p(12)),
       rect('Pit header',left+5,5,cw-10,hh,HEAD,BackgroundColor=p(1)),
       text('Speed instruction','ON TARGET',x,hh/2+5,cw-115,29 if way else 32,GREEN,ms=0,Text=p(0),TextColor=p(2)),
       text('Pit caution','FCY',left+39,hh/2+5,62,18,BLACK,ms=0,Text=choose('[variable.OvalFlag]=1','YLW','FCY'),
            Visible=nc('[variable.OvalFlag]=1 or [variable.OvalFlag]=2'),TextColor=p(2)),
       text('Pit gear label','GEAR',x-sep,sy-37,94,17,MUTED),
       text('Pit gear','2',x-sep,sy+14,100,62,LIME,ms=0,Text=nc('[Gear]')),
       text('Limit label','LIMIT',x+sep,sy-37,108,17,MUTED),
       text('Posted limit','88.5',x+sep,sy+14,126,37 if way else 44,ms=50,Text=p(5)),
       text('Pit speed','85.3',x,sy-7,2*sep-119,82 if way else 108,GREEN,ms=0,Text=p(3),TextColor=p(4)),
       text('Pit speed unit','KM/H',x,sy+54,110,17,MUTED,Text=choose('[variable.OvalUS]=1','MPH','KM/H'))]
    if way:
        # Inspect the formatted speed field directly, including mph. Avoid splitting the pit payload.
        a[-2]['Bindings']['FontSize']=js("var s=$prop('variable.OvalPit');if(!s)return 82;var i=s.indexOf('|',s.indexOf('|',s.indexOf('|')+1)+1)+1;return s.indexOf('|',i)-i>=5?77:82;")
    a.append(access(right-60,hh/2+5,way))
    bx=left+30;bw=cw-60;y=285 if way else 242;limit=round(bw*10/14)
    ww=part('OvalPit',15,0,True)
    f=ww['Formula'];f['Expression']=f['Expression'].replace('return Number(x);',f'return Math.max(1,Math.round(Number(x)*{bw}));')
    a.extend([rect('Overspeed zone',bx,y,bw,15,'#FFDB2B27'),
              rect('Buffer zone',bx,y,limit,15,'#FFC79213'),
              rect('Under target',bx,y,round(bw*8/14),15,'#FF057851',Width=ww),
              rect('Target tick',bx+round(bw*8/14),y-5,3,25,GREEN,Left=barpos(15,-1)),
              rect('Legal limit tick',bx+limit,y-5,3,25,WHITE),
              art('PitPointer',bx+round(bw*8/14),y,28,Left=barpos(14,-14),Visible=part('OvalPit',16,0,True)),
              text('Target','TARGET  85.3',bx+bw*.245,y+39,bw*.49,19,GREEN,0,ms=50,Text=p(6)),
              text('Speed difference','3.2 UNDER',right-30-bw*.245,y+39,bw*.49,24,GREEN,2,ms=0,Text=p(7),TextColor=p(8))])
    fy=bottom-(46 if way else 41)
    a.extend([rect('Box strip',left+5,fy-36,cw-10,72,HEAD,BackgroundColor=p(13)),
              text('Box caption','PIT BOX',left+105,fy,156,21,MUTED,0,Text=p(9),
                   TextColor=js("var s=$prop('variable.OvalPit');return s&&s.indexOf('|STOP|')>=0?'#FFF7FBFF':$prop('variable.ApexLabel');")),
              text('Box distance','165 m',right-157,fy,260,43,GREEN,2,ms=0,Text=p(10),TextColor=p(11))])
    for item_ in a:
        if item_['Name'] in ('Overspeed zone','Buffer zone','Under target','Target tick','Legal limit tick'):
            item_.setdefault('Bindings',{})['Visible']=part('OvalPit',16,0,True)
    # Exit already has a distinct caption and an empty distance in the shared pit payload.
    exit_test="var s=$prop('variable.OvalPit');return !!s && s.indexOf('|PIT EXIT|')>=0;"
    a[-2]['Bindings']['Visible']=js(exit_test.replace('!!s &&','!s ||').replace('>=0','<0'))
    a.append(text('Pit exit','PIT EXIT',x,fy,360,40,WHITE,ms=0,Visible=js(exit_test)))
    a[-1]['Visible']=False
    return layer('Oval pit guide',left,0,cw,bottom,a,"[variable.OvalPit]<>''",False)

def temp(key):
    return js("var t=$prop('variable.Oval"+key+"');return t==null||t===''||!isFinite(t)?'—':Math.round($prop('variable.OvalUS')==1?t*1.8+32:t)+'°';")
def side(w,h):
    way=w==1024
    sw,top,bt,aa=(268,78,114,98) if way else (328,66,84,116)
    base=h-bt;cell=(base-top)/4;right=w-sw
    fields=[]
    def field(group,label,val,x,y,width,height,size,col,binding,labelBinding=None,background=None):
        group.extend([rect(label+' panel',x,y,width,height,HEAD,**({'BackgroundColor':background} if background else {})),
                      text(label+' label',label,x+width/2+3,y+18,width-18,18 if way and y==base else 17,MUTED,0,**({'Text':labelBinding} if labelBinding else {})),
                      text(label+' value',val,x+width/2,y+height*.66,width-6,size,col,ms=0 if label=='RPM' else 75,Text=binding)])
    field(fields,'POS','04',0,0,aa-2,top-2,39 if way else 35,WHITE,nc('[Position]','00'))
    field(fields,'LAP','128 / 160',aa,0,sw-aa,top-2,30 if way else 34,WHITE,part('OvalLaps',0))
    if way:
        fields[-1]['Bindings']['FontSize']=js("var s=$prop('variable.OvalLaps');if(!s)return 30;var n=s.indexOf('|');if(s.indexOf('/~')>=0)n++;return n>11?23:n===11?26:n===10?28:30;")
    field(fields,'TIME LEFT','00:27:54',right,0,sw,top-2,37 if way else 35,WHITE,value('OvalTime'),choose('[variable.OvalTimed]=1','TIME LEFT','ELAPSED'))
    leftRows=[];fuel=[]
    def row(i,label,val,bind,col=WHITE,color=None,caption=None):
        left=label in ['LAST','BEST','AHEAD','BEHIND']
        group=leftRows if left else fuel
        x=0 if left else right;y=round(top+i*cell);height=round(top+(i+1)*cell)-y-2
        low=label=='FUEL (L)'
        group.extend([rect(label+' panel',x,y,sw,height,PANEL,**({'BackgroundColor':choose('[variable.OvalLow]=1','#FFBB2025',PANEL)} if low else {})),
            text(label+' caption',label,x+sw/2+4,y+18,sw-18,19,MUTED,0,**({'Text':caption} if caption else {})),
            text(label+' value',val,x+sw/2 if way else x+sw-123,y+height*(.635 if way else .59),sw-14 if way else 216,
                 49 if way else 43,col,1 if way else 2,ms=125,Text=bind,**({'TextColor':color} if color else {}))])
    for i,key in enumerate(['Last','Best']):
        row(i,key.upper(),['29.842','29.611'][i],value('Oval'+key),AMBER if not i else WHITE,
            js("var l=$prop('variable.OvalLast'),b=$prop('variable.OvalBest');return l==='—'||b==='—'?'#FFF7FBFF':Number(l)<=Number(b)?'#FF02F581':'#FFFFCA24';") if not i else None)
    for i,key in enumerate(['Ahead','Behind']):
        row(i+2,key.upper(),['0.184','0.096'][i],js("var pos=Number($prop('PersistantTrackerPlugin.Driver"+key+"_01_Position'));if(!(pos>0))return '—';var d=drivergaptoplayer(pos);return d==null||!isFinite(d)?'—':Math.abs(d).toFixed(3);"),[GREEN,AMBER][i])
    row(0,'FUEL (L)','32.6',nc('[Fuel]','0.0'),BLUE,choose('[variable.OvalLow]=1',WHITE,BLUE),choose('[variable.OvalLow]=1','LOW FUEL (L)','FUEL (L)'))
    row(1,'TO ADD','+13.55',part('ApexFuel',0),RED,part('ApexFuel',1,MUTED))
    row(2,'5L AVG','1.42',part('ApexFuel',2),caption=part('ApexFuel',4,'5L AVG'))
    row(3,'LAPS LEFT','23.0',part('ApexFuel',3))
    engine=[]
    values=[('WATER °C','96°',BLUE,temp('Water'),choose('[variable.OvalUS]=1','WATER °F','WATER °C'),choose("[variable.OvalAlert]='WATER TEMP'",'#FFBB2025',HEAD)),
            ('OIL TEMP °C','112°',WHITE,temp('Oil'),choose('[variable.OvalUS]=1','OIL TEMP °F','OIL TEMP °C'),choose("[variable.OvalAlert]='OIL TEMP'",'#FFBB2025',HEAD)),
            ('OIL PRESS BAR','4.7',WHITE,js("var p=$prop('DataCorePlugin.GameRawData.Telemetry.OilPress');if(p==null||p<0||!isFinite(p))return '—';return $prop('variable.OvalUS')==1?String(Math.round(p*14.503774)):Number(p).toFixed(1);"),choose('[variable.OvalUS]=1','OIL PRESS PSI','OIL PRESS BAR'),choose("[variable.OvalAlert]='OIL PRESS'",'#FFBB2025',HEAD)),
            ('BB','57.2%',RED,part('OvalBB',0),None,None)]
    if way:values.insert(2,('RPM','8380',LIME,nc('[variable.OvalRPM]','0'),None,None))
    for i,(label,s,c,b,lb,bg) in enumerate(values):
        x=round(i*w/5) if way else [0,164,right,right+164][i]
        width=round((i+1)*w/5)-x if way else 164
        field(engine,label,s,x,base,width-(2 if (way and i<4) or (not way and i%2==0) else 0),bt,51 if way else 40,c,b,lb,bg)
    if not way:
        for label in fields+engine:
            if label.get('FontSize')==17:
                label.update(FontSize=19,Height=24,Top=label['Top']-2)
    return [layer('Race header',0,0,w,top,fields),layer('Timing and traffic',0,top,sw,base-top,leftRows),
            layer('Fuel strategy',right,top,sw,base-top,fuel),layer('Engine and balance',0,base,w,bt,engine)]
def theme(groups):
    for group in groups:
        if group['Name']=='Caution':continue
        header=group['Name']=='Race header'
        for a in group['Childrens']:
            if a.get('IsRectangleItem') and group['Name']!='Oval pit guide':
                key={BLACK:'ApexBase',PANEL:'ApexPanel',HEAD:'OvalHeader' if header else 'OvalStrip'}.get(a['BackgroundColor'])
                if key:
                    bindings=a.setdefault('Bindings',{})
                    if 'BackgroundColor' in bindings:
                        f=bindings['BackgroundColor']['Formula']
                        f['Expression']=f['Expression'].replace("'"+a['BackgroundColor']+"'",v(key))
                    else:bindings['BackgroundColor']=value(key)
            if a.get('IsTextItem') and a['Name']!='Pit access':
                key={LIME:'ApexGear',BLUE:'ApexFuelLevel',WHITE:'ApexHeaderValue' if header else 'ApexValue',
                     MUTED:'ApexHeaderLabel' if header else 'ApexLabel'}.get(a['TextColor'])
                if key:
                    bindings=a.setdefault('Bindings',{})
                    if a['Name']=='FUEL (L) value':bindings['TextColor']=nc("if([variable.OvalLow]=1,'#FFF7FBFF',[variable.ApexFuelLevel])")
                    elif a['Name']=='FUEL (L) caption':bindings['TextColor']=nc("if([variable.OvalLow]=1,'#FFF7FBFF',[variable.ApexLabel])")
                    elif 'TextColor' not in bindings:bindings['TextColor']=value(key)

def build(device,images):
    base='Apex '+device;name='Apex Oval '+device
    src=ROOT/base/(base+'.djson');d=json.loads(src.read_bytes())
    folder=ROOT/name;folder.mkdir(exist_ok=True)
    path=folder/(name+'.djson')
    w,h=d['BaseWidth'],d['BaseHeight']
    d['Id']=uid(name)
    meta=d['Metadata']
    meta.update(Title=name,DashboardVersion='1.1.7' if w==1024 else '1.1.6',Author='Apex',Description=f'{w} x {h} | iRacing oval instruments, fuel and pit speed guide')
    for opts in (meta['SettingsBuilder'],d['SettingsBuilder']):
        for setting in opts['Settings']:setting['Id']=uid(name+'/'+setting['PropertyName'])
    idle,race=d['Screens']
    idle['ScreenId']=uid(name+'/Standby')
    idle['Items']=[i for i in idle['Items'] if i['Name']!='Last race']
    for a in idle['Items']:
        if a['Name']=='Telemetry status':a['Bindings'].pop('Visible',None)
    variables=d['Variables']['DashboardVariables']
    variables[:]=[a for a in variables if a['VariableName'] not in ('ApexControls','ApexFlag','ApexLap','ApexPit','ApexTimes')]
    for a in variables:
        if a['VariableName']=='ApexPalette':
            f=a['ValueExpression']
            f['Expression']=f['Expression'].replace('ApexFuel.Theme','ApexFuel.OvalTheme')
    def var(k,expr):
        variables.append(dict(VariableName=k,EvaluateOnlyOnce=False,OverrideWithParentDashboardVariableWhenAvailable=False,
                              EvaluateBeforeScreenRoles=False,ValueExpression=dict(Interpreter=1,Expression=expr)))
    var('OvalLow',"return String($prop('variable.ApexFuel')||'').slice(-1)==='1'?1:0;")
    var('OvalHeader',"return $prop('variable.ApexPanel')==='#FF0B1015'?'#FF111921':$prop('variable.ApexHeader');")
    var('OvalStrip',"var c=$prop('variable.ApexPanel');return c==='#FF0B1015'?'#FF111921':c;")
    for key,prop in [('Water','WaterTemp'),('Oil','OilTemp'),('Track','TrackTempCrew'),('Air','AirTemp')]:
        e=f"var t=$prop('DataCorePlugin.GameRawData.Telemetry.{prop}');"
        if key=='Track':e+="if(t==null||t==='')t=$prop('DataCorePlugin.GameRawData.Telemetry.TrackTemp');"
        var('Oval'+key,e+"return t==null||t===''||t===false||!isFinite(t)||t< -80||t>250?'':Math.round(Number(t));")
    for key in ['Last','Best']:
        var('Oval'+key,f"var t=$prop('{key}LapTime');var s=t==null?0:timespantoseconds(t);return s>0&&s<10000?s.toFixed(3):'—';")
    for block in (ROOT/'Oval/telemetry.js').read_text('utf8').split('// @')[1:]:
        key,expr=block.split('\n',1);var(key.strip(),expr.strip())
    sw=328 if w==1280 else 268
    left,right,bottom=sw+3,w-sw-3,h if w==1280 else h-116
    groups=side(w,h)+[central(w,h,left,right,bottom,y) for y in (False,True)]+[pit(w,left,right,bottom)]
    theme(groups)
    groups.append(popup(w,bottom))
    # Validate both RPM scales at build time, without adding any dashboard bindings.
    for group in groups[4:6]:
        for layer in group['Childrens']:
            if not layer.get('IsImageItem'):continue
            key=layer['Image']
            for asset in ([key,key+'9'] if key.endswith('Face') else [key]):
                image=images[asset]
                if image.size!=(layer['Width'],layer['Height']):
                    raise ValueError(f'{name}: {asset} does not match its display size')
                if asset.startswith('RaceFace'):
                    diameter=image.width
                    if any(image.getpixel((diameter//2,y))!=(11,18,26,255) for y in range(round(diameter*.69),round(diameter*.97))):
                        raise ValueError(f'{name}: {asset} background must stay flat')
    race.update(Name='Oval',ScreenId=uid(name+'/Oval'),BackgroundColor=BLACK,Items=groups)
    with zipfile.ZipFile(str(src)+'.ressources') as z:
        files={k:z.read(k) for k in z.namelist()}
    for key,im in images.items():
        data=png(im);files[key+'.png']=data
        d['Images'].append(dict(Name=key,Extension='.png',Modified=False,Optimized=True,Length=len(data),
                                MD5=hashlib.md5(data).hexdigest(),Width=im.width,Height=im.height))
    with zipfile.ZipFile(str(path)+'.ressources','w') as z:
        for k,b in files.items():z.writestr(zipfile.ZipInfo(k),b,compress_type=zipfile.ZIP_DEFLATED)
    path.write_bytes(json.dumps(d,indent=2).encode())
    Path(str(path)+'.metadata').write_bytes(json.dumps(meta,indent=2).encode())
    Path(str(path)+'.00.png').write_bytes(Path(str(src)+'.00.png').read_bytes())
    return d

def package(d,preview):
    name=d['Metadata']['Title'];path=ROOT/name/(name+'.djson')
    for suffix in ['.01.png','.png']:Path(str(path)+suffix).write_bytes(png(preview))
    with zipfile.ZipFile(ROOT/'packages'/(name+'.simhubdash'),'w') as z:
        for ext in ('','.metadata','.ressources','.00.png','.01.png','.png'):
            z.writestr(zipfile.ZipInfo(name+'/'+name+'.djson'+ext),Path(str(path)+ext).read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
    print(name,'packaged')
if __name__=='__main__':
    from render import render
    for device in ['DT8','Waykron 7']:
        images=artwork(device)
        d=build(device,images)
        package(d,render(d,images))
