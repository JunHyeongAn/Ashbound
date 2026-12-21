"""검은 강 마을 표면 디테일. 기존 배치/경계 위에 16 PPU 픽셀을 손으로 얹는다."""
from random import Random

from material_finish import finish as material_finish
from PIL import Image, ImageDraw, ImageFilter


GROVES = (
    (-21, -8, 2, 4), (-21, 7, 2, 4), (-17, 5.9, 1, 2.7), (-10, 4.5, 2.8, 2.2),
    (-7, 12.4, 2.8, 1.2), (-4.5, 6.1, 1.8, 2.1), (6.6, 3.75, 3, 2.1), (12.5, 5.25, 2.2, 2.3),
    (16.9, 11.4, 2, 1.1), (12.1, 12, 3, .9), (-9, -12.4, 4, 1.1), (-5, -6.1, 2.6, 1.9),
    (4, -11.7, 2.7, 1.5), (9.6, -13, 2.7, 1.4), (15.8, -12, 2.3, 2.8),
    (17.6, 3.3, 1, 4.7), (17.8, -9.1, .8, 3.1), (-19.2, -12.8, 3.1, 1),
    (4, 12, 1.4, 1.3), (-2.1, -2.2, 1.8, .9), (10, -5.5, 2, .8),
)
PALETTES = (
    ("#303d36", "#465440", "#627555", "#87916a", "#ba9673"),
    ("#383e37", "#4e5745", "#6b7553", "#929066", "#ad8266"),
    ("#2e3f39", "#3e5347", "#567562", "#829581", "#a89b74"),
)
STONE = ("#756b5d", "#837866", "#6e685e", "#786c58", "#696154", "#8b7e6a")


def brush(d, pixels, width):
    if len(pixels) > 1:
        d.line(pixels, 255, width=width, joint="curve")
    r = width // 2
    for x, y in pixels:
        d.ellipse((x-r, y-r, x+r, y+r), 255)


