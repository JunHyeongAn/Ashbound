"""Static integration checks for the native starter-village assets and dimensions."""
from pathlib import Path
import re
import unittest

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
TOWN = ROOT / "Assets/_Game/Resources/VillageExpansion"

class DockDistrictTests(unittest.TestCase):
    def test_ground_covers_town_and_preserves_pixel_import(self):
        with Image.open(TOWN / "DistrictGround.png") as terrain:
            self.assertEqual(terrain.size, (52 * 16, 34 * 16))
            self.assertEqual(terrain.mode, "RGBA")
            self.assertEqual(terrain.getchannel("A").getextrema(), (255, 255))
            water = terrain.getpixel((49 * 16, 21 * 16))
            self.assertGreater(water[2], water[0])
        texture_meta = (TOWN / "DistrictGround.png.meta").read_text()
        self.assertIn("filterMode: 0", texture_meta)
        self.assertIn("textureCompression: 0", texture_meta)

    def test_halo_falls_to_transparent_at_edges(self):
        with Image.open(TOWN / "LanternGlow.png") as glow:
            self.assertEqual(glow.size, (48, 48))
            self.assertGreater(glow.getpixel((23, 23))[3], 100)
            self.assertEqual(glow.getpixel((0, 0))[3], 0)

    def test_native_resources_and_usage_are_wired(self):
        runtime = ROOT / "Assets/_Game/Runtime/Unity"
        for file, resource in {
            "MovementYard.cs":"DistrictGround", "VillageSetDressing.cs":"Props",
            "TownVillagers.cs":"Townsfolk", "VillageLife.cs":"FoundingResidents"
        }.items():
            self.assertTrue((TOWN / (resource + ".png")).exists())
            self.assertIn("VillageExpansion/" + resource, (runtime / file).read_text())
        metas = list(TOWN.glob("*.meta"))
        guids = [re.search(r"^guid: (\w+)$", p.read_text(), re.M).group(1) for p in metas]
        self.assertEqual(len(guids), len(set(guids)))
