"""검은 강 여행자의 보행 원화. 앞·옆·뒤의 등짐, 어깨 망토와 장화가 같은 발축을 쓴다."""
from pathlib import Path
from material_finish import finish as material_finish
from PIL import Image, ImageDraw
OUT=Path(__file__).resolve().parents[1]/"Assets/_Game/Art"
sheet=Image.new("RGBA",(72,96))
for row in range(3):
 for frame in range(3):
    tile=Image.new("RGBA",(24,32))
    d=ImageDraw.Draw(tile)
    ink="#232127"; iron="#616c72"; light="#a8b3ad"; cloak="#425957"; brass="#cf9b59"
    d.ellipse((4,26,21,30),(23,23,29,80))
    for leg in range(2):
        step=(0,1,-1)[frame]*(1 if leg else -1)
        x=7+leg*6+(step*2 if row==1 else 0)
        d.polygon([(x,19),(x+5,19),(x+4,28+step),(x+5,29+step),(x,29+step)],ink)
        d.rectangle((x+1,21,x+3,25+step),"#67534a")
        d.line((x+1,26+step,x+3,25+step),"#a17d58")
    body=Image.new("RGBA",tile.size);p=ImageDraw.Draw(body)
    def poly(points,c):p.polygon(points,c,outline=ink)
    poly([(7,11),(15,10),(19,13),(19,19),(21,23),(16,25),(12,22),(8,25),(4,23),(6,17)],cloak)
    p.polygon([(7,13),(11,12),(10,19),(6,23)],"#738479")
    p.polygon([(13,15),(16,13),(17,20),(19,23),(14,21)],"#314644")
    if row!=2:
        p.line((8,14,15,19),"#ab7952",2);p.rectangle((7,19,16,20),"#634432");p.point((13,19),brass)
        poly([(14,17),(17,17),(18,21),(14,22)],"#906345")
        p.line((14,18,17,18),brass)
    else:
        poly([(8,12),(15,12),(17,15),(16,21),(8,22),(6,18)],"#775343")
        p.rectangle((7,13,16,15),"#ae8060");p.line((9,13,9,20),"#473735");p.point((10,16),brass)
    poly([(4,12),(8,10),(13,11),(18,10),(20,13),(17,16),(13,15),(8,17),(4,15)],"#43555b")
    p.line([(5,13),(8,12),(12,13)],light);p.point((16,13),brass)
    poly([(8,10),(7,5),(9,2),(14,1),(17,3),(18,7),(15,11),(11,12)],"#664637")
    p.polygon([(8,5),(10,3),(14,2),(15,3),(12,4),(10,6)],"#a27855")
    if row!=2:
        x=2 if row==1 else 0
        p.polygon([(9+x,6),(12+x,5),(15+x,6),(16+x,8),(14+x,10),(11+x,10)],"#c39268")
        p.line((10+x,7,12+x,7),"#40322e");p.point((14+x,7),ink);p.point((13+x,8),"#f0c494")
        p.line((11+x,10,14+x,10),"#755243")
    p.line([(8,10),(11,12),(16,11)],"#973e39",2)
    p.line((8,11,6,17),"#af5544",2)
    p.line([(5,14),(6,15),(8,14)],"#b7b1a1");p.point((7,12),"#ded8b3")
    p.line([(17,13),(19,14),(18,16)],"#788383");p.line((9,21,8,23),"#718576")
    # 비에 젖은 방수 후드. 옆면에서는 이마 위로 챙이 돌출되고 등에서는 안감이 접힌다.
    poly([(5,9),(6,5),(8,3),(9,1),(15,0),(18,3),(18,5),(15,4),(10,5),(8,9),(8,12)],"#384a50")
    p.line([(7,7),(9,4),(13,2),(15,2)],"#83918b")
    p.line([(7,8),(7,11),(9,11)],"#647574")
    if row==2:
        p.polygon([(9,5),(15,3),(17,6),(16,10),(12,12),(9,9)],"#4b6264")
        p.line([(10,5),(12,7),(15,8)],"#728480")
        p.line((13,13,17,20),"#9b784e",2)
        p.line((13,15,16,18),"#3d312d")
    elif row==1:
        p.line([(12,4),(16,3),(19,5),(17,5)],"#6a807d")
        p.point((17,7),"#302928");p.point((18,8),"#caa77b")
    # 팔은 보행 박자와 반대로 흔들린다. 금속 견갑과 가죽 완갑의 명암을 분리한다.
    swing=(0,-1,1)[frame]
    for arm,side in [(4,-1),(18,1)]:
        off=swing*side
        p.polygon([(arm,14),(arm+3,14),(arm+3,19+off),(arm+2,21+off),(arm,20+off)],"#3a3430",ink)
        p.line((arm+1,15,arm+2,16),"#a9b3a6")
        p.line((arm+1,17+off,arm+2,18+off),"#ae8058")
        p.point((arm+1,20+off),"#bc9674")
    p.line([(6,12),(7,11),(10,12)],"#d1c7ad")
    p.line([(11,12),(14,12),(16,11)],"#bc5948")
    tile.alpha_composite(body,(0,int(frame==0)));sheet.paste(tile,(frame*24,row*32))
material_finish(sheet,"cloth").save(OUT/"Traveler.png")
