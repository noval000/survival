# Persistence API: game admission ticket contract

The API stores account sessions and snapshots. It is not the gameplay server. The game server listens on UDP `7777`; the Persistence API listens on HTTP(S) `8010`.

## Ticket endpoints

- An authenticated client requests `POST /v2/game-ticket` with its existing `Authorization: Bearer …` session. The endpoint requires HTTPS and returns a random ticket, the fixed world ID `Island 39`, and a 45-second lifetime. The database stores only the SHA-256 digest and binds the ticket to the exact session that requested it.
- The private game server calls `POST /internal/v2/game-ticket/consume` over HTTPS with `X-Game-Server-Key` and JSON `{ "ticket": "…" }`. The operation atomically deletes a valid ticket and returns its account ID and world ID. Reuse, expiry, logout, and session expiry are rejected. The endpoint fails closed unless `GAME_SERVER_SHARED_SECRET` is at least 32 characters.
- The server secret belongs only in the API/server environment. Never put it in the mobile client, a URL, or logs. Generate a deployment value locally (for example `openssl rand -hex 32`) and provide it to Compose as `GAME_SERVER_SHARED_SECRET`.

Compose serves the API through an Nginx TLS reverse proxy on host port `8010`, using the Mac server certificate and private key configured by `ISLAND39_SERVER_CERTIFICATE_FILE` and `ISLAND39_SERVER_PRIVATE_KEY_FILE`. The API has no published host port and is reachable only over a private Docker bridge. The proxy uses fixed address `172.30.39.3`; the API trusts only that address for HTTPS forwarding. Do not change one address without changing the other. The proxy sets exactly one `X-Forwarded-Proto: https` itself; it does not forward a client supplied value. The private key remains mounted read-only and outside the Unity project. Do not configure router port forwarding for this LAN service.

For the Mac launch shell, export the two certificate paths before running Compose:

```sh
export ISLAND39_SERVER_CERTIFICATE_FILE="$HOME/Library/Application Support/IslandSurvival/transport-pki/island39-server.crt.pem"
export ISLAND39_SERVER_PRIVATE_KEY_FILE="$HOME/Library/Application Support/IslandSurvival/transport-pki/island39-server.key.pem"
```

Set `SURVIVAL_BIND_IP` to the Mac's current LAN interface address if you want to limit the published HTTPS port to that interface; otherwise Compose binds to all interfaces, so keep the Mac firewall enabled and do not forward port `8010` from the router. Unity mobile API certificate trust still needs to be verified/configured for the generated local CA before login can be accepted on devices.

Both ticket endpoints and all `/v2/` routes intentionally return `426 HTTPS required` unless the request is HTTPS or came through the explicitly trusted proxy. Wildcard trust, duplicate headers, and comma-separated forwarded values fail closed. If Docker reports that subnet `172.30.39.0/24` is already in use, choose a free private subnet and update the network, proxy static address, and trusted proxy address together. Do not publish the API's internal HTTP port.

Never send the long-lived session token or server secret over gameplay UDP. The Unity client requests a 45-second ticket over HTTPS and sends only that ticket as NGO connection data over Unity Transport secure mode. The server can enable NGO approval with `ISLAND39_REQUIRE_GAME_TICKET=1`; it requires `ISLAND39_API_BASE_URL`, `ISLAND39_GAME_SERVER_SHARED_SECRET`, and the UTP certificate/key paths. The approval callback atomically consumes the ticket over HTTPS and rejects malformed, expired, reused, wrong-world, or unverifiable tickets. Missing server configuration prevents that host from starting. Reconnect requests a fresh ticket through the current session.

This client/approval path is wired to the existing host lifecycle only. The separate `StartServer()` Dedicated Server bootstrap is not implemented, the Mac TLS proxy and certificates are not configured, and the UTP handshake/approval have not been run in Unity. The project lockfile resolves NGO 2.14.0 and Unity Transport 2.6.0. `/health` remains an API/database check, not a gameplay-server health check.

