"""지역 데이터의 RGB 키 순서대로 32px 반복 타일을 그린다. 각 칸은 로컬 2×2칸이다."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw
KEYS = (0x675846,0x967957,0x807058,0x385a68,0x6e9291,0x635b52,0x343638,
        0xb08a60,0x776855,0x534638,0x9a8569,0x6c6657,0x493d34,0x9b8061)
def draw(key):
    rng=Random(key)
    base=bytes.fromhex(f"{key:06x}")
    def shade(d):
        return tuple(max(0,min(255,c+d)) for c in base)
    im=Image.new("RGB",(32,32),shade(-8)); p=ImageDraw.Draw(im)
    if key in (0x385a68,0x6e9291):
        for y in range(0,32,3):
            for _ in range(3):
                x=rng.randrange(32)
                p.line([(x,y+1),(x+3,y+1),(x+4,y),(x+8,y)],shade(rng.randint(3,23)))
        if key==0x6e9291:
            for x,y in ((2,4),(16,22),(26,12)):
                p.polygon([(x,y),(x+4,y-2),(x+7,y),(x+5,y+3),(x+1,y+3)],"#555f58")
                p.line((x+1,y,x+4,y-1),"#abb099")
    elif key in (0xb08a60,0x534638,0x493d34):
        for y in range(0,32,8):
            p.line((0,y,31,y),shade(-37));p.line((0,y+1,31,y+1),shade(9))
            x=(y*3+5)%32
            p.line((x,y+1,x,y+7),shade(-25))
            for i in range(6):
                x=rng.randrange(32); yy=y+rng.randint(2,6)
                p.line((x,yy,x+rng.randrange(2,9),yy),shade(rng.choice([-15,3,8])))
            p.point((2,y+4),shade(-43));p.point((3,y+5),shade(12))
    elif key in (0x343638,0x9a8569):
        for y in range(-2,33,8):
            for x in range(-16+(y%3)*3,32,15):
                p.polygon([(x,y+2),(x+3,y),(x+12,y),(x+14,y+4),(x+11,y+7),(x+1,y+7)],shade(rng.randrange(-2,9)))
                p.line((x+2,y+2,x+9,y+1),shade(17))
                p.line((x+3,y+7,x+10,y+7),shade(-20))
    else:
        for i in range(75):
            x,y=rng.randrange(32),rng.randrange(32)
            p.line((x,y,x+rng.randrange(1,4),y),shade(rng.randrange(-18,7)))
        for x,y in ((4,7),(19,25),(28,16)):
            p.polygon([(x,y),(x+2,y-2),(x+5,y-1),(x+4,y+1)],shade(16))
            p.line((x,y+1,x+3,y+1),shade(-26))
        if key in (0x675846,0x635b52,0x6c6657):
            for x,y in ((2,21),(22,8)):
                p.line([(x-2,y-3),(x,y),(x+2,y-5)],"#657056")
    return im
if __name__=="__main__":
    out=Path(__file__).resolve().parents[1]/'Assets/_Game/Resources/VillageExpansion'
    atlas=Image.new('RGB',(32*len(KEYS),32))
    for i,key in enumerate(KEYS):atlas.paste(draw(key),(32*i,0))
    atlas.save(out/'RegionTiles.png')
