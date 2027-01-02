# Сервер Island 39 для одной домашней сети

Используйте обычную учётную запись macOS. Нужны запущенный Docker Desktop с Compose, Python 3, OpenSSL 3 и Unity из Hub версии проекта с модулем Mac Dedicated Server. Сначала создайте сцену `IslandSurvival/Assets/_Game/Generated/Island 39.unity` на Mac, если её ещё нет. Закройте проект в Unity. Отключите VPN, если он перехватывает локальный маршрут. Не открывайте порты на роутере.

Из корня репозитория выполните `python3 tools/mac-island39-server/lan.py start`. Команда собирает приложение сервера, запускает отдельные контейнеры проекта island39lan и держит сервер в текущем терминале. В соседнем терминале выполните `python3 tools/mac-island39-server/lan.py status` и дождитесь подтверждения от Unity. Журнал находится в `~/Library/Application Support/IslandSurvivalLAN/logs/dedicated-server.log`.

Для запросов самого сервера `lan.py` добавляет к nginx локальный порт `127.0.0.1:18010`. Проверка мира и его загрузка используют этот порт с проверкой сертификата имени Bonjour. Сборка Unity отправляет туда же подтверждение доступности и проверяет билеты игроков. После обновления запускайте `start` для пересборки. В дальнейшем без изменений кода можно использовать `resume`. Телефоны продолжают подключаться по Wi-Fi на прежние порты.

