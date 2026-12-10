"""Assemble native PixelLab poses into timed, editable combat motion."""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent
APPROVED = ROOT / "Approved"
RAW = ROOT / "PixelLab"
OUT = ROOT / "Motion"
OUT.mkdir(exist_ok=True)
actors = ("werewolf", "marionette", "doll", "cthulhu")
timings = {
    "werewolf": ([0,1,2,3], [420,180,140,210], [0,1,2,3,4,5,6,5,4,3,2,1,0], [70,65,70,65,55,45,115,55,65,85,100,110,150]),
    "marionette": ([0,1,2,3], [360,120,160,190], [0,1,2,3,4,5,6,4,2,1,0], [95,80,65,60,55,45,135,90,90,100,125]),
    "doll": ([0,1,2,3], [420,160,170,190], [0,1,2,3,4,5,6,5,4,3,2,1,0], [80,90,100,90,80,75,160,85,90,90,100,105,120]),
    "cthulhu": ([0,1,2,3], [480,160,180,150], [0,1,2,3,5,6,5,3,2,1,0], [90,80,75,65,55,200,60,75,85,90,130]),
}

def read(path):
    with Image.open(path) as image:
        return image.convert("RGBA")

def add_base(body, box):
    view = Image.new("RGBA",(body.width+4,body.height+33))
    view.alpha_composite(box,(9,body.height-9))
    view.alpha_composite(body,(2,0))
    return view

def render(directory=OUT):
    manifest = {}
    waltz = read(ROOT / "ChibiWaltz/bodies.png")
    def opening_body(index):
        # The battle grid has two extra pixels on either side of the body-only strip.
        x = index * 73 + 2
        return waltz.crop((x, 0, x + 69, 73))
    for actor in actors:
        neutral=read(APPROVED/f"{actor}-idle.png")
        contact=opening_body(6) if actor=="doll" else read(APPROVED/f"{actor}-action.png")
        box=read(APPROVED/"music-box-empty.png")
        for phase in ("idle","action"):
            k=f"{actor}-{phase}"
            standing = opening_body(0) if actor == "doll" and phase == "action" else neutral
            indices,durations=timings[actor][:2] if phase=="idle" else timings[actor][2:]
            frames=[]
            for idx in indices:
                f=read(RAW/f"{k}-{idx}.png")
                if idx==0: f=standing.copy()
                if phase=="action" and idx==6: f=contact.copy()
                if actor=="cthulhu" and 0<idx<6:
                    # The roughly rein­terpreted hood and face in the generated motion
                    # distract from the casting gesture. Keep their authored pixels.
                    if phase=="action":
                        fixed=neutral.copy()
                        fixed.paste((0,0,0,0),(52,30,f.width,52))
                        fixed.paste(f.crop((52,30,f.width,52)),(52,30))
                        fixed.paste(f.crop((68,5,f.width,30)),(68,5))
                        fixed.paste(f.crop((68,52,f.width,f.height)),(68,52))
                        f=fixed
                    else:
                        # Native breath anchored below the hood; brighten just the orb facets.
                        fixed=neutral.copy()
                        if idx==2:
                            fixed.paste(neutral.crop((1,4,67,41)),(1,3))
                        g=ImageDraw.Draw(fixed)
                        if idx in (1,3): g.point((12,20),fill="#e4bbff")
                        if idx==2: g.line((10,20,13,20),fill="#f5e5ff");g.line((12,19,12,22),fill="#f5e5ff")
                        f=fixed
                if actor=="doll" and phase=="action" and idx>0:
                    f=opening_body(idx)
                palette=f.getchannel("A").point(lambda a:255 if a>=128 else 0)
                f.putalpha(palette)
                assert f.size==neutral.size
                frames.append(f)
            assert frames[0].tobytes()==standing.tobytes()
            if phase=="action":
                assert frames[-1].tobytes()==standing.tobytes() and frames[indices.index(6)].tobytes()==contact.tobytes()
            strip=Image.new("RGBA",(neutral.width*len(frames),neutral.height))
            for i,frame in enumerate(frames): strip.alpha_composite(frame,(i*neutral.width,0))
            strip.save(directory/f"{k}.png")
            views=[add_base(f,box) if actor=="doll" else f for f in frames]
            previews=[]
            for f in views:
                matte=Image.new("RGB",f.size,"#2b2b3b"); matte.paste(f,(0,0),f)
                previews.append(matte.resize((matte.width*3,matte.height*3),Image.Resampling.NEAREST))
            previews[0].save(directory/f"{k}.gif",save_all=True,append_images=previews[1:],duration=durations,loop=0,disposal=2)
            manifest[k]={"cell":list(neutral.size),"source_frames":indices,"durations_ms":durations,
                         "loop":phase=="idle","contact_frame":indices.index(6) if phase=="action" else None,
                         "floor_from_bottom":neutral.height-standing.getbbox()[3] if actor=="doll" else 4,
                         "sha256":hashlib.sha256((directory/f"{k}.png").read_bytes()).hexdigest()}
    for key, clip in manifest.items():
        (directory/f"{key}.json").write_text(json.dumps(clip,indent=2)+"\n")
    (directory/"timing.json").write_text(json.dumps(manifest,indent=2)+"\n")
if __name__=="__main__":
    render()
