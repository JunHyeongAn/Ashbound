"""마을 확장 원화. Pillow로 16 PPU 투명 원본을 그리며 보간하지 않는다."""
from pathlib import Path
from random import Random

from material_finish import finish as material_finish
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources/VillageExpansion"
INK, COAL, UMBER = "#21202b", "#342834", "#51363a"
WOOD, OAK, STRAW = "#6c483c", "#9e6c4e", "#cfa571"
SKIN, CHIN, IVORY = "#d79768", "#905b46", "#fae2ac"
STONE, SLATE, LIMESTONE = "#4b4b58", "#787778", "#a59c85"
RUST, BRICK, EMBER = "#733e3c", "#995747", "#d3974f"
MOSS, FERN, REED = "#465a49", "#70815a", "#9e9b69"
SEA, TEAL, FOAM = "#294857", "#4c7274", "#82a395"
PRUNE, MAUVE = "#4a3852", "#795e7a"


def tile(size):
    image = Image.new("RGBA", (size, size))
    return image, ImageDraw.Draw(image)


def box(d, x, y, w, h, color, edge=None):
    d.rectangle((x, y, x + w - 1, y + h - 1), fill=color, outline=edge)


def shape(d, points, color, edge=INK):
    d.polygon(points, fill=color, outline=edge)


def line(d, points, color, width=1):
    d.line(points, color, width)


def ellipse(d, bounds, color, edge=INK):
    d.ellipse(bounds, fill=color, outline=edge)


