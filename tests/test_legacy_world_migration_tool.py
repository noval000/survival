"""Dependency-free checks for the guarded Island 39 legacy migration tool."""

import importlib.util
import io
import json
import tempfile
import unittest
from pathlib import Path
from urllib.error import HTTPError
from unittest import mock


TOOL = Path(__file__).parents[1] / "tools/mac-island39-server/migrate-legacy-world.py"
SPEC = importlib.util.spec_from_file_location("legacy_world_migration", TOOL)
MIGRATION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MIGRATION)


def fixture_files(directory):
    (directory / "buildings-Island 39.json").write_text(
        json.dumps({"version": 2, "pieces": [{"kind": 0, "rotation": 0, "tier": 1,
            "health": 250, "decayFraction": 0, "position": {"x": 1, "y": 0, "z": 1},
            "open": False}]}), encoding="utf-8")
    (directory / "resources-Island 39.json").write_text(
        json.dumps({"scene": "Island 39", "nodes": []}), encoding="utf-8")
    (directory / "drops-Island 39.json").write_text(json.dumps({
        "scene": "Island 39", "drops": [{"id": "00000000000000000000000000000001", "kind": 1, "count": 2,
        "durability": 0, "expiresAt": 2000000000, "position": {"x": 1, "y": 0, "z": 1}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}}]}), encoding="utf-8")
    (directory / "player-confirmed.json").write_text(json.dumps({
        "scene": "Island 39", "profileRevision": 8,
        "stations": [{"kind": 4, "position": {"x": 1, "y": 0, "z": 2}, "yaw": 0}]}), encoding="utf-8")


