"""성벽 통로와 문짝, 부두 원본 및 Unity 메타 검증."""
import unittest

from PIL import Image
from draw_village_gate import ART, gate_leaves, north_wall, quay


class VillageGateArtTests(unittest.TestCase):
    def source(self, stem, make, size):
        path = ART / (stem + ".png")
        with Image.open(path) as image:
            self.assertEqual(image.mode, "RGBA")
            self.assertEqual(image.size, size)
            self.assertEqual(image.tobytes(), make().tobytes())
            a = image.getchannel("A")
        self.assertEqual(set(a.tobytes()), {0, 255})
        meta = path.with_suffix(".png.meta").read_text()
        for marker in ("filterMode: 0", "textureCompression: 0", "spriteMode: 0", "spritePixelsToUnits: 16"):
            self.assertIn(marker, meta)
        return a

    def test_continuous_base_and_exact_gate_clearance(self):
        a = self.source("NorthWall", north_wall, (768, 64))
        for x in range(768):
            self.assertEqual(a.getpixel((x, 63)), 0 if 392 <= x < 440 else 255, x)
        self.assertIsNone(a.crop((392, 41, 440, 64)).getbbox())
        self.assertEqual(a.getpixel((416, 15)), 255)

    def test_gate_states_at_same_pivot(self):
        a = self.source("GateLeaves", gate_leaves, (128, 64))
        self.assertIsNone(a.crop((8, 30, 56, 64)).getbbox())
        self.assertEqual(a.crop((64 + 8, 40, 64 + 56, 64)).getextrema(), (255, 255))

    def test_quay(self):
        a = self.source("Quay", quay, (96, 64))
        self.assertEqual(a.getpixel((48, 63)), 255)
        self.assertEqual(a.getpixel((0, 63)), 0)

    def test_guids_distinct(self):
        files = sorted(ART.glob("*.meta"))
        guids = [f.read_text().splitlines()[1] for f in files]
        self.assertEqual(len(guids), len(set(guids)))
