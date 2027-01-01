"""Render layout checks from the packaged items and sample values."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
def render(doc,images,values=None):
    scale=2
    def px(n):return round(scale*n)
    def color(s):return '#'+s[-6:]
    w,h=doc['BaseWidth'],doc['BaseHeight']
    im=Image.new('RGB',(px(w),px(h)),'#05080b')
    draw=ImageDraw.Draw(im)
    def paint(a):
        if not a['Visible']:return
        if 'Childrens' in a:
            for child in a['Childrens']:paint(child)
            return
        x,y,W,H=map(px,[a['Left'],a['Top'],a['Width'],a['Height']])
        cx,cy=x+W/2,y+H/2
        if a['BackgroundColor'][1:3]=='FF':draw.rectangle((x,y,x+W-1,y+H-1),color(a['BackgroundColor']))
        if a.get('IsImageItem'):
            pic=images[a['Image']].resize((W,H),Image.Resampling.LANCZOS)
            deg=a.get('Rotation',0)
            if values is None and a['Image'].endswith(('Needle','Mark')):deg=148+24.4*(8.38 if a['Image'].endswith('Needle') else 8.8)
            if deg:pic=pic.rotate(-deg,Image.Resampling.BICUBIC)
            im.paste(pic,(x,y),pic)
        if a.get('IsCircularGaugeItem'):
            thick=px(a['StrokeThickness'])
            start=a['MinAngle']-90;end=a['MaxAngle']-90
            level=a['Value'] if values is not None else (9000 if 'red zone' in a['Name'] else 8380)
            for c,stop in [(a['CircleGaugeBackgroundColor'],end),(a['CircleGaugeColor'],start+(end-start)*min(1,level/10000))]:
                if c[1:3]=='FF' and stop>start:draw.arc((x,y,x+W-1,y+H-1),start,stop,color(c),thick)
        if a.get('IsTextItem'):
            s=str(a['Text']);f=ImageFont.truetype(str(Path(__file__).parents[1]/'Installer/Exo2-Bold.ttf'),px(a['FontSize']))
            if a.get('UseMonospacedText'):
                letters=list(s)
                steps=[px(a['SpecialCharsWidth'] if c in a['SpecialChars'] else a['CharWidth']) for c in s]
            else:letters=[s];steps=[f.getlength(s)]
            left=[x,cx-sum(steps)/2,x+W-sum(steps)][a['HorizontalAlignment']]
            # Gear uses SimHub's centered line box, not the glyph bounding box.
            if a['Name']=='Gear':
                ascent,descent=f.getmetrics()
                draw.text((cx,cy+(ascent-descent)/2),s,font=f,fill=color(a['TextColor']),anchor='ms')
                return
            _,top,_,bottom=f.getbbox(s)
            if sum(steps)>W+1:print('Check width:',a['Name'],s,round(sum(steps)/scale),W/scale)
            for ch,step in zip(letters,steps):
                l,t,r,b=f.getbbox(ch)
                draw.text((left+(step-l-r)/2,cy-(top+bottom)/2),ch,font=f,fill=color(a['TextColor']))
                left+=step
    for group in doc['Screens'][1]['Items']:paint(group)
    return im.resize((w,h),Image.Resampling.LANCZOS)
