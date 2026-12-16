"""Database operations for the server-owned Island 39 world snapshots."""
import json

from admission import GAME_WORLD_ID, SERVER_WORLD_OWNER, is_shared_world_scope

MAX_WORLD_SNAPSHOT_BYTES = 120_000
MAX_SHARED_STATIONS = 500
MAX_SNAPSHOT_REVISION = (1 << 63) - 1


class WorldSnapshotError(Exception):
    """Base class for expected shared-world snapshot failures."""


class WorldSnapshotNotFound(WorldSnapshotError):
    pass


class WorldSnapshotConflict(WorldSnapshotError):
    pass


class InvalidWorldSnapshotScope(WorldSnapshotError):
    pass


class InvalidWorldSnapshotPayload(WorldSnapshotError):
    pass


def validate_server_world_payload(world_id, kind, payload):
    """Reject wrong-world or structurally incomplete snapshots before a CAS write."""
    if not is_shared_world_scope(world_id, kind):
        raise InvalidWorldSnapshotScope()
    if not isinstance(payload, dict):
        raise InvalidWorldSnapshotPayload()

    collection_name = {
        "buildings": "pieces",
        "resources": "nodes",
        "drops": "drops",
        "stations": "stations",
    }[kind]
    records = payload.get(collection_name)
    if not isinstance(records, list) or any(not isinstance(record, dict) for record in records):
        raise InvalidWorldSnapshotPayload()

    # These serializers include a scene identifier. Buildings and stations do
    # not, so their scope is enforced by the endpoint's fixed world ID instead.
    if kind in ("resources", "drops") and payload.get("scene") != GAME_WORLD_ID:
        raise InvalidWorldSnapshotPayload()
    if kind == "buildings" and payload.get("version") not in (1, 2):
        raise InvalidWorldSnapshotPayload()
    if kind == "stations" and len(records) > MAX_SHARED_STATIONS:
        raise InvalidWorldSnapshotPayload()

    try:
        encoded = json.dumps(payload, ensure_ascii=False, allow_nan=False,
                             separators=(",", ":")).encode("utf-8")
    except (TypeError, ValueError, UnicodeEncodeError) as exc:
        raise InvalidWorldSnapshotPayload() from exc
    if len(encoded) > MAX_WORLD_SNAPSHOT_BYTES:
        raise InvalidWorldSnapshotPayload()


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
    # Unity's serializer uses Int64 and PostgreSQL stores revisions as BIGINT.
    # Keep the boundary explicit here too: direct callers must not be able to
    # trigger driver adaptation/overflow errors or a database increment past it.
    if type(revision) is not int or revision < 0 or revision > MAX_SNAPSHOT_REVISION:
        raise InvalidWorldSnapshotPayload()
    if revision == MAX_SNAPSHOT_REVISION:
        raise WorldSnapshotConflict()

    validate_server_world_payload(world_id, kind, payload)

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
