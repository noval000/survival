# Mac launchd wrapper for Island 39

These per-user launchd files are deployment scaffolding for the future Unity Dedicated Server build. They do not build Unity, configure a gameplay scene, migrate saves, or implement the server bootstrap. `run.sh` intentionally refuses to start unless the trusted local environment file sets `ISLAND39_DEDICATED_SERVER_READY=1`; do not set it until the dedicated Unity lifecycle and its scene have passed their checks.

## Prepare on the Mac

1. Build the actual Dedicated Server player from the original Unity project after `Island Survival > Validate Mac Dedicated Server Scene` succeeds. Do not substitute `SampleScene` or copy/overwrite the legacy save directory.
2. Copy this directory to a stable user-owned location, for example `~/IslandSurvival/tools/mac-island39-server/`.
3. Create `~/Library/Application Support/IslandSurvival/server.env` with the following values, using absolute paths:

   ```sh
   ISLAND39_SERVER_EXECUTABLE="$HOME/Applications/Island39Server.app/Contents/MacOS/IslandSurvival"
   ISLAND39_SERVER_LOG_DIR="$HOME/Library/Logs/IslandSurvival"
   ISLAND39_DATA_DIR="$HOME/Library/Application Support/IslandSurvival/Island39Server"
   ISLAND39_SERVER_PORT="7777"
   # Set to 1 only after dedicated bootstrap and scene validation are complete.
   ISLAND39_DEDICATED_SERVER_READY="0"
   # Keep ticket approval disabled until the API TLS proxy and certificates work.
   ISLAND39_REQUIRE_GAME_TICKET="0"
   ISLAND39_API_BASE_URL=""
   # Must match the API's GAME_SERVER_SHARED_SECRET; never put this in a plist or mobile build.
   ISLAND39_GAME_SERVER_SHARED_SECRET=""
   ISLAND39_SERVER_CERTIFICATE_FILE=""
   ISLAND39_SERVER_PRIVATE_KEY_FILE=""
   ```

   Keep this file owned by the Mac account and private: `mkdir -p "$HOME/Library/Application Support/IslandSurvival" && chmod 700 "$HOME/Library/Application Support/IslandSurvival"`; after creating it, run `chmod 600 "$HOME/Library/Application Support/IslandSurvival/server.env"`. Never put private-key contents or the API server secret in a mobile build, plist, or log. The current Unity checkout does not yet consume all of these values; the `DATA_DIR` path must not point at the legacy profile directory.
4. Do not set `ISLAND39_DEDICATED_SERVER_READY="1"` yet: the dedicated bootstrap is not implemented. After it is implemented and the scene/build are verified, set it and install launchd. For ticket approval, use the public HTTPS API base URL, a strong server secret matching the API configuration, and external certificate/key files; set `ISLAND39_REQUIRE_GAME_TICKET="1"` only after that setup is checked. These admission settings currently support the existing host code path, not a headless Dedicated Server. `launchd` will start the process at login, restart it after an exit, retain logs under `~/Library/Logs/IslandSurvival/`, and `caffeinate` will prevent system sleep while it runs.

## Operations

```sh
./launch-agent.sh status
./launch-agent.sh stop
./launch-agent.sh start
./launch-agent.sh uninstall
```

`stop` unloads the per-user agent. `uninstall` unloads it and removes only its generated plist. Neither script touches Unity project files or save data. To inspect application logs, read `~/Library/Logs/IslandSurvival/dedicated-server.log`; stdout/stderr from launchd are kept in adjacent files. Rotate logs during maintenance while the process is stopped.

The scripts have only had shell syntax checks in the VPS environment. `launchctl`, `plutil`, `caffeinate`, the Mac Unity build, port binding, persistence, crash restart, and sleep behavior still require the user's Mac acceptance run.
