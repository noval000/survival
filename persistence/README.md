# Persistence API: game admission ticket contract

The API stores account sessions and snapshots. It is not the gameplay server. The game server listens on UDP `7777`; the Persistence API listens on HTTP(S) `8010`.

## Ticket endpoints

- An authenticated client requests `POST /v2/game-ticket` with its existing `Authorization: Bearer …` session. The endpoint requires HTTPS and returns a random ticket, the fixed world ID `Island 39`, and a 45-second lifetime. The database stores only the SHA-256 digest and binds the ticket to the exact session that requested it.
- The private game server calls `POST /internal/v2/game-ticket/consume` over HTTPS with `X-Game-Server-Key` and JSON `{ "ticket": "…" }`. The operation atomically deletes a valid ticket and returns its account ID and world ID. Reuse, expiry, logout, and session expiry are rejected. The endpoint fails closed unless `GAME_SERVER_SHARED_SECRET` is at least 32 characters.
- The server secret belongs only in the API/server environment. Never put it in the mobile client, a URL, or logs. Generate a deployment value locally (for example `openssl rand -hex 32`) and provide it to Compose as `GAME_SERVER_SHARED_SECRET`.

The current Compose file does not configure TLS. Both endpoints intentionally return `426 HTTPS required` until the API is served behind a correctly configured HTTPS reverse proxy and clients/server use that HTTPS URL. Do not send the long-lived session token or server secret over the current plain HTTP LAN connection. The gameplay client must pass only the short-lived ticket to NGO; that ticket is still visible to a network observer on the current unencrypted UDP transport, so admission is not ready for deployment until the gameplay transport protects it or the remaining LAN interception risk is explicitly addressed. The server-side NGO approval callback and client ticket request are not yet wired to these endpoints.

The API change does not make `/health` a gameplay health check and does not report UDP server status. It also does not start, build, or configure the Unity dedicated server.
