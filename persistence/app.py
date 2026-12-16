"""Local development snapshot storage, not an authoritative game server."""
import os
import secrets
import hashlib
import uuid
from contextlib import asynccontextmanager
from typing import Annotated, Literal

import psycopg
from psycopg.types.json import Jsonb
from fastapi import FastAPI, Header, HTTPException, Depends, Response, Request
from pydantic import BaseModel, Field
from admission import (GAME_TICKET_TTL_SECONDS, GAME_WORLD_ID, SERVER_WORLD_OWNER,
                       create_ticket, hash_ticket, is_server_key_valid,
                       is_shared_world_scope)
from https_proxy import TrustedHttpsProxyMiddleware

def connect():
    return psycopg.connect(os.environ["DATABASE_URL"])

@asynccontextmanager
async def lifespan(app):
    with connect() as db:
        db.execute("""
            CREATE TABLE IF NOT EXISTS game_snapshots (
                world_id text NOT NULL,
                owner_id text NOT NULL,
                kind text NOT NULL CHECK (kind IN ('player','buildings','stations','resources','drops')),
                revision bigint NOT NULL DEFAULT 1,
                payload jsonb NOT NULL,
                updated_at timestamptz NOT NULL DEFAULT now(),
                PRIMARY KEY (world_id, owner_id, kind)
            )
        """)
        db.execute("""
            CREATE TABLE IF NOT EXISTS accounts (
                id uuid PRIMARY KEY,
                username text UNIQUE NOT NULL,
                password_hash text NOT NULL,
                created_at timestamptz NOT NULL DEFAULT now()
            )
        """)
        db.execute("""
            CREATE TABLE IF NOT EXISTS sessions (
                token_hash text PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
                expires_at timestamptz NOT NULL DEFAULT now() + interval '7 days'
            )
        """)
        db.execute("""
            CREATE TABLE IF NOT EXISTS game_admission_tickets (
                ticket_hash text PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
                session_hash text NOT NULL REFERENCES sessions(token_hash) ON DELETE CASCADE,
                world_id text NOT NULL CHECK (world_id = 'Island 39'),
                expires_at timestamptz NOT NULL,
                created_at timestamptz NOT NULL DEFAULT now()
            )
        """)
        db.execute("CREATE INDEX IF NOT EXISTS game_admission_tickets_expiry_idx ON game_admission_tickets(expires_at)")
        db.execute("DELETE FROM game_admission_tickets WHERE expires_at <= now()")
    yield

app = FastAPI(lifespan=lifespan)
app.add_middleware(
    TrustedHttpsProxyMiddleware,
    trusted_proxy_cidrs=os.environ.get("TRUSTED_HTTPS_PROXY_IPS", ""),
)

def authorize(x_dev_token: Annotated[str, Header()] = ""):
    if not secrets.compare_digest(x_dev_token, os.environ["DEV_TOKEN"]):
        raise HTTPException(401, "Unauthorized")

Kind = Literal["player", "buildings", "stations", "resources", "drops"]
SharedWorldKind = Literal["buildings", "stations", "resources", "drops"]
SERVER_WORLD_ID = GAME_WORLD_ID

class Snapshot(BaseModel):
    revision: int = Field(ge=0)
    payload: dict

@app.get("/health")
def health():
    with connect() as db:
        db.execute("SELECT 1")
    return {"status": "ok"}

@app.get("/v1/saves/{world}/{owner}/{kind}", dependencies=[Depends(authorize)])
def load(world: str, owner: str, kind: Kind):
    with connect() as db:
        row = db.execute(
            "SELECT revision, payload FROM game_snapshots WHERE world_id=%s AND owner_id=%s AND kind=%s",
            (world, owner, kind),
        ).fetchone()
    if row is None:
        raise HTTPException(404, "Save not found")
    return {"revision": row[0], "payload": row[1]}

@app.put("/v1/saves/{world}/{owner}/{kind}", dependencies=[Depends(authorize)])
def save(world: str, owner: str, kind: Kind, body: Snapshot):
    with connect() as db:
        if body.revision == 0:
            row = db.execute(
                """INSERT INTO game_snapshots(world_id,owner_id,kind,payload)
                   VALUES (%s,%s,%s,%s) ON CONFLICT DO NOTHING RETURNING revision""",
                (world, owner, kind, Jsonb(body.payload)),
            ).fetchone()
        else:
            row = db.execute(
                """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
                   WHERE world_id=%s AND owner_id=%s AND kind=%s AND revision=%s
                   RETURNING revision""",
                (Jsonb(body.payload), world, owner, kind, body.revision),
            ).fetchone()
        if row is None:
            raise HTTPException(409, "Revision conflict")
    return {"revision": row[0]}

