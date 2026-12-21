"""나루 여행 가방의 가죽 안감, 황동 모서리, 잠금쇠 원화."""
from pathlib import Path
from random import Random
from material_finish import finish as material_finish
from PIL import Image,ImageDraw
out=Path(__file__).resolve().parents[1]/'Assets/_Game/Resources/TravelMenu'
im=Image.new('RGB',(310,195)); d=ImageDraw.Draw(im);rng=Random(724)
for y in range(195):
 for x in range(310):
    v=rng.choice([-2,-1,0,0,1,2]) + (3 if (x+2*y)%13==0 else 0)
    d.point((x,y),(29+v,33+v,32+v))
for inset,color in enumerate(['#171819','#705a45','#b08c5e','#4b3932','#282a29','#594738']):
 d.rectangle((inset,inset,309-inset,194-inset),outline=color)
for x in range(9,302,4):
 for y in (6,188):d.line((x,y,x+1,y),'#8b7056')
for x0,y0,sx,sy in [(0,0,1,1),(309,0,-1,1),(0,194,1,-1),(309,194,-1,-1)]:
 points=[(x0+x*sx,y0+y*sy) for x,y in [(1,1),(28,1),(25,4),(11,6),(6,11),(4,24),(1,27)]]
 d.polygon(points,'#977b55',outline='#403730')
 for i in (4,13,21):
    x=x0+i*sx;y=y0+3*sy;d.point((x,y),'#ead2a0')
material_finish(im,"leather").save(out/'FieldCase.png')
