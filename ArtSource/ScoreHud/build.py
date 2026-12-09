"""Build the HUD crystal and travel films from the native gate and PixelLab smoke."""
from pathlib import Path
import sys
from PIL import Image

source = Path(__file__).resolve().parent
repo = source.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(source.parent / 'DungeonEntry'))
from build import ase, atlas

out = repo / 'Assets/_Game/Resources/UI/Transition'
out.mkdir(exist_ok=True, parents=True)
# The slim revision owns all current score and travel crystal exports.
# Run it in a separate interpreter so its editable-source helper resolves independently.
import subprocess
subprocess.run([sys.executable, str(source/'SlimRevision/build.py')], check=True)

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
