"""Short-lived public status for the authoritative Island 39 game process."""

from admission import GAME_WORLD_ID

STATUS_TTL_SECONDS = 20
MAX_PLAYERS = 64


class InvalidGameServerStatusScope(Exception):
    """The status protocol is intentionally limited to the configured world."""


def record_heartbeat(connect, world_id, player_count):
    if world_id != GAME_WORLD_ID or not isinstance(player_count, int) or isinstance(player_count, bool) or not 0 <= player_count <= MAX_PLAYERS:
        raise InvalidGameServerStatusScope()

    with connect() as db:
        db.execute(
            """INSERT INTO game_server_status(world_id, player_count, last_seen)
               VALUES (%s, %s, now())
               ON CONFLICT (world_id) DO UPDATE
               SET player_count=EXCLUDED.player_count, last_seen=now()""",
            (GAME_WORLD_ID, player_count),
        )


def read_status(connect, world_id):
    if world_id != GAME_WORLD_ID:
        raise InvalidGameServerStatusScope()

    with connect() as db:
        row = db.execute(
            """SELECT player_count, last_seen > now() - (%s * interval '1 second')
               FROM game_server_status WHERE world_id=%s""",
            (STATUS_TTL_SECONDS, GAME_WORLD_ID),
        ).fetchone()

    if row is None or not row[1]:
        return {"world_id": GAME_WORLD_ID, "online": False, "players": None}
    return {"world_id": GAME_WORLD_ID, "online": True, "players": row[0]}
