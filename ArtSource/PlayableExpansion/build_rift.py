from PIL import Image,ImageDraw
from pathlib import Path
r=Path('ArtSource/PlayableExpansion'); out=Path('Assets/_Game/Resources/PlayableExpansion');out.mkdir(exist_ok=True)
p=Image.new('RGBA',(48,22));d=ImageDraw.Draw(p)
d.polygon([(2,9),(8,7),(16,9),(25,11),(31,10),(36,6),(40,3),(46,3),(43,5),(39,9),(36,14),(30,17),(22,17),(13,15),(2,16)],fill='#131524')
d.polygon([(3,10),(8,8),(16,10),(25,12),(32,11),(37,6),(42,4),(39,8),(35,13),(29,15),(22,16),(13,14),(3,15)],fill='#455034')
d.line([(4,10),(9,9),(17,11),(24,13),(31,12),(37,8)],fill='#829352',width=2)
for x,y in [(9,13),(16,14),(23,15),(29,14),(35,12)]:d.line((x,y,x+1,y),fill='#927d94')
p.save(out/'Tentacle.png')
p=Image.new('RGBA',(16,34));d=ImageDraw.Draw(p)
for box,col in [((0,0,15,33),'#241832'),((1,1,14,32),'#6a408a'),((3,3,12,30),'#ad6bd7'),((4,5,11,28),'#33213f'),((5,5,11,27),'#20152f')]:d.ellipse(box,fill=col)
d.line([(2,8),(4,4),(6,2)],fill='#d4acef',width=1);p.save(out/'Rift.png')
