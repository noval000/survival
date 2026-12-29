"""Database operations for the server-owned Island 39 world snapshots."""
import json
import math
import struct
import uuid

from admission import GAME_WORLD_ID, SERVER_WORLD_OWNER, is_shared_world_scope

MAX_WORLD_SNAPSHOT_BYTES = 120_000
LAST_RESOURCE_KIND = 27  # ResourceKind.Harpoon, append-only Unity IDs
MAX_SHARED_STATIONS = 500
MAX_SHARED_BUILDINGS = 2_000
MAX_SNAPSHOT_REVISION = (1 << 63) - 1
MIGRATABLE_SHARED_WORLD_KINDS = ("buildings", "drops", "resources", "stations")
STATION_CAPABILITY_FLAGS = (
    "claimUpgrade1", "claimToggle1", "claimLock1", "claimPlace1", "claimTransfer1",
    "furnaceTransfer1", "boxPut1", "boxIdentity1", "boxLock1", "boxToggle1", "boxUpgrade1",
)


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

    # These IDs are the reconciliation keys used by the Unity world loaders.
    # Duplicate resources are rejected by ResourcePersistence, while duplicate
    # drops can collapse during reconciliation and lose an item. Fail before
    # either snapshot reaches PostgreSQL (including the legacy migration path).
    if kind in ("resources", "drops"):
        seen_ids = set()
        for record in records:
            record_id = record.get("id")
            if not isinstance(record_id, str) or not record_id.strip():
                raise InvalidWorldSnapshotPayload()
            if kind == "drops":
                # DropPersistence.ValidId accepts only non-empty Guid "N"
                # values. Unity silently skips other IDs during restore.
                try:
                    if len(record_id) != 32 or uuid.UUID(hex=record_id).int == 0:
                        raise ValueError()
                except (ValueError, AttributeError):
                    raise InvalidWorldSnapshotPayload()
            identity = record_id.casefold() if kind == "drops" else record_id
            if identity in seen_ids:
                raise InvalidWorldSnapshotPayload()
            seen_ids.add(identity)
            if kind == "drops":
                _validate_drop(record)
            else:
                # ResourcePersistence.ReadResources rejects these entries
                # during network restore. Validate the same signed Unity
                # integer ranges and depletion/deadline invariant before a
                # shared CAS write can make the snapshot unreadable to clients.
                remaining, respawn_at = record.get("remaining"), record.get("respawnAt")
                if type(remaining) is not int or not 0 <= remaining < (1 << 31) or \
                        type(respawn_at) is not int or not 0 <= respawn_at < (1 << 63) or \
                        (remaining == 0) != (respawn_at > 0):
                    raise InvalidWorldSnapshotPayload()

    # These serializers include a scene identifier. Buildings and stations do
    # not, so their scope is enforced by the endpoint's fixed world ID instead.
    if kind in ("resources", "drops") and payload.get("scene") != GAME_WORLD_ID:
        raise InvalidWorldSnapshotPayload()
    if kind == "drops":
        _validate_expeditions(payload.get("expeditions"))
    if kind == "buildings":
        _validate_buildings(payload, records)
    if kind == "stations":
        _validate_station_snapshot(payload, records)

    try:
        encoded = json.dumps(payload, ensure_ascii=False, allow_nan=False,
                             separators=(",", ":")).encode("utf-8")
    except (TypeError, ValueError, UnicodeEncodeError) as exc:
        raise InvalidWorldSnapshotPayload() from exc
    if len(encoded) > MAX_WORLD_SNAPSHOT_BYTES:
        raise InvalidWorldSnapshotPayload()


def _validate_stored_snapshot(world_id, kind, revision, payload):
    """Reject corrupt rows before any server-world read reaches a Unity client."""
    if type(revision) is not int or not 1 <= revision <= MAX_SNAPSHOT_REVISION:
        raise InvalidWorldSnapshotPayload()
    validate_server_world_payload(world_id, kind, payload)


def validate_stored_server_world_snapshot(world_id, kind, revision, payload):
    """Validate a stored row for callers that inspect snapshots in their own query."""
    _validate_stored_snapshot(world_id, kind, revision, payload)


