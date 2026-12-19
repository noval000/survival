"""Dependency-free checks for the Island 39 gameplay heartbeat contract."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import GAME_WORLD_ID
from game_server_status import (GameWorldNotReady, InvalidGameServerStatusScope, MAX_PLAYERS,
                                STATUS_TTL_SECONDS, configured_endpoint,
                                configured_endpoint_from_environment, read_status,
                                record_heartbeat)


class _Result:
    def __init__(self, row=None, rows=None):
        self.row = row
        self.rows = rows

    def fetchone(self):
        return self.row

    def fetchall(self):
        return self.rows


class _Database:
    def __init__(self):
        self.row = None
        self.queries = []
        self.snapshots = {
            "buildings": (1, {"version": 2, "pieces": []}),
            "stations": (1, {"stations": [], "claimUpgrade1": False, "claimToggle1": False,
                "claimLock1": False, "claimPlace1": False, "claimTransfer1": False,
                "furnaceTransfer1": False, "boxPut1": False, "boxIdentity1": False,
                "boxLock1": False, "boxToggle1": False, "boxUpgrade1": False}),
            "resources": (1, {"scene": "Island 39", "nodes": []}),
            "drops": (1, {"scene": "Island 39", "drops": []}),
        }

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def execute(self, query, parameters):
        normalized = " ".join(query.split())
        self.queries.append((normalized, parameters))
        if normalized.startswith("SELECT kind, revision, payload FROM game_snapshots"):
            return _Result(rows=[(kind, revision, payload)
                                 for kind, (revision, payload) in self.snapshots.items()
                                 if kind in parameters[2]])
        if normalized.startswith("INSERT INTO game_server_status"):
            self.row = (parameters[1], True, parameters[2])
            return _Result()
        if normalized.startswith("SELECT player_count,"):
            return _Result(self.row)
        raise AssertionError("Unexpected server-status SQL: " + normalized)


class GameServerStatusTests(unittest.TestCase):
    def setUp(self):
        self.database = _Database()
        self.connect = lambda: self.database

    def test_missing_and_stale_heartbeats_report_offline_without_player_count(self):
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": False, "players": None, "players_known": False,
            "host": "island39.local", "port": 7777,
        })
        self.database.row = (2, False, 7788)
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": False, "players": None, "players_known": False,
            "host": "island39.local", "port": 7777,
        })
        self.assertEqual(self.database.queries[0][1], (STATUS_TTL_SECONDS, GAME_WORLD_ID))

    def test_future_heartbeat_is_not_reported_online(self):
        self.database.row = (2, False, 7788)
        status = read_status(self.connect, GAME_WORLD_ID)
        query = self.database.queries[0][0]
        self.assertIn("last_seen <= now()", query)
        self.assertFalse(status["online"])
        self.assertIsNone(status["players"])
        self.assertFalse(status["players_known"])

    def test_fresh_heartbeat_reports_only_server_reported_count(self):
        record_heartbeat(self.connect, GAME_WORLD_ID, 2, "dedicated", 7788)
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID), {
            "world_id": GAME_WORLD_ID, "online": True, "players": 2, "players_known": True,
            "host": "island39.local", "port": 7788,
        })
        self.assertIn("now()", self.database.queries[2][0])
        self.assertEqual(self.database.queries[0][1][0:2], (GAME_WORLD_ID, "__server_world__"))

    def test_heartbeat_is_rejected_until_all_four_shared_snapshots_exist(self):
        self.database.snapshots.pop("drops")
        with self.assertRaises(GameWorldNotReady):
            record_heartbeat(self.connect, GAME_WORLD_ID, 0, "dedicated", 7777)
        self.assertIsNone(self.database.row)
        self.assertEqual(len(self.database.queries), 1)

        self.database.snapshots["drops"] = {
            "drops": (1, {"scene": "Island 39", "drops": []})
        }["drops"]
        record_heartbeat(self.connect, GAME_WORLD_ID, 0, "dedicated", 7777)
        self.assertIsNotNone(self.database.row)

    def test_heartbeat_and_public_status_reject_unreadable_snapshots(self):
        invalid = (
            ("buildings", (0, {"version": 2, "pieces": []})),
            ("buildings", (1, {"version": 1, "pieces": []})),
            ("resources", (1, {"scene": "SampleScene", "nodes": []})),
            ("drops", (1, {"scene": "Island 39", "drops": [{"id": "bad"}]})),
            ("stations", (1, {"stations": []})),
        )
        for kind, snapshot in invalid:
            with self.subTest(kind=kind, snapshot=snapshot):
                self.database.snapshots = _Database().snapshots
                self.database.snapshots[kind] = snapshot
                with self.assertRaises(GameWorldNotReady):
                    record_heartbeat(self.connect, GAME_WORLD_ID, 0, "dedicated", 7777)
                self.database.row = (2, True, 7777)
                status = read_status(self.connect, GAME_WORLD_ID)
                self.assertFalse(status["online"])
                self.assertFalse(status["players_known"])

    def test_world_and_player_count_are_bounded(self):
        for world, count, mode, port in (("another-world", 0, "dedicated", 7777),
                                   (GAME_WORLD_ID, -1, "dedicated", 7777),
                                   (GAME_WORLD_ID, MAX_PLAYERS + 1, "dedicated", 7777),
                                   (GAME_WORLD_ID, True, "dedicated", 7777),
                                   (GAME_WORLD_ID, 2, "host", 7777),
                                   (GAME_WORLD_ID, 2, "dedicated", 0),
                                   (GAME_WORLD_ID, 2, "dedicated", 65536),
                                   (GAME_WORLD_ID, 2, "dedicated", True),
                                   (GAME_WORLD_ID, 2, "" , 7777)):
            with self.subTest(world=world, count=count, mode=mode, port=port), \
                    self.assertRaises(InvalidGameServerStatusScope):
                record_heartbeat(self.connect, world, count, mode, port)
        with self.assertRaises(InvalidGameServerStatusScope):
            read_status(self.connect, "another-world")
        self.assertEqual(self.database.queries, [])

    def test_gameplay_endpoint_is_validated_and_returned_for_online_and_offline(self):
        endpoint = configured_endpoint("island39.local", 7788)
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID, endpoint)["host"], "island39.local")
        self.assertEqual(read_status(self.connect, GAME_WORLD_ID, endpoint)["port"], 7788)
        for host, port in (("bad..local", 7777), ("https://host", 7777), ("-bad.local", 7777),
                           ("other-host.local", 7777), ("192.168.0.121", 7777),
                           ("999.999.999.999", 7777),
                           ("island39.local", 0), ("island39.local", 65536),
                           ("island39.local", True)):
            with self.subTest(host=host, port=port), self.assertRaises(InvalidGameServerStatusScope):
                configured_endpoint(host, port)

    def test_endpoint_environment_defaults_and_rejects_malformed_port(self):
        self.assertEqual(configured_endpoint_from_environment({}), {
            "host": "island39.local", "port": 7777,
        })
        self.assertEqual(configured_endpoint_from_environment({
            "ISLAND39_GAME_HOST": "island39.local", "ISLAND39_GAME_PORT": "7788",
        }), {"host": "island39.local", "port": 7788})
        self.assertEqual(configured_endpoint_from_environment({
            "ISLAND39_GAME_HOST": "Island39.Local.", "ISLAND39_GAME_PORT": "7788",
        }), {"host": "Island39.Local", "port": 7788})
        with self.assertRaises(InvalidGameServerStatusScope):
            configured_endpoint_from_environment({"ISLAND39_GAME_HOST": "192.168.0.121"})
        for port in ("", "0", "65536", "7777;bad", "٧٧٧٧"):
            with self.subTest(port=port), self.assertRaises(InvalidGameServerStatusScope):
                configured_endpoint_from_environment({"ISLAND39_GAME_PORT": port})


if __name__ == "__main__":
    unittest.main()
