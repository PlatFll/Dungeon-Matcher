"""Build the HUD crystal and travel films from the native gate and PixelLab smoke."""
from pathlib import Path
import sys
from PIL import Image, ImageDraw, ImageFilter

source = Path(__file__).resolve().parent
repo = source.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(source.parent / 'DungeonEntry'))
from build import ase, atlas

out = repo / 'Assets/_Game/Resources/UI/Transition'
out.mkdir(exist_ok=True, parents=True)
gate = Image.open(repo/'Assets/_Game/Resources/UI/DungeonEntry/CrystalCycle.png').convert('RGBA')
palette = ['#301039','#601447','#91226c','#bc2886','#da36a1','#ed51bc','#fa83d6','#ffb0eb','#ffdbf6','#fff6fe']


def crystal(i):
    x, y = i % 4 * 128, i // 4 * 128
    pic = gate.crop((x,y,x+128,y+128)).resize((36,36), Image.Resampling.NEAREST)
    alpha = pic.getchannel('A').point(lambda a: 255 if a >= 128 else 0)
    table = Image.new('P',(1,1))
    values = list(bytes.fromhex(''.join(c[1:] for c in palette)))
    table.putpalette(values + values[:3] * (256-len(palette)))
    pic = pic.convert('RGB').quantize(palette=table,dither=Image.Dither.NONE).convert('RGBA')
    pic.putalpha(alpha)
    edged = Image.new('RGBA',(36,36),palette[0]);edged.putalpha(alpha.filter(ImageFilter.MaxFilter(3)))
    edged.alpha_composite(pic)
    frame=Image.new('RGBA',(48,48));frame.alpha_composite(edged,(6,6))
    if i in (0,1,2,3,15):
        d=ImageDraw.Draw(frame);r=3 if i in (1,2) else 2
        d.polygon([(24,23-r),(25,22),(24+r+1,23),(25,24),(24,24+r),(23,24),(21-r+1,23),(23,22)], fill='#fff6fe')
    return frame


frames=[crystal(i) for i in range(16)]
icon=frames[0].crop((14,11,34,37))
assert frames[0].getbbox()[0]>=14 and frames[0].getbbox()[2]<=34
assert frames[0].getbbox()[1]>=11 and frames[0].getbbox()[3]<=37
icon.save(out/'ScoreCrystal.png')
spark=Image.new('RGBA',(3,3))
d=ImageDraw.Draw(spark);d.line((0,1,2,1),fill='white');d.line((1,0,1,2),fill='white')
spark.save(out/'ChargeStar.png')
atlas(frames,4).save(out/'TravelCrystal.png')
ase(source/'TravelCrystal.aseprite',[(ms,[('Rose crystal',im)]) for ms,im in zip([240]+[80]*7+[280]+[80]*7,frames)])

smoke=[]
for p in sorted((source/'Smoke').glob('*.png'))[:8]:
    im=Image.open(p).convert('RGBA')
    assert im.size==(64,64)
    # Remove compression fringes while keeping the outline and deliberate wisps.
    im.putalpha(im.getchannel('A').point(lambda a:255 if a>=128 else 0))
    smoke.append(im)
if smoke:
    assert len(smoke)==8
    ase(source/'TravelSmoke.aseprite',[(105,[('Rolling smoke',im)]) for im in smoke])
    atlas(smoke,4).save(out/'TravelSmoke.png')
