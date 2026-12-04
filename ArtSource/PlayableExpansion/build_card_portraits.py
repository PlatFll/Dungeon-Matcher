"""Illustrate each upgrade with approved PixelLab character pixels and its own native effect."""
from pathlib import Path
import json
import re
import uuid
from PIL import Image, ImageDraw

here = Path(__file__).resolve().parent
out = here.parents[1] / 'Assets/_Game/Resources/UI/UpgradePick/Portraits'
ink, ivory, gold, plum = '#231624', '#fff1da', '#e5a859', '#a65894'

def cut(actor, crop=None):
    img = Image.open(here/'Approved'/f'{actor}.png').convert('RGBA')
    return img.crop(crop or img.getbbox())

def clean_crop(img):
    mask = img.getchannel('A').convert('1').convert('L')
    labels = Image.new('L', img.size)
    blobs = []
    for y in range(mask.height):
        for x in range(mask.width):
            if mask.getpixel((x,y)) != 255: continue
            ImageDraw.floodfill(mask,(x,y),127)
            blob = mask.point(lambda value: 255 if value == 127 else 0)
            blobs.append((blob.histogram()[255],blob))
            mask.paste(0,mask=blob)
    for size, blob in blobs:
        if size >= 12: labels.paste(255,mask=blob)
    img.putalpha(labels)
    return img