def _validate_expeditions(records):
    """Previous saves omit these clocks. Reject states Unity could not reload."""
    if records is None:
        return
    if not isinstance(records, list) or len(records) > 128:
        raise InvalidWorldSnapshotPayload()
    ids = set()
    for entry in records:
        if not isinstance(entry, dict):
            raise InvalidWorldSnapshotPayload()
        key = entry.get("id")
        if not isinstance(key, str) or not key or key in ids:
            raise InvalidWorldSnapshotPayload()
        ids.add(key)
        for name in ("returnAt", "crate", "scrap"):
            stamp = entry.get(name, 0)
            if type(stamp) is not int or not 0 <= stamp <= MAX_SNAPSHOT_REVISION:
                raise InvalidWorldSnapshotPayload()
        injury = entry.get("injury", 0)
        if type(injury) not in (int, float) or not 0 <= injury <= 90:
            raise InvalidWorldSnapshotPayload()
        for name in ("discovered", "backpack"):
            if type(entry.get(name, False)) is not bool:
                raise InvalidWorldSnapshotPayload()
        position = entry.get("fallen", {})
        if not isinstance(position, dict):
            raise InvalidWorldSnapshotPayload()
        for axis in ("x", "y", "z"):
            coord = position.get(axis, 0)
            if type(coord) not in (int, float) or not -1e18 <= coord <= 1e18:
                raise InvalidWorldSnapshotPayload()


def _validate_drop(record):
    """Match DropPersistence.ValidStack before a snapshot can reach Unity."""
    kind, count, expires_at = record.get("kind"), record.get("count"), record.get("expiresAt")
    position = record.get("position")
    durability = record.get("durability")
    if type(kind) is not int or not 0 <= kind <= LAST_RESOURCE_KIND or type(count) is not int or \
            not 1 <= count <= 1000 or type(durability) is not int or not -(1 << 31) <= durability < (1 << 31) or \
            type(expires_at) is not int or not 0 < expires_at < (1 << 63) or \
            not isinstance(position, dict):
        raise InvalidWorldSnapshotPayload()
    coordinates = []
    max_float = 3.4028234663852886e38
    for axis in ("x", "y", "z"):
        value = position.get(axis)
        if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                not math.isfinite(value) or abs(value) > max_float:
            raise InvalidWorldSnapshotPayload()
        try:
            coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
        except OverflowError as exc:
            raise InvalidWorldSnapshotPayload() from exc
        if not math.isfinite(coordinate):
            raise InvalidWorldSnapshotPayload()
        coordinates.append(coordinate)
    if sum(value * value for value in coordinates) > max_float:
        raise InvalidWorldSnapshotPayload()

    rotation = record.get("rotation")
    if not isinstance(rotation, dict):
        raise InvalidWorldSnapshotPayload()
    quaternion = []
    for axis in ("x", "y", "z", "w"):
        value = rotation.get(axis)
        if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                abs(value) > 3.4028234663852886e38 or not math.isfinite(value):
            raise InvalidWorldSnapshotPayload()
        try:
            component = struct.unpack("<f", struct.pack("<f", float(value)))[0]
        except OverflowError as exc:
            raise InvalidWorldSnapshotPayload() from exc
        if not math.isfinite(component):
            raise InvalidWorldSnapshotPayload()
        quaternion.append(component)
    magnitude_squared = sum(component * component for component in quaternion)
    # Unity rotations must be non-zero. Allow moderate legacy normalization
    # drift, while rejecting default/missing and unrepresentable quaternions.
    if not math.isfinite(magnitude_squared) or not 0.25 <= magnitude_squared <= 4.0:
        raise InvalidWorldSnapshotPayload()


