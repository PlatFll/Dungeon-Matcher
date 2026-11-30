"""Draw the picker furniture at its native pixel grid. Labels and portraits live in Unity."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps

OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Resources/UI/UpgradePick"
INK, CHARCOAL, PAPER = "#161423", "#282735", "#ead7b6"
SILVER = ("#454255", "#868393", "#c7c2c7", "#fcf3e7")
GOLD = ("#78411e", "#b5762c", "#efa638", "#fff1a5")
GREEN = ("#22483d", "#307855", "#65c67b", "#c3ffc0")
BLUE = ("#223b75", "#316bb1", "#59bef1", "#d9faff")
AMETHYST = ("#49245c", "#863e9e", "#d77ce9", "#fff0ff")

def blank(w,h):
    return Image.new("RGBA", (w,h))

def octagon(box, cut):
    x,y,r,b = box
    return [(x+cut,y),(r-cut,y),(r,y+cut),(r,b-cut),(r-cut,b),(x+cut,b),(x,b-cut),(x,y+cut)]

def rim(d,box,metal,face,cut=7):
    x,y,r,b = box
    for n,color in enumerate((INK,metal[0],metal[2],metal[1],metal[0],face)):
        points = octagon((x+n,y+n,r-n,b-n), max(1,cut-n//2))
        d.polygon(points,fill=color)
        if n in (2,3):
            d.line(points[7:]+points[:2], fill=metal[3 if n==2 else 2])

def gem(d,x,y,r,pal):
    d.polygon([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],fill=INK)
    d.polygon([(x,y-r+1),(x+r-1,y),(x,y+r-1),(x-r+1,y)],fill=pal[1])
    d.polygon([(x,y-r+1),(x,y),(x-r+1,y)],fill=pal[3])
    d.polygon([(x,y),(x+r-1,y),(x,y+r-1)],fill=pal[0])
    d.line([(x,y-r+2),(x,y)],fill=pal[2])

def shell():
    img=blank(58,58); d=ImageDraw.Draw(img)
    rim(d,(0,0,57,57),SILVER,CHARCOAL,11)
    for flip in (False,True):
        cap=blank(16,16); q=ImageDraw.Draw(cap)
        q.polygon([(0,11),(11,0),(15,0),(15,3),(3,15),(0,15)], fill=GOLD[1])
        q.line([(0,11),(11,0),(15,0)],fill=GOLD[3])
        for right in (False,True):
            piece=ImageOps.mirror(cap) if right else cap
            img.alpha_composite(ImageOps.flip(piece) if flip else piece,(42 if right else 0,42 if flip else 0))
    # A cut stone joint and a reflected highlight repeat only at the four ends;
    # the section Unity stretches across the middle contains uninterrupted rails.
    for x in (15,42):
        d.line([(x,1),(x-1,2),(x-1,4)],fill=SILVER[0])
        d.point((x+1,2),fill=SILVER[3])
        d.line([(x,53),(x,55),(x+1,56)],fill=SILVER[0])
    for y in (15,42):
        d.line([(1,y),(4,y+1)],fill=SILVER[0])
        d.line([(53,y-1),(56,y)],fill=SILVER[0])
    return img

def row(tier,palette,extra):
    img=blank(316,92+extra); d=ImageDraw.Draw(img)
    rim(d,(0,0,315,91+extra),palette,CHARCOAL)
    d.polygon([(78,34),(308,34),(308,81+extra),(304,85+extra),(78,85+extra)],fill="#a18c82")
    d.polygon([(79,36),(308,36),(308,79+extra),(303,83+extra),(79,83+extra)],fill=PAPER)
    d.line([(80,36),(306,36)], fill="#fff0d2")
    # Folds only at the ends leave the central reading surface quiet.
    d.polygon([(79,80+extra),(86,80+extra),(90,78+extra),(94,78+extra),(92,81+extra),(85,83+extra),(79,83+extra)],fill="#dcc5a8")
    d.polygon([(305,37),(308,37),(308,49),(306,45),(306,41),(303,40)],fill="#ddc6a9")
    rim(d,(7,8+extra//2,77,83+extra//2),palette,"#20212d",6)
    for x in (13,71):
        for y in (14+extra//2,77+extra//2):
            d.rectangle((x-1,y-1,x+1,y+1),fill=palette[0])
            d.point((x-1,y-1),fill=palette[3])
    for x in (26,159,285):
        d.line([(x,2),(x-1,3),(x-1,4)],fill=palette[0])
    if tier>=1:
        for x in (13,302):
            gem(d,x,4,3,palette)
    if tier>=2:
        d.line([(81,4),(125,4),(129,3)],fill=palette[3])
        d.line([(185,88+extra),(287,88+extra)],fill=palette[2])
        gem(d,307,82+extra,4,palette)
    if tier==3:
        for x,sign in ((8,1),(307,-1)):
            for y,dy in ((8,1),(83+extra,-1)):
                d.polygon([(x-sign*5,y+7*dy),(x-sign*5,y),(x,y-dy*5),
                           (x+sign*15,y-dy*5),(x+sign*6,y-dy*2),(x+sign,y+dy)],fill=GOLD[2])
                gem(d,x,y,4,GOLD)
    return img

def header():
    img=blank(316,90);d=ImageDraw.Draw(img)
    # Two laurel sprigs frame the title without reducing its text area.
    sprig=blank(37,38); q=ImageDraw.Draw(sprig)
    q.line([(4,2),(5,13),(10,24),(20,31),(33,36)],fill=GOLD[1],width=2)
    for x,y in [(5,11),(9,21),(16,29),(24,34)]:
        for pts in [[(x,y),(x-5,y-3),(x-5,y-8),(x-2,y-6)],[(x,y),(x+1,y-9),(x+4,y-12),(x+5,y-6)]]:
            q.polygon(pts,fill=GOLD[2]);q.line(pts[1:3],fill=GOLD[3])
    img.alpha_composite(sprig,(8,22));img.alpha_composite(ImageOps.mirror(sprig),(271,22))
    crown=[(137,5),(148,12),(157,0),(167,12),(179,5),(174,24),(143,24)]
    d.polygon(crown,fill=GOLD[1],outline=INK)
    d.line(crown[:5],fill=GOLD[3],width=2)
    d.line([(144,20),(173,20)],fill=GOLD[2],width=3)
    gem(d,158,18,8,("#682343","#ac3058","#e84773","#ffe0ce"))
    d.line([(8,75),(307,75)],fill=SILVER[0]);d.line([(20,74),(295,74)],fill=SILVER[1])
    d.polygon(octagon((112,65,203,84),7),fill=GOLD[0])
    d.polygon(octagon((113,66,202,82),6),fill="#e2b16c")
    d.line([(120,66),(195,66)],fill=GOLD[3])
    for x in (104,211):gem(d,x,74,4,GOLD)
    return img

if __name__=="__main__":
    OUT.mkdir(parents=True,exist_ok=True)
    shell().save(OUT/"Shell.png")
    header().save(OUT/"Header.png")
    seal=blank(39,13);d=ImageDraw.Draw(seal)
    d.polygon([(0,4),(11,4),(16,6),(23,6),(28,4),(38,4),(32,8),(24,9),(19,12),(12,9),(6,8)],fill=GOLD[0])
    d.line([(0,4),(11,4),(16,6),(23,6),(28,4),(38,4)],fill=GOLD[3])
    gem(d,19,6,6,GOLD);seal.save(OUT/"Seal.png")
    for tier,(name,palette) in enumerate(zip(("Common","Uncommon","Rare","Epic"),(SILVER,GREEN,BLUE,AMETHYST))):
        for extra,suffix in [(0,""),(24,"Tall")]:
            row(tier,palette,extra).save(OUT/(name+suffix+".png"))
    img=blank(9,9);d=ImageDraw.Draw(img)
    d.line([(0,4),(8,4)],fill="#f4d5ae");d.line([(4,0),(4,8)],fill="#f4d5ae")
    gem(d,4,4,2,("#e8bf87","#ffe8c3","#fff8ed","#ffffff"));img.save(OUT/"Glint.png")
