"""Bake the plugin's sample screens from the packaged layouts. No live data needed."""
import io, json, re, zipfile
from pathlib import Path
from PIL import Image
from render import render

root = Path(__file__).resolve().parents[1]
output = root / 'Apex-Fuel' / 'OvalPreviews'
slots = 'Base Panel Header Strip Label HeaderValue Value Gear FuelLevel HeaderLabel'.split()

def samples(device, key):
    name = 'Apex Oval ' + device
    file = root / name / (name + '.djson')
    doc = json.loads(file.read_bytes())
    with zipfile.ZipFile(str(file) + '.ressources') as archive:
        art = {Path(k).stem: Image.open(io.BytesIO(archive.read(k)))
               for k in archive.namelist() if k.startswith('Race')}
    variables = doc['Variables']['DashboardVariables']
    expression = next(v['ValueExpression']['Expression'] for v in variables if v['VariableName']=='ApexPalette')
    for theme, packed in re.findall(r"(?:case '(\w+)':)?root.colors='([^']+)'", expression):
        theme = theme or 'original'
        colors = dict(zip(slots, re.findall('#FF[0-9A-F]{6}', packed), strict=True))
        palette = {'Apex'+k:v for k,v in colors.items()}
        palette.update(OvalHeader='#FF111921' if theme=='original' else colors['Header'],
                       OvalStrip='#FF111921' if theme=='original' else colors['Panel'],
                       OvalBand=colors['Gear'])
        for group in doc['Screens'][1]['Items']:
            if not group['Visible']:
                continue
            for item in group['Childrens']:
                if not item['Visible']:
                    continue
                for prop, binding in item.get('Bindings', {}).items():
                    if prop.endswith('Color'):
                        matches = re.findall(r'\[variable\.(\w+)\]',binding['Formula']['Expression'])
                        if matches:
                            item[prop] = palette[matches[-1]]
        image = render(doc, art)
        image.quantize(colors=256).save(output / f'{key}_{theme}.png', optimize=True)

if __name__ == '__main__':
    output.mkdir(exist_ok=True)
    samples('DT8', 'DT8')
    samples('Waykron 7', 'Way')
