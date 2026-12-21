"""외곽 성벽, 성문 문짝, 수변 세관의 16 PPU 원화를 생성한다."""
from random import Random

from material_finish import finish as material_finish
from PIL import Image, ImageDraw

from draw_village_expansion import (
    ART, COAL, EMBER, FERN, FOAM, INK, IVORY, LIMESTONE, MOSS, OAK, RUST,
    SEA, SLATE, STONE, STRAW, TEAL, UMBER, WOOD, box, crate, ellipse, line, plank, shape,
)

MORTAR = "#383742"
MID_STONE = "#64616b"
SHADE = "#514d5a"
EDGE = "#87817d"
MOSS_DARK = "#394641"
WET = "#3c5c60"
BLACKWOOD = "#3d2d33"
IRON = "#545460"


def north_wall():
    """폭 48칸의 연속 성벽. 픽셀 392–439의 성문 하단에는 돌을 칠하지 않는다."""
    image = Image.new("RGBA", (768, 64))
    d = ImageDraw.Draw(image)
    rng = Random(482)
    gap_left, gap_right = 392, 440

    def pier(x0, x1):
        box(d, x0, 32, x1 - x0, 32, MORTAR)
        for row, y in enumerate((34, 40, 46, 52, 58)):
            x = x0 - ((row % 2) * 6)
            while x < x1:
                length = rng.randrange(9, 16)
                start, finish = max(x0, x), min(x1, x + length)
                if finish - start > 2:
                    tone = rng.choice((STONE, STONE, SHADE, MID_STONE, MID_STONE, "#575861"))
                    box(d, start, y, finish - start - 1, 5, tone)
                    line(d, [(start + 1, y), (finish - 3, y)], rng.choice((SLATE, EDGE, MID_STONE)))
                    if rng.randrange(4) == 0:
                        d.point((start + 1, y + 3), MOSS_DARK)
                    if rng.randrange(8) == 0:
                        line(d, [(finish - 3, y + 2), (finish - 3, y + 3), (finish - 2, y + 4)], MORTAR)
                x += length
        line(d, [(x0, 63), (x1 - 1, 63)], INK)
        for x in range(x0, x1 - 4, 14):
            if rng.randrange(3) == 0:
                dy = rng.randrange(2)
                line(d, [(x, 62), (x + 2, 61 - dy), (x + 6, 61)], MOSS)
                line(d, [(x + 1, 62), (x + 8, 62)], MOSS_DARK)

    def curtain(start, end):
        # 엷은 두 줄의 덮개돌과 반복 간격이 조금씩 다른 흉벽을 얹는다.
        box(d, start, 29, end - start, 6, STONE, INK)
        for x in range(start + 1, end - 2, 15):
            line(d, [(x, 30), (min(x + 12, end - 2), 30)], SLATE)
            if rng.randrange(4) == 0:
                line(d, [(x + 3, 32), (min(x + 8, end - 2), 32)], MOSS)
        for x in range(start + 2, end - 12, 24):
            height = rng.choice((7, 8, 8, 9))
            box(d, x, 30 - height, 13, height, STONE, INK)
            line(d, [(x + 1, 31 - height), (x + 11, 31 - height)], SLATE)
            line(d, [(x + 1, 34 - height), (x + 10, 34 - height)], SHADE)

    pier(0, gap_left)
    pier(gap_right, 768)
    curtain(0, 376)
    curtain(456, 768)

    # 성문 위 아치의 중량은 굵은 양쪽 벽체로 전달된다.
    # 이 도형의 안쪽을 지워 여닫는 문짝 앞과 아래로 실제로 통하는 바닥을 남긴다.
    arch = Image.new("RGBA", image.size)
    a = ImageDraw.Draw(arch)
    shape(a, [(372, 63), (372, 37), (378, 29), (383, 21), (389, 15),
              (402, 10), (414, 8), (427, 10), (440, 15), (449, 21),
              (454, 29), (460, 37), (460, 63)], STONE)
    opening = [(392, 64), (392, 39), (394, 29), (401, 22), (410, 19),
               (421, 19), (430, 22), (437, 29), (439, 39), (439, 64)]
    a.polygon(opening, fill=(0, 0, 0, 0))
    for x0, x1 in ((373, 392), (440, 460)):
        for y in (40, 46, 52, 58):
            line(a, [(x0, y), (x1 - 2, y)], EDGE)
            line(a, [(x0, y + 4), (x1 - 2, y + 4)], MORTAR)
            a.point((x1 - 4 if x0 < 400 else x0 + 4, y + 2), MOSS_DARK)
    for p, q in (((376, 36), (391, 38)), ((383, 24), (395, 28)), ((392, 16), (402, 21)),
                 ((405, 11), (411, 18)), ((425, 11), (422, 18)), ((438, 16), (430, 21)),
                 ((448, 24), (437, 28)), ((455, 36), (440, 38))):
        line(a, [p, q], MORTAR, 2)
    line(a, [(377, 33), (387, 20), (401, 13), (414, 11), (428, 13),
             (442, 20), (453, 33)], EDGE)
    shape(a, [(412, 9), (419, 9), (420, 14), (418, 18), (413, 18), (411, 14)], SLATE)
    a.point((415, 12), LIMESTONE)
    line(a, [(373, 63), (391, 63)], INK)
    line(a, [(441, 63), (459, 63)], INK)
    image.alpha_composite(arch)
    return material_finish(image,"stone")