The API change does not make `/health` a gameplay health check and does not report UDP server status. It also does not start, build, or configure the Unity dedicated server.

## Gameplay server status

The authenticated server list reads `GET /v2/game-server/island-39/status`. This endpoint reports `online: true` and a player count only while a private game-process heartbeat is fresh. It also returns the configured gameplay `host` and `port`; set `ISLAND39_GAME_HOST` and `ISLAND39_GAME_PORT` in the API environment. Defaults are `island39.local` and `7777`. Use the Mac's stable Bonjour/mDNS name `island39.local` so DHCP changes do not require a client update; the server certificate must continue to identify that name. The mobile client takes this endpoint from the API and has no gameplay-IP entry. The Dedicated Server must call `PUT /internal/v2/game-server/island-39/heartbeat` over HTTPS every 5 seconds with `X-Game-Server-Key` and `{"player_count": N}`. The count is bounded to 0–64 and the public status expires after 20 seconds without a heartbeat. The endpoint uses the same server secret as admission and shared-world snapshots. `/health` remains an API/database check.

The Unity Dedicated Server does not yet send this heartbeat because its `StartServer()` lifecycle is not implemented. Until that is wired and run, the client correctly displays the island as offline. A successful status request means only that the gameplay process recently reported itself; actual UDP connection and secure admission still need their own checks.

## Dedicated server shared-world snapshots

The private game server can read and write the four shared `Island 39` snapshots through `GET`/`PUT /internal/v2/world/Island%2039/{kind}`, where `{kind}` is `buildings`, `stations`, `resources`, or `drops`. These records use a server-only owner key and are isolated from the per-account `/v2/saves/{world}/{kind}` records. Requests require HTTPS and `X-Game-Server-Key` matching `GAME_SERVER_SHARED_SECRET`; never place this secret in a mobile build or logs.

`GET` returns the current `revision` and `payload`, or 404 when no snapshot exists. `PUT` only updates an existing snapshot and requires the revision just read; it increments that revision atomically. Revision `0` is rejected with 409 so the four shared snapshots cannot be initialized independently or bypass the reviewed atomic migration endpoint. A server that receives 404 must stop and reconcile, not create an empty world. Stale writes also return 409, so a server must stop and reconcile instead of overwriting newer state. Resource IDs must be unique; drop IDs must be unique without regard to letter case. Building snapshots use version 2 and validate Unity's piece ranges, health/decay values, positions, door locks, and rounded reconciliation keys. Legacy version 1 building saves must be normalized by the guarded Mac staging tool before import; duplicate Unity reconciliation keys are rejected before persistence. The API does not import, migrate, or modify the Mac legacy saves. The Unity dedicated server is not wired to these endpoints yet, and no database integration run has been performed in the VPS environment.

Revisions are non-negative signed 64-bit integers, matching both Unity `long` and PostgreSQL `BIGINT`. Invalid values are rejected before database access. At the maximum value, further writes return a revision conflict rather than attempting an overflowing database increment; the server must stop and reconcile.

After the original scene and legacy saves have been reviewed and a separate verified backup exists, a reviewed export can initialize the shared world with `POST /internal/v2/world/Island%2039/migrate-legacy`. The HTTPS request uses `X-Game-Server-Key` and a JSON `snapshots` object containing exactly `buildings`, `resources`, `drops`, and `stations`. The API validates all payloads and inserts them in one transaction at revision 1. Since the confirmed legacy Island 39 has existing buildings and drops, migration rejects an empty `pieces` or `drops` collection before opening a database connection; an empty changed-resource `nodes` collection remains valid. A retry succeeds only when all four server-owned snapshots still exactly match that initial export. Partial, revised, or different worlds return `409` and are never replaced. The endpoint does not read Mac files, create their backup, or prove that the export belongs to the intended scene; it must only be called after those checks.
