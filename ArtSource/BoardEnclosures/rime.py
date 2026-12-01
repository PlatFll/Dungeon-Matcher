"""Native facet rime from the approved frost and True Ice motion study."""
import math
from PIL import Image, ImageDraw, ImageChops

def flake(draw,x,y,r,c):
    draw.line((x-r,y,x+r,y),fill=c);draw.line((x,y-r,x,y+r),fill=c)

def frost_sheen(gem,t):
    frost=Image.new('RGBA',gem.size);d=ImageDraw.Draw(frost)
    mask=gem.getchannel('A')
    # Ice branching from the real left/top facet of this particular gem.
    pixels=mask.load();points=[]
    for x in range(6,59):
        ys=[y for y in range(3,61) if pixels[x,y]>160]
        if ys:points.append((x,min(ys),max(ys)))
    for k,(x,y,b) in enumerate(points):
        swell=(1+math.sin(t+0.13*x))*.5
        if (k+4)%25<12:
            for n in range(1,3+int(swell*2)):
                d.point((x,y+n),fill=(179,231,249,round((.5+.3*swell)*206)-18*n))
        if k%14 in (2,3,4):d.point((x,b-2),fill=(134,207,241,90))
    for group in [(.20,5),(.64,7),(.80,4)]:
        x,y,_=points[int(len(points)*group[0])];y+=1
        a=int(134+55*math.sin(t+x*.3)); span=group[1]
        for j in range(span):
            xx=x+j//3;yy=y+j
            d.point((xx,yy), fill=(216,247,255,a))
            if j in (1,4):
                d.line((xx-2,yy+1,xx,yy+2),fill=(159,213,239,a))
                d.line((xx+1,yy+1,xx+3,yy-1),fill=(214,245,254,a))
    for pos,offset in [(0.17,0),(0.62,2.2),(0.89,4.25)]:
        op=math.cos(t+offset)
        if op>.58:
            x,y,_=points[int(len(points)*pos)]
            flake(d,x,y+3,1 if op<.87 else 2,(230,251,255,int(200*op)))
    # Broken, travelling rime on opposite gem facets. Keep the center facet open.
    lo,top,hi,bot=mask.getbbox();travel=round(2*math.sin(t))
    for k in range(3, min(22,(hi-lo)//2)):
        yy=top+7+k
        xx=next((x for x in range(lo,hi) if pixels[x,yy]>190),None)
        if xx is None:continue
        width=3+round(2*math.cos(k*.37+t))
        d.line((xx+1,yy,xx+width,yy),fill=(166,227,247,168))
        if k%7 in (1,2):d.line((xx+width,yy,xx+width+4,yy-3),fill=(221,248,255,177))
    for k in range(4,18):
        yy=bot-k-3
        xx=next((x for x in range(hi-1,lo,-1) if pixels[x,yy]>165),None)
        if xx is None:continue
        d.line((xx-2-(k+travel)%3,yy,xx,yy),fill=(167,218,248,143))
    frost.putalpha(ImageChops.multiply(frost.getchannel('A'),mask));return frost
