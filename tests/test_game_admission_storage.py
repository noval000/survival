"""Storage-contract checks for short-lived, session-bound game tickets."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from admission import GAME_WORLD_ID, hash_ticket
from game_admission import consume_game_ticket, issue_game_ticket


class _Result:
    def __init__(self, row=None):
        self.row = row

    def fetchone(self):
        return self.row


class AdmissionDatabase:
    """SQL-shaped fake for the issuance and conditional consume statements."""

    def __init__(self):
        self.now = 100
        self.sessions = {"live-session": {"account": "player-1", "expires": 200}}
        self.tickets = {}

    def execute(self, query, parameters=()):
        normalized = " ".join(query.split())
        if normalized.startswith("DELETE FROM game_admission_tickets WHERE expires_at <= now()"):
            self.tickets = {digest: ticket for digest, ticket in self.tickets.items()
                            if ticket["expires"] > self.now}
            return _Result()

        if normalized.startswith("SELECT account_id FROM sessions"):
            session_hash, owner = parameters
            session = self.sessions.get(session_hash)
            if session is None or session["account"] != owner or session["expires"] <= self.now:
                return _Result()
            return _Result((session["account"],))

        if normalized.startswith("INSERT INTO game_admission_tickets"):
            digest, account, session_hash, world = parameters
            if digest in self.tickets:
                raise AssertionError("Ticket digest collision must not overwrite an existing ticket")
            self.tickets[digest] = {"account": account, "session": session_hash,
                                    "world": world, "expires": self.now + 45}
            return _Result()

        if normalized.startswith("DELETE FROM game_admission_tickets") and "RETURNING account_id, world_id" in normalized:
            digest, world = parameters
            ticket = self.tickets.get(digest)
            session = self.sessions.get(ticket["session"]) if ticket else None
            if (ticket is None or ticket["world"] != world or ticket["expires"] <= self.now or
                    session is None or session["expires"] <= self.now):
                return _Result()
            del self.tickets[digest]
            return _Result((ticket["account"], ticket["world"]))

        raise AssertionError("Unexpected admission SQL: " + normalized)


class GameAdmissionStorageTests(unittest.TestCase):
    def setUp(self):
        self.db = AdmissionDatabase()
        self.digest = hash_ticket("T" * 48)

    def issue(self, owner="player-1", session_hash="live-session", world=GAME_WORLD_ID):
        return issue_game_ticket(self.db, self.digest, session_hash, owner, world)

    def consume(self, digest=None, world=GAME_WORLD_ID):
        return consume_game_ticket(self.db, digest or self.digest, world)

    def test_issue_stores_only_digest_and_consume_is_single_use(self):
        self.assertEqual(self.issue(), "player-1")
        self.assertIn(self.digest, self.db.tickets)
        self.assertNotIn("T" * 48, self.db.tickets)
        self.assertEqual(self.consume(), ("player-1", GAME_WORLD_ID))
        self.assertIsNone(self.consume())

    def test_issue_rechecks_session_owner_and_expiry(self):
        self.assertIsNone(self.issue(owner="different-player"))
        self.db.sessions["expired-session"] = {"account": "player-1", "expires": self.db.now}
        self.assertIsNone(self.issue(session_hash="expired-session"))
        self.assertEqual(self.db.tickets, {})

    def test_consume_rejects_wrong_world_expired_ticket_and_expired_session(self):
        self.assertEqual(self.issue(), "player-1")
        self.assertIsNone(self.consume(world="Other Island"))
        self.db.now += 45
        self.assertIsNone(self.consume())

        self.assertEqual(self.issue(), "player-1")
        self.db.sessions["live-session"]["expires"] = self.db.now
        self.assertIsNone(self.consume())

    def test_issue_removes_expired_tickets_before_inserting(self):
        self.db.tickets["expired"] = {"account": "player-2", "session": "old",
                                       "world": GAME_WORLD_ID, "expires": self.db.now}
        self.assertEqual(self.issue(), "player-1")
        self.assertNotIn("expired", self.db.tickets)
        self.assertIn(self.digest, self.db.tickets)

    def test_revoked_session_cannot_consume_ticket(self):
        self.assertEqual(self.issue(), "player-1")
        del self.db.sessions["live-session"]
        self.assertIsNone(self.consume())


if __name__ == "__main__":
    unittest.main()
