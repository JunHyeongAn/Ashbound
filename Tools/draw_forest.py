"""AB-030. 고정 시드로 16 PPU 숲길과 숲지기·약초꾼·이정표 시트를 만든다."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

out = Path(__file__).resolve().parents[1] / "Assets/_Game/Art"
rng = Random(30)
ground = Image.new("RGBA", (1344, 768), "#273937")
d = ImageDraw.Draw(ground)
ink = "#21202b"


def oval(x, y, w, h, color):
    d.ellipse((x-w, y-h, x+w, y+h), color)


def pine(x, y, w):
    oval(x, y, w, 5, "#1b292c")
    d.rectangle((x-3, y-20, x+3, y), "#704838", ink)
    for level in range(3):
        r = w - level*3
        b = y - 8 - level*10
        for i in range(4):
            col = (ink, "#213635", "#2f5044", "#53704c")[i]
            a = r - i*2
            d.polygon([(x, b-2*r), (x-a, b-i*3-4), (x-a//2, b-i*3-6),
                       (x-3, b-i*3), (x+3, b-i*3-5), (x+a, b-i*3-2)], col)
        for _ in range(8):
            u = x+rng.randint(-r//2, r//2)
            v = b-rng.randint(6, r)
            d.line((u, v, u+2, v-1), "#678551")


# 중앙 교차로에서 양쪽 작업장과 남쪽 귀환 표지를 잇는다.
oval(672, 385, 180, 100, "#526042")
for _ in range(4200):
    x, y = rng.randint(516, 828), rng.randint(288, 473)
    oval(x, y, rng.randint(1, 7), 2, rng.choice(["#576a43", "#445942", "#626744"]))
for x, y in [(672, y) for y in range(373, 484)] + [(x, 381-abs(x-672)//4) for x in range(567, 778)]:
    oval(x+rng.randint(-3, 3), y, 14, 10, "#90704d")
for _ in range(3400):
    x, y = rng.randint(535, 808), rng.randint(310, 458)
    road = ground.getpixel((x, y))[0] == 144
    c = rng.choice(["#b18b5a", "#755841", "#c89d66"] if road else ["#81924d", "#364c39", "#a49651"])
    d.line((x, y, x+rng.randint(1, 3), y-int(not road)), c)
for y in range(6, 826, 23):
    for x in range(0, 1370, 30):
        u, v = x+rng.randint(-8, 8), y+rng.randint(-5, 5)
        if abs(u-672) < 147 and 316 < v < 518:
            continue
        pine(u, v, rng.randint(16, 24))
for x, y in [(601, 399), (748, 403), (650, 344), (710, 370)]:
    for i in range(7):
        u, v = x+rng.randint(-6, 6), y+rng.randint(-4, 4)
        d.line((u, v, u, v-3), "#263d38")
        oval(u, v-3, 1, 1, "#e6b355")
ground.save(out / "Forest.png")

sheet = Image.new("RGBA", (48, 24))
d = ImageDraw.Draw(sheet)
for x, coat, light in [(7, "#305754", "#679684"), (23, "#823f32", "#d77a46")]:
    for dx in (-3, 1):
        d.rectangle((x+dx, 17, x+dx+2, 23), "#473438", ink)
    d.polygon([(x, 6), (x-6, 11), (x-5, 18), (x+5, 18), (x+6, 11)], coat, ink)
    d.line((x-4, 12, x+3, 16), "#dea45e")
    oval(x, 7, 5, 5, ink)
    oval(x, 8, 3, 3, "#c78a63")
    for dx in (-2, 2):
        d.point((x+dx, 8), ink)
    d.polygon([(x-5, 6), (x-2, 1), (x+3, 2), (x+5, 6)], light, ink)
    d.line((x-4, 11, x-4, 15), light)
d.line((13, 6, 13, 22), "#dea45e")
d.rectangle((27, 13, 30, 18), "#b27b45", ink)
d.rectangle((38, 5, 41, 23), "#89553c", ink)
d.polygon([(33, 6), (46, 6), (46, 12), (40, 17), (33, 12)], "#ba7844", ink)
d.line((37, 10, 40, 13, 43, 10), "#ffe0a0", 2)
sheet.save(out / "ForestPosts.png")
