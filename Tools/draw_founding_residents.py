"""Preserve three F01 silhouettes and give each a three-direction, two-pose walking sheet."""
from pathlib import Path
from material_finish import finish as material_finish
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
src = Image.open(ROOT / "Art/Residents.png").convert("RGBA")
out = Image.new("RGBA", (48, 144))
ink, skin = "#21202b", "#efb277"
coats = ["#ad7045", "#35404c", "#356679"]
lights = ["#fff1c6", "#abbbac", "#69a69b"]
hats = ["#fff1c6", "#697483", "#ac4033"]
def pixel_character(i, heading):
    face = src.crop((16*i, 0, 16*i+16, 24))
    if heading == 0:
        return face
    frame = Image.new("RGBA", (16, 24))
    d=ImageDraw.Draw(frame)
    def b(x,y,z,w,c, outline=None):d.rectangle((x,y,z,w), fill=c, outline=outline)
    b(4,18,7,23,"#643939",ink); b(9,18,12,23,"#643939",ink)
    if heading == 1:
        b(5,10,11,20,coats[i],ink)
        b(4,12,5,18,coats[i],ink); b(10,16,12,18,skin,ink)
        b(6,12,7,16,lights[i]); b(9,15,11,16,"#603837")
        b(5,4,11,10,skin,ink); b(11,7,12,8,skin); b(10,7,10,7,ink)
        d.ellipse((4,1,12,7),fill=hats[i],outline=ink)
        if i == 0:
            d.ellipse((6,0,11,4),fill=hats[i],outline=ink); b(5,15,9,19,lights[i]); d.ellipse((10,15,15,18),fill="#e59c46",outline=ink)
        if i == 1:
            b(4,7,12,8,"#35404c",ink); b(4,12,8,19,"#ac4033",ink); b(12,6,12,23,"#ad7045")
            d.polygon(((11,6),(12,1),(13,6)),fill=lights[i])
        if i == 2:
            b(4,5,12,6,"#643939",ink); b(4,8,6,10,"#603837"); d.line((6,12,9,18),fill="#e59c46",width=2)
    else:
        b(3,11,12,20,coats[i],ink)
        b(4,13,5,16,lights[i]); b(11,13,12,16,coats[i]); b(1,13,3,18,coats[i],ink); b(12,13,14,18,coats[i],ink)
        b(3,4,12,11,"#603837",ink)
        d.ellipse((3,1,12,8),fill=hats[i],outline=ink)
        if i == 0:
            d.ellipse((5,0,10,4),fill=hats[i],outline=ink); d.line((5,13,10,18),fill=lights[i]); d.line((10,13,5,18),fill=lights[i])
        if i == 1:
            b(6,1,9,3,"#ac4033"); b(2,12,6,19,"#ac4033",ink); b(13,6,13,23,"#ad7045")
            d.polygon(((12,6),(13,1),(14,6)),fill=lights[i])
        if i == 2:
            b(2,5,13,6,"#643939",ink); d.line((5,12,10,18),fill="#e59c46",width=2)
    return frame

for i in range(3):
    for h in range(3):
        idle=pixel_character(i,h)
        step=idle.copy()
        foot=idle.crop((8,20,13,24))
        step.paste((0,0,0,0),(8,19,13,24))
        step.paste(foot,(8,19))
        out.paste(idle,(i*16,h*48))
        out.paste(step,(i*16,h*48+24))
material_finish(out,"cloth").save(ROOT/"Resources/VillageExpansion/FoundingResidents.png")
