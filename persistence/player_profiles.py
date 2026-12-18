"""Server access to account-owned Island 39 player snapshots."""

import json
import uuid

from admission import GAME_WORLD_ID

MAX_PLAYER_PROFILE_BYTES = 8 * 1024 * 1024
MAX_PROFILE_REVISION = (1 << 63) - 1


class InvalidPlayerProfile(Exception):
    """The owner, world, revision, or serialized profile is invalid."""


class PlayerProfileNotFound(Exception):
    pass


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
