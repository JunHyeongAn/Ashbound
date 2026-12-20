"""AB-003. Unity 실행 전 빌드 목록과 씬의 직렬화 참조를 대조한다."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCENE = "Assets/_Game/Scenes/Village.unity"


def guid(asset):
    """에셋 이동 후에도 실제 meta 파일에 기록된 식별자를 기준으로 검사한다."""
    meta = (ROOT / (asset + ".meta")).read_text(encoding="utf-8-sig")
    return re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M)[1]


class VillageTests(unittest.TestCase):
    def test_build_entry(self):
        build = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
        self.assertEqual(build.count("path: " + SCENE), 1)
        self.assertIn(f"- enabled: 1\n    path: {SCENE}\n    guid: {guid(SCENE)}", build)

    def test_session_components_share_one_active_object(self):
        text = (ROOT / SCENE).read_text()
        objects = dict(re.findall(r"^--- !u!\d+ &(\d+)\n(.*?)(?=^--- |\Z)", text, re.M | re.S))
        owners = set()
        for script in ("SessionHost", "VillageBootstrap"):
            key = guid(f"Assets/_Game/Runtime/Unity/{script}.cs")
            matches = [(i, body) for i, body in objects.items() if "guid: " + key in body]
            self.assertEqual(len(matches), 1, script)
            component, body = matches[0]
            self.assertIn("m_Enabled: 1", body)
            owner = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)[1]
            self.assertIn("m_IsActive: 1", objects[owner])
            self.assertIn("component: {fileID: " + component + "}", objects[owner])
            owners.add(owner)
        self.assertEqual(len(owners), 1)
