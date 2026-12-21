"""후면 공격 네 장의 불투명한 몸 픽셀은 칼에 덮이지 않아야 한다."""
import unittest
from pathlib import Path
from PIL import Image

class AttackArtTests(unittest.TestCase):
    def test_back_pose_occludes_weapon(self):
        art = Path(__file__).resolve().parents[1]/'Assets/_Game/Art'
        with Image.open(art/'Attack.png') as sheet, Image.open(art/'Traveler.png') as body:
            for phase, stride in enumerate((1,2,2,0)):
                pose = body.convert('RGBA').crop((24*stride,64,24*(stride+1),96))
                for y in range(32):
                    for x in range(24):
                        pixel = pose.getpixel((x,y))
                        if pixel[3] == 255:
                            self.assertEqual(pixel, sheet.getpixel((phase*48+12+x,104+(0,1,2,0)[phase]+y)))
