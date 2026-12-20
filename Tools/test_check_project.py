"""실제 파일을 변경하지 않고 임시 복사본에서 설정 손상을 재현한다."""
import shutil
import tempfile
import unittest
from pathlib import Path

from check_project import check


class BaselineTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        repo = Path(__file__).resolve().parents[1]
        for pattern in ("Packages/*.json", "ProjectSettings/Project*.txt",
                        "ProjectSettings/ProjectSettings.asset", "ProjectSettings/EditorBuildSettings.asset",
                        "Assets/Scenes/SampleScene.unity*", "Assets/Settings/*.inputactions*"):
            for source in repo.glob(pattern):
                target = self.root / source.relative_to(repo)
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(source, target)

    def test_current_baseline(self):
        self.assertEqual(check(self.root), [])

    def test_disabled_scene(self):
        build = self.root / "ProjectSettings/EditorBuildSettings.asset"
        build.write_text(build.read_text().replace("enabled: 1", "enabled: 0"))
        self.assertEqual(check(self.root), ["SampleScene 파일 및 빌드 등록"])

    def test_bad_input_and_missing_scene(self):
        (self.root / "Assets/Settings/InputSystem_Actions.inputactions").write_text("{")
        (self.root / "Assets/Scenes/SampleScene.unity.meta").unlink()
        self.assertEqual(len(check(self.root)), 2)

    def test_lock_mismatch(self):
        lock = self.root / "Packages/packages-lock.json"
        lock.write_text(lock.read_text().replace('"1.20.0"', '"0.0.0"'))
        self.assertEqual(check(self.root), ["inputsystem 1.20.0"])
