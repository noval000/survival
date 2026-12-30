"""ASGI integration checks for the player-to-game-server admission contract."""
import asyncio
import hashlib
import json
import os
import sys
import types
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

try:
    import fastapi  # noqa: F401
except ModuleNotFoundError as exception:
    raise unittest.SkipTest("Persistence API requirements are not installed") from exception

# The route tests never enter the database lifespan. Keep psycopg optional in
# this unit-test environment while leaving the production app imports intact.
try:
    import psycopg  # noqa: F401
except ModuleNotFoundError:
    psycopg_stub = types.ModuleType("psycopg")
    psycopg_types_stub = types.ModuleType("psycopg.types")
    psycopg_json_stub = types.ModuleType("psycopg.types.json")
    psycopg_json_stub.Jsonb = lambda value: value
    psycopg_stub.types = psycopg_types_stub
    sys.modules["psycopg"] = psycopg_stub
    sys.modules["psycopg.types"] = psycopg_types_stub
    sys.modules["psycopg.types.json"] = psycopg_json_stub

import app as persistence_app
from admission import GAME_WORLD_ID, SHARED_WORLD_KINDS


class _Result:
    def __init__(self, row=None, rows=None):
        self.row = row
        self.rows = rows

    def fetchone(self):
        return self.row

    def fetchall(self):
        return self.rows


class _AdmissionDatabase:
    """Small SQL-shaped database shared by the real FastAPI route handlers."""

    def __init__(self):
        self.sessions = {}
        self.accounts = {}
        self.tickets = {}
        self.game_status = None
        self.shared_snapshot_kinds = set(SHARED_WORLD_KINDS)
        self.snapshots = {}

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def execute(self, query, parameters=()):
        normalized = " ".join(query.split())
        if normalized.startswith("DELETE FROM game_admission_tickets WHERE expires_at <= now()"):
            return _Result()
        if normalized.startswith("SELECT account_id FROM sessions"):
            session_hash = parameters[0]
            account = self.sessions.get(session_hash)
            return _Result((account,) if account else None)
        if normalized.startswith("INSERT INTO accounts("):
            account_id, username, password_hash = parameters
            if username in self.accounts:
                return _Result()
            self.accounts[username] = (account_id, password_hash)
            return _Result((account_id,))
        if normalized.startswith("SELECT id,password_hash FROM accounts"):
            row = self.accounts.get(parameters[0])
            return _Result((row[0], row[1]) if row else None)
        if normalized.startswith("INSERT INTO sessions(token_hash,account_id)"):
            token_hash, account_id = parameters
            self.sessions[token_hash] = account_id
            return _Result()
        if normalized.startswith("DELETE FROM sessions WHERE token_hash="):
            self.sessions.pop(parameters[0], None)
            return _Result()
        if normalized.startswith("INSERT INTO game_admission_tickets"):
            digest, account, session_hash, world = parameters
            if digest in self.tickets:
                raise AssertionError("Ticket digest collision must not overwrite an existing ticket")
            self.tickets[digest] = {"account": account, "session": session_hash, "world": world}
            return _Result()
        if normalized.startswith("DELETE FROM game_admission_tickets") and "RETURNING account_id, world_id" in normalized:
            digest, world = parameters
            ticket = self.tickets.get(digest)
            session = self.sessions.get(ticket["session"]) if ticket else None
            if ticket is None or ticket["world"] != world or session is None:
                return _Result()
            del self.tickets[digest]
            return _Result((ticket["account"], ticket["world"]))
        if normalized.startswith("SELECT COUNT(DISTINCT kind) FROM game_snapshots"):
            return _Result((len(self.shared_snapshot_kinds.intersection(parameters[2])),))
        if normalized.startswith("SELECT kind, revision, payload FROM game_snapshots"):
            world, owner, kinds = parameters
            return _Result(rows=[(kind, revision, payload)
                                 for (row_world, row_owner, kind), (revision, payload) in self.snapshots.items()
                                 if row_world == world and row_owner == owner and kind in kinds])
        if normalized.startswith("SELECT revision, payload FROM game_snapshots"):
            world, owner, kind = (*parameters, "player") if len(parameters) == 2 else parameters
            return _Result(self.snapshots.get((world, owner, kind)))
        if normalized.startswith("INSERT INTO game_snapshots") and "SELECT %s,%s,'player',revision,payload" in normalized:
            target_world, owner, source_world, source_owner = parameters
            source = self.snapshots.get((source_world, source_owner, "player"))
            target_key = (target_world, owner, "player")
            if source is None or target_key in self.snapshots:
                return _Result()
            self.snapshots[target_key] = source
            return _Result((source[0],))
        if normalized.startswith("SELECT revision FROM game_snapshots"):
            world, owner = parameters
            row = self.snapshots.get((world, owner, "player"))
            return _Result((row[0],) if row else None)
        if normalized.startswith("UPDATE game_snapshots SET payload="):
            payload, world, owner, kind, revision = parameters
            key = (world, owner, kind)
            current = self.snapshots.get(key)
            if current is None or current[0] != revision:
                return _Result()
            self.snapshots[key] = (revision + 1, payload)
            return _Result((revision + 1,))
        if normalized.startswith("INSERT INTO game_server_status"):
            world_id, player_count, game_port = parameters
            self.game_status = {"world_id": world_id, "player_count": player_count,
                               "game_port": game_port}
            return _Result()
        if normalized.startswith("SELECT player_count, last_seen >"):
            if self.game_status is None:
                return _Result()
            return _Result((self.game_status["player_count"], True, self.game_status["game_port"]))
        if normalized.startswith("SELECT password_hash FROM accounts WHERE id="):
            owner = parameters[0]
            for account_id, password_hash in self.accounts.values():
                if str(account_id) == owner:
                    return _Result((password_hash,))
            return _Result()
        if normalized.startswith("UPDATE accounts SET password_hash="):
            new_digest, owner = parameters
            for username, (account_id, _password_hash) in self.accounts.items():
                if str(account_id) == owner:
                    self.accounts[username] = (account_id, new_digest)
                    return _Result()
            return _Result()
        if normalized.startswith("DELETE FROM sessions WHERE account_id="):
            owner = parameters[0]
            self.sessions = {h: a for h, a in self.sessions.items() if str(a) != owner}
            return _Result()
        raise AssertionError("Unexpected admission SQL: " + normalized)


