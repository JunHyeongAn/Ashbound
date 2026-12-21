"""배포 음원의 참조와 루프 경계, 지역 아틀라스와 런타임 키의 일치를 검사한다."""
from array import array
from pathlib import Path
import re
import unittest
import wave

from PIL import Image
from draw_region_tiles import KEYS, draw

GAME=Path(__file__).resolve().parents[1]/"Assets/_Game"
SOUND=GAME/"Resources/BlackriverSound"

class MediaTests(unittest.TestCase):
    def test_audio_references_and_levels(self):
        runtime="".join((GAME/f"Runtime/Unity/{s}.cs").read_text() for s in ("VillageOpening","VillageInteraction"))
        for name in ("strings","wind","embers","river","bell","inspect"):
            self.assertIn(f'"BlackriverSound/{name}"',runtime)
            clip=SOUND/(name+".wav")
            self.assertTrue(Path(str(clip)+".meta").is_file())
            with wave.open(str(clip)) as sound:
                self.assertEqual((sound.getnchannels(),sound.getframerate(),sound.getsampwidth()),(1,24000,2))
                data=array('h',sound.readframes(sound.getnframes()))
            self.assertGreater(max(data),6000)
            self.assertLess(max(map(abs,data)),30000)
            if name in ("river","strings"):
                self.assertLess(abs(data[0]-data[-1]),3500)

    def test_region_tiles(self):
        runtime=(GAME/"Runtime/Unity/ForestTravel.cs").read_text()
        keys=re.search(r'TileKeys=\{([^}]+)',runtime).group(1)
        self.assertEqual(KEYS,tuple(int(s,16) for s in keys.split(',')))
        with Image.open(GAME/"Resources/VillageExpansion/RegionTiles.png") as atlas:
            self.assertEqual(atlas.size,(len(KEYS)*32,32))
            for i,key in enumerate(KEYS):
                self.assertEqual(atlas.crop((i*32,0,i*32+32,32)).tobytes(),draw(key).tobytes())
