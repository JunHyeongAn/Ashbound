"""검은 강 마을 배경과 런타임 원화 계약의 회귀 검사."""
from pathlib import Path
import unittest

from PIL import Image
from dress_blackriver import flora

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/_Game/Resources/VillageExpansion"


class BlackRiverDressingTests(unittest.TestCase):
    def test_flora_source_and_visible_cells(self):
        with Image.open(ART / "GroundGrowth.png") as image:
            self.assertEqual(image.size, (192, 32))
            self.assertEqual(image.mode, "RGBA")
            self.assertEqual(image.tobytes(), flora().tobytes())
            for x in range(0, 192, 32):
                alpha = image.crop((x, 0, x + 32, 32)).getchannel("A")
                self.assertEqual(alpha.getpixel((16, 31)), 255)
                self.assertEqual(set(alpha.tobytes()), {0, 255})

    def test_ground_layers_and_walkable_boundary_visual_contract(self):
        with Image.open(ART / "DistrictGround.png") as image:
            # 북쪽 성문과 주요 동서/남북 통로에 새 포장, 북서쪽 그늘과 동쪽 수역 유지.
            paving = image.crop((437, 56, 459, 100)).getchannel("R").tobytes()
            market = image.crop((370, 250, 461, 292)).getchannel("R").tobytes()
            self.assertGreater(sum(pixel >= 126 for pixel in paving), 30)
            self.assertGreater(sum(pixel >= 126 for pixel in market), 150)
            water = image.crop((783, 110, 815, 125))
            self.assertTrue(all(b > r for r, b in zip(water.getchannel("R").tobytes(), water.getchannel("B").tobytes())))

    def test_runtime_and_importer(self):
        text = (ROOT / "Assets/_Game/Runtime/Unity/VillageSetDressing.cs").read_text()
        self.assertIn("view.BuildGroundGrowth()", text)
        self.assertIn('Resources.Load<Texture2D>("VillageExpansion/GroundGrowth")', text)
        self.assertIn("view.sortingOrder = -1", text)
        meta = (ART / "GroundGrowth.png.meta").read_text()
        for marker in ("filterMode: 0", "enableMipMap: 0", "textureCompression: 0", "spriteMode: 0"):
            self.assertIn(marker, meta)