def person(i, direction):
    img, d = tile(32)
    east = direction == 1
    north = direction == 2
    # 겉옷·반사광·두건의 재질을 인물마다 달리한다.
    palette = [(SEA, TEAL, WOOD), (RUST, BRICK, UMBER), (STONE, SLATE, INK),
               (WOOD, OAK, RUST), (MOSS, FERN, SEA), (PRUNE, MAUVE, COAL)]
    coat, light, cap = palette[i]
    pen_x = 2 if east else 0
    sheathed = i in (4, 5)
    if not sheathed:
        for x, y in ((10, 26 if east else 27), (17, 27)):
            box(d, x, y, 5, 5 if y == 27 else 5, UMBER, INK)
            line(d, [(x + 1, y + 1), (x + 2, y + 1)], OAK)
    else:
        box(d, 13, 30, 7, 2, COAL, INK)

    if i == 0:  # 염수 묻은 노와 접은 소매
        line(d, [(5, 27), (8, 6)], INK, 3)
        line(d, [(5, 25), (8, 7)], OAK, 1)
        shape(d, [(6, 8), (5, 5), (8, 0), (10, 2), (9, 7)], WOOD)
        line(d, [(7, 5), (9, 2)], STRAW)
    elif i == 1:  # 등에 진 장작 다발
        x = 3 if east or north else 18
        shape(d, [(x, 8), (x + 7, 5), (x + 11, 15), (x + 7, 22), (x, 18)], UMBER)
        for k in range(4):
            line(d, [(x + k * 2, 14), (x + k * 2 + 2, 7 + k)], OAK, 2)
        line(d, [(x, 15), (x + 8, 11)], STRAW, 2)
    elif i == 2:  # 장대와 세로형 방패
        line(d, [(26, 30), (26, 4)], INK, 3)
        line(d, [(26, 27), (26, 4)], OAK)
        shape(d, [(24, 6), (26, 0), (28, 6), (26, 7)], SLATE)
        d.point((26, 3), IVORY)
    elif i == 4:  # 짧은 풀바구니는 몸 뒤에 고인다
        ellipse(d, (4, 15, 13, 23), WOOD)
        line(d, [(6, 18), (11, 18)], STRAW)
    elif i == 5:
        line(d, [(8, 24), (5, 30), (11, 29)], INK, 2)

    if sheathed:
        shape(d, [(11 + pen_x, 12), (20 + pen_x, 12), (24, 20), (24, 30),
                  (7, 30), (8, 19)], coat)
        shape(d, [(12 + pen_x, 15), (14 + pen_x, 15), (13, 28), (10, 28)], light, light)
        line(d, [(19 + pen_x, 17), (21 + pen_x, 28)], cap, 2)
    else:
        shape(d, [(10 + pen_x, 13), (20 + pen_x, 13), (22 + pen_x, 18), (20, 25),
                  (20, 28), (10, 28), (10, 24), (8 + pen_x, 18)], coat)
        line(d, [(11 + pen_x, 15), (10 + pen_x, 19), (11, 24)], light, 2)
        line(d, [(10, 22), (20, 22)], cap, 2)
        if not north:
            box(d, 15 + pen_x, 22, 2, 1, EMBER if i != 2 else LIMESTONE)

    if i in (4, 5):  # 뒤/옆에서도 보이는 후드
        shape(d, [(10 + pen_x, 14), (8 + pen_x, 10), (10 + pen_x, 5),
                  (15 + pen_x, 2 if i == 4 else 4), (20 + pen_x, 5),
                  (23 + pen_x, 12), (20 + pen_x, 16), (12 + pen_x, 17)], light)
        if north:
            line(d, [(12 + pen_x, 8), (14 + pen_x, 5), (17 + pen_x, 5)], coat)
        else:
            x = 14 + pen_x if east else 12
            shape(d, [(x, 12), (x + 1, 8), (x + 5, 8), (x + 7, 11),
                      (x + 5, 14), (x + 1, 15)], COAL)
            line(d, [(x + 2, 13), (x + 4, 13)], CHIN)
            d.point((x + (5 if east else 2), 10), STRAW)
    else:
        x = 11 + pen_x
        shape(d, [(x, 6), (x + 8, 6), (x + (10 if east else 8), 10),
                  (x + 7, 14), (x + 2, 14), (x, 11)], cap if north else SKIN)
        if not north:
            line(d, [(x + 2, 12), (x + 7, 12)], CHIN, 2)
            d.point((x + (7 if east else 2), 9), INK)
            if not east:
                d.point((x + 6, 9), INK)
        if i == 0:
            shape(d, [(x - 2, 8), (x, 4), (x + 3, 3), (x + 7, 4),
                      (x + 10, 7), (x + 9, 8)], STRAW)
            line(d, [(x, 6), (x + 7, 6)], WOOD)
        elif i == 1:
            shape(d, [(x - 1, 9), (x, 4), (x + 3, 3), (x + 8, 5),
                      (x + 9, 8)], RUST)
            line(d, [(x + 1, 5), (x + 6, 5)], BRICK)
        elif i == 2:
            shape(d, [(x - 2, 9), (x - 1, 4), (x + 3, 2), (x + 7, 3),
                      (x + 9, 6), (x + 9, 10)], SLATE)
            line(d, [(x + 2, 4), (x + 2, 7)], LIMESTONE)
            if not north:
                box(d, x + 3, 8, 5 if east else 4, 1, COAL)
        elif i == 3:
            shape(d, [(x - 3, 8), (x, 6), (x + 2, 3), (x + 7, 3),
                      (x + 9, 6), (x + 11, 8), (x + 8, 9)], RUST)
            line(d, [(x + 1, 6), (x + 7, 6)], STRAW)

    arm = 16 + pen_x if east else 8
    shape(d, [(arm, 15), (arm + 3, 17), (arm + 2, 22), (arm - 1, 23),
              (arm - 2, 20)], light)
    if i in (0, 1, 3, 4):
        box(d, arm - 1, 21, 3, 3, CHIN, UMBER)
    if i == 2:
        x = 18 if east else 5 if not north else 19
        shape(d, [(x, 17), (x + 7, 16), (x + 8, 19), (x + 7, 25),
                  (x + 4, 28), (x + 1, 25)], RUST)
        line(d, [(x + 4, 18), (x + 4, 25)], STRAW)
        d.point((x + 3, 21), IVORY)
    if i == 3:  # 점등기 작은 불과 등 손잡이
        x = 23 if east else 6 if north else 5
        ellipse(d, (x, 18, x + 4, 23), UMBER)
        box(d, x - 1, 22, 7, 8, WOOD, INK)
        box(d, x + 1, 23, 3, 5, EMBER)
        line(d, [(x + 2, 24), (x + 2, 26)], IVORY)
    if i == 4 and not north:  # 약초
        for dx, dy in ((0, 1), (2, 0), (3, 2)):
            x = 19 + pen_x + dx
            line(d, [(x - 1, 25), (x, 19 + dy)], FERN, 2)
        box(d, 17 + pen_x, 25, 8, 4, OAK, INK)
    if i == 5 and not north:  # 천으로 싼 추모꽃
        x = 21 + pen_x
        line(d, [(x - 2, 27), (x + 2, 21)], FERN)
        for dx, dy in ((0, 0), (2, -2), (3, 1)):
            d.point((x + dx, 21 + dy), IVORY)
        line(d, [(x - 2, 26), (x, 26)], MAUVE)
    # 발 피벗을 16,31로 통일한다. 방향별로 걸침이 다르더라도 바닥 정렬은 보존한다.
    d.point((16, 31), INK)
    return material_finish(img,"cloth")


