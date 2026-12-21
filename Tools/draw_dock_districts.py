"""Render Ashbound's larger starter village at 16 PPU (no external assets)."""
from pathlib import Path
from random import Random
from math import sin, hypot

from material_finish import finish as material_finish
from PIL import Image, ImageDraw, ImageEnhance
from dress_blackriver import dress_world, flora

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/_Game/Resources/VillageExpansion"
OUT.mkdir(parents=True, exist_ok=True)
rng = Random(10614)
W, H, PPU = 52 * 16, 34 * 16, 16
im = Image.new("RGBA", (W, H), "#303b35")
d = ImageDraw.Draw(im)

def point(x, y):
    return round(W / 2 + x * PPU), round(H / 2 - y * PPU)

def road(nodes, size, color):
    pixels = [point(x, y) for x, y in nodes]
    d.line(pixels, color, width=size, joint="curve")
    r = size // 2
    for x, y in pixels:
        d.ellipse((x-r, y-r, x+r, y+r), color)

roads = [
    [(-18.5, .4),(-11.5, .6),(-6, 0),(0, 0),(6, -.6),(12,-2.5),(17,-2.1)],
    [(0,-14),(0,-9),(-.8,-5),(0,0),(0,6),(2,9),(2,15.7)],
    [(2,9),(9,9),(16,8)],
    [(-15,-11),(-15,-6),(-14.5,0),(-15.4,7.5),(-12,9),(-6,8.7),(2.8,9)],
    [(-15,-9),(-9,-9.5),(-3,-9),(3,-9),(9,-8.5),(15,-8),(16,-7),(15,-2),(15,3),(16,8)],
    [(-11,9),(-11,12),(-8,13)], [(9,9),(9,11.5),(12,12)],
]
for i in range(38):
    x,y=rng.randrange(W),rng.randrange(H)
    w,h=rng.randrange(35,110),rng.randrange(15,58)
    d.ellipse((x-w,y-h,x+w,y+h),rng.choice(["#354138","#3c4539","#2f4039","#38433a","#344238"]))
for thickness, color in [(37, "#4e4a3b"), (28, "#685642"), (15, "#71604a")]:
    for nodes in roads:
        road(nodes, thickness, color)
# Small footpaths connect the major lanes to working doors rather than ending in bare lawn.
doorpaths = [
    [(-17.4,10),(-17.2,8.8),(-15.4,7.8)],
    [(-17.5,-6.5),(-16.9,-7.4),(-15,-7.2)],
    [(-18.3,-12.4),(-17.6,-13.0),(-16.25,-12.3),(-15,-10.4)],
    [(-12.1,-12.3),(-12.2,-13.0),(-14,-12.2),(-15,-10.4)],
    [(11.35,-12.4),(12.35,-13.05),(13.55,-11.8),(14.35,-8.25)],
    [(16.5,-12.6),(16.55,-13.45),(17.55,-12.95),(17.5,-9.5),(16,-7.8)],
    [(-6,-2.15),(-6.8,-2.15),(-7.1,-1.3),(-7.0,0.1)],
    [(5,1.75),(4.3,1.1),(3.6,.05)],
]
for n in doorpaths:
    road(n, 13, "#484537")
    road(n, 8, "#695b49")
for _ in range(46500):
    x,y=rng.randrange(W),rng.randrange(H)
    r,g,b,_=im.getpixel((x,y))
    shift=rng.choice([-12,-7,-3,3,7,11])
    color=(max(0,r+shift),max(0,g+shift),max(0,b+shift),255)
    if r>=100 or rng.random()<.30:
        d.point((x,y),color)
        if rng.random()<.21 and x+1<W: d.point((x+1,y),color)
for _ in range(4000):
    x,y=rng.randrange(10,W-10),rng.randrange(10,H-10)
    if im.getpixel((x,y))[0]>83: continue
    col=rng.choice(["#283b38","#455441","#4e5b43","#575842"])
    d.line((x,y,x+1,y-2),col)
    if rng.random()<.33: d.point((x-1,y-2),col)

# KEEP the original market cross; feather the edges so the old painted rectangular wall disappears.
old = Image.open(ROOT / "Assets/_Game/Art/Yard.png").convert("RGBA")
blend = old.crop((672-112, 384-57, 672+112, 384+57))
blend = Image.blend(ImageEnhance.Color(blend).enhance(.62), Image.new("RGBA", blend.size, "#413d32"), .37)
alpha = Image.new("L", blend.size)
m=alpha.load()
for y in range(blend.height):
    for x in range(blend.width):
        border=min(x,blend.width-1-x,y,blend.height-1-y)
        m[x,y] = min(255, max(0, round((border-2) * 12)))
