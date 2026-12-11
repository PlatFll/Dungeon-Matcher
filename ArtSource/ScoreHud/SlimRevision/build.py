"""Register the PixelLab originals and export the native HUD via LibreSprite."""
from pathlib import Path
import hashlib
import math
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
frame = blank((182,38))
# Remove duplicate bevel rows at the top and bottom, extending only the flat
# vertical section. The top lip and lower shadow each have three native rows.
rows = [0,2,3] + list(range(5,14)) + [14]*14 + list(range(15,24)) + [26,27,29]
for dst, src in enumerate(rows):
    frame.paste(raw_frame.crop((0,src,182,src+1)), (0,dst))
rim, inset = blank(frame.size), blank(frame.size)
# Neutral silver from the original Options bevel and the navy used inside
# the hand-edited ability and powerup holders.
silver = {
    "000001": "11101b", "000010": "11101b", "171e35": "171622",
    "243941": "343341", "445861": "565568", "768097": "89899c",
    "a3acb6": "c2c1d0", "e6eef1": "eceaf2",
}
for y in range(frame.height):
    for x in range(frame.width):
        color = frame.getpixel((x, y))
        if color[:3] == (1, 24, 36):
            inset.putpixel((x, y), (28, 36, 56, 255))
        elif color[3]:
            rgb = bytes.fromhex(silver[bytes(color[:3]).hex()])
            rim.putpixel((x, y), (*rgb, 255))
still("ScoreFrameSlim", [("Navy inset", inset), ("Silver rails", rim)], "BattlePresentation/Silver")

# The close-up correction has a hexagonal outline with equal upper/lower cuts,
# a straight ridge and four uninterrupted planes. The PixelLab paint supplies
# the native ivory. Re-register each face to the 16 x 24 occupied rectangle.
paint = master("closeup")
ivory = max((count, rgb) for count, rgb in paint.getcolors(65536)
            if rgb[3] and min(rgb[:3]) > 230)[1]
def crystal_cels(density):
    size = (20*density,26*density)
    silhouette, facets, gleam, core, rising, seam = (blank(size) for _ in range(6))
    # Coordinates are authored in the original HUD registration. Rasterize at the
    # destination grid so the narrow bevel and diamond retain a real slope.
    for y in range(size[1]):
        for x in range(size[0]):
            u,v = (x+.5)/density, (y+.5)/density
            half_width = min(8, (v-1)*1.035, (25-v)*1.035)
            radius = abs(u-10)
            if half_width <= 0 or radius > half_width:
                continue
            silhouette.putpixel((x,y), (53,29,64,255))
            side = 8-radius
            slope = min((v-1)*1.035-radius,(25-v)*1.035-radius) / math.sqrt(1+1.035**2)
            if min(side,slope) < .76:
                continue
            if u < 10:
                color = (249,169,227) if v < 8.75+.59*(u-2) else (250,112,201)
            elif v < 13.47-.59*(u-10):
                color = (226,65,165)
            else:
                color = (152,24,99) if u > 18-.50*(v-8.75) else (199,42,138)
            facets.putpixel((x,y),color+(255,))
            if u < 9.7 and 2.7 < v < 9.5 and 11.72 < u+v < 13.16 and v < 8.78+.59*(u-2):
                gleam.putpixel((x,y),(255,240,250,255))
            if abs(u-10)/1.70 + abs(v-13.30)/3.35 <= 1:
                core.putpixel((x,y),ivory)
            # Register a fine charged seam to the same center and diagonal cut.
            axial = abs(u-10) < max(.26,.51/density)
            diagonal = abs(v-13.3+.69*(u-10)) < max(.30,.51/density)
            if (axial and 7 < v < 18.5) or (diagonal and 9.5 < u < 13.5):
                rising.putpixel((x,y),(255,214,239,255))
            if (axial and 3.7 < v < 22.0) or (diagonal and 3.8 < u < 16.5):
                seam.putpixel((x,y),(255,224,245,255))
    # Let the warm ivory center remain in front of both seam strengths.
    base = [("Plum contour",silhouette),("Four pink facets",facets),("Upper left bevel",gleam)]
    core_layer = [("Ivory diamond",core)]
    return [base+core_layer,base+[("Waking seam",rising)]+core_layer,
            base+[("Contained energy",seam)]+core_layer]


