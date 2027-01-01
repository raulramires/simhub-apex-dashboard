"""Refresh Road samples and packages from the two native dashboard layouts."""
import io
import json
import sys
import zipfile
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'Oval'))
from render import render


def package(name):
    layout = ROOT / name / (name + '.djson')
    doc = json.loads(layout.read_bytes())
    with zipfile.ZipFile(str(layout) + '.ressources') as resources:
        flag = Image.open(io.BytesIO(resources.read('Flag_checkered.png'))).convert('RGBA')
    for screen in doc['Screens']:
        for item in screen['Items']:
            if item['Name'] == 'Last race':
                item['Visible'] = False
    for group in doc['Screens'][1]['Items']:
        if group['Name'].startswith('06 '):
            group['Visible'] = False
        for panel in group.get('Childrens', []):
            for field in panel.get('Childrens', []):
                if field['Name'] in ('Lap count compact', 'Lap count extended', 'Flag alert'):
                    field['Visible'] = False
    render(doc, {'Flag_checkered': flag}, screen=0).save(str(layout)+'.00.png')
    race = render(doc, {})
    for suffix in ('.01.png', '.png'):
        race.save(str(layout)+suffix)
    with zipfile.ZipFile(ROOT / 'packages' / (name+'.simhubdash'), 'w') as archive:
        for ext in ('', '.00.png', '.01.png', '.metadata', '.png', '.ressources'):
            archive.writestr(zipfile.ZipInfo(name+'/'+layout.name+ext),
                             Path(str(layout)+ext).read_bytes(), compress_type=zipfile.ZIP_DEFLATED)


if __name__ == '__main__':
    for device in ['DT8', 'Waykron 7']:
        package('Apex '+device)