im.paste(blend,(W//2-112,H//2-57),alpha)

# The black river and bright wet edge. The bank's solid wall is behind the stained stones.
for y in range(H):
    wave=round(sin(y/41)*9+sin(y/17)*2)
    bank=point(19,0)[0]+wave
    d.line((bank-6,y,W,y), "#4e554c")
    d.line((bank,y,W,y), "#283f46")
    d.line((bank+4,y,W,y), "#284950")
    if y%3==0:
        for _ in range(8):
            x=rng.randrange(bank+3,W)
            d.line((x,y,min(x+rng.randrange(2,20),W-1),y),
                   rng.choice(["#283e46","#31565a","#3c6465","#2b4b52","#4c6a66"]))
for y in range(12,H-12,15):
    x=point(19,0)[0]+round(sin(y/41)*9+sin(y/17)*2)-7
    d.polygon([(x-4,y),(x+3,y-2),(x+7,y+1),(x+6,y+5),(x-2,y+5)],
              fill=rng.choice(["#676353","#585b51","#817867"]))
    d.line((x-2,y,x+4,y-1), "#9a8970")
# The wooden quay starts at the waterside lane, not in the middle of the village.
x0,y0=point(13.1,-3.2)
x1,y1=point(20,-5.3)
d.rectangle((x0-2,y0-2,x1+2,y1+2),fill="#343030")
for x in range(x0,x1,6):
    d.rectangle((x,y0,x+4,y1),fill=rng.choice(["#725344","#63483d","#785944","#5f483b"]))
    d.point((x+2,y0+1),"#ad845e")
    d.point((x+2,y1-1),"#342f31")
for y in (y0+3,y1-3):
    d.line((x0,y,x1,y),fill="#513e35",width=2)
for x in range(x0+6, x1, 21):
    d.rectangle((x,y0-3,x+2,y0+4),fill="#594539")
    d.point((x+1,y0-3), "#af9066")
# Water-darkened piles, a staggered landing lip, end-grain and mooring rings.
ramp = [(x0-10, y0+6), (x0, y0+2), (x0+2, y1-3), (x0-10, y1-7)]
d.polygon(ramp, fill="#594639", outline="#383231")
for y in range(y0+7, y1-7, 5):
    d.line((x0-9,y,x0-1,y), "#80614b")
for x in range(x0+7, x1-1, 20):
    d.rectangle((x,y1-6,x+3,y1+4),fill="#453835",outline="#362e30")
    d.point((x+1,y1-5),"#9a7356")
    if x>=point(17.8,0)[0]:
        d.rectangle((x+2,y1+3,x+5,y1+6),outline="#ad9874")
for x in range(x0+12,x1-4,11):
    y=y0+8+(x%8)
    d.line((x,y,x,y+5+(x%4)),"#684c40")
# Old perimeter markers make the physical edge visible without boxing in the former town center.
for yy in (-15, 15):
    for xx in range(-23,19):
        if (yy < 0 and abs(xx) < 2) or (yy > 0 and abs(xx - 2) < 2): continue
        x,y=point(xx + rng.uniform(-.23,.23), yy + rng.uniform(-.15,.15))
        if rng.random()<.8:
            d.polygon([(x-3,y),(x-1,y-3),(x+3,y-2),(x+5,y+1),(x-1,y+2)],
                      fill=rng.choice(["#52574d","#646558","#4b5148"]))
            d.point((x,y-3), "#8a8270")
# Frost, old cobbles, and little ashes gather beside the wayside shrine/market, but footpaths stay clear.
for ox,oy in [(-12,12),(-8,12),(9,12),(-5,-10),(6,-10),(0,0)]:
    mx,my=point(ox,oy)
    for _ in range(66):
        x=mx+rng.randint(-34,34); y=my+rng.randint(-19,19)
        d.rectangle((x,y,x+rng.randrange(1,4),y+1),fill=rng.choice(["#50544b","#777363","#8d826b","#5a5850"]))
dress_world(im, point, roads, lambda y: point(19,0)[0]+round(sin(y/41)*9+sin(y/17)*2))
# 나루에서 북쪽 묘역까지 강둑의 유속과 진흙 높이를 자갈 군락으로 표시한다.
for ox,oy in [(17.4,7.2),(16.8,2.4),(18.0,-6.9),(17.3,-10.1),(-12.7,3.5),(-9.5,6.8)]:
    mx,my=point(ox,oy)
    for j in range(21):
        x=mx+rng.randrange(-13,14); y=my+rng.randrange(-7,8)
        size=rng.choice((2,3,4,5))
        d.polygon([(x-size,y),(x-1,y-2),(x+size-1,y-1),(x+size,y+1),(x,y+2)],"#585d50",outline="#39443f")
        d.line((x-size+1,y,x,y-1),"#8b8972")
for ox,oy in [(7.8,9.9),(8.1,10.2),(10.2,10.6)]:
    x,y=point(ox,oy)
    d.polygon([(x-3,y),(x-3,y-7),(x,y-10),(x+3,y-8),(x+4,y)],"#686b5c",outline="#393f39")
    d.line((x-2,y-6,x,y-8),"#a3a18a");d.line((x,y-5,x+1,y-3),"#42473e")
material_finish(im,"land").save(OUT / "DistrictGround.png")
flora().save(OUT / "GroundGrowth.png")

glow=Image.new("RGBA",(48,48))
for y in range(48):
    for x in range(48):
        r=hypot((x-23.5)*1.09,(y-23.5)*.94)/23.5
        a=round(80*max(0,1-r)**2+75*max(0,1-r*2.7)**2)
        glow.putpixel((x,y),(255,round(143+64*a/155),round(58+49*a/155),a))
glow.save(OUT / "LanternGlow.png")
