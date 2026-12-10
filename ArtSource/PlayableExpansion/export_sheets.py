"""Bake sprite strips in the Unity project's native pixel grid."""
from pathlib import Path
import json
from PIL import Image, ImageOps

here=Path(__file__).resolve().parent
out=here.parents[1]/'Assets/_Game/Art/PlayableExpansion'
out.mkdir(parents=True,exist_ok=True)
times=json.loads((here/'Motion/timing.json').read_text())
box=Image.open(here/'Approved/music-box-empty.png').convert('RGBA')
icons={'werewolf':(50,24,92,53),'marionette':(14,4,43,29),'cthulhu':(49,14,89,56),'doll':(15,23,33,36)}

def center_werewolf(strip, width, count):
    frames = [strip.crop((i * width, 0, (i + 1) * width, strip.height)) for i in range(count)]
    # Frame zero is the same standing pose in both clips. Keep the bite registered
    # to that pose while giving the extended snout enough room at full resolution.
    bounds = [frame.getchannel('A').getbbox() for frame in frames]
    center = (bounds[0][0] + bounds[0][2] + 1) // 2
    radius = 4 + max(max(center - left, right - center) for left, _, right, _ in bounds)
    result = Image.new('RGBA', (2 * radius * count, strip.height))
    for i, frame in enumerate(frames):
        cell = frame.crop((center - radius, 0, center + radius, strip.height))
        result.paste(cell, (i * 2 * radius, 0))
    return result

for key,clip in times.items():
    actor,phase=key.split('-')
    art=Image.open(here/'Motion'/f'{key}.png').convert('RGBA')
    w,h=clip['cell'];count=len(clip['source_frames'])
    if actor=='werewolf':
        art=center_werewolf(art,w,count)
    if actor=='doll':
        if phase=='idle':
            art.save(out/'doll-menu-idle.png')
        strip=Image.new('RGBA',((w+4)*count,h+33))
        for i in range(count):
            frame=art.crop((i*w,0,(i+1)*w,h))
            strip.alpha_composite(box,(i*(w+4)+9,h-9))
            # The ballet toes meet row 69. Register the battle idle to the same lid.
            strip.alpha_composite(frame,(i*(w+4)+2,1 if phase=='idle' else 0))
        art=strip
    art.save(out/f'{key}.png')
    if phase!='action':continue
    item=Image.open(here/'Approved'/f'{key}.png').convert('RGBA').crop(icons[actor]);item=item.crop(item.getbbox())
    if actor=='doll':item=box
    item.thumbnail((46,30),Image.Resampling.NEAREST)
    glyph=Image.new('RGBA',(50,34));glyph.alpha_composite(item,((50-item.width)//2,(34-item.height)//2))
    glyph.save(out/f'{actor}-color.png')
    muted=ImageOps.colorize(ImageOps.grayscale(glyph),'#292335','#fff5ec').convert('RGBA');muted.putalpha(glyph.getchannel('A'));muted.save(out/f'{actor}-silver.png')
