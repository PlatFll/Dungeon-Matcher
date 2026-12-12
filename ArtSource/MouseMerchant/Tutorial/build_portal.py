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
    radius = (24, 21, 17)[frame]
    for y in range(80):
        for x in range(80):
            dx, dy = x - 39.5, y - 48.5
            d = dx*dx + dy*dy
            if d >= radius**2:
                continue
            if d < (radius-4)**2:
                color = (36, 23, 46, 255)
            elif d >= (radius-1)**2:
                color = (97, 52, 26, 255)
            elif dx*dx + (dy+1.2)**2 >= (radius-1)**2:
                color = (233, 154, 26, 255)
            else:
                color = (255, 222, 70, 255)
            pixels[x,y] = color
    return cel


def portrait(source, drop=0):
    cel = ring(0)
    for y in range(source.height):
        for x in range(source.width):
            # Only the body stays inside. The ears, head, hat, feather,
            # whiskers and both paws pass in front of the yellow rim.
            body = (x < 23 and y >= 39) or (x < 46 and y > 44 and not (23 <= x <= 37 and y >= 49))
            px, py = x + 5, y + 8 + drop
            if body and (px-39.5)**2 + (py-48.5)**2 >= 20**2:
                continue
            color = source.getpixel((x,y))
            if color[3]:
                cel.putpixel((px,py), color)
    return cel


def squeeze_poses():
    # The cleaned key poses are registered as a single LibreSprite export.
    sheet = Image.open(HERE / 'Squeeze.png').convert('RGBA')
    assert sheet.size == (640, 160)
    return [sheet.crop((x,y,x+80,y+80)) for y in (0,80) for x in range(0,640,80)]


def sparkle(age):
    cel = Image.new('RGBA', (80,80))
    draw = ImageDraw.Draw(cel)
    radius = [12,8,5,2,0,0][age]
    if radius:
        draw.ellipse((40-radius,49-radius,39+radius,48+radius), '#f6bc57', '#823641', 2)
        if radius > 4:
            draw.ellipse((43-radius,52-radius,36+radius,45+radius), '#fff3bd')
    if age == 5:
        return cel
    for i in range(15):
        angle = i * math.tau/15
        reach = 7 + age*3 + (i*7 % 6)
        x, y = round(40+math.cos(angle)*reach), round(49+math.sin(angle)*reach)
        size = max(0, 3 - (age+i%3)//2)
        if not size: continue
        color = ['#fff1ad','#f9a23e','#ff8fd0'][i%3]
        draw.line((x-size,y,x+size,y),color)
        draw.line((x,y-size,x,y+size),color)
    return cel


def build(libre):
    happy = merchant.STILL
    poses = squeeze_poses()
    assert poses[0].tobytes() == ring(0).tobytes()
    frames = poses[:15] + [portrait(happy)]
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
        frames.append(portrait(merchant.raised_paw(lift, tilt)))
    # Dip forward and fold the ears before the feather slips below the rim.
    frames += [portrait(happy, -1), poses[15], poses[10], poses[9], poses[8]]
    frames += poses[6::-1]
    frames += [ring(1),ring(2)] + [sparkle(i) for i in range(6)]
    frames += lifted
    assert len(frames) == 64
    merchant.W = merchant.H = 80
    merchant.EDITABLE = HERE
    merchant.save_clip('TutorialPortal', frames, 50, libre, columns=8)


if __name__ == '__main__':
    build(sys.argv[1])
