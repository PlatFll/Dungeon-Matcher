"""Export native ice effects. Run with Pillow from any directory."""
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter
from rime import frost_sheen

GAME = Path(__file__).resolve().parents[2] / "Assets/_Game"
OUT = GAME / "Resources/Combat/BoardEnclosures"
FRAMES = 18
SPLITS = [
    [(13, 9), (19, 16), (18, 22), (27, 26), (25, 32), (34, 38)],
    [(18, 22), (13, 27), (14, 32)],
    [(66, 66), (58, 57), (60, 51), (50, 45), (51, 39), (45, 35)],
    [(58, 57), (51, 57), (46, 52)],
]


def strip(name, frames):
    size = frames[0].width
    result = Image.new("RGBA", (size * len(frames), size))
    for index, frame in enumerate(frames):
        result.paste(frame, (index * size, 0))
    result.save(OUT / (name + ".png"), optimize=True)


def cracked_face():
    face = Image.open(OUT / "heavy-ice-front.png").convert("RGBA")
    ink = ImageDraw.Draw(face)
    for branch in SPLITS:
        ink.line([(x+1, y) for x, y in branch], (231, 242, 243, 228), width=2)
        ink.line(branch, (60, 73, 88, 242), width=2)
    return face


def seep(index):
    # The pulse stays inside the two fractures. Even its quietest frame carries blue.
    result = Image.new("RGBA", (80, 80))
    ink = ImageDraw.Draw(result)
    for branch in SPLITS:
        for segment, (start, end) in enumerate(zip(branch, branch[1:])):
            wave = (1 + math.cos(math.tau * index / FRAMES - segment * .82)) / 2
            ink.line([start, end], (45, 147, 229, 142 + round(74*wave)), width=2)
            if wave > .5:
                mid = tuple((a+b)//2 for a, b in zip(start, end))
                ink.line([start, mid], (131, 237, 255, round(205*wave)))
    return result


def aurora(index, mask):
    phase = math.tau * index / FRAMES
    halo = Image.new("RGBA", mask.size, (115, 203, 255, 0))
    rim = ImageChops.subtract(mask.filter(ImageFilter.MaxFilter(7)), mask)
    halo.putalpha(rim.point(lambda a: round(a*(.22 + .07*math.sin(phase)))))
    ink = ImageDraw.Draw(halo)
    shift = round(2*math.sin(phase))
    ink.polygon([(17,48+shift),(44,21),(50,21),(17,55+shift)], (137,241,255,52))
    ink.polygon([(38,60),(61,42+shift),(61,48+shift),(45,60)], (201,170,255,43))
    ink.line([(10,17),(14,10),(49,10)], fill=(169,252,255,242), width=2)
    ink.line([(33,69),(63,69),(68,63),(68,46)], fill=(192,177,255,237), width=2)
    for i, (x,y,dx,dy) in enumerate([(17,9,1,-7),(33,9,-2,-7),(52,10,2,-9),
                                      (68,28,7,-3),(68,52,8,1),(55,70,2,8),(23,69,-2,6),(10,33,-8,-3)]):
        u = (index/FRAMES + i*.37) % 1
        alpha = round(244*math.sin(math.pi*u))
        if alpha > 45:
            x, y = round(x+dx*u), round(y+dy*u)
            length = 2 if i%3 == 0 and alpha > 157 else 1
            ink.line((x-length,y,x+length,y), (191,237,255,alpha))
            ink.line((x,y-length,x,y+length), (191,237,255,alpha))
    return halo


if __name__ == "__main__":
    strip("cracked-front", [cracked_face()])
    strip("seep", [seep(i) for i in range(FRAMES)])
    mask = Image.open(OUT / "bifrost-back.png").convert("RGBA").getchannel("A").point(lambda a: 255 if a else 0)
    strip("aurora", [aurora(i, mask) for i in range(FRAMES)])
    shadow = Image.new("RGBA", (80, 80))
    ImageDraw.Draw(shadow).ellipse((22,65,57,71), fill=(9,20,37,130))
    strip("bubble-shadow", [shadow])
    for kind, name in enumerate(["Ruby", "Amber_tri", "Topaz", "Emerald", "Sapphire (1)", "Amethyst"]):
        # Rime is registered to the actual sprite and clipped to its alpha.
        gem = Image.open(GAME / "Art/Gems" / (name+".png")).convert("RGBA")
        gem = gem.resize((64,64), Image.Resampling.NEAREST)
        strip("rime-"+str(kind), [frost_sheen(gem, math.tau*i/FRAMES) for i in range(FRAMES)])