class Credentials(BaseModel):
    username: str = Field(min_length=3, max_length=40, pattern=r"^[a-zA-Z0-9_-]+$")
    password: str = Field(min_length=10, max_length=128)

class PasswordChange(BaseModel):
    current_password: str = Field(min_length=10, max_length=128)
    new_password: str = Field(min_length=10, max_length=128)

class TicketConsume(BaseModel):
    ticket: str = Field(min_length=40, max_length=128)


def authorize_game_server(x_game_server_key: Annotated[str, Header()] = ""):
    """Authorize private game-server operations; never accept player credentials here."""
    if not is_server_key_valid(x_game_server_key, os.environ.get("GAME_SERVER_SHARED_SECRET", "")):
        raise HTTPException(401, "Unauthorized")

def password_hash(password, salt):
    return hashlib.scrypt(password.encode(), salt=bytes.fromhex(salt), n=16384, r=8, p=1).hex()

def session(db, account):
    token = secrets.token_urlsafe(32)
    db.execute("INSERT INTO sessions(token_hash,account_id) VALUES (%s,%s)",
               (hashlib.sha256(token.encode()).hexdigest(), account))
    return {"player_id": str(account), "token": token}

@app.post("/v2/register", status_code=201)
def register(body: Credentials):
    salt = secrets.token_hex(16)
    digest = salt + ":" + password_hash(body.password, salt)
    with connect() as db:
        row = db.execute("INSERT INTO accounts(id,username,password_hash) VALUES (%s,%s,%s) ON CONFLICT DO NOTHING RETURNING id",
                         (uuid.uuid4(), body.username.lower(), digest)).fetchone()
        if row is None:
            raise HTTPException(409, "Username unavailable")
        return session(db, row[0])

@app.post("/v2/login")
def login(body: Credentials):
    with connect() as db:
        row = db.execute("SELECT id,password_hash FROM accounts WHERE username=%s", (body.username.lower(),)).fetchone()
        salt, expected = row[1].split(":") if row else ("00"*16, "00"*64)
        if not secrets.compare_digest(password_hash(body.password, salt), expected) or row is None:
            raise HTTPException(401, "Invalid credentials")
        return session(db, row[0])

def authenticated(authorization: Annotated[str, Header()] = ""):
    if not authorization.startswith("Bearer "):
        raise HTTPException(401, "Unauthorized")
    digest = hashlib.sha256(authorization[7:].encode()).hexdigest()
    with connect() as db:
        row = db.execute("SELECT account_id FROM sessions WHERE token_hash=%s AND expires_at>now()", (digest,)).fetchone()
    if row is None:
        raise HTTPException(401, "Invalid session")
    return str(row[0])

@app.post("/v2/game-ticket")
def issue_game_ticket(request: Request,
                      authorization: Annotated[str, Header()] = "",
                      owner: str = Depends(authenticated)):
    """Issue a short-lived, single-use gameplay admission ticket over HTTPS."""
    if request.url.scheme != "https":
        raise HTTPException(426, "HTTPS required")
    ticket, digest = create_ticket()
    session_digest = hash_ticket(authorization[7:])
    with connect() as db:
        db.execute("DELETE FROM game_admission_tickets WHERE expires_at <= now()")
        # Recheck the session in the same transaction that creates its ticket.
        row = db.execute(
            """SELECT account_id FROM sessions
               WHERE token_hash=%s AND account_id=%s AND expires_at>now()
               FOR SHARE""",
            (session_digest, owner),
        ).fetchone()
        if row is None:
            raise HTTPException(401, "Invalid session")
        db.execute(
            """INSERT INTO game_admission_tickets
               (ticket_hash,account_id,session_hash,world_id,expires_at)
               VALUES (%s,%s,%s,%s,now() + interval '45 seconds')""",
            (digest, row[0], session_digest, GAME_WORLD_ID),
        )
    return {"ticket": ticket, "world_id": GAME_WORLD_ID, "expires_in": GAME_TICKET_TTL_SECONDS}