def _validate_stations(records):
    """Match the station identity and transform checks used by PlayerInventory."""
    if len(records) > MAX_SHARED_STATIONS:
        raise InvalidWorldSnapshotPayload()

    # ResourceKind values supported by PlayerInventory.RestoreStations.
    station_kinds = {4, 5, 8, 9, 14}
    keys = set()
    for record in records:
        kind, position, yaw = record.get("kind"), record.get("position"), record.get("yaw")
        if type(kind) is not int or kind not in station_kinds or not isinstance(position, dict):
            raise InvalidWorldSnapshotPayload()

        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    not math.isfinite(value) or abs(value) > 100_000:
                raise InvalidWorldSnapshotPayload()
            try:
                coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError as exc:
                raise InvalidWorldSnapshotPayload() from exc
            if not math.isfinite(coordinate) or abs(coordinate) > 100_000:
                raise InvalidWorldSnapshotPayload()
            coordinates.append(coordinate)

        if isinstance(yaw, bool) or not isinstance(yaw, (int, float)) or \
                not math.isfinite(yaw) or abs(yaw) > 360_000:
            raise InvalidWorldSnapshotPayload()
        try:
            unity_yaw = struct.unpack("<f", struct.pack("<f", float(yaw)))[0]
        except OverflowError as exc:
            raise InvalidWorldSnapshotPayload() from exc
        if not math.isfinite(unity_yaw) or abs(unity_yaw) > 360_000:
            raise InvalidWorldSnapshotPayload()

        # StationIndex uses ResourceKind and Vector3 coordinates rounded to F2.
        key = (kind, *(f"{coordinate:.2f}" for coordinate in coordinates))
        if key in keys:
            raise InvalidWorldSnapshotPayload()
        keys.add(key)


def _validate_station_snapshot(payload, records):
    # PlayerInventory.NetworkStations serializes these feature declarations;
    # missing flags deserialize as false and silently disable shared actions.
    if any(not isinstance(payload.get(flag), bool) for flag in STATION_CAPABILITY_FLAGS):
        raise InvalidWorldSnapshotPayload()
    _validate_stations(records)


def _validate_buildings(payload, records):
    """Match the v2 shape and reconciliation key used by Unity's HouseBuilder."""
    if type(payload.get("version")) is not int or payload["version"] != 2 or \
            len(records) > MAX_SHARED_BUILDINGS:
        raise InvalidWorldSnapshotPayload()

    max_health = (50, 250, 500, 1000, 2000)
    max_float = 3.4028234663852886e38
    keys = set()
    for record in records:
        kind, rotation = record.get("kind"), record.get("rotation")
        tier, health = record.get("tier"), record.get("health")
        decay = record.get("decayFraction")
        position = record.get("position")
        is_number = lambda value: isinstance(value, (int, float)) and not isinstance(value, bool)
        if type(kind) is not int or not 0 <= kind < 5 or type(rotation) is not int or not 0 <= rotation <= 3 or \
                type(tier) is not int or not 0 <= tier < len(max_health) or \
                type(health) is not int or not 1 <= health <= max_health[tier] or \
                not is_number(decay) or not 0 <= decay < 1 or not math.isfinite(decay) or \
                not isinstance(record.get("open"), bool) or (record["open"] and kind != 3) or \
                not isinstance(position, dict):
            raise InvalidWorldSnapshotPayload()

        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if not is_number(value) or abs(value) > max_float or not math.isfinite(value):
                raise InvalidWorldSnapshotPayload()
            try:
                unity_value = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError as exc:
                raise InvalidWorldSnapshotPayload() from exc
            if not math.isfinite(unity_value):
                raise InvalidWorldSnapshotPayload()
            coordinates.append(unity_value)
        if sum(value * value for value in coordinates) > max_float:
            raise InvalidWorldSnapshotPayload()
        key = (kind, rotation, *(f"{value:.2f}" for value in coordinates))
        if key in keys:
            raise InvalidWorldSnapshotPayload()
        keys.add(key)

        lock_data = record.get("lockData")
        if lock_data is not None:
            if not isinstance(lock_data, dict):
                raise InvalidWorldSnapshotPayload()
            owner = lock_data.get("owner")
            lock_tier = lock_data.get("tier", 1)
            if owner is not None and not isinstance(owner, str):
                raise InvalidWorldSnapshotPayload()
            if owner and (kind != 3 or not owner.strip() or type(lock_tier) is not int or
                          not 1 <= lock_tier <= 3):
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
    _validate_stored_snapshot(world_id, kind, row[0], row[1])
    return {"revision": row[0], "payload": row[1]}