def dress_world(image, point, roads, bank_at):
    """잔돌과 틈새 풀은 길 마스크에 맞춘다. 기존 나루 널판·물길은 그대로 둔다."""
    r = Random(20482)
    d = ImageDraw.Draw(image)
    w, h = image.size
    road_mask = Image.new("L", image.size)
    m = ImageDraw.Draw(road_mask)
    for nodes in roads:
        brush(m, [point(x, y) for x, y in nodes], 33)
    hardscape = Image.new("L", image.size)
    p = ImageDraw.Draw(hardscape)
    for ox, oy, rx, ry in [(0, 0, 110, 43), (2, 11.4, 23, 55), (-13, -8.8, 51, 18),
                           (13, -2.1, 64, 26), (9.4, 8.9, 50, 17), (-9.5, 8.7, 37, 15)]:
        x, y = point(ox, oy)
        p.ellipse((x-rx, y-ry, x+rx, y+ry), 255)
    mp = road_mask.load()
    pp = hardscape.load()
    edge = road_mask.filter(ImageFilter.MaxFilter(11)).load()
    deck_x, deck_y = point(12.46, -3.13)
    _, deck_end = point(20.1, -5.43)

    def dry(x, y):
        return 6 <= x < bank_at(y)-11 and not (x >= deck_x and deck_y <= y <= deck_end)

    # 정사각 카펫이 아니라 오래된 넓적돌의 가장자리를 불규칙하게 깐다.
    for y in range(5, h-6, 6):
        x = 4 + (y // 6 % 2) * 6
        while x < w-15:
            a = r.randrange(8, 14)
            if dry(x+a, y) and mp[x+1,y] and mp[x+a,y+3]:
                if pp[x,y] and r.randrange(7):
                    d.polygon([(x,y+1),(x+2,y-1),(x+a-2,y),(x+a,y+2),(x+a-1,y+4),(x+2,y+4)],
                              fill=r.choice(STONE), outline="#524e43")
                    d.line((x+3,y,x+a-3,y), r.choice(("#a09277", "#938975", "#8a7e68")))
                    if r.randrange(4) == 0:
                        d.point((x+a-2,y+3),"#3e5146")
                elif r.random() < .45:
                    d.line((x+1,y,x+a-3,y),r.choice(("#6b5a45","#857256","#79654f","#5c5141")))
                    if r.random() < .4:
                        d.point((x+3,y+2),"#9b8463")
            x += a+1
    for y in range(5,h-5,3):
        for x in range(7,w-8,4):
            if not mp[x,y] and edge[x,y] and dry(x,y) and r.random() < .21:
                d.polygon([(x-1,y),(x+1,y-1),(x+3,y),(x+1,y+2)],
                          fill=r.choice(("#776e57","#5a5b4a","#88806a","#686352")))
                if r.random() < .28:
                    d.point((x+1,y-1),"#a4987c")

    # 길 바깥의 돌 틈과 낙엽에 식생을 군락으로 놓아 수평 패턴을 끊는다.
    for xx, yy, sx, sy in GROVES:
        cx, cy = point(xx, yy)
        dark, soil, stem, light, seed = PALETTES[2 if xx > 11 else 1 if abs(yy)>8 else 0]
        for j in range(round(10*(sx+sy))):
            x,y=round(r.gauss(cx,sx*8)),round(r.gauss(cy,sy*8))
            if y <= 9 or y >= h-5 or not dry(x,y) or edge[x,y]:
                continue
            k=2 if j%13==0 else 1
            d.line((x-4*k,y,x+5*k,y),dark,width=2)
            d.line((x-4*k,y-1,x+3*k,y-1),soil)
            for dx,dy in ((-5,-3),(-2,-6),(2,-7),(4,-4)):
                d.line([(x+dx//2,y),(x+dx*k//2,y-2*k),(x+dx*k,y+dy*k)],stem,width=k)
                if abs(dx)<=2:
                    d.point((x+dx*k,y+dy*k+1),light)
            if r.randrange(6)==0:
                d.point((x-2*k,y-6*k),seed)
        for j in range(10):
            x,y=round(r.gauss(cx,sx*10)),round(r.gauss(cy,sy*10))
            if y <= 6 or y >= h-5 or not dry(x,y) or edge[x,y]:
                continue
            d.polygon([(x-4,y),(x-2,y-3),(x+3,y-3),(x+5,y+1),(x+2,y+3),(x-4,y+2)],
                      fill="#606252",outline="#394343")
            d.line((x-1,y-2,x+2,y-2),"#92917a")
    # 바닥 상태를 알려 주는 물 고임, 바퀴 자국과 물길.
    for xx, yy in ((-20.3,-4.5),(-18.25,4.4),(-7.5,6.3),(12.75,6.9),(16.6,-9.6)):
        x,y=point(xx,yy)
        if edge[x,y]:
            continue
        d.polygon([(x-18,y+1),(x-11,y-2),(x+7,y-3),(x+18,y),(x+15,y+4),
                   (x+1,y+5),(x-15,y+4)],fill="#3e514a",outline="#343f39")
        d.line((x-8,y-1,x+9,y-1),"#688179")
        d.line((x-3,y+3,x+7,y+3),"#53716a")
    for xx,yy in ((-2.6,.30),(1.8,-.94),(2.4,9.15),(13.3,-2.1)):
        x,y=point(xx,yy)
        d.rectangle((x-4,y-3,x+4,y+3),fill="#494741",outline="#93856b")
        for dx in (-2,0,2):
            d.line((x+dx,y-2,x+dx,y+2),"#292b2d")
    # 걷는 표면과 구분되는 엷은 길이의 반사. 널판 위로 그리지 않는다.
    for y in range(2,h-2,2):
        if deck_y <= y <= deck_end:
            continue
        b = bank_at(y)
        for j in range(3):
            x=r.randrange(b+5,w-2)
            if r.randrange(4)==0:
                d.line((x,y,min(x+r.randrange(3,18),w-1),y),r.choice(("#3c6065","#537575","#47676b","#233f48")))


    # 시장 앞의 물빠짐 돌줄과 마차가 돌던 자국. 지형 위 표면 무늬로만 사용한다.
    for anchor,span in [((-6,-2),33),((5,2),36),((-2,-3),21)]:
        ax,ay=point(*anchor)
        for row in range(3):
            y=ay+4+row*3
            for x in range(ax-span//2+row%2*2,ax+span//2,6):
                w=r.randrange(3,6)
                d.line((x,y+1,x+w,y+1),"#645c51")
                d.line((x,y,x+w-1,y),r.choice(["#887f6b","#968b76","#797769"]))
        for j in range(2):
            d.arc((ax-27,ay+5+j*4,ax+22,ay+19+j*4),12,153,fill="#665b4d")
    # 잔교의 물때 눈금과 묶인 통발. 바닥 원화이므로 기존 진입점은 보존한다.
    ax,ay=point(19,-5.6)
    d.line((ax,ay-5,ax,ay+7),"#54483c",3)
    for dy in (-3,0,3): d.line((ax-1,ay+dy,ax+1,ay+dy),"#c4ac82")
    for dx in (-15,-5):
        d.ellipse((ax+dx-4,ay-1,ax+dx+3,ay+3),fill="#4e5148",outline="#8a8169")
        for k in (-2,0,2): d.line((ax+dx+k,ay,ax+dx+k-1,ay+2),"#a1967b")
    d.line((ax-18,ay+2,ax-11,ay+5,ax-5,ay+2,ax,ay+3),"#998b70")


def flora():
    """고사 관목, 엉겅퀴, 은빛 갈대, 양치류, 이끼 묘표, 재빛 관목. 투명 32px 칸."""
    sheet = Image.new("RGBA", (192,32))
    tones = (
        ("#3a3937","#716053","#9a7a59"), ("#364b40","#667757","#927184"),
        ("#35564c","#627f68","#bab18b"), ("#383f37","#60724a","#9a9663"),
        ("#424744","#707166","#999481"), ("#3b423e","#626d5b","#9a9e77"),
    )
    r=Random(911)
    for i,(dark,mid,light) in enumerate(tones):
        tile=Image.new("RGBA",(32,32)); d=ImageDraw.Draw(tile)
        d.ellipse((6,27,26,31),fill="#273932")
        for j in range(12):
            x=r.randrange(3,29)
            top=r.randrange(3 if i in (0,2) else 7,20)
            a=12+r.randrange(9)
            elbow=(round((a+x)*.5),top+5)
            d.line([(a,29),elbow,(x,top)],dark,width=2)
            d.line([elbow,(x,top)],mid)
            if i in (1,2,5) and j%2==0:
                d.ellipse((x-1,top-2,x+1,top+1),fill=light)
            if i==3:
                for k in range(3):
                    y=top+k*3+2
                    d.line([(x-k,y),(x+2*k+2,y+1)],mid)
                d.point((x,top),light)
            if i==0 and j%2==0:
                d.line([elbow,(elbow[0]-4,elbow[1]-2)],mid)
        if i==4:
            d.polygon([(10,29),(10,17),(13,12),(20,12),(23,17),(22,29)],fill=mid,outline=dark)
            d.line([(12,18),(15,14),(19,14),(21,17)],light)
            d.line([(12,25),(20,25)],"#58705a")
        # 빛을 받는 잎은 왼쪽 가장자리, 접힌 잎의 그림자는 오른쪽 아래에 둔다.
        if i in (1,3,5):
            for j in range(28):
                x,y=r.randint(4,26),r.randint(14,27)
                side=-1 if x<16 else 1
                tip=(x+side*r.randint(2,5),y-r.randint(2,6))
                d.polygon([(x,y),(x-2,y-2),tip,(x+2,y-2)],dark)
                d.line([(x,y-1),tip],mid)
                if j%3==0:d.point(tip,light)
        elif i==4:
            d.line([(16,16),(15,19),(17,20),(15,23)],dark)
            for j in range(16):
                x,y=r.randint(10,21),r.randint(23,28)
                d.line((x,y,x+1,y),'#80875f')
        elif i==2:
            for x,y in [(7,11),(13,8),(20,5),(24,13)]:
                d.line([(16,28),(x+1,y+4),(x,y)],mid)
                d.line((x,y,x-1,y-3),light,2)
        d.point((16,31),dark)
        sheet.paste(tile,(i*32,0))
    return material_finish(sheet,"leaf")
