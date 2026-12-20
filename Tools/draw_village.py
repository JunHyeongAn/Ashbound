"""AB-006. 64×64 다섯 칸을 시장·창고·부두·성문·집 순서로 직접 그린다."""
from pathlib import Path
from random import Random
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
    # 지붕은 아래로 갈수록 처마 폭을 넓힌다.
    for row in range(6):
        left = 14-row*2
        y = 10+row*4
        box(left,y,64-2*left,6,ink)
        for x in range(left+1,63-left,6):
            w = min(5,63-left-x)
            box(x,y,w,5,colors[0])
            box(x,y,w,3,rng.choice(colors[1:]))
            box(x,y,w,1,colors[-1])
    beam(2,34,60,4)
    beam(11,7,42,4)
    for x in (6,54):
        box(x,37,4,3,wood,ink)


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
        c,e=(tile,red) if i%2==0 else (ivory,wheat)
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


for i,draw in enumerate((market,lambda:building(False),dock,gate,lambda:building(True))):
    frame=Image.new("RGBA",(64,64))
    d=ImageDraw.Draw(frame)
    draw()
    atlas.paste(frame,(64*i,0))
atlas.save(art/"Buildings.png")
