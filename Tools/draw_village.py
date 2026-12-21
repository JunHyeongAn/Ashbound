"""AB-006. 64×64 다섯 칸을 시장·창고·부두·성문·집 순서로 직접 그린다."""
from pathlib import Path
from random import Random
from material_finish import finish as material_finish
from PIL import Image, ImageDraw

art = Path(__file__).resolve().parents[1] / "Assets/_Game/Art"
rng = Random(606)
ink, dark, wood, oak, wheat, ivory = "#21202b","#402e35","#694038","#a66943","#dea45e","#ffe0a0"
stone, grey, sand = "#484553","#807573","#b9aa8a"
red, tile, copper = "#842f2d","#b84c31","#e17c41"
sea, teal, foam = "#234154","#327275","#71aba0"
atlas = Image.new("RGBA",(320,64))


def box(x,y,w,h,c,edge=None):
    d.rectangle((x,y,x+w-1,y+h-1),c,edge)


def beam(x,y,w,h):
    box(x,y,w,h,wood,ink)
    box(x+1,y+1,max(1,w-2),1,oak)
    if h>w:
        box(x+1,y+1,1,h-2,oak)


def window(x,y):
    box(x,y,10,12,wood,ink)
    box(x+2,y+2,6,7,wheat)
    box(x+2,y+2,6,3,ivory)
    box(x+4,y+1,1,9,dark)
    box(x+1,y+5,8,1,dark)
    box(x-1,y+10,12,2,oak)


def roof(colors):
    # 다섯 줄의 겹친 널판과 내려앉은 처마, 색은 재질별 좁은 범위에서 선택한다.
    tiles = ("#684841","#80564a","#8b5c4e","#986751") if colors[0]==red else (
        "#394c51","#465c5e","#536767","#5b706f")
    for row in range(6):
        y=8+row*4
        left=13-row*2
        right=63-left
        d.polygon([(left+2,y),(right-2,y),(right,y+5),(left,y+5)],fill=ink)
        x=left
        while x<right:
            w=min(rng.randrange(5,10),right-x)
            c=rng.choice(tiles)
            d.polygon([(x+1,y),(x+w,y),(x+w-1,y+4),(x,y+4)],fill=c)
            if w>4:
                d.line((x+1,y+3,x+w-3,y+3),tiles[-1])
            x+=w
    beam(2,33,60,4)
    for x in (5,12,23,37,49,56):
        box(x,36,3,3,dark)
    beam(12,6,40,3)


def building(home):
    box(7,31,50,33,dark,ink)
    box(9,38,46,24,sand if home else wood)
    for x in range(10,54,4):
        box(x,38,1,23,grey if home else oak)
    box(7,58,50,6,ink)
    for x in range(8,56,6):
        box(x,59,5,4,grey)
        box(x,59,5,1,sand)
    for x in (7,21,39,53):
        beam(x,36,4,25)
    window(11,43)
    window(43,43)
    a = 25 if home else 21
    beam(a,40,64-2*a,24)
    for x in range(a+2,62-a,3):
        box(x,42,2,20,oak)
    for y in (44,57):
        box(a+1,y,62-2*a,2,dark)
    if home:
        box(35,51,2,2,ivory)
        box(42,1,8,20,grey,ink)
        box(41,1,10,4,sand,ink)
        roof((red,tile,tile,copper))
        for x in (11,43):
            box(x,55,10,3,wood)
            for j in range(5):
                box(x+2*j,53,2,2,rng.choice((red,ivory,"#72954d")))
    else:
        for x in (23,32):
            d.line((x,45,x+8,56),wheat,2)
            d.line((x+8,45,x,56),oak,2)
        box(31,41,2,21,dark)
        roof((sea,teal,teal,foam))
        box(25,27,14,13,wood,ink)
        box(28,29,8,8,oak,wheat)
        d.line((29,35,34,30),ivory)


def market():
    beam(9,27,4,37)
    beam(51,27,4,37)
    box(13,35,38,17,dark)
    for i in range(8):
        x=4+7*i
        c,e=("#9e5d46","#744238") if i%2==0 else ("#c8b390","#a78e70")
        d.polygon([(x,34),(x+7,34),(16+4*(i+1),17),(16+4*i,17)],c,ink)
        box(x,33,7,5,e,ink)
        box(x+1,37,5,2,e)
    beam(13,14,38,4)
    beam(7,49,50,15)
    for x in range(10,55,4):
        box(x,53,2,9,oak)
    for i,c in enumerate((tile,"#98ad54",wheat)):
        x=10+i*15
        for j in range(8):
            a,b=x+rng.randrange(10),rng.randrange(43,49)
            d.ellipse((a,b,a+3,b+3),c)
            d.point((a+1,b),ivory)
        beam(x-1,50,15,4)


def gate():
    for x in (2,44):
        box(x,17,18,47,ink)
        for row in range(9):
            for col in range(2):
                a,b=x+1+8*col,18+5*row
                box(a,b,7,4,rng.choice((grey,stone)))
                box(a,b,7,1,sand)
        box(x,14,18,6,grey,ink)
        for xx in (x,x+6,x+12):
            box(xx,9,6,8,grey,ink)
            box(xx+1,10,4,1,sand)
        box(x+7,24,4,10,ink)
        box(x+5,39,8,17,red,ink)
        box(x+8,40,2,14,wheat)
    box(19,25,26,39,ink)
    d.rounded_rectangle((21,30,42,63),9,wood)
    for x in range(23,43,4):
        box(x,36,2,27,oak)
    for y in (40,56):
        beam(20,y,24,4)
    box(31,33,2,31,ink)
    beam(15,23,34,6)
    box(27,20,10,12,red,ink)
    d.polygon([(32,21),(35,25),(32,29),(29,25)],wheat)


