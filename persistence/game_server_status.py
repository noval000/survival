"""Short-lived public status for the authoritative Island 39 game process."""

import ipaddress
import os

from admission import GAME_WORLD_ID, SERVER_WORLD_OWNER, SHARED_WORLD_KINDS
from world_snapshots import InvalidWorldSnapshotPayload, validate_stored_server_world_snapshot

STATUS_TTL_SECONDS = 20
MAX_PLAYERS = 64
DEFAULT_GAME_HOST = "island39.local"
DEFAULT_GAME_PORT = 7777


class InvalidGameServerStatusScope(Exception):
    """The status protocol is intentionally limited to the configured world."""


class GameWorldNotReady(Exception):
    """The gameplay process cannot publish online without four valid snapshots."""


def _read_ready_snapshots(db):
    rows = db.execute(
        """SELECT kind, revision, payload FROM game_snapshots
           WHERE world_id=%s AND owner_id=%s AND kind=ANY(%s)""",
        (GAME_WORLD_ID, SERVER_WORLD_OWNER, sorted(SHARED_WORLD_KINDS)),
    ).fetchall()
    if len(rows) != len(SHARED_WORLD_KINDS):
        return False
    found = set()
    try:
        for kind, revision, payload in rows:
            if kind in found or kind not in SHARED_WORLD_KINDS:
                return False
            validate_stored_server_world_snapshot(GAME_WORLD_ID, kind, revision, payload)
            found.add(kind)
    except InvalidWorldSnapshotPayload:
        return False
    return found == SHARED_WORLD_KINDS


def record_heartbeat(connect, world_id, player_count, server_mode, game_port):
    if world_id != GAME_WORLD_ID or server_mode != "dedicated" or \
            not isinstance(player_count, int) or isinstance(player_count, bool) or \
            not 0 <= player_count <= MAX_PLAYERS or \
            not isinstance(game_port, int) or isinstance(game_port, bool) or \
            not 1 <= game_port <= 65535:
        raise InvalidGameServerStatusScope()

    with connect() as db:
        if not _read_ready_snapshots(db):
            raise GameWorldNotReady()
        db.execute(
            """INSERT INTO game_server_status(world_id, player_count, game_port, last_seen)
               VALUES (%s, %s, %s, now())
               ON CONFLICT (world_id) DO UPDATE
               SET player_count=EXCLUDED.player_count, game_port=EXCLUDED.game_port,
                   last_seen=now()""",
            (GAME_WORLD_ID, player_count, game_port),
        )


def read_status(connect, world_id, endpoint=None):
    if world_id != GAME_WORLD_ID:
        raise InvalidGameServerStatusScope()

    with connect() as db:
        row = db.execute(
            """SELECT player_count,
                      last_seen > now() - (%s * interval '1 second') AND last_seen <= now(),
                      game_port
               FROM game_server_status WHERE world_id=%s""",
            (STATUS_TTL_SECONDS, GAME_WORLD_ID),
        ).fetchone()
        snapshots_ready = _read_ready_snapshots(db)

    endpoint = configured_endpoint() if endpoint is None else configured_endpoint(endpoint["host"], endpoint["port"])
    if row is None or not row[1] or not snapshots_ready:
        return {"world_id": GAME_WORLD_ID, "online": False, "players": None,
                "players_known": False, **endpoint}
    live_endpoint = configured_endpoint(endpoint["host"], row[2])
    return {"world_id": GAME_WORLD_ID, "online": True, "players": row[0],
            "players_known": True, **live_endpoint}


def configured_endpoint(host=DEFAULT_GAME_HOST, port=DEFAULT_GAME_PORT):
    """Validate the public gameplay endpoint advertised to authenticated clients."""
    if not isinstance(host, str) or not host or len(host) > 253:
        raise InvalidGameServerStatusScope()
    # Unity pins the gameplay transport certificate to this exact Bonjour
    # identity. Advertising another syntactically valid host would make the
    # catalog report a usable endpoint that every current mobile client rejects.
    if host.rstrip(".").casefold() != DEFAULT_GAME_HOST.casefold():
        raise InvalidGameServerStatusScope()
    labels = host.rstrip(".").split(".")
    if any(not label or len(label) > 63 or label[0] == "-" or label[-1] == "-" or
           any(not (character.isascii() and (character.isalnum() or character == "-"))
               for character in label) for label in labels):
        raise InvalidGameServerStatusScope()
    if all(character.isdigit() or character == "." for character in host):
        try:
            ipaddress.ip_address(host)
        except ValueError:
            raise InvalidGameServerStatusScope() from None
    if not isinstance(port, int) or isinstance(port, bool) or not 1 <= port <= 65535:
        raise InvalidGameServerStatusScope()
    return {"host": host.rstrip("."), "port": port}


def configured_endpoint_from_environment(environ=None):
    values = os.environ if environ is None else environ
    host = values.get("ISLAND39_GAME_HOST", DEFAULT_GAME_HOST)
    raw_port = values.get("ISLAND39_GAME_PORT", str(DEFAULT_GAME_PORT))
    if not isinstance(raw_port, str) or not raw_port.isascii() or not raw_port.isdecimal():
        raise InvalidGameServerStatusScope()
    return configured_endpoint(host, int(raw_port))
