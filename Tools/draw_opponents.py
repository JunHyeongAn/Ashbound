"""숲 정찰병·약탈자·고참의 후드, 가죽모자, 투구를 16 PPU로 그린다."""
from pathlib import Path
from material_finish import finish as material_finish
from PIL import Image, ImageDraw
art=Path(__file__).resolve().parents[1]/'Assets/_Game/Art'
sheet=Image.new('RGBA',(48,24))
for i,(cloth,light) in enumerate([('#39534a','#78956a'),('#734039','#bd7452'),('#4e5066','#b3aca2')]):
    cell=Image.new('RGBA',(16,24))
    d=ImageDraw.Draw(cell)
    edge='#252430'
    for x in (4,9):
        d.rectangle((x,16,x+2,23),fill='#684739',outline=edge)
    d.polygon([(4,9),(11,9),(14,17),(9,19),(2,17)],fill=cloth,outline=edge)
    d.line((4,12,10,16),fill=light,width=2)
    d.ellipse((3,2,12,11),fill='#b98361',outline=edge)
    d.polygon([(2,7),(3+i,3),(7,0 if i==0 else 2),(12,3),(13,7)],fill=cloth,outline=edge)
    d.line((4,6,11,5),fill=light)
    d.point((9,8),fill=edge)
    if i==2: d.rectangle((10,6,11,10),fill=light)
    if i==1: d.line((3,8,1,12),fill='#b4483c',width=2)
    d.line((5,14,10,15),"#714d37",2);d.point((8,15),"#d7b16a")
    d.line((11,12,14,9),"#b6bfac"); d.point((14,8),"#e1d7b0")
    sheet.alpha_composite(cell,(16*i,0))
material_finish(sheet,"cloth").save(art/'Opponents.png')