class GameAdmissionApiTests(unittest.TestCase):
    def setUp(self):
        self.db = _AdmissionDatabase()
        self.token = "player-session-token-for-api-test"
        self.owner = "2e7d9365-8ac6-4d86-becd-a63a8ee0bb11"
        self.session_hash = hashlib.sha256(self.token.encode()).hexdigest()
        self.db.sessions[self.session_hash] = self.owner
        self.server_key = "test-server-key-that-is-at-least-thirty-two-bytes"
        self.environment = {
            "DEV_TOKEN": os.environ.get("DEV_TOKEN"),
            "GAME_SERVER_SHARED_SECRET": os.environ.get("GAME_SERVER_SHARED_SECRET"),
        }
        os.environ["DEV_TOKEN"] = "test-dev-token"
        os.environ["GAME_SERVER_SHARED_SECRET"] = self.server_key
        self.original_connect = persistence_app.connect
        persistence_app.connect = lambda: self.db

    def tearDown(self):
        persistence_app.connect = self.original_connect
        for key, value in self.environment.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value

    def request(self, method, path, body=None, headers=(), scheme="https"):
        if body is not None:
            headers = [*headers, (b"content-type", b"application/json")]
        payload = b"" if body is None else json.dumps(body).encode()
        sent = []
        delivered = False

        async def receive():
            nonlocal delivered
            if delivered:
                return {"type": "http.disconnect"}
            delivered = True
            return {"type": "http.request", "body": payload, "more_body": False}

        async def send(message):
            sent.append(message)

        scope = {
            "type": "http", "asgi": {"version": "3.0"}, "http_version": "1.1",
            "method": method, "scheme": scheme, "path": path, "raw_path": path.encode(),
            "query_string": b"", "root_path": "", "headers": list(headers),
            "client": ("127.0.0.1", 12345), "server": ("test", 443 if scheme == "https" else 80),
        }
        asyncio.run(persistence_app.app(scope, receive, send))
        response = sent[0]
        if scheme == "https":
            self.assertIn((b"cache-control", b"no-store"), response["headers"])
        response_body = next(item["body"] for item in sent if item["type"] == "http.response.body")
        return response["status"], json.loads(response_body or b"{}")

    def test_account_privacy_and_guest_access(self):
        for path in ("/v2/register", "/v2/login"):
            body = {"username": "abc", "password": "short"}
            status, response = self.request("POST", path, body)
            self.assertEqual(status, 422)
            self.assertNotIn("short", str(response))
            self.assertEqual(self.request("POST", path, body, scheme="http")[0], 426)
        for method, path in (("GET", "/v2/game-server/island-39/status"), ("POST", "/v2/game-ticket")):
            for headers in ([], [(b"authorization", b"Bearer expired")]):
                self.assertEqual(self.request(method, path, headers=headers)[0], 401)

    def test_authenticated_profile_migration_is_https_account_scoped_and_non_destructive(self):
        source_key = ("sandbox-01", self.owner, "player")
        target_key = (GAME_WORLD_ID, self.owner, "player")
        payload = {"version": 2, "counts": [4, 6]}
        self.db.snapshots[source_key] = (5, payload)
        headers = [(b"authorization", ("Bearer " + self.token).encode())]

        status, response = self.request("POST", "/v2/player-profile/migrate-island-39",
                                        headers=headers, scheme="http")
        self.assertEqual(status, 426)

        status, response = self.request("POST", "/v2/player-profile/migrate-island-39",
                                        headers=headers)
        self.assertEqual(status, 200)
        self.assertEqual(response, {"status": "migrated", "revision": 5})
        self.assertEqual(self.db.snapshots[source_key], (5, payload))
        self.assertEqual(self.db.snapshots[target_key], (5, payload))

        self.db.snapshots[target_key] = (6, {"version": 2, "counts": [99]})
        status, response = self.request("POST", "/v2/player-profile/migrate-island-39",
                                        headers=headers)
        self.assertEqual(status, 200)
        self.assertEqual(response, {"status": "target_exists", "revision": 6})
        self.assertEqual(self.db.snapshots[target_key], (6, {"version": 2, "counts": [99]}))
        self.assertEqual(self.db.snapshots[source_key], (5, payload))

    def test_registration_login_session_logout_and_ticket_revocation(self):
        credentials = {"username": "survivor_01", "password": "correct-horse-battery"}
        status, registered = self.request("POST", "/v2/register", credentials)
        self.assertEqual(status, 201)
        self.assertEqual(registered["player_id"], str(self.db.accounts["survivor_01"][0]))
        self.assertTrue(registered["token"])

        auth = [(b"authorization", ("Bearer " + registered["token"]).encode())]
        status, session = self.request("GET", "/v2/session", headers=auth)
        self.assertEqual(status, 200)
        self.assertEqual(session["player_id"], registered["player_id"])

        status, _ = self.request("POST", "/v2/register", credentials)
        self.assertEqual(status, 409)
        status, logged_in = self.request("POST", "/v2/login", credentials)
        self.assertEqual(status, 200)
        self.assertEqual(logged_in["player_id"], registered["player_id"])
        login_auth = [(b"authorization", ("Bearer " + logged_in["token"]).encode())]
        status, login_session = self.request("GET", "/v2/session", headers=login_auth)
        self.assertEqual(status, 200)
        self.assertEqual(login_session["player_id"], registered["player_id"])
        status, _ = self.request("POST", "/v2/login", {
            "username": credentials["username"], "password": "incorrect-password"})
        self.assertEqual(status, 401)

        status, issued = self.request("POST", "/v2/game-ticket", {}, headers=login_auth)
        self.assertEqual(status, 200)
        status, registration_issued = self.request("POST", "/v2/game-ticket", {}, headers=auth)
        self.assertEqual(status, 200)
        status, _ = self.request("DELETE", "/v2/session", headers=login_auth)
        self.assertEqual(status, 204)
        status, _ = self.request("GET", "/v2/session", headers=login_auth)
        self.assertEqual(status, 401)
        status, still_active = self.request("GET", "/v2/session", headers=auth)
        self.assertEqual(status, 200)
        self.assertEqual(still_active["player_id"], registered["player_id"])
        server_auth = [(b"x-game-server-key", self.server_key.encode())]
        status, _ = self.request("POST", "/internal/v2/game-ticket/consume",
                                 {"ticket": issued["ticket"]}, headers=server_auth)
        self.assertEqual(status, 401)
        status, admitted = self.request("POST", "/internal/v2/game-ticket/consume",
                                        {"ticket": registration_issued["ticket"]}, headers=server_auth)
        self.assertEqual(status, 200)
        self.assertEqual(admitted, {"player_id": registered["player_id"], "world_id": GAME_WORLD_ID})
        status, _ = self.request("POST", "/internal/v2/game-ticket/consume",
                                 {"ticket": registration_issued["ticket"]}, headers=server_auth)
        self.assertEqual(status, 401)

    def test_password_change_revokes_all_sessions_and_allows_re_login(self):
        credentials = {"username": "survivor_pw", "password": "first-password-123"}
        status, registered = self.request("POST", "/v2/register", credentials)
        self.assertEqual(status, 201)
        auth = [(b"authorization", ("Bearer " + registered["token"]).encode())]

        status, second = self.request("POST", "/v2/login", credentials)
        self.assertEqual(status, 200)
        second_auth = [(b"authorization", ("Bearer " + second["token"]).encode())]

        status, _ = self.request("PUT", "/v2/password",
                                 {"current_password": "wrong-password",
                                  "new_password": "new-password-123"}, headers=auth)
        self.assertEqual(status, 401)

        status, _ = self.request("PUT", "/v2/password",
                                 {"current_password": "first-password-123",
                                  "new_password": "new-password-123"}, headers=auth)
        self.assertEqual(status, 204)

        status, _ = self.request("GET", "/v2/session", headers=auth)
        self.assertEqual(status, 401)
        status, _ = self.request("GET", "/v2/session", headers=second_auth)
        self.assertEqual(status, 401)

        status, _ = self.request("POST", "/v2/login", credentials)
        self.assertEqual(status, 401)
        status, relogin = self.request("POST", "/v2/login",
                                       {"username": credentials["username"],
                                        "password": "new-password-123"})
        self.assertEqual(status, 200)
        self.assertEqual(relogin["player_id"], registered["player_id"])

    def test_ticket_requires_valid_player_session_and_https(self):
        status, _ = self.request("POST", "/v2/game-ticket", {}, scheme="http",
                                 headers=[(b"authorization", ("Bearer " + self.token).encode())])
        self.assertEqual(status, 426)

        status, _ = self.request("POST", "/v2/game-ticket", {}, headers=[
            (b"authorization", b"Bearer expired-session")])
        self.assertEqual(status, 401)

        status, ticket = self.request("POST", "/v2/game-ticket", {}, headers=[
            (b"authorization", ("Bearer " + self.token).encode())])
        self.assertEqual(status, 200)
        self.assertEqual(ticket["world_id"], GAME_WORLD_ID)
        self.assertEqual(ticket["expires_in"], 45)
        self.assertEqual(len(ticket["ticket"]), 43)
        self.assertNotIn(ticket["ticket"], json.dumps(self.db.tickets))

    def test_game_server_key_and_ticket_are_single_use(self):
        status, issued = self.request("POST", "/v2/game-ticket", {}, headers=[
            (b"authorization", ("Bearer " + self.token).encode())])
        self.assertEqual(status, 200)
        body = {"ticket": issued["ticket"]}

        status, _ = self.request("POST", "/internal/v2/game-ticket/consume", body,
                                 headers=[(b"x-game-server-key", b"wrong-server-key")])
        self.assertEqual(status, 401)

        status, _ = self.request("POST", "/internal/v2/game-ticket/consume", {"ticket": "short"},
                                 headers=[(b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 422)

        status, consumed = self.request("POST", "/internal/v2/game-ticket/consume", body,
                                        headers=[(b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 200)
        self.assertEqual(consumed, {"player_id": self.owner, "world_id": GAME_WORLD_ID})

        status, _ = self.request("POST", "/internal/v2/game-ticket/consume", body,
                                 headers=[(b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 401)

    def test_shared_world_snapshots_require_https_and_server_key(self):
        endpoints = (
            ("GET", "/internal/v2/world/Island 39/buildings", None),
            ("GET", "/internal/v2/world/Island 39", None),
            ("PUT", "/internal/v2/world/Island 39/buildings",
             {"revision": 1, "payload": {"version": 2, "pieces": []}}),
        )
        original_connect = persistence_app.connect
        persistence_app.connect = lambda: self.fail("insecure request reached the database")
        try:
            for method, path, body in endpoints:
                with self.subTest(method=method):
                    status, payload = self.request(method, path, body, scheme="http", headers=[
                        (b"x-game-server-key", self.server_key.encode())])
                    self.assertEqual(status, 426)
                    self.assertEqual(payload["detail"], "HTTPS required")

                    status, _ = self.request(method, path, body, headers=[
                        (b"x-game-server-key", b"wrong-server-key")])
                    self.assertEqual(status, 401)
        finally:
            persistence_app.connect = original_connect

    def test_world_bundle_endpoint_is_https_server_key_only_and_fail_closed_when_incomplete(self):
        path = "/internal/v2/world/Island 39"
        status, payload = self.request("GET", path, scheme="http", headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 426)
        self.assertEqual(payload["detail"], "HTTPS required")

        status, _ = self.request("GET", path, headers=[(b"x-game-server-key", b"wrong")])
        self.assertEqual(status, 401)

        status, payload = self.request("GET", path, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 404)
        self.assertEqual(payload["detail"], "Complete world snapshot set not found")

    def test_single_world_snapshot_endpoint_rejects_invalid_stored_payload(self):
        path = "/internal/v2/world/Island 39/resources"
        owner = "__server_world__"
        self.db.snapshots[(GAME_WORLD_ID, owner, "resources")] = (
            1, {"scene": "SampleScene", "nodes": []})
        status, response = self.request("GET", path, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual((status, response["detail"]), (503, "Stored world snapshot is invalid"))

    @staticmethod
    def world_payloads():
        return {
            "buildings": {"version": 2, "pieces": [{
                "kind": 0, "rotation": 0, "tier": 1, "health": 250,
                "decayFraction": 0, "position": {"x": 1, "y": 0, "z": 1}, "open": False}]},
            "resources": {"scene": "Island 39", "nodes": []},
            "drops": {"scene": "Island 39", "drops": [{
                "id": "00000000000000000000000000000001", "kind": 1, "count": 2,
                "durability": 0, "expiresAt": 2_000_000_000,
                "position": {"x": 1, "y": 0, "z": 1},
                "rotation": {"x": 0, "y": 0, "z": 0, "w": 1}}]},
            "stations": {"stations": [], "claimUpgrade1": True, "claimToggle1": True,
                          "claimLock1": True, "claimPlace1": True, "claimTransfer1": True,
                          "furnaceTransfer1": True, "boxPut1": True, "boxIdentity1": True,
                          "boxLock1": True, "boxToggle1": True, "boxUpgrade1": True},
        }

    def test_world_bundle_cas_is_https_server_key_only_and_atomic_on_conflict(self):
        path = "/internal/v2/world/Island 39"
        payloads = self.world_payloads()
        owner = "__server_world__"
        self.db.snapshots = {
            (GAME_WORLD_ID, owner, kind): (1, payload)
            for kind, payload in payloads.items()
        }
        changed = dict(payloads)
        changed["resources"] = {"scene": "Island 39", "nodes": [
            {"id": "oak-1", "remaining": 1, "respawnAt": 0}]}
        body = {"snapshots": {kind: {"revision": 1, "payload": payload}
                              for kind, payload in changed.items()}}

        status, response = self.request("PUT", path, body, scheme="http", headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual((status, response["detail"]), (426, "HTTPS required"))
        status, _ = self.request("PUT", path, body, headers=[(b"x-game-server-key", b"wrong")])
        self.assertEqual(status, 401)

        invalid = json.loads(json.dumps(body))
        invalid["snapshots"]["resources"]["revision"] = True
        status, response = self.request("PUT", path, invalid, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 422)

        stale = json.loads(json.dumps(body))
        stale["snapshots"]["drops"]["revision"] = 2
        before = dict(self.db.snapshots)
        status, response = self.request("PUT", path, stale, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual((status, response["detail"]), (409, "World snapshot revision conflict"))
        self.assertEqual(self.db.snapshots, before)

        status, response = self.request("PUT", path, body, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        expected = {"revisions": {kind: 2 for kind in payloads}}
        self.assertEqual((status, response), (200, expected))
        status, response = self.request("PUT", path, body, headers=[
            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual((status, response), (200, expected))
        self.assertEqual({kind: value[0] for (_, _, kind), value in self.db.snapshots.items()},
                         {kind: 2 for kind in payloads})

    def test_gameplay_heartbeat_requires_server_key_and_https(self):
        status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                 {"player_count": 2, "server_mode": "dedicated", "game_port": 7777}, scheme="http", headers=[
                                     (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 426)

        status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                 {"player_count": 2, "server_mode": "dedicated", "game_port": 7777},
                                 headers=[(b"x-game-server-key", b"wrong")])
        self.assertEqual(status, 401)

        status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                 {"player_count": 65, "server_mode": "dedicated", "game_port": 7777}, headers=[
                                     (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 422)

        for invalid_port in (0, 65536, True):
            status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                     {"player_count": 2, "server_mode": "dedicated",
                                      "game_port": invalid_port}, headers=[
                                         (b"x-game-server-key", self.server_key.encode())])
            self.assertEqual(status, 422)

        status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                 {"player_count": 2, "server_mode": "host", "game_port": 7777}, headers=[
                                     (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 422)

        self.db.shared_snapshot_kinds.clear()
        status, _ = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                 {"player_count": 2, "server_mode": "dedicated", "game_port": 7777}, headers=[
                                     (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 503)
        self.assertIsNone(self.db.game_status)
        self.db.shared_snapshot_kinds.update(SHARED_WORLD_KINDS)
        self.db.snapshots = {(GAME_WORLD_ID, "__server_world__", kind): (1, payload)
                             for kind, payload in self.world_payloads().items()}

        status, accepted = self.request("PUT", "/internal/v2/game-server/island-39/heartbeat",
                                        {"player_count": 2, "server_mode": "dedicated", "game_port": 7788}, headers=[
                                            (b"x-game-server-key", self.server_key.encode())])
        self.assertEqual(status, 200)
        self.assertEqual(accepted, {"accepted": True, "world_id": GAME_WORLD_ID})

        status, public = self.request("GET", "/v2/game-server/island-39/status",
                                     headers=[(b"authorization", ("Bearer " + self.token).encode())])
        self.assertEqual(status, 200)
        self.assertEqual(public, {"world_id": GAME_WORLD_ID, "online": True, "players": 2,
                                  "players_known": True,
                                  "host": "island39.local", "port": 7788})


    def test_public_game_endpoint_rejects_invalid_server_configuration(self):
        original_host = os.environ.get("ISLAND39_GAME_HOST")
        original_port = os.environ.get("ISLAND39_GAME_PORT")
        try:
            os.environ["ISLAND39_GAME_HOST"] = "bad..local"
            os.environ["ISLAND39_GAME_PORT"] = "7777"
            status, _ = self.request("GET", "/v2/game-server/island-39/status",
                                     headers=[(b"authorization", ("Bearer " + self.token).encode())])
            self.assertEqual(status, 503)
            os.environ["ISLAND39_GAME_HOST"] = "island39.local"
            os.environ["ISLAND39_GAME_PORT"] = "7777;invalid"
            status, _ = self.request("GET", "/v2/game-server/island-39/status",
                                     headers=[(b"authorization", ("Bearer " + self.token).encode())])
            self.assertEqual(status, 503)
        finally:
            if original_host is None:
                os.environ.pop("ISLAND39_GAME_HOST", None)
            else:
                os.environ["ISLAND39_GAME_HOST"] = original_host
            if original_port is None:
                os.environ.pop("ISLAND39_GAME_PORT", None)
            else:
                os.environ["ISLAND39_GAME_PORT"] = original_port


if __name__ == "__main__":
    unittest.main()
