"""Tests for the stdlib-only admission ticket primitives."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import (GAME_TICKET_TTL_SECONDS, GAME_WORLD_ID, create_ticket,
                      hash_ticket, is_server_key_valid, is_shared_world_scope)


class AdmissionTicketTests(unittest.TestCase):
    def test_ticket_is_random_and_only_its_digest_is_stored(self):
        first, first_digest = create_ticket()
        second, second_digest = create_ticket()

        self.assertNotEqual(first, second)
        self.assertEqual(len(first), 43)
        self.assertEqual(len(first_digest), 64)
        self.assertEqual(hash_ticket(first), first_digest)
        self.assertNotEqual(first, first_digest)

    def test_admission_is_limited_to_the_existing_island_and_short_lifetime(self):
        self.assertEqual(GAME_WORLD_ID, "Island 39")
        self.assertEqual(GAME_TICKET_TTL_SECONDS, 45)

    def test_server_secret_fails_closed_when_missing_or_short(self):
        self.assertFalse(is_server_key_valid("", ""))
        self.assertFalse(is_server_key_valid("short", "short"))
        self.assertFalse(is_server_key_valid("x" * 32, "y" * 32))
        self.assertTrue(is_server_key_valid("x" * 32, "x" * 32))

    def test_server_snapshot_scope_is_limited_to_shared_island_state(self):
        for kind in ("buildings", "stations", "resources", "drops"):
            self.assertTrue(is_shared_world_scope(GAME_WORLD_ID, kind))
        for world, kind in (("test-island", "buildings"), ("sandbox-01", "drops"),
                            (GAME_WORLD_ID, "player"), (GAME_WORLD_ID, "unknown")):
            self.assertFalse(is_shared_world_scope(world, kind))


if __name__ == "__main__":
    unittest.main()
