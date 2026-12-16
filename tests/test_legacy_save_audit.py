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
            original = b'{"version":1,"buildings":[{"private":"do not print"}]}'
            buildings.write_bytes(original)
            (directory / "buildings-Island 39.json.bak").write_bytes(b'{"version":1,"buildings":[]}')
            profile = directory / "sandbox-player-42-Island 39-v1.json"
            profile_contents = b'{"version":1,"stations":[{"inventory":"private"}],"inventory":[1]}'
            profile.write_bytes(profile_contents)

            result = self.run_audit(directory)
            self.assertEqual(result.returncode, 0, result.stderr)
            report = json.loads(result.stdout)
            building = report["world_snapshots"][0]
            self.assertEqual(building["snapshot"]["sha256"], hashlib.sha256(original).hexdigest())
            self.assertTrue(building["backup"]["present"])
            self.assertEqual(building["snapshot"]["top_level_counts"]["buildings"], 1)
            self.assertEqual(report["profile_candidates"][0]["snapshot"]["top_level_counts"]["stations"], 1)
            self.assertTrue(report["profile_candidates"][0]["backup"]["present"] is False)
            self.assertNotIn("do not print", result.stdout)
            self.assertNotIn('"inventory": [1]', result.stdout)
            self.assertNotIn('"private"', result.stdout)
            self.assertEqual(buildings.read_bytes(), original)
            self.assertEqual(profile.read_bytes(), profile_contents)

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
