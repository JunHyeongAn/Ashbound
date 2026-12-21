"""가방과 수련 화면의 32픽셀 도감 원화. 각 칸의 투명 여백을 유지한다."""
from pathlib import Path
from material_finish import finish as material_finish
from PIL import Image,ImageDraw
out=Path(__file__).resolve().parents[1]/"Assets/_Game/Resources/TravelMenu"
out.mkdir(exist_ok=True)
sheet=Image.new("RGBA",(224,32))
for i in range(7):
    tile=Image.new("RGBA",(32,32))
    d=ImageDraw.Draw(tile)
    edge="#202229"; metal="#92a9a4"; pale="#e2d8ae"; brass="#bd9255"; wood="#856044"
    if i in (0,5):
        d.line((6,26,24,6),edge,6)
        d.polygon([(12,18),(23,5),(27,3),(26,9),(15,21)],metal,edge)
        d.line((14,18,24,7),pale)
        d.line((7,15,18,24),brass,3)
        d.line((5,27,12,20),wood,3)
        if i==5: d.arc((3,3,27,27),193,280,brass,2)
    elif i in (1,6):
        d.line((5,28,24,7),edge,4);d.line((5,27,22,9),wood,2)
        d.polygon([(17,12),(27,3),(25,12),(20,16)],metal,edge)
        d.line((20,12,25,7),pale)
        d.line((16,14,20,17),brass,2)
        if i==6: d.line((5,16,12,8),brass,2)
    elif i==2:
        d.line((7,27,20,10),edge,6);d.line((7,26,20,10),wood,3)
        d.polygon([(12,6),(17,2),(29,11),(24,17),(13,10)],metal,edge)
        d.line((17,4,26,11),pale,2); d.line((14,6,23,13),brass,2)
    elif i==3:
        d.ellipse((3,10,29,24),"#aa7748",edge);d.arc((5,11,26,22),185,300,pale,2)
        for x in (11,16,21):d.line((x,12,x-3,17),"#704d38",2)
    else:
        d.polygon([(16,2),(27,8),(25,20),(16,29),(7,20),(5,8)],"#49625e",brass)
        d.line((16,6,16,23),pale,2);d.line((10,13,21,13),brass,2)
    # 작은 픽셀에서도 칼등, 창의 결속 끈, 망치의 타격면이 분리돼 보인다.
    if i in (0,5):
        d.line((15,19,24,9),"#546973",2)
        d.line((14,18,25,5),"#e6e4c7")
        for x,y in [(7,24),(9,22)]:d.point((x,y),"#d29f6b")
        d.rectangle((4,26,7,28),brass);d.point((4,26),pale)
    if i in (1,6):
        d.line((18,13,24,7),"#c9d5c9")
        for x,y in [(14,16),(15,15),(16,14)]:d.line((x,y,x+2,y+1),"#ca9870")
    if i==2:
        d.polygon([(24,10),(28,11),(24,16),(21,14)],"#526572")
        d.line((14,6,24,12),"#d4dbcc")
        for x,y in [(7,25),(9,23),(11,21)]:d.line((x,y,x+2,y+1),"#c0804e")
    if i==3:
        d.arc((4,11,28,23),5,164,"#794b32",2)
        for x,y in [(10,13),(15,12),(21,12)]:d.line((x,y,x-2,y+3),"#e8c798")
    sheet.alpha_composite(tile,(i*32,0))
material_finish(sheet,"metal").save(out/"Icons.png")