Если Unity завершилась с кодом `198` и сообщением `No valid Unity Editor license found`, сборка остановилась до запуска контейнеров. В локальном терминале скрипт попытается открыть Unity Hub. Войдите в Hub заново, откройте **Settings → Licenses** и нажмите **Refresh**. После появления активной лицензии оставьте Hub открытым, закройте проект в редакторе и повторите `python3 tools/mac-island39-server/lan.py start`. Команда `resume` использует предыдущую сборку и не включает последние изменения. [Управление лицензиями Unity](https://docs.unity.com/en-us/hub/manage-license).

Если появилась ошибка HTTP 401 при проверке мира, сохраните строки перед ней и выполните `docker logs --tail 20 island39lan-https-1` и `docker logs --tail 20 island39lan-api-1`. Ключи и файлы окружения публиковать не нужно. Не удаляйте том базы.

- Скрипт использует текущее имя Bonjour Mac и частный IPv4. Нужны локальные соединения по TCP 8010 и UDP 7777. Разрешите локальную сеть в macOS и на телефонах. Гостевая сеть с изоляцией устройств не подойдёт.
- После первого запуска заново соберите клиенты из этой же копии проекта. В них должны попасть созданные файлы Island39OnlineHost, Island39OnlineCA и Island39OnlineLeaf из Assets/Resources. Закрытые ключи остаются на Mac. Не передавайте каталог IslandSurvivalLAN другим игрокам.
- Проверьте «Новый матч» с гостевой сессией. До входа подключение должно быть недоступно. На двух устройствах зарегистрируйте разные аккаунты, подключитесь к одному острову и проверьте число игроков через status. После выхода повторное подключение должно требовать входа. Режим локальной песочницы не проверяет этот сценарий.
- Остановите игровой процесс через Ctrl+C. Затем `python3 tools/mac-island39-server/lan.py stop` остановит контейнеры без удаления данных. При смене адреса Mac перезапустите сервер. Для неизменённого кода можно использовать `resume` вместо `start`. После обновления игры пересоберите сервер и клиентов.
- Для первого запуска нужен новый том базы island39lan. Аккаунты и исходное состояние хранятся в PostgreSQL. Изменения мира после инициализации живут в `~/Library/Application Support/IslandSurvivalLAN/data/island39-live` и не синхронизируются обратно в PostgreSQL. Для резервной копии сохраните и базу, и каталог Mac при остановленном сервере.

## Альтернативный ручной запуск через launchd

Следующие шаги относятся к отдельной конфигурации с фиксированным именем. Не запускайте её одновременно с lan.py. Можно задать частный адрес Mac в ISLAND39_BIND_IPV4 или оставить определение адреса по имени.

### Mac launchd wrapper for Island 39

These per-user launchd files provide deployment scaffolding for the Unity Dedicated Server. The Unity Editor command `Island Survival > Build Mac Dedicated Server` builds the validated Mac server player; the shell tools do not build Unity, migrate saves, or implement the playerless server bootstrap. `run.sh` intentionally refuses to start unless the trusted local environment file sets `ISLAND39_DEDICATED_SERVER_READY=1`; do not set it until the dedicated Unity lifecycle and its scene have passed their checks. `launch-agent.sh install` runs the same full configuration preflight as `run.sh --validate` before writing or loading a LaunchAgent, so missing admission/TLS settings or a legacy data path are rejected before launchd can enter a restart loop.

## Prepare on the Mac

### Keep the LAN address stable across DHCP changes

The authenticated catalog advertises `island39.local` and the game server certificate is issued for that exact name. Configure the Mac's Bonjour LocalHostName once, instead of entering its changing numeric IP on each client:

```sh
scutil --get LocalHostName
# If it is not island39, set the stable local name:
sudo scutil --set LocalHostName island39
scutil --get LocalHostName
dns-sd -G v4 island39.local
```

The last command stays open while resolving; confirm it reports the Mac's current LAN address, then press Ctrl-C. In the Persistence Compose environment, set `ISLAND39_GAME_HOST=island39.local` and recreate the API service so its authenticated server catalog uses the same name. The API endpoint is HTTPS on port `8010`; the Unity game listener is UDP on port `7777`. The Mac runner checks `scutil --get LocalHostName` before server startup and refuses to publish a heartbeat from a Mac whose Bonjour name does not match. After a router/DHCP change, verify `dns-sd -G v4 island39.local` again; clients continue using the same name.

Changing `LocalHostName` requires administrator privileges. If the name is already assigned to another device on the LAN, choose and provision a different stable hostname consistently in the API, certificate, client trust configuration, and runner before enabling the service; the current MVP is deliberately pinned to `island39.local` and will fail closed for another name.

Before any migration work, stop the game and run the read-only legacy save audit. It reports file names, byte sizes, SHA-256 hashes, JSON validity, structural checks against the current Unity buildings/resources/drops/profile formats, scene/profile revisions, collection counts, and `.bak` availability. Reads are bounded to 120,000 bytes for world snapshots and 8 MiB for player profiles, matching the migration tool's accepted input sizes; oversized files are reported without loading or hashing their contents. Station records are checked for a Unity-supported station kind, finite in-range transform and unique rounded station key, matching the network loader's reconciliation rules. Structural checks do not replace Unity's full semantic validation or confirm that a file belongs to the intended scene. The audit never writes to the save directory and does not print inventory values or record contents. Symlinks are reported without following them. A hash is an identity check, not proof that a file is the correct or complete Island 39 state.

```sh
python3 ./audit-legacy-saves.py
# Or specify the exact save directory explicitly:
python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"
```

Save the output locally for review and share only the metadata needed to identify the legacy world and station profile. Do not copy, rename, edit, or migrate original files or backups during this audit. If any file says `stable_during_read: false`, stop the game and repeat it.

## Stage and import the legacy Island 39 world

Do not run this step until the original `Island 39` scene has passed the Unity scene preflight, you have explicitly identified the correct legacy profile containing that scene's stations, and you have made and checked a separate backup of the original save directory including available `.bak` files. The tool below reads the three world snapshots and the explicitly selected profile, validates their schemas/IDs/revisions, scene binding and station reconciliation keys, then creates a new private backup of the four source files plus any adjacent `.bak` recovery companions and verifies each copied SHA-256. The manifest records absent companions too, so a later appearance, removal, or change makes an idempotent retry stop for review. Legacy building version 1 is normalized in the staged payload to the tier-1/250-health defaults used by `HouseBuilder`; source bytes and the backup remain unchanged. Version 2 buildings are checked against the Unity record limits and rounded reconciliation keys before import. Migrated station snapshots include the capability flags emitted by `PlayerInventory.NetworkStations()`. It never writes to the original save directory. The private backup includes the selected player profile and therefore may contain inventory data.

First run only a dry preparation (no API request). Choose a backup path that does not exist and is outside the original save directory:

```sh
python3 ./migrate-legacy-world.py \
  --save-dir "$HOME/Library/Application Support/DefaultCompany/IslandSurvival" \
  --profile "$HOME/Library/Application Support/DefaultCompany/IslandSurvival/player<confirmed-id>.json" \
  --backup-dir "$HOME/Library/Application Support/IslandSurvival/legacy-import-2026-12-17"
```

Review the printed filenames and hashes against the read-only audit. The dry run must complete and the tool must report its checked backup. Keep the external backup of the complete original directory as well. The apply run may reuse that exact `--backup-dir` only when its private manifest and all source hashes still match; a changed source or backup stops the run. Only then, with the original project stopped and `Island 39` scene confirmed, set `ISLAND39_API_BASE_URL` to the actual HTTPS Persistence API URL and `ISLAND39_GAME_SERVER_SHARED_SECRET` in the current shell using the server-side secret. Never put the secret in a command argument or print it. For a private/local API CA, also set `ISLAND39_SERVER_CA_FILE` to its public certificate path or pass `--ca-file "/absolute/path/to/ca.pem"`; the migration validates the API certificate against that CA and rejects redirects before forwarding the secret. When unset, Python's system certificate trust is used. Apply using the same paths and both explicit confirmations:

```sh
python3 ./migrate-legacy-world.py \
  --save-dir "$HOME/Library/Application Support/DefaultCompany/IslandSurvival" \
  --profile "$HOME/Library/Application Support/DefaultCompany/IslandSurvival/player<confirmed-id>.json" \
  --backup-dir "$HOME/Library/Application Support/IslandSurvival/legacy-import-2026-12-17" \
  --scene-validated --backup-confirmed --apply
```

The API call is HTTPS-only and uses the existing atomic four-snapshot endpoint. HTTP 409 is a stop condition: do not retry with edited data or clear server rows. Inspect server snapshot revisions/payloads through the operator's approved process. If the response is ambiguous, verify API state before trying again; the API accepts only an identical idempotent retry at initial revision. The script prints hashes and result only; it does not print inventory/station content, tokens, or the shared secret. Its flags record operator assertions and do not replace the actual scene review or external backup verification.

1. In the original Unity project run `Island Survival > Validate Mac Dedicated Server Scene`, then `Island Survival > Build Mac Dedicated Server`. The build command includes only the validated `Island 39` scene, selects the macOS Dedicated Server subtarget, and refuses to replace an existing `Island39Server.app`; choose a new output folder. Do not substitute `SampleScene` or copy/overwrite the legacy save directory. A successful build alone does not mean the Unity Dedicated runtime or migration is ready; keep `ISLAND39_DEDICATED_SERVER_READY="0"` until that lifecycle and the Mac acceptance checks are complete.
2. Copy this directory to a stable user-owned location, for example `~/IslandSurvival/tools/mac-island39-server/`.
3. Create `~/Library/Application Support/IslandSurvival/server.env` with the following values, using absolute paths:

   ```sh
   ISLAND39_SERVER_EXECUTABLE="$HOME/Applications/Island39Server.app/Contents/MacOS/IslandSurvival"
   ISLAND39_SERVER_LOG_DIR="$HOME/Library/Logs/IslandSurvival"
   ISLAND39_DATA_DIR="$HOME/Library/Application Support/IslandSurvival/Island39Server"
   ISLAND39_SERVER_PORT="7777"
   # Runner waits up to this many seconds for the API and complete world bundle.
   ISLAND39_API_STARTUP_TIMEOUT_SECONDS="120"
   # Set to 1 only after dedicated bootstrap and scene validation are complete.
   ISLAND39_DEDICATED_SERVER_READY="0"
   # Dedicated startup will refuse to run until all admission settings are valid.
   ISLAND39_REQUIRE_GAME_TICKET="1"
   ISLAND39_API_BASE_URL="https://api.example.test/persistence"
   # Must match the API's GAME_SERVER_SHARED_SECRET; never put this in a plist or mobile build.
   ISLAND39_GAME_SERVER_SHARED_SECRET=""
   ISLAND39_SERVER_CERTIFICATE_FILE="$HOME/Library/Application Support/IslandSurvival/game-server.crt.pem"
   ISLAND39_SERVER_PRIVATE_KEY_FILE="$HOME/Library/Application Support/IslandSurvival/game-server.key.pem"
   ISLAND39_SERVER_CA_FILE="$HOME/Library/Application Support/IslandSurvival/transport-pki/island39-root-ca.crt.pem"
   ```

   Before filling the certificate paths, provision the local TLS identity into a new private directory. The script refuses to overwrite any generated file and creates a root CA plus a server certificate for `island39.local`:

   ```sh
   ./create-transport-certificates.sh "$HOME/Library/Application Support/IslandSurvival/transport-pki"
   ./install-client-ca.sh "$PWD/IslandSurvival" \
     "$HOME/Library/Application Support/IslandSurvival/transport-pki"
   ```

   Set `ISLAND39_SERVER_CERTIFICATE_FILE` to `island39-server.crt.pem` and `ISLAND39_SERVER_PRIVATE_KEY_FILE` to `island39-server.key.pem` in the generated directory. The CA and server private keys are created with mode `600`; keep the root CA key offline after issuing the server certificate. Only the public CA certificate belongs in the mobile Unity project. Do not copy either key into `Assets`, commit it, or send it in logs. `install-client-ca.sh` verifies the CA signing constraints and the server certificate chain/exact `island39.local` hostname, rejects private-key material, then atomically creates (without replacing) `IslandSurvival/Assets/Resources/Island39ServerCA.txt`. If that asset already exists, stop and inspect it instead of overwriting it. The public CA asset must be included in the iOS/Android build; clients reject any other CA/hostname. The certificate generator checks its generated chain and hostname with the Mac's OpenSSL before reporting success.

   Keep this file owned by the Mac account and private: `mkdir -p "$HOME/Library/Application Support/IslandSurvival" && chmod 700 "$HOME/Library/Application Support/IslandSurvival"`; after creating it, run `chmod 600 "$HOME/Library/Application Support/IslandSurvival/server.env"`. Create the configured `ISLAND39_DATA_DIR` as a private directory too (`mkdir -m 700 -p "$HOME/Library/Application Support/IslandSurvival/Island39Server" && chmod 700 "$HOME/Library/Application Support/IslandSurvival/Island39Server"`). The preflight refuses a symlink, non-regular file, different owner, or any group/other access before it sources `server.env`. It applies the same checks to the external private key. Never put private-key contents or the API server secret in a mobile build, plist, or log. `run.sh` exports the configured data directory, UDP port, API/admission settings and certificate paths to the Unity process and passes the configured CA path to the HTTPS world-readiness probe. Before either launch or `--validate` succeeds, it checks that the server certificate is current, has an exact `DNS:island39.local` subject alternative name, chains to the configured public CA file for server authentication, and matches the configured private key. The CA must be a readable regular file and cannot be a symlink. A longer name that merely starts with `island39.local` is rejected. The port is validated and passed both as `ISLAND39_SERVER_PORT` and `-island39ServerPort`; Unity rejects conflicting values. `ISLAND39_DATA_DIR` must be a separate sibling tree, not the legacy profile directory, one of its children, or one of its parents. The preflight resolves existing symlinks before checking for overlap and fails before launchd writes or starts a job.
4. Do not set `ISLAND39_DEDICATED_SERVER_READY="1"` yet: the dedicated bootstrap is not implemented. After it is implemented and the scene/build are verified, set it and install launchd. `run.sh` refuses startup unless ticket admission is explicitly `1`, the API URL starts with HTTPS, the server secret is at least 32 characters, and the external certificate, matching private key, and verifying public CA are available. Before starting Unity, it then waits up to `ISLAND39_API_STARTUP_TIMEOUT_SECONDS` (10–600 seconds, default 120) for the authenticated API bundle endpoint to return all four valid, positive-revision world snapshots. The readiness probe rejects HTTP redirects so the private game-server key remains bound to the configured API URL. If Docker/Persistence API is stopped, migration is incomplete, or TLS/authentication fails, the game process is not started; launchd may retry after its throttle interval. The wait uses the public CA file and does not print the server key or response body. Start Docker Desktop and the Persistence Compose stack before starting the game service; the runner does not install or start Docker. The API secret and private key stay out of the plist, mobile build, and logs. These admission settings currently support the existing host code path, not a headless Dedicated Server. `run.sh` serializes launchd and manual launches with a kernel-managed lock in `ISLAND39_DATA_DIR`; a second concurrent launch exits without starting Unity, and a crash releases the lock automatically. Keep that directory dedicated to this one Island 39 server process. `launchd` will start the process at login, restart it after an exit, retain logs under `~/Library/Logs/IslandSurvival/`, and `caffeinate` will prevent system sleep while it runs.

## Operations

```sh
./launch-agent.sh status
./launch-agent.sh stop
./launch-agent.sh start
./launch-agent.sh uninstall
```

`stop` unloads the per-user agent so `KeepAlive` does not immediately restart it. `start` validates the current configuration and verifies that the installed plist is a regular file owned by the current account, with the expected Island Survival label, runner, and environment-file path. A symlink, malformed plist, or unrelated launch configuration is rejected before `launchctl` is called. The generated plist sets a deterministic `PATH` that includes Apple Silicon and Intel Homebrew prefixes as well as macOS system tool directories; launchd does not inherit the interactive shell's PATH, and the runner needs `python3` and `openssl` for API readiness and certificate validation. Install Python 3 and OpenSSL on the Mac through the user's usual development setup and confirm those commands are available in one of these directories before enabling the service. It then loads the existing plist with `launchctl bootstrap` when it is unloaded or restarts the loaded job with `kickstart`. `uninstall` unloads the job and removes the plist only after verifying that the plist belongs to this installation. If the plist is missing, it leaves launchd alone because a matching label cannot identify an unknown loaded job. Neither script touches Unity project files or save data. To inspect application logs, read `~/Library/Logs/IslandSurvival/dedicated-server.log`; stdout/stderr from launchd are kept in adjacent files. Rotate logs during maintenance while the process is stopped.

VPS checks cover shell syntax and fail-closed configuration cases only. `launchctl`, `plutil`, `caffeinate`, Unity environment inheritance in a Mac player, the Mac Unity build, port binding, persistence, crash restart, and sleep behavior still require the user's Mac acceptance run.

## Two-device acceptance after the bootstrap is ready

Do not run this while `ISLAND39_DEDICATED_SERVER_READY` is `0`, and keep `ISLAND39_DATA_DIR` in a separate sibling tree with no path overlap with the legacy profile directory. Keep an untouched copy of the original `Island 39` saves and their `.bak` files before the first migration. The server migration must report the source snapshot/revision and its backup destination before it is allowed to write.

On the Mac, open the original Unity `6000.3.29f1` project, keep the existing `Island 39` scene, run `Island Survival > Validate Mac Dedicated Server Scene` and `Island Survival > Build Mac Dedicated Server` into a new output folder, and configure the built executable and separate data directory in `server.env`. The service must still refuse to start while `ISLAND39_DEDICATED_SERVER_READY="0"`; do not install/load it until the playerless lifecycle, scene, migration, and admission checks have passed. Then install and inspect the per-user service:

```sh
chmod 600 "$HOME/Library/Application Support/IslandSurvival/server.env"
./launch-agent.sh install
./launch-agent.sh status
```

On two separate iOS/Android devices, register or sign in with two different accounts and connect to **Наш остров — Island 39**. Confirm that both clients show the same existing seven buildings and two drops, and that resource nodes and stations match the preserved world. Make one harmless, reversible world change and verify it appears on the other client. Exit both clients, then confirm `./launch-agent.sh status` still reports the server process running. Restart with `./launch-agent.sh stop` followed by `./launch-agent.sh start`; reconnect both accounts and verify the same world, each account's separate inventory, and the world change. Check `~/Library/Logs/IslandSurvival/dedicated-server.log` for successful snapshot/revision writes and absence of startup or persistence errors; redact credentials before sharing logs.

If the scene preflight, migration backup, snapshot validation, admission, or persistence check fails, stop the service and preserve both the original saves and the server data directory for diagnosis. This acceptance scenario is a user procedure, not a result observed from the VPS.