def composite(layers):
    result = blank(layers[0][1].size)
    for _, layer in layers:
        result.alpha_composite(layer)
    return result


crystals = {}
for density in (1,2,3):
    states = crystal_cels(density)
    suffix = "" if density == 1 else f"_{density}x"
    for name,layers in zip(("ScoreCrystal","ScoreCrystalRising","ScoreCrystalCharged"),states):
        still(name+suffix,layers)
    clean,_,charged = map(composite,states)
    assert clean.getchannel("A").tobytes() == charged.getchannel("A").tobytes()
    crystals[density] = (clean,charged)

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
rose_ramp = ["#351d40","#781552","#961760","#c52a88","#e445a8","#fa71c9","#f9a8e2","#fdf6eb"]
def travel_film(density):
    clean,charged = crystals[density]
    canvas = (48*density,48*density)
    frames = []
    for index, ms in enumerate([240]+[80]*7+[280]+[80]*7):
        pose, energy = blank(canvas), blank(canvas)
        if index in (0,1,2,3,15):
            pose.alpha_composite(charged,(14*density,11*density))
            if index in (1,2,3):
                draw=ImageDraw.Draw(energy)
                draw.line([(21*density,27*density),(27*density,21*density)],
                          fill=["#ffdbef","#fff2fa","#ffdbef"][index-1],width=density)
        else:
            x,y=index%4*48,index//4*48
            shards=old_film.crop((x,y,x+48,y+48)).resize((39,44),Image.Resampling.NEAREST)
            parts=[blank((48,48)),blank((48,48))]
            for sy in range(shards.height):
                for sx in range(shards.width):
                    r,g,b,a=shards.getpixel((sx,sy))
                    if a:
                        rank=min(7,round((.32*r+.50*g+.18*b)/255*7))
                        ImageDraw.Draw(parts[int(rank>=6)]).point((sx+4,sy+2),fill=rose_ramp[rank])
            pose,energy=(part.resize(canvas,Image.Resampling.NEAREST) for part in parts)
        frames.append((ms,[("Registered facets",pose),("Fracture light",energy)]))
    name = "TravelCrystal" if density == 1 else f"TravelCrystal_{density}x"
    export(name, frames, columns=4)
    film = Image.open(ui/"Transition"/(name+".png")).convert("RGBA")
    box = tuple(n*density for n in (14,11,34,37))
    assert film.crop(box).tobytes() == charged.tobytes()


for density in crystals:
    travel_film(density)
(here/"NativeManifest.json").write_text(json.dumps(manifest, indent=2)+"\n")

# Art-only registration proof; the in-game evidence contains the live text.
def preview():
    swatch = Image.new("RGB",(186,123),"#272332")
    for row,(name,portion) in enumerate([("ScoreCrystal",0),("ScoreCrystalRising",.54),("ScoreCrystalCharged",1)]):
        plate=Image.open(ui/"BattlePresentation/Silver/ScoreFrameSlim.png").convert("RGBA")
        def put(sprite, position, extent=None):
            part=Image.open(ui/"Transition"/(sprite+".png")).convert("RGBA")
            if extent:
                part=part.resize(extent,Image.Resampling.NEAREST)
            plate.alpha_composite(part,position)
        put(name,(154,6))
        put("ScoreTrack",(12,25),(135,7))
        if portion:
            put("ScoreFill",(12,25),(round(135*portion),7))
        for milestone in [12,40,70]:
            put("DiamondClaimed" if milestone<=100*portion else "DiamondUpcoming",(10+round(135*milestone/100),26))
        swatch.paste(plate,(2,1+row*41),plate)
    review=here/"Review"
    review.mkdir(exist_ok=True)
    swatch.save(review/"Native.png")
    swatch.resize((swatch.width*4,swatch.height*4),Image.Resampling.NEAREST).save(review/"Native-4x.png")

preview()
