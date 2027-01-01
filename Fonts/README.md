# Apex Display Bold 1.000

The display font for all six Apex dashboards derives from Exo 2 Bold 2.001, copyright 2013 The Exo 2 Project Authors. Distribute the font with the included [SIL Open Font License](OFL.txt).

Use **Apex Display** with weight **Bold**. Default digits occupy 608 units per 1,000 em. Letters stay proportional. The tabular 1 has a base, N and R have balanced side bearings, and sign widths match. Decimal points, colons, degree and percent signs retain individual widths.

Center the text using the font's natural advances and disable custom character widths and per-gear offsets. Keep the text field sized for its longest value. Road warning triangles use Segoe UI Symbol. Setup installs Apex Display for the current user. For manual imports, install ApexDisplay-Bold.ttf and restart SimHub.

## Rebuild and verify

Run from the repository root with Python, FontTools, Pillow and uharfbuzz available. The generator reads `Installer/Exo2-Bold.ttf` and writes only `Fonts/ApexDisplay-Bold.ttf`.

```powershell
python Fonts/build.py
python Fonts/test_font.py
```

The tests check character coverage, horizontal ink bounds for 12 gear symbols at 11 sizes, default shaping, punctuation and representative dashboard field widths. The raster measurements use FreeType through Pillow. They do not measure perceived visual weight or physical display output.
