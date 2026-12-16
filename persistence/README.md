# Persistence API: game admission ticket contract

The API stores account sessions and snapshots. It is not the gameplay server. The game server listens on UDP `7777`; the Persistence API listens on HTTP(S) `8010`.

## Ticket endpoints

- An authenticated client requests `POST /v2/game-ticket` with its existing `Authorization: Bearer …` session. The endpoint requires HTTPS and returns a random ticket, the fixed world ID `Island 39`, and a 45-second lifetime. The database stores only the SHA-256 digest and binds the ticket to the exact session that requested it.
- The private game server calls `POST /internal/v2/game-ticket/consume` over HTTPS with `X-Game-Server-Key` and JSON `{ "ticket": "…" }`. The operation atomically deletes a valid ticket and returns its account ID and world ID. Reuse, expiry, logout, and session expiry are rejected. The endpoint fails closed unless `GAME_SERVER_SHARED_SECRET` is at least 32 characters.
- The server secret belongs only in the API/server environment. Never put it in the mobile client, a URL, or logs. Generate a deployment value locally (for example `openssl rand -hex 32`) and provide it to Compose as `GAME_SERVER_SHARED_SECRET`.

The current Compose file does not configure TLS. Both ticket endpoints and all `/v2/` routes intentionally return `426 HTTPS required` until the API is served behind a correctly configured HTTPS reverse proxy and clients/server use that HTTPS URL. When TLS terminates at a proxy, set `TRUSTED_HTTPS_PROXY_IPS` in the Compose environment to the proxy's exact source IP or narrow CIDR. The API trusts one `X-Forwarded-Proto: https` header only from those configured addresses; direct clients cannot enable trust by sending that header themselves. Wildcard trust, duplicate headers, and comma-separated values fail closed. Keep the API port private to the proxy and do not include broad networks that contain client devices.

Never send the long-lived session token or server secret over gameplay UDP. The Unity client requests a 45-second ticket over HTTPS and sends only that ticket as NGO connection data over Unity Transport secure mode. The server can enable NGO approval with `ISLAND39_REQUIRE_GAME_TICKET=1`; it requires `ISLAND39_API_BASE_URL`, `ISLAND39_GAME_SERVER_SHARED_SECRET`, and the UTP certificate/key paths. The approval callback atomically consumes the ticket over HTTPS and rejects malformed, expired, reused, wrong-world, or unverifiable tickets. Missing server configuration prevents that host from starting. Reconnect requests a fresh ticket through the current session.

This client/approval path is wired to the existing host lifecycle only. The separate `StartServer()` Dedicated Server bootstrap is not implemented, the Mac TLS proxy and certificates are not configured, and the UTP handshake/approval have not been run in Unity. The project lockfile resolves NGO 2.14.0 and Unity Transport 2.6.0. `/health` remains an API/database check, not a gameplay-server health check.

The API change does not make `/health` a gameplay health check and does not report UDP server status. It also does not start, build, or configure the Unity dedicated server.

## Gameplay server status

The authenticated server list reads `GET /v2/game-server/island-39/status`. This endpoint reports `online: true` and a player count only while a private game-process heartbeat is fresh. It also returns the configured gameplay `host` and `port`; set `ISLAND39_GAME_HOST` and `ISLAND39_GAME_PORT` in the API environment. Defaults are `island39.local` and `7777`. Use the Mac's stable Bonjour/mDNS name `island39.local` so DHCP changes do not require a client update; the server certificate must continue to identify that name. The mobile client takes this endpoint from the API and has no gameplay-IP entry. The Dedicated Server must call `PUT /internal/v2/game-server/island-39/heartbeat` over HTTPS every 5 seconds with `X-Game-Server-Key` and `{"player_count": N}`. The count is bounded to 0–64 and the public status expires after 20 seconds without a heartbeat. The endpoint uses the same server secret as admission and shared-world snapshots. `/health` remains an API/database check.

The Unity Dedicated Server does not yet send this heartbeat because its `StartServer()` lifecycle is not implemented. Until that is wired and run, the client correctly displays the island as offline. A successful status request means only that the gameplay process recently reported itself; actual UDP connection and secure admission still need their own checks.

## Dedicated server shared-world snapshots

The private game server can read and write the four shared `Island 39` snapshots through `GET`/`PUT /internal/v2/world/Island%2039/{kind}`, where `{kind}` is `buildings`, `stations`, `resources`, or `drops`. These records use a server-only owner key and are isolated from the per-account `/v2/saves/{world}/{kind}` records. Requests require HTTPS and `X-Game-Server-Key` matching `GAME_SERVER_SHARED_SECRET`; never place this secret in a mobile build or logs.

`GET` returns the current `revision` and `payload`, or 404 when no snapshot exists. `PUT` with revision `0` creates a missing snapshot only; later writes must provide the revision just read and increment it atomically. Duplicate creation and stale writes return 409, so a server must stop and reconcile instead of overwriting newer state. The API does not import, migrate, or modify the Mac legacy saves. The Unity dedicated server is not wired to these endpoints yet, and no database integration run has been performed in the VPS environment.
