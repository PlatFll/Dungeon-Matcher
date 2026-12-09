"""Register the three PixelLab originals and export the native HUD via LibreSprite."""
from pathlib import Path
import hashlib
import json
import os
import subprocess
import sys
import tempfile
from PIL import Image, ImageDraw

here = Path(__file__).resolve().parent
repo = here.parents[2]
ui = repo / "Assets/_Game/Resources/UI"
sys.path.insert(0, str(here.parents[1] / "DungeonEntry"))
sys.dont_write_bytecode = True
from build import ase, atlas

libre = os.environ.get("LIBRESPRITE_EXE", str(Path.home() / "Downloads/libresprite-development-windows-x86_64/libresprite.exe"))
source = here / "Editable"
source.mkdir(exist_ok=True)
manifest = {}


def blank(size):
    return Image.new("RGBA", size)


def master(name):
    file = here / "PixelLab" / (name + ".png")
    image = Image.open(file).convert("RGBA")
    x,y,right,bottom = image.getbbox()
    with tempfile.TemporaryDirectory() as temp:
        registered_file = Path(temp)/"trimmed.png"
        subprocess.run([libre,"-b",str(file),"--crop",f"{x},{y},{right-x},{bottom-y}",
                        "--save-as",str(registered_file)],env=dict(os.environ,APPDATA=temp),
                       check=True,capture_output=True)
        trimmed=Image.open(registered_file).convert("RGBA")
        assert trimmed.size==(right-x,bottom-y)
        return trimmed


