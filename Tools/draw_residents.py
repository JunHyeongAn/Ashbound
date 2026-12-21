"""강변 마을 주민과 사건 소품을 16×24 크기의 고정 열로 그린다."""
from pathlib import Path
from material_finish import finish as material_finish
from PIL import Image, ImageDraw

art = Path(__file__).resolve().parents[1] / "Assets/_Game/Art"
ink, skin, chin, hair = "#21202b", "#efb277", "#ae6242", "#603837"
white, flax, gold, red = "#fff1c6", "#d2b684", "#e59c46", "#ac4033"
steel, slate, deep, blue, sea = "#abbbac", "#697483", "#35404c", "#356679", "#69a69b"
wood, oak = "#643939", "#ad7045"
sheet = Image.new("RGBA", (16*9, 24))


def box(x,y,w,h,c,edge=None):
    pen.rectangle((x,y,x+w-1,y+h-1), c,edge)


def person(i):
    coat, lit = ((oak,white),(deep,steel),(blue,sea))[i]
    for x in (4,9):
        box(x,18,4,6,wood,ink)
        box(x+1,21,2,1,oak)
    box(3,11,10,10,coat,ink)
    box(4,12,2,6,lit)
    box(4,16,8,2,hair)
    box(7,16,2,2,gold)
    for x in (1,12):
        box(x,12,3,7,coat,ink)
        box(x,17,3,3,skin,ink)
    box(3,4,10,9,hair,ink)
    box(5,6,7,5,skin)
    box(6,10,5,2,chin)
    for x in (6,10):
        box(x,8,1,2,ink)
    if i==0:
        for x,y in ((2,2),(5,0),(8,2)):
            pen.ellipse((x,y,x+6,y+5),white,ink)
        box(3,5,10,2,flax)
        box(5,13,6,7,white)
        box(5,15,6,1,flax)
        box(6,12,4,2,red)
        pen.ellipse((0,14,5,18),gold,wood)
        box(2,15,2,1,white)
    if i==1:
        pen.ellipse((2,1,13,9),slate,ink)
        box(5,3,2,4,steel)
        box(1,6,14,2,deep,ink)
        box(7,6,2,4,steel)
        box(6,0,3,4,red)
        box(4,11,8,2,red)
        box(14,5,1,19,oak)
        pen.polygon([(13,6),(14,1),(15,6)],white)
        box(0,13,6,8,red,ink)
        box(2,14,2,6,flax)
    if i==2:
        box(3,2,10,5,red,ink)
        box(1,5,14,2,wood,ink)
        box(4,10,8,3,wood)
        box(6,11,4,1,chin)
        pen.line((5,13,10,18),gold,2)
        box(1,15,4,8,oak,ink)
        box(2,5,1,14,flax)


for i in range(9):
    frame=Image.new("RGBA",(16,24))
    pen=ImageDraw.Draw(frame)
    if i<3:
        person(i)
    elif i==3:
        pen.ellipse((1,16,14,23),gold,wood)
        for x in (4,7,10):
            pen.line((x,18,x+1,20),white)
    elif i==4:
        box(6,9,4,15,oak,ink)
        box(0,10,16,8,red,ink)
        for x in (2,8):
            pen.line((x,16,x+4,11),white,2)
    elif i==5:
        pen.ellipse((1,10,14,23),flax,ink)
        box(5,8,6,4,oak,ink)
        box(5,15,6,5,red)
        box(7,15,1,5,white)
    elif i==6:
        box(3,10,10,14,white,wood)
        for y in (13,15,17):
            box(5,y,6,1,oak)
        box(8,19,3,3,red)
    elif i==7:
        box(3,14,10,10,wood,ink)
        box(4,16,8,6,oak)
        box(7,13,2,10,gold)
        box(6,10,4,4,wood,ink)
    else:
        box(2,7,12,14,red,ink)
        box(4,8,8,12,white)
        box(7,10,2,7,red)
        box(5,12,6,2,red)
    sheet.paste(frame,(16*i,0))
material_finish(sheet,"cloth").save(art/"Residents.png")
