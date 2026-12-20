"""Ashbound 자체 픽셀 원화. Pillow로 고정 시드의 훈련장과 여행자 시트를 출력한다."""
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/_Game/Art"
rng = Random(404)
ink, shade, moss, leaf, lime = "#21202b", "#253635", "#40583e", "#657644", "#a3a652"
rock, grey, light, sun = "#45414a", "#706966", "#a39a80", "#e2c48b"
dirt, earth, sand = "#89654d", "#a47a54", "#bc9266"
wood, bark, gold = "#553634", "#814532", "#e59c46"
yard = Image.new("RGBA", (320, 180), shade)
d = ImageDraw.Draw(yard)


def tuft(x, y, colors):
    """잎은 왼쪽 위 가장자리에만 밝은 픽셀을 찍는다."""
    base, mid, top = colors
    d.ellipse((x-4, y-2, x+4, y+3), base)
    for _ in range(5):
        a, b = x+rng.randint(-3, 3), y+rng.randint(-2, 1)
        d.rectangle((a, b, a+1, b+1), mid)
        d.point((a, b-1), top)


# 흙길이 돌담 안에서 십자로 만난다. 중앙은 캐릭터보다 명암 차이를 작게 한다.
d.rectangle((25, 14, 295, 164), moss)
for y in range(15, 165):
    for x in range(25, 296):
        if min(abs(x-160)*0.85, abs(y-90)) < 21+rng.randrange(12):
            d.point((x, y), rng.choice([earth]*8+[dirt, sand]))
for _ in range(1100):
    x, y = rng.randrange(25, 296), rng.randrange(15, 165)
    if abs(x-160)>34 and abs(y-90)>28:
        d.line((x, y, x+1, y-2), rng.choice([leaf, shade, leaf]))
        if rng.random()<0.09:
            d.point((x, y-3), rng.choice([sun, gold]))
    elif rng.random()<0.24:
        d.line((x, y, x+3, y), dirt)
        d.line((x, y-1, x+2, y-1), sand)
for x in range(38, 288, 14):
    for y in (81, 89, 97):
        if rng.random()<0.45:
            a = x+rng.randrange(4)
            d.rounded_rectangle((a, y, a+10, y+5), 2, dirt)
            d.rounded_rectangle((a, y-1, a+9, y+3), 1, sand)


def stone(x, y, w, h):
    d.rectangle((x, y, x+w-1, y+h+5), ink)
    d.rectangle((x+1, y+2, x+w-2, y+h+4), rock)
    d.rectangle((x, y, x+w-2, y+h-1), grey)
    d.rectangle((x+1, y, x+w-3, y+h-3), light)
    d.line((x+1, y, x+w-3, y), sun)
    d.line((x+2, y+h, x+w-4, y+h), grey)
    d.point((x+3, y+2), grey)


for x in (22, 288):
    for y in range(10, 158, 10):
        stone(x, y, 10, 8)
for y in (10, 158):
    for x in range(22, 298, 12):
        stone(x, y, 12, 6)
for _ in range(1250):
    x, y = rng.randrange(320), rng.randrange(180)
    if x<21 or x>298 or y<10 or y>169:
        tuft(x, y, rng.choice([(ink, shade, moss), (shade, moss, leaf)]))
for x in (36, 283):
    for y in (30, 147):
        for _ in range(20):
            tuft(x+rng.randrange(-4, 6), y+rng.randrange(-6, 7), (shade, leaf, lime))
# 서로 다른 높이의 목재와 황동 띠로 보강한 이동 방해물.
def crate(x, y):

    d.rectangle((x, y, x+15, y+15), ink)
    for i in range(1, 15, 4):
        d.rectangle((x+i, y+1, x+min(i+2, 14), y+14), wood)
        d.line((x+i, y+1, x+i, y+14), bark)
    for j in (1, 5, 13):
        d.rectangle((x+1, y+j, x+14, y+j+1), earth)
        d.line((x+1, y+j, x+14, y+j), gold)
        for k in (2, 13):
            d.point((x+k, y+j), ink)
    d.line((x+3, y+12, x+12, y+7), sand, 2)


# 햇빛 방향은 런타임에서 바뀌므로 상자와 투영 그림자를 지면에 굽지 않는다.
box = Image.new("RGBA", (16, 16))
d = ImageDraw.Draw(box)
crate(0, 0)
box.save(ART/"Crate.png")
# 중앙 320×180의 충돌 좌표를 유지하며 바깥쪽 수풀까지 그린다.
outer = Image.new("RGBA", (1344, 768), shade)
outer.paste(yard, (512, 294))
d = ImageDraw.Draw(outer)
for _ in range(40000):
    x, y = rng.randrange(1344), rng.randrange(768)
    if x < 513 or x >= 831 or y < 295 or y >= 473:
        tuft(x, y, rng.choice([(ink, shade, moss), (shade, moss, leaf)]))
