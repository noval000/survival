"""Dependency-free primitives for short-lived gameplay admission tickets."""
import hashlib
import secrets

GAME_WORLD_ID = "Island 39"
SERVER_WORLD_OWNER = "__server_world__"
SHARED_WORLD_KINDS = frozenset(("buildings", "stations", "resources", "drops"))
GAME_TICKET_TTL_SECONDS = 45


def create_ticket():
    """Return a high-entropy ticket and its storage-safe SHA-256 digest."""
    ticket = secrets.token_urlsafe(32)
    return ticket, hash_ticket(ticket)


def hash_ticket(ticket: str) -> str:
    return hashlib.sha256(ticket.encode("utf-8")).hexdigest()


def is_server_key_valid(supplied: str, configured: str) -> bool:
    """Fail closed when no strong server secret is configured."""
    return len(configured) >= 32 and secrets.compare_digest(
        supplied.encode("utf-8"), configured.encode("utf-8"))


def is_shared_world_scope(world_id: str, kind: str) -> bool:
    """Keep server snapshots restricted to the one shared world and its state kinds."""
    return world_id == GAME_WORLD_ID and kind in SHARED_WORLD_KINDS
