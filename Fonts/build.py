"""Build the standalone Apex Display prototype from the bundled OFL font."""
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._g_l_y_f import USE_MY_METRICS

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parent / 'Installer' / 'Exo2-Bold.ttf'
OUTPUT = HERE / 'ApexDisplay-Bold.ttf'
DIGIT_WIDTH = 608


def center(font, name, advance):
    glyf = font['glyf']
    glyph = glyf[name]
    offset = (advance - glyph.xMin - glyph.xMax) // 2
    if glyph.isComposite():
        for component in glyph.components:
            component.flags &= ~USE_MY_METRICS
            component.x += offset
    else:
        glyph.coordinates.translate((offset, 0))
    glyph.recalcBounds(glyf)
    font['hmtx'][name] = advance, glyph.xMin


def build():
    font = TTFont(SOURCE, recalcTimestamp=False)
    assert font['head'].unitsPerEm == 1000
    cmap = font.getBestCmap()
    # Make Exo's tabular forms the default even without OpenType feature controls.
    # Keep the original proportional glyphs as component sources.
    for code in range(48, 58):
        name = cmap[code] + '.tf'
        center(font, name, DIGIT_WIDTH)
        for table in font['cmap'].tables:
            if code in table.cmap:
                table.cmap[code] = name
    # The original font kerns dots and minus signs differently before 1 and 7.
    # Class zero carries no adjustment in this source. Keep normal letter kerning.
    for lookup in font['GPOS'].table.LookupList.Lookup:
        if lookup.LookupType != 2:
            continue
        for sub in lookup.SubTable:
            if sub.Format == 2:
                for code in range(48, 58):
                    sub.ClassDef2.classDefs.pop(cmap[code], None)
    # Preserve letter advances so names and labels keep their proportions.
    # The existing decimal point already has symmetrical 51-unit bearings.
    for char, width in {'N': 722, 'R': 647, ':': 254, '+': 540, '-': 540,
                        '\u2212': 540, '%': 888, '°': 332}.items():
        center(font, cmap[ord(char)], width)

    names = {1: 'Apex Display', 2: 'Bold', 3: '1.000;APEX;ApexDisplay-Bold',
             4: 'Apex Display Bold', 5: 'Version 1.000', 6: 'ApexDisplay-Bold',
             10: 'Dashboard derivative of Exo 2 Bold with centered tabular digits.'}
    naming = font['name']
    for platform, encoding, language in {(r.platformID, r.platEncID, r.langID)
                                          for r in naming.names if r.nameID == 1}:
        for key, value in names.items():
            naming.setName(value, key, platform, encoding, language)
    font['head'].fontRevision = 1.0
    font['OS/2'].recalcAvgCharWidth(font)
    font.save(OUTPUT)


if __name__ == '__main__':
    build()
