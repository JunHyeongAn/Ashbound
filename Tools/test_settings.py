"""설정 파일, 스크립트, 씬이 같은 에셋을 가리키는지 확인한다."""
import re
import unittest
from pathlib import Path

GAME = Path(__file__).resolve().parents[1] / 'Assets/_Game'


def guid(path):
    return re.search('^guid: (.*)$', Path(str(path)+'.meta').read_text(), re.M)[1]


class SettingsTests(unittest.TestCase):
    def test_resident_prefabs(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        links = scene.split('  _templates:', 1)[1].split('  _residents:', 1)[0]
        expected = []
        for i, name in enumerate(('Baker', 'Guard', 'Boatman')):
            prefab = GAME/f'Prefabs/{name}.prefab'
            expected.append(guid(prefab))
            content = prefab.read_text()
            self.assertIn(guid(GAME/'Runtime/Unity/ResidentView.cs'), content)
            self.assertIn(f'_column: {i}', content)
            for field in ('work', 'inn', 'home'):
                self.assertIn(f'_{field}:', content)
        self.assertEqual(expected, re.findall(r'fileID: 11400000, guid: (\w+)', links))

    def test_settings_links(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        for name in ('ForestSettings', 'SaveSettings', 'WorldSettings', 'DialogueSettings', 'InteractionSettings', 'DaylightSettings', 'CameraSettings', 'WorldScaleSettings', 'MovementSettings', 'VillageSettings'):
            asset = GAME/f'Settings/{name}.asset'
            self.assertIn(guid(GAME/f'Runtime/Unity/{name}.cs'), asset.read_text())
            self.assertIn(guid(asset), scene)

    def test_interaction_links(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        self.assertIn(guid(GAME/'Runtime/Unity/VillageInteraction.cs'), scene)
        settings = (GAME/'Settings/InteractionSettings.asset').read_text(encoding='utf-8-sig')
        self.assertEqual(len(re.findall(r'^  - ', settings, re.M)), 5)
        movement = (GAME/'Settings/MovementSettings.asset').read_text()
        percent = int(re.search(r'_playerPercent: (\d+)', movement)[1])
        self.assertTrue(50 <= percent <= 100)

    def test_daylight_dependencies(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        self.assertIn(guid(GAME/'Art/SunShadow.shader'), scene)
        self.assertIn(guid(GAME/'Runtime/Unity/VillageDaylight.cs'), scene)
        self.assertIn('DaylightSettings.asset',
                      (GAME.parent/'Editor/AshboundSettingsWindow.cs').read_text())

    def test_dialogue_wiring(self):
        scene = (GAME/'Scenes/Village.unity').read_text()
        self.assertIn(guid(GAME/'Runtime/Unity/VillageDialogue.cs'), scene)
        data = (GAME/'Settings/DialogueSettings.asset').read_text(encoding='utf-8-sig')
        for place in ('market', 'warehouse', 'dock', 'gate', 'home'):
            self.assertIn('  ' + place + ':', data)
        import json
        actions = json.loads((GAME.parent/'Settings/InputSystem_Actions.inputactions').read_text())
        maps = {m['name']: {a['name'] for a in m['actions']} for m in actions['maps']}
        self.assertTrue({'Attack', 'Interact', 'Move'} <= maps['Player'])
        self.assertTrue({'Navigate', 'Submit', 'Cancel', 'Click', 'Point'} <= maps['UI'])

    def test_view_fits_backdrop(self):
        for percent in (100, 110, 121, 150):
            for aspect in (4/3, 16/9, 21/9):
                height = 180 * percent / 100 * max(1, (16/9)/aspect)
                for scale in (.50, .75, 1.0):
                    self.assertLessEqual(height, 768 * scale)
                    self.assertLessEqual(height*aspect, 1344 * scale)

    def test_walkable_routes(self):
        """플레이어 반경을 고려한 1/8칸 격자로 생성 위치와 각 표지의 연결을 검사한다."""
        layout = (GAME/'Settings/VillageSettings.asset').read_text()
        positions = re.findall(r'\{x: ([-.\d]+), y: ([-.\d]+)\}', layout)
        self.assertEqual(len(positions), 5)
        code = (GAME/'Runtime/Unity/MovementYard.cs').read_text()
        # 마을 바깥 네 벽과 북쪽 성벽의 양쪽 날개. 성문 중앙 통로는 비워 둔다.
        boxes = [(-384, -250, 384, -226), (-384, -240, 8, -207), (56, -240, 384, -207)]
        movement = re.findall(r'Block\("[^"]+", (\d+), (\d+), (\d+), (\d+)\)', code)
        self.assertEqual(len(movement), 7)
        for x, y, w, h in (tuple(map(int, row)) for row in movement[4:]):
            boxes.append((x-160, y-90, x+w-160, y+h-90))
        for (px, py), half in zip(positions, (24,24,0,0,24)):
            if half:
                a, b = 16*float(px), -16*float(py)-10
                boxes.append((a-half,b-20,a+half,b))

        self.assertEqual(tuple(map(float, positions[3])), (2, 12.4))
        self.assertGreaterEqual(float(positions[2][0]), 15.5)

        def free(x, y):
            return all(max(left-x, 0, x-right)**2 + max(top-y, 0, y-bottom)**2 > (16*.32)**2
                       for left, top, right, bottom in boxes)

        seen = {(0, 0)}
        stack = list(seen)
        while stack:
            x, y = stack.pop()
            for point in ((x-2,y),(x+2,y),(x,y-2),(x,y+2)):
                if point not in seen and -378 <= point[0] <= 298 and -234 <= point[1] <= 234 and free(*point):
                    seen.add(point)
                    stack.append(point)
        for x, y in positions:
            target = (16*float(x), -16*float(y))
            self.assertTrue(free(*target))
            self.assertTrue(any((a-target[0])**2 + (b-target[1])**2 <= 4 for a,b in seen))