def registered(image, size, extent):
    result = blank(size)
    result.alpha_composite(image.resize(extent, Image.Resampling.NEAREST),
                           ((size[0]-extent[0])//2, (size[1]-extent[1])//2))
    return result


def record(name, file):
    image = Image.open(file).convert("RGBA")
    manifest[name] = {"file": file.relative_to(repo).as_posix(), "size": image.size,
                      "occupied": image.getbbox(), "alpha": sorted(set(image.getchannel("A").tobytes())),
                      "palette": sorted({"#%02x%02x%02x" % rgb[:3] for _,rgb in image.getcolors(65536) if rgb[3]}),
                      "sha256": hashlib.sha256(file.read_bytes()).hexdigest()}


def export(name, frames, folder="Transition", columns=1):
    file = source / (name + ".aseprite")
    target = ui / folder / (name + ".png")
    ase(file, frames)
    first = frames[0][1][0][1]
    expected = []
    for _, layers in frames:
        composite = blank(first.size)
        for _, layer in layers:
            composite.alpha_composite(layer)
        expected.append(composite)
    with tempfile.TemporaryDirectory() as temp:
        env = dict(os.environ, APPDATA=temp)
        args = [libre, "-b", str(file)]
        if len(frames) == 1:
            args += ["--save-as", str(target)]
        else:
            args += ["--sheet-type", "rows", "--sheet-width", str(columns * first.width), "--sheet", str(target)]
        subprocess.run(args, env=env, check=True, capture_output=True)
    image = Image.open(target).convert("RGBA")
    assert image.tobytes() == atlas(expected, columns).tobytes(), name
    record(name, target)
    manifest[name].update(editable=file.name, editable_sha256=hashlib.sha256(file.read_bytes()).hexdigest(),
                          frame_ms=[ms for ms, _ in frames], pivot=[0.5, 0.5])


def still(name, layers, folder="Transition"):
    export(name, [(100, layers)], folder)


raw_frame = master("frame")
frame = blank((182,32))
# Remove duplicate bevel rows at the top and bottom, extending only the flat
# vertical section. The top lip and lower shadow each have three native rows.
rows = [0,2,3] + list(range(5,14)) + [14]*8 + list(range(15,24)) + [26,27,29]
for dst, src in enumerate(rows):
    frame.paste(raw_frame.crop((0,src,182,src+1)), (0,dst))
rim, inset = blank(frame.size), blank(frame.size)
for y in range(frame.height):
    for x in range(frame.width):
        color = frame.getpixel((x, y))
        if color[:3] == (1, 24, 36):
            inset.putpixel((x, y), (24, 40, 60, 255))
        elif color[3]:
            rim.putpixel((x, y), color)
still("ScoreFrameSlim", [("Navy inset", inset), ("Silver rails", rim)], "BattlePresentation/Silver")

clean = registered(master("clean"), (20, 26), (16, 24))
face = ImageDraw.Draw(clean)
for y in range(10,16):
    for x in range(6,14):
        if min(clean.getpixel((x,y))[:3]) > 169:
            face.point((x,y),fill="#ee7faa" if x<10 else "#dd5697")
face.polygon([(10,10),(11,12),(10,15),(9,13)],fill="#ffedf8")
charged = registered(master("charged"), (20, 26), (16, 24))
# Keep the selected outline and broad facets. Transfer only interior rose-white
# accents from the edit; preserve the seed sprite at all boundary pixels.
seam = blank(clean.size)
for y in range(3, 23):
    for x in range(3, 17):
        color = charged.getpixel((x, y))
        if color[3] and min(color[:3]) >= 201 and all(clean.getpixel(p)[3] for p in
                ((x-1,y), (x+1,y), (x,y-1), (x,y+1))) and abs(x-(18-y*.65))<2.2:
            seam.putpixel((x,y), (255, 217, 241, 255))
draw = ImageDraw.Draw(seam)
draw.line([(5,18),(8,15),(9,15),(11,12),(12,12),(15,9)], fill="#fff2fa")
draw.line([(10,14),(11,15),(13,15)], fill="#ffa2db")
seam.putalpha(Image.composite(seam.getchannel("A"), blank(clean.size).getchannel("A"), clean.getchannel("A")))
rising = blank(clean.size)
rising.paste(seam.crop((8, 11, 13, 16)), (8, 11))
still("ScoreCrystal", [("Pink facets", clean)])
still("ScoreCrystalRising", [("Pink facets", clean), ("Waking seam", rising)])
still("ScoreCrystalCharged", [("Pink facets", clean), ("Contained energy", seam)])
full = Image.alpha_composite(clean, seam)
assert full.getchannel("A").tobytes() == clean.getchannel("A").tobytes()

for name, colors in {"ScoreTrack": ("#20172e","#33233e","#503051"),
                     "ScoreFill": ("#ffb4de","#ee53a3","#b12f79")}.items():
    strip = Image.new("RGBA", (1,7), colors[1])
    strip.putpixel((0,0), Image.new("RGBA",(1,1),colors[0]).getpixel((0,0)))
    strip.putpixel((0,6), Image.new("RGBA",(1,1),colors[2]).getpixel((0,0)))
    still(name, [("Recess" if name=="ScoreTrack" else "Rose fill", strip)])

for name, rim_color, center, light in [
        ("DiamondUpcoming","#b2adbd","#252336","#f1eefa"),
        ("DiamondQueued","#a97539","#ffda71","#fff2b3"),
        ("DiamondClaimed","#ac7231","#edab41","#ffdc80")]:
    image=blank((5,5))
    draw=ImageDraw.Draw(image)
    draw.polygon([(2,0),(4,2),(2,4),(0,2)], fill=rim_color)
    draw.line([(0,2),(2,0),(3,1)],fill=light)
    draw.polygon([(2,1),(3,2),(2,3),(1,2)],fill=center)
    if name != "DiamondUpcoming":
        draw.point((2,1),fill=light)
        draw.line([(4,2),(2,4)],fill="#643c2c")
    still(name,[("Reward diamond", image)])

# The original hand-registered LibreSprite film supplies the actual separation,
# rotation and return drawings. Use the new intact silhouette at the two ends.
with tempfile.TemporaryDirectory() as temp:
    tmp = Path(temp)/"prior.png"
    subprocess.run([libre,"-b",str(here.parent/"TravelCrystal.aseprite"),"--sheet-type","rows",
                    "--sheet-width","192","--sheet",str(tmp)],env=dict(os.environ, APPDATA=temp),check=True,capture_output=True)
    old_film = Image.open(tmp).convert("RGBA")
rose_ramp = ["#451436","#681547","#ae336f","#dd5697","#ee7faa","#f6b1d2","#ffdbef","#fff2fa"]
travel=[]
for index, ms in enumerate([240]+[80]*7+[280]+[80]*7):
    pose, energy = blank((48,48)), blank((48,48))
    if index in (0,1,2,3,15):
        pose.alpha_composite(clean,(14,11))
        energy.alpha_composite(seam,(14,11))
        if index in (1,2,3):
            ImageDraw.Draw(energy).line([(21,27),(23,24),(24,24),(27,21)],
                                        fill=["#ffdbef","#fff2fa","#ffdbef"][index-1])
    else:
        x,y=index%4*48,index//4*48
        shards=old_film.crop((x,y,x+48,y+48)).resize((39,44),Image.Resampling.NEAREST)
        for sy in range(shards.height):
            for sx in range(shards.width):
                r,g,b,a=shards.getpixel((sx,sy))
                if a:
                    rank=min(7,round((.32*r+.50*g+.18*b)/255*7))
                    layer=energy if rank>=6 else pose
                    ImageDraw.Draw(layer).point((sx+4,sy+2),fill=rose_ramp[rank])
    travel.append((ms,[("Registered facets",pose),("Fracture light",energy)]))
export("TravelCrystal", travel, columns=4)
atlas_first = Image.open(ui/"Transition/TravelCrystal.png").convert("RGBA").crop((14,11,34,37))
assert atlas_first.tobytes() == full.tobytes()
(here/"NativeManifest.json").write_text(json.dumps(manifest, indent=2)+"\n")

# Art-only registration proof; the in-game evidence contains the live text.
def preview():
    swatch = Image.new("RGB",(186,105),"#272332")
    for row,(name,portion) in enumerate([("ScoreCrystal",0),("ScoreCrystalRising",.54),("ScoreCrystalCharged",1)]):
        plate=Image.open(ui/"BattlePresentation/Silver/ScoreFrameSlim.png").convert("RGBA")
        def put(sprite, position, extent=None):
            part=Image.open(ui/"Transition"/(sprite+".png")).convert("RGBA")
            if extent:
                part=part.resize(extent,Image.Resampling.NEAREST)
            plate.alpha_composite(part,position)
        put(name,(158,3))
        put("ScoreTrack",(9,21),(145,7))
        if portion:
            put("ScoreFill",(9,21),(round(145*portion),7))
        for milestone in [12,40,70]:
            put("DiamondClaimed" if milestone<=100*portion else "DiamondUpcoming",(7+round(145*milestone/100),22))
        swatch.paste(plate,(2,1+row*35),plate)
    review=here/"Review"
    review.mkdir(exist_ok=True)
    swatch.save(review/"Native.png")
    swatch.resize((744,420),Image.Resampling.NEAREST).save(review/"Native-4x.png")

preview()