def place(img, part, center, limit):
    part = part.crop(part.getbbox())
    part.thumbnail(limit, Image.Resampling.NEAREST)
    img.alpha_composite(part, (center[0]-part.width//2, center[1]-part.height//2))

def sparkle(d,x,y,tint=gold):
    d.line((x-3,y,x+3,y),fill=tint)
    d.line((x,y-4,x,y+4),fill=tint)
    d.point((x,y),fill=ivory)

def gem(d,x,y,tint):
    d.polygon([(x-4,y-3),(x+3,y-3),(x+5,y),(x,y+6),(x-5,y)], fill=tint, outline=ink)
    d.line((x-2,y-2,x+1,y-2), fill=ivory)

def music_note(d,x,y):
    d.ellipse((x-4,y-2,x+1,y+1), fill=gold, outline=ink)
    d.line((x+1,y-1,x+1,y-9,x+5,y-7),fill=gold,width=2)

def wolf(img,d,n):
    face = clean_crop(cut('werewolf-action',(50,16,94,53)))
    if n == 0:
        place(img,face,(28,28),(41,32))
        for x,y in [(25,37),(34,40),(43,37)]:
            d.polygon([(x-3,y),(x+3,y),(x+1,y+6),(x-2,y+9)],fill=ivory,outline=ink)
        sparkle(d,49,21)
    elif n == 1:
        for x in (21,30,39):
            d.line([(x,23),(x-2,20),(x+1,16),(x,13)],fill='#b9a0aa')
        d.ellipse((12,25,51,36),fill=ink)
        d.polygon([(13,31),(50,31),(47,42),(39,48),(24,48),(16,42)],fill='#a9635a',outline=ink)
        d.ellipse((15,26,48,35),fill='#e6ab64',outline='#693b38')
        d.line((35,30,49,16),fill=ink,width=4);d.line((35,29,49,15),fill='#bd875b',width=2)
        d.line((21,37,25,42,30,43),fill='#df9478',width=2)
        d.polygon([(19,29),(19,26),(22,25),(23,27),(25,25),(28,26),(28,29),(23,33)],fill='#cb6868',outline=ink)
        d.line((19,36,22,39),fill='#eeb7a0')
    elif n == 2:
        place(img,face,(26,29),(35,28))
        for x,sign in [(20,-1),(42,1)]:
            d.line((x,42,x+9*sign,42),fill=gold,width=3)
            d.polygon([(x+12*sign,42),(x+6*sign,37),(x+6*sign,47)],fill=gold,outline=ink)
    else:
        place(img,face,(28,33),(38,30))
        for x,y,col in [(43,26,'#d75664'),(48,37,'#55ad9c'),(40,46,'#9d71d6')]:gem(d,x,y,col)

def puppet(img,d,n):
    glove=cut('marionette-action',(7,0,41,25))
    head=cut('marionette-action',(10,25,40,48))
    if n in (0,2):
        place(img,glove,(30,18),(31,22))
        for x in (19,31,44):
            if n==0:
                d.line((x,24,x-2,31),fill=gold);d.line((x+1,39,x-1,46),fill=plum)
            else:
                d.line([(x,24),(49-x//2,34),(x+3,44)],fill=gold)
        if n==0:
            d.ellipse((13,37,21,45),outline=plum,width=2);d.ellipse((19,41,27,49),outline=plum,width=2)
            d.line((20,40,44,26),fill=ivory,width=2);d.line((22,43,42,39),fill='#b6a5ab',width=2)
        else:
            for x in (19,44):place(img,head,(x,45),(16,13))
    elif n==1:
        echo=head.copy()
        for y in range(echo.height):
            for x in range(echo.width):
                r,g,b,a=echo.getpixel((x,y));echo.putpixel((x,y),(91+r//4,46+g//4,112+b//4,a))
        place(img,echo,(42,27),(22,21));place(img,head,(26,34),(30,26))
        d.arc((11,20,51,48),20,105,fill=gold,width=2)
    else:
        place(img,cut('marionette-action'),(34,29),(30,42))
        gem(d,17,43,'#c260b2');gem(d,28,45,'#c260b2');gem(d,39,47,'#c260b2')

def doll(img,d,n):
    if n==2:
        place(img,cut('music-box-empty'),(28,36),(37,30))
        music_note(d,27,25);music_note(d,39,17);music_note(d,49,29)
        return
    if n==1:
        d.polygon([(28,10),(37,10),(54,46),(11,46)],fill='#6d536b')
        d.ellipse((9,43,54,49),fill='#aa836e',outline=ink)
    if n==4:
        d.polygon([(32,9),(50,15),(48,34),(44,44),(32,53),(20,45),(15,34),(13,15)],fill='#7197a8',outline=ink)
        d.polygon([(32,13),(46,18),(43,36),(32,48),(20,37),(17,18)],fill='#414556',outline=ivory)
    place(img,cut('doll-action'),(32,30),(37,39))
    if n==0:
        for x,y in [(13,29),(47,20),(46,41),(22,46)]:sparkle(d,x,y)
    elif n==3:
        d.arc((10,31,52,48),4,170,fill='#bda0d8',width=2)
        d.arc((13,28,48,44),172,323,fill='#eee5e0')
        for x in (17,26,35,44):gem(d,x,50,'#9477bb')
    elif n==4:sparkle(d,46,22,'#a7e2ed')

def portal(img,d,n):
    arm=clean_crop(cut('cthulhu-action',(56,13,90,56)))
    if n==0:
        for x,y,sz in [(17,34,16),(30,29,25),(45,25,33)]:
            place(img,arm,(x,y),(sz,sz))
        d.line([(14,47),(22,49),(31,44),(39,47),(50,40)],fill=plum,width=2)
    else:
        place(img,arm,(25,31),(31,39))
        place(img,arm.transpose(Image.Transpose.FLIP_LEFT_RIGHT),(41,34),(22,32))
        sparkle(d,31,25,'#b395da')

jobs=json.loads((here/'cards.json').read_text(encoding='utf8'))
counts={}
for actor, key, *_ in jobs:
    img=Image.new('RGBA',(64,64))
    index=counts.get(actor,0); counts[actor]=index+1
    {'grandma_werewolf':wolf,'haunted_marionette':puppet,'music_box_doll':doll,'cthulhu':portal}[actor](img, ImageDraw.Draw(img), index)
    path=out/f'CardArt_{key}.png'
    img.save(path)
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'dungeonmatcher/PlayableExpansion/portrait/'+key).hex
    meta=(out/'CardArt_downbeat.png.meta').read_text()
    path.with_suffix('.png.meta').write_text(re.sub(r'(?m)^guid: \w+', 'guid: '+guid, meta, count=1))
