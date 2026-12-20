"""AB-002. Unity를 열기 전에 핵심 어셈블리 경계와 테스트 분류를 검사한다."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Assets" / "_Game"


class AssemblyTests(unittest.TestCase):
    def test_runtime_dependencies(self):
        # 순수 계층에서 Unity나 테스트 어셈블리로 역참조하는 변경을 잡는다.
        for layer, refs in {
            "Domain": [],
            "Application": ["Ashbound.Domain"],
            "Unity": ["Ashbound.Domain", "Ashbound.Application", "Unity.InputSystem"],
        }.items():
            with self.subTest(layer=layer):
                name = "Ashbound." + layer
                path = ROOT / "Runtime" / layer / (name + ".asmdef")
                data = json.loads(path.read_text(encoding="utf-8-sig"))
                self.assertEqual(data["name"], name)
                self.assertCountEqual(data["references"], refs)
                self.assertEqual(data["noEngineReferences"], layer != "Unity")

    def test_test_assembly_platforms(self):
        for mode in ("EditMode", "PlayMode"):
            with self.subTest(mode=mode):
                name = "Ashbound.Tests." + mode
                path = ROOT / "Tests" / mode / (name + ".asmdef")
                data = json.loads(path.read_text(encoding="utf-8-sig"))
                self.assertEqual(data["name"], name)
                self.assertIn("TestAssemblies", data["optionalUnityReferences"])
                self.assertEqual(data["includePlatforms"], ["Editor"] if mode == "EditMode" else [])
                self.assertIn("Ashbound.Application", data["references"])
                self.assertEqual("Ashbound.Unity" in data["references"], mode == "PlayMode")

    def test_unity_application_is_qualified(self):
        # AB-001. Ashbound.Application이 같은 이름의 Unity 타입을 가리는 CS0234 회귀 방지.
        for folder in (ROOT, ROOT.parent / "Editor"):
            for path in folder.rglob("*.cs"):
                with self.subTest(source=path.name):
                    self.assertNotRegex(path.read_text(encoding="utf-8-sig"),
                                        r"(?<![\w.])Application\s*\.\s*(unityVersion|persistentDataPath)\b")
