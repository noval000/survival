"""Database operations for the server-owned Island 39 world snapshots."""
from admission import GAME_WORLD_ID, SERVER_WORLD_OWNER, is_shared_world_scope


class WorldSnapshotError(Exception):
    """Base class for expected shared-world snapshot failures."""


class WorldSnapshotNotFound(WorldSnapshotError):
    pass


class WorldSnapshotConflict(WorldSnapshotError):
    pass


class InvalidWorldSnapshotScope(WorldSnapshotError):
    pass


def load_server_world(connect, world_id, kind):
    """Read only the server owner row for the one shared Island 39 world."""
    if not is_shared_world_scope(world_id, kind):
        raise InvalidWorldSnapshotScope()

    with connect() as db:
        row = db.execute(
            "SELECT revision, payload FROM game_snapshots WHERE world_id=%s AND owner_id=%s AND kind=%s",
            (GAME_WORLD_ID, SERVER_WORLD_OWNER, kind),
        ).fetchone()
    if row is None:
        raise WorldSnapshotNotFound()
    return {"revision": row[0], "payload": row[1]}


def save_server_world(connect, jsonb, world_id, kind, revision, payload):
    """Create once at revision zero or update only the caller's current revision."""
    if not is_shared_world_scope(world_id, kind):
        raise InvalidWorldSnapshotScope()

    with connect() as db:
        if revision == 0:
            row = db.execute(
                """INSERT INTO game_snapshots(world_id,owner_id,kind,payload)
                   VALUES (%s,%s,%s,%s) ON CONFLICT DO NOTHING RETURNING revision""",
                (GAME_WORLD_ID, SERVER_WORLD_OWNER, kind, jsonb(payload)),
            ).fetchone()
        else:
            row = db.execute(
                """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
                   WHERE world_id=%s AND owner_id=%s AND kind=%s AND revision=%s
                   RETURNING revision""",
                (jsonb(payload), GAME_WORLD_ID, SERVER_WORLD_OWNER, kind, revision),
            ).fetchone()
    if row is None:
        raise WorldSnapshotConflict()
    return {"revision": row[0]}
