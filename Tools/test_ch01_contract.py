"""AB-045. CH01 공용 식별자 및 기존 프로젝트와의 연결 계약 검사."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class Ch01ContractTests(unittest.TestCase):
    def setUp(self):
        self.contract = json.loads((ROOT / "Tools/ch01_contract.json").read_text(encoding="utf-8"))

    def test_regions_and_legacy_alias(self):
        regions = self.contract["regions"]
        ids = [r["id"] for r in regions]
        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(len([r for r in regions if not r["legacy"]]), 8)
        self.assertEqual(self.contract["legacyArea"], {"village": "dock_village", "forest": "forest"})
        self.assertTrue(all(re.fullmatch(r"[a-z][a-z0-9_]*", name) for name in ids))

    def test_connections_and_entrances(self):
        regions = {r["id"] for r in self.contract["regions"]}
        links = self.contract["connections"]
        self.assertEqual(len({c["id"] for c in links}), len(links))
        entrances = []
        for link in links:
            self.assertIn(link["from"]["region"], regions)
            self.assertIn(link["to"]["region"], regions)
            self.assertNotEqual(link["from"]["region"], link["to"]["region"])
            self.assertIs(type(link["minutes"]), int)
            self.assertTrue(0 <= link["minutes"] <= 180)
            self.assertTrue(link["bidirectional"])
            self.assertIn(link["condition"], {"always", "ford", "discovered", "opened", "legacy_gate", "boat"})
            entrances.extend([link["from"]["entrance"], link["to"]["entrance"]])
        self.assertEqual(len(entrances), len(set(entrances)))

    def test_free_overland_routes_and_shortcut(self):
        links = self.contract["connections"]
        reached = {"dock_village"}
        for _ in links:
            for c in links:
                if c["condition"] != "always":
                    continue
                a, b = c["from"]["region"], c["to"]["region"]
                if a in reached or b in reached:
                    reached.update((a, b))
        self.assertTrue({"crossroads", "river_ford", "mountain_path", "pass_inn", "lower_market", "blackriver_inn"} <= reached)
        self.assertNotIn("old_aqueduct", reached)
        self.assertNotIn("forest", reached)
        by_id = {c["id"]: c for c in links}
        self.assertEqual(by_id["ford_aqueduct"]["condition"], "discovered")
        self.assertEqual(by_id["aqueduct_shortcut"]["condition"], "opened")
        self.assertEqual(by_id["village_forest"]["condition"], "legacy_gate")

    def test_existing_time_and_input_contract(self):
        time = self.contract["time"]
        self.assertEqual(time["startMinute"], 480)
        self.assertEqual(time["minutesPerDay"], 1440)
        self.assertEqual(time["scheduleOrder"], "ordinal_effect_id")
        runtime = ROOT / "Assets/_Game/Runtime"
        self.assertIn("8 * 60", (runtime / "Domain/WorldTime.cs").read_text(encoding="utf-8-sig"))
        self.assertIn("StringComparer.Ordinal", (runtime / "Domain/WorldClock.cs").read_text(encoding="utf-8-sig"))
        actions = json.loads((ROOT / "Assets/Settings/InputSystem_Actions.inputactions").read_text(encoding="utf-8-sig"))
        player = next(m for m in actions["maps"] if m["name"] == "Player")
        names = {a["name"] for a in player["actions"]}
        self.assertTrue(set(self.contract["input"]["existingActions"]) <= names)
        for conflicts in self.contract["input"]["legacyConflicts"].values():
            self.assertTrue(set(conflicts) <= names)

    def test_event_and_save_compatibility_anchor(self):
        ids = self.contract["ids"]
        self.assertEqual(len(set(ids.values())), len(ids))
        source = (ROOT / "Assets/_Game/Runtime/Application/SaveData.cs").read_text(encoding="utf-8-sig")
        self.assertIn('"event.grain"', source)
        self.assertIn('"village"', source)
        self.assertIn('"forest"', source)
        self.assertEqual(ids["legacyEvent"], "event.grain")
        self.assertEqual(ids["shortcut"], next(c["id"] for c in self.contract["connections"] if c["condition"] == "opened"))

    def test_runtime_graph_matches_contract(self):
        source = (ROOT / "Assets/_Game/Runtime/Domain/RegionGraph.cs").read_text(encoding="utf-8-sig")
        regions = re.findall(r'new RegionDefinition\("([^"]+)", (true|false)\)', source)
        self.assertEqual(regions, [(r["id"], str(r["legacy"]).lower()) for r in self.contract["regions"]])
        pattern = r'new RegionConnection\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)", (\d+), RegionCondition\.(\w+)\)'
        actual = re.findall(pattern, source)
        expected = []
        for c in self.contract["connections"]:
            expected.append((c["id"], c["from"]["region"], c["from"]["entrance"],
                             c["to"]["region"], c["to"]["entrance"], str(c["minutes"]),
                             "".join(word.title() for word in c["condition"].split("_"))))
        self.assertEqual(actual, expected)
