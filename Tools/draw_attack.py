"""여행자 원화에서 발을 고정한 준비·베기·후속·복귀 프레임을 생성한다."""
from pathlib import Path
from PIL import Image, ImageDraw
art = Path(__file__).resolve().parents[1] / 'Assets/_Game/Art'
source = Image.open(art/'Traveler.png').convert('RGBA')
sheet = Image.new('RGBA',(192,144))
for row in range(3):
    for phase in range(4):
        stride = (1,2,2,0)[phase]
        pose = source.crop((24*stride,32*row,24*(stride+1),32*(row+1)))
        frame = Image.new('RGBA',(48,48))
        shift = (-2,2,3,0)[phase] if row == 1 else 0
        origin = (12+shift,8+(0,1,2,0)[phase])
        if row != 2:
            frame.alpha_composite(pose,origin)
        d = ImageDraw.Draw(frame)
        hand = (27+shift,29)
        tip = [[(13,19),(38,26),(35,43),(26,40)],
               [(18,12),(42,19),(46,32),(35,38)],
               [(36,34),(37,15),(22,8),(16,18)]][row][phase]
        d.line([hand,tip], fill='#252431',width=4)
        d.line([hand,tip], fill='#bbccc3',width=2)
        d.point(tip,fill='#fff2cf')
        d.rectangle((hand[0]-2,hand[1]-1,hand[0]+1,hand[1]+1), fill='#b98057')
        # 후면에서는 등과 망토가 칼·손보다 카메라에 가깝다.
        if row == 2:
            frame.alpha_composite(pose,origin)
        sheet.alpha_composite(frame,(phase*48,row*48))
sheet.save(art/'Attack.png')
