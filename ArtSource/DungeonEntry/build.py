"""Rebuild the native gate layers and Unity films from the retained PixelLab sources."""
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
    # Extend the cropped illustration with actual bonded courses above its crown,
    # beyond the piers and below the floor. Wide phones can see the outer wings.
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


def dressed_stone():
    native = Image.open(source/'Masonry/00.png').convert('RGBA')
    layer = blank((256, 512))
    # Recover the left bowl cropped by the generator from its complete right
    # counterpart. Keep the brick bond asymmetric through the recessed center.
    for x in range(42, 215):
        dx = x - 128
        original = 89 + round(dx * 1.18)
        for y in range(256):
            sx = 178-original if original < 28 and y > 78 else original
            if sx < 0:
                sx = 178-original
            if 0 <= sx < native.width:
                layer.putpixel((x, y+98), native.getpixel((sx, y)))
    # Side returns run from the top course to a shared stone sill. Broken edges
    # and alternating projecting bonds make the outer piers meet the wall.
    d=ImageDraw.Draw(layer)
    rng=random.Random(33)
    for side in [-1,1]:
        for y in range(99,341,17):
            xx=128+side*86
            w=rng.randrange(4,11)
            poly=[(xx,y),(xx+side*w,y+1),(xx+side*(w+1),y+4),
                  (xx+side*w,y+14),(xx,y+16)]
            d.polygon(poly,fill='#32233d',outline='#21192d')
            d.line([poly[0],poly[1],poly[2]],fill='#503653')
    # The brazier light is registered to the bowl. Dark mortar receives much
    # less light than the stone bevels and the column faces next to the fire.
    composite=Image.alpha_composite(extended_wall(),layer)
    # Continue the threshold down the phone as a flagstone floor. Its grout lines
    # recede toward the recess and its upper courses meet the illustrated sill.
    floor=ImageDraw.Draw(composite)
    floor.rectangle((0,353,255,511),fill='#21192c')
    floor.rectangle((0,353,255,354),fill='#57445b')
    floor.rectangle((0,355,255,358),fill='#37293e')
    floor.line((0,359,255,359),fill='#191222')
    for row,(y,h) in enumerate([(360,10),(370,12),(382,15),(397,19),(416,24),(440,31),(471,41)]):
        width=31+row*5
        for col in range(-8,9):
            a=(col+row%2*.5)*width
            b=a+width
            spread=1+h/(y-230)
            x0,x1=round(128+a),round(128+b)
            u0,u1=round(128+a*spread),round(128+b*spread)
            face=[(x0+2,y+1),(x1-2,y+1),(u1-2,y+h-3),(u1-4,y+h-1),
                  (u0+2,y+h-1),(u0+1,y+h-3)]
            floor.polygon(face,fill=rng.choice(['#493748','#423144','#443248','#3b2d40']))
            floor.line([(x0+3,y+1),(x1-3,y+1)],fill='#59465a')
            floor.line([(u0+3,y+h-2),(u1-5,y+h-2),(u1-2,y+h-4)],fill='#302335')
            if rng.randrange(4)==0:
                floor.line([(x0+8,y+2),(x0+11,y+3),(x0+13,y+3)],fill='#503b50')
    light=blank(composite.size)
    for y in range(512):
        for x in range(256):
            r,g,b,_=composite.getpixel((x,y))
            lum=(r+g+b)/3
            side=math.exp(-(((abs(x-128)-73)/20)**2 + ((y-222)/23)**2))
            relic=math.exp(-(((x-128)/45)**2 + ((y-241)/45)**2))
            lit=(round(side*9)/9 + round(relic*5)*.065)*min(1,lum/42)
            violet=min(1,lum/46)
            composite.putpixel((x,y),(min(255,int(r*1.09+5*violet)),
                int(g*.89),min(255,int(b*1.14+7*violet)),255))
            if lit>0:
                light.putpixel((x,y),(234,88,217,min(150,round(lit*104))))
    return composite,light


