"""16 PPU 원화 마감. 재질마다 빛받는 면의 폭과 표면 결을 달리한다."""
from PIL import Image, ImageChops, ImageDraw
from random import Random


def finish(image, material):
    """알파와 피벗을 보존한다. 색면 경계 안쪽에만 반사광과 접촉 그림자를 얹는다."""
    original = image.convert("RGBA")
    rgb = original.convert("RGB")
    luma = rgb.convert("L")
    left = ImageChops.offset(luma, 1, 1)
    below = ImageChops.offset(luma, -1, -1)
    rim = ImageChops.subtract(luma, left).point(lambda x: min(112, x*2))
    shade = ImageChops.subtract(luma, below).point(lambda x: min(92, x*2))
    # 빛은 위쪽의 옅은 볏짚색, 그림자는 푸른 먹색으로 통일한다.
    strength = {"metal": .42, "timber": .31, "stone": .32, "leaf": .32,
                "cloth": .24, "land": .24, "leather": .30}[material]
    rgb = Image.composite(Image.blend(rgb, Image.new("RGB",rgb.size,"#f0d7a8"),strength),rgb,rim)
    rgb = Image.composite(Image.blend(rgb,Image.new("RGB",rgb.size,"#152b32"),.56),rgb,shade)
    # 큰 색면에만 결을 놓아 작은 눈·단추와 외곽선은 건드리지 않는다.
    if material in ("timber","stone","land","leather"):
        rng = Random(531)
        pen = ImageDraw.Draw(rgb)
        w,h=rgb.size
        for _ in range(w*h//14):
            x,y=rng.randrange(1,w-4),rng.randrange(1,h-2)
            length=rng.randrange(2,5) if material=="timber" else rng.randrange(1,4)
            if luma.getpixel((x,y))!=luma.getpixel((x+length,y)) or original.getpixel((x,y))[3]<240: continue
            c=rgb.getpixel((x,y))
            lift=rng.choice((-11,-7,6,10))
            pen.line((x,y,x+length-1,y),tuple(min(255,max(0,v+lift)) for v in c))
    if image.mode=="RGBA":rgb.putalpha(original.getchannel("A"))
    return rgb