def gate_leaves():
    """왼쪽은 측면으로 접힌 문짝, 오른쪽은 철띠가 이은 닫힌 문짝."""
    result = Image.new("RGBA", (128, 64))
    opened = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(opened)
    for left in (True, False):
        a, b = (1, 7) if left else (56, 62)
        inner = b if left else a
        shape(d, [(a, 34), (b, 29 if left else 35), (b, 61),
                  (a, 63 if not left else 61)], WOOD)
        line(d, [(inner, 34), (inner, 61)], UMBER)
        for y in (40, 52):
            box(d, a + 1, y, b - a - 1, 3, IRON, INK)
            d.point(((a + b) // 2, y + 1), SLATE)
    result.paste(opened, (0, 0))

    closed = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(closed)
    for x0, x1, points in (
        (8, 31, [(8, 63), (8, 39), (10, 30), (17, 24), (25, 21), (31, 21), (31, 63)]),
        (32, 55, [(32, 21), (39, 21), (47, 24), (53, 30), (55, 39), (55, 63), (32, 63)]),
    ):
        shape(d, points, BLACKWOOD)
        for x in range(x0 + 2, x1 - 1, 4):
            top = 25 + max(0, abs(x - 32) - 11)
            box(d, x, top, 3, 62 - top, WOOD)
            line(d, [(x + 1, top + 2), (x + 1, 56)], OAK if x % 3 else UMBER)
        for y in (42, 53):
            box(d, x0 + 1, y, x1 - x0, 4, IRON, INK)
            for x in range(x0 + 4, x1 - 1, 6):
                d.point((x, y + 1), SLATE)
        line(d, [(x0 + 1, 62), (x1 - 1, 62)], UMBER)
    box(d, 27, 45, 10, 7, UMBER, INK)
    box(d, 29, 47, 6, 3, IRON, SLATE)
    d.point((32, 48), INK)
    result.paste(closed, (64, 0))
    return material_finish(result,"timber")


def quay():
    """젖은 나루 잔교·통관 작업대·밧줄·황동 등불. 기준 발은 48,63."""
    image = Image.new("RGBA", (96, 64))
    d = ImageDraw.Draw(image)
    rng = Random(358)
    shape(d, [(7, 49), (23, 41), (81, 42), (90, 51), (83, 59),
              (66, 63), (17, 63), (4, 57)], BLACKWOOD)
    for row, y in enumerate((45, 49, 53, 57, 61)):
        start = [18, 10, 7, 10, 16][row]
        end = [82, 85, 86, 82, 77][row]
        x = start
        while x < end:
            length = min(rng.randrange(9, 20), end - x)
            box(d, x, y, length, min(3, 64 - y), rng.choice((WOOD, BLACKWOOD, WET)))
            if length > 6:
                line(d, [(x + 1, y), (x + length - 3, y)], rng.choice((WET, OAK, TEAL)))
                d.point((x + length - 2, y + 1), INK)
            x += length + 1

    # 앞쪽에 선 잔교 기둥과 물품을 내리는 빈 작업면을 분리한다.
    for x, y in ((8, 52), (18, 53), (77, 49), (85, 45)):
        plank(d, x, y, 4, min(11, 64 - y))
        d.point((x + 1, y + 1), LIMESTONE)
    line(d, [(12, 55), (15, 58), (19, 57)], STRAW)
    line(d, [(79, 52), (83, 54), (86, 49)], OAK)

    shape(d, [(14, 30), (23, 23), (33, 16), (49, 14), (63, 17),
              (73, 25), (78, 32), (15, 34)], SEA)
    for y, start, end in ((19, 28, 63), (23, 24, 69), (27, 20, 73), (31, 16, 77)):
        for x in range(start, end - 3, 6):
            color = rng.choice((TEAL, SEA, WET))
            box(d, x, y, 5, 3, color)
            if rng.randrange(5) == 0:
                line(d, [(x, y), (x + 3, y)], FOAM)
    for x in (17, 24, 62, 72):
        plank(d, x, 31, 4, 23 if x in (17, 72) else 20)
    line(d, [(21, 42), (30, 34)], WOOD, 2)
    line(d, [(72, 42), (65, 35)], WOOD, 2)
    plank(d, 13, 32, 66, 4)
    # 매입 장부와 도장, 빗방울이 걸친 등.
    plank(d, 32, 44, 28, 4)
    plank(d, 34, 48, 4, 8)
    plank(d, 54, 48, 4, 8)
    shape(d, [(41, 43), (41, 41), (47, 40), (48, 42), (52, 41),
              (53, 43), (48, 44)], STRAW, UMBER)
    d.point((45, 42), IVORY)
    box(d, 56, 41, 3, 3, RUST, UMBER)
    line(d, [(68, 35), (68, 39)], COAL)
    shape(d, [(65, 39), (68, 37), (71, 39), (71, 46), (65, 46)], UMBER)
    box(d, 66, 40, 4, 4, EMBER)
    box(d, 67, 40, 2, 2, IVORY)
    crate(d, 22, 47, 11, 9)
    crate(d, 14, 49, 10, 7)
    # 장대가 잔교에 기대어 있고 밧줄 끝이 휘어진다.
    line(d, [(81, 54), (89, 36)], INK, 2)
    line(d, [(80, 53), (88, 37)], OAK)
    ellipse(d, (60, 54, 75, 60), WOOD)
    ellipse(d, (63, 55, 72, 58), STRAW, OAK)
    line(d, [(71, 58), (76, 60), (81, 58)], STRAW)
    for x, y in ((27, 60), (29, 58), (74, 62)):
        d.point((x, y), FERN)
    return material_finish(image,"timber")


if __name__ == "__main__":
    ART.mkdir(parents=True, exist_ok=True)
    for name, make in (("NorthWall", north_wall), ("GateLeaves", gate_leaves), ("Quay", quay)):
        make().save(ART / f"{name}.png")