def dock():
    for x in range(1,62,5):
        box(x,32,5,30,oak,ink)
        box(x+1,33,1,27,wheat)
        box(x+3,36,1,20,wood)
    for x in (1,28,56):
        for y in (18,49):
            beam(x,y,6,15)
            box(x,y,6,4,wheat,ink)
            box(x,y+6,6,2,sand)
    d.line((4,23,16,27,31,23,43,28,59,23),ivory)
    for x in (38,45):
        box(x,38,8,10,wood,ink)
        box(x,40,8,1,wheat)
        box(x,45,8,1,wheat)


def finish(index):
    # 발밑 기준을 유지하며 생활 소품은 외관의 불투명 영역에 결합한다.
    if index==0:
        # 젖은 천의 접힘, 기운 조각과 가판 저울.
        for x in (12,26,40,52):
            d.line((x,32,x+2,24), "#8b614b")
        d.polygon([(32,23),(37,22),(38,26),(31,27)],"#8b7861")
        for x in (32,35,37): d.point((x,24),ivory)
        d.line((14,39,14,49),dark,2)
        d.line((8,40,20,39),oak)
        for x in (9,19):
            d.line((x,40,x-2,45),grey)
            d.line((x,40,x+2,45),grey)
            d.line((x-3,45,x+3,45),wheat)
        box(35,56,9,6,"#755345",ink)
        d.line((37,59,42,58),sand)
    elif index==1:
        # 밧줄 도르래와 문짝 철물. 사건 봉인은 런타임에서 배치한다.
        beam(3,36,12,3)
        d.ellipse((5,37,10,42),grey,ink)
        d.line((6,41,6,52),sand)
        d.arc((4,50,9,55),0,160,grey)
        box(28,50,8,3,sand)
        d.ellipse((31,50,35,55),"#68675f",dark)
        for x,y in ((3,57),(9,55),(50,57)):
            d.ellipse((x,y,x+9,y+6),"#998167",dark)
            d.line((x+3,y+1,x+6,y+1),wheat)
    elif index==2:
        # 반쯤 하역한 나룻배. 위쪽 잔교와 선체 사이에 수면을 남긴다.
        d.polygon([(7,16),(12,8),(38,4),(54,7),(49,13),(23,19)],wood,ink)
        d.polygon([(12,14),(17,10),(39,6),(49,8),(43,11),(22,16)],dark)
        for x,y in ((19,11),(30,9),(40,7)): d.line((x,y,x+2,y+5),oak,2)
        d.line((10,16,23,18,48,12),sand)
        d.line((44,12,52,21,58,22),sand)
        for x,y in ((12,42),(13,43),(14,44)):
            d.ellipse((x,y,x+12,y+6),outline="#ae936b")
        for x in (34,37,40,43,46):
            d.line((x,35,x+5,42),"#717971")
        d.line((34,36,46,39),grey)
    elif index==3:
        # 홈을 따라 맞물리는 쐐기돌과 낡은 문설주.
        for x,y in ((19,31),(21,28),(24,25),(28,23),(32,23),(36,24),(40,26),(43,29)):
            d.polygon([(x,y),(x+3,y-1),(x+4,y+3),(x+1,y+4)],"#97907d",stone)
        for x in (5,55):
            box(x,46,4,7,dark,ink)
            box(x+1,47,2,4,"#dbab69")
        for x,y in ((7,56),(46,35),(12,22)):
            d.line((x,y,x+2,y+2,x+1,y+4),stone)
    else:
        # 그을음 묻은 굴뚝, 덧댄 회벽과 문가의 장작.
        box(40,0,10,4,stone,ink)
        box(42,1,6,1,dark)
        for x,y in ((39,42),(16,56),(49,40)):
            d.line((x,y,x+2,y+2,x+1,y+4),grey)
        for x,y in ((45,60),(50,60),(55,60),(48,56),(53,56)):
            d.ellipse((x,y,x+6,y+3),wood,ink)
            d.point((x+1,y+1),wheat)
        box(21,45,4,7,ink)
        box(22,46,2,4,wheat)


for i,draw in enumerate((market,lambda:building(False),dock,gate,lambda:building(True))):
    frame=Image.new("RGBA",(64,64))
    d=ImageDraw.Draw(frame)
    draw()
    finish(i)
    if i in (1,4):
        # 빗물이 처마에서 내려온 자리의 덩굴과 바랜 회벽.
        for x,y in [(7,38),(8,42),(9,46),(10,49),(49,38),(50,42)]:
            d.line((x,y,x+1,y+4),"#4b5544")
            d.polygon([(x,y+2),(x-3,y),(x-4,y+1),(x-1,y+3)],"#7b8156")
    if i==0:
        # 가판대에 포개 놓은 빵. 윗면 칼집은 1픽셀로 남긴다.
        for x,y in [(12,45),(18,44),(23,46)]:
            d.ellipse((x,y,x+7,y+4),"#b48150",outline=ink)
            d.line((x+2,y+2,x+4,y+1),"#ebc585")
    atlas.paste(frame,(64*i,0))
material_finish(atlas,"timber").save(art/"Buildings.png")
