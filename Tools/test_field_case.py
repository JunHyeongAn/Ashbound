"""가방과 새 원화가 런타임에서 사용하는 크기 및 설정 참조를 유지하는지 검사한다."""
from pathlib import Path
import unittest
from PIL import Image

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"

class FieldCaseTests(unittest.TestCase):
    def test_layout_asset_matches_script(self):
        path = ROOT / "Runtime/Unity/FieldInterfaceSettings.cs.meta"
        guid = path.read_text().split("guid: ")[1].splitlines()[0]
        data = (ROOT / "Resources/TravelMenu/FieldInterfaceSettings.asset").read_text()
        self.assertIn(guid, data)
        self.assertIn("vitalsScale: 1", data)

    def test_inventory_texture_and_distinct_facings(self):
        with Image.open(ROOT / "Resources/TravelMenu/FieldCase.png") as im:
            self.assertEqual(im.size, (310,195))
        with Image.open(ROOT / "Art/Traveler.png") as im:
            poses = [im.crop((0,y,24,y+32)).tobytes() for y in (0,32,64)]
            self.assertEqual(len(set(poses)),3)
