"""Dependency-free checks for the Island 39 gameplay heartbeat contract."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import GAME_WORLD_ID
from game_server_status import (InvalidGameServerStatusScope, MAX_PLAYERS,
                                STATUS_TTL_SECONDS, read_status, record_heartbeat)


class _Result:
    def __init__(self, row=None):
        self.row = row

    def fetchone(self):
        return self.row


class _Database:
    def __init__(self):
        self.row = None
        self.queries = []

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def execute(self, query, parameters):
        normalized = " ".join(query.split())
        self.queries.append((normalized, parameters))
        if normalized.startswith("INSERT INTO game_server_status"):
            self.row = (parameters[1], True)
            return _Result()
        if normalized.startswith("SELECT player_count, last_seen >"):
            return _Result(self.row)
        raise AssertionError("Unexpected server-status SQL: " + normalized)


class GameServerStatusTests(unittest.TestCase):
    def setUp(self):
        self.database = _Database()
        self.connect = lambda: self.database

    def test_missing_and_stale_heartbeats_report_offline_without_player_count(self):
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": False, "players": None,
        })
        self.database.row = (2, False)
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": False, "players": None,
        })
        self.assertEqual(self.database.queries[-1][1], (STATUS_TTL_SECONDS, GAME_WORLD_ID))

    def test_fresh_heartbeat_reports_only_server_reported_count(self):
        record_heartbeat(self.connect, GAME_WORLD_ID, 2)
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": True, "players": 2,
        })
        self.assertIn("now()", self.database.queries[0][0])

    def test_world_and_player_count_are_bounded(self):
        for world, count in (("another-world", 0), (GAME_WORLD_ID, -1),
                             (GAME_WORLD_ID, MAX_PLAYERS + 1), (GAME_WORLD_ID, True)):
            with self.subTest(world=world, count=count), self.assertRaises(InvalidGameServerStatusScope):
                record_heartbeat(self.connect, world, count)
        with self.assertRaises(InvalidGameServerStatusScope):
            read_status(self.connect, "another-world")
        self.assertEqual(self.database.queries, [])


if __name__ == "__main__":
    unittest.main()
