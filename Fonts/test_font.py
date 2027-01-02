"""Check the delivered font without installing it or loading SimHub."""
from itertools import product

import uharfbuzz as hb
from fontTools.ttLib import TTFont
from PIL import ImageFont

from build import DIGIT_WIDTH, OUTPUT, SOURCE


def advances(font, text):
    buf = hb.Buffer()
    buf.add_str(text)
    buf.guess_segment_properties()
    hb.shape(font, buf)
    return [p.x_advance for p in buf.glyph_positions]


def main():
    original, apex = TTFont(SOURCE), TTFont(OUTPUT)
    assert apex['name'].getDebugName(4) == 'Apex Display Bold'
    for key in (0, 13, 14):
        assert apex['name'].getDebugName(key) == original['name'].getDebugName(key)
    assert apex.getBestCmap().keys() == original.getBestCmap().keys()
    assert apex['OS/2'].usWeightClass == 700
    digits = '0123456789'
    font = hb.Font(hb.Face(OUTPUT.read_bytes()))
    assert advances(font, digits) == [DIGIT_WIDTH] * 10
    assert advances(font, '+-−') == [540] * 3
    for a, b in product(digits + '.:%°+-−', repeat=2):
        if a.isdigit() or b.isdigit():
            assert advances(font, a+b) == advances(font, a)+advances(font, b), a+b
    for value, size, width in [('100.0', 77, 209), ('100.0', 108, 305),
                               ('1000 / 1000', 26, 156), ('1000/~1500', 26, 156),
                               ('GO', 240, 332), ('GO', 270, 416),
                               ('PITS CLOSED', 15, 96), ('100.25', 51, 172),
                               ('12:34.567', 58, 332), ('12:34.567', 54, 332),
                               ('53.2%', 126, 462), ('500 / 500', 30, 164)]:
        assert sum(advances(font, value))*size/1000 <= width, value
    for path in (SOURCE, OUTPUT):
        worst = 0
        for size in (62, 76, 84, 112, 138, 156, 202, 267, 330, 405, 500):
            face = ImageFont.truetype(str(path), size)
            for char in digits + 'NR':
                left, _, right, _ = face.getmask(char).getbbox()
                error = abs(left + right - face.getlength(char))/2
                worst = max(worst, error)
        print(f'{path.stem}: maximum horizontal error {worst:.2f} px across 132 samples')
        if path == OUTPUT:
            assert worst <= 1.0
    print('Character coverage, naming, kerning, number widths and field sizes passed.')


if __name__ == '__main__':
    main()
