"""Dependency-free checks for Dedicated Server account profile storage."""
import sys
import unittest
import uuid
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import GAME_WORLD_ID, SERVER_WORLD_OWNER
from player_profiles import (InvalidPlayerProfile, PlayerProfileConflict,
                             PlayerProfileNotFound, load_player_profile,
                             save_player_profile)


class _Result:
    def __init__(self, row=None):
        self.row = row

    def fetchone(self):
        return self.row


class _Database:
    def __init__(self):
        self.rows = {}
        self.queries = []

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def execute(self, query, parameters):
        sql = " ".join(query.split())
        self.queries.append((sql, parameters))
        if sql.startswith("SELECT revision, payload FROM game_snapshots"):
            world, owner = parameters
            row = self.rows.get((world, owner, "player"))
            return _Result(row)
        if sql.startswith("INSERT INTO game_snapshots"):
            world, owner, payload = parameters
            key = (world, owner, "player")
            if key in self.rows:
                return _Result()
            self.rows[key] = (1, payload)
            return _Result((1,))
        if sql.startswith("UPDATE game_snapshots"):
            payload, world, owner, revision = parameters
            key = (world, owner, "player")
            current = self.rows.get(key)
            if current is None or current[0] != revision or revision == (1 << 63) - 1:
                return _Result()
            self.rows[key] = (revision + 1, payload)
            return _Result((revision + 1,))
        raise AssertionError("Unexpected profile SQL: " + sql)


class PlayerProfileStorageTests(unittest.TestCase):
    def setUp(self):
        self.db = _Database()
        self.connect = lambda: self.db
        self.player_id = str(uuid.uuid4())
        self.other_player_id = str(uuid.uuid4())

    def save(self, player=None, revision=0, payload=None, world=GAME_WORLD_ID):
        return save_player_profile(self.connect, lambda value: value, world,
                                   self.player_id if player is None else player, revision,
                                   payload if payload is not None else {"version": 1})

    def test_create_and_compare_and_swap_are_account_scoped(self):
        self.assertEqual(self.save(), {"revision": 1})
        self.assertEqual(self.save(), {"revision": 1})
        self.assertEqual(load_player_profile(self.connect, GAME_WORLD_ID, self.player_id),
                         {"revision": 1, "payload": {"version": 1}})
        self.assertEqual(self.save(revision=1, payload={"version": 1, "counts": [2]}),
                         {"revision": 2})
        self.assertEqual(self.save(revision=1, payload={"version": 1, "counts": [2]}),
                         {"revision": 2})
        self.assertEqual(self.save(player=self.other_player_id), {"revision": 1})
        self.assertEqual(load_player_profile(self.connect, GAME_WORLD_ID, self.player_id)["revision"], 2)
        self.assertEqual(load_player_profile(self.connect, GAME_WORLD_ID, self.other_player_id)["revision"], 1)

    def test_missing_profile_and_stale_or_duplicate_writes_fail_closed(self):
        with self.assertRaises(PlayerProfileNotFound):
            load_player_profile(self.connect, GAME_WORLD_ID, self.player_id)
        with self.assertRaises(PlayerProfileConflict):
            self.save(revision=1)
        self.save()
        self.assertEqual(self.save(revision=1, payload={"version": 1, "counts": [2]}),
                         {"revision": 2})
        # A different payload at the next revision is still a conflict.
        with self.assertRaises(PlayerProfileConflict):
            self.save(revision=0, payload={"version": 1, "counts": [9]})
        with self.assertRaises(PlayerProfileConflict):
            self.save(revision=1, payload={"version": 1, "counts": [9]})
        with self.assertRaises(PlayerProfileConflict):
            self.save(revision=(1 << 63) - 1)

    def test_only_canonical_account_ids_and_island_39_are_supported(self):
        invalid_ids = ("", "not-a-uuid")
        for owner in invalid_ids:
            with self.subTest(owner=owner), self.assertRaises(InvalidPlayerProfile):
                self.save(player=owner)
        with self.assertRaises(InvalidPlayerProfile):
            self.save(world="Other Island")
        with self.assertRaises(InvalidPlayerProfile):
            load_player_profile(self.connect, "Other Island", self.player_id)
        self.assertEqual(self.db.queries, [])

    def test_invalid_or_oversized_payloads_are_rejected_before_database_access(self):
        for payload in ([], {"value": float("nan")}, {"data": "x" * (8 * 1024 * 1024)}):
            with self.subTest(payload_type=type(payload).__name__), self.assertRaises(InvalidPlayerProfile):
                self.save(payload=payload)
        with self.assertRaises(InvalidPlayerProfile):
            self.save(revision=True)
        with self.assertRaises(InvalidPlayerProfile):
            self.save(revision=-1)
        self.assertEqual(self.db.queries, [])

    def test_profile_operations_never_target_shared_world_owner(self):
        self.save()
        self.assertNotEqual(self.db.queries[-1][1][1], SERVER_WORLD_OWNER)
        self.assertIn("'player'", self.db.queries[-1][0])


if __name__ == "__main__":
    unittest.main()
