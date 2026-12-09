"""Rebuild the loading wall and the compact crystal film."""
import math
import os
import random
import subprocess
import tempfile
import struct
import zlib
from pathlib import Path
from PIL import Image, ImageDraw

source = Path(__file__).resolve().parent
out = source.parents[1] / 'Assets/_Game/Resources/UI/DungeonEntry'
nearest = Image.Resampling.NEAREST


def blank(size):
    return Image.new('RGBA', size)


def ase(path, frames):
    """Lossless RGBA cels with named layers and millisecond exposure times."""
    w, h = frames[0][1][0][1].size
    def chunk(kind, data):
        return struct.pack('<IH', len(data) + 6, kind) + data
    encoded = []
    for index, (ms, layers) in enumerate(frames):
        chunks = []
        for n, (name, im) in enumerate(layers):
            if index == 0:
                label = name.encode()
                chunks.append(chunk(0x2004, struct.pack('<6HB3xH', 3, 0, 0, 0, 0, 0, 255, len(label)) + label))
            chunks.append(chunk(0x2005, struct.pack('<HhhBH7xHH', n, 0, 0, 255, 2, w, h) + zlib.compress(im.tobytes(), 9)))
        payload = b''.join(chunks)
        encoded.append(struct.pack('<IHHH2xI', 16 + len(payload), 0xf1fa, len(chunks), ms, len(chunks)) + payload)
    body = b''.join(encoded)
    head = struct.pack('<I5HIH', 128 + len(body), 0xa5e0, len(frames), w, h, 32, 1, 100)
    path.write_bytes(head.ljust(128, b'\0') + body)


def extended_wall():
    # Original bare masonry courses and seed from the loading gate.
    rng = random.Random(481)
    wall = Image.new('RGBA', (256, 512), '#171022')
    draw = ImageDraw.Draw(wall)
    for row, y in enumerate(range(-14, 512, 14)):
        x = -rng.randrange(5, 29)
        while x < 256:
            w = rng.randrange(22, 39)
            color = rng.choice(['#31213d', '#33253e', '#30243d', '#3c2948', '#362640'])
            draw.polygon([(x+2,y+1),(x+w-3,y+1),(x+w-1,y+3),(x+w-2,y+12),
                          (x+w-4,y+13),(x+2,y+13),(x,y+10),(x,y+3)],fill=color)
            draw.line([(x+2,y+2),(x+5,y+1),(x+w-5,y+1)],fill='#4a3456')
            draw.line([(x+w-2,y+3),(x+w-3,y+11),(x+w-6,y+12)],fill='#261c32')
            if rng.randrange(4)==0:
                draw.line([(x+6,y+1),(x+8,y+3),(x+7,y+5)],fill='#251c30')
            x += w
    return wall


def export_wall():
    wall = extended_wall()
    # Keep the violet grade used on the exposed perimeter of the original wall.
    def grade(color):
        r, g, b, a = color
        violet = min(1, (r + g + b) / (3 * 46))
        return (min(255, int(r * 1.09 + 5 * violet)), int(g * .89),
                min(255, int(b * 1.14 + 7 * violet)), a)
    ramp = {color: grade(color) for _, color in wall.getcolors()}
    wall.putdata([ramp[color] for color in wall.get_flattened_data()])
    wall = wall.resize((512,1024),nearest)
    ase(source/'Gate.aseprite',[(100,[('Bare masonry',wall)])])
    wall.crop((0,0,512,512)).save(out/'Upper.png')
    wall.crop((0,512,512,1024)).save(out/'Lower.png')


