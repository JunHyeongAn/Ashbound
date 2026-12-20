"""설정 파일, 스크립트, 씬이 같은 에셋을 가리키는지 확인한다."""
import re
import unittest
from pathlib import Path

GAME = Path(__file__).resolve().parents[1] / 'Assets/_Game'


def guid(path):
    return re.search('^guid: (.*)$', Path(str(path)+'.meta').read_text(), re.M)[1]


class SettingsTests(unittest.TestCase):
    def test_settings_links(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        for name in ('CameraSettings', 'MovementSettings'):
            asset = GAME/f'Settings/{name}.asset'
            self.assertIn(guid(GAME/f'Runtime/Unity/{name}.cs'), asset.read_text())
            self.assertIn(guid(asset), scene)

    def test_view_fits_backdrop(self):
        for percent in (100, 110, 121, 150):
            for aspect in (4/3, 16/9, 21/9):
                height = 180 * percent / 100 * max(1, (16/9)/aspect)
                self.assertLessEqual(height, 384)
                self.assertLessEqual(height*aspect, 672)
