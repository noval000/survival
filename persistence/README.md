# Persistence API: game admission ticket contract

The API stores account sessions and snapshots. It is not the gameplay server. The game server listens on UDP `7777`; the Persistence API listens on HTTP(S) `8010`.

## Ticket endpoints

- An authenticated client requests `POST /v2/game-ticket` with its existing `Authorization: Bearer …` session. The endpoint requires HTTPS and returns a random ticket, the fixed world ID `Island 39`, and a 45-second lifetime. The database stores only the SHA-256 digest and binds the ticket to the exact session that requested it.
- The private game server calls `POST /internal/v2/game-ticket/consume` over HTTPS with `X-Game-Server-Key` and JSON `{ "ticket": "…" }`. The operation atomically deletes a valid ticket and returns its account ID and world ID. Reuse, expiry, logout, and session expiry are rejected. The endpoint fails closed unless `GAME_SERVER_SHARED_SECRET` is at least 32 characters.
- The server secret belongs only in the API/server environment. Never put it in the mobile client, a URL, or logs. Generate a deployment value locally (for example `openssl rand -hex 32`) and provide it to Compose as `GAME_SERVER_SHARED_SECRET`.

The current Compose file does not configure TLS. Both ticket endpoints and all `/v2/` routes intentionally return `426 HTTPS required` until the API is served behind a correctly configured HTTPS reverse proxy and clients/server use that HTTPS URL. When TLS terminates at a proxy, set `TRUSTED_HTTPS_PROXY_IPS` in the Compose environment to the proxy's exact source IP or narrow CIDR. The API trusts one `X-Forwarded-Proto: https` header only from those configured addresses; direct clients cannot enable trust by sending that header themselves. Wildcard trust, duplicate headers, and comma-separated values fail closed. Keep the API port private to the proxy and do not include broad networks that contain client devices.

Do not send the long-lived session token or server secret over the current plain HTTP LAN connection. The gameplay client must pass only a short-lived ticket to NGO; that ticket is still visible to a network observer on the current unencrypted UDP transport, so admission is not ready for deployment until the gameplay transport protects it or a reviewed proof-of-possession protocol addresses interception and replay. The server-side NGO approval callback and client ticket request are not yet wired to these endpoints. `/health` remains an API/database check, not a gameplay-server health check.

The API change does not make `/health` a gameplay health check and does not report UDP server status. It also does not start, build, or configure the Unity dedicated server.