def load_server_world_bundle(connect, world_id):
    """Read and validate the complete shared-world bootstrap set in one query.

    A Dedicated process must not start from a partial set or silently accept a
    stored payload that the Unity loaders would reject. One SELECT also gives
    the caller a single PostgreSQL statement snapshot instead of four reads at
    potentially different points in time.
    """
    if not is_shared_world_scope(world_id, "buildings"):
        raise InvalidWorldSnapshotScope()

    with connect() as db:
        rows = db.execute(
            """SELECT kind, revision, payload FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind = ANY(%s)""",
            (GAME_WORLD_ID, SERVER_WORLD_OWNER, list(MIGRATABLE_SHARED_WORLD_KINDS)),
        ).fetchall()

    snapshots = {kind: (revision, payload) for kind, revision, payload in rows}
    if set(snapshots) != set(MIGRATABLE_SHARED_WORLD_KINDS):
        raise WorldSnapshotNotFound()

    result = {}
    for kind in MIGRATABLE_SHARED_WORLD_KINDS:
        revision, payload = snapshots[kind]
        _validate_stored_snapshot(world_id, kind, revision, payload)
        result[kind] = {"revision": revision, "payload": payload}
    return {"world_id": GAME_WORLD_ID, "snapshots": result}


def save_server_world(connect, jsonb, world_id, kind, revision, payload):
    """CAS-update an existing shared snapshot; bootstrap only via migration."""
    validate_server_world_payload(world_id, kind, payload)
    # Unity's serializer uses Int64 and PostgreSQL stores revisions as BIGINT.
    # Keep the boundary explicit here too: direct callers must not be able to
    # trigger driver adaptation/overflow errors or a database increment past it.
    if type(revision) is not int or revision < 0 or revision > MAX_SNAPSHOT_REVISION:
        raise InvalidWorldSnapshotPayload()
    # A revision-zero PUT used to create each kind independently. That bypassed
    # the reviewed all-four migration and could leave Island 39 partially or
    # accidentally initialized. The migration endpoint is the only bootstrap.
    if revision == 0:
        raise WorldSnapshotConflict()
    if revision == MAX_SNAPSHOT_REVISION:
        raise WorldSnapshotConflict()

    with connect() as db:
        row = db.execute(
            """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
               WHERE world_id=%s AND owner_id=%s AND kind=%s AND revision=%s
               RETURNING revision""",
            (jsonb(payload), GAME_WORLD_ID, SERVER_WORLD_OWNER, kind, revision),
        ).fetchone()
        if row is None:
            # A request may commit in PostgreSQL while its HTTPS response is
            # lost. Accept only the exact immediately preceding write so the
            # Dedicated process can retry without treating a successful save
            # as a conflict. Any newer revision or different payload remains
            # a real CAS conflict.
            current = db.execute(
                """SELECT revision, payload FROM game_snapshots
                   WHERE world_id=%s AND owner_id=%s AND kind=%s""",
                (GAME_WORLD_ID, SERVER_WORLD_OWNER, kind),
            ).fetchone()
            if current is not None and current[0] == revision + 1 and current[1] == payload:
                return {"revision": current[0]}
            raise WorldSnapshotConflict()
    return {"revision": row[0]}


