"""Server access to account-owned Island 39 player snapshots."""

import json
import uuid

from admission import GAME_WORLD_ID

LEGACY_AUTHENTICATED_PROFILE_WORLD = "sandbox-01"

MAX_PLAYER_PROFILE_BYTES = 8 * 1024 * 1024
MAX_PROFILE_REVISION = (1 << 63) - 1


class InvalidPlayerProfile(Exception):
    """The owner, world, revision, or serialized profile is invalid."""


class PlayerProfileNotFound(Exception):
    pass


class InvalidStoredPlayerProfile(Exception):
    """A stored account profile is malformed and must not reach the game process."""


class PlayerProfileConflict(Exception):
    pass


def _validate_scope(world_id, player_id):
    if world_id != GAME_WORLD_ID or not isinstance(player_id, str) or not player_id:
        raise InvalidPlayerProfile()
    try:
        parsed = uuid.UUID(player_id)
    except (ValueError, AttributeError):
        raise InvalidPlayerProfile() from None
    if str(parsed) != player_id.lower():
        raise InvalidPlayerProfile()
    return str(parsed)


def _validate_payload(payload):
    if not isinstance(payload, dict):
        raise InvalidPlayerProfile()
    try:
        encoded = json.dumps(payload, ensure_ascii=False, allow_nan=False,
                             separators=(",", ":")).encode("utf-8")
    except (TypeError, ValueError, UnicodeEncodeError) as error:
        raise InvalidPlayerProfile() from error
    if len(encoded) > MAX_PLAYER_PROFILE_BYTES:
        raise InvalidPlayerProfile()


def _validate_stored_profile(revision, payload):
    if type(revision) is not int or not 1 <= revision <= MAX_PROFILE_REVISION:
        raise InvalidStoredPlayerProfile()
    try:
        _validate_payload(payload)
    except InvalidPlayerProfile as error:
        raise InvalidStoredPlayerProfile() from error


def load_player_profile(connect, world_id, player_id):
    """Read only the ticket-authenticated account's profile for Island 39."""
    owner = _validate_scope(world_id, player_id)
    with connect() as db:
        row = db.execute(
            "SELECT revision, payload FROM game_snapshots WHERE world_id=%s AND owner_id=%s AND kind='player'",
            (GAME_WORLD_ID, owner),
        ).fetchone()
    if row is None:
        raise PlayerProfileNotFound()
    _validate_stored_profile(row[0], row[1])
    return {"revision": row[0], "payload": row[1]}


def save_player_profile(connect, jsonb, world_id, player_id, revision, payload):
    """Create or compare-and-swap one account profile; never address shared snapshots."""
    owner = _validate_scope(world_id, player_id)
    _validate_payload(payload)
    if type(revision) is not int or not 0 <= revision <= MAX_PROFILE_REVISION:
        raise InvalidPlayerProfile()
    if revision == MAX_PROFILE_REVISION:
        raise PlayerProfileConflict()

    with connect() as db:
        if revision == 0:
            row = db.execute(
                """INSERT INTO game_snapshots(world_id,owner_id,kind,payload)
                   VALUES (%s,%s,'player',%s) ON CONFLICT DO NOTHING RETURNING revision""",
                (GAME_WORLD_ID, owner, jsonb(payload)),
            ).fetchone()
        else:
            row = db.execute(
                """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
                   WHERE world_id=%s AND owner_id=%s AND kind='player' AND revision=%s
                   RETURNING revision""",
                (jsonb(payload), GAME_WORLD_ID, owner, revision),
            ).fetchone()
        if row is None:
            # Resolve the lost-response case without allowing a stale write to
            # overwrite a newer account profile. Only an identical payload at
            # exactly the next revision counts as the already-committed retry.
            current = db.execute(
                """SELECT revision, payload FROM game_snapshots
                   WHERE world_id=%s AND owner_id=%s AND kind='player'""",
                (GAME_WORLD_ID, owner),
            ).fetchone()
            if current is not None and current[0] == revision + 1 and current[1] == payload:
                return {"revision": current[0]}
            raise PlayerProfileConflict()
    return {"revision": row[0]}


def migrate_legacy_player_profile(connect, world_id, player_id):
    """Copy an account's old authenticated profile into Island 39 once.

    The source is intentionally retained. An existing Island 39 profile always
    wins, and concurrent calls cannot replace it or duplicate a revision.
    """
    owner = _validate_scope(world_id, player_id)
    with connect() as db:
        target = db.execute(
            """SELECT revision FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind='player'""",
            (GAME_WORLD_ID, owner),
        ).fetchone()
        if target is not None:
            return {"status": "target_exists", "revision": target[0]}

        source = db.execute(
            """SELECT revision, payload FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind='player' FOR SHARE""",
            (LEGACY_AUTHENTICATED_PROFILE_WORLD, owner),
        ).fetchone()
        if source is None:
            return {"status": "source_missing", "revision": 0}
        _validate_stored_profile(source[0], source[1])
        row = db.execute(
            """INSERT INTO game_snapshots(world_id,owner_id,kind,revision,payload)
               SELECT %s,%s,'player',revision,payload FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind='player'
               ON CONFLICT DO NOTHING RETURNING revision""",
            (GAME_WORLD_ID, owner, LEGACY_AUTHENTICATED_PROFILE_WORLD, owner),
        ).fetchone()
        if row is not None:
            return {"status": "migrated", "revision": row[0]}

        target = db.execute(
            """SELECT revision FROM game_snapshots
               WHERE world_id=%s AND owner_id=%s AND kind='player'""",
            (GAME_WORLD_ID, owner),
        ).fetchone()
        if target is not None:
            return {"status": "target_exists", "revision": target[0]}

        return {"status": "source_missing", "revision": 0}
