"""Pinned transition keys in the score crystal's native 3x registration."""
from pathlib import Path
from PIL import Image, ImageDraw

here = Path(__file__).resolve().parent
master = here.parents[2] / 'Assets/_Game/Resources/UI/Transition/ScoreCrystal_3x.png'
plum = (53, 29, 64, 255)
ivory = (253, 246, 235, 255)


def centered(im, size):
    frame = Image.new('RGBA', (size, size))
    frame.alpha_composite(im, ((size-im.width)//2, (size-im.height)//2))
    return frame


def keys():
    closed = centered(Image.open(master).convert('RGBA'), 96)
    parts = [Image.new('RGBA', closed.size) for _ in range(5)]
    for y in range(96):
        for x in range(96):
            color = closed.getpixel((x, y))
            if not color[3]:
                continue
            if color == ivory:
                parts[4].putpixel((x, y), color)
            left = x < 48
            upper = y+.5 < 49.4-abs(x+.5-48)*.59
            part = (0 if upper else 2) + (0 if left else 1)
            if color == ivory:
                color = [(249,169,227,255),(226,65,165,255),(250,112,201,255),(199,42,138,255)][part]
            parts[part].putpixel((x,y), color)
    opened = Image.new('RGBA', closed.size)
    for part, (dx, dy) in zip(parts[:4], [(-7,-5),(7,-5),(-7,5),(7,5)]):
        side = Image.new('RGBA', part.size, (142, 30, 102))
        side.putalpha(part.getchannel('A'))
        for step in (3, 2, 1):
            opened.alpha_composite(side, (dx-(step if dx>0 else -step),dy))
        opened.alpha_composite(part,(dx,dy))
    opened.alpha_composite(parts[4])
    closed.save(here/'Closed.png')
    opened.save(here/'Open.png')
    centered(opened,144).save(here/'Burst-start.png')

    dust = Image.new('RGBA',(144,144))
    d = ImageDraw.Draw(dust)
    for x,y,dx,dy in [(14,28,-3,-5),(119,21,3,-5),(132,79,5,1),(113,126,3,5),
                       (28,128,-3,5),(9,90,-4,2),(82,13,1,-4),(67,135,-1,4)]:
        d.polygon([(x+dx,y+dy),(x+1+dy//3,y-dx//3),(x-dx,y-dy),(x-1-dy//3,y+dx//3)],fill='#c72a8a')
        d.line([(x-dx,y-dy),(x,y)], fill='#ffc7ec')
    dust.save(here/'Burst-end.png')


if __name__ == '__main__':
    keys()
