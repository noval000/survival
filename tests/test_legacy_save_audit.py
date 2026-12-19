import hashlib
import json
import subprocess
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "mac-island39-server" / "audit-legacy-saves.py"


class LegacySaveAuditTests(unittest.TestCase):
    def run_audit(self, directory):
        return subprocess.run(
            ["python3", str(SCRIPT), str(directory)],
            text=True,
            capture_output=True,
            check=False,
        )

    def test_reports_snapshot_hash_schema_backup_and_profile_metadata_only(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-") as temp_dir:
            directory = Path(temp_dir)
            buildings = directory / "buildings-Island 39.json"
            original = (b'{"version":2,"pieces":[{"kind":0,"rotation":0,"tier":1,"health":250,'
                        b'"decayFraction":0,"position":{"x":0,"y":0,"z":0},"private":"do not print"}]}')
            buildings.write_bytes(original)
            (directory / "buildings-Island 39.json.bak").write_bytes(b'{"version":2,"pieces":[]}')
            profile = directory / "sandbox-player-42-Island 39-v1.json"
            profile_contents = b'{"version":1,"stations":[{"kind":8,"position":{"x":1,"y":0,"z":2},"yaw":0,"inventory":"private"}],"inventory":[1]}'
            profile.write_bytes(profile_contents)

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            building = report["world_snapshots"][0]
            self.assertEqual(building["snapshot"]["sha256"], hashlib.sha256(original).hexdigest())
            self.assertTrue(building["snapshot"]["schema_validation"]["valid"])
            self.assertTrue(building["backup"]["present"])
            self.assertEqual(building["snapshot"]["schema_validation"]["counts"]["pieces"], 1)
            self.assertEqual(report["profile_candidates"][0]["snapshot"]["top_level_counts"]["stations"], 1)
            self.assertTrue(report["profile_candidates"][0]["backup"]["present"] is False)
            self.assertNotIn("do not print", result.stdout)
            self.assertNotIn('"inventory": [1]', result.stdout)
            self.assertNotIn('"private"', result.stdout)
            self.assertEqual(buildings.read_bytes(), original)
            self.assertEqual(profile.read_bytes(), profile_contents)

    def test_validates_world_and_profile_shapes_without_exposing_save_values(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-schema-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "buildings-Island 39.json").write_text(
                '{"version":2,"pieces":[]}', encoding="utf-8")
            (directory / "resources-Island 39.json").write_text(
                '{"scene":"Island 39","nodes":[{"id":"resource-secret","remaining":0,"respawnAt":42}]}',
                encoding="utf-8")
            (directory / "drops-Island 39.json").write_text(
                '{"scene":"Island 39","drops":[{"id":"0000000000000000000000000000000A","kind":1,"count":2,'
                '"durability":0,"expiresAt":2000000000,"position":{"x":1,"y":2,"z":3},'
                '"rotation":{"x":0,"y":0,"z":0,"w":1}}]}', encoding="utf-8")
            (directory / "player-42-Island 39-v1.json").write_text(
                '{"version":1,"profileRevision":7,"kinds":' + json.dumps([0] * 30) +
                ',"counts":' + json.dumps([0] * 30) + ',"durability":' + json.dumps([0] * 30) +
                ',"stations":[{"kind":8,"position":{"x":1,"y":0,"z":2},"yaw":0,"private":"station-secret"}]}', encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            schemas = [entry["snapshot"]["schema_validation"] for entry in report["world_snapshots"]]
            self.assertTrue(all(schema["valid"] for schema in schemas))
            profile = report["profile_candidates"][0]["snapshot"]["schema_validation"]
            self.assertTrue(profile["valid"])
            self.assertEqual(profile["profileRevision"], 7)
            self.assertEqual(profile["counts"], {"inventory_slots": 30, "stations": 1})
            self.assertNotIn("resource-secret", result.stdout)
            self.assertNotIn("0000000000000000000000000000000A", result.stdout)
            self.assertNotIn("station-secret", result.stdout)

    def test_bounds_reads_of_oversized_snapshot_and_profile_files(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-size-limit-") as temp_dir:
            directory = Path(temp_dir)
            oversized_world = directory / "buildings-Island 39.json"
            oversized_profile = directory / "player-oversized.json"
            oversized_world.write_bytes(b"{" + b" " * 120_000)
            oversized_profile.write_bytes(b"{" + b" " * (8 * 1024 * 1024))

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            world = report["world_snapshots"][0]["snapshot"]
            profile = report["profile_candidates"][0]["snapshot"]
            self.assertEqual(world["bytes"], 120_001)
            self.assertEqual(profile["bytes"], 8 * 1024 * 1024 + 1)
            self.assertIn("exceeds audit limit", world["error"])
            self.assertIn("exceeds audit limit", profile["error"])
            self.assertNotIn("sha256", world)
            self.assertNotIn("sha256", profile)
            self.assertNotIn("json", world)
            self.assertNotIn("json", profile)
            self.assertEqual(oversized_world.stat().st_size, 120_001)
            self.assertEqual(oversized_profile.stat().st_size, 8 * 1024 * 1024 + 1)

    def test_accepts_both_building_versions_supported_by_unity_loader(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-building-versions-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "buildings-Island 39.json").write_text(
                '{"version":1,"pieces":[]}', encoding="utf-8")
            (directory / "buildings-Island 39.json.bak").write_text(
                '{"version":2,"pieces":[]}', encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            snapshot = report["world_snapshots"][0]["snapshot"]["schema_validation"]
            backup = report["world_snapshots"][0]["backup"]["schema_validation"]
            self.assertTrue(snapshot["valid"])
            self.assertTrue(backup["valid"])

    def test_rejects_building_versions_not_supported_by_unity_loader(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-building-version-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "buildings-Island 39.json").write_text(
                '{"version":3,"pieces":[]}', encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            schema = report["world_snapshots"][0]["snapshot"]["schema_validation"]
            self.assertFalse(schema["valid"])
            self.assertIn("version must be integer 1 or 2", schema["errors"])

    def test_building_audit_rejects_unrestorable_and_duplicate_placements(self):
        invalid_piece = {
            "kind": 0, "rotation": 0, "tier": 1, "health": 250, "decayFraction": 0,
            "position": {"x": 1, "y": 0, "z": 2},
        }
        cases = (
            ([{"kind": 99, "rotation": 0, "position": {"x": 0, "y": 0, "z": 0}}],
             "building parameters are invalid"),
            ([{**invalid_piece, "position": {"x": 1, "y": 0}}], "building position is invalid"),
            ([invalid_piece, dict(invalid_piece)], "building keys must be unique"),
            ([{**invalid_piece, "open": True}], "building parameters are invalid"),
        )
        for pieces, expected_error in cases:
            with self.subTest(error=expected_error), tempfile.TemporaryDirectory(
                    prefix="island39-audit-invalid-building-") as temp_dir:
                directory = Path(temp_dir)
                (directory / "buildings-Island 39.json").write_text(
                    json.dumps({"version": 2, "pieces": pieces}), encoding="utf-8")

                result = self.run_audit(directory)
                self.assertEqual(result.returncode, 0, result.stderr)
                schema = json.loads(result.stdout)["world_snapshots"][0]["snapshot"]["schema_validation"]
                self.assertFalse(schema["valid"])
                self.assertIn(expected_error, schema["errors"])

    def test_marks_unrestorable_profile_stations_invalid_without_printing_values(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-stations-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "player-42-Island 39-v1.json").write_text(
                '{"version":1,"profileRevision":7,"kinds":[],"counts":[],"durability":[],'
                '"stations":[{"kind":2,"position":{"x":1,"y":0,"z":0},"yaw":0,'
                '"private":"do-not-print"}]}', encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            profile = json.loads(result.stdout)["profile_candidates"][0]["snapshot"]["schema_validation"]
            self.assertFalse(profile["valid"])
            self.assertIn("station type or transform is invalid", profile["errors"])
            self.assertNotIn("do-not-print", result.stdout)

    def test_rejects_boolean_and_float_building_versions(self):
        for encoded_version in ("true", "false", "1.0", "2.0"):
            with self.subTest(version=encoded_version), tempfile.TemporaryDirectory(
                    prefix="island39-audit-building-type-") as temp_dir:
                directory = Path(temp_dir)
                (directory / "buildings-Island 39.json").write_text(
                    '{"version":' + encoded_version + ',"pieces":[]}', encoding="utf-8")

                result = self.run_audit(directory)
                self.assertEqual(result.returncode, 0, result.stderr)
                schema = json.loads(result.stdout)["world_snapshots"][0]["snapshot"]["schema_validation"]
                self.assertFalse(schema["valid"])
                self.assertIn("version must be integer 1 or 2", schema["errors"])

    def test_marks_wrong_scene_and_incomplete_schema_as_invalid(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-invalid-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "resources-Island 39.json").write_text(
                '{"scene":"Other Island","nodes":[]}', encoding="utf-8")
            (directory / "drops-Island 39.json").write_text(
                '{"scene":"Island 39","drops":[{"id":"private"}]}', encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            resources = report["world_snapshots"][1]["snapshot"]["schema_validation"]
            drops = report["world_snapshots"][2]["snapshot"]["schema_validation"]
            self.assertFalse(resources["valid"])
            self.assertIn("scene must be Island 39", resources["errors"])
            self.assertFalse(drops["valid"])
            self.assertIn("drop record is incomplete", drops["errors"])
            self.assertNotIn('"id":"private"', result.stdout)

    def test_rejects_duplicate_resource_and_drop_ids_without_emitting_ids(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-duplicate-ids-") as temp_dir:
            directory = Path(temp_dir)
            (directory / "resources-Island 39.json").write_text(
                '{"scene":"Island 39","nodes":['
                '{"id":"private-resource-id","remaining":1,"respawnAt":0},'
                '{"id":"private-resource-id","remaining":2,"respawnAt":0}]}', encoding="utf-8")
            duplicate_drop = (
                '{"id":"0000000000000000000000000000000A","kind":1,"count":1,"durability":0,'
                '"expiresAt":2000000000,"position":{"x":0,"y":0,"z":0},'
                '"rotation":{"x":0,"y":0,"z":0,"w":1}}'
            )
            (directory / "drops-Island 39.json").write_text(
                '{"scene":"Island 39","drops":[' + duplicate_drop + ',' +
                duplicate_drop.replace("0000000000000000000000000000000A", "0000000000000000000000000000000a") + ']}',
                encoding="utf-8")

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            resources = report["world_snapshots"][1]["snapshot"]["schema_validation"]
            drops = report["world_snapshots"][2]["snapshot"]["schema_validation"]
            self.assertFalse(resources["valid"])
            self.assertIn("node ids must be unique", resources["errors"])
            self.assertFalse(drops["valid"])
            self.assertIn("drop ids must be present and unique", drops["errors"])
            self.assertNotIn("private-resource-id", result.stdout)
            self.assertNotIn("0000000000000000000000000000000A", result.stdout)

    def test_rejects_blank_resource_ids_without_emitting_values(self):
        for identity in ("", " ", "\t", "\u2003"):
            with self.subTest(identity=repr(identity)), tempfile.TemporaryDirectory(
                    prefix="island39-audit-blank-resource-id-") as temp_dir:
                directory = Path(temp_dir)
                (directory / "resources-Island 39.json").write_text(json.dumps({
                    "scene": "Island 39", "nodes": [{
                        "id": identity, "remaining": 1, "respawnAt": 0,
                    }],
                }), encoding="utf-8")
                result = self.run_audit(directory)
                self.assertEqual(result.returncode, 0, result.stderr)
                schema = json.loads(result.stdout)["world_snapshots"][1]["snapshot"]["schema_validation"]
                self.assertFalse(schema["valid"])
                self.assertIn("node id is missing", schema["errors"])

    def test_marks_resource_counters_rejected_by_unity_network_restore_invalid(self):
        invalid_nodes = (
            '{"id":"resource-private","remaining":1}',
            '{"id":"resource-private","remaining":true,"respawnAt":0}',
            '{"id":"resource-private","remaining":2147483648,"respawnAt":0}',
            '{"id":"resource-private","remaining":1,"respawnAt":42}',
            '{"id":"resource-private","remaining":0,"respawnAt":0}',
            '{"id":"resource-private","remaining":0,"respawnAt":9223372036854775808}',
        )
        for node in invalid_nodes:
            with self.subTest(node=node), tempfile.TemporaryDirectory(prefix="island39-audit-invalid-resource-") as temp_dir:
                directory = Path(temp_dir)
                (directory / "resources-Island 39.json").write_text(
                    '{"scene":"Island 39","nodes":[' + node + ']}', encoding="utf-8")
                result = self.run_audit(directory)
                self.assertEqual(result.returncode, 0, result.stderr)
                resources = json.loads(result.stdout)["world_snapshots"][1]["snapshot"]["schema_validation"]
                self.assertFalse(resources["valid"])
                self.assertIn("node counters are invalid", resources["errors"])
                self.assertNotIn("resource-private", result.stdout)

    def test_marks_drops_unity_would_skip_as_invalid(self):
        invalid_records = (
            {"id": "invalid-id", "kind": 1, "count": 1, "durability": 0, "expiresAt": 1,
             "position": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}},
            {"id": "0000000000000000000000000000000A", "kind": 22, "count": 1, "durability": 0,
             "expiresAt": 1, "position": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}},
            {"id": "0000000000000000000000000000000A", "kind": 1, "count": 1001, "durability": 0,
             "expiresAt": 1, "position": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}},
        )
        for record in invalid_records:
            with self.subTest(record=record), tempfile.TemporaryDirectory(prefix="island39-audit-invalid-drop-") as temp_dir:
                directory = Path(temp_dir)
                (directory / "drops-Island 39.json").write_text(
                    json.dumps({"scene": "Island 39", "drops": [record]}), encoding="utf-8")
                result = self.run_audit(directory)
                self.assertEqual(result.returncode, 0, result.stderr)
                drops = json.loads(result.stdout)["world_snapshots"][2]["snapshot"]["schema_validation"]
                self.assertFalse(drops["valid"])

    def test_malformed_drop_transforms_are_reported_without_crashing_audit(self):
        invalid_transforms = (
            (None, {"x": 0, "y": 0, "z": 0, "w": 1}),
            ([], {"x": 0, "y": 0, "z": 0, "w": 1}),
            ({"x": 0, "y": 0, "z": 0}, None),
        )
        for position, rotation in invalid_transforms:
            with self.subTest(position=position, rotation=rotation), tempfile.TemporaryDirectory(
                    prefix="island39-audit-invalid-transform-") as temp_dir:
                directory = Path(temp_dir)
                record = {"id": "0000000000000000000000000000000A", "kind": 1,
                          "count": 1, "durability": 0, "expiresAt": 2000000000,
                          "position": position, "rotation": rotation}
                (directory / "drops-Island 39.json").write_text(
                    json.dumps({"scene": "Island 39", "drops": [record]}), encoding="utf-8")

                result = self.run_audit(directory)

                self.assertEqual(result.returncode, 0, result.stderr)
                schema = json.loads(result.stdout)["world_snapshots"][2]["snapshot"]["schema_validation"]
                self.assertFalse(schema["valid"])
                self.assertIn("drop transform is invalid", schema["errors"])
                self.assertNotIn(record["id"], result.stdout)

    def test_invalid_drop_quaternions_are_reported_without_printing_save_values(self):
        invalid_rotations = (
            {},
            {"x": 0, "y": 0, "z": 0},
            {"x": 0, "y": 0, "z": 0, "w": 0},
            {"x": False, "y": 0, "z": 0, "w": 1},
            {"x": 1e100, "y": 0, "z": 0, "w": 1},
            {"x": 10 ** 1000, "y": 0, "z": 0, "w": 1},
        )
        for rotation in invalid_rotations:
            with self.subTest(rotation=rotation), tempfile.TemporaryDirectory(
                    prefix="island39-audit-invalid-rotation-") as temp_dir:
                directory = Path(temp_dir)
                record = {"id": "0000000000000000000000000000000A", "kind": 1,
                          "count": 1, "durability": 0, "expiresAt": 2000000000,
                          "position": {"x": 0, "y": 0, "z": 0}, "rotation": rotation}
                (directory / "drops-Island 39.json").write_text(
                    json.dumps({"scene": "Island 39", "drops": [record]}), encoding="utf-8")

                result = self.run_audit(directory)

                self.assertEqual(result.returncode, 0, result.stderr)
                schema = json.loads(result.stdout)["world_snapshots"][2]["snapshot"]["schema_validation"]
                self.assertFalse(schema["valid"])
                self.assertIn("drop transform is invalid", schema["errors"])
                self.assertNotIn(record["id"], result.stdout)

    def test_marks_invalid_json_and_does_not_follow_symlink(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-") as temp_dir:
            directory = Path(temp_dir) / "saves"
            directory.mkdir()
            (directory / "resources-Island 39.json").write_text("{broken", encoding="utf-8")
            target = Path(temp_dir) / "outside.json"
            target.write_text('{"secret":"outside"}', encoding="utf-8")
            (directory / "drops-Island 39.json").symlink_to(target)

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            self.assertEqual(report["world_snapshots"][1]["snapshot"]["json"], "invalid")
            self.assertEqual(report["world_snapshots"][2]["snapshot"]["type"], "symlink")
            self.assertNotIn("outside", result.stdout)

    def test_missing_directory_fails_without_emitting_a_report(self):
        with tempfile.TemporaryDirectory(prefix="island39-audit-") as temp_dir:
            result = self.run_audit(Path(temp_dir) / "missing")
            self.assertEqual(result.returncode, 2)
            self.assertEqual(result.stdout, "")
            self.assertIn("does not exist", result.stderr)


if __name__ == "__main__":
    unittest.main()
