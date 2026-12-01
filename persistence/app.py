"""Local development snapshot storage, not an authoritative game server."""
import os
import secrets
from contextlib import asynccontextmanager
from typing import Annotated, Literal

import psycopg
from psycopg.types.json import Jsonb
from fastapi import FastAPI, Header, HTTPException, Depends
from pydantic import BaseModel, Field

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
    yield

app = FastAPI(lifespan=lifespan)

def authorize(x_dev_token: Annotated[str, Header()] = ""):
    if not secrets.compare_digest(x_dev_token, os.environ["DEV_TOKEN"]):
        raise HTTPException(401, "Unauthorized")

Kind = Literal["player", "buildings", "stations", "resources", "drops"]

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
