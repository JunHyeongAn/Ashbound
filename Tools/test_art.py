"""AB-004. 외부 라이브러리 없이 PNG 해상도, 임포트 설정 및 씬 연결을 검증한다."""
import re
import struct
import unittest
from pathlib import Path


class ArtTests(unittest.TestCase):
    def test_yard_and_sheet_references(self):
        game = Path(__file__).resolve().parents[1] / "Assets/_Game"
        scene = (game / "Scenes/Village.unity").read_text(encoding="utf-8-sig")
        for name, size in (("Forest", (1344, 768)), ("ForestPosts", (48, 24)), ("Yard", (1344, 768)), ("Residents", (144, 24)), ("Buildings", (320, 64)), ("Crate", (16, 16)), ("Signs", (60, 16)), ("Traveler", (72, 96))):
            with self.subTest(asset=name):
                png = game / "Art" / (name + ".png")
                self.assertEqual(struct.unpack(">II", png.read_bytes()[16:24]), size)
                meta = png.with_suffix(".png.meta").read_text(encoding="utf-8-sig")
                guid = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M)[1]
                field = "_crateTexture" if name == "Crate" else "_" + name.lower()
                self.assertIn(field + ": {fileID: 2800000, guid: " + guid, scene)
                for setting in ("filterMode: 0", "enableMipMap: 0", "nPOTScale: 0",
                                "textureCompression: 0"):
                    self.assertIn(setting, meta)