@app.post("/internal/v2/game-ticket/consume")
def consume_game_ticket(request: Request, body: TicketConsume,
                        x_game_server_key: Annotated[str, Header()] = ""):
    """Atomically consume one ticket; this endpoint is for the private game server only."""
    if request.url.scheme != "https":
        raise HTTPException(426, "HTTPS required")
    server_key = os.environ.get("GAME_SERVER_SHARED_SECRET", "")
    if not is_server_key_valid(x_game_server_key, server_key):
        raise HTTPException(401, "Unauthorized")
    digest = hash_ticket(body.ticket)
    with connect() as db:
        row = db.execute(
            """DELETE FROM game_admission_tickets
               WHERE ticket_hash=%s AND world_id=%s AND expires_at>now()
                 AND EXISTS (SELECT 1 FROM sessions s
                             WHERE s.token_hash=game_admission_tickets.session_hash
                               AND s.expires_at>now())
               RETURNING account_id, world_id""",
            (digest, GAME_WORLD_ID),
        ).fetchone()
    if row is None:
        raise HTTPException(401, "Invalid or expired ticket")
    return {"player_id": str(row[0]), "world_id": row[1]}


@app.get("/internal/v2/world/{world_id}/{kind}")
def load_server_world(world_id: str, kind: SharedWorldKind,
                      _server=Depends(authorize_game_server)):
    """Load one shared Island 39 snapshot, isolated from per-player profiles."""
    if not is_shared_world_scope(world_id, kind):
        raise HTTPException(404, "World not found")
    with connect() as db:
        row = db.execute(
            "SELECT revision, payload FROM game_snapshots WHERE world_id=%s AND owner_id=%s AND kind=%s",
            (SERVER_WORLD_ID, SERVER_WORLD_OWNER, kind),
        ).fetchone()
    if row is None:
        raise HTTPException(404, "World snapshot not found")
    return {"revision": row[0], "payload": row[1]}


@app.put("/internal/v2/world/{world_id}/{kind}")
def save_server_world(world_id: str, kind: SharedWorldKind, body: Snapshot,
                      _server=Depends(authorize_game_server)):
    """Create or compare-and-swap a shared snapshot without touching player saves."""
    if not is_shared_world_scope(world_id, kind):
        raise HTTPException(404, "World not found")
    with connect() as db:
        if body.revision == 0:
            row = db.execute(
                """INSERT INTO game_snapshots(world_id,owner_id,kind,payload)
                   VALUES (%s,%s,%s,%s) ON CONFLICT DO NOTHING RETURNING revision""",
                (SERVER_WORLD_ID, SERVER_WORLD_OWNER, kind, Jsonb(body.payload)),
            ).fetchone()
        else:
            row = db.execute(
                """UPDATE game_snapshots SET payload=%s, revision=revision+1, updated_at=now()
                   WHERE world_id=%s AND owner_id=%s AND kind=%s AND revision=%s
                   RETURNING revision""",
                (Jsonb(body.payload), SERVER_WORLD_ID, SERVER_WORLD_OWNER, kind, body.revision),
            ).fetchone()
        if row is None:
            raise HTTPException(409, "Revision conflict")
    return {"revision": row[0]}

@app.get("/v2/session")
def inspect_session(owner: str = Depends(authenticated)):
    """Confirm that a bearer session is still valid without exposing its token."""
    return {"player_id": owner}

@app.put("/v2/password", status_code=204)
def change_password(body: PasswordChange, owner: str = Depends(authenticated)):
    """Change the account password and revoke every existing session."""
    with connect() as db:
        row = db.execute("SELECT password_hash FROM accounts WHERE id=%s FOR UPDATE", (owner,)).fetchone()
        if row is None:
            raise HTTPException(401, "Invalid session")
        salt, expected = row[0].split(":", 1)
        supplied = password_hash(body.current_password, salt)
        if not secrets.compare_digest(supplied, expected):
            raise HTTPException(401, "Invalid credentials")
        new_salt = secrets.token_hex(16)
        new_digest = new_salt + ":" + password_hash(body.new_password, new_salt)
        db.execute("UPDATE accounts SET password_hash=%s WHERE id=%s", (new_digest, owner))
        db.execute("DELETE FROM sessions WHERE account_id=%s", (owner,))
    return Response(status_code=204)

@app.delete("/v2/session", status_code=204)
def logout(authorization: Annotated[str, Header()] = "",
           _owner: str = Depends(authenticated)):
    """Revoke the bearer session used for this request."""
    token = authorization[7:]
    digest = hashlib.sha256(token.encode()).hexdigest()
    with connect() as db:
        db.execute("DELETE FROM sessions WHERE token_hash=%s", (digest,))
    return Response(status_code=204)

@app.get("/v2/saves/{world}/{kind}")
def load_owned(world: str, kind: Kind, owner: str = Depends(authenticated)):
    return load(world, owner, kind)

@app.put("/v2/saves/{world}/{kind}")
def save_owned(world: str, kind: Kind, body: Snapshot, owner: str = Depends(authenticated)):
    return save(world, owner, kind, body)
