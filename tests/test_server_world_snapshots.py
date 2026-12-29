"""Contract checks for the private, compare-and-swap Island 39 snapshot API."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import SERVER_WORLD_OWNER, is_server_key_valid
from world_snapshots import (MAX_SNAPSHOT_REVISION, InvalidWorldSnapshotPayload, InvalidWorldSnapshotScope, WorldSnapshotConflict,
                             WorldSnapshotNotFound, load_server_world,
                             load_server_world_bundle,
                             migrate_legacy_server_world, save_server_world,
                             save_server_world_bundle)


class SnapshotDatabase:
    """Small SQL-shaped fake that exercises the API handlers without PostgreSQL."""

    def __init__(self):
        self.rows = {}

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def execute(self, query, parameters):
        normalized = " ".join(query.split())
        if normalized.startswith("SELECT kind, revision, payload FROM game_snapshots"):
            world, owner, kinds = parameters
            return _Result(rows=[(kind, revision, payload)
                                 for (row_world, row_owner, kind), (revision, payload) in self.rows.items()
                                 if row_world == world and row_owner == owner and kind in kinds])

        if normalized.startswith("SELECT revision, payload FROM game_snapshots"):
            world, owner, kind = parameters
            row = self.rows.get((world, owner, kind))
            return _Result(row)

        if normalized.startswith("INSERT INTO game_snapshots"):
            world, owner, kind, payload = parameters
            key = (world, owner, kind)
            if key in self.rows:
                return _Result(None)
            self.rows[key] = (1, payload)
            return _Result((1,))

        if normalized.startswith("UPDATE game_snapshots SET payload="):
            payload, world, owner, kind, revision = parameters
            key = (world, owner, kind)
            current = self.rows.get(key)
            if current is None or current[0] != revision:
                return _Result(None)
            self.rows[key] = (revision + 1, payload)
            return _Result((revision + 1,))

        raise AssertionError("Unexpected SQL in snapshot endpoint: " + normalized)


class _Result:
    def __init__(self, row=None, rows=None):
        self.row = row
        self.rows = rows

    def fetchone(self):
        return self.row

    def fetchall(self):
        return self.rows


class ServerWorldSnapshotTests(unittest.TestCase):
    def setUp(self):
        self.database = SnapshotDatabase()

    def save(self, kind, revision, payload, world="Island 39"):
        return save_server_world(lambda: self.database, lambda value: value,
                                 world, kind, revision, payload)

    def load(self, kind, world="Island 39"):
        return load_server_world(lambda: self.database, world, kind)

    def load_bundle(self, world="Island 39"):
        return load_server_world_bundle(lambda: self.database, world)

    @staticmethod
    def building_piece(**overrides):
        return {"kind": 0, "rotation": 0, "tier": 1, "health": 250,
                "decayFraction": 0, "position": {"x": 1, "y": 0, "z": 1},
                "open": False, **overrides}

    @staticmethod
    def drop_record(identity="00000000000000000000000000000001", **overrides):
        return {"id": identity, "kind": 1, "count": 2, "durability": 0,
                "expiresAt": 2_000_000_000, "position": {"x": 1, "y": 0, "z": 1},
                "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}, **overrides}

    @staticmethod
    def resource_record(identity="oak-1", **overrides):
        return {"id": identity, "remaining": 1, "respawnAt": 0, **overrides}

    @staticmethod
    def station_world(stations):
        return {"stations": stations, "claimUpgrade1": True, "claimToggle1": True,
                "claimLock1": True, "claimPlace1": True, "claimTransfer1": True,
                "furnaceTransfer1": True, "boxPut1": True, "boxIdentity1": True,
                "boxLock1": True, "boxToggle1": True, "boxUpgrade1": True}

    @staticmethod
    def migration_payloads():
        return {
            "buildings": {"version": 2, "pieces": [ServerWorldSnapshotTests.building_piece()]},
            "drops": {"scene": "Island 39", "drops": [ServerWorldSnapshotTests.drop_record()]},
            "resources": {"scene": "Island 39", "nodes": [ServerWorldSnapshotTests.resource_record()]},
            "stations": ServerWorldSnapshotTests.station_world([
                {"kind": 8, "position": {"x": 1, "y": 0, "z": 1}, "yaw": 0}]),
        }

    def migrate(self, snapshots, world="Island 39"):
        return migrate_legacy_server_world(lambda: self.database, lambda value: value,
                                           world, snapshots)

    def test_create_read_and_compare_and_swap_are_revisioned(self):
        payloads = self.migration_payloads()
        initial = payloads["resources"]
        self.assertEqual(self.migrate(payloads), {"created": True})
        self.assertEqual(self.load("resources"), {"revision": 1, "payload": initial})

        changed = {"scene": "Island 39", "nodes": []}
        self.assertEqual(self.save("resources", 1, changed), {"revision": 2})
        with self.assertRaises(WorldSnapshotConflict):
            self.save("resources", 1, initial)
        self.assertEqual(self.load("resources"), {"revision": 2, "payload": changed})

    def test_single_snapshot_reads_reject_corrupt_stored_revision_or_payload(self):
        valid_payload = {"scene": "Island 39", "nodes": []}
        invalid_rows = (
            (0, valid_payload),
            (True, valid_payload),
            (MAX_SNAPSHOT_REVISION + 1, valid_payload),
            (1, {"scene": "SampleScene", "nodes": []}),
            (1, {"scene": "Island 39", "nodes": [None]}),
        )
        for revision, payload in invalid_rows:
            with self.subTest(revision=revision, payload=payload):
                self.database.rows[("Island 39", SERVER_WORLD_OWNER, "resources")] = (revision, payload)
                with self.assertRaises(InvalidWorldSnapshotPayload):
                    self.load("resources")
        self.database.rows.clear()

    def test_snapshot_bundle_rejects_revisions_outside_database_bigint_range(self):
        payloads = self.migration_payloads()
        self.assertEqual(self.migrate(payloads), {"created": True})
        self.database.rows[("Island 39", SERVER_WORLD_OWNER, "drops")] = (
            MAX_SNAPSHOT_REVISION + 1, payloads["drops"])
        with self.assertRaises(InvalidWorldSnapshotPayload):
            self.load_bundle()

    def test_building_snapshots_require_v2_records_and_unique_unity_keys(self):
        valid = self.building_piece()
        invalid = (
            {"version": 1, "pieces": [valid]},
            {"version": 2, "pieces": [{**valid, "position": {"x": float("nan"), "y": 0, "z": 0}}]},
            {"version": 2, "pieces": [{**valid, "position": {"x": 10 ** 1000, "y": 0, "z": 0}}]},
            {"version": 2, "pieces": [{**valid, "decayFraction": 10 ** 1000}]},
            {"version": 2, "pieces": [{**valid, "open": True}]},
            {"version": 2, "pieces": [{**valid, "health": 251}]},
            {"version": 2, "pieces": [valid, {**valid,
                "position": {"x": 1.004, "y": 0, "z": 1}}]},
        )
        for payload in invalid:
            with self.subTest(payload=payload), self.assertRaises(InvalidWorldSnapshotPayload):
                self.save("buildings", 1, payload)
        self.assertEqual(self.database.rows, {})

    def test_revision_zero_put_cannot_bypass_atomic_legacy_migration(self):
        payloads = self.migration_payloads()
        for kind, payload in payloads.items():
            with self.subTest(kind=kind), self.assertRaises(WorldSnapshotConflict):
                self.save(kind, 0, payload)
        self.assertEqual(self.database.rows, {})

        self.assertEqual(self.migrate(payloads), {"created": True})
        changed = dict(payloads["buildings"], pieces=[])
        with self.assertRaises(WorldSnapshotConflict):
            self.save("buildings", 0, changed)
        self.assertEqual(self.load("buildings"), {"revision": 1, "payload": payloads["buildings"]})

    def test_field_loot_timers_and_actor_state(self):
        from world_snapshots import validate_server_world_payload
        site = {"id": "2/210.2/130.5", "returnAt": 7800, "scrap": 357,
                "crate": 441, "injury": 0.5, "backpack": False, "discovered": True,
                "fallen": {"x": 214, "y": 45, "z": 131}}
        def check(records):
            validate_server_world_payload("Island 39", "drops",
                {"scene": "Island 39", "drops": [], "expeditions": records})
        check(None)
        check([site])
        for bad in ([site, site], [{}], [None], [dict(site, injury=100)],
                    [dict(site, returnAt=-1)], [dict(site, crate=True)],
                    [dict(site, scrap=2**63)], [dict(site, fallen={"z": 1e30})],
                    [dict(site, backpack=1)], [dict(site, id=str(i)) for i in range(129)]):
            with self.assertRaises(InvalidWorldSnapshotPayload):
                check(bad)

    def test_legacy_and_field_items_round_trip(self):
        from world_snapshots import validate_server_world_payload
        for kind in range(28):
            validate_server_world_payload("Island 39", "drops",
                {"scene": "Island 39", "drops": [self.drop_record(kind=kind)]})
        for kind in (-1, True, 28, 99):
            with self.assertRaises(InvalidWorldSnapshotPayload):
                validate_server_world_payload("Island 39", "drops",
                    {"scene": "Island 39", "drops": [self.drop_record(kind=kind)]})

    def test_resource_ids_must_match_unity_non_whitespace_validation(self):
        for identity in ("", " ", "\t", "\u2003"):
            payload = {"scene": "Island 39", "nodes": [self.resource_record(identity)]}
            with self.subTest(identity=repr(identity)), self.assertRaises(InvalidWorldSnapshotPayload):
                self.save("resources", 1, payload)

    def test_server_snapshots_are_separate_from_player_saves(self):
        player_payload = {"scene": "Island 39", "stations": [{"id": "personal"}]}
        server_payload = self.station_world([
            {"kind": 8, "position": {"x": 2, "y": 0, "z": 1}, "yaw": 0}])
        self.database.rows[("Island 39", "player-1", "stations")] = (8, player_payload)
        payloads = self.migration_payloads()
        payloads["stations"] = server_payload
        self.migrate(payloads)

        self.assertEqual(self.database.rows[("Island 39", "player-1", "stations")],
                         (8, player_payload))
        self.assertEqual(self.load("stations"), {"revision": 1, "payload": server_payload})

    def test_all_four_shared_snapshots_have_independent_cas_revisions(self):
        kinds = ("buildings", "resources", "drops", "stations")
        originals = {
            "buildings": {"version": 2, "scene": "Island 39", "pieces": [self.building_piece()]},
            "resources": {"scene": "Island 39", "nodes": [self.resource_record()]},
            "drops": {"scene": "Island 39", "drops": [self.drop_record()]},
            "stations": self.station_world([
                {"kind": 8, "position": {"x": 1, "y": 0, "z": 1}, "yaw": 0}]),
        }

        self.assertEqual(self.migrate(originals), {"created": True})

        changed = {"scene": "Island 39", "nodes": []}
        self.assertEqual(self.save("resources", 1, changed), {"revision": 2})
        # A lost HTTP response can cause the Dedicated process to retry the
        # same CAS write. The exact already-committed payload is acknowledged.
        self.assertEqual(self.save("resources", 1, changed), {"revision": 2})
        with self.assertRaises(WorldSnapshotConflict):
            self.save("resources", 1, originals["resources"])
        with self.assertRaises(WorldSnapshotConflict):
            self.save("resources", 1, {"scene": "Island 39", "nodes": [], "retry": "different"})

        for kind in kinds:
            with self.subTest(kind=kind):
                expected_payload = changed if kind == "resources" else originals[kind]
                expected_revision = 2 if kind == "resources" else 1
                self.assertEqual(self.load(kind), {
                    "revision": expected_revision,
                    "payload": expected_payload,
                })

    def test_invalid_or_wrong_scene_payloads_are_rejected_before_database_access(self):
        invalid = (
            ("buildings", 1, {}),
            ("buildings", 1, {"version": 3, "pieces": []}),
            ("buildings", 1, {"version": True, "pieces": []}),
            ("buildings", 1, {"version": 1.0, "pieces": []}),
            ("resources", 1, {"scene": "SampleScene", "nodes": []}),
            ("resources", 1, {"scene": "Island 39", "nodes": [None]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [
                self.resource_record(), self.resource_record()]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [self.resource_record(remaining=0)]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [self.resource_record(remaining=True)]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [self.resource_record(remaining=1, respawnAt=1)]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [self.resource_record(remaining=0, respawnAt=1 << 63)]}),
            ("resources", 1, {"scene": "Island 39", "nodes": [], "invalid": float("nan")}),
            ("drops", 1, {"scene": "Island 39", "drops": {}}),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(), self.drop_record("00000000000000000000000000000001")] }),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(rotation={"x": 0, "y": 0, "z": 0})]}),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(rotation={"x": 0, "y": 0, "z": 0, "w": 0})]}),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(rotation={"x": False, "y": 0, "z": 0, "w": 1})]}),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(rotation={"x": 1e100, "y": 0, "z": 0, "w": 1})]}),
            ("drops", 1, {"scene": "Island 39", "drops": [
                self.drop_record(rotation={"x": 10 ** 1000, "y": 0, "z": 0, "w": 1})]}),
            ("stations", 1, {"stations": [{}] * 501}),
            ("stations", 1, {"stations": [{"kind": 8, "position": {"x": 1, "y": 0, "z": 0}, "yaw": 0}]}),
            ("stations", 1, {**self.station_world([]), "boxPut1": 1}),
            ("stations", 1, {"stations": [{"kind": 2, "position": {"x": 1, "y": 0, "z": 0}, "yaw": 0}]}),
            ("stations", 1, {"stations": [{"kind": 8, "position": {"x": 1, "y": 0, "z": 0}, "yaw": 0},
                                                   {"kind": 8, "position": {"x": 1.004, "y": 0, "z": 0}, "yaw": 0}]}),
            ("stations", 1, {"stations": [{"kind": 8, "position": {"x": float("nan"), "y": 0, "z": 0}, "yaw": 0}]}),
            ("stations", 1, {"stations": [{"kind": 8, "position": {"x": 1, "y": 0, "z": 0}, "yaw": 360001}]}),
        )
        for kind, revision, payload in invalid:
            with self.subTest(kind=kind, payload=payload), self.assertRaises(InvalidWorldSnapshotPayload):
                save_server_world(lambda: self.fail("invalid snapshot opened a database connection"),
                                  lambda value: value, "Island 39", kind, revision, payload)

    def test_payload_limit_matches_maximum_network_snapshot(self):
        too_large = {"scene": "Island 39", "nodes": [{"id": "x" * 120_001}]}
        with self.assertRaises(InvalidWorldSnapshotPayload):
            self.save("resources", 0, too_large)

    def test_revision_must_fit_unity_int64_and_postgresql_bigint(self):
        payload = {"scene": "Island 39", "nodes": []}
        for revision in (-1, MAX_SNAPSHOT_REVISION + 1, True, 0.0):
            with self.subTest(revision=revision), self.assertRaises(InvalidWorldSnapshotPayload):
                save_server_world(lambda: self.fail("invalid revision opened a database connection"),
                                  lambda value: value, "Island 39", "resources", revision, payload)

    def test_maximum_revision_conflicts_without_incrementing_or_mutating(self):
        payload = {"scene": "Island 39", "nodes": [self.resource_record("oak")]}
        key = ("Island 39", SERVER_WORLD_OWNER, "resources")
        self.database.rows[key] = (MAX_SNAPSHOT_REVISION, payload)

        with self.assertRaises(WorldSnapshotConflict):
            self.save("resources", MAX_SNAPSHOT_REVISION, {"scene": "Island 39", "nodes": []})

        self.assertEqual(self.database.rows[key], (MAX_SNAPSHOT_REVISION, payload))

    def test_scope_and_missing_snapshot_fail_closed(self):
        for world, kind in (("test-island", "buildings"), ("Island 39", "player")):
            with self.subTest(world=world, kind=kind), self.assertRaises(InvalidWorldSnapshotScope):
                self.save(kind, 0, {"scene": "Island 39"}, world=world)

        with self.assertRaises(WorldSnapshotNotFound):
            self.load("drops")

    def test_server_secret_primitive_fails_closed(self):
        self.assertTrue(is_server_key_valid("s" * 40, "s" * 40))
        self.assertFalse(is_server_key_valid("wrong", "s" * 40))
        self.assertFalse(is_server_key_valid("short", "short"))

    def test_legacy_migration_creates_all_four_server_snapshots_and_is_idempotent(self):
        payloads = self.migration_payloads()
        self.assertEqual(self.migrate(payloads), {"created": True})
        self.assertEqual(self.migrate(payloads), {"created": False})
        self.assertEqual(len(self.database.rows), 4)
        for kind, payload in payloads.items():
            self.assertEqual(self.load(kind), {"revision": 1, "payload": payload})

    def test_legacy_migration_refuses_partial_or_changed_world_without_replacement(self):
        payloads = self.migration_payloads()
        self.database.rows[("Island 39", SERVER_WORLD_OWNER, "buildings")] = (1, payloads["buildings"])
        before = dict(self.database.rows)
        with self.assertRaises(WorldSnapshotConflict):
            self.migrate(payloads)
        self.assertEqual(self.database.rows, before)

        self.database.rows = {
            ("Island 39", SERVER_WORLD_OWNER, kind): (1, payload)
            for kind, payload in payloads.items()
        }
        changed = dict(payloads)
        changed["drops"] = {"scene": "Island 39", "drops": [
            self.drop_record("00000000000000000000000000000002")]}
        before = dict(self.database.rows)
        with self.assertRaises(WorldSnapshotConflict):
            self.migrate(changed)
        self.assertEqual(self.database.rows, before)

    def test_legacy_migration_requires_exact_complete_valid_snapshot_set_before_db(self):
        payloads = self.migration_payloads()
        for invalid in (
            {key: value for key, value in payloads.items() if key != "stations"},
            {**payloads, "player": {"items": []}},
            {**payloads, "resources": {"scene": "SampleScene", "nodes": []}},
            {**payloads, "resources": {"scene": "Island 39", "nodes": [
                self.resource_record(), self.resource_record()]}},
            {**payloads, "resources": {"scene": "Island 39", "nodes": [
                self.resource_record(remaining=0)]}},
            {**payloads, "buildings": {"version": 2, "pieces": []}},
            {**payloads, "drops": {"scene": "Island 39", "drops": []}},
            {**payloads, "drops": {"scene": "Island 39", "drops": [
                self.drop_record(), self.drop_record("00000000000000000000000000000001")] }},
            {**payloads, "drops": {"scene": "Island 39", "drops": [self.drop_record("invalid")] }},
            {**payloads, "drops": {"scene": "Island 39", "drops": [self.drop_record(count=1001)] }},
            {**payloads, "drops": {"scene": "Island 39", "drops": [self.drop_record(kind=28)] }},
            {**payloads, "drops": {"scene": "Island 39", "drops": [self.drop_record(position={"x": float("nan"), "y": 0, "z": 0})] }},
        ):
            with self.subTest(invalid=invalid), self.assertRaises(InvalidWorldSnapshotPayload):
                migrate_legacy_server_world(lambda: self.fail("invalid migration opened a database connection"),
                                           lambda value: value, "Island 39", invalid)

    def test_legacy_migration_allows_empty_changed_resource_nodes(self):
        payloads = self.migration_payloads()
        payloads["resources"] = {"scene": "Island 39", "nodes": []}

        self.assertEqual(self.migrate(payloads), {"created": True})
        self.assertEqual(self.load("resources"), {
            "revision": 1,
            "payload": {"scene": "Island 39", "nodes": []},
        })

    def test_bundle_load_returns_all_validated_snapshots_together(self):
        payloads = self.migration_payloads()
        self.migrate(payloads)
        self.assertEqual(self.load_bundle(), {
            "world_id": "Island 39",
            "snapshots": {kind: {"revision": 1, "payload": payload}
                          for kind, payload in payloads.items()},
        })

    def test_bundle_cas_updates_all_four_snapshots_and_retries_idempotently(self):
        original = self.migration_payloads()
        self.migrate(original)
        changed = {
            "buildings": {"version": 2, "pieces": [
                self.building_piece(position={"x": 3, "y": 0, "z": 1})]},
            "resources": {"scene": "Island 39", "nodes": []},
            "drops": {"scene": "Island 39", "drops": [
                self.drop_record("00000000000000000000000000000002")]},
            "stations": self.station_world([
                {"kind": 8, "position": {"x": 3, "y": 0, "z": 1}, "yaw": 90}]),
        }
        request = {kind: {"revision": 1, "payload": changed[kind]}
                   for kind in changed}
        expected = {"revisions": {kind: 2 for kind in changed}}

        self.assertEqual(save_server_world_bundle(
            lambda: self.database, lambda value: value, "Island 39", request), expected)
        self.assertEqual(save_server_world_bundle(
            lambda: self.database, lambda value: value, "Island 39", request), expected)
        self.assertEqual(self.load_bundle(), {
            "world_id": "Island 39",
            "snapshots": {kind: {"revision": 2, "payload": payload}
                          for kind, payload in changed.items()},
        })

    def test_bundle_cas_conflict_does_not_partially_update_any_snapshot(self):
        original = self.migration_payloads()
        self.migrate(original)
        changed = dict(original)
        changed["resources"] = {"scene": "Island 39", "nodes": []}
        request = {kind: {"revision": (2 if kind == "drops" else 1),
                          "payload": changed[kind]} for kind in changed}
        before = dict(self.database.rows)

        with self.assertRaises(WorldSnapshotConflict):
            save_server_world_bundle(lambda: self.database, lambda value: value,
                                     "Island 39", request)

        self.assertEqual(self.database.rows, before)

    def test_bundle_cas_requires_exact_complete_valid_revision_set(self):
        payloads = self.migration_payloads()
        valid = {kind: {"revision": 1, "payload": payload}
                 for kind, payload in payloads.items()}
        for invalid in (
            {kind: value for kind, value in valid.items() if kind != "stations"},
            {**valid, "player": {"revision": 1, "payload": {}}},
            {**valid, "resources": {"revision": True, "payload": payloads["resources"]}},
            {**valid, "drops": {"revision": 0, "payload": payloads["drops"]}},
            {**valid, "buildings": {"revision": 1, "payload": {"version": 1, "pieces": []}}},
        ):
            with self.subTest(invalid=invalid), self.assertRaises(InvalidWorldSnapshotPayload):
                save_server_world_bundle(lambda: self.fail("invalid bundle opened a database connection"),
                                         lambda value: value, "Island 39", invalid)

    def test_bundle_load_rejects_missing_or_invalid_snapshot_set(self):
        payloads = self.migration_payloads()
        self.migrate(payloads)
        self.database.rows.pop(("Island 39", SERVER_WORLD_OWNER, "stations"))
        with self.assertRaises(WorldSnapshotNotFound):
            self.load_bundle()

        self.database.rows = {
            ("Island 39", SERVER_WORLD_OWNER, kind): (1, payload)
            for kind, payload in payloads.items()
        }
        self.database.rows[("Island 39", SERVER_WORLD_OWNER, "drops")] = (
            1, {"scene": "SampleScene", "drops": []})
        with self.assertRaises(InvalidWorldSnapshotPayload):
            self.load_bundle()

    def test_bundle_load_refuses_nonpositive_revision_and_wrong_world(self):
        payloads = self.migration_payloads()
        self.migrate(payloads)
        self.database.rows[("Island 39", SERVER_WORLD_OWNER, "resources")] = (
            0, payloads["resources"])
        with self.assertRaises(InvalidWorldSnapshotPayload):
            self.load_bundle()
        with self.assertRaises(InvalidWorldSnapshotScope):
            self.load_bundle("Sandbox")


if __name__ == "__main__":
    unittest.main()