def flames():
    frames=[]
    for i,(tip,bend,lick,ember) in enumerate([(24,19,11,0),(27,20,14,1),(29,22,16,2),
                                                (26,23,14,3),(23,20,12,4),(21,18,10,5)]):
        im=blank((48,48));d=ImageDraw.Draw(im)
        d.polygon([(16,39),(13,34),(13,30),(16,26),(17,21),(18,24),(21,19),
                   (bend,15),(bend+2,10),(tip,7),(tip-1,12),(tip+2,18),
                   (27,24),(29,22),(31,17+lick//4),(31,25),(34,30),
                   (33,35),(30,40),(27,42),(19,42)],fill='#822279')
        d.polygon([(16,35),(16,31),(21,24),(22,20),(bend+2,16),
                   (tip,12),(tip,17),(26,22),(26,26),(29,24),(31,28),
                   (32,33),(29,38),(26,40),(20,40)],fill='#dd40bb')
        d.polygon([(18,34),(20,29),(23,27),(24,21+(i%3)),(26,26),(26,31),
                   (29,29),(29,34),(27,38),(24,39),(20,38)],fill='#ff89dd')
        d.polygon([(21,35),(22,33),(24,30),(26,33),(26,36),(24,38),(22,37)],fill='#ffe4ee')
        if i<4:
            d.line((30+i//2,15-i*2,31+i//2,14-i*2),fill='#e84ec2')
        if i>1:
            d.point((16-(i-2)//2,22-(i-2)*2),fill='#f789d7')
        frames.append(im)
    return frames


def magic_halo():
    im=blank((224,224));d=ImageDraw.Draw(im)
    for r,a in [(101,5),(88,8),(70,12),(48,15)]:
        d.ellipse((112-r,112-r,112+r,112+r),fill=(248,54,192,a))
    def orbit(t):
        return round(112+102*math.cos(t)),round(112+34*math.sin(t)-21*math.cos(t))
    for start,end in [(5,48),(98,137),(160,199),(223,249),(304,339)]:
        line=[orbit(math.radians(t)) for t in range(start,end+1,2)]
        d.line(line,fill=(212,78,200,190))
        d.line(line[len(line)//3:2*len(line)//3+1],fill=(255,161,233,240))
    for x,y,r in [(31,63,2),(194,147,1),(140,23,2),(68,199,1),(16,125,2)]:
        d.line((x-r,y,x+r,y),fill='#c466ac');d.line((x,y-r,x,y+r),fill='#e996ce')
        d.point((x,y),fill='#ffe1f5')
    return im


def tip_rule():
    im=blank((248,10));d=ImageDraw.Draw(im)
    for x0,x1 in [(4,116),(131,243)]:
        d.line((x0,4,x1,4),fill='#99659d')
        d.line((x0,5,x1,5),fill='#3c2449')
    for x,r in [(3,2),(124,4),(244,2)]:
        d.polygon([(x,5-r),(x+r,5),(x,5+r),(x-r,5)],fill='#c075b5',outline='#442947')
        d.point((x,4),fill='#ffe1f4')
    return im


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
    folder = source/'CompactCrystal'
    def native(path):
        return Image.open(path).convert('RGBA').resize((32,32),nearest)
    closed, opened = [native(folder/name) for name in ('Closed.png','Open.png')]
    palette = sorted(set(closed.getdata()) - {(0,0,0,0)})

    def clean(path):
        im = native(path)
        # Restore the approved material ramp and hard transparent edges after registration.
        lookup = {c: min(palette, key=lambda p: sum((p[k]-c[k])**2 for k in range(3)))
                  if c[3]>=128 else (0,0,0,0) for c in set(im.getdata())}
        im.putdata([lookup[c] for c in im.getdata()])
        return im

    frames = [closed] + [clean(folder/'Opening'/f'{i:02}.png') for i in range(1,8)]
    frames += [opened] + [clean(folder/'Closing'/f'{i:02}.png') for i in range(1,8)]
    release=isolated_islands(frames[8])
    assert all(im.getbbox() for im in release)
    # Remove the swelling glint from the generated opening. The ivory center
    # stays on the lock while the facets travel with the gate leaves.
    core = release[2]
    frames[1] = closed.copy()
    ImageDraw.Draw(frames[1]).line((10,13,14,9),fill=(255,240,250,255))
    for index in range(2,7):
        repair = (13,14,18,19) if index==2 else (13,13,19,20)
        frames[index].paste((0,0,0,0),repair)
        frames[index].alpha_composite(core)
    joined=blank(opened.size)
    for im in release:
        joined.alpha_composite(im)
    assert joined.tobytes()==frames[8].tobytes()
    # At runtime each endpoint also gets half the neighboring frame exposure.
    times=[240]+[80]*7+[280]+[80]*7
    ase(source/'CrystalLoop.aseprite',[(ms,[('PixelLab facets',im)]) for ms,im in zip(times,frames)])
    ase(source/'Crystal.aseprite',[(100,list(zip(('Upper facets','Lower facets','Core'),release)))])
    # LibreSprite flattens the editable loop and the three registered release plates.
    libre = os.environ.get('LIBRESPRITE_EXE', str(Path.home()/'Downloads/libresprite-development-windows-x86_64/libresprite.exe'))
    with tempfile.TemporaryDirectory() as temporary:
        temp = Path(temporary)
        env = dict(os.environ, APPDATA=temporary)
        subprocess.run([libre,'-b',str(source/'CrystalLoop.aseprite'),'--sheet-type','rows',
                        '--sheet-width','128','--sheet',str(temp/'loop.png')], env=env, check=True)
        packed = blank((128,160))
        packed.paste(Image.open(temp/'loop.png').convert('RGBA'),(0,0))
        for i, name in enumerate(('Upper facets','Lower facets','Core')):
            subprocess.run([libre,'-b','--layer',name,str(source/'Crystal.aseprite'),
                            '--save-as',str(temp/'plate.png')], env=env, check=True)
            packed.paste(Image.open(temp/'plate.png').convert('RGBA'),(i*32,128))
        assert packed.tobytes() == atlas(frames+release,4).tobytes()
        packed.save(out/'CrystalCycle.png')
    return frames


if __name__=='__main__':
    base,emission=dressed_stone()
    base=base.resize((512,1024),nearest)
    emission=emission.resize(base.size,nearest)
    gate=Image.alpha_composite(base,emission)
    ase(source/'Gate.aseprite',[(100,[('Stonework',base),('Brazier and relic light',emission)])])
    gate.crop((0,0,512,512)).save(out/'Upper.png')
    gate.crop((0,512,512,1024)).save(out/'Lower.png')
    fire=flames()
    atlas(fire,6).save(out/'BrazierFlames.png')
    ase(source/'Brazier.aseprite',[(125,[('Flame',im)]) for im in fire])
    magic_halo().save(out/'Halo.png')
    tip_rule().save(out/'TipRule.png')
    motion()
