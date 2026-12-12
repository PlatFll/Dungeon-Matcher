"""Compose the approved merchant with a plain yellow ring at native resolution.
Run with Python, Pillow and the path to LibreSprite as the sole argument.
"""
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import author_merchant as merchant

def ring(frame):
    # One contour, a flat yellow face and a single warm lower edge.
    cel = Image.new('RGBA', (80, 80))
    pixels = cel.load()
    radius = (36, 33, 28)[frame]
    for y in range(80):
        for x in range(80):
            dx, dy = x - 39.5, y - 38.5
            d = dx*dx + dy*dy
            if d >= radius**2:
                continue
            if d < (radius-5)**2:
                color = (36, 23, 46, 255)
            elif d >= (radius-1)**2:
                color = (97, 52, 26, 255)
            elif dx*dx + (dy+1.5)**2 >= (radius-1)**2:
                color = (233, 154, 26, 255)
            else:
                color = (255, 222, 70, 255)
            pixels[x,y] = color
    return cel


def portrait(source, drop=0, fold=0):
    cel = ring(0)
    # Keep the face at its original width. The two ears fold in at the lip
    # and relax independently of the cheek, feather, and raised paw.
    pose = source.copy()
    for x, w in ((0, 22), (52, 11)):
        ear = source.crop((x, 13, x+w, 38))
        inset = min(w-1, round(fold*w/22))
        pose.paste((0,0,0,0), (x, 13, x+w, 38))
        pose.paste(ear.resize((w-inset,25), Image.Resampling.NEAREST), (x if x else inset,13))
    for y in range(pose.height):
        for x in range(pose.width):
            px, py = x + 6, y + 8 + drop
            color = pose.getpixel((x,y))
            if color[3] and (px-39.5)**2+(py-38.5)**2 < 31**2:
                cel.putpixel((px,py),color)
    return cel


def sparkle(age):
    cel = Image.new('RGBA', (80,80))
    draw = ImageDraw.Draw(cel)
    radius = [18,12,6,2,0,0][age]
    if radius:
        draw.ellipse((40-radius,39-radius,39+radius,38+radius), '#f6bc57', '#823641', 2)
        if radius > 4:
            draw.ellipse((43-radius,42-radius,36+radius,35+radius), '#fff3bd')
    for i in range(15):
        angle = i * math.tau/15
        reach = 10 + age*4 + (i*7 % 9)
        x, y = round(40+math.cos(angle)*reach), round(39+math.sin(angle)*reach)
        size = max(0, 3 - (age+i%3)//2)
        if not size: continue
        color = ['#fff1ad','#f9a23e','#ff8fd0'][i%3]
        draw.line((x-size,y,x+size,y),color)
        draw.line((x,y-size,x,y+size),color)
    return cel


def build(libre):
    happy = merchant.STILL
    frames = [portrait(happy,drop,fold) for drop,fold in
              [(62,0),(49,2),(38,6),(27,9),(16,6),(6,3),(-2,0),(0,0)]]
    lifted = []
    for name in ('Happy','Helpful','Playful'):
        face = Image.open(merchant.RES / ('MerchantStall/Mouse'+name+'.png')).convert('RGBA')
        frames.append(portrait(face))
        lifted.append(portrait(face, -2))
        for mouth in ('MouthNarrow','MouthWide'):
            copy = face.copy()
            copy.alpha_composite(Image.open(merchant.OUT / (mouth+'.png')).convert('RGBA'))
            frames.append(portrait(copy))
            lifted.append(portrait(copy, -2))
    # Extend the shop wave over the lip of the hole so the mitten stays visible.
    for lift, tilt in [(2,0),(7,0),(12,-1),(16,-2),(16,0),(15,1),(16,-2),(16,0),(12,0),(6,0)]:
        pose = merchant.raised_paw(lift, tilt)
        cel = portrait(pose)
        for y in range(34,56):
            for x in range(48,63):
                if pose.getpixel((x,y)) != happy.getpixel((x,y)) and pose.getpixel((x,y))[3]:
                    cel.putpixel((x+6,y+8), pose.getpixel((x,y)))
        frames.append(cel)
    frames += [ring(1),ring(2)] + [sparkle(i) for i in range(6)]
    frames += lifted
    merchant.W = merchant.H = 80
    merchant.EDITABLE = HERE
    merchant.save_clip('TutorialPortal', frames, 55, libre)


if __name__ == '__main__':
    build(sys.argv[1])