def plank(d, x, y, w, h):
    box(d, x, y, w, h, WOOD, INK)
    if h > w:
        line(d, [(x + 1, y + 1), (x + 1, y + h - 2)], OAK)
    else:
        line(d, [(x + 1, y + 1), (x + w - 2, y + 1)], OAK)


def lit_window(d, x, y):
    box(d, x, y, 10, 12, UMBER, INK)
    box(d, x + 2, y + 2, 6, 7, EMBER)
    box(d, x + 3, y + 3, 4, 2, IVORY)
    line(d, [(x + 5, y + 1), (x + 5, y + 9)], WOOD)
    line(d, [(x + 1, y + 10), (x + 8, y + 10)], OAK)


def crate(d, x, y, w, h):
    box(d, x, y, w, h, WOOD, INK)
    box(d, x + 2, y + 2, w - 4, h - 4, OAK, UMBER)
    line(d, [(x + 2, y + h - 3), (x + w - 3, y + 2)], STRAW, 2)
    for u, v in ((x + 1, y + 1), (x + w - 2, y + h - 2)):
        d.point((u, v), STONE)


def prop(i):
    img, d = tile(64)
    r = Random(521 + i)
    if i == 0:
        # 낮은 경사 외벽, 돌 기초, 이끼가 내린 처마.
        shape(d, [(9, 35), (54, 35), (54, 58), (48, 63), (10, 62)], WOOD)
        box(d, 10, 40, 43, 17, "#7f715b")
        for x in range(11, 53, 5):
            line(d, [(x, 40), (x, 55)], UMBER)
        for x in range(10, 53, 6):
            box(d, x, 56, min(6, 54 - x), 6, STONE, INK)
            line(d, [(x + 1, 57), (min(52, x + 4), 57)], SLATE)
        box(d, 46, 10, 8, 21, STONE, INK)
        box(d, 45, 10, 10, 4, SLATE, INK)
        shape(d, [(3, 40), (18, 20), (32, 14), (48, 19), (60, 39), (53, 42), (8, 42)], MOSS)
        for y, a, b in ((20, 19, 48), (25, 14, 51), (30, 11, 54), (35, 7, 58)):
            for x in range(a, b - 2, 5):
                box(d, x, y, 4, 3, r.choice((FERN, MOSS, COAL, WOOD)))
                if r.randrange(3) == 0:
                    d.point((x + 1, y), REED)
        plank(d, 6, 38, 51, 4)
        lit_window(d, 15, 43)
        plank(d, 29, 42, 12, 21)
        line(d, [(32, 43), (32, 60)], UMBER)
        line(d, [(33, 61), (40, 61)], STRAW)
        d.point((37, 53), EMBER)
    elif i == 1:
        # Gabled open-front workbench; gaps remain transparent for a covered rather than solid look.
        shape(d, [(6, 33), (16, 19), (34, 12), (47, 17), (58, 34), (50, 38), (11, 38)], SEA)
        for y, a, b in ((20, 17, 47), (24, 14, 50), (28, 11, 54), (32, 8, 57)):
            for x in range(a, b - 3, 6):
                box(d, x, y, 5, 3, r.choice((TEAL, SEA, FOAM)))
        for x in (8, 52):
            plank(d, x, 35, 5, 26)
        line(d, [(12, 51), (24, 38)], WOOD, 3)
        line(d, [(51, 51), (40, 38)], WOOD, 3)
        plank(d, 5, 35, 54, 4)
        box(d, 17, 47, 33, 5, OAK, INK)
        for x in (20, 44):
            plank(d, x, 51, 4, 10)
        line(d, [(17, 45), (48, 45)], UMBER)
        box(d, 24, 42, 4, 5, SLATE, INK)
        box(d, 33, 40, 8, 6, STONE, INK)
        line(d, [(36, 41), (41, 41)], LIMESTONE)
        crate(d, 31, 55, 12, 9)
        line(d, [(24, 61), (48, 61)], WOOD, 2)
    elif i == 2:
        shape(d, [(17, 57), (47, 57), (51, 61), (43, 63), (16, 63), (13, 60)], STONE)
        shape(d, [(21, 39), (32, 28), (42, 39), (43, 57), (20, 57)], SLATE)
        shape(d, [(27, 44), (32, 39), (37, 44), (36, 54), (27, 54)], COAL)
        for x, y in ((19, 48), (40, 49), (24, 56), (41, 58)):
            line(d, [(x, y), (x + 4, y)], LIMESTONE)
        for x, y in ((29, 49), (34, 50), (17, 55)):
            box(d, x, y + 2, 2, 4, STRAW)
            d.point((x + 1, y), IVORY)
        line(d, [(27, 58), (35, 58)], MOSS, 2)
        d.point((31, 34), LIMESTONE)
    elif i == 3:
        shape(d, [(26, 60), (39, 60), (42, 63), (22, 63)], STONE)
        plank(d, 30, 25, 5, 37)
        line(d, [(31, 27), (37, 22), (41, 24)], WOOD, 3)
        ellipse(d, (38, 24, 43, 28), WOOD)
        shape(d, [(36, 30), (39, 27), (44, 27), (47, 30), (46, 39),
                  (44, 42), (39, 41), (37, 38)], UMBER)
        box(d, 39, 31, 6, 7, EMBER)
        box(d, 40, 32, 3, 4, IVORY)
        line(d, [(42, 30), (42, 39)], WOOD)
        line(d, [(25, 62), (31, 62)], SLATE)
    elif i == 4:
        shape(d, [(8, 34), (39, 40), (42, 49), (12, 47), (7, 41)], WOOD)
        for y in (37, 41, 44):
            line(d, [(10, y), (40, y + 3)], OAK)
        line(d, [(38, 47), (53, 53), (56, 58)], UMBER, 3)
        line(d, [(38, 45), (51, 48), (57, 47)], OAK, 2)
        ellipse(d, (21, 43, 41, 63), COAL)
        ellipse(d, (23, 45, 39, 61), OAK)
        ellipse(d, (25, 47, 37, 59), UMBER)
        for x, y in ((32, 45), (39, 53), (26, 58)):
            line(d, [(31, 53), (x, y)], STRAW)
        box(d, 29, 51, 4, 4, STONE, INK)
        line(d, [(12, 52), (14, 49), (19, 47)], WOOD, 2)
    elif i == 5:
        crate(d, 17, 47, 17, 17)
        crate(d, 32, 49, 17, 15)
        crate(d, 24, 35, 17, 16)
        box(d, 37, 55, 4, 2, RUST)
        line(d, [(23, 61), (25, 61)], IVORY)
    elif i == 6:
        shape(d, [(19, 63), (26, 58), (27, 45), (25, 33), (18, 29),
                  (15, 19), (18, 19), (23, 27), (28, 27), (28, 20),
                  (24, 9), (25, 6), (32, 17), (34, 27), (38, 25),
                  (44, 14), (46, 13), (43, 25), (37, 33), (35, 46),
                  (36, 55), (45, 61), (34, 60), (32, 63)], UMBER)
        line(d, [(29, 58), (31, 51), (30, 36), (27, 29), (22, 27)], OAK, 2)
        line(d, [(32, 48), (34, 39), (32, 31), (39, 28)], WOOD, 2)
        line(d, [(40, 27), (48, 24), (52, 18)], UMBER, 2)
        line(d, [(29, 18), (31, 10), (35, 6)], UMBER, 2)
        box(d, 25, 57, 3, 2, MOSS)
    elif i == 7:
        for x, y, tx in ((20, 43, 30), (24, 35, 30), (29, 39, 32),
                         (35, 32, 33), (39, 43, 34), (46, 47, 34),
                         (17, 51, 29), (45, 36, 35)):
            line(d, [(tx, 63), (x, y)], MOSS if x % 2 else FERN, 2)
            if y < 45:
                box(d, x - 1, y - 2, 3, 5, OAK, UMBER)
                d.point((x, y - 1), STRAW)
        for j in range(7):
            x = 23 + j * 3
            line(d, [(30 + j // 2, 63), (x, 55 - (j * 5 % 7))], FERN)
        line(d, [(26, 63), (38, 63)], SEA)
        d.point((28, 60), REED)
    d.point((32, 63), INK)
    return material_finish(img,"timber")


def make_townsfolk():
    sheet = Image.new("RGBA", (192, 96))
    for row in range(3):
        for col in range(6):
            sheet.paste(person(col, row), (col * 32, row * 32))
    return sheet


def make_props():
    sheet = Image.new("RGBA", (512, 64))
    for col in range(8):
        sheet.paste(prop(col), (col * 64, 0))
    return sheet


if __name__ == "__main__":
    ART.mkdir(parents=True, exist_ok=True)
    make_townsfolk().save(ART / "Townsfolk.png")
    make_props().save(ART / "Props.png")