def isolated_islands(frame):
    """Partition only the *already separated* final pose for the wall reveal."""
    mask=frame.getchannel('A')
    remaining={(x,y) for y in range(frame.height) for x in range(frame.width) if mask.getpixel((x,y))}
    pieces=[blank(frame.size) for _ in range(3)]
    while remaining:
        pending=[remaining.pop()];group=[]
        while pending:
            x,y=pending.pop();group.append((x,y))
            for p in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if p in remaining:
                    remaining.remove(p);pending.append(p)
        cy=sum(y for x,y in group)/len(group)
        index=2 if (frame.width//2, frame.height//2) in group else (0 if cy<frame.height/2 else 1)
        for p in group:
            pieces[index].putpixel(p,frame.getpixel(p))
    return pieces


def atlas(images,cols):
    w,h=images[0].size
    packed=blank((w*cols,h*math.ceil(len(images)/cols)))
    for n,img in enumerate(images):
        packed.paste(img,((n%cols)*w,(n//cols)*h))
    return packed


def motion():
    folder = source/'LargeCrystal'
    def read_frame(path):
        return Image.open(path).convert('RGBA')

    closed, opened = [read_frame(folder/name) for name in ('Closed.png','Open.png')]
    palette = set(closed.get_flattened_data()) | set(opened.get_flattened_data())
    palette = sorted(c for c in palette if c[3])
    def clean(path):
        im = read_frame(path)
        lookup = {c: min(palette, key=lambda p: sum((p[k]-c[k])**2 for k in range(3)))
                  if c[3]>=128 else (0,0,0,0) for c in set(im.get_flattened_data())}
        im.putdata([lookup[c] for c in im.get_flattened_data()])
        return im

    opening = [closed] + [clean(folder/'Opening'/f'{i:02}.png') for i in range(1,8)] + [opened]
    # The joint closes along the same hinge path. Light runs down the bevel as it seats.
    closing = [im.copy() for im in reversed(opening[1:8])]
    for i, im in enumerate(closing):
        y = 15+i*3
        for x in range(im.width):
            for v in range(y,y+3):
                if im.getpixel((x,v))==(249,169,227,255) and x < 48:
                    im.putpixel((x,v),(255,240,250,255))
    frames = opening + closing
    release = isolated_islands(opened)
    joined = blank(opened.size)
    for part in release:
        assert part.getbbox()
        joined.alpha_composite(part)
    assert joined.tobytes()==opened.tobytes()
    times=[240]+[80]*7+[280]+[80]*7
    ase(source/'CrystalLoop.aseprite',[(ms,[('Facets and bevel',im)]) for ms,im in zip(times,frames)])
    ase(source/'Crystal.aseprite',[(100,list(zip(('Upper facets','Lower facets','Core'),release)))])

    burst = [read_frame(folder/'Burst-start.png')] + [clean(folder/'Burst'/f'{i:02}.png') for i in range(1,8)] + [read_frame(folder/'Burst-end.png')]
    assert burst[0].crop((24,24,120,120)).tobytes() == opened.tobytes()
    # A single pin of ivory at impact joins the separating shards and their radial flash.
    flash = blank(burst[0].size)
    ImageDraw.Draw(flash).polygon([(72,62),(74,70),(81,72),(74,74),(72,82),(70,74),(63,72),(70,70)],fill=(253,246,235,255))
    burst_layers=[(50,[('Crystal fragments',im),('Core flash',flash if i==1 else blank(im.size))]) for i,im in enumerate(burst)]
    ase(source/'CrystalBurst.aseprite',burst_layers)
    burst[1]=Image.alpha_composite(burst[1],flash)
    libre=os.environ.get('LIBRESPRITE_EXE',str(Path.home()/'Downloads/libresprite-development-windows-x86_64/libresprite.exe'))
    with tempfile.TemporaryDirectory() as temporary:
        temp=Path(temporary)
        env=dict(os.environ,APPDATA=temporary)
        def sheet(document,width,path):
            subprocess.run([libre,'-b',str(source/document),'--sheet-type','rows','--sheet-width',str(width),'--sheet',str(path)],env=env,check=True)
        width=4*closed.width
        sheet('CrystalLoop.aseprite',width,temp/'loop.png')
        packed=blank((width,5*closed.height))
        packed.paste(read_frame(temp/'loop.png'),(0,0))
        for i,name in enumerate(('Upper facets','Lower facets','Core')):
            subprocess.run([libre,'-b','--layer',name,str(source/'Crystal.aseprite'),'--save-as',str(temp/'plate.png')],env=env,check=True)
            packed.paste(read_frame(temp/'plate.png'),(i*closed.width,4*closed.height))
        assert packed.tobytes()==atlas(frames+release,4).tobytes()
        packed.save(out/'CrystalCycle.png')
        sheet('CrystalBurst.aseprite',3*burst[0].width,out/'CrystalBurst.png')
        assert read_frame(out/'CrystalBurst.png').tobytes()==atlas(burst,3).tobytes()
    return frames


if __name__=='__main__':
    export_wall()
    motion()
