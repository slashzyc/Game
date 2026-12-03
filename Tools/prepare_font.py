from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

root = Path(__file__).resolve().parents[1]
source = root / "Tools/FontSource/NotoSansSC-Regular.ttf"
out = root / "Assets/SecondPerson/Common/Fonts/SecondPersonSansSC-Regular.ttf"
if not out.exists():
    font = TTFont(source)
    instantiateVariableFont(font, {"wght": 400}, inplace=True)
    for record in font["name"].names:
        replacements = {1:"SecondPerson Sans SC", 2:"Regular", 3:"SecondPersonSansSC-Regular-1.0", 4:"SecondPerson Sans SC Regular", 6:"SecondPersonSansSC-Regular", 16:"SecondPerson Sans SC", 17:"Regular"}
        if record.nameID in replacements:
            record.string = replacements[record.nameID].encode(record.getEncoding())
    font.save(out)
print("Static 400-weight OFL font:", out)
