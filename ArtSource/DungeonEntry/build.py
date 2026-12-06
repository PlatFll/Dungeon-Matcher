"""Build the entry wall and four registered shards from native Dungeon Matcher artwork."""
import math
import struct
import zlib
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps

source = Path(__file__).resolve().parent
repo = source.parents[1]
kit = repo / 'Assets/_Game/Art/DungeonPixelLab'
out = repo / 'Assets/_Game/Resources/UI/DungeonEntry'
out.mkdir(parents=True, exist_ok=True)
size = (512, 1024)
def blank():
    return Image.new('RGBA', size)
def art(name):
    return Image.open(kit / (name + '.png')).convert('RGBA')
def stamp(layer, image, x, y):
    layer.alpha_composite(image, (x, y))

wall, arch, lamps = blank(), blank(), blank()
tiles = [art('Wall/' + name) for name in ['Wall_A_Quiet','Wall_B_VioletStone','Wall_C_SoftWear','Wall_D_DeepStone']]
for row,y in enumerate(range(0,size[1],48)):
    for col,x in enumerate(range(-24 if row%2 else 0,size[0],48)):
        stamp(wall, tiles[(col*7+row*3+row//4)%4], x, y)
# The central recess is quieter than the load text and illuminated crystal.
ink = ImageDraw.Draw(arch)
cx,cy = 256,429
for j in range(19):
    a,b = math.pi+j*math.pi/19, math.pi+(j+1)*math.pi/19
    def arc(angle,rx,ry):
        return (round(cx+rx*math.cos(angle)), round(cy+ry*math.sin(angle)))
    mid=(a+b)/2
    face=[arc(a,154,180),arc(mid,154,180),arc(b,154,180),arc(b,132,158),arc(mid,132,158),arc(a,132,158)]
    ink.polygon(face,fill=['#51415e','#49394f','#59455f','#4b3d5a'][j%4],outline='#191322')
    ink.line(face[:3],fill='#766482',width=2)
    ink.line(face[3:6],fill='#33273f',width=3)
    ink.line([face[0],face[5]],fill='#695471',width=2)
for x in (114,398):
    for y in range(cy,711,28):
        stamp(arch,art('Support/Support_Core'),x-13,y)
    for y in (cy-5,574,708):
        stamp(arch,art('Support/Support_Capital'),x-14,y)
    stamp(arch,art('Support/Support_Foot'),x-14,719)
    stamp(lamps,art('Torch/Torch_Fixture'),x-16,500)
    flame=art('Torch/Torch_Flame')
    # Pink fire uses the same stepped silhouette as the approved torch.
    colors=sorted({c for c in flame.getdata() if c[3]},key=lambda c:sum(c[:3]))
    ramp=['#461344','#82245e','#c63493','#fb60bd','#fface4','#ffedf7']
    palette={c:tuple(bytes.fromhex(ramp[round(i*(len(ramp)-1)/max(1,len(colors)-1))][1:]))+(c[3],) for i,c in enumerate(colors)}
    flame.putdata([palette.get(c,c) for c in flame.getdata()])
    stamp(lamps,flame,x-16,500)
# Carved keystone and recess lip give the arch a readable crown at phone scale.
ink.polygon([(246,248),(266,248),(263,270),(256,277),(249,270)],fill='#594660',outline='#211928')
ink.line([(247,249),(265,249),(263,256)],fill='#917697',width=2)
ink.line([(251,254),(256,250),(261,254),(256,262),(251,254)],fill='#ad83ae')
composite=Image.alpha_composite(Image.alpha_composite(wall,arch),lamps)
for name,box in [('Upper',(0,0,512,512)),('Lower',(0,512,512,1024))]:
    composite.crop(box).save(out/(name+'.png'))
native=Image.open(source/'Crystal-PixelLab.png').convert('RGBA')
native=native.crop(native.getbbox()).resize((52,78),Image.Resampling.NEAREST)
halo=Image.new('RGBA',(128,128))
hd=ImageDraw.Draw(halo)
for radius,alpha in [(58,3),(49,7),(39,12),(29,22)]:
    hd.ellipse((64-radius,64-radius,64+radius,64+radius),fill=(240,55,193,alpha))
for x,y,r in [(15,55,2),(101,47,2),(110,78,1),(35,30,1),(86,98,2)]:
    hd.line((x-r,y,x+r,y),fill='#d977bf')
    hd.line((x,y-r,x,y+r),fill='#d977bf')
hd.arc((17,52,112,83),14,85,fill='#bf589f')
hd.arc((17,52,112,83),193,226,fill='#bf589f')
halo.save(out/'Halo.png')
core=Image.new('RGBA',(23,23))
cd=ImageDraw.Draw(core)
cd.polygon([(11,0),(14,8),(22,11),(14,14),(11,22),(8,14),(0,11),(8,8)],fill='#ec479e')
cd.polygon([(11,3),(13,9),(19,11),(13,13),(11,19),(9,13),(3,11),(9,9)],fill='#ffd5ef')
cd.polygon([(11,7),(15,11),(11,15),(7,11)],fill='#fff6fd')
core.save(out/'Core.png')
rule=Image.new('RGBA',(184,12))
rd=ImageDraw.Draw(rule)
for x in (0,99):
    rd.line((x,5,x+84,5),fill='#715277')
    rd.line((x,6,x+84,6),fill='#2d253b')
rd.polygon([(91,1),(96,6),(91,11),(86,6)],fill='#b35593',outline='#291832')
rd.line([(88,6),(91,3),(93,5)],fill='#f6b5ed')
rule.save(out/'TipRule.png')
shards=[Image.new('RGBA',native.size) for _ in range(4)]
for y in range(native.height):
    for x in range(native.width):
        left=x<26+(0 if y<38 else -1)
        top=y<39+(x-26)//5
        shards[(0 if left else 1)+(0 if top else 2)].putpixel((x,y),native.getpixel((x,y)))
for n,s in enumerate(shards):
    s.save(out/f'Shard{n}.png')
# Named pixel layers in native LibreSprite documents, preserving their registration.
def ase(path, frames):
    layers=frames[0][1]
    w,h=layers[0][1].size
    def chunk(kind,data):return struct.pack('<IH',len(data)+6,kind)+data
    encoded=[]
    for index,(duration,layers) in enumerate(frames):
        chunks=[]
        for n,(name,im) in enumerate(layers):
            if index==0:
                label=name.encode()
                chunks.append(chunk(0x2004,struct.pack('<6HB3xH',3,0,0,0,0,0,255,len(label))+label))
            chunks.append(chunk(0x2005,struct.pack('<HhhBH7xHH',n,0,0,255,2,w,h)+zlib.compress(im.tobytes(),9)))
        payload=b''.join(chunks)
        encoded.append(struct.pack('<IHHH2xI',16+len(payload),0xf1fa,len(chunks),duration,len(chunks))+payload)
    body=b''.join(encoded)
    head=struct.pack('<I5HIH',128+len(body),0xa5e0,len(frames),w,h,32,1,100)
    path.write_bytes(head.ljust(128,b'\0')+body)
ase(source/'Gate.aseprite',[(100,[('Masonry',wall),('Arch and piers',arch),('Crystal sconces',lamps)])])
ase(source/'Crystal.aseprite',[(100,[(f'Shard {i+1}',s) for i,s in enumerate(shards)])])

# A 30-exposure editable study of the continuous, interruptible runtime loop.
def smooth(value):
    value=max(0,min(1,value))
    return value*value*(3-2*value)
frames=[]
for i in range(30):
    phase=i/30
    amount=smooth((phase-.10)/.34)*(1-smooth((phase-.56)/.35))
    layers=[('Halo',halo)]
    pulse=Image.new('RGBA',halo.size)
    glow=core.copy()
    glow.putalpha(glow.getchannel('A').point(lambda value:round(value*amount)))
    pulse.alpha_composite(glow,(53,53))
    layers.append(('Core',pulse))
    for j,s in enumerate(shards):
        layer=Image.new('RGBA',halo.size)
        x=round(15*amount)*(-1 if j%2==0 else 1)
        y=round(12*amount)*(-1 if j<2 else 1)
        layer.alpha_composite(s,(38+x,25+y))
        layers.append((f'Shard {j+1}',layer))
    frames.append((45,layers))
ase(source/'CrystalLoop.aseprite',frames)