def save_server_world_bundle(connect, jsonb, world_id, snapshots):
    """Atomically compare-and-swap all four shared Island 39 snapshots.

    The individual endpoint remains useful for a single isolated update, but a
    server checkpoint must not expose a half-written world bundle. All current
    rows are locked and checked before any write. A retry after a lost response
    is acknowledged only when every row is exactly the immediately preceding
    write with the submitted payload.
    """
    if not is_shared_world_scope(world_id, "buildings"):
        raise InvalidWorldSnapshotScope()
    if not isinstance(snapshots, dict) or set(snapshots) != set(MIGRATABLE_SHARED_WORLD_KINDS):
        raise InvalidWorldSnapshotPayload()

    expected = {}
    for kind in MIGRATABLE_SHARED_WORLD_KINDS:
        item = snapshots[kind]
        if not isinstance(item, dict) or set(item) != {"revision", "payload"}:
            raise InvalidWorldSnapshotPayload()
        revision = item["revision"]
        if type(revision) is not int or revision < 1 or revision >= MAX_SNAPSHOT_REVISION:
            raise InvalidWorldSnapshotPayload()
        validate_server_world_payload(world_id, kind, item["payload"])
        expected[kind] = (revision, item["payload"])

    with connect() as db:
        rows = db.execute(
            """SELECT kind, revision, payload FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind = ANY(%s) FOR UPDATE""",
            (GAME_WORLD_ID, SERVER_WORLD_OWNER, list(MIGRATABLE_SHARED_WORLD_KINDS)),
        ).fetchall()
        current = {kind: (revision, payload) for kind, revision, payload in rows}
        if set(current) != set(MIGRATABLE_SHARED_WORLD_KINDS):
            raise WorldSnapshotConflict()

        already_committed = all(
            current[kind][0] == expected[kind][0] + 1 and
            current[kind][1] == expected[kind][1]
            for kind in MIGRATABLE_SHARED_WORLD_KINDS
        )
        if already_committed:
            return {"revisions": {kind: current[kind][0]
                                  for kind in MIGRATABLE_SHARED_WORLD_KINDS}}

        if any(current[kind][0] != expected[kind][0]
               for kind in MIGRATABLE_SHARED_WORLD_KINDS):
            raise WorldSnapshotConflict()

        revisions = {}
        for kind in MIGRATABLE_SHARED_WORLD_KINDS:
            revision, payload = expected[kind]
            row = db.execute(
                """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
                   WHERE world_id=%s AND owner_id=%s AND kind=%s AND revision=%s
                   RETURNING revision""",
                (jsonb(payload), GAME_WORLD_ID, SERVER_WORLD_OWNER, kind, revision),
            ).fetchone()
            if row is None:
                # The row locks make this unexpected, but an exception keeps
                # the database context from committing any earlier updates.
                raise WorldSnapshotConflict()
            revisions[kind] = row[0]
    return {"revisions": revisions}


def migrate_legacy_server_world(connect, jsonb, world_id, snapshots):
    """Create all four initial server snapshots atomically and without replacement.

    A retry succeeds only when the complete server-owned world already exists
    at its initial revision with exactly the supplied payloads. Partial or
    changed worlds are left untouched and require operator review.
    """
    if not is_shared_world_scope(world_id, "buildings"):
        raise InvalidWorldSnapshotScope()
    if not isinstance(snapshots, dict) or set(snapshots) != set(MIGRATABLE_SHARED_WORLD_KINDS):
        raise InvalidWorldSnapshotPayload()
    for kind in MIGRATABLE_SHARED_WORLD_KINDS:
        validate_server_world_payload(world_id, kind, snapshots[kind])

    # Island 39 is a populated legacy world. An empty buildings or drops
    # export must never initialize the server-owned world: resources may
    # legitimately have no changed nodes, so that collection remains allowed
    # to be empty.
    if not snapshots["buildings"].get("pieces") or not snapshots["drops"].get("drops"):
        raise InvalidWorldSnapshotPayload()

    with connect() as db:
        rows = db.execute(
            """SELECT kind, revision, payload FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind = ANY(%s) FOR UPDATE""",
            (GAME_WORLD_ID, SERVER_WORLD_OWNER, list(MIGRATABLE_SHARED_WORLD_KINDS)),
        ).fetchall()
        existing = {kind: (revision, payload) for kind, revision, payload in rows}

        if existing:
            if set(existing) != set(MIGRATABLE_SHARED_WORLD_KINDS):
                raise WorldSnapshotConflict()
            for kind in MIGRATABLE_SHARED_WORLD_KINDS:
                revision, payload = existing[kind]
                if revision != 1 or payload != snapshots[kind]:
                    raise WorldSnapshotConflict()
            return {"created": False}

        for kind in MIGRATABLE_SHARED_WORLD_KINDS:
            row = db.execute(
                """INSERT INTO game_snapshots(world_id,owner_id,kind,payload)
                   VALUES (%s,%s,%s,%s) ON CONFLICT DO NOTHING RETURNING revision""",
                (GAME_WORLD_ID, SERVER_WORLD_OWNER, kind, jsonb(snapshots[kind])),
            ).fetchone()
            if row is None:
                # Raising inside the transaction rolls back every earlier insert.
                raise WorldSnapshotConflict()
    return {"created": True}
