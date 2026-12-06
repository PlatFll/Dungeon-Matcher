"""Register PixelLab performance art on the production floor and box socket."""
from math import hypot
from pathlib import Path
from PIL import Image, ImageDraw

here = Path(__file__).resolve().parent
source = here.parent
assets = source.parents[1] / 'Assets/_Game'


def load(path):
    return Image.open(path).convert('RGBA')


def bake_poses():
    box = load(source / 'Approved/music-box-empty.png')
    strip = Image.new('RGBA', (73 * 3, 106))
    for i, filename in enumerate([source/'Approved/doll-action.png', here/'retire.png', here/'reverence.png']):
        pose = load(filename)
        cell = Image.new('RGBA', (73, 106))
        cell.alpha_composite(box, (9, 64))
        if i == 0:
            cell.alpha_composite(pose, (2, 0))
        else:
            pose = pose.crop(pose.getbbox())
            if pose.height > 68:
                pose = pose.resize((round(pose.width*68/pose.height),68), Image.Resampling.NEAREST)
            cell.alpha_composite(pose, ((73-pose.width)//2,69-pose.height))
        strip.paste(cell,(i*73,0))
    strip.save(assets/'Art/PlayableExpansion/doll-poses.png')

    # Five passing drawings per transition. The clips share the approved held
    # cels and the original grounded idle. The metal box never moves with her.
    passing = Image.new('RGBA', (73 * 5,106 * 4))
    revised = load(source/'IdleRevision/cels.png')
    for row, transition in enumerate(('12','23','31','30')):
        bodies = load(here/f'pass-{transition}.png')
        for i in range(5):
            body = bodies.crop((i*73,0,(i+1)*73,73))
            if transition=='30' and i>=2:
                x=(5+i)*73
                body=revised.crop((x,0,x+73,73))
            body.putalpha(body.getchannel('A').point(lambda a: 255 if a>=128 else 0))
            bounds = body.getbbox()
            cell = Image.new('RGBA',(73,106))
            cell.alpha_composite(box,(9,64))
            cell.alpha_composite(body,(0,69-bounds[3]))
            passing.paste(cell,(i*73,row*106))
    passing.save(assets/'Art/PlayableExpansion/doll-passing.png')


# Cubic spine from the portal lip to the tip. A short elevated coil unfolds
# through a single contact silhouette, then recoils back into the same opening.
stages = [
    (0, (200,78),(199,76),(197,75), .35),
    (1, (199,64),(205,55),(197,48), .70),
    (2, (196,40),(201,18),(180,11), 1),
    (3, (197,37),(177,2),(143,9), 1),
    (4, (193,43),(137,13),(70,29), 1),
    (6, (195,53),(95,77),(4,72), 1),
    (5, (193,53),(100,82),(7,76), 1),
    (4, (190,53),(114,67),(35,64), 1),
    (2, (190,62),(170,50),(131,50), .82),
    (0, (198,71),(197,69),(195,68), .45),
]


def spine(a,b,c,t):
    u=1-t
    return tuple(u**3*r+3*u*u*t*x+3*u*t*t*y+t**3*z
                 for r,x,y,z in zip((200,84),a,b,c))


def slam_cell(stage, portal):
    frame,a,b,c,opening=stage
    tex=load(here/f'slam-{frame}.png')
    left,_,right,_=tex.getbbox()
    root=right-7
    out=Image.new('RGBA',(216,96))
    mouth=portal.resize((max(3,round(31*opening)),max(2,round(10*opening))),Image.Resampling.NEAREST)
    xy=(200-mouth.width//2,84-mouth.height//2)
    out.alpha_composite(mouth,xy)
    limb=Image.new('RGBA',out.size)
    draw=ImageDraw.Draw(limb)
    for sx in range(left,root+1):
        occupied=[y for y in range(tex.height) if tex.getpixel((sx,y))[3]>127]
        if not occupied: continue
        t=(root-sx)/(root-left)
        midpoint=(occupied[0]+occupied[-1])/2
        x,y=spine(a,b,c,t)
        prev=spine(a,b,c,t-.006)
        nxt=spine(a,b,c,t+.006)
        dx,dy=nxt[0]-prev[0],nxt[1]-prev[1]
        length=max(.01,hypot(dx,dy))
        nx,ny=dy/length,-dx/length
        scale=(.39+.29*min(1,t*10))*opening
        for sy in occupied:
            color=tex.getpixel((sx,sy))
            points=[]
            for step,edge in [(-.52,-.56),(.52,-.56),(.52,.56),(-.52,.56)]:
                h=(sy-midpoint+edge)*scale
                points.append((round(x+step*dx+nx*h),round(y+step*dy+ny*h)))
            draw.polygon(points,fill=color)
    out.alpha_composite(limb)
    rim=mouth.crop((0,mouth.height//2+1,mouth.width,mouth.height))
    out.alpha_composite(rim,(xy[0],xy[1]+mouth.height-rim.height))
    return out


def bake_slam():
    folder=assets/'Resources/PlayableExpansion'
    portal=load(folder/'Rift.png').transpose(Image.Transpose.ROTATE_90)
    cells=[slam_cell(stage,portal) for stage in stages]
    # Two rows keep the texture below Unity's default mobile import limit.
    sheet=Image.new('RGBA',(5*216,2*96))
    for i,cell in enumerate(cells):
        sheet.paste(cell,((i%5)*216,(i//5)*96))
    sheet.save(folder/'FormationSlam.png')


if __name__=='__main__':
    bake_poses()
    bake_slam()
