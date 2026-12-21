"""마을 확장 픽셀 원화의 셀 계약, 원본 일치 및 임포트 설정."""
import unittest

from PIL import Image
from draw_village_expansion import ART, make_props, make_townsfolk


class VillageExpansionArtTests(unittest.TestCase):
    def assert_source(self, filename, maker, cell, columns, rows):
        image = Image.open(ART / filename)
        self.assertEqual(image.size, (cell * columns, cell * rows))
        self.assertEqual(image.mode, "RGBA")
        self.assertEqual(image.tobytes(), maker().tobytes())
        seen = set()
        for row in range(rows):
            for col in range(columns):
                x, y = col * cell, row * cell
                frame = image.crop((x, y, x + cell, y + cell))
                alpha = frame.getchannel("A")
                colors = set(alpha.tobytes())
                self.assertEqual(colors, {0, 255})
                self.assertEqual(alpha.getpixel((cell // 2, cell - 1)), 255)
                self.assertEqual(alpha.getbbox()[3], cell)
                self.assertNotIn(frame.tobytes(), seen)
                seen.add(frame.tobytes())
        meta = (ART / (filename + ".meta")).read_text()
        for contract in ("filterMode: 0", "spriteMode: 0", "spritePixelsToUnits: 16",
                         "textureCompression: 0", "enableMipMap: 0", "nPOTScale: 0",
                         "alphaUsage: 1", "alphaIsTransparency: 1"):
            self.assertIn(contract, meta)

    def test_townsfolk(self):
        self.assert_source("Townsfolk.png", make_townsfolk, 32, 6, 3)

    def test_props(self):
        self.assert_source("Props.png", make_props, 64, 8, 1)

    def test_resource_guids_distinct(self):
        files = [ART / "Townsfolk.png.meta", ART / "Props.png.meta"]
        files += [ART.with_suffix(".meta"), ART.parent.with_suffix(".meta")]
        guids = [f.read_text().splitlines()[1] for f in files]
        self.assertEqual(len(set(guids)), len(guids))