class MigrationToolTests(unittest.TestCase):
    def test_prepare_syncs_backup_directory_entries_before_reporting_success(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            backup = root / "verified-copy"
            with mock.patch.object(MIGRATION, "_fsync_directory",
                                   wraps=MIGRATION._fsync_directory) as sync_directory:
                MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)

            self.assertEqual(sync_directory.call_args_list, [
                mock.call(root),
                mock.call(backup),
                mock.call(root),
            ])

    def test_prepare_fails_closed_when_backup_directory_cannot_be_synced(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            backup = root / "verified-copy"
            with mock.patch.object(MIGRATION.os, "fsync", side_effect=OSError("sync failed")):
                with self.assertRaisesRegex(MIGRATION.MigrationError, "закрепить резервную копию"):
                    MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)

            self.assertTrue(backup.is_dir())
            self.assertFalse((backup / "manifest.json").exists())

    def test_prepare_validates_stations_and_verifies_separate_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            backup = root / "verified-copy"
            snapshots, manifest = MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)
            self.assertEqual(set(snapshots), {"buildings", "resources", "drops", "stations"})
            self.assertEqual(len(snapshots["stations"]["stations"]), 1)
            self.assertTrue(snapshots["stations"]["boxPut1"])
            self.assertTrue(snapshots["stations"]["claimTransfer1"])
            self.assertEqual(len(manifest["files"]), 4)
            self.assertTrue((backup / "manifest.json").is_file())
            for entry in manifest["files"]:
                self.assertEqual(MIGRATION.hashlib.sha256((backup / entry["name"]).read_bytes()).hexdigest(),
                                 entry["sha256"])
            self.assertEqual((saves / "drops-Island 39.json").read_bytes(),
                             json.dumps({"scene": "Island 39", "drops": [{"id": "00000000000000000000000000000001", "kind": 1,
                             "count": 2, "durability": 0, "expiresAt": 2000000000, "position": {"x": 1, "y": 0, "z": 1}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}}]}).encode())

    def test_apply_preflight_rejects_source_changes_since_verified_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            _, manifest = MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "verified-copy")
            (saves / "drops-Island 39.json").write_text(json.dumps({
                "scene": "Island 39", "drops": [{"id": "00000000000000000000000000000002", "kind": 1,
                "count": 1, "durability": 0, "expiresAt": 2000000000, "position": {"x": 0, "y": 0, "z": 0},
                "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}}]}), encoding="utf-8")

            with self.assertRaisesRegex(MIGRATION.MigrationError, "изменился после резервного копирования"):
                MIGRATION.verify_sources_unchanged(saves, manifest)

    def test_apply_preflight_rejects_recovery_file_appearing_after_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            _, manifest = MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "verified-copy")
            (saves / "drops-Island 39.json.bak").write_bytes(b"new recovery state")

            with self.assertRaisesRegex(MIGRATION.MigrationError, "файл появился после проверки"):
                MIGRATION.verify_sources_unchanged(saves, manifest)

    def test_prepare_copies_and_reverifies_present_recovery_companions(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            sidecars = {
                "buildings-Island 39.json.bak": b"older-buildings-snapshot",
                "drops-Island 39.json.bak": b"older-drops-snapshot",
                "player-confirmed.json.bak": b"older-station-profile",
            }
            for name, content in sidecars.items():
                (saves / name).write_bytes(content)
            backup = root / "verified-copy"

            _, manifest = MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)

            self.assertEqual(
                {item["name"] for item in manifest["recovery_files"] if item["present"]},
                set(sidecars),
            )
            for name, content in sidecars.items():
                self.assertEqual((backup / name).read_bytes(), content)
            self.assertEqual((backup / "manifest.json").stat().st_mode & 0o777, 0o600)

            (saves / "drops-Island 39.json.bak").write_bytes(b"changed-after-backup")
            with self.assertRaisesRegex(MIGRATION.MigrationError, "другим источникам"):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)

    def test_prepare_rejects_non_regular_recovery_companion_before_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            (saves / "resources-Island 39.json.bak").symlink_to(saves / "resources-Island 39.json")

            with self.assertRaisesRegex(MIGRATION.MigrationError, "обычным файлом"):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
            self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_empty_populated_world_and_does_not_create_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            (saves / "drops-Island 39.json").write_text(json.dumps({"scene": "Island 39", "drops": []}))
            with self.assertRaises(MIGRATION.MigrationError):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
            self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_resource_counters_unity_network_restore_would_reject(self):
        invalid_nodes = (
            {"id": "oak", "remaining": 1},
            {"id": "oak", "remaining": True, "respawnAt": 0},
            {"id": "oak", "remaining": 1 << 31, "respawnAt": 0},
            {"id": "oak", "remaining": 1, "respawnAt": 1},
            {"id": "oak", "remaining": 0, "respawnAt": 0},
            {"id": "oak", "remaining": 0, "respawnAt": 1 << 63},
        )
        for node in invalid_nodes:
            with self.subTest(node=node), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                saves = root / "saves"
                saves.mkdir()
                fixture_files(saves)
                (saves / "resources-Island 39.json").write_text(
                    json.dumps({"scene": "Island 39", "nodes": [node]}), encoding="utf-8")
                with self.assertRaises(MIGRATION.MigrationError):
                    MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
                self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_blank_resource_ids_before_creating_backup(self):
        for identity in ("", " ", "\t", "\u2003"):
            with self.subTest(identity=repr(identity)), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                saves = root / "saves"
                saves.mkdir()
                fixture_files(saves)
                (saves / "resources-Island 39.json").write_text(json.dumps({
                    "scene": "Island 39", "nodes": [{
                        "id": identity, "remaining": 1, "respawnAt": 0,
                    }],
                }), encoding="utf-8")
                with self.assertRaises(MIGRATION.MigrationError):
                    MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
                self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_station_records_unity_cannot_restore_before_backup(self):
        invalid_records = (
            {"kind": 2, "position": {"x": 1, "y": 0, "z": 0}, "yaw": 0},
            {"kind": 4, "position": {}, "yaw": 0},
            {"kind": 4, "position": {"x": float("nan"), "y": 0, "z": 0}, "yaw": 0},
            {"kind": 4, "position": {"x": 1, "y": 0, "z": 0}, "yaw": float("inf")},
        )
        for record in invalid_records:
            with self.subTest(record=record), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                saves = root / "saves"
                saves.mkdir()
                fixture_files(saves)
                profile = saves / "player-confirmed.json"
                data = json.loads(profile.read_text(encoding="utf-8"))
                data["stations"] = [record]
                profile.write_text(json.dumps(data), encoding="utf-8")
                with self.assertRaises(MIGRATION.MigrationError):
                    MIGRATION.prepare(saves, profile, root / "backup")
                self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_station_identity_collisions_after_unity_rounding(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            profile = saves / "player-confirmed.json"
            data = json.loads(profile.read_text(encoding="utf-8"))
            data["stations"].append({"kind": 4, "position": {"x": 1.004, "y": 0, "z": 2}, "yaw": 90})
            profile.write_text(json.dumps(data), encoding="utf-8")
            with self.assertRaisesRegex(MIGRATION.MigrationError, "повторяющиеся ключи"):
                MIGRATION.prepare(saves, profile, root / "backup")
            self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_drops_unity_would_skip_before_creating_backup(self):
        invalid_fields = (
            {"id": "invalid-id"},
            {"count": 1001},
            {"kind": 22},
            {"expiresAt": 0},
            {"position": {"x": float("nan"), "y": 0, "z": 0}},
        )
        for change in invalid_fields:
            with self.subTest(change=change), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                saves = root / "saves"
                saves.mkdir()
                fixture_files(saves)
                path = saves / "drops-Island 39.json"
                payload = json.loads(path.read_text(encoding="utf-8"))
                payload["drops"][0].update(change)
                path.write_text(json.dumps(payload), encoding="utf-8")
                with self.assertRaises(MIGRATION.MigrationError):
                    MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
                self.assertFalse((root / "backup").exists())

    def test_prepare_normalizes_legacy_buildings_without_changing_original(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            legacy = {"version": 1, "pieces": [{"kind": 3, "rotation": 1,
                "position": {"x": 2, "y": 0, "z": 3}, "open": True,
                "lockData": {"owner": "account", "tier": 2}}]}
            source = saves / "buildings-Island 39.json"
            source.write_text(json.dumps(legacy), encoding="utf-8")
            original_bytes = source.read_bytes()

            snapshots, _ = MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")

            piece = snapshots["buildings"]["pieces"][0]
            self.assertEqual(snapshots["buildings"]["version"], 2)
            self.assertEqual((piece["tier"], piece["health"], piece["decayFraction"]), (1, 250, 0))
            self.assertTrue(piece["open"])
            self.assertEqual(piece["lockData"], legacy["pieces"][0]["lockData"])
            self.assertEqual(source.read_bytes(), original_bytes)

    def test_prepare_rejects_duplicate_unity_building_keys_before_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            piece = {"kind": 0, "rotation": 0, "tier": 1, "health": 250,
                     "decayFraction": 0, "position": {"x": 1.001, "y": 0, "z": 1},
                     "open": False}
            (saves / "buildings-Island 39.json").write_text(
                json.dumps({"version": 2, "pieces": [piece, {**piece,
                    "position": {"x": 1.004, "y": 0, "z": 1}}]}), encoding="utf-8")

            with self.assertRaisesRegex(MIGRATION.MigrationError, "совпадающие ключи"):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
            self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_invalid_drop_quaternions_before_backup(self):
        invalid_rotations = (
            {},
            {"x": 0, "y": 0, "z": 0},
            {"x": 0, "y": 0, "z": 0, "w": 0},
            {"x": False, "y": 0, "z": 0, "w": 1},
            {"x": 1e100, "y": 0, "z": 0, "w": 1},
            {"x": 10 ** 1000, "y": 0, "z": 0, "w": 1},
        )
        for rotation in invalid_rotations:
            with self.subTest(rotation=rotation), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                saves = root / "saves"
                saves.mkdir()
                fixture_files(saves)
                drops_path = saves / "drops-Island 39.json"
                drops = json.loads(drops_path.read_text(encoding="utf-8"))
                drops["drops"][0]["rotation"] = rotation
                drops_path.write_text(json.dumps(drops), encoding="utf-8")

                with self.assertRaisesRegex(MIGRATION.MigrationError, "поворот"):
                    MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
                self.assertFalse((root / "backup").exists())

    def test_prepare_rejects_unrepresentable_building_numbers(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            (saves / "buildings-Island 39.json").write_text(json.dumps({
                "version": 2, "pieces": [{"kind": 0, "rotation": 0, "tier": 1,
                    "health": 250, "decayFraction": 0, "position": {"x": 10 ** 1000, "y": 0, "z": 0},
                    "open": False}]}), encoding="utf-8")

            with self.assertRaises(MIGRATION.MigrationError):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", root / "backup")
            self.assertFalse((root / "backup").exists())

    def test_prepare_reuses_only_an_identical_private_backup(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            with self.assertRaises(MIGRATION.MigrationError):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", saves / "nested")
            backup = root / "backup"
            MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)
            snapshots, manifest = MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)
            self.assertEqual(len(snapshots), 4)
            self.assertEqual(json.loads((backup / "manifest.json").read_text()), manifest)
            (saves / "drops-Island 39.json").write_text(json.dumps({"scene": "Island 39", "drops": [
                {"id": "00000000000000000000000000000002", "kind": 1, "count": 1, "durability": 0, "expiresAt": 2000000000,
                 "position": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}}]}))
            with self.assertRaisesRegex(MIGRATION.MigrationError, "относится к другим источникам"):
                MIGRATION.prepare(saves, saves / "player-confirmed.json", backup)

    def test_prepare_refuses_symlinked_profile(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            saves = root / "saves"
            saves.mkdir()
            fixture_files(saves)
            link = saves / "player-link.json"
            link.symlink_to(saves / "player-confirmed.json")
            with self.assertRaises(MIGRATION.MigrationError):
                MIGRATION.prepare(saves, link, root / "backup")

    def test_post_requires_https_and_reports_conflict_without_response_body(self):
        with self.assertRaises(MIGRATION.MigrationError):
            MIGRATION.post_migration("http://localhost:8010", "x" * 32, {})

        def conflict(request, timeout):
            self.assertEqual(request.get_method(), "POST")
            self.assertIn("/migrate-legacy", request.full_url)
            raise HTTPError(request.full_url, 409, "conflict", {}, io.BytesIO(b"sensitive"))

        with self.assertRaisesRegex(MIGRATION.MigrationError, "требуется разбор оператором"):
            MIGRATION.post_migration("https://api.example.test", "x" * 32, {}, opener=conflict)

    def test_default_migration_opener_rejects_redirects_for_server_secret_request(self):
        class Response:
            def __enter__(self):
                return self

            def __exit__(self, *_args):
                return False

            def read(self):
                return b'{"created":true}'

        class Opener:
            def open(self, request, timeout):
                self.request = request
                self.timeout = timeout
                return Response()

        opener = Opener()
        with mock.patch.object(MIGRATION.urllib.request, "build_opener", return_value=opener) as build:
            result = MIGRATION.post_migration("https://api.example.test", "x" * 32, {})

        self.assertEqual(result, {"created": True})
        handlers = build.call_args.args
        self.assertEqual(len(handlers), 2)
        self.assertIsInstance(handlers[0], MIGRATION.RejectRedirects)
        self.assertIsInstance(handlers[1], MIGRATION.urllib.request.HTTPSHandler)
        self.assertEqual(opener.timeout, 15)
        self.assertEqual(opener.request.get_header("X-game-server-key"), "x" * 32)
        self.assertIsNone(handlers[0].redirect_request(
            opener.request, Response(), 302, "Found", {}, "https://other.example.test/steal"))

    def test_post_uses_configured_api_ca_with_redirect_rejection(self):
        class Response:
            def __enter__(self):
                return self

            def __exit__(self, *_args):
                return False

            def read(self):
                return b'{"created":true}'

        class Opener:
            def open(self, request, timeout):
                self.request = request
                self.timeout = timeout
                return Response()

        opener = Opener()
        context = object()
        with mock.patch.object(MIGRATION.ssl, "create_default_context", return_value=context) as create_context, \
                mock.patch.object(MIGRATION.urllib.request, "build_opener", return_value=opener) as build:
            result = MIGRATION.post_migration(
                "https://api.example.test", "x" * 32, {}, ca_file="/private/public-ca.pem")

        self.assertEqual(result, {"created": True})
        create_context.assert_called_once_with(cafile="/private/public-ca.pem")
        handlers = build.call_args.args
        self.assertIsInstance(handlers[0], MIGRATION.RejectRedirects)
        self.assertIsInstance(handlers[1], MIGRATION.urllib.request.HTTPSHandler)
        self.assertIs(handlers[1]._context, context)

    def test_cli_apply_requires_scene_and_backup_confirmation(self):
        from contextlib import redirect_stderr
        with redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as result:
            MIGRATION.main(["--profile", "profile.json", "--backup-dir", "backup", "--apply"])
        self.assertEqual(result.exception.code, 2)


if __name__ == "__main__":
    unittest.main()
