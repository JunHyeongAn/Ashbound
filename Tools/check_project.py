"""AB-001. 저장소 루트와 무관하게 Unity 초기 설정을 읽기 전용으로 검사한다."""
import json
import re
import sys
from pathlib import Path


def check(root):
    """파일 누락과 파싱 오류를 항목별로 모아 한 번에 수정할 수 있게 한다."""
    errors = []

    def read(path):
        return (root / path).read_text(encoding="utf-8-sig")

    def guid(path):
        match = re.search(r"^guid: ([0-9a-f]{32})$", read(path + ".meta"), re.M)
        if not match:
            raise ValueError(path + ".meta GUID 오류")
        return match.group(1)

    def verify(label, predicate):
        try:
            if not predicate():
                errors.append(label)
        except (OSError, ValueError, KeyError, TypeError, AttributeError) as exc:
            errors.append(f"{label} ({exc})")

    def package_matches(name, version):
        requested = json.loads(read("Packages/manifest.json"))["dependencies"]
        locked = json.loads(read("Packages/packages-lock.json"))["dependencies"]
        return requested[name] == locked[name]["version"] == version

    def scene_enabled():
        # 다른 씬의 enabled 플래그나 GUID를 잘못 읽지 않도록 한 항목으로 검사한다.
        path = "Assets/Scenes/SampleScene.unity"
        build = read("ProjectSettings/EditorBuildSettings.asset")
        record = rf"^  - enabled: 1\n    path: {re.escape(path)}\n    guid: {guid(path)}$"
        return read(path).startswith("%YAML") and re.search(record, build, re.M)

    def input_connected():
        path = "Assets/Settings/InputSystem_Actions.inputactions"
        maps = {m["name"]: m["actions"] for m in json.loads(read(path))["maps"]}
        player = {a["name"]: a for a in maps["Player"]}
        build = read("ProjectSettings/EditorBuildSettings.asset")
        return (maps["UI"] and "Move" in player
                and player["Interact"]["interactions"] == "Hold"
                and re.search(r"^    com\.unity\.input\.settings\.actions: .*guid: "
                              + guid(path) + ",", build, re.M)
                and re.search(r"^  activeInputHandler: 1$", read(
                    "ProjectSettings/ProjectSettings.asset"), re.M))

    verify("Unity 6000.3.24f1", lambda: re.search(
        r"^m_EditorVersion: 6000\.3\.24f1$", read("ProjectSettings/ProjectVersion.txt"), re.M))
    for name, version in (("inputsystem", "1.20.0"), ("render-pipelines.universal", "17.3.0"),
                          ("test-framework", "1.6.0")):
        verify(f"{name} {version}", lambda: package_matches("com.unity." + name, version))
    verify("SampleScene 파일 및 빌드 등록", scene_enabled)
    verify("Input System 연결 및 Player/Move, Interact(Hold), UI", input_connected)
    return errors


if __name__ == "__main__":
    failures = check(Path(__file__).resolve().parents[1])
    for failure in failures:
        print("[실패]", failure)
    if not failures:
        print("[통과] AB-001 설정 6개 확인 · Unity 실행은 별도 확인 필요")
    sys.exit(int(bool(failures)))