# 동쪽 돌담 밖의 강줄기. 부두가 닿는 남동쪽에는 수면을 더 가까이 둔다.
for y in range(768):
    bank = 800 + (10 if y < 396 else 0) + rng.randrange(3)
    d.line((bank,y,bank+54,y),"#244654")
    d.line((bank+4,y,bank+49,y),"#295c68")
    if y%3==0:
        for _ in range(4):
            a=bank+rng.randrange(46)
            d.line((a,y,a+rng.randrange(2,8),y),rng.choice(["#347777","#234154","#529593"]))
    if y%6==0:
        tuft(bank+54,y,(shade,moss,leaf))
    if y%9==0 and y<396:
        tuft(bank,y,(shade,moss,leaf))
outer.save(ART/"Yard.png")

# 기호별 색은 모든 방향과 보행 프레임에서 공유한다. 빈 칸은 완전 투명이다.
palette = dict(zip("xbrgtyslhfdw", [ink,wood,bark,gold,"#235158","#357779","#61a39a",
                                     "#a43929","#df6032","#edac75","#784038",sun]))
front = """
.....xxxxxx.....
...xxtyyyytxx...
..xtyyssyyyytx..
..xtysyyyyyttx..
.xtsyyttttttttx.
.xtytxxxxxxxxtx.
.xttxbbdddbbbtx.
.xtxbfffdfffbxx.
.xtxbfxfffxfbxx.
..xtbfffffdfbx..
..xxtbdddddbtx..
...xlhhhhlllx...
..xlwhhhlllllx..
.xttllllggltttx.
.xtyttttggtyttx.
.xyytssytttyytx.
.xttxsyytttxttx.
.xbbxbbggbbxbbx.
.xffxyygtttxfdx.
..xxtyyttrbtxx..
..xtyyyttrbttx..
.xttyyttttttttx.
.xxtttxxxxxttxx.
...xxx....xxx...
""".strip().splitlines()
back = front[:5]+[
".xtyyyyyyyytttx.",".xtyyyyyyyttttx.",".xttyyyyytttttx.",".xtttyyyttttttx.",
"..xttttttttttx..","..xxttttttttx...","...xllllllllx...","..xlhhhhhllllx..",
".xttxbbbbbbxttx.",".xtyxrrrrrrxytx.",".xtyxggggggxytx.",".xttxbbggbbxttx.",
".xbbxrrrrrrxbbx.",".xfdxbbbbbbxfdx."]+front[19:]
side = front[:5]+[
".xtyyyyyttxxxx..",".xtyyyyttxbbbx..",".xtyyyttxbfffx..",".xtyytttxffxfx..",
"..xtytttxfffdxx.","..xxttttxdddx...","...xlhhhhhllx...","..xllhhllllllx..",
".xbbrxttttxgtx..",".xrrxxyyytxgtx..",".xggxyyyttxttx..",".xrrxtttttxttx..",
".xbbxbbbbbxbbx..","..xtxfffdxtttx.."]+front[19:]
sheet=Image.new("RGBA",(72,96))
for row, pixels in enumerate((front, side, back)):
    for col in range(3):
        frame=Image.new("RGBA",(24,32))
        pen=ImageDraw.Draw(frame)
        pen.ellipse((3,26,20,30),(28,22,33,105))
        for i in range(2):
            step = (0,1,-1)[col]*(1 if i else -1)
            x=7+6*i+(step*2 if row==1 else 0)
            y=29+step
            pen.rectangle((x,22,x+3,y),ink)
            pen.rectangle((x+1,24,x+2,y-1),wood)
            pen.line((x+1,y-1,x+3,y-1),earth)
        for y,line in enumerate(pixels):
            for x,key in enumerate(line):
                if key!='.':
                    pen.point((4+x,2+y+(col==0)),palette[key])
        sheet.paste(frame,(24*col,32*row))
sheet.save(ART/"Traveler.png")

# AB-006. 시장 차양, 창고 상자, 닻, 성문, 집을 나타내는 12픽셀 표지.
signs = Image.new("RGBA", (60, 16))
pen = ImageDraw.Draw(signs)
for i, icon in enumerate((
    ("01111110","11111111","10110101","00000000","10000001","11111111","11111111"),
    ("11111111","11000011","10100101","10011001","10100101","11000011","11111111"),
    ("00011000","00100100","00011000","01111110","10011001","01011010","00111100"),
    ("10100101","11111111","11111111","11000011","10000001","10000001","10000001"),
    ("00011000","00111100","01111110","11111111","01100110","01100110","01100110"),
)):
    left = i * 12
    pen.rectangle((left+4,9,left+7,15),ink)
    pen.line((left+5,10,left+5,14),earth)
    pen.rounded_rectangle((left,0,left+11,11),2,wood,ink)
    for y, line in enumerate(icon):
        for x, value in enumerate(line):
            if value=="1":
                pen.point((left+2+x,2+y),sun)
signs.save(ART/"Signs.png")
