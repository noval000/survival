# 2026-12-17 — Перепроверка доступных исправлений прямого P0 (HEAD `43ce4d0`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены чистое исходное дерево, ветка `feature/unity-migration`, Git-история и реальные исходники `SandboxNetwork`, профильных компонентов, Persistence API, меню авторизации/каталога, мобильных контролов, Mac migration audit и launchd wrappers.
- [x] Подтверждён незавершённый P0.1: режим `RequestedMode == 1` ожидает локальный профиль хоста и запускает `StartHost()`; dedicated `StartServer()` и server-owned lifecycle четырёх shared snapshots/станций и account-owned player profiles не подключены. `run.sh` и launchd installer корректно остаются fail closed. Подмена запуска без server bootstrap и сверки фактических scene/save inputs может открыть пустой или неверный мир.
- [x] Перепроверены P0.2–P0.4: регистрация/вход и session validation предшествуют каталогу; admission повторно проверяется игровым сервером по одноразовому ticket; онлайн-статус строится по Dedicated heartbeat; initial sync проверяет четыре снимка, имеет повтор/таймаут; menu/mobile UI содержит русские состояния, Safe Area и проверки адаптивной раскладки. Нового независимого доступного исправления этого же P0 не выявлено.
- [x] `python3 -m unittest discover -s tests -q` — 116 тестов, `OK (skipped=1)` (ASGI API тест пропущен из-за отсутствующих зависимостей Persistence API). Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, LOD и 111 GUID) и `git diff --check`.
- [ ] Нет `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; в checkout только `SampleScene.unity`. Не выполнялись C# compilation, Editor scene/CA audits, HTTPS/PostgreSQL runtime, миграция, Dedicated Mac build/runtime/launchd/sleep или two-device acceptance. Mac originals и `.bak` не читались и не менялись. Python/static checks не подтверждают Unity/runtime.
- [x] Актуальный статус ROADMAP обновлён. `.priority-task-done` не создан: P0.1 заблокирован отсутствующими Mac-входами, а условие создания запрещает маркер при блокировках. Commit/push не выполнялись.

**Точный следующий шаг P0.1 на Mac:** в оригинальном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной сценой Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, полный Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию originals/`.bak`. Не менять оригиналы и не передавать inventory, credentials, secrets или keys. После получения результатов продолжить Dedicated bootstrap/CAS/account profile lifecycle; затем Mac build/launchd/sleep и двухустройственную приёмку.

# 2026-12-17 — Перепроверка доступного объёма P0 (HEAD `d4ed882`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout `feature/unity-migration`, исходное рабочее дерево чистое. Прослежены текущие вызовы регистрации/входа/проверки сессии, списка серверов и ticket, `SandboxNetwork` startup/initial sync, компонентов мира/профиля, Editor scene preflight и Mac scripts.
- [x] P0.1 остаётся открытым: `RequestedMode == 1` ожидает локальный `HostProfileReady` и запускает `StartHost()`. Dedicated `StartServer()` и server-owned lifecycle shared buildings/resources/drops/stations вместе с account-owned профилями не интегрированы. Не переключал этот путь: в checkout отсутствуют исходная сцена `Island 39` и подтверждённый аудит исходных снимков/профиля станций, от которых зависит безопасный bootstrap и миграция.
- [x] Проверены независимые пути P0.2–P0.4: доступ к списку требует валидной сессии; подключение повторно проверяет сессию, онлайн-статус gameplay heartbeat и получает одноразовый ticket; initial sync требует четыре snapshot и имеет retry/timeout; главное меню и игровые касания используют Safe Area и проверки адаптивной раскладки. Нового независимого доступного исправления не обнаружено.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: требования Persistence API отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` прошли; валидатор сообщил 14 GLB, 4 ряда LOD и 111 Unity GUID.
- [ ] В окружении отсутствуют `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; доступна только `IslandSurvival/Assets/Scenes/SampleScene.unity`. C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, миграция Mac saves, Dedicated build/runtime/launchd, проверка сна и приёмка на двух устройствах не выполнялись. Исходные Mac saves и `.bak` не читались и не менялись.
- [x] Обновлены текущий статус в `ROADMAP.md` и эта запись. Unity-исходники не менялись, потому что единственный незавершённый связанный блок требует отсутствующие Mac scene/save inputs; соседние P0 пути перепроверены. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались; `AGENTS.md`, CI/CD и Git settings не менялись.

**Точная следующая задача P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной сценой Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После этих входов продолжить Dedicated bootstrap/CAS/account profile lifecycle, затем Mac build/launchd/sleep/two-device acceptance.

# 2026-12-17 — Статус каталога только для Dedicated Server (P0.2)

- [x] Изучены `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, текущие исходники и Git-история; рабочая ветка `feature/unity-migration`, исходный `HEAD e7a478d`.
- [x] Исправлено ложное отображение официального сервера: API heartbeat требует `server_mode: "dedicated"`; Unity сериализует это поле и посылает heartbeat только при `IsServer && IsListening && !IsHost`. LAN-процесс `StartHost()` больше не может обновить online-состояние списка. Проверки покрывают допустимый Dedicated режим, host/client/stopped отказы и существующий лимит игроков.
- [x] Обновлены контрактные API-проверки и `persistence/README.md`. Схема PostgreSQL не менялась.
- [x] `python3 -m unittest tests.test_game_server_status -v`: 5 passed. `python3 -m unittest discover -s tests -v`: 113 tests, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`.
- [ ] ASGI endpoint-тесты heartbeat пропущены из-за отсутствующих FastAPI/Pydantic/psycopg/httpx; Unity Editor self-check и C# compilation недоступны. `StartServer()` ещё не интегрирован, поэтому фактический Dedicated heartbeat и Unity JSON сериализация на Mac не проверены. API/PostgreSQL runtime и устройства не запускались.
- [ ] P0 остаётся открытым. Режим `RequestedMode == 1` по-прежнему требует host profile и запускает `StartHost()`; Dedicated snapshots/stations/account-profile lifecycle не интегрированы. Исходная сцена `Island 39`, Editor audit, Mac metadata audit, CA status и подтверждение отдельной проверенной копии отсутствуют; Mac saves и `.bak` не читались и не менялись. `.priority-task-done`, commit и push не создавались.

**Следующий шаг:** на Mac выполнить `Validate Mac Dedicated Server Scene`, `Check UTP Certificate Configuration` и read-only `audit-legacy-saves.py` с точными входами, описанными в верхней записи `ROADMAP.md`; после подтверждения безопасно интегрировать `StartServer()` и server-owned snapshot/profile lifecycle. Затем проверить настоящую сборку/автозапуск и два устройства. Не выдавать пройденные Python-контрактные тесты за Unity runtime.

# 2026-12-17 — Перепроверка доступных работ прямого P0 (HEAD `f37cebb`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `feature/unity-migration`, Git-история и реальные исходники `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu, mobile controls, persistence API, migration tooling и Mac launch wrappers.
- [x] По вызовам подтверждено, что `RequestedMode == 1` по-прежнему ждёт `PlayerInventory.HostProfileReady`, использует profile-bound local loaders, а `OpenSession(true)` запускает `StartHost()`. В Unity отсутствует интеграция Dedicated `StartServer()`/server-owned загрузки и CAS-сохранения четырёх snapshot/account profile lifecycle.
- [x] Перепроверены доступные P0.2–P0.4 пути: registration/login и обязательная проверка сессии, gameplay heartbeat перед списком серверов и перед допуском, одноразовый admission ticket/server binding, русский menu flow, Safe Area и адаптация мобильных зон. Независимой безопасной правки в текущих доступных входных данных не найдено. Mac launch/stop/launchd scaffolding, fail-closed configuration, sleep wrapper, legacy audit/migration tooling и Dedicated scene preflight уже присутствуют.
- [x] `python3 -m unittest discover -s tests -v`: 113 обнаружено, 112 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API), итог `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] Unity, UnityEditor и C# компиляторы недоступны; checkout содержит только `SampleScene`, нет исходной `Island 39`, Editor-аудита сцены, read-only metadata audit существующих Mac snapshots/выбранного профиля станций, CA status и подтверждения отдельной полной проверенной копии. Реальные Mac saves и `.bak` не читались и не менялись. Не запускались C# compilation, Editor self-checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/runtime/launchd, проверка сна Mac и два устройства.
- [x] Обновлён актуальный статус `ROADMAP.md`. Игровые исходники не менялись: без подтверждения сцены и источника данных нельзя безопасно подключить серверный bootstrap так, чтобы сохранить общий `Island 39`; P0 остаётся открытым, `.priority-task-done` не создан. Коммит и push не выполнялись.

**Точный следующий шаг P0.1 на Mac:** в исходном проекте Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После этих входов реализовать и проверить Dedicated bootstrap/CAS/account profile lifecycle; затем Mac build/launchd, sleep и two-device acceptance.

# 2026-12-17 — Перепроверка доступного объёма прямого P0 (HEAD `4153219`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD 4153219`, рабочее дерево исходно чистое. Просмотрены Git-история и реальные цепочки `SandboxNetwork`, `PlayerInventory`, MainMenu, gameplay heartbeat/admission, snapshot/profile API и Mac wrappers.
- [x] Подтверждён открытый P0.1: режим сервера ждёт `PlayerInventory.HostProfileReady`, использует локальные profile-bound loaders и `OpenSession(true)` вызывает `StartHost()`. Dedicated `StartServer()` с server-owned загрузкой/CAS четырёх shared snapshots и станций и account-owned profile lifecycle не подключён. Не заменять host path одним вызовом `StartServer()` до аудита исходной сцены, станций и сохранений.
- [x] Повторно проверены доступные P0.2–P0.4: registration/login используют существующие endpoints; session validation предшествует server list; endpoint/status берутся из gameplay heartbeat; подключение получает single-use ticket; бесплатная LAN песочница отдельна; MainMenu применяет Safe Area и адаптацию ориентации. Нового независимого исправимого дефекта в этих путях не найдено.
- [x] `python3 -m unittest discover -s tests -v`: 113 обнаружено, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; checkout содержит только `SampleScene`. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/runtime/launchd, предотвращение сна Mac и два устройства. Исходная `Island 39`, Mac saves и `.bak` здесь недоступны; оригиналы не читались и не менялись.
- [x] Обновлены этот журнал и `ROADMAP.md`. Игровые исходники не менялись, поскольку оставшаяся безопасная реализация Dedicated lifecycle требует недоступных scene/save audit inputs. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались.

**Следующий точный шаг P0.1 на Mac:** открыть оригинальный проект Unity `6000.3.29f1` с существующей `Island 39`, включить её единственной сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не менять originals/`.bak`, не передавать inventory/секреты/ключи. После этих входов продолжить server-owned Dedicated bootstrap/CAS/account profile; затем Mac build/launchd и two-device acceptance.

# 2026-12-17 — Перепроверка доступных P0-работ (HEAD `0a0379f`)

- [x] Прочитаны `AGENTS.md`, актуальные статусы `ROADMAP.md`/`DEVELOPMENT_LOG.md`, исходники и недавняя Git-история; подтверждены ветка `feature/unity-migration`, `HEAD 0a0379f` и чистое исходное рабочее дерево. Изучены startup/admission/heartbeat/initial sync в `SandboxNetwork`, профиль и станции `PlayerInventory`, shared-world loader/persistence, `MainMenu` auth/catalog, API CAS/migration и Mac launch wrappers.
- [x] Подтверждён открытый P0.1 разрыв: `StartSession(1)` ждёт локальную загрузку host-профиля и снимков, `OpenSession(true)` через `Connect(true)` вызывает `StartHost()`. Server-owned загрузка/запись четырёх CAS snapshots и станций и account-owned профиль не подключены к Dedicated lifecycle. Изменять startup на `StartServer()` без источника/ревизий состояния и проверки исходной сцены небезопасно.
- [x] Повторно проверены доступные соседние пути P0.2–P0.4: регистрация/вход и session validation до каталога; status игрового процесса по heartbeat; ticket admission на игровом server path; клиентский initial-sync timeout/error/retry; Safe Area и русские состояния; fail-closed Mac wrapper. Отдельной независимой дефектной правки по доступным исходникам не найдено.
- [x] Доступные проверки завершились: `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), итог `OK (skipped=1)`; `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py` — код 0; `bash -n tools/mac-island39-server/*.sh` — код 0; `python3 tools/validate_game_models.py` — 14 GLB, 4 ряда LOD и 111 Unity `.meta` GUID прошли статическую проверку; `git diff --check` — код 0.
- [ ] Нет Unity/UnityEditor/C# компилятора; checkout содержит только `SampleScene`, нет аудита исходной `Island 39`, публичного CA status, read-only metadata Mac saves/station profile и подтверждения отдельной полной проверенной копии. Mac saves и `.bak` не читались и не менялись. Не проверялись Unity/C# compilation, Editor checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/runtime/launchd и два устройства. Python unit tests не подтверждают эти интеграции.
- [x] Игровые исходники, сцены, `.meta`, API, tools, CI/CD, Git-настройки и `AGENTS.md` не менялись; обновлены только актуальный статус `ROADMAP.md` и этот журнал. `.priority-task-done`, commit и push не создавались.

**Точная следующая задача P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не передавать inventory/токены/секреты/ключи и не менять originals/`.bak`. После получения входов подключить проверенный server-owned Dedicated bootstrap, snapshots/stations CAS и account-owned profile lifecycle; затем выполнить Mac build/launchd и двухустройственную приёмку.

# 2026-12-17 — Возврат к авторизации при истечении сессии из списка серверов (P0.2)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены история и ветка `feature/unity-migration` (`HEAD 7b3c610`, исходное рабочее дерево чистое). Прослежены повторная проверка `/v2/session`, выдача `/v2/game-ticket` и UI-состояния `MainMenu.AuthorizeAndConnect`.
- [x] Исправлен сценарий истёкшей сессии во время подготовки подключения: HTTP 401 при повторной проверке сессии или запросе билета очищает локальную сессию, возвращает пользователя из списка серверов на экран входа и показывает русское сообщение. Ошибки сети/временного ответа сохраняют экран сервера и дают повторить запрос, не очищая рабочую сессию и не изображая успех.
- [x] Исправлена устаревшая формулировка в `IslandSurvival/README.md`: одноразовый ticket admission действительно проверяется на стороне существующего host path при включённой конфигурации; Dedicated `StartServer` и загрузка account-owned профиля ещё не реализованы.
- [x] Статическая проверка изменённого метода подтвердила возврат на экран входа после 401 обеих API операций и сохранение серверного retry-сообщения при временных ошибках. Это проверка исходного текста, не C# compilation или Unity UI test.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: не установлены зависимости Persistence API). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; изменение C# не компилировалось и Main Menu Editor checks не запускались. Не выполнялись API/PostgreSQL/TLS runtime, Unity Editor/Player, Mac launchd и устройства. Python/fake-DB проверки не подтверждают этот UI-переход в runtime.

P0 остаётся открытым. Режим `RequestedMode == 1` всё ещё зависит от профиля host player и `StartHost()`; Unity не подключает server-owned CAS snapshots/stations, heartbeat или account-owned player lifecycle. Исходная сцена `Island 39`, фактические Mac saves/station profile, CA и подтверждение отдельной проверенной копии на VPS недоступны. `.priority-task-done`, commit и push не создавались.

Следующий шаг на Mac в рамках P0.1: в исходном Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`, передать Console-иерархию `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata трёх shared snapshots и подтверждённого station profile, подтвердить отдельную проверенную копию. Оригиналы/`.bak` и inventory не передавать и не менять. По входам закончить Dedicated `StartServer`, server-owned snapshots/stations/CAS, миграцию, account-owned player и heartbeat; затем выполнить Mac build/launchd и приёмку на двух устройствах.

# 2026-12-17 — P0.1: fail-closed аудит malformed drop transforms

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `DropPersistence.ValidStack`, legacy save audit, migration tests и история Git. Работа ведётся в `feature/unity-migration`, исходный checkout был чистым на `HEAD ea0971d`.
- [x] Исправлен дефект в `audit-legacy-saves.py`: раньше валидатор вызывал `.get()` у `position` до проверки типа. Некорректные данные вроде null/array завершали весь аудит необработанным исключением. Теперь он формирует `schema_validation.valid: false` с причиной `drop transform is invalid` и продолжает read-only отчёт. Добавлен регрессионный тест для null/array position и null rotation.
- [x] Изменены только `tools/mac-island39-server/audit-legacy-saves.py` и `tests/test_legacy_save_audit.py`; тест использует временные fixtures, реальные Mac saves и `.bak` не читались/не менялись.
- [x] Целевая проверка `python3 -m unittest tests.test_legacy_save_audit -v`: 11 passed. Полная `python3 -m unittest discover -s tests -v`: 113 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), итог `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 ряда LOD, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Это тестирование Python audit/tooling и существующих contract tests, не Unity или production integration. Unity/UnityEditor/C# компиляторы и исходная `Island 39` недоступны; не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/launchd, проверка сна Mac и два устройства.
- [ ] P0 остаётся открытым: `SandboxNetwork.StartSession(1)` зависит от профиля хоста и `OpenSession(true)` запускает `StartHost()`. Server-owned Dedicated snapshots/stations CAS и account-owned profile lifecycle не подключены. `.priority-task-done`, commit и push не создавались. AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не изменялись.

**Точная следующая задача P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не передавать inventory/секреты/ключи и не менять originals/`.bak`. После входов продолжить Dedicated lifecycle/CAS и account profile; затем Mac build/launchd/two-device acceptance.

# 2026-12-17 — Совместимость и проверка legacy-построек Island 39 (P0.1)

- [x] Прочитаны `AGENTS.md`, актуальный статус `ROADMAP.md`, последние записи `DEVELOPMENT_LOG.md`, история и исходный код на чистой ветке `feature/unity-migration`. Прослежены `HouseBuilder.RestoreBuildings`/`CreateBuilding`/`IsValidBuildingSnapshot`, LAN `TryIndexBuildings`/initial sync, миграционный staging и shared-world API CAS/migration.
- [x] Установлено, что Mac staging и API ранее принимали building snapshot version 1 как готовый shared snapshot, а Unity LAN validation/initial sync принимает только version 2. Такой импорт мог оставить клиентов без подтверждённого снимка построек и бесконечно задержать готовность. `migrate-legacy-world.py` теперь канонизирует только staged v1 payload в v2, используя legacy `HouseBuilder` defaults (tier 1, health 250, decay 0) и сохраняя `open`/`lockData`; исходники и их backup не меняются.
- [x] Staging и API проверяют Unity record bounds, health/tier/decay, door/open и lock constraints, координаты с Float32-представлением и уникальность reconciliation key с тем же округлением позиции до 0.01, что `SandboxNetwork.BuildingKey`. API принимает только канонический v2 и не допускает такие записи ни в миграции, ни в CAS updates.
- [x] Добавлены регрессии v1→v2 без изменения исходных байтов, сохранения двери/замка, дубликатов ключей после округления, нечисловых/переполненных координат и отказа API до открытия DB для некорректных building snapshots.
- [x] Целевые проверки `python3 -m unittest tests.test_legacy_world_migration_tool tests.test_server_world_snapshots -v` — 24 passed. Полная `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены).
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Это статические проверки Python/shell/patch, не Unity runtime.
- [ ] Unity/C# compilation и Editor-check недоступны на VPS; API использовал fake DB, а не работающий PostgreSQL/HTTPS. Не проверялись исходная сцена, реальные Mac saves, миграция, Dedicated Player, launchd и мобильные устройства.

P0 остаётся открытым: Unity режим 1 всё ещё ждёт профиль host player и запускает `StartHost`; Dedicated `StartServer`, server-owned CAS lifecycle со станциями, heartbeat и account-owned player lifecycle не реализованы. `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac: открыть исходный Unity `6000.3.29f1`, включить прежнюю `Island 39` в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`, передать Console reports и результат CA-проверки. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/revision/count/backup metadata и подтвердить отдельный полный проверенный backup и правильный профиль со станциями. Оригиналы и `.bak` не менять. По подтверждённому отчёту продолжить исключительно P0.1: интеграция Dedicated server-owned load/save, auth-bound player lifecycle, heartbeat, build и launchd.

---

# 2026-12-17 — Безопасная подготовка и импорт legacy мира Island 39 (P0.1)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и `git log`; подтверждены `feature/unity-migration`, `HEAD 987f6c9` и чистое исходное рабочее дерево. Изучены формат legacy snapshots и профильных станций, атомарный endpoint `migrate-legacy`, read-only audit и Mac launch wrappers.
- [x] Добавлен `tools/mac-island39-server/migrate-legacy-world.py`: требует явно выбранный профиль со станциями, проверяет привязку профиля к Island 39, схемы четырёх снимков, непустые подтверждённые buildings/drops, уникальные ID ресурсов/drops, лимиты API и стабильность файлов при чтении. Создаёт только новый каталог вне оригинальных saves, копирует три snapshots и выбранный профиль с mode 600, пишет manifest с SHA-256 и перепроверяет копии. По умолчанию API не вызывается; применение требует `--apply`, явных `--scene-validated`/`--backup-confirmed`, HTTPS и server secret из окружения. Ответ 409 — стоп без автоматической замены или повтора с изменёнными данными. Оригиналы, `.bak` и server snapshots tool не удаляет и не перезаписывает.
- [x] Добавлено шесть регрессий на временных fixture-файлах: копирование/хеши, отказ при пустом мире до создания backup, отказ при backup path overlap/overwrite и symlink profile, HTTPS и конфликт API без вывода body, обязательные operator flags. README обновлён последовательностью сухой проверки и условного применения.
- [x] `python3 -m unittest tests.test_legacy_world_migration_tool -v` — 6 passed. Полный `python3 -m unittest discover -s tests -v` — 101 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py`, `bash -n tools/mac-island39-server/*.sh`, `git diff --check` завершились с кодом 0.
- [ ] Mac save audit и миграция не выполнялись: исходные файлы, сцена Island 39, API/PostgreSQL и пользовательский backup на VPS недоступны. Unity/UnityEditor, C# compilation, Dedicated Player, launchd, TLS/UDP runtime и устройства не проверялись. Fixture-тесты не подтверждают runtime и не заменяют реальный внешний backup/сценовую проверку. `StartServer`, server-owned CAS load/save/station lifecycle, heartbeat и account-owned игрок всё ещё не подключены; marker, commit и push не создавались.

Следующий шаг на Mac: сначала открыть исходный Unity `6000.3.29f1`, включить прежнюю `Island 39` в Build Settings и передать отчёты `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Остановив игру, выполнить read-only `audit-legacy-saves.py` и подтвердить полный отдельный backup, правильный профиль со станциями и его `stationScene`. Затем запустить `migrate-legacy-world.py` без `--apply`, сверить хеши/metadata и backup. Только после этого оператор может запустить условный атомарный импорт с флагами подтверждения и проверить состояние API. После получения проверенной структуры сцены/снимков продолжить Unity Dedicated lifecycle; не менять `StartHost` до реализации server-owned snapshot/station загрузки.

---

# 2026-12-17 — Перепроверка доступных P0-подзадач и Unity-блокеров

- [x] По запросу заново прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, проверены история и рабочее дерево (`feature/unity-migration`, `HEAD 2e367ef`, исходное дерево чистое). Прослежены `SandboxNetwork.StartSession/Connect/InitialSyncReady`, admission/status API, `PlayerInventory`/станции, загрузчики snapshots и LaunchAgent wrappers.
- [x] Подтверждено текущее незавершённое состояние P0.1: для `RequestedMode == 1` код ждёт профиль host player, затем вызывает `StartHost`. Unity не интегрирует server-owned CAS load/save четырёх snapshots и станций, heartbeat либо account-owned player lifecycle. Замена на `StartServer` без этих частей и проверки сцены/legacy снимков создала бы неполный сервер и риск неверного/пустого мира.
- [x] Повторно проверены реализованные независимые P0.2/P0.3 маршруты и Mac launchd/config preflight; в просмотренных цепочках регистрации/входа, статуса игрового сервера, admission, Safe Area и wrapper не выявлен конкретный дефект для безопасной автономной правки в текущем checkout. Mac deployment остаётся подготовкой, а не работающим сервером.
- [x] `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: отсутствуют требования Persistence API). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Fake DB и временные fixtures не подтверждают PostgreSQL/HTTPS runtime.
- [ ] Среда содержит только `IslandSurvival/Assets/Scenes/SampleScene.unity`; `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельный C# project отсутствуют. Исходная сцена Island 39, Mac snapshots/profile stations, CA, Dedicated Player и устройства недоступны. Unity compilation/editor, миграция, Mac launchd и mobile integration не запускались. Не выдавать доступные Python/shell проверки за Unity/runtime приёмку.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Другие ROADMAP блоки не выбирались.

Точное следующее действие на Mac в рамках того же P0: открыть оригинальный Unity `6000.3.29f1` и сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`, передать Console report с сетевой иерархией и CA-результатом. Остановить игру и из `tools/mac-island39-server` запустить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata snapshots и legacy station profile, подтвердив отдельный проверенный backup. Не менять оригиналы/`.bak`. После получения входов продолжить server-owned four-snapshot/station lifecycle, миграцию, account-owned player, heartbeat, затем Mac build/launchd и два устройства.

# 2026-12-17 — Закрыт обход миграции server-owned snapshots (P0.1)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `persistence/world_snapshots.py`, API routes и тесты CAS/migration. Подтверждены ветка `feature/unity-migration`, `HEAD 06a5cda` и чистое исходное рабочее дерево.
- [x] `save_server_world` больше не создаёт строки снимков по одному через `PUT revision=0`; такая запись возвращает `WorldSnapshotConflict` без обращения к БД. Создание начального общего мира возможно только через `migrate-legacy`, который проверяет полный комплект и создаёт четыре снимка атомарно. Обновление существующего снимка продолжает использовать CAS по ревизии. Это исключает обход проверки миграции и инициализацию частичного/пустого Island 39 отдельными запросами.
- [x] Обновлены контрактные тесты и `persistence/README.md`. `python3 -m unittest tests.test_server_world_snapshots -v` — 14 passed. Полный `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API). `py_compile` API/тестов/audit, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Fake DB-тесты не проверяют PostgreSQL/HTTPS runtime.
- [ ] P0 остаётся открытым: Unity dedicated lifecycle не подключён к snapshot/migration/CAS/heartbeat API; режим 1 по-прежнему зависит от host profile и `StartHost()`. На VPS нет Unity/C# compiler, исходной сцены Island 39, Mac legacy saves/profile stations/API CA, Dedicated Player и устройств. Unity build/Editor, Mac миграция, launchd и мобильная приёмка не запускались. `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac в рамках того же P0: в исходном Unity `6000.3.29f1` открыть существующую сцену Island 39, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console report с иерархией сетевых компонентов и CA-результатом. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/validity/revision/count/backup metadata трёх world snapshots и legacy station profile и подтвердить отдельный проверенный backup. Оригиналы и `.bak` не менять. По этим входам интегрировать `StartServer`, server-owned four-snapshot/station load-save, heartbeat, account-owned player lifecycle и безопасную миграцию; затем проверить Mac Dedicated Player/launchd и два устройства.

# 2026-12-17 — Перепроверка блокеров Dedicated P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история и актуальные исходники на `feature/unity-migration` (`HEAD 594efc1`, дерево было чистым). Проверены реальные вызовы `StartSession/OpenSession/Connect`, NGO admission и initial sync, загрузчики/запись построек, ресурсов и drops, профильные станции, CAS endpoints и миграция.
- [x] Подтверждено, что меню/auth/status/mobile P0.2/P0.3 уже реализованы в коде; четырёхснимковый CAS и импорт существуют только на стороне Persistence API. Unity режим 1 всё ещё ждёт `PlayerInventory.HostProfileReady` и `StartHost()`. Серверные снимки и heartbeat не подключены к Unity, станционный snapshot по-прежнему связан с профилем, account-owned player в dedicated процессе не создаётся. `InitialSyncReady` клиента проверяет четыре принятых baseline, но не обеспечивает загрузку/сохранение со стороны отдельного процесса.
- [x] Не менял игровой lifecycle: фактический checkout содержит только `SampleScene.unity`, исходная сцена `Island 39`, её ассеты, CA и Mac snapshots/profile stations недоступны. Сцена определяет runtime-объекты и prefab; подтверждённые snapshot schemas/revisions нужны для безопасной миграции. Замена `StartHost()` на `StartServer()` создала бы неполный сервер без источника авторитетных snapshots, станций, heartbeat и игрока аккаунта.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Тесты snapshot/migration/admission используют fake DB/временные файлы; API/PostgreSQL/HTTPS runtime не проверялись. В окружении отсутствуют Unity, UnityEditor, `dotnet`, `csc`, `mcs`; только SampleScene доступна. Unity compile/editor, Mac migration/launchd и устройства не проверялись.
- [ ] Не создан `.priority-task-done`; P0 остаётся открытым. Commit/push не выполнялись.

Точное следующее действие на Mac в рамках этого P0: в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, добавить именно её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console report с путём/иерархией `SandboxNetwork`, `NetworkManager`, player prefab, Camera, Canvas и CA результатом. Остановить игру, из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` и передать только schema/status/revision/count/backup metadata файлов buildings/resources/drops и legacy station profile; подтвердить отдельный проверенный backup. Не изменять оригиналы и `.bak`. После этих входов продолжить server-owned четыре CAS snapshots/станции и миграцию с резервированием, затем `StartServer`, account-owned player, heartbeat, Mac build/launchd и два устройства. Другие ROADMAP блоки остаются отложенными.

# 2026-12-16 — Защита переполнения CAS-ревизий снимков P0.4

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, `HEAD 7fd3cfe` и чистое исходное дерево до работы. Изучены CAS endpoint, `persistence/world_snapshots.py`, SQL `BIGINT`, Unity сериализаторы ревизий `long` и существующие fake-DB контракты.
- [x] Доступная независимая P0.4 правка: `save_server_world` теперь принимает только точный Python `int` в диапазоне signed Int64, отклоняет negative/bool/float/out-of-range до соединения с БД и возвращает `WorldSnapshotConflict` при исчерпанной `Int64.MaxValue`, не пытаясь увеличить PostgreSQL `BIGINT`. Поведение и предел отражены в Persistence README; добавлены regression cases.
- [x] `python3 -m unittest tests/test_server_world_snapshots.py -v` — 10 тестов пройдено. `python3 -m unittest discover -s tests -v` — 85 тестов пройдено, 1 модуль пропущен (`test_game_admission_api`, отсутствуют зависимости Persistence API). Пропущен только ASGI-модуль; PostgreSQL/TLS integration не запускались.
- [ ] Не запускались Unity/C# compilation, Editor scene preflight, Dedicated Player, Mac launchd, API/PostgreSQL runtime или мобильные устройства. Эта правка не подключает Unity к CAS и не подтверждает игровой runtime.
- [ ] `.priority-task-done`, commit и push не создавались. P0 остаётся открытым.

Точное следующее действие пользователя на Mac: открыть исходный Unity `6000.3.29f1` проект с существующей сценой `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report/path/hierarchy. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать metadata/ревизии snapshots, `.bak` и legacy station profile и подтвердить отдельный проверенный backup. Не перемещать и не изменять originals. После этих данных продолжить только P0.1: отделить server-owned станции/снимки от профиля игрока, подключить четыре CAS snapshot и heartbeat, затем `StartServer`/migration. До реализации и Unity/Mac проверок не выставлять `ISLAND39_DEDICATED_SERVER_READY=1`.

# 2026-12-16 — Прямой приоритет P0: аудит Dedicated lifecycle и готовности меню

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и прямое P0 ТЗ; проверены `feature/unity-migration`, `HEAD 7d985db` и чистое исходное рабочее дерево. Изучены реальные цепочки `SandboxNetwork.StartSession/OpenSession/Connect/ApproveGameConnection`, `PlayerInventory` profile/station persistence, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu/session/ticket/status, backend CAS endpoints и Mac launchd wrappers.
- [x] Подтверждено по текущим вызовам, что регистрация/вход, session validation/logout, русские ошибки, доступ к списку только после авторизации, endpoint `Island 39` из status API, одноразовый ticket, host-side consume, heartbeat-driven online status, retry/timeout и Safe Area/layout уже присутствуют. API CAS для `buildings/stations/resources/drops` и heartbeat реализованы на backend, однако игровой Dedicated lifecycle их не использует.
- [x] Подтверждён незакрытый P0.1: режим `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Станции лежат в legacy профиле игрока; `InitialSyncReady` не является подтверждением серверной загрузки/сохранения состояния. Текущий checkout содержит только `SampleScene`, нет исходной сцены `Island 39`, локальных ассетов, `Assets/Resources/Island39ServerCA.txt` или Mac save snapshots. Одной заменой на `StartServer()` нельзя получить headless lifecycle с достоверными четырьмя snapshot, heartbeat и без риска пустой записи поверх мира. Игровые исходники/сцены/saves не изменялись.
- [x] Доступные проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 81 тест пройден, 1 модуль пропущен (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Изменён только этот журнал и актуальная сводка P0 в `ROADMAP.md`.
- [ ] Не запускались Unity/C# compilation, Editor scene preflight, API/PostgreSQL/TLS integration, Dedicated Player, Mac launchd, NGO/UTP или iOS/Android устройства. Python unit-тесты и shell-wrapper проверки не подтверждают Unity/runtime; Mac wrappers проверялись ранее только на VPS/fake `launchctl`.
- [ ] `.priority-task-done`, commit и push не создавались. P0 остаётся открытым, поэтому к другим разделам ROADMAP не переходил.

Точное следующее действие пользователя на Mac: открыть **оригинальный** Unity `6000.3.29f1` проект с существующей сценой `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report, путь сцены и hierarchy audit. После остановки игры выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/валидность/ревизии `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, их `.bak` и legacy-профиля станций; подтвердить отдельную резервную копию. Не менять originals/backups. Затем продолжить исключительно P0.1 с подтверждёнными форматами: server-only lifecycle на `StartServer`, загрузка/сохранение четырёх CAS snapshot, account-specific inventory и миграция с резервированием; после реализации выполнить Unity build/editor проверки и двухклиентский сценарий на Mac. До этих входных данных не разрешать wrapper readiness и не создавать `.priority-task-done`.

# 2026-12-16 — Проверка доступных P0-путей и границы Dedicated-интеграции

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальная ветка и история Git; подтверждена `feature/unity-migration`, `HEAD f52fc38` и чистое исходное рабочее дерево.
- [x] Сверены фактические вызовы `SandboxNetwork` (режим 1 ждёт `PlayerInventory.HostProfileReady`, `Connect(true)` вызывает `StartHost`), NGO approval (`ConsumeGameTicket` валидирует и атомарно потребляет билет, проверяет UUID и `Island 39`, но отбрасывает возвращённый `player_id`), начальная синхронизация четырёх клиентских snapshot, профиль и станции `PlayerInventory`, Unity world loaders и API `game-ticket`, status/heartbeat, CAS и миграции.
- [x] Повторно проверены доступные файловые входы: в Build Settings только `Assets/Scenes/SampleScene.unity`; оригинальная сцена `Island 39`, подтверждённые Mac snapshots/station profile и `Assets/Resources/Island39ServerCA.txt` в checkout отсутствуют. Исходные saves и `.bak` не читались и не менялись.
- [x] Проверена полная доступная suite: `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). Запущенные migration/CAS/admission/status/wrapper тесты используют fake database, API-клиент или временные файлы и не являются PostgreSQL/HTTPS/macOS интеграцией.
- [x] В просмотренных независимых P0.2/P0.3 маршрутах уже есть русские register/login/session/logout, свежий игровой heartbeat status, ticket перед подключением, endpoint discovery вместо ручного игрового IP и состояния меню; нового безопасного дефекта для отдельной правки не обнаружено. `StartServer()` и server-owned четыре snapshot не включались: изменение без подтверждённой сцены и станционного формата способно запустить пустой/неполный мир.
- [ ] Не запускались Unity/C# compilation, Editor scene preflight, API с PostgreSQL/HTTPS, Dedicated Player, миграция, macOS launchd или проверка на устройствах. `.priority-task-done`, commit и push не создавались.

Ограничения и проблемы. Прямой P0 остаётся открытым. NGO host callback сейчас проверяет билет, но не связывает возвращённый API `player_id` с NGO client/player profile; ticket admission подключён только к host lifecycle. Отдельный Dedicated bootstrap, four-snapshot remote load/save/reconnect lifecycle, per-account server player binding и Unity heartbeat отсутствуют. Запуск Dedicated сейчас без этих частей был бы небезопасен для общего прогресса Island 39.

Следующее точное действие пользователя на Mac для продолжения того же P0: в исходном проекте Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report, путь сцены и иерархию/компоненты `SandboxNetwork`, `NetworkManager`, player prefab, Camera, Canvas. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` и передать только schema/status/revision/count/backup metadata файлов `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, их `.bak` и legacy station profile; подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы не менять. По подтверждённым структурам продолжить Dedicated lifecycle, account binding, четыре CAS snapshot и heartbeat; затем выполнить Mac build/launchd и двухустройственную приёмку. Другие ROADMAP блоки остаются отложенными.

# 2026-12-16 — Защита deployment-секретов P0.1

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, HEAD `f49d325`, чистое исходное дерево до работы и актуальные Mac wrappers/тесты.
- [x] В `run.sh` и ветке `install` скрипта `launch-agent.sh` добавлена проверка `server.env` до его `source`: только обычный файл, не symlink, владелец — текущий пользователь, нет прав группы/остальных. Перед запуском те же требования проверяются для закрытого UTP-ключа. Проверка не выводит содержимое/значения секретов. Mac README уточнён.
- [x] Добавлены тесты отказа для небезопасных прав на `server.env` и private key, включая ранний отказ `launch-agent install`; позитивный wrapper fixture создаёт защищённые файлы. Wrapper suite: 12 passed. Полная доступная `python3 -m unittest discover -s tests -v`: 80 passed, 1 skipped (`test_game_admission_api`, отсутствуют требования Persistence API). `py_compile` для нового checker и изменённого теста, `bash -n` обоих wrappers и `git diff --check` завершились успешно.
- [ ] Не запускались Unity/C# compilation, API/PostgreSQL, Mac launchd, Dedicated Player, TLS handshake или устройства. Тесты `launchctl` используют fake executable и не являются проверкой macOS.
- [ ] `.priority-task-done`, commit и push не создавались.

Ограничения и проблемы. Это безопасное улучшение подготовки запуска, но оно не реализует Unity `StartServer`, загрузку/сохранение server-owned снимков, heartbeat или резервируемую миграцию legacy saves. В checkout нет исходной сцены `Island 39`, локальных Mac ассетов и подтверждённых снимков/профиля станций; CA в `Assets/Resources/Island39ServerCA.txt` отсутствует. Ошибочно или небезопасно включать Dedicated запуск без этих входов. Изменения Mac файлов и оригинальных saves не выполнялись.

Следующее действие пользователя на Mac — открыть оригинальный Unity `6000.3.29f1` проект, оставить `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak` без изменений, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `tools/mac-island39-server/audit-legacy-saves.py`; передать полный scene/component audit и метаданные/ревизии snapshots и legacy profile stations, не сами секреты. После получения продолжить P0.1: разработать проверяемую резервируемую миграцию по подтверждённым schemas, затем подключить отдельный Dedicated lifecycle, CAS snapshots/heartbeat и повторные сценарии.

# 2026-12-16 — TLS-доверие для Persistence API в P0.2

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, актуальные исходники и рабочее дерево. Изучены все места отправки `UnityWebRequest` в меню, `PlayerInventory.Database`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence` и `SandboxNetwork`.
- [x] Найден пробел P0.2: проверки `https://` и запрет redirect защищали URL и токен от перенаправления, но не связывали Unity API TLS с публичным CA, который уже требовался UTP. Добавлен общий HTTPS handler для `island39.local`: он fail-closed без `Island39ServerCA`, проверяет CA extension, точный DNS host, криптографическую цепочку до сконфигурированного корня, валидность по времени и `serverAuth` EKU. HTTPS на других хостах оставляет стандартную системную проверку сертификатов. `PreventRedirects` подключает handler к существующим клиентским API-вызовам; отдельный internal consume билетного допуска переведён на тот же helper. HTTP dev endpoints не менялись.
- [x] Повторно прослежены все игровые `UnityWebRequest`: menu/session/status/ticket, player load/save/retry, buildings, resources, drops и server-side ticket consume используют общий helper до `SendWebRequest`. CA/ключи и токены не логируются; сертификат с неподтверждённым/неверным host, истёкший или без serverAuth должен быть отвергнут.
- [x] `python3 -m unittest discover -s tests -v`: 77 тестов прошли, один модуль `test_game_admission_api` пропущен из-за отсутствующих Persistence API зависимостей. `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh tools/mac-island39-server/create-transport-certificates.sh` и `git diff --check` прошли.
- [ ] Не выполнены Unity C# compilation, Editor-проверка, положительная/отрицательная проверка реального TLS handshake, iOS ATS, Android TLS, API/PostgreSQL, Dedicated runtime и устройства. В checkout отсутствуют Unity, C# компиляторы и `Assets/Resources/Island39ServerCA.txt`; это статическая проверка кода, не runtime-подтверждение.
- [ ] `.priority-task-done`, commit и push не создавались.

Ограничения и проблемы. TLS цепочка не проверялась Unity/Mono и на мобильных платформах; iOS ATS и поведение Unity `X509Chain` должны быть подтверждены в оригинальном проекте/целевых сборках. Mac-прокси должен отдавать leaf для `island39.local`, подписанный ровно публичным CA, включённым как `Resources/Island39ServerCA.txt`. CA нельзя выдумать; до установки реального публичного CA сетевой вход fail-closed.

Следующее действие пользователя на Mac — открыть оригинальный Unity `6000.3.29f1` проект, не затрагивая legacy saves и `.bak`; получить публичный CA от подготовленной PKI и добавить его в `Assets/Resources/Island39ServerCA.txt` только если путь отсутствует; собрать/запустить Editor-проверки и проверить HTTPS register/login/session/ticket плюс отказ при неверном CA/hostname на iOS и Android. Затем выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный audit существующей `Island 39`, `SandboxNetwork` object, camera/UI/player prefabs и путь/ревизии четырех snapshots и station profile. После этих входов продолжить P0.1: отдельный `StartServer`, server-owned CAS snapshots/heartbeat, резервируемая миграция и Dedicated build. Не выставлять `ISLAND39_DEDICATED_SERVER_READY=1`; маркер готовности не создавать.

# 2026-12-16 — Перепроверка доступной реализации P0 и TLS-ресурса клиента

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, HEAD `4a12628` и чистое дерево до работы. Сверены фактические вызовы `SandboxNetwork.StartSession/OpenSession/Connect/ApproveGameConnection`, `MainMenu` авторизации/списка серверов, API ticket/status/CAS, world serializers, `PlayerInventory` stations и Mac wrappers.
- [x] Подтверждено, что API выдаёт короткоживущий одноразовый билет, а текущий NGO opt-in approval проверяет его только в существующем host path. `RequestedMode == 1` всё ещё ожидает локальный профиль и запускает `StartHost()`; Unity не загружает/сохраняет server-owned CAS snapshots и не отправляет heartbeat. Замена на `StartServer()` без нового общего lifecycle опасна.
- [x] Проверен клиентский защищённый транспорт: при авторизованном соединении `NetworkTransportSecurity.TryConfigureClient` требует `Resources/Island39ServerCA`, но файла/ресурса в checkout нет. Его содержимое должно соответствовать CA, подписавшему серверный UTP сертификат; нельзя подставить тестовый или выдуманный сертификат. Установка реального CA и подтверждение server certificate требуют подготовленных Mac TLS материалов.
- [x] Перепроверены доступные функции меню, API статуса и оболочек: независимой безопасной кодовой правки, устраняющей Dedicated/runtime блокер без фактической сцены/сертификата/источников снимков, не выявлено. Реальные файлы `Island 39`, legacy saves и `.bak` из VPS недоступны; не создавались и не изменялись. Новая игровая логика не добавлялась.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped (`test_game_admission_api`: требования Persistence API отсутствуют); `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh`, `git diff --check` — успешно. Найдена только `IslandSurvival/Assets/Scenes/SampleScene.unity`; `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны.
- [ ] Не выполнялись C# compilation, Editor preflight, ASGI/PostgreSQL/TLS integration, NGO/UTP, Dedicated Server, launchd, Mac runtime или мобильные проверки. Python/fake-DB и shell проверки не являются Unity/integration результатами.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались.

Точный следующий шаг на Mac: открыть исходный Unity `6000.3.29f1` проект с локальными ассетами; оставить `~/Library/Application Support/DefaultCompany/IslandSurvival/` и все `.bak` неизменёнными; подтвердить путь и Build Settings существующей сцены `Island 39`; запустить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console audit (root `SandboxNetwork`, компоненты, PlayerInventory/stations, камеры/Canvas, NetworkManager/player prefab). Отдельно подтвердить расположение и ревизии четырёх legacy snapshots, профиль станций и `.bak`, а также подготовить CA/сертификат UTP и соответствующий публичный CA для mobile resource. После этих входных данных продолжить только P0: server-owned bootstrap/snapshot lifecycle, резервируемая идемпотентная миграция, Dedicated `StartServer`, admission/heartbeat и проверки повтора/перезапуска. До этого не включать `ISLAND39_DEDICATED_SERVER_READY=1` и не создавать маркер.

## 2026-12-16 — Контрактная проверка четырёх общих снимков P0.4

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверены чистое исходное дерево, ветка `feature/unity-migration`, актуальные реализации API CAS snapshots, NGO initial sync, `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, preflight исходной сцены и Mac wrappers.
- [x] Добавлен тест полного набора server-owned снимков: `buildings`, `resources`, `drops`, `stations` создаются в одном мире с независимыми ревизиями; повторная устаревшая запись одного типа конфликтует и не повреждает три остальных. Production API и Unity код не менялись.
- [x] `python3 -m unittest tests/test_server_world_snapshots.py -v` — 6 passed. `python3 -m unittest discover -s tests -v` — 69 passed, 1 skipped (`test_game_admission_api`: отсутствуют FastAPI/Pydantic/psycopg/httpx). `python3 -m py_compile persistence/world_snapshots.py tests/test_server_world_snapshots.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] P0 остаётся открытым: Unity по-прежнему запускает `StartHost()` в режиме 1, серверный Unity lifecycle не читает/записывает CAS snapshots и не отправляет heartbeat. Checkout не содержит исходной сцены `Island 39` и Mac legacy snapshots/станций; данные Mac не читались и не менялись. Unity Editor, Dedicated Player, C# компиляторы, API dependencies, PostgreSQL и Mac runtime недоступны; сборка, Editor preflight и интеграционный тест не выполнялись.
- [ ] `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: открыть исходный проект Unity `6000.3.29f1`, не менять и не перемещать `~/Library/Application Support/DefaultCompany/IslandSurvival/` или `.bak`; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report/ошибку, исходный путь `Island 39`, `SandboxNetwork` hierarchy/components, `NetworkManager`/player prefab и подтверждённое расположение legacy snapshots и профильных станций. После этого продолжить P0.1 с выделенным `StartServer`, server-owned lifecycle четырёх снимков и проверяемой резервируемой миграцией.

## 2026-12-15 — Статическая валидация игровых GLB-моделей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `IslandSurvival/README.md`, модельные GLB, реальные пути их загрузки в `WorldSetupEditor`/`IslandEnvironment` и история Git. Выбрана автономная статическая часть незавершённого пункта «Проверка моделей, LOD и Unity meta-файлов».
- [x] Добавлен `tools/validate_game_models.py` без внешних зависимостей. Он валидирует GLB v2/chunk-структуру, встроенный бинарный буфер и изображения, диапазоны bufferView, треугольный режим, индексы и бюджеты для 14 используемых моделей: камень, исследовательский стол, кузница, сосна, топор и кирка.
- [x] `python3 tools/validate_game_models.py` завершился успешно: все 14 файлов структурно валидны, содержат треугольники и укладываются в бюджеты. Фактические диапазоны: камень 3000/800/200; стол 2852/1200/300; кузница 3007/1500/400; сосна 5000/1500/300; топор 4000; кирка 3111.
- [x] `python3 -m py_compile tools/validate_game_models.py` и `git diff --check` завершились успешно. ROADMAP обновлён; коммит и push не выполнялись.

Ограничения. Unity Editor/Player и C#-компиляторы недоступны. Не выполнялись Unity-импорт, генерация `.meta`, проверка материалов/шейдеров, LODGroup или визуального качества; статический GLB-анализ не подтверждает Unity runtime и устройство.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB и shader, выполнить проверку LOD и агрегированное меню `Island Survival > Проверить подбор в LAN`, включая `CheckProfileWorldValidation`; зафиксировать реальные Editor-результаты. Коммит и push не выполнять.

## 2026-12-16 — Статическая проверка игровых GLB

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration` и актуальный код импорта в `WorldSetupEditor`/`IslandEnvironment`, а также подключение `CheckProfileWorldValidation` к агрегированному Editor-меню.
- [x] Выбран оставшийся автономный подпункт проверки моделей из ROADMAP. Повторный запуск `python3 tools/validate_game_models.py` успешно проверил все 14 используемых GLB: контейнеры, встроенные данные, геометрию треугольников, индексы и бюджеты полигонов.
- [x] `python3 -m py_compile tools/validate_game_models.py` завершился успешно. Статическая сверка sidecar показала 14 GLB, из которых 8 имеют `.meta`; у шести GLB станций sidecar отсутствуют. Также отсутствуют `.meta` у трех shader, ранее отмеченных в ROADMAP.
- [x] ROADMAP уточнён: закрыта статическая проверка GLB, Unity-приёмка оставлена заблокированной. `git diff --check` выполнен после обновления документов.

Ограничения. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны. Unity-импорт, создание `.meta`, материалы/шейдеры, реальные `LODGroup`, Editor-проверки, профильный перезапуск и LAN не выполнялись. Статические проверки не подтверждают runtime и визуальное качество. Коммит и push не выполнялись.

Следующая задача — в Unity `6000.3.29f1` импортировать шесть GLB станций и три shader, проверить материалы и LOD, запустить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем записать результаты профильной проверки после перезапуска и LAN на двух устройствах.

## 2026-12-16 — Проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены актуальная ветка `feature/unity-migration`, последние коммиты, Unity README, реальные Editor-точки проверки и ближайшие открытые пункты.
- [x] Следующий незавершённый блок — Unity-приёмка: импорт GLB/shader, проверка LOD, запуск `CheckProfileWorldValidation` и агрегированного меню `Island Survival > Проверить подбор в LAN`, затем проверка сохранений после перезапуска и LAN на двух устройствах. Проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; исполняемые файлы недоступны, отдельного `.sln`/`.csproj`/`.asmdef` нет.
- [x] Проверена альтернативная сквозная приёмка persistence API. Модули `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn` отсутствуют; PostgreSQL и `psql` недоступны. Docker не запускался из-за ограничений VPS. Игровые альтернативы требуют Unity/устройств или недостающей модели/согласованного контракта (тайник).
- [x] Полноценный связанный блок, который можно безопасно реализовать и подтвердить доступными средствами, не найден. Игровые и API исходники не менялись; Unity, C#-компиляция, backend и интеграционные проверки не запускались. Результаты Unity-тестов не заявляются.
- [x] ROADMAP дополнен результатом проверки и точным следующим действием. `git diff --check` выполнен после обновления документов. Коммит и push не выполнялись.

Ограничения. Проверены только исходники, Git-состояние и доступность инструментов/пакетов. Это не подтверждает компиляцию или поведение Unity/API, импорт GLB/shader, LOD, сохранность после перезапуска либо LAN на устройствах.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить сохранения после перезапуска и LAN на двух устройствах. Коммит и push не выполнять.

## 2026-12-16 — Повторная проверка блока игровых GLB

- [x] Продолжена текущая незавершённая задача моделей; новые функции вне этого блока не добавлялись. Проверено состояние sidecar-файлов: все 14 GLB присутствуют, но `.meta` отсутствуют у шести моделей станций и трёх shader.
- [x] Повторно выполнен `python3 tools/validate_game_models.py`: успешно прошли все 14 GLB, бюджеты треугольников соблюдены. `python3 -m py_compile tools/validate_game_models.py`, `git diff --check` и `git diff --cached --check` также завершились успешно.
- [x] ROADMAP уточнён: статическая проверка закрыта, Unity-приёмка и недостающие sidecar `.meta` остаются явно открытыми.

Ограничения. Unity Editor/Player, `dotnet`, `csc` и `mcs` недоступны; Unity-импорт, создание `.meta`, материалы, LOD и Editor-сценарии не проверялись. К проверенным статическим данным это не добавляет подтверждения runtime или устройств. Коммит и push не выполнялись.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать шесть GLB моделей станций и три shader с созданием sidecar `.meta`, проверить материалы и LOD, затем выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; записать только фактические результаты. Коммит и push не выполнять.

## 2026-12-16 — Сверка статической проверки и блокировка Unity-приёмки

- [x] Сверены изменения, staged diff, история и текущая ветка `feature/unity-migration`; существующие изменения в `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `tools/validate_game_models.py` сохранены.
- [x] Повторно запущены `python3 tools/validate_game_models.py`, `python3 -m py_compile tools/validate_game_models.py`, `git diff --check` и `git diff --cached --check`; все завершились успешно. Валидатор подтвердил структуру и бюджеты всех 14 GLB.
- [x] По исходникам подтверждены пути загрузки моделей станций в `WorldSetupEditor`, проверки LOD окружения в `IslandEnvironment`, проверки LOD станций в `PlayerInventory` и включение `CheckProfileWorldValidation` в агрегированное Editor-меню `Island Survival/Проверить подбор в LAN`.
- [x] Проверены реальные файлы: все шесть станционных GLB присутствуют, но их `.meta` отсутствуют; отсутствуют также `.meta` трёх shader `IslandGrass.shader`, `IslandOcean.shader`, `IslandSky.shader`.

Ограничения. Доступен Python 3.10.12; `Unity`, `UnityEditor`, `dotnet`, `csc` и `mcs` не найдены. Unity-импорт, создание `.meta`, проверка материалов/шейдеров, LOD, Editor-сценариев и проверка на устройствах не выполнялись. Успешная статическая валидация GLB не подтверждает Unity-приёмку. Блок ожидает Unity `6000.3.29f1`; до неё не генерировать GUID вручную. Коммит и push не выполнялись.

Следующая задача — в Unity `6000.3.29f1` импортировать станционные GLB и три shader, дать редактору создать `.meta`, проверить материалы и LOD, запустить `CheckProfileWorldValidation` и полное меню `Island Survival/Проверить подбор в LAN`; записать фактические результаты. Коммит и push не выполнять.

# 2026-12-15 — Транзакционное сохранение возрождения ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `ResourcePersistence`, `ResourceNode`, вызовы LAN-обновлений и история Git. Работа ведётся в `feature/unity-migration`.
- [x] В `ResourcePersistence.Update` возрождённые узлы теперь группируются в staged-снимок. Узлы активируются перед локальной записью; при отказе возвращаются в истощённое состояние с прежним `RespawnAt`, что оставляет возможность повтора на следующем тике. Сетевое уведомление отправляется лишь после успешной записи.
- [x] Добавлен `CheckRespawnSave` для отказа записи, успешного повтора и повторной фиксации; подключён к меню `Island Survival/Проверить подбор в LAN`. Формат локального/сетевого снимка не менялся.
- [x] ROADMAP обновлён по транзакционной фиксации и оставленной Unity-приёмке.
- [x] Сверены сигнатуры `ResourceNode.RestoreRemaining`, `SaveLocal`, вызов хостового `NotifyResourceStateChanged` и регистрация сценария в меню. Python проверил баланс скобок/директив и связь staging, rollback и успешного сетевого уведомления; `git diff --check` прошёл. Ветка — `feature/unity-migration`, изменены только четыре целевых файла; коммит/push не выполнялись.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; C#-компиляция и запуск editor-сценариев не выполнялись.

Ограничения. Статический анализ не проверяет Unity `Physics.OverlapBox`, `JsonUtility`, файловую запись/замену `.bak`, LAN-рассылку и повтор после перезапуска. Не делается вывод о проверке на устройствах.

Следующая задача — выполнить `CheckResourceRespawn` и новое `CheckRespawnSave` в Unity, затем проверить появление ресурсов у гостя и сердца дома, отказ/повтор сохранения и состояние после перезапуска; вместе с ними выполнить `CheckPoseMessages`, `CheckClaimDamageSave` и полное меню LAN-проверок на двух устройствах.

# Журнал разработки Island Survival

## 2026-12-16 — Server-side привязка игрового аккаунта к NGO client ID (P0.1/P0.2)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и проверена история Git; активна `feature/unity-migration`, исходная рабочая копия была чистой.
- [x] Прослежены `/v2/game-ticket` → одноразовое `/internal/v2/game-ticket/consume` → NGO approval. API возвращает `player_id`, но Unity раньше лишь валидировала GUID и теряла соответствие с `ClientNetworkId`.
- [x] После успешного погашения билета сервер теперь связывает NGO client ID с каноническим account GUID; клиент не задаёт это значение. Один аккаунт не может иметь два одновременных client ID. Привязка удаляется при отключении, а в режиме `ISLAND39_REQUIRE_GAME_TICKET=1` обработчики gameplay-изменений принимают только идентифицированные соединения. Добавлен server-side accessor для будущей загрузки персонального профиля.
- [x] Добавлена Editor-проверка валидной привязки, запрета дубликата аккаунта, отказа невалидного GUID и освобождения идентификатора после отключения; она включена в `Island Survival > Check UTP Certificate Configuration`.
- [x] `python3 -m unittest discover -s tests -v`: 95 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API). `py_compile` для API/тестов/audit, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Python suite не исполняет C# Editor-проверку.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; в checkout есть только `SampleScene.unity`. C# compilation, Editor-проверка, NGO/API handshake, Dedicated Player, PostgreSQL/TLS, launchd и мобильные устройства не запускались.

Ограничения и проблемы. Привязка решает только серверную идентификацию соединения. Ещё не реализованы Dedicated `StartServer`, отдельный account-owned player/inventory lifecycle, server-owned станции и четыре CAS snapshot load/save, heartbeat и безопасная миграция. Сцену и legacy saves Mac не читали и не меняли. `.priority-task-done`, commit и push не создавались.

Следующее точное действие на Mac: открыть исходный Unity `6000.3.29f1`, включить прежнюю `Island 39` в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console report и hierarchy/component audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas. Затем остановить игру и запустить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/status/revision/count/backup metadata трёх snapshots и legacy-профиля станций, подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы и `.bak` не менять. По этим входным данным продолжить только P0.1.

## 2026-12-16 — Повторная проверка прямого P0 и admission-контракта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, HEAD `a67cc83` и чистое исходное дерево. Сверена история последних коммитов.
- [x] Прослежены реальные цепочки авторизации: `/v2/session` и `/v2/game-ticket` в `MainMenu`, `RequestedAdmissionTicket` в `SandboxNetwork`, NGO `ConnectionApprovalCallback` и `/internal/v2/game-ticket/consume`; API проверяет сессию, срок, world ID и одноразовое погашение. Этот код работает только в текущем host-пути и не реализует отдельный Dedicated lifecycle.
- [x] Повторно проверены `StartSession`, `HostWorldStartup`, `PlayerInventory.HostProfileReady`, источники построек/ресурсов/drops/станций и API CAS snapshot. `RequestedMode == 1` по-прежнему ждёт профиль и вызывает `StartHost`; CAS-снимки и heartbeat не вызываются Unity. Не добавлялся изолированный `StartServer()`, который обошёл бы загрузку станций и оставил бы сервер без безопасного server-owned состояния.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 89 тестов пройдены, 1 модуль пропущен из-за отсутствующих требований Persistence API; `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Проверена доступность Unity/UnityEditor/C#-компиляторов и файлов сцен: Unity и компиляторы отсутствуют, в checkout есть только `SampleScene.unity`.
- [ ] Не выполнялись C# compilation, Editor scene audit, API/PostgreSQL/TLS integration, Dedicated build/UDP, launchd и iOS/Android проверки. Исходная сцена, Mac saves/profile stations и CA Resource недоступны на VPS; оригиналы сохранений не читались и не менялись.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан. Точное действие пользователя на Mac: открыть исходный Unity `6000.3.29f1`, включить существующую `Island 39` в Build Settings, запустить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report; затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`. Передать только schema/валидность/revision/count/наличие `.bak`, подтвердить отдельный проверенный backup и путь публичного CA Resource. Ничего из legacy-каталога не перемещать и не перезаписывать. После входных данных продолжить только P0: server-owned four-snapshot lifecycle и миграция, Dedicated `StartServer`, heartbeat и привязка авторизованных профилей.

## 2026-12-16 — Состояние подключения к серверу в меню (P0.3)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, HEAD `5821df8` и отсутствие чужих незакоммиченных изменений до этой итерации. Прослежены реальные пути `MainMenu.ValidateServerSession` → `/v2/game-server/island-39/status`, включение кнопки подключения, повторная проверка `/v2/session` и получение одноразового билета; контракт API проверен в `persistence/app.py` и `game_server_status.py`.
- [x] Кнопка «ПОДКЛЮЧИТЬСЯ» на карточке «Наш остров — Island 39» теперь недоступна при загрузке, ошибке проверки, offline, невалидном адресе/порте и недоступной сессии. Она включается только после свежего успешного status-ответа, который сообщает online и допустимый UDP-порт. Перед фактическим входом существующая логика всё равно проверяет сессию и затем запрашивает билет; бесплатный LAN-путь не менялся.
- [x] В существующий Editor-check конфигурации сервера добавлены проверки состояний кнопки: offline, busy, нулевой порт и разрешённый online endpoint. `python3 -m unittest discover -s tests -v` — 87 passed, 1 skipped (`test_game_admission_api`: отсутствуют требования Persistence API). Статически сверены все места вызова `ButtonAt`, статусный маршрут/формат API и подключение `CheckGameHostConfiguration`; `git diff --check` выполнен.
- [ ] Unity/C# compilation, Editor-check, API/PostgreSQL/TLS runtime, Dedicated Player и устройства недоступны на VPS; поведение кнопки на экранах iOS/Android не проверялось в Unity. Проверка Python API suite использовала тесты с fake DB, это не интеграция с работающим API.

Ограничения и проблемы. Прямой P0 остаётся открытым. Режим `RequestedMode == 1` зависит от `PlayerInventory.HostProfileReady` и запускает `StartHost()`; Unity не использует CAS snapshots и heartbeat из отдельного server-owned процесса. В checkout только `SampleScene`, нет исходной сцены `Island 39`, реальных Mac saves/profile stations и CA Resource. Миграция без read-only аудита сцены/снимков и отдельной проверенной резервной копии не реализуется и не включается. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: из исходного Unity `6000.3.29f1` открыть существующую сцену `Island 39`, добавить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report. Затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/schema-validation/revision/count для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций; подтвердить проверенный отдельный backup и наличие публичного API CA Resource. Оригиналы не изменять. После входных данных продолжить только P0.1: отделить server-owned загрузку/сохранение четырёх состояний и реализовать безопасную миграцию.

## 2026-12-16 — Структурный аудит legacy saves перед P0.1 миграцией

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, HEAD `51a36bd` и исходно чистое дерево. Продолжена только прямая задача P0.
- [x] По Unity сериализаторам `HouseBuilder.BuildingSave`, `ResourcePersistence.State`, `DropPersistence.State/HostState` и `PlayerInventory.SaveData` расширен read-only `audit-legacy-saves.py`: проверяются ожидаемые корневые типы, версии, scene ID, массивы, основные типы записей, размеры списка станций и ревизия профиля; отчёт показывает только статус/ошибки формата, ревизию и количества, не содержимое игровых записей. Проверка проходит и по `.bak`. Документация описывает ограничения структурной проверки.
- [x] Добавлены тесты валидных структур всех snapshot типов/профиля, неправильной сцены, неполной записи drop, наличия `.bak`, отсутствия утечки значений и неизменности тестовых исходников.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 87 passed, 1 skipped (`test_game_admission_api`: не установлены зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Тесты работали на временных fixtures; фактические Mac saves не доступны.
- [ ] Не выполнены Unity/C# compilation, Editor scene audit, API/PostgreSQL/TLS integration, Dedicated Player/build, Mac `launchd`, миграция и двухустройственная проверка. Checkout содержит только `SampleScene`; исходная `Island 39`, legacy saves/profile stations и CA Resource недоступны на VPS.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан: текущий Unity lifecycle всё ещё ждёт профиль и вызывает `StartHost`; CAS snapshots/heartbeat не подключены к Dedicated server-owned процессу, миграция и отдельный серверный build не реализованы. Коммит и push не выполнялись.

Ограничения. Новый audit проверяет структуру формата и не является полной семантической проверкой Unity-сериализатора или конкретного содержимого сцены. Перед миграцией требуются проверка исходной сцены, просмотр audit-метаданных, подтверждение независимой проверенной резервной копии и ручная/Editor-проверка исходных файлов; ни один оригинал не открывался на VPS и не изменён.

Точное следующее действие пользователя на Mac: из исходного Unity `6000.3.29f1` открыть существующую сцену `Island 39`, добавить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report. Затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/schema-validation/revision/count для трёх world snapshot, `.bak` и legacy station profile, подтвердить проверенный отдельный backup и публичный API CA. Оригиналы не изменять. После поступления отчётов продолжить только P0.1: server-owned four-snapshot lifecycle, миграция и Dedicated build.

## 2026-12-16 — Fail-closed admission для Mac launch wrapper (P0.1/P0.2)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; подтверждены ветка `feature/unity-migration` и чистое исходное дерево до работы. Изучены `SandboxNetwork.OpenSession/Connect/ApproveGameConnection`, `HostWorldStartup`, загрузка четырёх сериализаторов, `PersistencePaths`, preflight сцены и `tools/mac-island39-server/run.sh`.
- [x] Найдена fail-open конфигурация deployment wrapper: `run.sh` по умолчанию экспортировал `ISLAND39_REQUIRE_GAME_TICKET=0`. Теперь wrapper отказывает в запуске, если билетный admission не включён, API не использует HTTPS, server secret короче 32 символов или внешние сертификат/закрытый ключ отсутствуют либо нечитаемы; билетный режим в Unity process фиксируется в `1`. Сообщения не содержат URL, secret или содержимое ключей. Обновлены инструкции Mac и добавлен временный shell integration test, проверяющий отказные конфигурации.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 58 тестов выполнено, 57 прошло, 1 пропущен (ASGI тест требует отсутствующих FastAPI зависимостей); новый wrapper test проверил отключённый/не заданный admission, HTTP API, короткий secret и нечитаемые PEM пути. `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Проверка ограничена отказными конфигурациями wrapper в изолированных временных каталогах: валидный серверный процесс не запускался. Не запускались Unity/C# compilation, Editor scene preflight, NGO, PostgreSQL, HTTPS proxy, UTP, Mac `launchd`, Dedicated build или мобильные устройства. На VPS отсутствуют Unity Editor и `dotnet`; checkout содержит только `SampleScene`, нет исходной сцены `Island 39` и Mac legacy saves. Их не читали и не меняли.
- [ ] P0 остаётся открытым: `SandboxNetwork` всё ещё ожидает host profile и вызывает `StartHost`; серверные четыре CAS snapshots не интегрированы в Unity; нет server-owned stations, безопасной миграции, dedicated build, health/discovery игрового сервера и двухустройственной приёмки. Маркер `.priority-task-done`, commit и push не создавались.

Точная следующая задача пользователя на Mac: открыть исходный Unity `6000.3.29f1` проект, не меняя `~/Library/Application Support/DefaultCompany/IslandSurvival/`; подтвердить существование и путь сцены `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать результат/ошибку плюс состав объекта `SandboxNetwork` (PlayerInventory, HouseBuilder, ResourcePersistence, DropPersistence, камера, player prefab, UI). Не создавать/подменять сцену и не перемещать legacy saves. После получения scene layout продолжить P0.1: отдельный `StartServer` lifecycle, server-owned загрузка четырёх snapshots и станций с CAS/backup, затем идемпотентная миграция и Dedicated build. Установка Unity, запуск сборки и проверка Mac/устройств с VPS не выполнялись.

## 2026-12-16 — Повторная ревизия P0: граница Unity lifecycle и Mac-сцены

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; подтверждены `feature/unity-migration`, актуальные коммиты и чистое исходное рабочее дерево. Изучены `SandboxNetwork`, `PlayerInventory.Save/Database`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `PersistencePaths`, меню авторизации/серверов, preflight сцены, server snapshot API и launchd-обёртки.
- [x] Подтверждено по исходникам, что `RequestedMode == 1` всё ещё ждёт `PlayerInventory.HostProfileReady`, использует профиль для загрузки станций и запускает `StartHost()`. Серверные endpoints `GET/PUT /internal/v2/world/{world_id}/{kind}` и CAS контракт существуют в Persistence API, но Unity к ним не подключён. Не включал `StartServer()` поверх текущих загрузчиков: это обошло бы проверку профиля без безопасного server-owned источника станций/снимков.
- [x] Проверена сцена в checkout: существует только `IslandSurvival/Assets/Scenes/SampleScene.unity`; Build Settings включают только её. Реальная `Island 39` и legacy saves Mac недоступны в VPS checkout. Не создавал сцену-заглушку и не касался оригинальных сохранений.
- [x] `python3 -m unittest discover -s tests -v`: 56 тестов завершились `OK`, один ASGI test module пропущен, потому что отсутствуют FastAPI/Pydantic/psycopg/httpx зависимости; PostgreSQL/API integration не запускались. Исполненные тесты включают dependency-free CAS snapshot, ticket storage, HTTPS proxy и GLB validator.
- [x] `bash -n tools/mac-island39-server/run.sh`, `bash -n tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` не найдены.
- [ ] Не выполнены Unity C# compile/editor checks, dedicated build, API/PostgreSQL/TLS integration, migration, Mac `launchctl`, UDP bind или проверки на устройствах. `.priority-task-done` не создан: реализация P0 не завершена.

Ограничения и проблемы. Без исходной сцены нельзя проверить реальную структуру runtime-объекта, исключение камеры/UI/игрока для headless server или соответствие world ID scene. Без локальных файлов и проверки ревизий нельзя безопасно переносить существующие buildings/resources/drops и станции; файлы Mac не были доступны и не читались. ASGI маршрутные тесты пропущены из-за отсутствующих зависимостей. Скрипты запуска остаются fail-closed deployment scaffolding.

Следующая задача P0 — на исходном Mac-проекте запустить `Island Survival > Validate Mac Dedicated Server Scene`, подтвердить `Island 39` в Build Settings и предоставить scene/component report без изменения оригиналов saves и `.bak`. После получения сцены и структуры компонентов реализовать отдельный `StartServer()` lifecycle с server-owned загрузкой четырёх состояний/CAS, затем безопасную резервируемую миграцию legacy snapshots и профильных станций. До этого не выставлять `ISLAND39_DEDICATED_SERVER_READY=1`; коммит и push не выполнять.

## 2026-12-16 — Передача конфигурации Dedicated Server в Unity

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное задание `PRIORITY_MAC_SERVER.md`; подтверждены `feature/unity-migration`, чистое исходное рабочее дерево и последние коммиты. Продолжена только P0.
- [x] Прослежены `tools/mac-island39-server/run.sh`, `launch-agent.sh`, `SandboxNetwork.OpenSession/Connect`, UTP и параметры `ISLAND39_DATA_DIR`/admission. Исправлен разрыв передачи: shell assignments из `server.env` теперь явно экспортируются Unity-процессу. Запуск закрывается при пустом/относительном/совпадающем с legacy-каталогом пути данных или невалидном UDP-порте.
- [x] UDP-порт `ISLAND39_SERVER_PORT` по умолчанию 7777 читается C#-кодом; поддержан Unity аргумент `-island39ServerPort`, конфликт конфигурации отклоняется. `UnityTransport.SetConnectionData` теперь использует проверенный порт. В существующее Editor-меню проверки транспорта добавлены проверки default/configured/argument/max порта и отказов.
- [x] `bash -n tools/mac-island39-server/run.sh` и `bash -n tools/mac-island39-server/launch-agent.sh` прошли. Четыре запуска с временным env-файлом подтвердили отказ с кодом 78 для относительного пути, legacy-каталога напрямую и через `..`, а также порта 70000. `python3 -m unittest discover -s tests` прошёл: все 55 тестов. `py_compile` backend-модулей и тестов, а также `git diff --check` прошли.
- [ ] Unity Editor/Player, `dotnet`, `csc`, `mcs`, Mac `launchctl` и устройства недоступны; C#-компиляция и Editor-проверка порта не запускались. Не выполнялись Dedicated Server build, UTP bind, API/TLS, миграция, persistence runtime или Mac acceptance.

Ограничения и проблемы. Это исправляет передачу параметров и порт в существующем lifecycle, но игровой код всё ещё запускает `StartHost()` после загрузки профиля; отдельного `StartServer()` и server-owned snapshots нет. Оригинальная сцена и legacy saves Mac в checkout отсутствуют. Исходные saves не читались и не менялись. `.priority-task-done` не создавался, поскольку доступные части P0 и интеграция остаются незавершёнными.

Следующая задача P0 — на исходном Mac-проекте выполнить `Island Survival > Validate Mac Dedicated Server Scene` и предоставить состав компонентов исходной сцены; параллельно в коде отделить server-owned загрузку/сохранение построек, ресурсов, drops и станций от `PlayerInventory`/профиля, затем подключить CAS snapshots и только после этого реализовывать `StartServer()`. Не ставить `ISLAND39_DEDICATED_SERVER_READY=1`.

## 2026-12-16 — Проверка сессии аккаунта для P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`, Unity README, актуальная ветка и история Git. Подтверждена ветка `feature/unity-migration`, рабочая копия перед изменением была чистой.
- [x] Прослежены текущие маршруты `/v2/register`, `/v2/login`, `authenticated`, `DELETE /v2/session`, `LocalSession`, интерфейс `MainMenu` и startup/sync `SandboxNetwork`. Уже есть регистрация и вход, но не было endpoint проверки сессии; кнопка выхода локально теряла токен без серверного отзыва.
- [x] Добавлен `GET /v2/session`, защищённый существующей зависимостью `authenticated`; он возвращает только `player_id` и не раскрывает токен. Главное меню при открытии профиля проверяет сессию, очищает локальное состояние при HTTP 401/несоответствии владельца и показывает сетевую ошибку без фиктивного выхода. Выход отправляет `DELETE /v2/session`, очищая сессию только после успешного ответа или 401.
- [x] Сохранены существующие `/v2/register` и `/v2/login`; LAN-песочница и одиночный запуск не менялись. Обновлены ROADMAP и Unity README с точными границами этого шага.
- [x] AST/статическая проверка подтвердила GET маршрут, обязательную зависимость `authenticated`, ответ с `player_id` и соответствующие GET/DELETE запросы UI; `git diff --check` прошёл. В окружении отсутствуют FastAPI, Pydantic, psycopg, pytest, httpx, Unity/UnityEditor и C#-компиляторы. PostgreSQL/API, Unity-компиляция, Editor/Player и устройство не запускались.

Ограничения и открытые пункты P0. Это улучшает проверку аккаунта в меню, но не закрывает обязательную авторизацию игрового соединения: NGO сервер пока не проверяет bearer токен, UI ещё не имеет account-first списка серверов, а `SandboxNetwork` запускает `StartHost()` и ждёт профиль локального игрока. Не реализованы выделенный `StartServer()`, безопасная миграция общего Island 39, серверный snapshot/reconnect lifecycle, build/launchd, сценовая проверка, адаптивное мобильное разнесение игровых панелей и Mac/two-device приемка. На Mac нужно проверить реальные API ответы/отзыв/истечение сессии; Unity и устройства для этого шага здесь недоступны.

Следующая задача в P0 — спроектировать и реализовать server-side NGO admission handshake через существующие сессии (проверку токена на игровом сервере до обработки игровых сообщений), с сохранением свободной LAN-песочницы; затем подключить account-first список серверов к этому протоколу. Не переходить к другим игровым блокам.

## 2026-12-15 — Блокировка следующего полноценного блока Unity-приёмкой

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, Unity README, рабочая ветка и история Git; до обновления документов незакоммиченных изменений не было.
- [x] Сопоставлены ближайшие незавершённые пункты с исходниками и процедурами проверки. Импорт GLB/shader и проверка LOD, агрегированное меню `Island Survival > Проверить подбор в LAN`, восстановление профиля после перезапуска и LAN на двух устройствах требуют Unity Editor/Player или целевых устройств. README подтверждает, что сценарии editor-меню запускаются вручную и статический анализ не подтверждает их выполнение.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие отдельной `.sln`/`.csproj`/`.asmdef`: исполняемые файлы и C#-тестовый проект отсутствуют. Критерий нового журнала смерти охватывает согласование долговечных записей профиля и мира и требует компиляции плюс отказов/replay после перезапуска; тайник требует модели и утверждённого формата миграции/LAN.
- [x] Полноценный игровой блок, который можно безопасно реализовать и достоверно проверить доступными средствами, не найден. Игровые исходники не менялись; Unity-компиляция, импорт ассетов, editor/runtime-сценарии, Profiler и LAN-проверки не запускались.
- [x] ROADMAP и этот журнал обновлены конкретной блокировкой и следующим действием. `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. Статический просмотр и наличие файлов не подтверждают компиляцию C#, работу сериализации и сцены Unity, качество импорта/LOD, сохранение после перезапуска, производительность или сетевую корректность на устройствах.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и проверить LOD, выполнить `Island Survival > Проверить подбор в LAN`, затем пройти проверки профиля после перезапуска и LAN на двух устройствах. После записи фактических результатов выбрать следующий полноценный блок. Коммит и push не выполнять.

## 2026-12-15 — Проверка следующего блока: восстановление лута после смерти

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код `PlayerInventory.Save`, `DropPersistence` и `DroppedItem`; подтверждены ветка `feature/unity-migration` и чистая рабочая копия до правок.
- [x] Выбран незавершённый подпункт «Тело погибшего и последующий мешок с лутом»: в текущем `DropOnDeath` профиль сохраняется с очищенным инвентарём до создания мировых стопок. Существующий `CheckDeathDropSave` проверяет только отказ/повтор записи профиля; он не моделирует отказ или перезапуск между двумя долговечными записями.
- [x] Просмотрены `SaveData`, `HostState` и журналы выдач/выбросов: общего устойчивого идентификатора операции смерти и механизма восстановления обеих сторон нет. Однофайловое изменение без журнала может привести к потере либо повторной выдаче предметов, поэтому кодовая часть полного блока не изменялась.
- [x] Проверены команды `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все недоступны. Unity-компиляция и запуск editor-сценариев недоступны; не заявляются как выполненные.
- [x] ROADMAP дополнен точным пробелом проверки и последовательностью продолжения. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Полный блок смерти не реализован: сначала нужен общий идемпотентный журнал, связывающий потерю профиля с сохранёнными стопками мира и восстановлением после сбоя; после реализации необходимы editor-сценарии crash/replay и проверка в Unity.

Следующая задача — выполнить агрегированное меню `Island Survival/Проверить подбор в LAN` в Unity, включая существующий `CheckDeathDropSave` и проверки сохранений; затем реализовать общий журнал смерти и добавить сценарии отказа/восстановления между фиксациями профиля и мира.

## 2026-12-15 — Сохранение состояния Renderer при потоковой видимости

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, исходники и история Git; подтверждена ветка `feature/unity-migration`, исходных незакоммиченных изменений не было.
- [x] Изучены `IslandObjectVisibility.Register`, пакетный `LateUpdate`, очистка неактивных групп и подключённый к меню `CheckVisibilityBudget`. Найден дефект жизненного цикла: видимость начиналась с `true` без учёта состояния отдельных Renderer/LODGroup; после дистанционного отключения очистка могла оставить активный корень скрытым, а повторная регистрация включить изначально выключенный Renderer.
- [x] Реестр теперь хранит authored-состояние каждого Renderer и LODGroup. Дистанционное скрытие накладывается на сохранённое состояние Renderer; очистка восстанавливает authored-state только активного корня, а неактивный корень не меняется. Регистрация после очистки повторно считывает корректное исходное состояние.
- [x] `CheckVisibilityBudget` дополнен проверками изначально выключенного Renderer, повторной регистрации, дистанционного скрытия/очистки, дистанционного LODGroup и неизменности LODGroup неактивного корня. Проверка уже подключена к общему editor-меню.
- [x] ROADMAP обновлён. `git diff --check` прошёл; статически сверены все вызовы `SetGroup`, жизненный цикл группы и подключение проверки к меню.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют. Компиляция и `CheckVisibilityBudget` не запускались; Unity runtime и устройства не проверялись.

Ограничения. Проверка authored-state выполнена только статическим анализом, не в Unity. Профилирование CPU/GPU и памяти потоковой видимости по-прежнему требует Unity Profiler и целевых мобильных устройств.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckVisibilityBudget`, в Unity; затем профилировать потоковую видимость и проверить дистанционное скрытие/восстановление на iOS и Android.

## 2026-12-15 — Синхронизированная погода и дождь

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`.
- [x] Выбран независимый незавершённый подпункт погоды. Изучены `IslandAtmosphere`, `IslandAudio`, `SurvivalVitals` и общее меню редакторских проверок; климат уже опирался на синхронизированные часы, но не имел дождевых событий и ветрового воздействия.
- [x] Добавлен детерминированный расчёт облачности, дождя, ветра и тумана из общего игрового времени; вычисления одинаковы для LAN-участников и ограничены конечными диапазонами. HUD показывает русское название состояния, дождь использует один ограниченный эмиттер у камеры, сила ветра меняет громкость существующего ambient-канала.
- [x] Добавлен `CheckWeatherCalculation` для диапазонов, повторяемости и наличия дождя, шторма, тумана и ветра; сценарий подключён к `Island Survival/Проверить подбор в LAN`. Формат профиля и сетевые сообщения не менялись.
- [x] `git diff --check` прошёл; статически сверены зависимости компонентов, синхронизация через общий `worldHours`, вызов проверки и удаление созданных аудио/визуальных ресурсов.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и запуск editor-сценария не выполнялись; дождь, звук и LAN-синхронизация не проверялись в Play Mode или на устройствах.

Ограничения. Осадки представлены малым particle emitter у камеры, без столкновений с геометрией; текущая температура не опускается до условий снега, а сезонные волны жары не добавлены. Они остаются отдельной задачей. Статический анализ не доказывает компиляцию или визуальную нагрузку на мобильных устройствах.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, проверить детерминированную погоду на хосте и госте, видимость дождя под укрытием и звук ветра на целевых устройствах; затем продолжить погодный блок снегом и сезонной жарой.

## 2026-12-15 — Показатель теплового комфорта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, Git-история и статус ветки; подтверждена `feature/unity-migration` без исходных изменений до этой итерации.
- [x] Изучены `SurvivalVitals`, `IslandAtmosphere` и меню редакторских проверок. Добавлен производный показатель теплового комфорта от температуры, влажности и экспозиции; он использует существующие оценки жара/холода и отображается в HUD на русском.
- [x] Добавлен `CheckThermalComfort` для комфортной зоны, крайних жары/холода, влияния сырости под укрытием и нечисловых входов; проверка подключена к `Island Survival/Проверить подбор в LAN`. Формат профиля и сетевые сообщения не менялись.
- [x] `git diff --check` прошёл; статически сверены вызовы расчёта и подключение проверки к редакторскому меню.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; компиляция и запуск editor-сценария не выполнялись. HUD и климат не проверялись в Play Mode или на устройствах.

Ограничения. Комфорт — безразмерная оценка 0–100%, основанная на существующих игровых порогах теплового стресса; она информативна и не добавляет отдельное влияние на здоровье сверх уже реализованного воздействия жары/холода.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckThermalComfort`, в Unity и проверить HUD/укрытие в Play Mode; затем продолжить следующий независимый пункт ROADMAP, не повторяя заблокированные проверки без Unity.

## 2026-12-15 — Блокировка Unity-приёмки готовых механик

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код и история Git. Выбраны следующие открытые проверки возрождения ресурсов, сетевых поз, урона сердца и полного меню LAN; все соответствующие механики и editor-сценарии уже реализованы.
- [x] Проверен доступный runtime: Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Не запускались и не заявляются Unity-тесты, сборка или проверка на устройствах. Дублирование существующей реализации не выполнялось.
- [x] ROADMAP дополнен явной блокировкой этой проверки до доступности Unity.
- [x] `git diff --check` выполнен.

Ограничения. Статический анализ не подтверждает поведение в Unity, после перезапуска профиля или на двух мобильных устройствах.

Следующая задача — реализовать следующий независимый игровой блок из раздела 05 ROADMAP: температуру, влажность и комфорт; проверить его взаимодействие с погодой, виталами и сохранениями, добавить доступные editor-сценарии. Unity-приёмку ранее реализованных блоков выполнить при появлении Unity Editor.

## 2026-12-15 — Аудит прочности инструментов

- [x] По пункту 06 ROADMAP проверен полный путь прочности: каталог задаёт максимальный ресурс; `ResourceGatherer` и `HouseBuilder` уменьшают его после успешных действий; `WearTool` удаляет сломанный инструмент и сохраняет состояние. Прочность переносится между слотами, контейнером и мировой стопкой и включена в профиль.
- [x] Валидаторы профиля и контейнеров требуют допустимую прочность занятого инструмента и ноль для пустых слотов/обычных ресурсов. `CheckCraftAndWearSave` проверяет износ, отказ записи и поломку; `CheckStoredSlotValidation` проверяет границы данных. Обе проверки подключены в `PickupTransactionChecks`.
- [x] Сверены фактические вызовы и зависимости; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Редакторское меню, компиляция и проверка на устройствах не запускались.

Ограничения. При отказе сохранения уже выполненный игровой износ остаётся в памяти и ожидает повторной записи, чтобы нельзя было бесплатно повторять действие. Этот риск при аварийном завершении процесса до следующего сохранения отмечен в существующем журнале блока крафта/износа; статический аудит его не устраняет.

Следующая задача — реализовать очередь крафта с выбором/поиском рецептов и количеством, сохраняя текущие атомарные постановку, отмену и выдачу; затем выполнить редакторское меню и Unity-проверку очереди.

## 2026-12-15 — Быстрый перенос предметов в хранилища

- [x] Выбран следующий пункт раздела 06 из предыдущей записи. Проверены `StorageTouch`, `TransferStorage`, форматы ящика/печи/сердца дома и сетевой путь `BeginDeposit` → `RequestDeposit` с авторитетной обработкой хоста.
- [x] В открытом контейнере добавлено действие «Перенести выбранное»: локально оно объединяет совпадающие стопки, затем заполняет свободные слоты до лимита, оставляет частичный остаток и записывает снимок инвентаря/станций одной операцией. При отказе или исключении восстанавливаются обе стороны переноса. Для печи разрешены только её заданные входы.
- [x] В LAN быстрый перенос выбирает один подходящий слот за запрос и резервирует предмет на клиенте до ответа хоста; существующий сетевой протокол и авторитет хоста не менялись. Проверка `CheckStorageSave` расширена отказом/повтором, частичным объединением, остатком и допустимостью слотов печи; подключена к общему меню editor-проверок.
- [x] `git diff --check` прошёл. Лексическая проверка C#-комментариев, строк и разделителей прошла для двух изменённых файлов. Статически подтверждены подключение `CheckStorageSave`, откат обоих массивов, сетевой вызов `RequestDeposit` и сценарии ограничений печи.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню editor-проверок не запускались; ввод на устройствах, сохранение после перезапуска и LAN с двумя устройствами не проверены.

Ограничения. Локальный перенос распределяет одну стопку по нескольким слотам одной записью. LAN-протокол допускает один целевой слот и одну неподтверждённую операцию на запрос; оставшуюся часть можно перенести повторным действием после ответа хоста. Форматы сохранения не менялись.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить быстрый перенос ящик/сердце/печь, отказ записи и восстановление после перезапуска; затем определить миграцию форматов контейнеров 12/30/48 слотов с обратной совместимостью.

## 2026-12-15 — Проверки частичного объединения и прочности при переносе

- [x] Выбран независимый подпункт аудита инвентаря: текущие переносы между слотами и контейнерами уже выполняют сохранение с откатом, но `CheckStorageSave` не проверял частичное объединение в почти полную стопку и сохранность разной прочности инструментов при обмене.
- [x] В `PlayerInventory.Storage.cs` расширен `CheckStorageSave`: проверяются отказ записи и успешный повтор слияния, точный остаток в исходном слоте, а также откат/повтор обмена двух инструментов с сохранением прочности каждого предмета. Production-путь `MoveInventorySlots` не менялся.
- [x] Проверены реальные ограничения `Limit`, массивы инвентаря, обработка обмена/слияния и подключение `CheckStorageSave` через меню LAN. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. `CheckStorageSave` и компиляция не запускались; сохранение файлов, восстановление после перезапуска и ввод на устройствах не проверены.

Ограничения. Размер основного инвентаря остаётся 30 слотов с 6 слотами быстрого доступа и хранится в формате существующих сохранений. Переход к заявленным 24 слотам, экипировке и рюкзакам требует отдельной миграции профиля и согласования контейнерных/сетевых протоколов. Ящики и сердце дома также сохраняют текущие форматы 12 и 20 слотов; увеличивать их без миграции и обновления валидации/синхронизации нельзя.

Следующая задача — выполнить `CheckStorageSave` в Unity и проверить после перезапуска частичное объединение и обмен инструментов с разной прочностью; затем спроектировать миграцию инвентаря/экипировки и контейнерные форматы 12/30/48 слотов с обратной совместимостью и сетевыми тестами.

## Начало автономной разработки на VPS

Базовые механики перенесены на Unity.
Текущий приоритет — стабилизация LAN, затем аудит
и развитие игрового мира согласно ROADMAP.md.

Компиляция Unity и тесты на устройствах пока не выполнены.
Следующая задача: аудит сетевых операций и устранение
критических рисков дублирования и потери предметов.

## 2026-12-14 — Подбор выпавших предметов в LAN

- [x] Прослежен путь от DroppedItem.Take до PlayerInventory.Add и SaveForExit. Раньше повтор запроса мог повторно уменьшить стопку, а выдача принималась без проверки ожидающей операции.
- [x] SandboxNetwork и PickupTransaction допускают один активный запрос на подключение. По истечении трёх секунд клиент повторяет его с тем же номером. Хост проверяет сцену, дистанцию и стопку, хранит последний ответ, включая отказ. Клиент проверяет номер, идентификатор, вид и количество.
- [x] Если место закончилось, хост однократно создаёт остаток с исходной прочностью и сроком жизни. Возврат отправляется до следующего запроса по тому же упорядоченному надёжному каналу.
- [x] Добавлены проверки PickupTransactionChecks.Run в меню Unity «Island Survival/Проверить подбор в LAN» и meta-файлы.
- [x] Пройдены git diff --check и статическая сверка отправителей, обработчиков и размеров трёх сообщений (32, 36, 12 байт). Python проверил преобразование 1002 идентификаторов через две 64-битные части. Это отдельная проверка формата.
- [ ] Unity Editor и компилятор C# отсутствуют. Компиляция, запуск проверок редактора и LAN на двух устройствах остаются для приёмки. Проверить конкуренцию за последнюю стопку, задержку ответа и заполнение инвентаря во время ожидания.

Протокол подбора изменён, для LAN нужны одинаковые версии игры. Формат сохранений прежний. После отключения кэш удаляется. Разрыв между списанием и сохранением выдачи или возвратом может привести к потере предметов. Инвентарь остаётся клиентским. Аудит LAN продолжается. В ApplyDropDelta проверяется только наличие идентификатора среди текущих стопок, поэтому повтор старого создания после полного подбора может восстановить предмет.

Следующая задача — защитить ApplyDropDelta от повторного создания уже подобранных стопок с учётом срока жизни и перезапуска хоста. Добавить проверку последовательности «создание → полный подбор → повтор дельты».

## 2026-12-14 — Защита от повторного создания стопок в LAN

- [x] DropPersistence проверяет идентификаторы без учёта регистра. При полном подборе хост запоминает идентификатор до исходного срока исчезновения. Повторная дельта не восстанавливает стопку и не увеличивает остаток при частичном подборе.
- [x] DroppedItem.Take и SandboxNetwork передают результат подбора в DropPersistence. Хост сразу пытается записать изменения при создании из дельты, подборе и возврате остатка. Живые стопки и история выбывших записываются вместе в локальный JSON хоста. Старые файлы без поля retired загружаются с пустой историей. Сетевой снимок и одиночное сохранение используют прежнюю схему.
- [x] В PickupTransactionChecks.Run добавлена проверка слияния дельты при частичном и полном подборе, повторе после сериализации и загрузки JSON, смене регистра GUID и истечении срока. Проверка моделирует изменение количества в памяти.
- [x] git diff --check прошёл. Скрипт Python проверил баланс скобок и директив в четырёх файлах C#, порядок вызовов при обоих путях подбора, проверку истории до добавления и разделение локального и сетевого снимков.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция и меню «Island Survival/Проверить подбор в LAN» не запускались. На двух устройствах проверить повтор исходной дельты после полного подбора хостом и клиентом, включая перезапуск с диска.

Ограничения. Защита после перезапуска зависит от успешной записи. Восстановить историю ранее исчезнувших стопок из старого файла нельзя. Запись мира не атомарна с сохранением инвентаря. Срок и новый идентификатор при выбросе по-прежнему задаёт клиент. Частые синхронные записи требуют профилирования на устройствах.

Следующая задача — устранить потерю локального выброса между DroppedItem.Spawn и TickDrops при получении ReceiveDrops. Сохранять неподтверждённые создания отдельно от dropBaseline, согласовать подтверждение хоста и повторную отправку. Проверить приход снимка до первой отправки и потерю подтверждения после подбора другим игроком.

## 2026-12-14 — Подтверждение выбросов в LAN

- [x] PlayerInventory регистрирует создание стопки сразу при выбросе из слота, выпадении инвентаря и освобождении содержимого сердца дома. DropPersistence хранит исходные данные отдельно от снимка хоста. Очередь переживает ResetClientSync в той же сцене.
- [x] SandboxNetwork каждые 0,5 с отправляет до 64 ожидающих созданий по кругу. Снимок с живой стопкой подтверждает её и задаёт фактический остаток. При повторе после полного подбора хост добавляет в ответ отправителю поле collected по истории выбывших стопок. Сохранения не менялись.
- [x] В PickupTransactionChecks добавлен CheckPendingDrops для раннего снимка, потери ответа, полного подбора другим игроком и подтверждения частичного остатка. Подбор другим игроком моделируется в памяти.
- [x] git diff --check прошёл. Python проверил баланс скобок и директив в четырёх файлах C#, три вызова создания, регистрацию сообщения, передачу подтверждения и порядок обработки снимка.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция и тесты редактора не запускались. В Unity выполнить «Island Survival/Проверить подбор в LAN». На устройствах проверить задержку ответа, переподключение и удаление локальной копии после подтверждения полного подбора.

Ограничения. Нужны одинаковые версии LAN. Очередь теряется при выгрузке сцены или завершении процесса. Подтверждение отражает состояние мира в памяти хоста. При превышении лимита SendWorld в 120000 байт снимок не отправляется. Неподтверждённая стопка может оставаться видимой до ответа или истечения срока.

Следующая задача — согласовать выдачу при подборе с сохранением инвентаря и восстановлением после разрыва. Проследить SaveForExit, ввести устойчивый идентификатор выдачи и проверить разрыв до и после записи инвентаря без повторного начисления.

## 2026-12-14 — Восстановление подбора в LAN с локального диска

- [x] В PlayerInventory.Save прослежен SaveForExit. SaveNow возвращает результат записи. Перед отправкой клиент сохраняет запрос для адреса и сцены. При выдаче слоты и квитанция попадают в один JSON v1. При ошибке записи восстанавливаются прежние слоты и запрос.
- [x] SandboxNetwork и PickupTransaction используют сохранённый случайный ключ и номер операции. После начальной синхронизации клиент повторяет запрос либо отправляет уже записанный остаток, включая нулевой. Следующий подбор доступен после ответа хоста.
- [x] DropPersistence хранит последний результат каждого ключа вместе со стопками хоста. Выдача и подтверждение возврата отправляются после успешной записи. Повтор возврата не создаёт ещё одну стопку. Старые сохранения без списка операций читаются с пустой историей.
- [x] В PickupTransactionChecks и PlayerInventory.CheckPickupRecovery добавлены сценарии отказа записи, разрыва до и после записи и повтора возврата. Используются JSON в памяти и имитация результата записи.
- [x] git diff --check прошёл. Python проверил баланс скобок и директив в пяти файлах C#, пары имён четырёх сообщений, размеры буферов и проверки длины (40, 44, 20 и 20 байт), порядок сохранения и отправки ответов, наличие отката и разделение снимков.
- [ ] Unity Editor, dotnet, csc и mcs отсутствуют. Компиляция и меню «Island Survival/Проверить подбор в LAN» не запускались. На двух устройствах прервать связь до выдачи, после записи инвентаря и после создания остатка до получения подтверждения. Перезапустить обе стороны и сверить количество в мире и инвентаре.

Ограничения. Нужны одинаковые версии протокола LAN и прежний адрес и сцена хоста. Ключ операции не удостоверяет личность. История растёт с числом уникальных ключей. Синхронные записи требуют профилирования. Откат одной стороны на резервную копию может рассогласовать историю. LoadDatabase авторизованного игрока может заменить локальный инвентарь устаревшей серверной копией до PushDatabase.

Следующая задача — проследить LoadDatabase и PushDatabase для sandbox-01, сохранить базовую ревизию локального профиля и обработать повторный вход до отправки изменений и конфликт 409 без перезаписи более новой выдачи или повторного начисления.

## 2026-12-14 — Ревизии профиля при подборе в LAN

- [x] PlayerInventory.Save и PlayerInventory.Database сохраняют в JSON v1 базовую ревизию, идентификатор попытки для этой ревизии, отпечаток подтверждённых операций подбора и признак блокировки. Выбор копии применяется к авторизованному sandbox-01. При равной ревизии загружается локальный инвентарь. Если в старом файле есть отличающиеся квитанции без базы сравнения, обе копии остаются раздельными.
- [x] После потерянного ответа PUT клиент узнаёт собственную запись по идентификатору и следующей ревизии при входе или контрольном GET после 409. Подтверждение относится к отправленному снимку. Более поздние слоты и квитанции остаются локальными. При ошибке локальной записи TickSave пропускает PUT.
- [x] При неподтверждённом 409 PlayerInventory показывает предупреждение и блокирует отправку профиля, начало и повтор подбора. При следующем входе более новая серверная копия может заменить локальную, если журнал подбора не изменился с подтверждения. При расхождении с несинхронизированным подбором блокировка сохраняется. Автоматического сложения предметов нет.
- [x] В CheckPickupRecovery добавлен CheckProfileRecovery с JSON в памяти для старого файла, одинаковых ревизий, потерянного ответа, выдачи во время PUT, сторонней записи и отсутствующего профиля.
- [x] git diff --check прошёл. Python проверил баланс скобок и директив в трёх файлах C#, подключение проверки редактора, чтение и запись полей в частях PlayerInventory, порядок выбора снимка и отсутствие Restore в обработке PUT. Сверены маршруты, условие обновления ревизии и ответы 404 и 409 в persistence/app.py.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция, меню «Island Survival/Проверить подбор в LAN», HTTP и устройства не проверены. На двух устройствах проверить вход до PUT, обрыв после принятого PUT, встречную запись с 409 и повторный вход без сети после конфликта.

Ограничения. Расходящиеся профили с локальной выдачей требуют отдельного разрешения конфликта. Отпечаток охватывает только операции подбора. Другие локальные изменения могут быть вытеснены более новой серверной копией. При повреждении основного файла переход на .bak обходит сверку с базой. Дополнительная запись после подтверждения требует профилирования.

Следующая задача — провести восстановление из .bak через выбор ревизии до разрешения повтора подбора. Проверить случай, когда в резервной копии остался запрос, а база уже содержит выдачу, и отказ чтения обеих локальных копий.

## 2026-12-14 — Восстановление профиля sandbox-01 из резервной копии

- [x] PlayerInventory.Database проверяет основной файл и при ошибке читает .bak. Для более новой серверной ревизии сверяются владелец, адрес и последовательность операций. Если сервер уже сохранил выдачу по резервному запросу, загружается весь серверный снимок даже при совпадении идентификатора попытки PUT.
- [x] При конфликте резервной копии, отсутствии связи для её сверки или отказе чтения обеих копий запись и подбор отключены. PlayerInventory показывает предупреждение. При отсутствии обоих файлов доступна обычная загрузка с сервера или создание профиля.
- [x] PlayerInventory.Save выделяет проверку формата, слотов и очереди до применения данных. Первая замена повреждённого файла сохраняет исправную .bak. Формат v1 не изменён.
- [x] В CheckProfileRecovery добавлены проверки с JSON в памяти для повреждённого и отсутствующего основного файла, общей попытки PUT, обратного расхождения квитанций, равной ревизии, отсутствия профиля и двух ошибок чтения.
- [x] git diff --check прошёл. Python проверил баланс скобок и директив трёх файлов C#, подключение проверки редактора, порядок выбора копии, защиту .bak и сигнатуру Matches. В SandboxNetwork сверены проверки SaveReady перед повтором подбора.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция, меню «Island Survival/Проверить подбор в LAN», файловые операции на устройствах и HTTP не проверены.

Ограничения. Проверка до выбора копии не охватывает создание станций и целостность всех полей журнала подбора. При двух ошибках чтения автоматического замещения файлов серверным снимком нет. Изменения, сохранившиеся только в повреждённом файле, восстановить из .bak нельзя.

Следующая задача — добавить проверку целостности списка PickupTransaction при чтении локального и серверного профиля до выбора ревизии. Проверить пустые записи, повтор адреса, некорректные номера операций и остаток больше выдачи.

## 2026-12-14 — Целостность журнала подбора LAN

- [x] PickupTransaction и PlayerInventory.Save проверяют владельца, непустой адрес, уникальность адреса в списке, номер операции, GUID, вид предмета, вместимость, выдачу, остаток и состояние ожидающего запроса. Ноль и предельный ulong исключены из номеров операций. Формат v1 без журнала сохранён.
- [x] PlayerInventory.Database применяет проверку к основному файлу и .bak до выбора ревизии, при загрузке из базы, сверке после 409 и подготовке PUT. При повреждённом успешном ответе GET авторизованный sandbox-01 блокирует загрузку, запись и подбор до повторного входа.
- [x] В CheckPickupRecovery через CheckProfileRecovery подключён CheckPickupJournal. Добавлены сценарии повреждения записей, выбора исправной .bak, отказа серверному снимку, полного остатка до и после подтверждения и старого профиля без журнала.
- [x] git diff --check прошёл. Python статически проверил баланс скобок и директив трёх файлов C#, восемь JSON-фрагментов и имена сериализуемых полей, вызовы проверки в обоих GET, перед PUT, возвратом локальной копии и применением списка. Сверены вызовы в SandboxNetwork и меню редактора.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция, выполнение сценариев редактора, HTTP и устройства не проверены. В Unity отдельно проверить чтение предельного ulong через JsonUtility.

Ограничения. Проверка оценивает внутреннюю согласованность записи. Она не доказывает факт выдачи хостом. Адрес сравнивается посимвольно по правилам FindPickup.

Следующая задача — проверить переходы ChooseBackup при одинаковом номере операции и разном признаке Settled. Исключить повтор уже подтверждённого возврата при восстановлении из .bak и добавить сценарии для обоих направлений расхождения и нулевого остатка.

## 2026-12-14 — Подтверждение возврата при восстановлении из .bak

- [x] В PlayerInventory.Database метод ChooseBackup сверяет журнал выбранного снимка с предыдущим. При равной ревизии выбирается резервная копия, при более новой серверной ревизии выбирается база. Потеря записи, уменьшение номера операции или откат Settled при том же номере вызывают конфликт. Формат v1 сохранён.
- [x] В CheckProfileRecovery подключён CheckBackupSettlement. Добавлен 21 сценарий с чтением .bak и серверного JSON для остатков 0, 2 и 4 из 4, включая расхождение сумм и оба направления изменения подтверждения.
- [x] Сверены сигнатуры ReadProfile, ParseDatabaseProfile, Settle и путь от конфликта в LoadProfile до блокировки повтора через SaveReady в SandboxNetwork. Проверены баланс скобок и директив, git diff --check. Python проверил извлечённое логическое условие при совпадающем запросе на 162 комбинациях стадий, остатков и направлений выбора.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция, сценарии меню «Island Survival/Проверить подбор в LAN», HTTP и переподключение устройств не проверены.

Ограничения. При противоречии журналов восстановление блокируется без автоматического объединения инвентарей. Проверка Python не выполняет C# и сериализацию Unity.

Следующая задача — проверить ветку OwnWrite при загрузке основного файла и ответе 409. Добавить сценарии общей попытки PUT с разными стадиями одной операции и исключить откат подтверждения при принятии серверной ревизии.

## 2026-12-14 — Повтор PUT и подтверждение возврата в sandbox-01

- [x] В PlayerInventory.Database вынесена общая проверка PreservesPickups для основной и резервной копий. При совпадении попытки PUT ChooseProfile сохраняет локальный снимок, если он учитывает все серверные операции. Если серверный журнал опережает локальный и сохраняет его операции, загружается весь серверный снимок. Несовместимые журналы вызывают конфликт.
- [x] После HTTP 409 VerifyProfileWrite через CanAcceptRetry проверяет, что текущий журнал сохраняет операции отправленного и серверного снимков. При расхождении StopProfileSync блокирует синхронизацию и подбор. Формат сохранений прежний.
- [x] В CheckProfileRecovery подключены 27 сценариев CheckOwnWriteRecovery для основного файла и решения после 409. Охвачены запрос, выдача, подтверждение остатков 0, 2 и 4, разные суммы, изменение состояния в полёте и чужая попытка.
- [x] Сверены вызовы из PickupTransactionChecks и сигнатуры ReadProfile, ParseDatabaseProfile, Settle, AcceptProfile и SaveNow. Проверены баланс скобок и директив и git diff --check. Python сравнил извлечённое условие перехода с моделью на 343 тройках состояний одной операции при совпадающих реквизитах запроса.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция, выполнение C# и JsonUtility, реальные HTTP-запросы и проверка на устройствах остаются открытыми.

Ограничения. При выборе серверного снимка локальные изменения вне журнала подбора отдельно не переносятся. Проверка Python охватывает только логику стадий и остатков.

Следующая задача — проверить ChooseProfile при другой попытке PUT и более новой серверной ревизии для чистого локального журнала. Исключить потерю подтверждения и пропажу адреса при выборе Remote, обновить сценарий CheckProfileRecovery с переходом от выдачи к ожидающему запросу.

## 2026-12-14 — Выбор профиля sandbox-01 после записи другого устройства

- [x] В PlayerInventory.Database метод ChooseProfile проверяет через PreservesPickups, что более новая сторонняя запись сохраняет все локальные операции даже при чистом журнале. При равной ревизии локальный снимок должен сохранять операции базы. Формат v1 не изменён.
- [x] В CheckProfileRecovery исправлено ожидание для отката выдачи к запросу. Подключены 25 сценариев CheckOtherWriteRecovery с чтением основного файла и серверного JSON, остатками 0, 2 и 4, двумя адресами и сменой номера операции.
- [x] Сверены сигнатуры Begin, Settle, ReadProfile и ParseDatabaseProfile, а также обработка конфликта в LoadProfile, FindPickup и начале подбора. Проверены баланс скобок и директив и git diff --check. Python проверил два извлечённых условия выбора на 2500 комбинациях для модели двух адресов с пятью состояниями и признаком локальных изменений.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция, выполнение C#, JsonUtility, HTTP и устройства не проверены. Модель Python заменяла PreservesPickups сравнением стадий.

Ограничения. При конфликте основной файл остаётся источником локального инвентаря, синхронизация и подбор блокируются. Автоматического объединения снимков нет.

Следующая задача — проследить в SandboxNetwork обработку запоздалой выдачи после блокировки профиля при 409. Проверить путь до CommitPickup и возврата остатка, добавить сценарий конфликта между отправкой запроса и получением выдачи.

## 2026-12-14 — Запоздалые ответы LAN при конфликте профиля

- [x] В SandboxNetwork все три пути отправки используют PickupToSend. В PlayerInventory.Save выдача повторно сверяет ссылку с доступным запросом до изменения слотов. При конфликте запрос остаётся в журнале без отправки возврата.
- [x] CommitPickupAck проверяет владельца, номер и остаток. При ошибке SaveNow восстанавливает открытую квитанцию для повтора. В PlayerInventory.Database выделен BlockProfileSync, сообщение о конфликте учитывает результат записи. Форматы сети и сохранений прежние.
- [x] В CheckPickupRecovery добавлены сценарии до загрузки, блокировки после выбора запроса, позднего подтверждения, неверных реквизитов, сбоя записи и повтора для остатков 0, 2 и 4 из 4.
- [x] Сверены сигнатуры Complete, Settle, SaveNow и обработчики выдачи и возврата. Python проверил баланс скобок и директив, три вызова отправки, расположение проверок и подключение сценария из PickupTransactionChecks. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs недоступны. C# не компилировался. Сценарии редактора, реальные HTTP 409, сбой диска и LAN на устройствах не проверены.

Ограничения. Сценарии имитируют блокировку и результат записи. При неудачной записи признака конфликта его сохранность после перезапуска не гарантирована.

Следующая задача — проверить на хосте ReceivePickupReturn и DropPersistence.StoreResult при ошибке записи после создания остатка. Исключить потерю или повторное создание стопки при повторе того же возврата и добавить сценарий восстановления.

## 2026-12-16 — Сверка транзакционного возврата LAN

- [x] Продолжена незавершённая задача возврата остатка. По исходникам подтверждено, что `ReceivePickupReturn` делегирует `CommitReturn`; хост сохраняет квитанцию и стопку одним снимком, а при отказе возвращает исходную квитанцию и немедленно деактивирует временную стопку перед отложенным удалением.
- [x] Сверено, что повтор уже закрытой операции с теми же номером и суммой возвращает существующую квитанцию без записи и создания стопки, поэтому потеря сетевого подтверждения не дублирует предметы. `CheckReturnRecovery` подключён к агрегированному Editor-меню и покрывает остатки 0, 2 и 4, отказ, повтор, чтение снимка и неверные реквизиты.
- [x] ROADMAP приведён в соответствие с кодом: транзакционная часть закрыта; отдельно оставлены Unity/LAN-приёмка и проверка соседней первичной выдачи (`CheckGrantRecovery`).
- [x] Выполнен `git diff --check` после обновления документации.

Ограничения. Unity Editor, C#-компиляторы и устройства недоступны. `CheckReturnRecovery` не запускался; файловый отказ, PlayMode deferred-destroy, перезапуск процесса и LAN-сценарий не проверены. Удаление `.priority-task-done` существовало в исходном рабочем дереве и сохранено без изменений.

Следующая задача — в Unity выполнить `CheckReturnRecovery` и `CheckGrantRecovery`; на двух устройствах проверить сбой записи и повтор возврата/выдачи с потерей подтверждения и перезапуском хоста. Коммит и push не выполнять.

## 2026-12-14 — Откат возврата при сбое записи хоста LAN

- [x] SandboxNetwork.ReceivePickupReturn передаёт возврат в DropPersistence.CommitReturn. Хост записывает копию квитанции вместе с остатком. При сбое восстанавливает открытую операцию и сразу отключает временную стопку до удаления. Клиент не получает подтверждение сбоя как успешный возврат.
- [x] Повтор с совпадающими номером и суммой по закрытой операции получает подтверждение без создания стопки и записи. StoreResult остался на пути выдачи. Форматы сети и сохранений прежние.
- [x] В PickupTransactionChecks подключён CheckReturnRecovery для остатков 0, 2 и 4 из 4. Сценарий имитирует отказ записи после захвата снимка, повтор в том же кадре, чтение квитанции из JSON, потерю ответа и неверные номер и сумму.
- [x] Сверены сигнатуры Copy, Settle, Spawn, SaveLocal и места вызовов StoreResult и CommitReturn. Python проверил баланс скобок и директив, порядок записи, отката и подтверждения и подключение сценария. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция и запуск C#, реальный отказ диска, перезапуск хоста и LAN на устройствах не проверены.

Ограничения. Сценарий восстанавливает квитанцию из снимка в действующей сцене. Полная загрузка мира с диска и отложенное удаление в PlayMode требуют Unity.

Следующая задача — проверить сбой StoreResult при первичной выдаче в ReceivePickup. Добавить сценарии частичного и полного списания, повтор запроса до и после автосохранения и восстановление результата без повторного списания.

## 2026-12-14 — Повтор первичной выдачи после сбоя записи хоста LAN

- [x] SandboxNetwork.ReceivePickup вызывает DropPersistence.CommitGrant. Хост один раз ищет стопку и списывает предметы. При отказе записи удерживает результат в памяти, блокирует ответ и возврат до сохранения. Любой успешный снимок хоста сохраняет все ожидающие выдачи. Повтор совпадающего запроса после записи или загрузки получает прежний результат без обращения к диску.
- [x] В DroppedItem.ApplyWorldCount добавлено немедленное удаление пустой стопки вне PlayMode. В игре сохранено отложенное удаление. Форматы сообщений и файлов прежние.
- [x] В PickupTransactionChecks подключён CheckGrantRecovery для списания 4 и 10 из 10 с повторной записью по запросу и через автосохранение. Проверяются два отказа записи, подмена вместимости, смена номера, преждевременный возврат, состав снимка и повтор после чтения результата из JSON.
- [x] Сверены сигнатуры Begin, Resolve, Matches, ApplyWorldCount и вызовы сохранения. Python проверил баланс фигурных скобок и директив в четырёх файлах C#, порядок проверок, отправки и сброса признака несохранённых выдач, подключение сценария. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция и запуск сценариев, отказ диска, перезапуск и LAN на устройствах не проверены.

Ограничения. Сценарий имитирует результат записи и восстанавливает журнал и список удалённых стопок в текущей сцене. При остановке до первой успешной записи остаётся предыдущий снимок, клиенту нужно повторить запрос.

Следующая задача — проверить загрузку HostState в DropPersistence.Start при повреждении журнала выдач. Исключить молчаливое перезаписывание дубликатов владельца и сохранение поверх некорректного состояния. Добавить сценарии для старого формата и повреждённых записей.

## 2026-12-14 — Защита журнала выдач при загрузке хоста LAN

- [x] DropPersistence.Start вызывает ReadHostState до создания стопок. Метод собирает временный словарь и отклоняет повтор владельца, повреждённые операции и неверную форму поля pickups. При отказе Ready остаётся ложным, поэтому стартовая запись, автосохранение, пауза и выход не перезаписывают файл.
- [x] PickupTransaction использует общую проверку полей для клиента и хоста. Хост дополнительно проверяет стадию, отсутствие клиентского адреса, остаток, координаты и срок для ненулевой выдачи. Истёкшие квитанции сохраняются для повтора.
- [x] В PickupTransactionChecks подключён CheckHostJournal со старым форматом, пустым журналом, двумя владельцами и повреждёнными снимками. CheckGrantRecovery и CheckReturnRecovery используют рабочий путь чтения журнала.
- [x] Сверены вызовы CommitGrant и CommitReturn. Python проверил баланс скобок и директив в трёх файлах C#, порядок проверки и применения журнала, условие SaveLocal, подключение сценария и шесть вариантов поля pickups на регулярном выражении. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция, JsonUtility, сценарии редактора, реальные файлы и LAN на устройствах не проверены.

Ограничения. Полное отсутствие поля pickups неотличимо от старого формата. Проверка формы поля рассчитана на имена, записанные JsonUtility. Автоматического отката на .bak нет, поскольку более старый снимок может потерять подтверждённую выдачу.

Следующая задача — проверить RestoreRetired и восстановление drops при повреждении идентификаторов, повторе стопок и пересечении с действующими записями retired. Исключить повторное создание предметов и перезапись повреждённого снимка, добавить сценарии совместимости со старым форматом.

## 2026-12-14 — Восстановление стопок и истории подбора хоста LAN

- [x] DropPersistence.ReadHostState заменяет RestoreRetired. До создания предметов проверяются форма массивов, идентификаторы, сроки, количество, тип и координаты стопок. Дубли внутри каждого списка отклоняются независимо от регистра. Действующая запись retired несовместима с живой стопкой того же ID. История и журнал применяются вместе после всех проверок.
- [x] Для формата до 62ce978 без полей id, retired и pickups генерируются идентификаторы. Существующие корректные ID сохраняются. Сетевые создания используют ту же проверку ID и параметров стопки.
- [x] В PickupTransactionChecks подключён CheckHostDrops. CheckDropReplay читает снимки через рабочий метод с заданным временем.
- [x] Сверены исторические схемы 37a9740 и 62ce978^, вызовы Spawn, ApplyDropDelta и SaveLocal. Python проверил баланс фигурных скобок и директив, порядок загрузки и применения состояния, условие записи, подключение трёх сценариев и 15 примеров регулярного выражения для массивов. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция, сценарии редактора, миграция на диске и LAN на устройствах не проверены.

Ограничения. Полное исчезновение всех полей идентификаторов и обеих историй неотличимо от старого формата. Проверка имён полей рассчитана на JSON от JsonUtility. До первой успешной записи сгенерированные ID остаются в памяти.

Следующая задача — проверить подтверждение создания стопок в ApplyDropDelta и SandboxNetwork при сбое SaveLocal. Исключить снятие клиентского запроса с повтора до успешной записи хоста, проверить повторную дельту и автосохранение без дублей.

## 2026-12-14 — Подтверждение выброса после записи хоста LAN

- [x] DropPersistence.CommitCreations создаёт только новые стопки. При отказе записи они остаются в сцене и учитываются при повторе. NetworkDrops скрывает несохранённые создания, CollectedIds исключает несохранённый полный подбор. Успешная запись хоста, включая автосохранение, снимает ограничения. Форматы сети и файла сохранены.
- [x] В PickupTransactionChecks подключён CheckCreationRecovery с двумя вариантами восстановления через повтор дельты и автосохранение. Сценарий проверяет очередь клиента, число стопок и записей, частичный и полный подбор. В CheckPendingDrops клиентская копия исключена из имитации записи хоста.
- [x] Сверены сигнатуры Spawn, SaveLocal, SaveSnapshot и обработка null в SandboxNetwork.ReceiveDropDelta. Python проверил пять вызовов NetworkDrops в SandboxNetwork, порядок проверки записи и ответа, фильтр снимка, подключение проверки, баланс фигурных скобок и директив в трёх файлах C#. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs отсутствуют. Компиляция, выполнение сценариев редактора, ошибки реального диска и LAN на устройствах не проверены.

Ограничения. Хост видит стопку до записи и может подобрать её. Инвентарь хоста и мир сохраняются раздельно. Клиентская очередь переживает переподключение в пределах сцены, но теряется при завершении процесса.

Следующая задача — проследить локальный подбор хостом от DroppedItem.Take до SaveHostPickup и записи PlayerInventory. Проверить риск двойной выдачи после перезапуска при отказе одной из записей и добавить сценарий восстановления.

## 2026-12-14 — Локальный подбор хоста LAN и восстановление двух файлов

- [x] Прослежен путь DroppedItem.Take. Раньше инвентарь менялся до записи мира, результат SaveLocal игнорировался, а профиль записывался отдельно. После перезапуска могла вернуться уже подобранная стопка.
- [x] DropPersistence формирует снимок с остатком или записью retired до изменения объекта. PlayerInventory.Save публикует временный файл переименованием в .pickup рядом с профилем. Журнал содержит оба итоговых снимка и контрольную сумму. До публикации отказ отменяет выдачу в слотах. После публикации подбор считается совершённым.
- [x] Повтор замены файлов выполняется до последующих записей и при запуске обеих ролей LAN. Совпадающий файл пропускается для сохранения .bak. Если при запуске журнал не удаётся применить, загрузка профиля и мира хоста блокируется. Основные форматы сохранений не менялись.
- [x] В PickupTransactionChecks подключены CheckLocalHostCounts и CheckLocalHostRecovery. Добавлены сценарии остатка и полного подбора, отказа первой и второй записи, прерывания перед очисткой, повторного восстановления и сохранности .bak. CheckPickupRecovery дополнен откатом слотов при неготовом профиле.
- [x] Сверены сигнатуры Take, FreeFor, Add, Capture, SaveNow и ReadHostState. Python проверил баланс скобок и директив в четырёх файлах C#, пять последовательностей вызовов и подключение трёх проверок редактора. git diff --check прошёл.
- [ ] Unity, dotnet, csc и mcs недоступны. Компиляция и сценарии редактора не запускались. Не проверены реальные прерывания записи, LAN и производительность на iOS и Android.

Ограничения. Журнал временно требует места для двух полных снимков. При длительном отказе диска новые изменения после подтверждённого подбора могут остаться только в памяти. Восстановление локальных файлов не гарантирует выбор той же версии профиля при конфликте с базой.

Следующая задача — проследить выбор профиля в LoadDatabase и обработку HTTP 409 после локального подбора хоста. Проверить, может ли удалённая ревизия вытеснить восстановленный инвентарь при уже списанной стопке, и добавить сценарий конфликта.

## 2026-12-14 — Конфликт профиля после локального подбора хоста

- [x] Прослежен путь от восстановления .pickup до LoadProfile и VerifyProfileWrite. Прежняя сверка учитывала только клиентские запросы. Более новая ревизия другого устройства могла заменить инвентарь после списания стопки в мире хоста.
- [x] В PlayerInventory.Save.cs добавлены номер и идентификатор последнего подбора хоста и номер подтверждённого подбора. При отказе записи квитанция откатывается вместе со слотами. При конфликте новый локальный подбор блокируется. Для старых файлов v1 без этих полей счётчики равны нулю.
- [x] В PlayerInventory.Database.cs обновлены выбор основного файла и .bak, восстановление состояния синхронизации, подтверждение PUT и сверка после HTTP 409. Ответ на предыдущую запись оставляет последующий подбор неподтверждённым.
- [x] В CheckPickupRecovery расширена проверка отката и через CheckProfileRecovery подключён CheckHostProfileRecovery. Добавлены сценарии потери ответа, двух подборов, чужой ревизии, несовпадения квитанций и повреждённого счётчика.
- [x] Python проверил баланс скобок и директив в обоих файлах, порядок операций при откате, загрузке и сверке 409, подключение проверки редактора и число упоминаний CanAcceptRetry. git diff --check прошёл.
- [ ] Unity, dotnet, csc, mcs и mono на VPS недоступны. Компиляция, выполнение сценариев редактора и проверка с базой на двух устройствах остаются открытыми.

Ограничения. Старые файлы не позволяют установить факт прежнего несинхронизированного подбора хоста. Конфликтующие инвентари автоматически не объединяются. Резервная копия может предшествовать последнему подбору.

Следующая задача — проверить восстановление при повреждении основного профиля после очистки .pickup, когда .bak и база ещё не содержат подбора, а мир уже записан. Добавить сценарий и защиту от незаметного отката инвентаря.

## 2026-12-14 — Резервная копия инвентаря после подбора хоста

- [x] В PlayerInventory.Save.cs ReplayHostPickup записывает мир, профиль и его .bak до удаления .pickup. При сбое журнал остаётся для повтора. Поле keepBackup сохранено для проверки контрольной суммы старых журналов.
- [x] В CheckLocalHostRecovery добавлены создание и замена .bak, отказ третьей записи и прерывание перед очисткой. Проверяется сохранность журнала при сбое.
- [x] В PlayerInventory.Database.cs через CheckHostProfileRecovery подключён CheckHostBackupAfterPickup. После повреждения основного файла сценарий сверяет три единицы древесины и квитанцию, выбор копии при базовой ревизии и конфликт при более новой записи без подбора.
- [x] Python проверил баланс скобок и директив в обоих файлах, порядок трёх записей и удаления журнала, подключение проверок. git diff --check прошёл.
- [ ] Unity, dotnet, mono, csc и mcs недоступны. Компиляция, выполнение проверок редактора и перезапуск на устройствах не проверены.

Ограничения. Каждый подбор требует дополнительной записи профиля. Сразу после подбора обе копии содержат одну версию. Уже удалённые журналы старых версий восстановить этим изменением нельзя. Для загрузки резервной копии sandbox-01 по-прежнему требуется связь с базой.

Следующая задача — проверить, как хост загружает мир при повреждении sandbox-drops после очистки .pickup. Добавить сценарий с устаревшей .bak мира и исключить повторное появление уже подобранной стопки.

## 2026-12-14 — Восстановление мира после локального подбора хоста

- [x] В DropPersistence.Start найден риск запуска пустого мира при отсутствии основного файла и наличии .bak. Повреждённый JSON ранее блокировал загрузку без попытки восстановления.
- [x] В PlayerInventory.Save.cs ReplayHostPickup устанавливает мир, его .bak и .hash, затем обе копии профиля до удаления .pickup. Формат журнала сохранён.
- [x] В DropPersistence.cs LoadHostWorld сверяет Hash128 и проверяет содержимое через ReadHostState до ремонта основного файла. При отсутствии достоверного снимка загрузка и запись блокируются. WriteSnapshot удаляет .hash перед обычной заменой мира хоста.
- [x] В PickupTransactionChecks подключён CheckHostWorldRecovery для полного и частичного подбора, повреждения, отсутствия и подмены основного файла, устаревшей копии и обычной записи. CheckLocalHostRecovery расширен до пяти отказов записи и прерывания перед очисткой.
- [x] Python проверил баланс скобок и директив в трёх файлах C#, порядок установки снимков, загрузки, восстановления и удаления .hash, подключение двух проверок. git diff --check прошёл.
- [ ] Unity Editor, dotnet, mono, csc и mcs недоступны. Компиляция, сценарии редактора и проверки файловых операций на iOS и Android не выполнялись.

Ограничения. Подбор требует двух дополнительных записей на диске. После обычной замены мира и в старых сохранениях без .hash доступна только проверка структуры основного файла. Если при этом основной файл утрачен, а .bak существует, автоматическое восстановление отключено.

Следующая задача — проверить доступность LAN при отказе LoadHostWorld. Проследить запуск SandboxNetwork и обработку запросов до DropPersistence.Ready, исключить подтверждение операций и выдачу пустого начального снимка при заблокированной загрузке.

## 2026-12-14 — Запуск LAN после загрузки предметов хоста

- [x] SandboxNetwork ждёт кадр до проверки DropPersistence.Ready. При отказе загрузки или отсутствии компонента показывает причину, не создаёт NetworkManager и не регистрирует обработчики. ClientJoined и ReceiveInitialSync используют SendInitialState с общей проверкой готовности.
- [x] PlayerInventory.DropSelected сохраняет стопку при недоступном мире хоста. SurvivalVitals.Respawn уже ждал готовности существующего компонента, теперь учитывает и его отсутствие у хоста.
- [x] В DropPersistence.CheckHostWorldRecovery подключена проверка SandboxNetwork.CheckSessionStartup с подменой запуска транспорта. Сценарии охватывают отсутствие компонента, отказ при устаревшей копии, готовность после восстановления, клиентский и одиночный режимы.
- [x] Python проверил баланс скобок и директив четырёх файлов C#, порядок допуска хоста и списания стопки, наличие проверок готовности в обработчиках подбора, возврата, дельты и снимков, подключение сценариев. git diff --check прошёл.
- [ ] Unity Editor, dotnet, mono, csc и mcs недоступны. Компиляция, выполнение сценариев редактора и подключение устройств не проверены.

Ограничения. Локальная загрузка предметов хоста сейчас синхронна. При переходе на асинхронную загрузку потребуется явный сигнал завершения. После отказа нужна повторная загрузка сцены. Блокировка сети не останавливает всю локальную симуляцию.

Следующая задача — проверить доступность LAN при отказе загрузки построек и ресурсов. Проследить HouseBuilder.LoadBuildings и ResourcePersistence.Start, исключить запуск частично загруженного мира и добавить сценарии отказа.

## 2026-12-14 — Готовность построек и ресурсов хоста LAN

- [x] SandboxNetwork проверяет DropPersistence, HouseBuilder и ResourcePersistence перед открытием транспорта, при вычислении InitialSyncReady и отправке начальных снимков. Интерфейс сообщает, какой компонент не загрузился.
- [x] HouseBuilder публикует Ready после восстановления построек. ResourcePersistence проверяет сцену, список, уникальность и наличие идентификаторов, неотрицательные остатки и сроки до применения записей. Сохранены чтение построек версий 1 и 2 и пропуск неизвестных узлов ресурсов.
- [x] Для построек и ресурсов хоста отсутствие основного файла при наличии .bak или .tmp блокирует загрузку. Автоматический выбор копии без подтверждения её актуальности отключён.
- [x] В CheckHostWorldRecovery и CheckSessionStartup добавлены сценарии отсутствия компонентов, оставшихся копий, повреждённых записей, повторных идентификаторов и успешного допуска.
- [x] Python проверил баланс скобок и директив в четырёх файлах C#, порядок проверок перед открытием транспорта, отправкой снимка и применением ресурсов, подключение сценариев. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение сценариев редактора, проверка JsonUtility и подключение устройств остаются открытыми.

Ограничения. Загрузка хоста синхронна. При отказе одного компонента другие могут продолжать локальную симуляцию и сохранение. После исправления файлов потребуется перезапуск сцены.

Следующая задача — проследить PlayerInventory.SaveReady и NetworkStations при отказе загрузки профиля хоста. Исключить выдачу неполного состояния станций и обработку общих операций до готовности профиля, добавить сценарии отказа.

## 2026-12-14 — Допуск хоста LAN после восстановления профиля и станций

- [x] PlayerInventory.Save различает ожидание начальной загрузки, готовый профиль и отказ восстановления или конфликт. Фоновая отправка готового профиля не блокирует сеанс.
- [x] SandboxNetwork ждёт профиль до открытия транспорта, проверяет готовность перед начальным снимком и обработкой всех 19 именованных сообщений хоста. При позднем конфликте блокирует обмен и вызывает Shutdown в Update.
- [x] В CheckSessionStartup добавлены сценарии отсутствия профиля, ожидания с успехом и отказом, фоновой отправки и конфликта до и после допуска. Изолированный PlayerInventory на неактивном объекте имитирует состояния без чтения реального профиля.
- [x] Python сверил с HEAD имена и привязки 19 сообщений, проверил сигнатуры обработчиков, порядок допуска, отправки и остановки, баланс фигурных скобок и директив двух файлов C#. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение PickupTransactionChecks, задержка GET и разрыв LAN при конфликте на устройствах не проверены.

Ограничения. Остановка транспорта не останавливает локальную симуляцию. Для повторного запуска хоста нужна перезагрузка сцены.

Следующая задача — изменить ApplyNetworkStations и ReceiveStations, чтобы отклонённый или слишком большой снимок не устанавливал stationBaseline и клиент продолжал запрашивать начальное состояние. Добавить проверки отказа и успешного повтора.

## 2026-12-14 — Повтор начального снимка станций LAN

- [x] PlayerInventory.ApplyNetworkStations возвращает результат восстановления. Проверяет готовность, лимит 120000 байт UTF-8, наличие массива, предел 500 записей и уникальность ключей до создания объектов.
- [x] SandboxNetwork.ReceiveStations обновляет stationBaseline только после успешного восстановления. При первом отказе в маске запроса остаётся бит 8. При позднем отказе сохраняется принятый снимок. Входящая дельта станций также проверяется по байтам.
- [x] В CheckSessionStartup через CheckHostAdmission подключён CheckStationSync. Сценарии охватывают отсутствующие и повреждённые данные, неверный тип, дубликат, 501 запись, превышение размера, успешный повтор с пустым массивом и последующий отказ.
- [x] Python проверил порядок проверок и обновления снимка, подключение сценария и маски повтора, баланс скобок и директив двух файлов C#. Строка с кириллицей превышает лимит только по байтам. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Остаются компиляция, запуск проверок редактора, проверка поведения JsonUtility и реальные повторы LAN на устройствах.

Ограничение. Если полный снимок постоянно превышает лимит, начальная синхронизация не завершится. Разбиение снимка на части не реализовано.

Следующая задача — вернуть результат отправки из SendWorld и обновлять stationBaseline клиента только при отправке дельты. Проверить отказ по размеру и повтор после уменьшения дельты.

## 2026-12-14 — Повтор исходящей дельты станций LAN

- [x] SandboxNetwork.SendWorld возвращает результат локальной отправки. При пустых данных, превышении 120000 байт UTF-8 или недоступности транспорта клиент сохраняет stationBaseline для следующего расчёта.
- [x] PlayerInventory.Save использует общий предел 100 операций при создании и применении дельты станций.
- [x] В CheckStationSync добавлены проверки большой дельты, границы 100/101 операций, одной отправки уменьшенной дельты и отсутствия повторной отправки без изменений. В редакторе тест перехватывает сообщение после сериализации в буфер.
- [x] Python проверил порядок вызовов, условие обновления снимка, исключение перехвата из сборки игрока, баланс скобок и директив двух файлов C#. Пример JSON в Python составил 60089 символов и 120089 байт UTF-8. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, CheckStationSync с JsonUtility и обмен LAN на устройствах не проверены.

Ограничения. Возврат из SendNamedMessage не подтверждает применение на хосте. Дельта сверх лимитов останется неотправленной до уменьшения или замены состояния снимком хоста. Автоматического разбиения нет.

Следующая задача — учитывать результат SendWorld при обновлении resourceBaseline в TickResources и baseline при отправке sandbox.delta для построек. Добавить проверки отказа и повторной отправки для обоих путей.

## 2026-12-14 — Повтор отправки ресурсов и построек LAN

- [x] В SandboxNetwork клиентские ветки TickResources и TickWorld вызывают SendResourceChanges и SendBuildingChanges. Только успешный SendWorld обновляет resourceBaseline и baseline. При отказе следующий цикл сравнивает актуальный мир с прежним снимком.
- [x] Клиент и ReceiveDelta используют общий предел 200 добавлений, обновлений и удалений в сумме.
- [x] В PlayerInventory.Save через CheckHostAdmission подключён редакторский сценарий CheckWorldChanges. Он проверяет отсутствие транспорта, слишком большие сообщения, границу 201/200 операций с удалением, содержимое повтора и отсутствие повторной отправки без изменений.
- [x] Python проверил вызовы и условия записи снимков, баланс скобок и директив, исключение сценария из сборки игрока и расчёт числа операций. Пример JSON ресурсов в Python занял 60049 символов и 120049 байт UTF-8. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение CheckWorldChanges с JsonUtility и обмен между устройствами остаются непроверенными.

Ограничения. Локальная отправка не подтверждает применение на хосте. Изменения сверх лимитов не разбиваются на части. Новый снимок хоста может заменить локальные изменения до повтора.

Следующая задача — вернуть результат из ResourcePersistence.ApplyNetworkResources, проверить сцену и записи до изменения узлов. В ReceiveResources сохранять resourceBaseline при отказе и проверить бит 2 начального запроса до успешного повтора.

## 2026-12-14 — Проверка входящих снимков ресурсов LAN

- [x] ResourcePersistence.ApplyNetworkResources возвращает результат. До изменения узлов проверяются готовность, лимит UTF-8, сцена, список, уникальность и наличие узлов, остатки и сроки восстановления. Для файлов хоста сохранены прежние правила чтения.
- [x] SandboxNetwork сохраняет прежний resourceBaseline при отказе. Хост публикует только принятые изменения. Повтор истощения не меняет уже назначенный срок восстановления.
- [x] В CheckSessionStartup добавлен CheckResourceSync с CheckResourceSnapshots. Сценарий проверяет бит 2, отказ без частичного применения, повтор, сохранение принятого снимка и восстановление узла пустым списком.
- [x] Проверены все вызовы ApplyNetworkResources. Python проверил порядок валидации, условия записи и публикации, баланс скобок и директив, исключение сценария из кода игрока. Пример JSON в Python занял 60044 символа и 120044 байта UTF-8. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение сценария с JsonUtility и обмен LAN на устройствах не проверены.

Ограничение. При несовпадении идентификаторов узлов между островами повтор того же снимка не завершит синхронизацию. Хост по-прежнему принимает уменьшение остатка от клиента без проверки факта добычи.

Следующая задача — вернуть результат из HouseBuilder.ApplyNetworkBuildings, проверить записи до изменения построек и обновлять baseline и worldReady в ReceiveWorld только при успехе. Проверить бит 1 до успешного повтора и публикацию после ReceiveDelta.

## 2026-12-14 — Приём построек LAN и повтор начальной синхронизации

- [x] HouseBuilder.ApplyNetworkBuildings возвращает результат. До удаления объектов проверяются размер UTF-8, версия 2 сетевого снимка, список, уникальность ключей, положение, поворот, тип, уровень, прочность, износ и состояние двери с замком. Общий CreateBuilding переносит дробный износ и сохраняет чтение файлов версий 1 и 2.
- [x] SandboxNetwork меняет baseline и worldReady только после успешного применения. ReceiveDelta проверяет пересечения операций и публикует только принятый мир.
- [x] В CheckBuildingLoad добавлены проверки записей. CheckBuildingSync в CheckSessionStartup проверяет бит 1, повтор с пустым миром, сохранение готовности после отказа и число публикаций при неверной прочности и повторном удалении.
- [x] Проверены оба места вызова ApplyNetworkBuildings. Python проверил порядок вызовов, условие публикации, баланс скобок и директив, исключение CheckBuildingSync из кода игрока. Строка из 60001 буквы «я» занимает 120002 байта UTF-8. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, редакторские сценарии, пересоздание объектов и обмен на устройствах не проверены.

Ограничения. Успех применения относится к миру в памяти. Ошибка записи SaveBuildings не отменяет публикацию. Исключение при создании моделей после удаления старых объектов не откатывает мир.

Следующая задача — заменить перезапись совпадающих ключей в SandboxNetwork.Index на явный отказ. Проверить сохранность исходного мира и baseline при конфликте ключей в SendBuildingChanges и AcceptBuildingDelta.

## 2026-12-14 — Совпадающие ключи построек LAN

- [x] В SandboxNetwork заменён Index на TryIndexBuildings. При совпадении ключей после округления координат до сотых частичный словарь не возвращается. Клиент проверяет оба снимка до отправки, хост проверяет исходный мир до удаления или замены записей. Начальная отправка и PublishWorld также отклоняют конфликт. Формат сохранений не менялся.
- [x] В CheckWorldChanges добавлены конфликты текущего и исходного снимков клиента. В CheckBuildingSync через редакторский метод HouseBuilder.WithConflictingBuildings проверяются сохранность двух построек и baseline, отсутствие публикации и повтор после устранения конфликта.
- [x] Python проверил порядок вызовов в четырёх методах, баланс фигурных скобок и директив, редакторские границы новых сценариев и округление двух пар координат. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, выполнение сценариев Unity и обмен LAN на устройствах не проверены.

Ограничение. При конфликте синхронизация построек приостановлена до исправления мира. Автоматического удаления или перемещения объектов нет.

Следующая задача — проверять размер UTF-8 и число записей полного снимка до изменения baseline и worldReady хоста в PublishWorld. Согласовать с SendInitialState и добавить сценарий повтора после уменьшения мира.

## 2026-12-14 — Лимиты публикации построек хоста LAN

- [x] Начальная отправка SendInitialState и подготовка публикации SandboxNetwork.TryPrepareWorld используют проверку HouseBuilder.ReadBuildingSnapshot через IsValidBuildingSnapshot. Она проверяет размер UTF-8, версию, записи и ключи до изменения baseline и worldReady. Для приёма снимка и объединения дельты используется общий предел MaxNetworkBuildings. Формат сохранений прежний.
- [x] В CheckBuildingSync добавлен CheckWorldLimits. Сценарий проверяет первый отказ, обе границы, сохранение принятого снимка при повторном отказе и повтор после уменьшения мира.
- [x] Python проверил порядок вызовов, баланс скобок и директив и размеры контрольных JSON. Строки длиной 60018 и 60019 символов занимают 120000 и 120001 байт. Для 2000 и 2001 уникальной позиции получено 68914 и 68947 байт. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение сценария с JsonUtility и передача на устройствах не проверены.

Ограничение. Готовность хоста означает пригодность снимка для отправки. Доставка каждому клиенту не подтверждается.

Следующая задача — в SendBuildingChanges исключить продвижение baseline клиента при малой дельте, если полный текущий снимок превышает лимит байтов или записей. Добавить в CheckWorldChanges повтор после уменьшения мира.

## 2026-12-14 — Лимиты полного снимка построек клиента LAN

- [x] SandboxNetwork.SendBuildingChanges проверяет текущий снимок через TryIndexBuildings. Лимит UTF-8 проверяется до разбора JSON, число записей — до создания словаря. При отказе дельта не отправляется, baseline сохраняется. Обработка исходного мира хоста и формат сохранений не изменены.
- [x] В CheckWorldChanges подключён CheckClientWorldLimits. Проверяются два отказа, сохранность baseline и worldReady, одна отправка после уменьшения мира до обеих границ и отсутствие повторной отправки. CheckWorldLimits и новый сценарий используют общий генератор CompactBuildingSnapshot.
- [x] Python проверил порядок вызовов, баланс скобок и директив, разобрал контрольные JSON. При 2001 записи размер составил 68947 байт. При 2000 записях снимки на 120001 и 120000 байт содержали одно изменение здоровья. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Осталось выполнить CheckWorldChanges в Unity и проверить повтор на двух устройствах.

Ограничение. Успешная отправка через транспорт не гарантирует применения дельты хостом.

Следующая задача — исключить отправку пустой дельты в SendBuildingChanges при изменении порядка записей и проверить в CheckWorldChanges следующую правку одной постройки.

## 2026-12-14 — Перестановка построек LAN без сетевой отправки

- [x] В SandboxNetwork добавлен WorldDelta.Count. После проверки снимков и сравнения по ключам SendBuildingChanges запоминает эквивалентный снимок без вызова SendWorld. Следующий тик пропускает повторное индексирование. AcceptBuildingDelta отклоняет пустые списки операций до чтения мира. Сетевой формат и сохранения не менялись.
- [x] В CheckWorldChanges подключён CheckBuildingOrder для перестановки двух записей, изменения здоровья одной постройки и повторных тиков. В CheckBuildingSync добавлена проверка отсутствия публикации пустой дельты.
- [x] Python проверил порядок вызовов и условий, баланс скобок и директив, подключение сценария в UNITY_EDITOR. Отдельная модель сравнения по ключам прошла 120 перестановок и 600 одиночных правок с повтором. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не проверяет JsonUtility и транспорт. Выполнить CheckWorldChanges и CheckBuildingSync в Unity и проверить обмен на двух устройствах.

Следующая задача — в SendBuildingChanges прекращать формирование дельты при 201-й операции. В CheckWorldChanges проверить отказ при 201 удалении, сохранность baseline и повтор с 200 удалениями.

## 2026-12-14 — Раннее ограничение числа изменений построек LAN

- [x] SandboxNetwork.SendBuildingChanges проверяет общий лимит перед добавлением каждой правки или удаления. На 201-й операции клиент выходит без отправки и смены baseline. Неизменённые записи не расходуют лимит. Форматы сообщений и сохранений прежние.
- [x] В CheckWorldChanges подключён CheckBuildingChangeLimit отдельно для удалений и добавлений. После отказа на 201 операции сценарий проверяет baseline и worldReady, затем точный набор из 200 ключей, получателя и единственную отправку за два вызова.
- [x] Python проверил расположение обеих проверок перед Add, подключение сценариев и число пар директив. Отдельная модель прошла 403 комбинации добавлений и удалений при 200 и 201 операции с неизменёнными записями. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, CheckWorldChanges с JsonUtility и обмен на двух устройствах остаются непроверенными.

Ограничение. Оба снимка по-прежнему индексируются полностью. Изменения сверх лимита требуют уменьшения дельты до повторной отправки.

Следующая задача — добавить в CheckBuildingSync проверку AcceptBuildingDelta на хосте для 201 уникального удаления без публикации и повтора с 200 удалениями с одной публикацией. Проверить состояние мира после каждого вызова.

## 2026-12-14 — Лимит удалений построек на хосте LAN

- [x] SandboxNetwork.CheckBuildingSync вызывает CheckHostRemovalLimit. Для 200 фундаментов первый запрос содержит 201 уникальный ключ, включая один отсутствующий. Второй содержит 200 операций с повтором первого ключа в конце. После каждого отказа проверяются неизменность снимка и отсутствие публикаций. Для 200 уникальных удалений проверяются одна публикация, пустой мир в момент публикации и после возврата.
- [x] HouseBuilder.WithTestFoundations создаёт временные объекты без моделей, восстанавливает инвентарь и очищает сцену в finally. RemovePiece в редакторе вне Play Mode использует DestroyImmediate. В игре сохранён отложенный Destroy. Сетевой формат и сохранения не менялись.
- [x] Python проверил подключение сценария, порядок проверок в AcceptBuildingDelta, баланс фигурных скобок и число пар директив. Независимая модель прошла три запроса для каждого из 200 циклических сдвигов ключей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Запустить «Island Survival/Проверить подбор в LAN» в Unity, проверить очистку сцены и обмен на двух устройствах. Модель Python не выполняет C#, JsonUtility или транспорт.

Следующая задача — добавить в CheckBuildingSync смешанную дельту из 199 удалений и одного обновления с совпадающим ключом. Проверить отказ без изменения мира и публикации, затем обновление оставшейся постройки с одной публикацией при повторе без конфликта.

## 2026-12-14 — Конфликт удаления и обновления постройки LAN

- [x] SandboxNetwork.CheckBuildingSync вызывает CheckHostMixedChanges. При обновлении последнего из 199 удаляемых ключей сценарий требует неизменного мира и нуля публикаций. При повторе меняется цель обновления. Проверяются одна публикация, совпадение опубликованного и итогового снимков и все поля единственного оставшегося фундамента с прочностью 249 из 250.
- [x] HouseBuilder.WithTestFoundations использует CreateBuilding при подготовке и повторном создании фундамента. В редакторском сценарии временные объекты обходятся без материалов и моделей до Start. Ссылка на временного родителя сбрасывается в finally. Сетевой формат и сохранения не менялись.
- [x] Python проверил подключение сценария, число пар директив и порядок проверки ключей до применения и публикации. Независимая модель прошла конфликт и повтор для 200 циклических сдвигов ключей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Запустить «Island Survival/Проверить подбор в LAN» в Unity, проверить JsonUtility и очистку временных объектов. Отдельно проверить обмен на двух устройствах. Сценарий подменяет публикацию локальным обратным вызовом и не проверяет визуализацию.

Следующая задача — в CheckBuildingSync проверить отказ при 199 удалениях и обновлении оставшегося фундамента с недопустимой прочностью 251 для tier 1. Проверить сохранность всех 200 записей и отсутствие публикаций, затем повтор с прочностью 249.

## 2026-12-14 — Отказ хоста LAN при превышении прочности фундамента

- [x] SandboxNetwork.CheckBuildingSync запускает CheckHostMixedChanges на двух независимых наборах по 200 фундаментов. Сохранён сценарий конфликта ключей. Во втором сценарии после 199 удалений обновляется отдельный ключ с прочностью 251 при максимуме 250. Проверяются неизменность полного снимка и ноль публикаций. При повторе меняется только прочность на 249. Ожидается одна публикация с единственным фундаментом и совпадение всех полей с итоговым миром.
- [x] Python проверил подключение обоих вызовов, лимиты, порядок проверок сценария и валидацию до удаления объектов в HouseBuilder. Независимая модель прошла 400 случаев для двух причин отказа и всех вариантов оставшегося ключа. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не выполняет C#, JsonUtility или транспорт. В Unity запустить «Island Survival/Проверить подбор в LAN» и проверить очистку между сценариями. Обмен на устройствах не проверен.

Следующая независимая задача — в CheckBuildingSync проверить смешанную дельту с недопустимым decayFraction = 1 и повтором с 0.5. Проверить отсутствие публикации и изменений при отказе и сохранение дробного износа в опубликованном и итоговом снимках.

## 2026-12-14 — Дробный износ в смешанной дельте построек LAN

- [x] SandboxNetwork.CheckBuildingSync перебирает четыре сценария CheckHostMixedChanges и проверяет пустой снимок после каждого. Сохранены конфликт ключей и превышение прочности. Добавлены два отказа при 199 удалениях и износе оставшегося фундамента 1 или −0,5. До повтора ожидаются исходные 200 записей и ноль публикаций. Повтор меняет только износ на 0,5. Проверяются одна публикация, совпадение снимков, ключ, прочность 250 и дробный износ. Игровая логика и формат сохранений не менялись.
- [x] Python проверил четыре ветви, последовательность проверок отказа и повтора, диапазон и запись износа в HouseBuilder. Независимая модель прошла 400 случаев для двух значений и 200 вариантов оставшегося ключа. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не выполняет C# и JsonUtility. В Unity запустить «Island Survival/Проверить подбор в LAN» и проверить очистку сцены. Реальный обмен на устройствах не проверен.

Следующая независимая задача — проверить в CheckHostMixedChanges отказ при открытом фундаменте (open = true) и повтор с закрытым фундаментом и допустимым изменением прочности. Проверить атомарность отказа и единственную публикацию после повтора.

## 2026-12-14 — Состояния двери на фундаменте в LAN

- [x] В SandboxNetwork.CheckHostMixedChanges добавлены два сценария с 199 удалениями и изменением прочности последнего фундамента с 250 до 249. Хост должен отклонить open = true и отдельно замок с владельцем, сохранив все 200 записей без публикации. При повторе убирается только недопустимое свойство. Ожидается одна публикация закрытого фундамента без владельца замка с прочностью 249.
- [x] Для всех шести сценариев отклоняемая запись PieceState копируется через JsonUtility отдельно от эталона повтора. Проверяются итоговые поля, полный снимок и число публикаций. Игровая логика и сохранения не менялись.
- [x] Python проверил подключение сценариев, порядок проверок и условия HouseBuilder для дверей. Независимая модель прошла 400 случаев для двух свойств и 200 вариантов оставшегося ключа. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не выполняет C# и JsonUtility. В Unity запустить «Island Survival/Проверить подбор в LAN», проверить очистку между шестью сценариями и отдельно обмен на двух устройствах.

Следующая независимая задача — проверить в CheckBuildingSync применение смешанной дельты с несколькими обновлениями, где последнее недопустимо. Проверить откат всех изменений и одну публикацию после исправления последней записи.

## 2026-12-14 — Ошибка в последнем из трёх обновлений построек LAN

- [x] В SandboxNetwork.CheckHostMixedChanges добавлены два редакторских сценария на границе 200 операций. После 197 удалений и двух допустимых изменений прочности и износа третье обновление содержит прочность 251 или повтор ключа первого обновления. Проверяется сохранность исходного снимка без публикаций.
- [x] Повтор заменяет только последнюю запись. Проверяются одна публикация, совпадение с итоговым миром и все поля трёх фундаментов по ключам. Игровая логика и сохранения не менялись.
- [x] Python статически проверил восемь ветвей, порядок проверок и вызов ReadBuildingSnapshot до удаления в HouseBuilder. Независимая модель прошла 400 случаев отказа и повтора для двух ошибок и 200 циклических сдвигов ключей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. В Unity запустить «Island Survival/Проверить подбор в LAN», проверить JsonUtility и очистку между восемью сценариями. Публикация в тесте фиксируется локально. Реальный обмен на двух устройствах не проверен.

Следующая независимая задача — в CheckBuildingSync проверить смешанную дельту с удалением, изменением существующего фундамента и добавлением нового. При недопустимой прочности новой записи проверить сохранность мира, после исправления сверить удалённый, изменённый и новый ключи в единственной публикации.

## 2026-12-14 — Добавление фундамента в смешанной дельте LAN

- [x] В SandboxNetwork.CheckHostMixedChanges добавлен сценарий NewExcessHealth. Из 200 фундаментов удаляются 198, у одного прочность снижается до 249, один остаётся без изменений. Новый ключ проверяется на отсутствие в исходном мире. При прочности нового фундамента 251 ожидаются неизменный снимок и ноль публикаций. Повтор исправляет только прочность на 250. Проверяются единственная публикация, совпадение с миром и все поля трёх записей. Во всех девяти сценариях явно проверяется отсутствие удалённых ключей.
- [x] Проверены сигнатуры и порядок вызовов AcceptBuildingDelta и ApplyNetworkBuildings, параметры WithTestFoundations и предел прочности. Python проверил структуру сценария и порядок проверок. Независимая модель прошла 39 800 пар изменяемого и неизменяемого ключей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. В Unity запустить «Island Survival/Проверить подбор в LAN» и проверить очистку между девятью сценариями. Обмен на устройствах не проверен. Игровая логика и сохранения не менялись.

Следующая независимая задача — в CheckBuildingSync проверить отправку смешанной дельты через построение разницы двух снимков и обратное применение на хосте. Сверить ключи удалений, изменения и вставки, затем убедиться, что повторное сравнение с итоговым снимком даёт пустую дельту.

## 2026-12-14 — Смешанная дельта построек от клиента до хоста LAN

- [x] В SandboxNetwork.CheckBuildingSync подключены два варианта CheckMixedBuildingRoundTrip. Клиент удаляет 1 или 198 фундаментов, меняет прочность и износ одного, добавляет новый и сохраняет один без изменений. Проверяются адресат, ключи удалений и содержимое обеих записей.
- [x] В AcceptBuildingDelta передаётся исходный JSON из SendWorld. Проверяются единственная публикация, совпадение мира с ожидаемыми записями и отсутствие повторной отправки при сравнении с итоговым снимком, включая перестановку. После сценария восстанавливаются baseline и перехват отправки, проверяется очистка мира. Игровая логика и сохранения не менялись.
- [x] Сверены сигнатуры и вызовы. Python проверил подключение и порядок вызовов. Независимая модель прошла 1 218 вариантов для двух размеров мира, каждого изменяемого ключа и шести порядков итоговых записей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Запустить «Island Survival/Проверить подбор в LAN» в Unity. Перехват локальный, сетевой обмен проверить на двух устройствах.

Следующая независимая задача — проверить применение опубликованного снимка через AcceptBuildingSnapshot на клиенте с локальными расхождениями, обновление baseline и отправку только следующей локальной правки.

## 2026-12-14 — Приём публикации построек вторым клиентом LAN

- [x] Расширен редакторский сценарий SandboxNetwork.CheckMixedBuildingRoundTrip для 3 и 200 операций. Второй клиент моделируется на том же изолированном HouseBuilder с исходным baseline и локальной прочностью 248. При прочности 251 в последней записи проверяется сохранность локального мира и baseline.
- [x] После AcceptBuildingSnapshot с публикацией хоста проверяются замена мира, обновление baseline, готовность и отсутствие обратной отправки. Следующая правка ранее неизменённого фундамента должна дать ровно одно обновление без удалений и повторов. Игровая логика и сохранения не менялись.
- [x] Сверены сигнатуры, поля сериализации и порядок вызовов. Статическая проверка последовательности прошла. Независимая модель Python прошла 36 комбинаций двух размеров мира, шести порядков записей и трёх повреждаемых ключей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. В Unity запустить «Island Survival/Проверить подбор в LAN», затем проверить обмен на двух устройствах.

Следующая независимая задача — проверить восстановление отправки после отказа SendWorld для первой локальной правки после синхронизации. Сверить сохранность принятого baseline, состав повторной дельты и применение её хостом без потери остальных построек.

## 2026-12-14 — Повтор локальной правки построек после отказа отправки LAN

- [x] В SandboxNetwork.CheckMixedBuildingRoundTrip для 3 и 200 исходных операций отключён перехват при отсутствии NetworkManager. Сценарий проверяет сохранность принятого baseline, готовности клиента и локальной правки при отказе SendWorld. После восстановления перехвата ожидается одно обновление без удалений.
- [x] Перед применением повторной дельты восстановлен снимок хоста. Общая локальная функция ApplyAndCheckPublication проверяет одну публикацию, все поля трёх построек и отсутствие удалённых ключей. После приёма итогового снимка проверяется отсутствие обратной отправки. Игровая логика и сохранения не менялись.
- [x] Сверены сигнатуры и ветка отказа SendWorld. Python проверил порядок вызовов и баланс скобок. Независимая модель прошла 72 комбинации размеров мира и порядков записей клиента и хоста. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Запустить «Island Survival/Проверить подбор в LAN» в Unity и проверить восстановление связи на двух устройствах.

Следующая независимая задача — проверить накопление правок во время отказа отправки. До повтора изменить тот же фундамент ещё раз и удалить другой. Сверить последнюю прочность, единственное удаление и сохранность третьего фундамента у хоста.

## 2026-12-14 — Накопление правок построек при отказе отправки LAN

- [x] В SandboxNetwork.CheckBuildingSync сохранён одиночный повтор и добавлен вариант CheckMixedBuildingRoundTrip с двумя отказами для 3 и 200 исходных операций. CheckFailedSend проверяет локальный снимок, готовность и неизменность принятого baseline после каждой попытки.
- [x] При восстановлении отправки ожидается одно обновление с прочностью 246 и долей износа 0,75 вместо 247 и 0,25 и одно удаление по ключу. После применения на хосте сверяются обе оставшиеся постройки, включая нетронутый фундамент, затем проверяется отсутствие обратной отправки. Изменён только редакторский сценарий.
- [x] Проверены сигнатуры и последовательность вызовов. Независимая модель Python прошла 96 комбинаций размеров исходного мира, режимов повтора и порядков записей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Запустить «Island Survival/Проверить подбор в LAN» в Unity и проверить повтор на двух устройствах.

Следующая независимая задача — проверить отмену локальных правок до восстановления отправки. Вернуть удалённый фундамент и исходную прочность с износом, исключить отправку пустой дельты при другом порядке записей и проверить следующую одиночную правку.

## 2026-12-14 — Отмена несохранённых на хосте правок построек LAN

- [x] В редакторской проверке SandboxNetwork.CheckMixedBuildingRoundTrip добавлен режим BuildingRetry.Undo для 3 и 200 исходных операций. После двух отказов восстановлены удалённый фундамент, прочность и износ из принятого снимка с обратным порядком записей.
- [x] На двух последовательных вызовах проверяются отсутствие отправки, новый порядок в baseline, готовность и локальный мир. Следующая дельта должна содержать только восстановленный фундамент с прочностью 245 без удалений. Общая проверка сверяет публикацию хоста и отсутствие обратной отправки клиента.
- [x] Сверены сигнатуры, поля сериализации и ветка пустой дельты. Проверены баланс скобок и замена старого параметра. Независимая модель Python прошла 12 случаев отмены для двух размеров и шести порядков записей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. C# и JsonUtility не запускались. В Unity выполнить «Island Survival/Проверить подбор в LAN» и проверить отмену на двух устройствах.

Следующая независимая задача — проверить конфликт при восстановлении связи, когда хост изменил тот же фундамент. До локального повтора принять новый снимок хоста, проверить замену устаревших правок и состав следующей дельты относительно нового снимка.

## 2026-12-14 — Конфликт правок фундамента при восстановлении связи LAN

- [x] В редакторский сценарий SandboxNetwork.CheckMixedBuildingRoundTrip добавлен BuildingRetry.HostConflict для 3 и 200 исходных операций. Игровая логика и формат сохранений не менялись.
- [x] После двух отказов отправки снимок с прочностью 251 должен сохранить локальные правки и прежний baseline. Исправленный снимок хоста с прочностью 244 и долей износа 0,125 должен заменить спорную правку и вернуть локально удалённый фундамент.
- [x] Проверки исключают обратную отправку на двух тактах. Следующая дельта должна изменить только восстановленный фундамент до прочности 245. Перед применением дельты восстанавливается новый мир хоста и проверяется итоговая публикация.
- [x] Сверены сигнатуры и порядок проверки снимка в HouseBuilder. Статическая проверка последовательности вызовов прошла. Независимая модель Python проверила состав дельт в 72 комбинациях размеров и порядков записей. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Запустить «Island Survival/Проверить подбор в LAN» в Unity и проверить конфликт на двух устройствах.

Следующая независимая задача — добавить вариант, где хост удалил фундамент, который клиент изменил во время разрыва. После приёма снимка и следующей правки другой постройки проверить отсутствие повторного создания удалённого фундамента у обоих участников.

## 2026-12-14 — Удаление спорного фундамента хостом LAN

- [x] В SandboxNetwork.CheckBuildingSync добавлен пятый вариант CheckMixedBuildingRoundTrip, BuildingRetry.HostRemoval, для 3 и 200 исходных операций. Изменён только редакторский сценарий.
- [x] После двух отказов отправки и отклонения повреждённого снимка хост применяет удаление через AcceptBuildingDelta. Проверяется одна публикация. Перед приёмом снимка восстанавливаются локальные правки клиента.
- [x] Проверки исключают обратную отправку на двух тактах и требуют единственную правку другого фундамента до прочности 245. Удалённый ключ исключён из обеих публикаций хоста, снимки клиента сверяются с ними.
- [x] Сверены сигнатуры и статически проверена последовательность вызовов. Независимая модель Python прошла 24 комбинации размеров и порядков записей после исправления переноса состояния хоста между перестановками в самой модели. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. C# и JsonUtility не запускались. Выполнить «Island Survival/Проверить подбор в LAN» в Unity и проверить удаление на двух устройствах.

Следующая независимая задача — проверить приём пустого снимка после удаления хостом всех построек во время разрыва. Исключить повторную отправку старых правок и проверить одиночное добавление новой постройки после восстановления связи.

## 2026-12-14 — Пустой мир построек после восстановления связи LAN

- [x] В SandboxNetwork.CheckMixedBuildingRoundTrip добавлен шестой редакторский сценарий BuildingRetry.HostClear для 3 и 200 исходных операций. Игровая логика и сохранения не менялись.
- [x] После двух отказов отправки и отклонения повреждённого снимка хост удаляет все три оставшиеся постройки через AcceptBuildingDelta. Проверяется одна публикация пустого мира, замена локальных правок и отсутствие отправки на двух тактах.
- [x] Следующая дельта должна содержать только новый фундамент при X = −6 без удалений. Проверяются итоговая публикация, отсутствие всех прежних ключей и приём снимка клиентом без повторной отправки.
- [x] Сверены сигнатуры и инициализация WorldDelta. Проверен баланс скобок изменённого блока. Независимая Python-модель состава дельт прошла 24 комбинации двух размеров, шести порядков и двух вариантов удаления. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Выполнить «Island Survival/Проверить подбор в LAN» в Unity и проверить очистку мира на двух устройствах.

Следующая независимая задача — проверить отказ отправки первой новой постройки после пустого снимка. Сохранить пустой baseline до успешного повтора, проверить одну отправку с последней локальной правкой и одну публикацию хоста.

## 2026-12-14 — Повтор и отмена строительства после очистки мира LAN

- [x] В SandboxNetwork.CheckMixedBuildingRoundTrip добавлены два редакторских сценария для 3 и 200 исходных операций. CheckBuildingSync перебирает все восемь значений BuildingRetry. Игровая логика и сохранения не менялись.
- [x] RetryAfterClear проверяет пустой baseline после двух отказов отправки нового фундамента и единственную дельту с прочностью 243 и долей износа 0,375.
- [x] CancelAfterClear проверяет два такта без отправки после отмены и строительство при X = −9 без следов отменённого ключа X = −6. Оба сценария проверяют одну публикацию хоста и отсутствие обратной отправки.
- [x] Сверены SendWorld, SendBuildingChanges, Key и WithTestFoundations. Статически проверены баланс фигурных скобок блока и перебор восьми вариантов. Независимая Python-модель дельт прошла 24 комбинации размеров, порядков и способов восстановления. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и JsonUtility. Запустить «Island Survival/Проверить подбор в LAN» в Unity и проверить оба сценария на двух устройствах.

Следующая независимая задача — проверить конфликт создания после пустого снимка, когда до повтора клиент получает от хоста постройку с тем же ключом и другой прочностью. Проверить приоритет снимка хоста и состав следующей локальной дельты.

## 2026-12-14 — Конфликт создания фундамента после очистки мира LAN

- [x] В редакторской проверке SandboxNetwork.CheckMixedBuildingRoundTrip добавлены EditAfterConflict и BuildAfterConflict. CheckBuildingSync перебирает десять вариантов для 3 и 200 исходных операций. Игровая логика и формат сохранений не менялись.
- [x] После отказа отправки при X = −6 хост публикует фундамент с тем же ключом и прочностью 241. Проверка восстанавливает локальную версию до приёма снимка и требует два такта без обратной отправки.
- [x] Следующая дельта должна содержать только изменение прочности до 240 с сохранением износа 0,625 либо добавление при X = −9. Общая проверка сверяет отсутствие удалений, одну публикацию и итоговое состояние обоих участников.
- [x] Сверены Key, WorldDelta, AcceptBuildingDelta, AcceptBuildingSnapshot, SendBuildingChanges и WithTestFoundations. Статически проверены число вариантов и баланс скобок до finally. Независимая Python-модель подтвердила состав обеих дельт и результат объединения. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. C# и JsonUtility не запускались. Выполнить «Island Survival/Проверить подбор в LAN» в Unity и проверить конфликт на двух устройствах.

Следующая независимая задача — проверить удаление клиентом принятого спорного фундамента после отказа отправки удаления. Проверить сохранение снимка хоста до повтора, единственное удаление без добавлений и подтверждение пустого мира.

## 2026-12-15 — Повтор удаления спорного фундамента в LAN

- [x] В SandboxNetwork.CheckMixedBuildingRoundTrip сохранены EditAfterConflict и BuildAfterConflict и добавлен RemoveAfterConflict для 3 и 200 исходных операций. Игровая логика и сохранения не менялись.
- [x] После отказа отправки удаления проверяются пустой локальный мир и сохранение последнего снимка хоста. При повторе ожидается только удаление ключа при X = −6, одна публикация пустого мира и отсутствие повторной отправки. Перед подтверждением клиент получает старый снимок с фундаментом, чтобы обнаружить пропуск пустого снимка.
- [x] Сверены вызовы CheckBuildingSync, SendBuildingChanges, AcceptBuildingDelta, AcceptBuildingSnapshot и HouseBuilder.ApplyNetworkBuildings. Статически проверены баланс фигурных скобок блока и перебор 11 вариантов для двух размеров. Независимая Python-модель состава дельт и объединения прошла 36 комбинаций двух размеров, шести порядков и трёх действий. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C#, JsonUtility или сетевой транспорт. На устройствах проверки не проводились.

Следующая задача — запустить «Island Survival/Проверить подбор в LAN» в Unity для всех 11 вариантов и воспроизвести на двух устройствах отказ отправки удаления после конфликта с последующим подтверждением пустого мира.

## 2026-12-15 — Проверка и пересылка поз игроков LAN

- [x] В SandboxNetwork общий PoseSample сохраняет порядок полей sandbox.pose (40 байт). До изменения аватара проверяются размер, координаты, норма кватерниона и здоровье. Поворот нормализуется, здоровье ограничивается диапазоном 0–100. Для sandbox.leave требуется ровно 8 байт.
- [x] Хост использует идентификатор подключённого отправителя, сразу обновляет цель интерполяции и пересылает последнюю допустимую позу каждого отправителя за такт 0,1 с. Отключение удаляет запись, сброс соединения очищает очередь. Формат сохранений не менялся.
- [x] В проверку запуска LAN добавлен CheckPoseMessages с FastBufferWriter и FastBufferReader, повреждёнными пакетами, двумя отправителями, подменой ID и очисткой очереди. Сверена цепочка PickupTransactionChecks → DropPersistence.CheckHostWorldRecovery → CheckSessionStartup → CheckAdmission. В manifest.json указан Netcode for GameObjects 2.14.0.
- [x] git diff --check, статическая сверка баланса скобок в изменениях C# и двух мест отправки прошли. Независимая Python-модель проверила 66 случаев (корректный пакет, лишний байт, 40 усечений и 24 нечисловых или бесконечных значения). Она не исполняет C# и транспорт.
- [ ] Радиус 20 км от начала координат и допуск квадрата нормы 0,99–1,01 предварительные. Пересылка может добавить такт задержки. Частота входящих пакетов и достоверность заявленного здоровья этим блоком не контролируются.
- [ ] Unity Editor и компиляторы C# недоступны. Проверка предыдущего конфликта удаления фундамента и новые тесты остаются заблокированы на VPS.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity, затем на хосте с двумя клиентами проверить последнюю позу при серии обновлений за такт, задержку и отключение до пересылки. Отдельно воспроизвести повтор удаления фундамента после конфликта.

## 2026-12-15 — Ограничение входящих поз LAN

- [x] В SandboxNetwork хост до декодирования sandbox.pose расходует запас подключённого отправителя, включая повреждённые пакеты. Предварительные параметры — до 5 пакетов подряд с пополнением 20 в секунду при штатной отправке 10 раз в секунду. Отказ сохраняет последнюю принятую позу. RemovePeer и ResetClientSync очищают состояние. Форматы сети и сохранений прежние.
- [x] Расширен CheckPoseMessages для проверки независимости игроков, отказа, пополнения, долгого простоя, клиентского приёма от хоста и переподключения.
- [x] Сверены оба вызова AcceptPose, порядок проверки и баланс скобок за вычетом строковых литералов. Независимая Python-модель пропустила 5 из 1000 одновременных попыток, 600 из 600 штатных обновлений другого игрока и проверила пополнение, предел запаса и сброс. git diff --check прошёл.
- [ ] Лимит действует в обработчике, входящий трафик транспорта он не ограничивает. Unity Editor и компиляторы C# недоступны. C# и устройства не проверены.

Следующая задача — запустить «Island Survival/Проверить подбор в LAN» в Unity. На хосте с двумя клиентами проверить серию сверх лимита у одного, плавность второго, задержку пересылки последней принятой позы и отключение до пересылки. Сохраняется задача повтора удаления фундамента после конфликта.

## 2026-12-15 — Запоздалые позы после выхода из LAN

- [x] В SandboxNetwork клиент запоминает ID из корректного sandbox.leave от хоста. AcceptPose отклоняет позднюю позу до создания аватара, даже если выход пришёл раньше первой позы. Повтор выхода безвреден. Клиент игнорирует выход хоста и собственного ID, а после разрыва связи не принимает позы и уведомления о выходе. ResetClientSync очищает список. Форматы сообщений и сохранений прежние.
- [x] В CheckPoseMessages добавлены короткое и длинное сообщения выхода, повтор, очистка координат, поворота и здоровья, выход до первой позы, независимость остальных игроков и повторное использование ID после сброса.
- [x] Проверены места вызова AcceptLeave и AcceptPose, порядок проверки до создания аватара и баланс фигурных скобок в изменениях. Независимая Python-модель прошла 1260 перестановок поз двух игроков и хоста с выходами и повтором выхода. git diff --check прошёл.
- [ ] Список растёт с числом уникальных вышедших игроков до сброса. Решение предполагает отсутствие повторной выдачи ID в пределах одной сессии хоста. При повторной выдаче оставшиеся клиенты скроют нового игрока с этим ID. Unity Editor и компиляторы C# на VPS недоступны. Модель не исполняет C# и транспорт.

Следующая задача — запустить «Island Survival/Проверить подбор в LAN» в Unity, затем на хосте с двумя клиентами задержать позу до получения выхода, проверить отсутствие аватара и строки HUD, повторный вход с записью выданного ID и видимость игрока у второго клиента. Остаются проверки лимита поз и повтора удаления фундамента после конфликта.

## 2026-12-15 — Запросы начальной синхронизации LAN

- [x] SandboxNetwork принимает sandbox.initialSync длиной ровно один байт с маской 1–15. ClientJoined и ReceiveInitialSync используют общий лимит для каждого подключённого клиента. RemovePeer и ResetClientSync очищают сроки. Форматы сети и сохранений прежние.
- [x] В CheckAdmission подключён CheckInitialSyncRequests с перебором масок, ошибочными длинами, независимыми клиентами, границей интервала, повтором и сбросом.
- [x] Сверены вызовы CheckAdmission и SendInitialState, баланс скобок C# и git diff --check. Независимая Python-модель прошла 768 комбинаций длины и значения, отклонила 1000 запросов за первую секунду после входа и приняла 301 штатный повтор через две секунды. Проверены отдельный клиент и очистка записи.
- [ ] Интервал в одну секунду предварительный. Лимит ограничивает сборку снимков, входящий трафик сохраняется. При отказе отправки клиент ждёт штатного повтора. Unity Editor и компиляторы C# отсутствуют, модель не исполняет C# и транспорт.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity. На хосте с двумя клиентами проверить частые запросы первого сразу после входа, получение вторым недостающего снимка ресурсов через две секунды и повторное подключение первого. Открытые проверки поз и удаления фундамента остаются в плане.

## 2026-12-15 — Проверка сообщений мира LAN

- [x] В SandboxNetwork четыре обработчика снимков принимают данные только от хоста при активном подключении клиента. Четыре обработчика изменений на хосте требуют подключённого удалённого отправителя. TryReadWorldMessage сверяет число кодовых единиц UTF-16 с остатком пакета до чтения строки, затем применяет общий с SendWorld предел 120000 байт UTF-8 до разбора JSON. Форматы сети и сохранений прежние.
- [x] В CheckAdmission подключён CheckWorldMessages с неполным заголовком, подменой длины, лишним байтом, смещением начала строки и границами для ASCII и кириллицы.
- [x] Сверены формат строки FastBufferWriter и FastBufferReader в Netcode 2.14.0 и порядок проверок в восьми обработчиках. Независимая Python-модель прошла 8852 случая с разными длинами, хвостом и границами UTF-8. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C# и не проверяет доставку фрагментов. При обновлении Netcode перепроверить формат заголовка строки.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckWorldMessages в Unity. На хосте и клиенте проверить получение всех четырёх снимков, повтор после повреждения длины одного снимка и передачу изменений после переподключения. Открытые проверки запросов синхронизации, поз и удаления фундамента остаются в плане.

## 2026-12-15 — Проверка и ограничение сообщений подбора LAN

- [x] В SandboxNetwork общий разбор запроса, выдачи, возврата и подтверждения проверяет размер, владельца, номер операции и количество. Для запроса и выдачи проверяется вид предмета, для пустой выдачи требуется нулевая прочность. Клиент принимает ответы только от хоста при активном подключении. Форматы сообщений и сохранений прежние.
- [x] Хост привязывает владельца по совпадающей записи выдачи, включая оставшуюся в памяти после сбоя сохранения, либо по успешному возврату. Запрос и возврат расходуют общий лимит клиента. Для поз и подбора используется один алгоритм с отдельными счётчиками. RemovePeer и ResetClientSync очищают привязки и лимиты.
- [x] В CheckAdmission добавлен CheckPickupMessages с границами полей, длинами пакета, проверкой WritePickup, смены владельца, раздельных лимитов клиентов и сброса. Сверены сигнатуры DropPersistence, PickupTransaction и PlayerInventory, порядок вызовов четырёх обработчиков и скобки в добавленном коде. Независимая Python-модель прошла 2160 вариантов пакетов и допустила 16 из 1001 обращения за секунду с учётом начального запаса. git diff --check прошёл.
- [ ] Запас 8 сообщений и пополнение 8 в секунду предварительные. При исчерпании лимита клиент ждёт штатного повтора через три секунды. Привязка не удостоверяет личность владельца при новом подключении. Unity Editor и компиляторы C# отсутствуют. Python-модель не исполняет C# и не проверяет транспорт.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckPickupMessages в Unity. На хосте с двумя клиентами вызвать отказ записи выдачи, исчерпать лимит первого клиента, проверить подбор второго и повтор первого через три секунды, отключиться до подтверждения возврата и сверить суммы предметов после переподключения.

## 2026-12-15 — Проверка смешанных изменений станций LAN

- [x] В PlayerInventory.Save.cs общий индекс отклоняет повторные ключи и более 500 станций. Клиент проверяет оба снимка перед отправкой. Хост проверяет от 1 до 100 операций на временном индексе, отклоняет удаление отсутствующего ключа, дубли и пересечения списков. До RestoreStations проверяется предел 120000 байт UTF-8 итогового снимка. Вложенные данные отделены от действующих объектов через сериализацию.
- [x] В SandboxNetwork публикация после ApplyStationChanges зависит от результата применения. При недопустимом снимке PublishStations сохраняет предыдущий baseline. В CheckStationSync добавлены отказ отправки при дубле и CheckStationMerge для смешанных изменений, повтора и переполнения мира.
- [x] Сверены вызовы, условная компиляция и git diff --check. Независимая Python-модель прошла 36409 комбинаций ключей и 6 граничных случаев по числу операций и записей.
- [ ] Unity Editor и компиляторы C# отсутствуют. Модель не проверяет JsonUtility, создание объектов и транспорт. Проверка касается состава дельты. Права на содержимое станций и откат при отказе SaveNow остаются открытыми. Клиент после успешной отправки не получает отдельного подтверждения применения.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckStationSync в Unity. На хосте и двух клиентах проверить отсутствие публикации при конфликте последнего ключа, затем отправить исправленные 100 операций и сверить станции у всех участников.

## 2026-12-15 — Сохранение станций до публикации в LAN

- [x] PlayerInventory.Save.cs готовит объекты отдельно и повторно проверяет ключи и размер снимка после нормализации. SaveNow записывает подготовленные станции в профиль хоста. При отказе временные объекты удаляются, прежние станции и открытый контейнер остаются на месте. SandboxNetwork публикует результат только при успехе. В PlayerInventory.cs выделена общая проверка замка. Формат сохранений прежний.
- [x] В CheckStationSync подключён CheckStationSave. Проверка подменяет запись профиля, проверяет сохранность исходного объекта при отказе, успешный повтор удаления и отклонение дубля без дополнительной записи.
- [x] Сверены вызовы SaveNow, RestoreStations и ApplyStationChanges. Статический скрипт проверил порядок подготовки, записи, очистки и замены, источник станций для профиля, условие публикации и защиту редакторского кода. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарий не запускался. Файловый отказ, очистка временных моделей и доставка по LAN требуют проверки. Клиент по-прежнему не получает отдельного подтверждения записи и автоматически не повторяет отправленную дельту при отказе хоста.

Следующая задача — запустить «Island Survival/Проверить подбор в LAN» с CheckStationSave в Unity. На хосте с двумя клиентами вызвать отказ записи при замене стола печью, проверить сохранность стола и отсутствие новой публикации, повторно отправить дельту после восстановления записи и сверить печь после перезапуска хоста.

## 2026-12-15 — Сохранение партий плавки на хосте LAN

- [x] В PlayerInventory.cs выделен TickFurnaces для хоста и одиночной игры. Все переходы печей за кадр проходят через один SaveNow. При отказе восстанавливаются прежние слоты и признак оплаченной партии до следующей сетевой публикации. Таймер продолжает отсчёт, готовая партия ждёт с нулевым остатком. Повтор разрешён через секунду с повторной проверкой сырья и свободного места. Формат профиля и старая персональная плавка сохранены.
- [x] В SandboxNetwork.CheckStationSync подключён CheckFurnaceSave с подменой записи для двух печей, проверкой отката, задержки, однократного выпуска и одновременного запуска следующей партии.
- [x] Сверены TickSmelt, SaveNow, CaptureStations, StorageTouch и лимиты ItemCatalog. Статический скрипт проверил исключение клиента из TickSmelt, порядок замены, записи и отката и защиту теста UNITY_EDITOR. Независимая Python-модель сравнила прежние последовательные и новые совместные переходы при успешной записи на 4608 комбинациях без расхождений. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Модель не исполняет C#. Реальный отказ файловой записи и доставка снимков не проверены. Задержка повтора общая для печей. Отдельные операции переноса предметов клиентами и подтверждение дельт станций остаются открытыми.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckFurnaceSave в Unity. На хосте с клиентом вызвать отказ записи при завершении первой из двух партий, проверить отсутствие преждевременной выдачи, восстановить запись и сверить однократный выпуск и остаток сырья после перезапуска хоста.

## 2026-12-15 — Откат операций с контейнерами при отказе локальной записи

- [x] В PlayerInventory.Storage.cs перенос через StorageTouch восстанавливает содержимое слота и всех затронутых стопок инвентаря, включая прочность. Выбор источника сбрасывается после успешного внесения. Пустые переносы не вызывают запись. При отказе переключения печи возвращается прежний режим. Ошибки отображаются в инвентаре.
- [x] В SandboxNetwork.CheckStationSync подключён CheckStorageSave с подменой записи. Сценарий охватывает несколько стопок, недопустимые слоты печи, загрузку и переключение печи, полный инвентарь, частичную выдачу из сердца дома и повтор после отказа.
- [x] Сверены StorageTouch, Add, Limit, SaveNow и размеры хранилищ. Статический скрипт проверил защиту UNITY_EDITOR, вызовы записи и восстановление массивов, режима и выбора. Независимая Python-модель проверила баланс количества и пределы стопок дерева в 864 комбинациях. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C#. Сценарий редактора, файловый отказ и LAN на устройствах не проверены. У клиента SaveNow исключает станции из профиля. Успех локальной записи не подтверждает принятие переноса хостом. Формат сохранений и сетевой протокол прежние.

Следующая задача — реализовать для выдачи из ящика клиенту LAN запрос с идентификатором операции, проверкой доступа и остатка на хосте и сохранением результата для повторного ответа после разрыва. В Unity выполнить «Island Survival/Проверить подбор в LAN» с CheckStorageSave и проверить остатки после отказа записи, повтора и перезапуска хоста.

## 2026-12-15 — Выдача из деревянного ящика клиенту LAN

- [x] В SandboxNetwork добавлены запрос и ответ на 40 и 44 байта с общей квотой подбора и отдельной привязкой владельца к подключению. Клиент повторяет сохранённый запрос каждые три секунды после начальной синхронизации на том же адресе и в той же сцене.
- [x] В PlayerInventory.Storage.cs хост проверяет последовательность, ключ слота, вид предмета, остаток, замок и расстояние до последней известной позиции. Результат, включая отказ, сохраняется с остатком в профиле. Повтор возвращает последнюю квитанцию. При нехватке места клиент ждёт, при сбое записи изменения откатываются. В PlayerInventory.Save.cs использован журнал подбора v1 с отдельными ключами и проверкой квитанций. Старые профили без журнала поддерживаются.
- [x] Дельтой станций можно создать только пустой ящик. Изменение и удаление существующего ящика через дельту запрещены. В PlayerInventory.cs отключены локальные действия клиента с замком ящика, чтобы исключить расход ресурсов без подтверждения. Внесение доступно хосту. Удалённому владельцу запертого ящика потребуется подтверждение личности на хосте.
- [x] В CheckStationSync добавлен CheckBoxTransfer. Статический скрипт проверил регистрацию сообщений, размеры буферов, порядок списания, записи и отката, условие сохранения клиента и защиту сценария UNITY_EDITOR. Независимая Python-модель проверила сохранение количества в 37 500 комбинациях остатков, вместимости, доступа и повторов с задержкой записи или доставки. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Модель не исполняет C#. Сценарий редактора, файловые сбои и устройства не проверены. Радиус 4 м предварительный, позу сообщает клиент. При 1024 записях общего журнала хост не принимает новых владельцев ящиков. Потеря журнала хоста при откате профиля может оставить запрос без ответа.

Следующая задача — реализовать внесение в деревянный ящик LAN с сохранённым резервом клиента, однократным зачислением на хосте и возвратом непринятого остатка. В Unity выполнить «Island Survival/Проверить подбор в LAN» с CheckStorageSave и CheckBoxTransfer, проверить конкуренцию двух клиентов за последнюю стопку, потерю ответа и перезапуск обеих сторон.

## 2026-12-15 — Внесение в деревянный ящик LAN

- [x] В PlayerInventory.Storage.cs и PlayerInventory.Save.cs клиент сохраняет списание вместе с запросом. Хост проверяет замок, расстояние, вид предмета, прочность и свободное место. Слот и квитанция сохраняются вместе. Повтор возвращает прежний остаток. При нехватке места у клиента возврат ждёт свободного слота. При отказе записи изменения откатываются.
- [x] В SandboxNetwork добавлены сообщения sandbox.boxPut1 и sandbox.boxRefund1 по 44 байта, отдельная привязка владельца и повтор через три секунды. Без признака boxPut1 в снимке станций клиент не создаёт резерв. PickupTransaction и PlayerInventory.Database.cs учитывают прочность резерва при сверке профилей. Для прежней контрольной суммы исключено нулевое поле reservedWear в конце JSON-записи.
- [x] В CheckBoxTransfer добавлен CheckBoxDeposit с подменой записи, восстановлением журнала из JSON, частичным приёмом, повтором, отказом и переносом инструмента. В CheckStationSync добавлена проверка признака поддержки внесения.
- [x] Статически проверены регистрация сообщений, размер полей, проверка поддержки до резерва, порядок списания, сохранения и отката, условная компиляция проверок. Независимая Python-модель проверила баланс и вместимость в 70 400 сочетаниях для двух клиентов с повторами, отказами записи и потерей ответа. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Модель не исполняет C#. Сценарии редактора, сериализация старых профилей, реальные сбои записи и LAN на устройствах не проверены. Хост по-прежнему доверяет клиенту сведения об инвентаре и позе. При исчерпании 1024 записей на хосте, потере его журнала или смене адреса резерв может остаться без ответа. Автоматический возврат по таймеру мог бы дублировать уже внесённое.

Следующая задача — согласовать управление замком деревянного ящика с хостом, начиная с проверки личности владельца и сохранения результата операции до расхода ресурсов клиента. В Unity выполнить «Island Survival/Проверить подбор в LAN», проверить конкуренцию за последнее место, потерю ответа, полный инвентарь при возврате и перезапуск обеих сторон со старым и новым профилями.

## 2026-12-15 — Сохранение замков деревянных ящиков на хосте

- [x] В PlayerInventory.cs установка, переключение и улучшение замка ящика используют одну запись профиля со станциями. При отказе восстанавливаются замок и количества по слотам. Попытка взлома начинается после сохранения расхода отмычки. При отказе записи результата замок остаётся закрытым, попытку можно завершить повторно до истечения её срока.
- [x] В PlayerInventory.Save.cs запрещено назначать владельца при создании пустого ящика дельтой клиента. Совпадение имени клиента с владельцем больше не открывает запертый ящик локально. Формат профиля и протокол не менялись.
- [x] Расширен CheckStationMerge. В PlayerInventory.Storage.cs добавлен CheckBoxLocks в цепочке CheckBoxTransfer. Статический скрипт проверил порядок проверки режима, списания, записи и отката, защиту UNITY_EDITOR и наличие сценариев отказа для пяти действий. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарии редактора, реальные ошибки записи, перезапуск и LAN на устройствах не проверены. Удалённое управление остаётся отключённым. Значение databasePlayer по умолчанию одинаковое (local-player), а идентификаторы операций переноса не подтверждают личность владельца.

Следующая задача — реализовать проверяемую хостом привязку удалённого владельца ящика при подключении и переподключении, проверить отказ второму клиенту с тем же именем. До расхода ресурсов удалённого клиента потребуется сохраняемая квитанция хоста. В Unity запустить «Island Survival/Проверить подбор в LAN» с CheckBoxLocks и CheckStationMerge.

## 2026-12-15 — Проверка владельца ящика LAN при подключении

- [x] В SandboxNetwork.BoxIdentity.cs и SandboxNetwork.cs хост выдаёт одноразовый запрос, проверяет подпись RSA-2048/SHA-256 и закрепляет отпечаток ключа за одним подключением. При выходе привязка снимается. После переподключения нужна новая подпись. Создание ключа и подпись выполняются в фоновом потоке.
- [x] PlayerInventory.Save.cs передаёт признак boxIdentity1. Со старым хостом клиент пропускает обмен. PlayerInventory.cs и PlayerInventory.Storage.cs сверяют владельца закрытого ящика при открытии и новых переносах в обе стороны. Старые замки по имени автоматически не переназначаются. Формат сохранения инвентаря не менялся.
- [x] Добавлен CheckBoxIdentity, расширены CheckStationSync и CheckBoxTransfer. Статически проверены регистрация четырёх сообщений, порядок расходования одноразового запроса и привязки, сброс соединения и защита проверок UNITY_EDITOR. Независимая Python-проверка RSA прошла 128 случаев для правильной подписи, чужого ключа, нового запроса и повреждённой подписи. git diff --check и проверка пробелов нового файла прошли.
- [ ] Unity Editor и компиляторы C# отсутствуют. Python не исполнял код игры. Не проверены сценарии редактора, LAN, поддержка криптографического провайдера и фоновых задач на IL2CPP. Локальный файл .box-key хранится рядом с профилем без шифрования и не синхронизируется с базой. Утрата файла лишит доступа по ключу, копия позволяет подтвердить ту же личность. Подпись не аутентифицирует хост и не защищает транспорт от ретрансляции. Ранее сохранённые квитанции переносов по-прежнему повторяются по идентификатору операции.
- [ ] Назначать отпечаток новому замку из игры пока нельзя. Удалённое управление отключено до реализации сохранённой операции.

Следующая задача — добавить установку замка клиентом LAN с резервом металла, атомарным сохранением отпечатка и квитанции на хосте, повтором после потери ответа и возвратом при отказе. В Unity выполнить «Island Survival/Проверить подбор в LAN» с CheckBoxIdentity и CheckBoxTransfer, проверить двух одноимённых клиентов, копию ключа и перезапуск обеих сторон.

## 2026-12-15 — Установка замка деревянного ящика клиентом LAN

- [x] В PlayerInventory.cs и PlayerInventory.Storage.cs клиент резервирует 30 металла из нескольких слотов вместе с запросом. Хост проверяет расстояние, отсутствие замка и право строительства по подтверждённому ключу. Замок и квитанция сохраняются вместе, при сбое изменения откатываются. Отказ возвращает весь резерв. При нехватке места запрос остаётся открытым.
- [x] В SandboxNetwork.cs и PlayerInventory.Save.cs добавлены признак boxLock1, запрос sandbox.boxLock1 и ответ sandbox.boxLockResult1. Повтор через три секунды использует журнал с привязкой к ключу. Старый хост не вызывает списания. Схема профиля сохранена.
- [x] Расширен CheckStationSync. В CheckBoxTransfer через CheckBoxLocks добавлен CheckRemoteInstallation для отказов записи, двух ключей с одинаковым номером журнала, повтора после сериализации, дистанции и однократного возврата.
- [x] Статический Python-скрипт проверил пары имён сообщений, проверку поддержки до резерва и личности до обработки, три места формирования снимка, порядок сверки квитанции, записи и отката, защиту сценария редактора. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, сценарии редактора, реальные перезапуски и LAN на устройствах не проверены. Хост доверяет клиентской позе и наличию металла. Права сердца по имени не дают разрешения по ключу. При утрате ключа, смене адреса, переполнении журнала хоста или невозможности передать увеличенный снимок резерв может остаться неподтверждённым.

Следующая задача — реализовать переключение замка клиентом по подтверждённому ключу с сохранением целевого состояния и квитанции до ответа. В Unity выполнить «Island Survival/Проверить подбор в LAN», проверить гонку двух клиентов за ящик, потерю ответа, заполненный инвентарь при возврате и перезапуск клиента и хоста.

## 2026-12-15 — Запирание и отпирание ящика владельцем в LAN

- [x] PlayerInventory.cs и SandboxNetwork.cs показывают действие владельцу с подтверждённым ключом при поддержке boxToggle1. Запрос и повтор используют существующий канал установки.
- [x] В PlayerInventory.Storage.cs и PlayerInventory.Save.cs журнал замков хранит команду в Capacity (1 — отпереть, 2 — запереть, 30 — установка). Хост проверяет владельца и дистанцию, сохраняет состояние и квитанцию до ответа, при ошибке откатывает оба изменения. Отказ в переключении не меняет инвентарь.
- [x] Добавлен CheckRemoteLockState в CheckBoxTransfer, расширен CheckStationSync для хоста с поддержкой только установки. Статический Python-скрипт проверил три места формирования снимка, передачу ключа, порядок повтора, записи и отката, обработку ответа до выдачи предметов и подключение проверки редактора. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение сценариев редактора, перезапуск и LAN на устройствах не проверены. Дистанция зависит от переданной клиентом позиции. При подключении к старому хосту незавершённое переключение ждёт поддержки boxToggle1 и занимает общий журнал замка.

Следующая задача — добавить улучшение замка по ключу владельца с проверкой исходного уровня и права строительства на хосте, резервом 45 или 75 металла, квитанцией и однократным возвратом при отказе. В Unity выполнить «Island Survival/Проверить подбор в LAN», на устройствах проверить потерю ответа и перезапуск обеих сторон.

## 2026-12-15 — Улучшение замка ящика владельцем в LAN

- [x] В PlayerInventory.cs добавлено улучшение по касанию и клавише I. В PlayerInventory.Save.cs и SandboxNetwork.cs добавлен признак boxUpgrade1. Без него клиент не создаёт и не отправляет резерв улучшения.
- [x] В PlayerInventory.Storage.cs цена в Capacity существующего журнала задаёт исходный уровень (45 для первого, 75 для второго). Хост сверяет ключ владельца, дистанцию, уровень и право строительства. Сохраняет новый уровень вместе с квитанцией, сохраняя положение замка. Отказ возвращает резерв через ApplyPickup. При нехватке места запрос остаётся открытым.
- [x] Добавлен CheckRemoteUpgrade в CheckBoxLocks для двух уровней, чужого ключа, ошибок записи, устаревшего уровня, повтора после сериализации и однократного возврата. В CheckStationSync добавлен хост с поддержкой только установки и переключения.
- [x] Статическая проверка Python прошла для трёх мест формирования снимка, вызовов UI и сети, проверки поддержки при повторе, валидации журнала, порядка проверки квитанции, изменения и отката на хосте и подключения сценария редактора. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет переданной позе и наличию металла у клиента. Незавершённое улучшение блокирует журнал замка при подключении к старому хосту.

Следующая задача — согласовать выдачу из печи клиенту LAN с проверкой доступа, дистанции и выходного слота на хосте, сохранением квитанции и защитой от повторной выдачи. В Unity выполнить «Island Survival/Проверить подбор в LAN» и проверить улучшение на чужом фундаменте, полный инвентарь, потерю ответа и перезапуск обеих сторон.

## 2026-12-15 — Переносы между печью и клиентом LAN

- [x] В PlayerInventory.Storage.cs и SandboxNetwork.cs реализованы получение металла и угля, резерв руды и дерева и возврат остатка. Хост сверяет подтверждённый ключ, право строительства, дистанцию до 4 м, направление и содержимое слота. Изменение и квитанция сохраняются вместе с откатом при ошибке. Для каждого направления используется отдельный журнал с привязкой к ключу. Повтор через три секунды использует ту же квитанцию.
- [x] В PlayerInventory.Save.cs добавлены признак furnaceTransfer1 и проверка журналов без смены версии профиля. Дельта клиента может разместить пустую печь без оплаченной партии. Замена и удаление печи запрещены. Поскольку прежняя загрузка зависела от замены станции, внесение реализовано вместе с выдачей. Режим загрузки меняет хост.
- [x] В CheckBoxTransfer через CheckBoxLocks подключён CheckFurnaceTransfer. Добавлены сценарии отказа записи обеих сторон, сериализации квитанции, повторов, проверки ключа, слотов, дистанции, частичного возврата и подмены станции. Расширен CheckStationSync.
- [x] Статические проверки Python подтвердили регистрацию четырёх сообщений, очистку привязок соединений, префиксы журналов, три места формирования снимка, вызовы повторов и теста, порядок проверки доступа, записи и отката. Первоначальный поиск дистанции находил ветку ящика, повторная проверка от цикла печей прошла. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет позе и резерву клиента. Для доступа к печи принято право строительства по ключу, разрешение сердца по имени его не даёт. При утрате ключа или подключении к старому хосту резерв может остаться неподтверждённым. Старым клиентам с локальными переносами требуется обновление.

Следующая задача — согласовать выдачу из сердца дома с проверкой доступа по подтверждённому ключу и защитой содержимого от замены дельтой. В Unity выполнить «Island Survival/Проверить подбор в LAN», на двух устройствах проверить одновременную выдачу из печи, полный инвентарь, потерю ответа и перезапуск обеих сторон.

## 2026-12-15 — Переносы между сердцем дома и клиентом LAN

- [x] В PlayerInventory.cs и PlayerInventory.Storage.cs клиент открывает сердце по подтверждённому ключу. Хост проверяет владельца или список разрешений, замок, дистанцию до 4 м, слот и предмет. Выдача и внесение используют общий с ящиками механизм сохранения, отката и возврата остатка с отдельными квитанциями сердца. Локальные операции клиента с замком сердца отключены, чтобы не списывать металл за отклонённое изменение.
- [x] В SandboxNetwork.cs и PlayerInventory.Save.cs добавлены четыре сообщения, повторы, признак claimTransfer1 и проверка журналов версии 1. Дельта не может заменить или удалить сердце. Для нового сердца хост сверяет владельца с ключом соединения, создаёт пустой контейнер и сбрасывает присланные разрешения, замок и запасы.
- [x] Добавлен CheckClaimTransfer в CheckBoxLocks и расширен CheckStationSync. Статический скрипт Python подтвердил регистрацию сообщений, очистку привязок соединения, оба пути повтора, префиксы журналов, три места формирования снимка, передачу ключа в слияние, подключение проверки и порядок проверки квитанции, доступа, записи и отката. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет переданной позиции и резерву клиента. Старые разрешения по имени не преобразуются в ключи. Для завершения резерва нужны прежний ключ и поддерживающий протокол хост. Размещение по дельте пока не гарантирует возврата предмета при отказе. Старые клиенты с локальными переносами требуют обновления.

Следующая задача — подтверждать размещение сердца на хосте с проверкой фундамента и отсутствия второго сердца в связанном доме, резервом предмета и однократным возвратом при отказе. В Unity выполнить «Island Survival/Проверить подбор в LAN», на устройствах проверить одновременную выдачу, полный инвентарь, потерю ответа и перезапуск обеих сторон.

## 2026-12-15 — Подтверждение установки сердца дома в LAN

- [x] В PlayerInventory.cs и PlayerInventory.Storage.cs клиент резервирует одно сердце в журнале переносов. Хост проверяет ключ соединения, расстояние до 5 м, фундамент, право строительства, наличие сердца на связанных фундаментах и занятость места. Сердце и квитанция сохраняются вместе. При сбое записи изменения откатываются. При отказе клиент получает предмет один раз. Если места нет, запрос остаётся открытым.
- [x] В SandboxNetwork.cs и PlayerInventory.Save.cs добавлены запрос, ответ, повтор с исходными координатами и поворотом, признак claimPlace1 и проверка журналов версии 1. Установка через дельту запрещена. Добавлен CheckClaimPlacement, обновлены CheckClaimTransfer и CheckStationSync.
- [x] Статическая проверка Python прошла для регистрации сообщений, очистки привязок, трёх мест формирования снимка, префиксов журналов, запрета дельты, порядка проверки квитанции, записи и отката. На 10 000 наборах Python проверено сохранение битов четырёх чисел через две 64-битные части идентификатора. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, физика, сценарии редактора и LAN на устройствах не проверены. Хост доверяет переданной позе и наличию предмета у клиента. Для завершения резерва нужны прежний ключ и совместимый хост. Старые клиенты могут списать предмет при отклонении дельты, их нужно обновить до установки сердца.

Следующая задача — согласовать установку замка сердца с хостом по ключу владельца, резервировать металл и возвращать его однократно при отказе. В Unity выполнить «Island Survival/Проверить подбор в LAN», на устройствах проверить одновременную установку сердца в одном доме, потерю ответа, полный инвентарь и перезапуск обеих сторон.

## 2026-12-15 — Установка замка сердца дома в LAN

- [x] PlayerInventory.cs и PlayerInventory.Storage.cs ограничивают установку владельцем сердца. Клиент резервирует 30 металла. Хост сверяет подтверждённый ключ, расстояние до 4 м, право строительства и отсутствие замка. Замок и квитанция сохраняются вместе с откатом при сбое. Отказ возвращает металл один раз, при нехватке места резерв остаётся открытым. Локальная установка также использует откат расхода.
- [x] SandboxNetwork.cs и PlayerInventory.Save.cs добавляют признак claimLock1, отдельные сообщения, привязку журнала к соединению, повторы и проверку квитанций версии 1. CheckClaimPlacement теперь вызывает CheckRemoteInstallation для сердца, включая отказ авторизованному гостю и проверку повторов после сериализации. Расширен CheckStationSync.
- [x] Статическая проверка Python прошла для регистрации и отправки шести сообщений, очистки привязок, трёх мест формирования снимка, префиксов журналов, подключения сценария и порядка проверки квитанции, прав, записи и отката. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет позиции и наличию металла у клиента. Для завершения резерва нужны прежний ключ и совместимый хост. Клиент пока не может переключать установленный замок сердца.

Следующая задача — добавить запирание и отпирание сердца по ключу владельца с сохранением заданного состояния и квитанции без повторного переключения. В Unity выполнить «Island Survival/Проверить подбор в LAN», на двух устройствах проверить отказ гостю, потерю ответа, полный инвентарь и перезапуск обеих сторон.

## 2026-12-15 — Запирание и отпирание сердца дома в LAN

- [x] В PlayerInventory.cs и PlayerInventory.Storage.cs владелец сердца и замка отправляет заданное состояние без расхода металла. Хост сверяет ключ и расстояние до 4 м, сохраняет состояние с квитанцией и откатывает оба изменения при ошибке. Повтор возвращает прежний результат даже после последующего изменения замка.
- [x] В PlayerInventory.Save.cs и SandboxNetwork.cs добавлен признак claimToggle1. Используются существующие сообщения и журнал установки замка сердца версии 1. Старому хосту отправляется только установка. Команды улучшения пока запрещены.
- [x] CheckClaimPlacement вызывает CheckRemoteLockState для сердца. Сценарий охватывает отказ гостю и по дистанции, ошибки записи, повтор после сериализации, оба состояния и сохранение уровня и количества металла. В CheckStationSync добавлена проверка хоста с поддержкой только установки замка сердца.
- [x] Статическая проверка Python прошла для трёх мест формирования снимка, проверки совместимости, маршрута команды, подключения сценария и порядка обработки квитанции, прав, записи и отката. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет переданной позиции. Для повтора нужен прежний ключ и хост с поддержкой claimToggle1.

Следующая задача — согласовать улучшение замка сердца на хосте с проверкой владельца и уровня, резервом металла и однократным возвратом при отказе. В Unity выполнить «Island Survival/Проверить подбор в LAN», на двух устройствах проверить отказ гостю, потерю ответа и повтор после перезапуска.

## 2026-12-15 — Улучшение замка сердца дома в LAN

- [x] PlayerInventory.cs и PlayerInventory.Storage.cs используют существующий журнал замка. Владелец сердца и замка резервирует 45 или 75 металла. Хост сверяет ключ, дистанцию до 4 м, право строительства и исходный уровень. Улучшение сохраняет состояние запирания. При ошибке записи хост откатывает изменение и квитанцию. При отказе клиент возвращает резерв один раз, при нехватке места оставляет запрос открытым. Локальное улучшение сердца также получило откат расхода.
- [x] SandboxNetwork.cs и PlayerInventory.Save.cs передают claimUpgrade1, ограничивают создание и повтор улучшения совместимыми хостами и принимают квитанции улучшений в журнале версии 1.
- [x] Расширены CheckStationSync и CheckRemoteUpgrade. Добавлены сценарии старого хоста, разных владельцев, переходов до третьего уровня, неверного уровня, отказа записи, повтора после сериализации и однократного возврата.
- [x] Статическая проверка Python прошла для трёх мест формирования снимка, маршрута запроса, ограничения повторов, валидации журнала, порядка проверки прав, записи и отката, подключения сценариев ящика и сердца. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора и LAN на устройствах не проверены. Хост доверяет переданной позиции и наличию металла у клиента. Для завершения резерва нужны прежний ключ и хост с claimUpgrade1.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckRemoteUpgrade и CheckStationSync в Unity. На двух устройствах проверить потерю ответа после улучшения, перезапуск обеих сторон и возврат при заполненном инвентаре. Пока Unity недоступна, проверить согласованность сохранения мира при разрыве соединения во время операции с замком.

## 2026-12-15 — Сохранение станций при смене роли LAN

- [x] В PlayerInventory.Save.cs устранена потеря станций при записи общего профиля гостем. Раньше клиент записывал пустой список при сохранённых квитанциях хоста. Теперь он переносит загруженные станции своего острова отдельно от объектов удалённого мира. Поле stationScene отделяет сцену станций от позиции игрока. Для прежних данных версии 1 используется scene.
- [x] В PlayerInventory.Storage.cs сценарий CheckRemoteUpgrade вызывает CheckLockRoleRecovery для ящика и сердца. После улучшения до второго уровня сценарий моделирует потерю ответа, две загрузки и записи гостя в другой сцене, проверяет владельца, уровень и запирание в JSON, затем повторяет запрос по восстановленному журналу.
- [x] Статическая проверка Python прошла для совместимости поля сцены, разделения ролей, порядка записи до формирования обеих версий JSON и подключения обоих сценариев. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарий не создаёт станции заново из моделей. Компиляция, запуск в редакторе и работа на устройствах не проверены. Уже затёртые снимки исправление не восстанавливает.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity и проверить на двух устройствах возврат в роль хоста после автосохранения в гостях с повтором улучшения. Пока Unity недоступна, проверить выбор локального и удалённого профиля при конфликте ревизий после смены роли и сохранность станций вместе с квитанциями.

## 2026-12-15 — Конфликт ревизий станций после смены роли LAN

- [x] PlayerInventory.Save.cs и PlayerInventory.Database.cs сохраняют в профиле версии 1 поле syncedStations. Отпечаток учитывает сцену острова и сериализованные записи станций. Источником подтверждения служит отправленный или принятый снимок. Изменения во время PUT остаются локальными.
- [x] При равной ревизии основной файл и .bak сверяют сервер с подтверждённым состоянием. Более новая ревизия другого устройства не заменяет отличающиеся несинхронизированные станции. Для старого файла без отпечатка при расхождении выбран конфликт. При повторе собственной попытки основной файл и обработчик HTTP 409 требуют совпадения станций. Проверки квитанций сохранены.
- [x] В PlayerInventory.Storage.cs сценарий CheckStationProfileRecovery подключён к CheckLockRoleRecovery для ящика и сердца. Он охватывает прежний формат, смену сцены, разные уровни замка при совпадающем журнале, пустой остров, резервную копию и повтор записи.
- [x] Статическая проверка Python прошла для передачи поля, источников подтверждения, ветвей выбора, сверки 409 и подключения сценариев. Отдельная модель правил на Python прошла 36 комбинаций базового, локального и серверного состояний. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, сценарии редактора, реальные HTTP и LAN на устройствах не проверены. Отпечаток зависит от порядка записей и сериализации Unity. При различии снимков одной попытки после потери ответа возможна остановка синхронизации, автоматического слияния нет.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» с CheckStationProfileRecovery в Unity и проверить конфликт на двух устройствах. Пока Unity недоступна, проверить сохранность локального снимка при возврате из гостей в роль хоста в сцене, отличной от stationScene, до первого автосохранения.

## 2026-12-15 — Возврат хоста в другую сцену

- [x] В PlayerInventory.Save.cs исправлен путь, на котором загрузка пропускала станции другой сцены, а первый SaveNow заменял их пустым снимком. При непустом снимке и чужой или неизвестной сцене восстановление останавливается до изменения мира. Сохраняется совместимость с полем scene версии 1. Гости и пустые острова могут менять сцену.
- [x] В PlayerInventory.Save.cs и PlayerInventory.Database.cs несовпадение сцены останавливает запуск хоста, запись и синхронизацию профиля без перехода на более старую копию. PlayerInventory.cs выводит причину и название исходной сцены, если оно известно. Ограничение также действует при одиночной загрузке через общий Restore.
- [x] В PlayerInventory.Storage.cs добавлен CheckStationSceneRecovery для ящика и сердца. Сценарий проверяет приоритет stationScene над позицией, прежний формат, отсутствие сцены, пустой снимок и неизменность станций и данных профиля при отказе.
- [x] Статическая проверка Python прошла для порядка загрузки и записи, запрета перехода на резервную копию, двух ветвей загрузки базы и вызовов сценария. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, выполнение сценария, фактические записи файлов, HTTP и LAN на устройствах не проверены. Профиль хранит один остров. Для непустого снимка без обоих полей сцены автоматического восстановления нет.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity, проверить неизменность основного файла и .bak после пяти секунд и выхода в чужой сцене, затем повтор квитанции в исходной сцене. Пока Unity недоступна, проверить согласованность запуска DropPersistence с отказом асинхронного восстановления профиля хоста.

## 2026-12-15 — Загрузка предметов после допуска профиля LAN

- [x] DropPersistence теперь ждёт завершения начальной загрузки профиля хоста до чтения мира, создания предметов и первой записи. SaveLocal и TakeLocal проверяют HostProfileReady. В PlayerInventory.Save.cs этот признак учитывает и RecoveryBlocked.
- [x] SandboxNetwork ждёт завершения ожидания в DropPersistence независимо от порядка возобновления корутин. При отклонении профиля сообщает об ошибке профиля и станций.
- [x] В CheckHostWorldRecovery подключён CheckDropStartup с временным путём и отдельным неактивным профилем. Сценарии охватывают ошибку загрузки, конфликт при доступном локальном сохранении и успешный запуск с пустым миром.
- [x] Статическая проверка Python подтвердила порядок допуска, загрузки и записи, наличие проверок и вызовов сценариев. Отдельная модель прошла 24 сочетания задержки, результата загрузки и порядка корутин. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарии редактора, реальные HTTP, запись на диск при паузе и выходе и работа LAN на устройствах не проверены. Изменения не затрагивают восстановление незавершённого подбора в InitializeSave до запроса профиля.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity и сравнить основной файл предметов, .bak и .hash после задержанного отказа профиля, паузы и выхода. Пока Unity недоступна, проверить запуск и запись HouseBuilder и ResourcePersistence при таком же отказе профиля хоста.

## 2026-12-15 — Допуск построек и ресурсов хоста LAN

- [x] HouseBuilder и ResourcePersistence используют общий HostWorldStartup из SandboxNetwork.cs. Чтение файлов хоста и восстановление ждут профиль. При конфликте после загрузки блокируются запись, включая паузу и выход, и периодическое возрождение ресурсов. Транспорт ждёт обе корутины и загрузчик предметов.
- [x] В PlayerInventory.Save.cs подключён CheckWorldStartup через CheckDropStartup. Сценарий использует временные пути, проверяет отказ, конфликт, успешное создание файлов и последующий конфликт при паузе и выходе. В ResourcePersistence добавлена проверка с очищенным кешем записи.
- [x] Статические проверки Python прошли для порядка вызовов, условий записи, ожидания транспорта и подключения сценария. Отдельная модель прошла 48 сочетаний порядка трёх загрузчиков и транспорта при допуске и отказе. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, сценарий редактора, реальные операции файловой системы Unity, HTTP и LAN на устройствах не проверены. Генерация и регистрация исходных узлов ресурсов по-прежнему выполняются до загрузки профиля.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity и сравнить основные файлы, .bak и .tmp построек и ресурсов после задержанного отказа, паузы и выхода. Пока Unity недоступна, проверить локальную добычу и расход материалов на строительство до готовности мира хоста и при конфликте профиля.

## 2026-12-15 — Локальная добыча и строительство при загрузке острова LAN

- [x] PlayerInventory.cs проверяет готовность сохранения, профиля хоста и сеанса через LocalWorldReady перед тремя операциями расхода материалов. После допуска строительство в LAN остаётся бесплатным. В одиночной игре расход требует готового сохранения.
- [x] ResourceGatherer проверяет допуск в начале и конце замаха, сбрасывает цель при потере допуска. HouseBuilder закрывает режим строительства, блокирует размещение, действия молотка и переключение дверей. Касания вне доступного интерфейса строительства передаются дальше в MobileControls.
- [x] В PlayerInventory.Save.cs расширен CheckWorldStartup. CheckBlockedActions и CheckBlockedImpact проверяют отказ при ожидании, ошибке загрузки, отсутствии транспорта после загрузки и конфликте. Статическая проверка Python прошла для порядка проверок перед расходом, износом и добычей, единственной точки вызова Harvest и подключения сценария. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарий не запускался. Он использует неактивный профиль без транспорта и не проверяет успешный вход в сессию. Компиляция, физика удара и LAN на устройствах не проверены. Авторитетная обработка добычи гостей остаётся открытой.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity. На работающем хосте проверить успешную добычу и бесплатную постройку, затем конфликт во время замаха и при открытом предпросмотре. Пока Unity недоступна, проверить автоматический расход запасов сердца дома и износ построек до готовности мира и после конфликта профиля.

## 2026-12-15 — Автоматическая плавка и содержание домов при запуске LAN

- [x] В PlayerInventory.cs TickSmelt проверяет LocalWorldReady и роль до изменения таймеров старой партии и печей. Гость по-прежнему получает состояние от хоста. При возобновлении учитывается только время текущего кадра.
- [x] TickUpkeep уже исключал LAN. Сохранил это правило, добавил ожидание готовности построек в одиночной игре и защиту TickClaimDecay в HouseBuilder.cs от прямого вызова без допуска или в LAN.
- [x] В PlayerInventory.Save.cs сценарий CheckWorldStartup вызывает CheckStationTimers. Проверяются таймеры, сырьё, выпуск, число попыток записи и пропуск тика содержания при ожидании, отказе, конфликте, отсутствии транспорта и в роли гостя. Контрольный запуск в одиночном режиме использует подмену записи печей.
- [x] Статическая проверка Python прошла для порядка проверок до изменения таймеров, расхода и износа, числа упоминаний TickSmelt и подключения сценариев. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция и сценарии редактора не выполнялись. Реальная сессия LAN, восстановление транспорта и состояние связанного дома на устройствах не проверены.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity и проверить на работающем хосте потерю транспорта и конфликт перед выпуском партии. Пока Unity недоступна, проверить ручное переключение печей и перенос сырья и продукции на хосте до допуска мира и после конфликта профиля.

## 2026-12-15 — Ручное управление печью и локальные переносы

- [x] В PlayerInventory.Storage.cs переключение печи и общий перенос для печи, ящика и сердца дома проверяют LocalWorldReady до изменения слотов и записи. Гость не может напрямую изменить контейнер. Сетевые запросы гостя и формат сохранения сохранены без изменений.
- [x] В PlayerInventory.Save.cs подключён CheckManualStorage через CheckStationTimers в CheckWorldStartup. Сценарий проверяет режим печи, оба входа и выхода, выбор слота и число записей при ожидании, ошибке, конфликте, отсутствии транспорта, в гостевом и одиночном режимах. При блокировке проверяется также внесение в ящик и сердце. CheckStorageSave временно задаёт готовый одиночный режим и восстанавливает исходное состояние в finally.
- [x] Статическая проверка Python прошла для расположения обеих проверок допуска, ветки запроса гостя и подключения сценариев. git diff --check прошёл.
- [ ] Unity Editor и компиляторов C# нет. Компиляция, выполнение сценариев и проверка на устройствах не проводились. Положительный сценарий использует одиночный режим с подменой записи.

Следующая задача — запустить CheckWorldStartup и CheckStorageSave в Unity, проверить открытую печь на хосте при потере и восстановлении транспорта и при конфликте профиля. Пока Unity недоступна, проверить локальную установку, переключение и улучшение замков ящика и сердца дома до готовности мира LAN и после конфликта.

## 2026-12-15 — Локальные замки ящика и сердца дома при запуске LAN

- [x] PlayerInventory.cs проверяет LocalWorldReady и HostProfileReady до расхода и изменения замка. Переключение и взлом сердца теперь используют ChangeBoxLock с откатом при отказе записи. Для переключения требуются права владельца сердца и замка. Потеря готовности прерывает активную попытку взлома, в том числе у двери. Уже сохранённый расход отмычки при прерывании остаётся в силе.
- [x] В PlayerInventory.Storage.cs добавлен CheckLocalLocks для двух контейнеров и пяти действий. Проверяются расход металла и отмычки, состояние замка, отказ записи и число вызовов сохранения. В PlayerInventory.Save.cs сценарий подключён через CheckStationTimers к CheckWorldStartup. Локальная часть CheckBoxLocks теперь использует одиночный режим, поскольку в этом сценарии нет действующего транспорта хоста.
- [x] Статическая проверка Python прошла для порядка проверок и записи, маршрутизации действий сердца и подключения пяти действий к сценарию. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Компиляция, сценарии редактора и LAN на устройствах не проверены. Положительная проверка использует одиночный режим и подмену записи.

Следующая задача — запустить CheckWorldStartup и CheckStationSync в Unity, проверить потерю транспорта и конфликт профиля на хосте во время работы с замками и сверить сохранение после перезапуска. Пока Unity недоступна, проверить локальную установку, переключение и улучшение дверных замков при отсутствии допуска мира и согласованность расхода металла с сохранением построек.

## 2026-12-15 — Дверные замки и совместная запись построек с инвентарём

- [x] Продолжены изменения в PlayerInventory.cs, PlayerInventory.Storage.cs и HouseBuilder.cs. Установка, переключение, улучшение, начало и завершение взлома двери проходят через ChangeLocalLock. При отсутствии допуска или отказе до публикации журнала сохраняются прежние слоты и замок. Дверь должна присутствовать в списке построек. Гость не может локально менять дверной замок.
- [x] В PlayerInventory.Save.cs добавлен SaveWorldChange с квитанцией хоста и откатом квитанции при отказе. Существующий формат .pickup сохранён. Перед публикацией и восстановлением проверяется назначение файла. После публикации повторная запись доводит до конца обновление построек, профиля и их .bak. Файл .hash используется только для подбора. Восстановление предшествует загрузке профиля и в одиночной игре, и в LAN. HouseBuilder ждёт завершения журнала перед обычной записью построек.
- [x] CheckLocalLocks расширен на дверь и отказ записи для каждого из пяти действий. CheckLocalHostRecovery вызывает CheckDoorJournal для незарегистрированной и установленной двери и CheckSnapshotRecovery для сбоев перед каждой записью и очисткой журнала. В PlayerInventory.Database.cs путь тестового профиля приведён к имени LAN.
- [x] Статическая проверка Python прошла для баланса скобок и директив в пяти файлах C#, порядка допуска, отката, публикации и восстановления, отсутствия старых вызовов и подключения сценариев. git diff --check прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Компиляция, сценарии редактора, прерывание записи на устройстве и обмен с сервером не проверены. Журнал объединяет локальные файлы. В одиночной игре удалённые записи профиля и построек остаются отдельными HTTP-запросами. Сетевой запрос гостя на изменение дверного замка не реализован.

Следующая задача — выполнить «Island Survival/Проверить подбор в LAN» в Unity, затем на хосте прервать запись после публикации .pickup, проверить повторный вход со сменой роли и сверить обе копии профиля и построек. Пока Unity недоступна, проверить сохранность дверного замка при обработке дельты построек гостя на хосте.

## 2026-12-15 — Сохранение состояния дверного замка при гостевой дельте

- [x] В `SandboxNetwork.AcceptBuildingDelta` перед заменой совпадающей двери применено слияние, сохраняющее `lockData` и `open` из текущей записи хоста. Сохраняются также удалённое состояние замка и запрет гостю восстановить снятый замок; прочность/износ из гостевого обновления остаются применимыми.
- [x] В `CheckBuildingSync` добавлена проверка слияния: актуальный замок владельца хоста и открытая дверь переживают устаревшие поля гостя; отсутствие замка на хосте не отменяется; поля прочности обновляются, поведение для фундамента не меняется.
- [x] Проверены реальные типы полей `PieceState`, `LockData`, ключ двери (`kind == 3`) и путь `AcceptBuildingDelta` → `ApplyNetworkBuildings` → публикация. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Сценарий редактора и LAN на двух устройствах не запускались; сохранение файлов и поведение в сцене не подтверждены.

Следующая задача — запустить `CheckBuildingSync` в Unity и проверить на двух устройствах смену замка и открытие двери хостом перед доставкой запоздалой гостевой дельты. После этого продолжить проверки журнала двери и повторного входа при смене роли.

## 2026-12-15 — Генерация ресурсов после допуска профиля хоста

- [x] В `ResourcePersistence.Start` хост сначала ожидает `HostWorldStartup`. Генерация еды и регистрация `ResourceNode` выполняются только после допуска профиля, перед восстановлением сохранения ресурсов. Одиночный режим и гостевой режим сохраняют прежний порядок загрузки.
- [x] Инициализация узлов сначала собирает и проверяет идентификаторы, затем добавляет их в состояние persistence. В `CheckWorldStartup` добавлены проверки, что узлы не инициализированы во время ожидания и отказа профиля и инициализируются после допуска.
- [x] Статическая проверка порядка запуска и assertions сценария прошла (5 проверок). `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. `CheckWorldStartup`, генерация на сцене, компиляция и LAN на устройствах не проверены. Изменённое поведение при отказе профиля хоста — генерация узлов ресурсов не выполняется; проверка редакторского сценария должна подтвердить это на сцене с Terrain.

Следующая задача — запустить `CheckWorldStartup` в Unity и проверить отсутствие созданных узлов и файлов ресурсов при ожидании, ошибке загрузки и конфликте профиля; при успешном допуске сверить генерацию, восстановление сохранения и повторный вход хоста.
## 2026-12-15 — JSON round-trip состояния двери после гостевой дельты

- [x] `CheckHostDoorStateMerge` в `SandboxNetwork.cs` расширен повторной сериализацией/десериализацией `WorldState` тем же `JsonUtility`, который использует LAN. Проверяются вид двери, прочность, открытое состояние и авторитетные владелец, уровень и состояние замка. Сценарий вызывается из `CheckBuildingSync`.
- [x] Статическая структурная проверка Python прошла: скобки и директивы условной компиляции сбалансированы, проверка подключена к сценарию. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. `CheckBuildingSync`, сериализация Unity и LAN на двух устройствах не запускались. JSON round-trip проверяется только при запуске редакторского сценария.

Следующая задача — выполнить `CheckBuildingSync` и `CheckWorldChanges` в Unity и на двух устройствах проверить открытие/смену замка хостом перед доставкой гостевой дельты, затем прервать запись двери и проверить повторный вход со сменой роли и обе копии профиля и построек.
## 2026-12-15 — Атомарное употребление еды, воды и бинтов

- [x] `PlayerInventory.ConsumeSelected` теперь требует `LocalWorldReady` для расходуемых предметов. Ягоды, вода и бинты сначала применяют временное изменение виталов и уменьшают стек, затем записывают профиль; при отказе записи количество предмета и виталы откатываются. Другие расходуемые предметы используют существующие связанные операции.
- [x] В `PlayerInventory.Save.cs` и редакторской проверке допуска LAN добавлены сценарии отказа допуска, отказа сохранения с откатом и успешного расхода ягод с сохранением изменения голода и жажды.
- [x] Статическая проверка порядка допуска, временного расхода, записи и отката выполнена по исходникам; `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# отсутствуют. Сценарий редактора и компиляция не запускались; потребление на устройствах и сохранение профиля после перезапуска не проверены. Употребление в LAN по-прежнему недоступно гостю, поскольку авторитетная операция виталов на хосте не реализована.

Следующая задача — добавить авторитетный сетевой запрос гостя на употребление ягод, питьевой воды и бинта с серверной проверкой стеков и синхронизацией виталов; затем проверить повтор сообщения и потерю ответа в Unity на двух устройствах.

## 2026-12-15 — Блокировка авторитетного употребления расходников гостем

- [x] Сверены протокол `SandboxNetwork` (pose, pickup, контейнеры), локальные сетевые аватары и путь `PlayerInventory.ConsumeSelected` → `SaveNow` → профиль гостя. Хост хранит и сохраняет собственный профиль; для гостя серверного инвентаря/витального профиля и устойчивого журнала результата нет. Один сетевой аватар не связан с `PlayerInventory`.
- [x] Следующий блок из ROADMAP — авторитетное употребление ягод, воды и бинта гостем — помечен заблокированным с требованием устойчивого серверного профиля участника и восстановления квитанций. Не добавлялся частичный протокол, который мог бы расходовать предмет без согласованного сохранения гостевого профиля.
- [x] Проверены актуальные исходники и история Git; рабочая ветка `feature/unity-migration`, исходное дерево было чистым. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны; редакторские сценарии и LAN на двух устройствах не запускались. Runtime-блок не реализован из-за отсутствующей серверной модели профилей участников, а не только из-за отсутствия Unity.

Следующая задача — спроектировать и реализовать долговечный авторитетный профиль каждого LAN-участника на хосте (виталы, инвентарь и идемпотентные квитанции с восстановлением после повторного входа); затем подключить к нему употребление ягод, воды и бинта и проверить повторы/потерю ответа в Unity на двух устройствах.

## 2026-12-15 — Воспроизводимая генерация сцены по seed

- [x] Следующий LAN-блок гостевого употребления остаётся заблокированным: текущий протокол хоста не получает подтверждённый стабильный `player_id`, а локальная гостевая сессия не даёт хосту права создавать профиль от имени участника. Для независимого завершения выбран незакрытый блок основы из ROADMAP — воспроизводимая генерация игровых сцен.
- [x] `WorldSetupEditor` теперь открывает окно ввода неотрицательного seed. Вывод каждого seed изолирован в `Assets/_Game/Generated/Seed_<seed>`; повторная генерация того же seed сначала предлагает пересоздать именно эту выделенную папку, вместо выпуска сцены и ассетов с новыми уникальными именами. Значение seed передаётся также генерации растительности и камней.
- [x] Проверена цепочка seed → `System.Random` → смещения рельефа → `IslandEnvironment.Generate`; пути основных ассетов и сцены фиксированы внутри папки seed, а повторный запуск защищён диалогом отмены. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Генератор не запускался; воспроизводимость Terrain, `Mathf.PerlinNoise`, импортированных моделей и созданных Unity asset/meta-файлов не подтверждена редактором. Воспроизводимость подразумевает ту же версию Unity и те же исходные модели.

Следующая задача — в Unity дважды сгенерировать острова с одинаковым seed и сравнить состав сцены и ссылки на ассеты, затем проверить различие для другого seed. После этого продолжить проектирование устойчивого серверного профиля LAN-участника с подтверждённой идентичностью и восстановлением квитанций.
## 2026-12-15 — Документация проекта Unity

- [x] Выбран ближайший незавершённый независимый пункт ROADMAP: актуальная документация основного Unity-проекта. Добавлен `IslandSurvival/README.md` на русском языке: версия Unity и пакеты, текущая сцена сборки, настройка запуска, генерация и область перезаписи seed-папки, роли LAN, этапы допуска хоста и реальные ограничения авторитетности гостевого профиля.
- [x] Сверены утверждения с `ProjectVersion.txt`, `Packages/manifest.json`, `EditorBuildSettings.asset`, `WorldSetupEditor.cs`, `SandboxNetwork.cs`, `MainMenu.cs` и меню проверки `PickupTransactionChecks.cs`. Подтверждено, что только `SampleScene.unity` включена в Build Settings, а завершённая стартовая игровая сцена в проекте не настроена.
- [x] `git diff --check` прошёл. Изменения C# не вносились; Unity Editor не запускался.
- [ ] Unity Editor недоступен. Документация не подтверждает компиляцию, сборку, генерацию сцены или работу LAN на устройствах. Генератор не является заменой полной настройки игровой сцены.

Ограничения. Документация описывает текущее состояние исходников; после изменения меню, сетевого допуска, генератора или состава сборочных сцен её нужно сверять повторно. Устойчивая серверная идентичность и профиль гостя остаются незавершёнными задачами.

Следующая задача — реализовать долговечную привязку LAN-участника к проверенной идентичности и сохраняемый на хосте профиль его виталов, инвентаря и идемпотентных квитанций с восстановлением после повторного входа. Затем подключить авторитетное употребление ягод, питьевой воды и бинта. До реализации серверного профиля не считать расходники гостя авторитетными.


## 2026-12-15 — Статическая проверка Unity meta-файлов скриптов

- [x] В рамках технического аудита обнаружены 26 исходников C# без sidecar-файлов `.meta`. Добавлены стандартные записи `MonoImporter` со стабильными GUID для Editor- и runtime-скриптов. Существующие `.meta` не менялись.
- [x] Сверены зависимости Unity-пакетов: используемые namespace Input System, Netcode/UTP и UGUI соответствуют записям в `Packages/manifest.json`. Проверены все 35 C#-скриптов в `_Game` и найденные GUID в имеющихся `.meta`.
- [x] После исправления у каждого C#-скрипта в `Assets` есть sidecar; формат GUID корректен и дубликатов GUID не найдено. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны; импорт, компиляция и ссылки в редакторе не проверены. Ещё 9 ресурсов не имеют `.meta`: шесть GLB моделей станций и три shader. Их importer-настройки нельзя достоверно восстановить без Unity/glTFast; проверка LOD и импортных настроек остаётся незавершённой.

Следующая задача — открыть проект в Unity и подтвердить импорт скриптов, сгенерировать `.meta` для шести GLB моделей станций и трёх shader, затем проверить LOD-ссылки исследовательского стола и кузницы.

## 2026-12-15 — Валидация локальных сохранений ресурсов

- [x] При аудите сохранений найден отдельный путь локальной загрузки ресурсов, который обходил `ReadResources`: повторные ID и отрицательные значения могли пройти незамеченными, в отличие от LAN-снимков. Локальная загрузка теперь использует общий валидатор до восстановления состояния.
- [x] `CheckResourceLoad` дополнен проверками локального отказа для дубликатов, отрицательного остатка и отрицательного времени возрождения, а также совместимости старых локальных записей с неизвестным ID узла (узел исчез из новой версии острова).
- [x] Сверены сигнатуры `ReadResources`, `RestoreResources`, `ResourceNode.Configure` и подключение `CheckResourceLoad` в сценарии `CheckBuildingSync`. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Редакторский сценарий, компиляция и загрузка сохранения после перезапуска не выполнялись; проверка ограничена исходным кодом и статическим diff.

Ограничения. Аудит закрывает только локальный формат сохранения ресурсов; остальные профили, контейнеры, миграции и сохранения мира требуют отдельных проверок. Unity-сценарий нужно выполнить для подтверждения поведения `JsonUtility`.

Следующая задача — в Unity выполнить `CheckBuildingSync` и проверить сценарий `CheckResourceLoad`; затем продолжить аудит локальных сохранений профиля и согласованности резервных копий.


## 2026-12-15 — Проверка повторной установки компонентов игрока

- [x] В `ResourceGatherer.Awake` обнаружена безусловная установка `HouseBuilder`, которая создавала второй компонент, если он уже был на объекте игрока. Добавлена проверка наличия перед установкой.
- [x] В редакторский сценарий `Island Survival/Проверить подбор в LAN` добавлена регрессионная проверка: заранее установленный `HouseBuilder` остаётся единственным после установки `ResourceGatherer`.
- [x] Статическая проверка подтвердила guard перед `AddComponent<HouseBuilder>`, вызов сценария перед остальными проверками и наличие assertions по числу компонентов. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. Регрессионный сценарий, компиляция и поведение жизненного цикла Unity не запускались.

Ограничения. Проверка выполняется редакторским сценарием и требует Unity. Остальные автоматически устанавливаемые компоненты проверены лишь по исходному коду.

Следующая задача — выполнить Unity-проверку `CheckWorldStartup` и регрессионную проверку установки `HouseBuilder`; на хосте проверить допуск LAN до генерации ресурсов и убедиться, что объект игрока содержит ровно один `HouseBuilder`.

## 2026-12-15 — Валидация состояния в профиле игрока

- [x] Выбран независимый пункт технического аудита сохранений: поля мира и выживания, присутствующие в профиле v1, проверяются до восстановления станций, позиции игрока, мешка, виталов и инвентаря. Отклоняются нечисловые/бесконечные координаты, некорректное направление, отрицательный таймер мешка и виталы вне допустимых диапазонов. Профили v1, где эти необязательные поля отсутствуют, остаются совместимыми.
- [x] В `PlayerInventory.Save.cs` добавлен редакторский `CheckProfileWorldValidation`: корректный полный профиль и старый профиль без необязательного состояния принимаются; повреждённые позиция, направление, мешок, голод, здоровье и кровотечение отклоняются. Сценарий подключён к меню «Island Survival/Проверить подбор в LAN».
- [x] Статическая проверка Python прошла по шести структурным условиям (порядок валидации, позиция, мешок, диапазоны виталов, подключение сценария и обратная совместимость). `git diff --check` прошёл.
- [ ] Unity Editor, `dotnet`, `csc` и `mcs` недоступны; редакторский сценарий и компиляция не запускались. `JsonUtility`, выбор между основным профилем и `.bak` и загрузка после перезапуска не проверены в Unity.

Ограничения. Новая проверка применяется к `SaveData` до мутаций, поэтому некорректный основной файл может перейти к прежней резервной копии по уже существующей логике восстановления. Правила метаданных профиля, миграции, очереди крафта и сохранения контейнеров требуют отдельного аудита.

Следующая задача — запустить `CheckProfileWorldValidation` через меню LAN в Unity и проверить загрузку полного профиля и legacy v1 после перезапуска; затем проверить согласованность выбора основного файла и `.bak` при одинаковых/разных ревизиях профиля.

## 2026-12-15 — Синхронизация цикла суток LAN

- [x] Выбран независимый блок выживания: клиент LAN получает время от хоста, но прежняя реализация применяла часы только при получении пакета, а затем локальный ход времени накапливал расхождение. Клиент теперь хранит последнее целевое время и ограниченно корректирует часы каждый кадр, сохраняя плавность смены освещения.
- [x] `SandboxNetwork.ReceiveClock` проверяет точный размер сообщения, авторитетного отправителя и конечный диапазон игрового времени до применения. Добавлены редакторские проверки границ диапазона и ограниченной коррекции вперёд/назад, включая невалидные входы; сценарий подключён к меню «Island Survival/Проверить подбор в LAN».
- [x] Выполнен статический разбор сигнатур и вызовов передачи `sandbox.clock`; независимым Python-расчётом сверены ожидаемые шаги коррекции 0,15 игрового часа за 0,1 секунды при максимальном темпе 1,5. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны; редакторский сценарий, компиляция и LAN на двух устройствах не запускались. Не подтверждены точность кадровой синхронизации, визуальный переход атмосферы и поведение при потере пакетов в Unity.

Ограничения. Хост передаёт часы раз в две секунды без устойчивого календарного времени; после перезапуска мир начинает время с начального значения. Клиент плавно догоняет полученную цель, но синхронизация часов не является серверным календарём для сохранений или событий.

Следующая задача — выполнить редакторское меню проверки и проверить сутки LAN на двух устройствах при паузе, потере/восстановлении связи и длительном подключении; затем продолжить аудит профиля игрока и согласованности основного файла с `.bak`.
## 2026-12-15 — Сверка ревизий локального профиля и резервной копии

- [x] Выбран независимый незавершённый блок аудита сохранений: `ReadProfile` раньше возвращал первый валидный файл и мог выбрать устаревший основной профиль вместо более новой `.bak`. Теперь обе копии валидируются отдельно, выбирается валидная копия с большей `profileRevision`, а разные состояния на одной ненулевой ревизии блокируют восстановление. При двух legacy v1 с ревизией 0 сохраняется основной файл как приоритетный.
- [x] Добавлен редакторский сценарий `CheckLocalBackupRevision` для новой резервной копии, новой основной копии, конфликта на равной ревизии и чтения legacy v1. Сценарий подключён к существующему `CheckProfileRecovery`.
- [x] Проверены все вызовы `ReadProfile` и связь с `LoadProfile`, `ChooseBackup` и обработкой `.pickup`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны; редакторский сценарий, `JsonUtility`, реальные файловые замены и загрузка после перезапуска не проверялись. Для подтверждения нужно запустить меню «Island Survival/Проверить подбор в LAN» в Unity.

Ограничения. Равные ревизии сравниваются по сериализованному содержимому `SaveData`; если файлы различаются только порядком сериализуемых данных, профиль будет безопасно заблокирован до ручной проверки. Локальные одиночные профили без ревизий используют прежний приоритет основного файла.

Следующая задача — выполнить `CheckProfileRecovery` в Unity и проверить восстановление локального профиля после отказа между заменой основного файла и `.bak`; затем продолжить аудит контейнеров и согласованности сохранений.


## 2026-12-15 — Валидация сохранённых слотов контейнеров

- [x] Выбран независимый блок технического аудита сохранений: восстановление станций проверяло размеры массивов и часть диапазонов, но допускало неверную прочность нетулевых предметов и неправильный тип пустых слотов печи. Восстановление теперь использует общий валидатор слотов деревянного ящика, сердца дома и печи до установки объектов.
- [x] Проверяются валидность `ResourceKind`, пределы количества, допустимая прочность инструментов, отсутствие прочности у ресурсов и соответствие заполненных слотов печи их назначению. Пустые слоты печи нормализуются к ожидаемому ресурсу, чтобы сохранить старые профили с enum-значением по умолчанию. Сохранена совместимость с прежними слотами инструментов с нулевым количеством и допустимой прочностью. Добавлен редакторский `CheckStoredSlotValidation` и его вызов в меню LAN-проверок.
- [x] Сверены сигнатуры `StorageData`, `FurnaceKinds`, `ItemCatalog.Get`, `Limit`, `IsTool` и вызов общего валидатора в `RestoreStations`. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны; редакторский сценарий, компиляция и восстановление реальных профилей не запускались.

Ограничения. Проверка охватывает слоты сериализованных ящиков, сердец и печей при восстановлении станций. Визуальный импорт, `JsonUtility` и повторный запуск после миграции требуют Unity.

Следующая задача — запустить `CheckStoredSlotValidation`, `CheckProfileRecovery` и `CheckStorageSave` в Unity, затем проверить восстановление валидного legacy-профиля с остаточной прочностью пустого слота инструмента и отказ повреждённого профиля без изменения сцены.

## 2026-12-15 — Проверка полного цикла дверного замка

- [x] Выбран связанный незавершённый подпункт аудита замков: `CheckDoorJournal` ранее проверял только установку. Сценарий расширен на отказ переключения, успешное переключение, отказ улучшения, оба уровня улучшения, предел уровня и сверку списания металла с квитанцией.
- [x] Тестовая дверь остаётся зарегистрированной в `HouseBuilder` на протяжении всех операций. Проверяется финальный валидный снимок мира с замком третьего уровня, открытым состоянием и совпадением основной и резервной копий построек; обе копии профиля сверяются с итоговым инвентарём. Метод проверки двери принимает callback на весь цикл.
- [x] Сверены сигнатуры `SaveLocalLock`, `ChangeLocalLock`, `SaveWorldChange`, `TryCaptureDoor`, `CheckDoorSave` и формат `PieceState`. `git diff --check` прошёл.
- [ ] Unity Editor и компиляторы C# недоступны. `CheckLocalHostRecovery` не запускался; сериализация `JsonUtility`, реальные отказы файловой записи и восстановление после перезапуска не проверены.

Ограничения. Проверка описана редакторским сценарием и требует Unity. Гостевой сетевой запрос изменения замка двери по-прежнему не реализован.

Следующая задача — выполнить `CheckLocalHostRecovery` в Unity и проверить установку/переключение/улучшение дверного замка после перезапуска при потере ответа; затем продолжить сверку состояния дверей в LAN с запоздалыми дельтами.

## 2026-12-15 — Защита дверей от запоздалого удаления в LAN

- [x] Выбран связанный подпункт синхронизации замков: обновления гостя уже сохраняли замок и состояние открытой двери хоста, но удаление той же двери проходило без проверки и могло стереть состояние замка.
- [x] `SandboxNetwork.AcceptBuildingDelta` теперь отклоняет гостевые удаления существующих дверей. Добавлена отдельная проверка `CanRemoveBuilding`; редакторский `CheckHostDoorStateMerge` проверяет запрет удаления двери, допуск удаления обычной постройки и сохранность слияния/JSON-сериализации состояния замка.
- [x] Обновлён подпункт roadmap. Сигнатуры `AcceptBuildingDelta`, `TryIndexBuildings`, формат `PieceState` и подключение `CheckHostDoorStateMerge` сверены по исходникам. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны; редакторская проверка, компиляция и LAN на двух устройствах не запускались.

Ограничения. Клиент LAN пока не может разрушать двери через дельту построек; это намеренное ограничение до авторизованной хостом операции разрушения. Проверка не подтверждает поведение Unity-сериализации и сетевого транспорта.

Следующая задача — реализовать авторитетное разрушение дверей хостом с проверкой прав и атомарным сохранением состояния построек, затем добавить сценарии повтора после отказа записи. В Unity выполнить `CheckBuildingSync` и проверить на двух устройствах смену замка и открытие двери хостом перед запоздалой гостевой дельтой.

## 2026-12-15 — Авторитетное разрушение дверей в LAN

- [x] Добавлен отдельный протокол разрушения двери гостем. Запрос содержит монотонный номер и ключ двери; клиент повторяет его до получения авторитетного снимка. Хост принимает запросы только от подключённого участника с подтверждённой идентичностью, ограничивает частоту, сверяет позицию участника (радиус 4 м), право строительства по территории и существование целевой двери.
- [x] Хост сперва меняет сцену и сохраняет полный снимок мира, затем подтверждает операцию и публикует новый мир. При отказе записи сцена восстанавливается из прежнего снимка без повторного сохранения на этапе отката. Повтор того же номера запроса возвращает текущий снимок без повторного разрушения. Удаление и повторное добавление двери через обычную гостевую дельту остаются запрещены после демонтажа; новое размещение двери хостом снимает tombstone этого ключа.
- [x] Второе нажатие демонтажа двери молотом у гостя теперь отправляет сетевой запрос; хостовой и одиночный путь демонтажа остаётся прежним. Добавлена проверка прав строительства для указанной сервером личности.
- [x] Проверены связи `RequestDoorDemolition`, обработчиков `sandbox.doorDestroy1`/`sandbox.doorDestroyResult1`, `TryDemolishDoor`, `CanBuildAt`, ключа построек и журнала подтверждённых участников. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. `CheckBuildingSync`, отказ файловой записи и повтор запроса, реальная сериализация NGO и LAN на двух устройствах не запускались.

Ограничения. Идентификатор участника для проверки территориальных прав берётся из существующей проверки Box Identity; новая операция не создаёт собственную долговременную квитанцию после переподключения. Повторное выполнение после reconnect безопасно: уже отсутствующая дверь не удаляется повторно, хост возвращает текущий мир. Участник может разрушать двери в незанятой территории или территории, доступной его подтверждённой личности; отдельное право владельца двери вне границ claim в сохранениях пока не моделируется.

Следующая задача — выполнить `CheckBuildingSync` и добавить Unity-сценарии успешного запроса, отказа записи с откатом и повторной доставки; на двух устройствах проверить открытие/смену замка хостом, запоздалую гостевую дельту и авторизованный демонтаж.

## 2026-12-15 — Сценарий восстановления сетевого демонтажа двери

- [x] Выбран незавершённый подпункт авторитетного демонтажа дверей. В `HouseBuilder` добавлен редакторский инъектор отказа сохранения и сценарий, вызывающий тот же `TryDemolishDoor`, что использует сетевой обработчик.
- [x] `CheckBuildingSync` теперь проверяет исходный валидный снимок, отказ записи с возвратом двери и точным прежним JSON, успешное сохранение пустого мира и идемпотентный повтор уже удалённой двери. Мир восстанавливается после проверки.
- [x] Сверены сигнатуры `TryDemolishDoor`, `ApplyNetworkBuildings`, `CanBuildAt` и `CheckBuildingSync`; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Сценарий не запускался; файловая система Unity, NGO, проверка идентичности/claim и LAN на двух устройствах не проверены.

Ограничения. Отказ записи в редакторском сценарии моделируется до файловой операции отдельным флагом; реальные ошибки файловой системы требуют Unity. Сценарий проверяет повтор операции через production-метод, но не доставку NGO-сообщений.

Следующая задача — выполнить `CheckBuildingSync` и `CheckLocalHostRecovery` в Unity, затем на двух устройствах проверить переключение замка и открытие двери хостом перед запоздалой гостевой дельтой, отказ записи при авторизованном демонтаже и повтор запроса после потери подтверждения.
# 2026-12-15 — Проверка ближнего удара LAN и сохранение подтверждённого здоровья

- [x] Выбран связанный подпункт авторитетного урона. Ранее клиент мог прислать только ID цели и вид оружия; хост не проверял направление атаки. Гостевой урон и урон рейда применялись локально, но при обычном перезапуске могли теряться до периодического сохранения профиля.
- [x] Запрос ближнего удара теперь содержит позицию и направление прицела. Хост проверяет подключённого отправителя, точную длину пакета, конечные координаты, нормализованное направление, отклонение от последней позиции участника, угол, радиус и препятствия. Ограничение частоты и серверные значения урона сохранены.
- [x] После серверного урона ближним боем или рейдом хост отправляет размер урона и снимок виталов цели. Клиент принимает точный формат только от хоста, сверяет конечный диапазон и согласованность здоровья с уже применённым уроном, не перезаписывает голод/жажду/выносливость и сохраняет локальный профиль. Повторный/запоздалый snapshot не восстанавливает здоровье.
- [x] Добавлен `CheckMeleeValidation` для допустимых значений урона, нечислового вектора и порога направления; подключён к меню «Island Survival/Проверить подбор в LAN».
- [x] Сверены фактические enum `ResourceKind`, обработчики сообщений и сигнатуры `SaveForExit`. `git diff --check` прошёл. Статические проверки подтвердили точный размер запроса, фильтр координат, проверку направления, отправку/регистрацию health snapshot и связь редакторского сценария. Проверка баланса скобок после удаления комментариев и строк прошла.
- [ ] Unity Editor, `dotnet`, `csc` и `mcs` отсутствуют. Компиляция и редакторский сценарий не запускались; NGO serialization/доставка, LAN на двух устройствах и восстановление после перезапуска не проверены.

Ограничения. Профиль гостя LAN остаётся локальным; в проекте нет серверного профиля участника и устойчивого журнала боевых квитанций. Урон от падения и обычное выживание на клиенте также локальны. Этот блок не даёт авторитетного серверного учёта смерти и владения предметами.

Следующая задача — реализовать серверный профиль участника LAN с устойчивыми квитанциями боевых операций и смерти, затем проверить повтор/потерю подтверждения и восстановление на двух устройствах. После этого выполнить Unity-сценарии ближнего боя и рейдового урона.

## 2026-12-15 — Валидация сенсорного ввода

- [x] Выбран независимый блок аудита мобильного управления. `MobileControls` передавал нулевую дельту при сбросе, но это не очищало уже накопленный взгляд в `PlayerController`; он мог примениться после паузы. Также дельта камеры масштабировалась без проверки конечности и допустимого диапазона.
- [x] Сохранено парное владение глобальной поддержкой Enhanced Touch: каждый активный потребитель вызывает `Enable` и соответствующий `Disable`. Добавлен явный сброс накопленного взгляда в `PlayerController`. Вынесены проверка и масштабирование дельты взгляда: отклоняются нулевая/некорректная высота экрана, NaN, Infinity и чрезмерный выброс; валидный ввод сохраняет прежний масштаб. При сбросе очищается накопленный ввод взгляда.
- [x] Добавлен `CheckMobileInputValidation` для допустимого, нечислового, бесконечного, чрезмерного и нулевого ввода; сценарий подключён к меню «Island Survival/Проверить подбор в LAN». Проверены реальные имена методов `PlayerController` и точка вызова сброса взгляда. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Редакторский сценарий, компиляция и тестирование касаний на устройствах не запускались.

Ограничения. Проверены граничные значения чистой функции и парность вызовов поддержки ввода по статическому анализу. Раскладка кнопок, safe area, аппаратные жесты, одновременные касания и поведение жизненного цикла Enhanced Touch требуют проверки в Unity и на iOS/Android.

Следующая задача — выполнить «Проверить подбор в LAN» в Unity и проверить мобильные касания на iOS/Android; затем продолжить аудит `PlayerInventory` — перенос стека между контейнерами, атомарность сохранений и отсутствие дублирования предметов.


## 2026-12-15 — Атомарный перенос предметов между слотами

- [x] Выбран связанный блок аудита инвентаря. `SelectSlot` и `SplitSelected` меняли локальный профиль только в памяти; после перезапуска последнее перемещение или разделение могло пропасть, хотя предметы в текущей сессии выглядели перенесёнными.
- [x] Перенос/объединение между слотами теперь сохраняется через `SaveNow`; на отказе исходные виды, количества и прочность восстанавливаются. Разделение стека также сохраняется, а отказ возвращает исходный стек и не оставляет частичную стопку. Сообщения интерфейса остаются русскими.
- [x] В `CheckStorageSave` добавлены сценарии отказа и успешного повтора для перемещения и разделения. Проверены реальные вызовы `SelectSlot`, `SplitSelected`, `SaveNow` и общий путь контейнерного переноса. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и запуск `CheckStorageSave` не выполнялись; перезапуск, сериализация профиля и переносы на устройствах не проверены.

Ограничения. Транзакционная защита применяется к переносам между слотами и разделению. Выбор слота, который не меняет предметы, сохранение не вызывает. Износ инструмента и изменения от других игровых операций требуют отдельной проверки.

Следующая задача — выполнить `CheckStorageSave` и проверить в Unity перезапуск после перемещения/объединения и разделения стека, затем продолжить аудит `PlayerInventory` — сохранение износа инструмента и очереди крафта при отказах записи.

## 2026-12-15 — Атомарное сохранение крафта и износа инструментов

- [x] Выбран связанный блок аудита `PlayerInventory`. Постановка крафта списывала материалы и добавляла очередь без немедленного сохранения; завершение и отмена тоже меняли очередь/инвентарь без транзакции. `WearTool` уменьшал прочность после действия без записи профиля.
- [x] Постановка задания теперь сохраняет расход ресурсов вместе с очередью и таймером; при отказе возвращаются материалы и прежняя очередь. Завершение сохраняет предмет, удаление задания, прочность/слоты и следующий таймер одной записью; отказ восстанавливает состояние для повтора. Отмена сохраняет возврат ресурсов и удаление задания одной записью, откатывая обе стороны при ошибке. Блокировка результата из-за полного инвентаря также сохраняется.
- [x] Износ инструмента сохраняется сразу после успешного действия. Поскольку мировой эффект уже произошёл до вызова `WearTool`, при отказе дисковой записи изменённое состояние инструмента остаётся в памяти и повторяется периодическим/выходным сохранением; инструмент не восстанавливается и не позволяет бесплатно повторить успешное действие. Непрерывное уменьшение таймера не пишет файл каждый кадр и остаётся в обычном периодическом/выходном сохранении профиля.
- [x] Добавлен `CheckCraftAndWearSave` в меню «Island Survival/Проверить подбор в LAN»: проверяются отказ и повтор постановки, выдача завершённого предмета, отмена с возвратом материалов и сохранение износа инструмента при успехе/отказе записи. Исправлены русские сообщения интерфейса для неудачной постановки/отмены; убрано прежнее лишнее сохранение после серии крафтов, поскольку каждая операция теперь фиксируется отдельно.
- [x] Сверены фактические вызовы `Craft`, `CancelCraft`, `TickCraft`, `WearTool` из UI, `HouseBuilder` и `ResourceGatherer`, а также поля очереди/остатка таймера в `SaveData`. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и запуск редакторского сценария не выполнялись; сериализация `JsonUtility`, реальные отказы файловой системы и восстановление после перезапуска не проверены.

Ограничения. Постановка, выдача и отмена крафта используют транзакционный откат. Износ сохраняется сразу, но при файловой ошибке остаётся в памяти, так как добыча/урон/строительное действие уже произошло в вызывающем коде и его откат здесь невозможен; до следующего успешного периодического сохранения остаётся риск потери последнего изменения при аварийном завершении процесса. Прогресс таймера сохраняется существующим периодическим механизмом, чтобы не выполнять дисковую запись каждый кадр. Мобильное устройство и отдельный LAN-контур не запускались.

Следующая задача — выполнить `CheckCraftAndWearSave` и `CheckStorageSave` в Unity; проверить после перезапуска постановку нескольких заданий, отмену при частично заполненных ресурсных стопках и поломку инструмента при отказе записи. Затем продолжить аудит остальных игровых путей изменения прочности и очереди.

## 2026-12-15 — Атомарный расход строительных материалов

- [x] Выбран связанный блок аудита изменения инвентаря вне крафта. `SpendWood` списывал древесину без сохранения, а `SpendBuildingMaterial` и `SpendConcreteMaterials` не проверяли результат сохранения. Установка станции создавала мировой объект и списывала предмет до `SaveNow`, не откатываясь при ошибке.
- [x] Все три операции расхода теперь сохраняют единое изменение инвентаря и восстанавливают точные слоты/прочность при отказе. Это покрывает размещение, улучшение и починку построек: их вызывающий код сначала получает подтверждение расхода и только затем меняет объект.
- [x] Установка станции сохраняет списание предмета; при отказе удаляет созданный объект, регистрационные записи станции и возвращает предмет. Добавлен `CheckBuildingInventorySave` с проверками отказа/повтора для дерева, парных бетонных материалов и одиночного строительного ресурса; сценарий подключён к меню «Island Survival/Проверить подбор в LAN».
- [x] Сверены вызовы методов расхода в `HouseBuilder`, порядок списания перед изменением построек, типы станций и регистрационные коллекции. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и редакторский сценарий не запускались; реальные ошибки файловой системы, постановка станций и строительство в Unity не проверены.

Ограничения. В сетевом режиме существующая ветка по-прежнему делегирует общий расход хосту/сетевому протоколу; этот блок не меняет LAN-квитанции ресурсов. Износ молота вызывается после успешного изменения построек и остаётся в памяти при отказе сохранения согласно предыдущему блоку.

Следующая задача — выполнить `CheckBuildingInventorySave`, `CheckCraftAndWearSave` и `CheckStorageSave` в Unity; проверить на перезапуске отказ/повтор расхода строительных ресурсов и установку станции. Затем продолжить аудит оставшихся путей расхода/выдачи предметов и отложить изменение формата инвентаря до проектирования обратимой миграции.

## 2026-12-15 — Сохранение выброса предметов и потери при смерти

- [x] Выбран следующий независимый блок аудита `PlayerInventory`: обычный прямой расход рейдовых предметов/спального мешка не откатывал предмет при ошибке `SaveNow`; `DropSelected` создавал стопку до сохранения очищенного слота; `DropOnDeath` очищал весь инвентарь и очередь крафта без атомарной записи.
- [x] Расход указанного предмета теперь восстанавливает количество и сообщает об ошибке при отказе записи. Выбранный предмет удаляется из профиля до создания мировой стопки; при ошибке сохранения точный слот восстанавливается. Смерть сначала собирает стопки и формирует профиль с очищенными слотами, сброшенной очередью и стартовым топором, сохраняет его одной операцией и только после успеха создаёт стопки. Отказ записи восстанавливает слоты, прочность и очередь.
- [x] Добавлен `CheckDropInventoryCommit` для отказа записи и успешного повтора выброса, подключён к меню «Island Survival/Проверить подбор в LAN». Сверены сигнатуры `SaveNow`, `DropPersistence.TrackCreation`, `DroppedItem.Spawn`, `DropSelected` и вызов смерти из `SurvivalVitals.Respawn`. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и редакторский сценарий не запускались; профиль после перезапуска, файловые ошибки, создание стопок и LAN-доставка не проверены.

Ограничения. Локальная смерть теперь пишет профиль до создания стопок. Для удалённой авторизованной сессии обновление сервера остаётся существующим отдельным механизмом. При отказе записи смерть откладывается целиком: `SurvivalVitals.Respawn` продолжает повторять попытку на следующем кадре, пока профиль не сохранится. Создание Unity-объектов после фиксации профиля не имеет возвращаемой ошибки; аварийное завершение между записью и спавном стопок требует отдельного устойчивого журнала выдач.

Следующая задача — выполнить `CheckDropInventoryCommit`, `CheckCraftAndWearSave`, `CheckBuildingInventorySave` и `CheckStorageSave` в Unity; проверить смерть и выброс после перезапуска, включая отказ профиля и отдельный LAN-контур. Затем продолжить аудит остальных путей инвентаря, не меняя формат сохранения до проектирования обратимой миграции.

## 2026-12-15 — Проверка инвариантов прочности слотов

- [x] Выбран независимый блок аудита профиля после уже реализованных операций переноса, крафта, строительства и выброса. `ValidateInventory` проверял верхнюю и нижнюю границу износа только у занятых инструментов, поэтому допускал ненулевую прочность в пустом слоте и у обычного ресурса.
- [x] Валидация теперь требует нулевую прочность у пустого слота и у занятых предметов без износа; у инструмента требует прочность в каталожных пределах. Проверка выполняется до применения содержимого профиля.
- [x] В `CheckProfileWorldValidation` добавлены успешный JSON round-trip старого формата v1 с необязательными полями мира, валидный слот инструмента, а также отказы для пустого слота с износом, ресурса с износом и инструмента без прочности. Существующий формат сохранения не менялся. Проверены реальные установки/сброс прочности в операциях инвентаря и проверка слотов в хранилищах. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и запуск `CheckProfileWorldValidation` не выполнялись; реальные профили пользователей не мигрировали и не проверялись.

Ограничения. Старые профили v1 с ожидаемой структурой проходят сценарий round-trip. Если в существующем файле уже есть ненулевая прочность у ресурса или пустого слота, профиль теперь будет отклонён как повреждённый вместо молчаливого исправления; нужна проверка таких файлов в Unity перед выпуском.

Следующая задача — выполнить `CheckProfileWorldValidation` и связанные `CheckStorageSave`/`CheckCraftAndWearSave` в Unity; проверить совместимость реальных старых профилей и сохранение прочности при переносе/разделении. Затем продолжить аудит оставшихся путей изменения инвентаря.

## 2026-12-15 — Атомарное сохранение исследования рецептов

- [x] Выбран следующий блок аудита оставшихся путей изменения инвентаря. `Research` списывал 50 дерева и 25 камня и добавлял рецепт в профиль, но игнорировал результат `SaveNow`; при отказе предметы терялись в текущей сессии, а результат исследования был не подтверждён диском.
- [x] Исследование теперь сохраняет материалы и изученный рецепт единой записью. При отказе восстанавливаются точные массивы видов, количеств и прочности, удаляется добавленная запись рецепта, интерфейс показывает русское сообщение об ошибке.
- [x] Добавлен `CheckResearchSave`: отказ записи должен сохранить оба исходных стека и не открыть рецепт, успешный повтор должен списать материалы и открыть рецепт. Проверены реальные вызовы `Research` из `PlayerInventory.ResearchUI.cs`, каталог `RecipeCatalog` и сериализация `learnedRecipes`; редакторский сценарий подключён к существующему меню проверки подбора в LAN. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и запуск `CheckResearchSave` не выполнялись; файловые отказы и перезапуск после исследования не проверены.

Ограничения. Транзакция покрывает локальное исследование у близкого исследовательского стола. В сетевом режиме текущая механика считает рецепты доступными через `IsLearned` и не проводит отдельную авторитетную оплату исследования; это отдельный сетевой блок. Проверка сценария существует статически, но не выполнена в Unity.

Следующая задача — запустить редакторское меню «Island Survival/Проверить подбор в LAN», включая `CheckResearchSave`, и проверить отказ/повтор исследования после перезапуска; затем продолжить статический аудит остальных путей инвентаря, прежде всего расхода предметов при рейде и размещении спального мешка.

## 2026-12-15 — Атомарный расход рейдовых предметов и размещение мешка

- [x] Выбран блок по следующей задаче аудита `PlayerInventory`. Рейдовый снаряд запускался до сохранения расхода: при отказе записи количество возвращалось, но снаряд оставался в мире. При мешке неудачная запись возвращала предмет, оставляя размещённую точку возрождения.
- [x] Для гранаты и C4 расход теперь сохраняется до запуска. Если проверка/запуск действия не проходит, предмет возвращается и повторно сохраняется. Для мешка при отказе записи инвентаря и точки возрождения в профиль мешок удаляется из мира вместе с восстановлением предмета в памяти.
- [x] Добавлен `PlayerController.RemoveSpawnBag` для отката размещённого мешка; объединён путь сохранения расхода еды и предметов в `SaveConsumableInventory`. Проверены вызовы `ConsumeSelected`, `TryRaidCharge`, `PlaceSpawnBag`, `RestoreBag` и сериализация `hasBag`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и редакторские проверки не запускались; отказ файловой записи, физический запуск рейда, компенсационное сохранение и восстановление мешка после перезапуска не проверены.

Ограничения. При отказе компенсационной записи предмет возвращается в текущую сессию, но профиль может сохранить предыдущее уменьшенное количество; требуется повторное сохранение штатным механизмом. Отдельная серверная квитанция расхода/рейдового эффекта в LAN не добавлялась, поэтому авторитетность сетевого расхода требует отдельного блока.

Следующая задача — выполнить Unity-сценарии использования гранаты/C4 и размещения мешка с отказом/повтором сохранения и проверкой после перезапуска; затем продолжить аудит остальных путей инвентаря и сетевой авторитетности рейдовых операций.

## 2026-12-15 — Атомарное сохранение урона сердца дома

- [x] Выбран независимый путь изменения станций после завершённых транзакций строительства: `TryDamageClaim` менял здоровье и при разрушении выкидывал содержимое сердца до проверки результата `SaveNow`.
- [x] Локальный урон теперь сохраняет новое здоровье до подтверждения операции и восстанавливает его при отказе. При разрушении заранее формируется снимок всех станций без целевого сердца; его содержимое обнуляется только для записи, а объект удаляется и лут появляется лишь после успешной записи. При отказе восстанавливаются здоровье, контейнер, доступ, запасы и замок.
- [x] В LAN гостю запрещена прямая локальная мутация сердца; для хозяина урон доступен только при готовом серверном профиле и начальной синхронизации. Добавлен редакторский `CheckClaimDamageSave` для отказа и повтора износа/разрушения и проверки staged-снимка; подключён к меню «Island Survival/Проверить подбор в LAN». Проверены сигнатуры `SaveNow(HostPickup, StationRecord[])`, `CaptureStations`, `FindClaimTarget`, `ResourceGatherer` и точка ввода урона. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны; компиляция и `CheckClaimDamageSave` не запускались. Не проверены реальные файловые отказы, восстановление полного снимка после перезапуска, спавн стопок и LAN на двух устройствах.

Ограничения. Локальный демонтаж фиксирует профиль до создания физических стопок. Сбой процесса между подтверждённой записью без сердца и спавном лута может потерять содержимое; для этого требуется устойчивый журнал выдачи, отдельный от данной операции. Визуальный и файловый путь не проверен Unity Editor.

Следующая задача — выполнить `CheckClaimDamageSave` в Unity с перезапуском профиля; затем проверить урон и демонтаж сердца в LAN на двух устройствах через авторитетный путь хоста. После этого продолжить аудит оставшихся записей состояния станций, прежде всего изменения содержания сердца и удаления неподдерживаемого сердца.


## 2026-12-15 — Сохранение автоматического содержания сердца дома

- [x] Выбран оставшийся путь записи состояния сердца: `TickUpkeep` списывал дробно накапливаемые дерево/камень/металл и вызывал износ построек, но не сохранял ни запасы/доли, ни результат износа. `TickClaimDecay` также сохранял здания после мутации и не имел пути отката при ошибке.
- [x] Износ теперь сначала рассчитывается во временном runtime-снимке и восстанавливается до записи. Upkeep сохраняет профиль сердца; затем применяет и сохраняет staged-снимок построек. При отказе записи профиля расход/доли откатываются; при отказе построек восстанавливается исходный мир, затем старый профиль. Ошибки компенсационной записи явно журналируются. Бесплатная LAN-песочница остаётся исключённой из upkeep, а метод decay сохраняет существующую проверку режима.
- [x] Добавлен `CheckClaimUpkeepSave` для проверки отказа и повтора дробного расхода и подключён к редакторской проверке `CheckStationSave`. Проверены вызовы `TickUpkeep`, `TickClaimDecay`, `NetworkBuildings`, `ApplyNetworkBuildings`, `SaveBuildings` и профильной записи. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и редакторская проверка не выполнялись; реальная работа Unity-объектов при staging/восстановлении, файловые отказы и перезапуск не проверены.

Ограничения. Файл профиля и файл построек остаются отдельными атомарными заменами без общего устойчивого журнала. При аварийном завершении процесса между успешной записью профиля upkeep и записью построек возможна кратковременная рассогласованность; при обычном возвращаемом отказе реализована компенсация. Износ имеет отдельный снимок и повтор записи построек.

Следующая задача — выполнить редакторское меню `Island Survival/Проверить подбор в LAN`, включая `CheckClaimUpkeepSave` и `CheckClaimDamageSave`; проверить отказ обеих файловых записей, компенсацию, повтор и перезапуск профиля. Затем продолжить аудит удалений неподдерживаемого сердца и их содержимого с устойчивой выдачей лута.

## 2026-12-15 — Атомарное удаление неподдерживаемого сердца дома

- [x] Выбран следующий пункт аудита: `RemoveUnsupportedClaims` до исправления создавал стопки, удалял сердце и очищал контейнер до `SaveNow`, игнорируя отказ записи.
- [x] Теперь строится единый снимок станций без всех сердец, потерявших фундамент. Сердца и их содержимое изменяются только после успешной записи; отказ сохранения оставляет исходные объекты/запасы. Гостевой LAN-клиент не выполняет такое локальное удаление, а режим хоста требует допуска.
- [x] Добавлен `CheckUnsupportedClaimSave` и подключён к редакторскому меню проверки LAN: проверяются отказ без удаления/дропа, затем успешный повтор с сохранённым снимком без сердца.
- [x] Проверены реальные вызовы `RemoveUnsupportedClaims` из `HouseBuilder.CollapseUnsupported`, сигнатуры снимка станций и `SaveNow(null, stagedStations)`. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и запуск сценария не выполнялись; физический обвал, запись файлов и перезапуск не проверены.

Ограничения. Снимок профиля фиксируется перед созданием мировых стопок. Аварийное завершение между успешной записью и спавном лута может потерять содержимое; для устранения этого окна нужен устойчивый журнал выдачи. Для единой транзакции также должны быть атомарны изменения файла построек и профиля при обвале.

Следующая задача — выполнить `CheckUnsupportedClaimSave` и `CheckClaimDamageSave` в Unity, затем проверить потерю опоры и перезапуск профиля. После этого продолжить аудит удаления сердца вместе с обвалом построек, добавив устойчивое согласование снимка построек, станций и выдачи лута.

## 2026-12-15 — Атомарный выпуск результата старой плавки

- [x] После предусмотренных журналом Unity-проверок, недоступных в этой среде, выбран независимый путь сохранения совместимости: `TickSmelt` поддерживает старые профили с полями `smelting` и `smeltRemaining`, но при завершении безусловно выдавал 5 металла и 2 угля и игнорировал отказ `SaveNow`.
- [x] Выпуск результата старой плавки теперь сохраняет инвентарь и очистку состояния плавки вместе. При отказе восстанавливаются точные слоты и износ, сохраняется оплаченная партия с нулевым таймером для повтора; сообщение интерфейса остаётся русским.
- [x] Добавлен `CheckLegacySmeltSave` для отказа записи и успешного повтора без повторного выпуска. Сценарий подключён к редакторскому меню «Island Survival/Проверить подбор в LAN». Проверены существующая ветка старого формата `TickSmelt`, профильные поля, лимиты `FreeFor` и вызов сохранения; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и запуск `CheckLegacySmeltSave` не выполнялись; старый профиль, файловый отказ и повтор после перезапуска не проверены.

Ограничения. `CheckLegacySmeltSave` проверяет логику через редакторский перехват записи, не реальный отказ файловой системы. Партии современных отдельных печей обрабатываются существующим `TickFurnaces`; этот блок касается только старого совместимого состояния игрока.

Следующая задача — выполнить Unity-сценарии `CheckLegacySmeltSave`, `CheckUnsupportedClaimSave` и `CheckClaimDamageSave`, включая отказ/повтор после перезапуска. Затем реализовать устойчивое согласование снимка построек, станций и выдачи лута при удалении сердца во время обвала.

## 2026-12-15 — Блокировка проверки транзакций сохранений в Unity

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и актуальная история ветки `feature/unity-migration`. Выбран ближайший незавершённый пункт из журнала: выполнить редакторские проверки сохранения старой плавки и удаления сердца.
- [x] Изучены `PlayerInventory.Save.cs`, `PlayerInventory.cs`, `HouseBuilder.cs`, `DropPersistence.cs` и меню `PickupTransactionChecks`. Проверки уже реализованы и подключены; их запуск требует Unity Editor. Статический анализ выявил, что сохранение профиля, построек и стопок лута проходит через отдельные файлы, поэтому надёжное межфайловое восстановление нельзя объявить реализованным без отдельного журнала и выполнения сценариев восстановления.
- [x] `git diff --check` выполнен, ошибок форматирования не обнаружено. Команды `Unity`, `dotnet`, `csc` и `mcs` в среде отсутствуют; компиляция и Unity-сценарии не запускались.
- [ ] Реализация устойчивого межфайлового журнала обвала не начата: её нельзя безопасно завершить без проверяемого восстановления после перезапуска, недоступного в текущей среде. Не внесены изменения в исходники.

Ограничения. Проверки `CheckLegacySmeltSave`, `CheckUnsupportedClaimSave` и `CheckClaimDamageSave` не выполнены. Сценарий меню также содержит остальные LAN/editor проверки, поэтому запускать его статически или имитировать результат нельзя. `HouseBuilder.CollapseUnsupported` отдельно меняет файл построек, тогда как удаление сердца записывает профиль; выдача содержимого создаёт мировые стопки после записи профиля. Окно аварийного завершения между этими действиями остаётся известным ограничением.

Следующая задача — в Unity выполнить меню `Island Survival/Проверить подбор в LAN`, включая `CheckLegacySmeltSave`, `CheckUnsupportedClaimSave` и `CheckClaimDamageSave`, затем проверить восстановление на перезапуске. После доступности Unity реализовать и проверить общий журнал снимка построек, станций и выдачи лута при обвале.

## 2026-12-15 — Блокировка редакторских проверок

- [x] Повторно проверены инструкции, дорожная карта, журнал, чистота рабочего дерева и история ветки `feature/unity-migration`. Следующий пункт журнала требует запустить уже подключённые сохранения-сценарии в Unity.
- [x] Проверено наличие `Unity`, `unity`, `UnityEditor`, `dotnet`, `csc` и `mcs`: ни одна команда в среде не найдена. Исходники и тесты не изменялись, чтобы не выдавать статическую проверку за запуск Unity-сценария.
- [x] `git diff --check` выполнен; ошибок не обнаружено. Коммит и push не выполнялись.
- [ ] `CheckLegacySmeltSave`, `CheckUnsupportedClaimSave`, `CheckClaimDamageSave`, файловые отказы, перезапуск профиля и LAN на двух устройствах остаются непроверенными.

Ограничение. Без Unity Editor невозможно выполнить редакторское меню и подтвердить восстановление сцен/профилей после перезапуска. В ROADMAP отмечена блокировка среды; это не завершение механик и не подтверждение их работы.

Следующая задача — открыть Unity-проект и выполнить `Island Survival/Проверить подбор в LAN`, включая `CheckLegacySmeltSave`, `CheckUnsupportedClaimSave` и `CheckClaimDamageSave`, с проверками отказа/повтора и перезапуска. Затем реализовать общий устойчивый журнал снимков построек, станций и выдачи лута при обвале.

## 2026-12-15 — Идемпотентные подтверждения ближнего урона LAN

- [x] По roadmap выбран связанный подпункт авторитетного здоровья в LAN. Проверены обработчики `ResolveMelee`, `SendVitalsState`, `ReceiveVitalsState`, текущий формат сетевых сообщений, `SurvivalVitals.Restore` и меню редакторских проверок.
- [x] Подтверждение серверного урона ближним боем теперь включает монотонный номер операции. Хост нумерует квитанции отдельно для каждого подключённого клиента и очищает счётчик при его отключении. Клиент принимает только ненулевой номер новее последнего принятого, сверяет конечность снимка и запрещает квитанции повышать здоровье или менять голод/жажду/выносливость до применения и сохранения. Последний абсолютный снимок покрывает несколько близких операций при sequenced-доставке. Добавлен `CheckCombatReceiptValidation` и вызов в меню `Island Survival/Проверить подбор в LAN`.
- [x] Проверены ссылки и сигнатуры сетевых обработчиков/вызовов. Выполнены `git diff --check` и статические проверки структуры изменённых C#-файлов; Unity/компилятор не запускались.
- [ ] Unity Editor и C#-компиляторы недоступны. `CheckCombatReceiptValidation`, компиляция, NGO serialization, потеря/повтор доставки и LAN на двух устройствах не проверены.

Ограничения. Квитанции живут в памяти сессии и счётчик хоста сбрасывается при отключении клиента; постоянного серверного профиля и устойчивого журнала боевых операций/смерти пока нет. Изменение закрывает повтор/запоздалую квитанцию в рамках одного подключения, но не восстанавливает её через перезапуск или повторное подключение. Клиент продолжает локально применять известный урон от рейда по отдельному сообщению `sandbox.raidDamage`; этот путь и авторитетность смерти остаются вне блока.

Следующая задача — реализовать серверный профиль участника LAN с устойчивыми квитанциями боевых операций и смерти, либо выполнить это после подтверждения транзакционных сценариев в Unity; проверить потерю ответа и восстановление на двух устройствах.

## 2026-12-15 — Повтор смерти после отказа сохранения инвентаря

- [x] По roadmap выбран связанный блок потери инвентаря при смерти. Проверены единственный вызов `DropOnDeath`, порядок сохранения профиля/создания стопок и поведение `SurvivalVitals.Respawn`.
- [x] `DropOnDeath` возвращает результат транзакции. При отказе записи восстанавливаются слоты, количество, прочность и очередь крафта; `Respawn` больше не перемещает персонажа и не выдаёт стартовый топор/виталы до успешной фиксации потери. Повтор выполняется не чаще раза в секунду, пока здоровье остаётся нулевым.
- [x] Добавлен `CheckDeathDropSave` для отказа записи и успешного повтора, подключённый к существующему редакторскому меню. В сценарии создание физических стопок подменено, исходный инвентарь и очередь восстанавливаются после проверки.
- [x] Проверены все вызовы `DropOnDeath`, editor-only области тестовых перехватчиков и diff. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и `CheckDeathDropSave` не выполнялись; реальные файловые отказы, смерть и повтор после восстановления записи не проверены.

Ограничения. Это исправляет локальный порядок фиксации смерти, но не добавляет устойчивую серверную идентичность участника LAN или межперезапусковый журнал смерти/выдачи. Unity-проверка нужна для подтверждения сохранения и появления стопок после повторной транзакции.

Следующая задача — выполнить редакторское меню `Island Survival/Проверить подбор в LAN`, включая `CheckDeathDropSave`, и проверить отказ/повтор после перезапуска; затем реализовать авторитетное употребление гостем LAN через устойчивый профиль участника с квитанциями.

## 2026-12-15 — Повторяемая запись боевой квитанции LAN

- [x] Выбран связанный подпункт авторитетного здоровья из ROADMAP. В `ReceiveVitalsState` клиент обновлял номер квитанции, а результат `SaveForExit()` игнорировался; при отказе записи повтор той же квитанции отбрасывался.
- [x] Приём снимка виталов теперь проходит через `TryApplyCombatVitals`: проверяются диапазоны, конечность значений, допустимость только снижения здоровья и неизменность прочих виталов; профиль сохраняется до фиксации номера квитанции. При отказе записи виталы откатываются, последовательность остаётся доступной для повтора.
- [x] Добавлена редакторская проверка отказа и успешной записи транзакции. Проверка уже добавленных чистых правил номера/здоровья подключена к `CheckStationSync`. Сверены сигнатуры `SaveNow`, `SurvivalVitals.Restore` и обработчика `sandbox.vitals1`; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и запуск редакторского меню не выполнялись; сериализация NGO, реальный отказ файлов, повтор доставки и LAN на двух устройствах не проверены.

Ограничения. Квитанции остаются в памяти подключения, поэтому это не устойчивый журнал боевых операций и не серверный профиль гостя. `SaveNow` сохраняет локальный профиль участника; восстановление через отключение, смену устройства и перезапуск не реализовано. Рейдовый урон всё ещё приходит отдельным клиентским сообщением.

Следующая задача — выполнить `CheckStationSync` и проверки LAN в Unity, включая отказ/повтор `sandbox.vitals1`; затем реализовать серверный профиль гостя с устойчивыми квитанциями здоровья и смерти.

## 2026-12-15 — Откат LAN-крафта при отказе сохранения

- [x] По ROADMAP выбран независимый пункт аудита инвентаря: гостевая ветка `Craft` добавляла предмет, игнорировала результат `SaveNow()` и возвращала успех даже при отказе записи.
- [x] LAN-крафт теперь предварительно сохраняет массивы типов, количеств и прочности, требует успешного добавления ровно одного предмета и успешной записи через `PersistInventory`; при любом отказе восстанавливает исходные слоты и возвращает `false`.
- [x] В `CheckCraftAndWearSave` добавлен LAN-сценарий отказа без оставшегося предмета и успешного повтора с одной записью/одним предметом. В проверке гарантирован возврат исходного `RequestedMode`.
- [x] Изучены `RecipeCatalog.Get`, `FreeFor`, `Add`, `PersistInventory`, `SaveNow` и вызов меню `Island Survival/Проверить подбор в LAN`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и запуск `CheckCraftAndWearSave` не выполнялись; файловый отказ и LAN на устройствах не проверены.

Ограничения. Гостевой режим по-прежнему создаёт разрешённые игровые предметы без списания рецептурных материалов — это текущее правило LAN, не менялось. Исправлен только исход потери/дублирования состояния при неудачной локальной записи.

Следующая задача — выполнить `CheckCraftAndWearSave` в Unity и проверить гостевой крафт при отказе записи и повторе на LAN-клиенте; затем продолжить аудит остальных гостевых операций, которые могут игнорировать ошибку сохранения профиля.

## 2026-12-15 — Подтверждение изменений ресурсов от хоста LAN

- [x] По ROADMAP выбран блок повторной отправки изменений ресурсов гостя. Изучены `ResourceNode.Harvest`, `ResourcePersistence.ApplyNetworkResources`, `SandboxNetwork.SendResourceChanges`, `ReceiveResourceChanges` и имеющийся `CheckWorldChanges`. `SendWorld` подтверждает только локальную отправку транспорта, а клиент ошибочно продвигал `resourceBaseline` до применения данных хостом; при отказе хоста повтор прекращался.
- [x] Клиент теперь сохраняет baseline последнего подтверждённого снимка и повторно отправляет актуальное состояние ресурсов до получения снимка хоста. Хост отвечает отправителю авторитетным снимком только после успешного применения дельты; снимок также публикуется другим участникам. Отказ разбора/применения не подтверждается, поэтому клиент повторяет запрос.
- [x] `CheckWorldChanges` расширен: проверяет повтор отправки без подтверждения, отсутствие преждевременного продвижения baseline, принятие подтверждения и остановку повторов после него. Обновлён пункт ROADMAP.
- [x] Проверены реальные имена сообщений (`sandbox.resourceChanges`, `sandbox.resources`), пути регистрации обработчиков, допустимость отправки ответа клиенту и сравнение baseline. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и `CheckWorldChanges` не запускались; NGO доставка, отказ применения хостом и добыча/истощение ресурсов на двух устройствах не проверены.

Ограничения. Применение ресурса на хосте по-прежнему сливает состояния как монотонное истощение (`merge`); ответ является абсолютным нормализованным снимком ресурсов. Изменение не добавляет устойчивые идентификаторы отдельных операций harvest, поэтому перезапуск или повторное подключение требуют отдельной проверки существующей начальной синхронизации.

Следующая задача — выполнить `CheckWorldChanges`, `CheckResourceSync` и LAN-проверку добычи в Unity на двух устройствах, включая отказ снимка ресурсов и повтор после восстановления связи; затем продолжить аудит гостевых игровых операций, сверяя каждую с авторитетным подтверждением хоста.
## 2026-12-15 — Проверка транзакции употребления предмета

- [x] По журналу продолжен аудит гостевых игровых операций. Изучены `ConsumeSelected`, `CommitConsumable`, `SurvivalVitals.Nourish/Bandage` и существующий `CheckConsumableCommit`: еда и лечение откатывают инвентарь и виталы при отказе сохранения, но сценарий не был включён в редакторское меню.
- [x] Подключён `CheckConsumableCommit` к меню `Island Survival/Проверить подбор в LAN`. Сам сценарий проверяет отказ записи еды без потери предмета/изменения голода и воды, затем успешный повтор с единственным списанием. Обновлён соответствующий подпункт ROADMAP.
- [x] Проверены имена методов и сигнатуры вызова, `git diff --check`.
- [ ] Unity Editor и C#-компиляторы недоступны; меню, компиляция, файловый отказ и LAN-сценарии не запускались.

Ограничения. Это подключение уже написанной проверки, а не подтверждение её выполнения. Размещение спального мешка пока использует отдельный порядок «создать объект — сохранить списание» и не входит в этот блок; требуется отдельный аудит отката сохранённых позиции/таймера и повторного запуска после перезапуска.

Следующая задача — реализовать транзакционное размещение спальника с сохранением его позиции и времени восстановления до подтверждения, откатом объекта и профиля при отказе и редакторской проверкой отказа/повтора; затем выполнить меню проверок в Unity.

## 2026-12-15 — Транзакционное размещение спальника

- [x] Продолжена следующая задача журнала. Проверены `ConsumeSelected`, `PlayerController.PlaceSpawnBag/RestoreBag/RemoveSpawnBag` и сериализация `hasBag`, `bagPosition`, `bagReadyAt` в `SaveNow`/`Restore`. Профиль уже сохраняет инвентарь и состояние спальника общим снимком.
- [x] Выделена транзакция размещения: перед сохранением уменьшается количество предмета и создаётся спальник; успешный `SaveNow` атомарно фиксирует оба состояния. При отказе количество и предыдущее состояние спальника восстанавливаются. Добавлена защита от пустого стека и уже установленного спальника.
- [x] Добавлена редакторская проверка отказа и успешного повтора через существующее меню `Island Survival/Проверить подбор в LAN`. Проверка размещает фактический объект и очищает временное состояние.
- [x] Статически сверены сигнатуры компонентов и поля профиля. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню проверок не запускались; запись файла, восстановление после перезапуска и размещение на реальной поверхности не проверены.

Ограничения. Редакторская проверка транзакции вызывает физическое размещение через `CharacterController` и raycast, поэтому её результат требует выполнения в корректно настроенной Unity-сцене. Проверка не имитирует сбой между заменой файла и фиксацией файловой системы.

Следующая задача — выполнить `Island Survival/Проверить подбор в LAN` в Unity, включая отказ/повтор размещения спальника и перезапуск профиля; затем продолжить аудит других игровых операций, сверяя их сохранение с авторитетным подтверждением.
## 2026-12-15 — Выбор и позиционная отмена заданий крафта

- [x] По roadmap выбран незавершённый блок инвентаря/очереди. Изучены `Craft`, `TickCraftWithElapsed`, `CancelCraft`, сериализация и восстановление очереди, `CraftRecipe`, экран `DrawQueueStrip` и касания `CraftGridTouch`.
- [x] Очередь теперь позволяет выбрать конкретный рецепт и отменить любое задание по позиции. Отмена ожидающего задания сохраняет таймер активной работы; отмена активного переключает таймер на следующую работу. Возврат материалов, изменение очереди и таймера выполняются одной записью с полным откатом при отказе.
- [x] `CheckCraftAndWearSave` расширен отказом/повтором для выбранного задания и отменой среднего/последнего элемента с проверкой материалов, длины очереди и неизменности активного таймера. UI показывает выбор и название выбранного задания, кнопка отмены вынесена в отдельную строку.
- [x] Проверены все вызовы отмены, фактическое поле очереди и сериализация через существующий `SaveNow`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и `CheckCraftAndWearSave` не запускались; касания в Unity, размеры разных устройств и сохранение/восстановление очереди после перезапуска не проверены.

Ограничения. Статический анализ подтверждает, что профиль сериализует полный порядок `queue` и `remaining`, но фактическое сохранение и восстановление можно подтвердить только в Unity. Проверки редакторского сценария записаны в коде, но в этой среде не выполнялись.

Следующая задача — выполнить `CheckCraftAndWearSave` и проверить выбор/отмену любого задания крафта в Unity, включая отказ и повтор сохранения, узкие мобильные экраны и восстановление очереди после перезапуска; затем продолжить следующий доступный пункт roadmap.

## 2026-12-15 — Транзакционная выдача предметов в LAN-песочнице

- [x] По аудиту инвентаря найден соседний путь, игнорировавший результат записи: `DrawSandboxGrant` добавлял предметы и не откатывал изменение при `SaveNow() == false`.
- [x] Выдача вынесена в `TryGrantSandboxItem`: сохраняется снимок типов, количеств и прочности; выдача подтверждается только после успешной записи. При отказе восстанавливаются исходные слоты и показывается русское сообщение.
- [x] Добавлен `CheckSandboxGrantSave` с проверкой отказа без оставшегося предмета и успешного повтора с однократной выдачей. Подключено к меню `Island Survival/Проверить подбор в LAN`; обновлён ROADMAP.
- [x] Проверены пути вызова, `SaveNow`, режимы песочницы и editor-only перехватчик. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны; компиляция и меню проверок не запускались. Файловый отказ и LAN на устройствах не проверены.

Ограничения. Проверка сценария добавлена, но не выполнена в Unity. Механизм выдачи остаётся отдельной возможностью песочницы и не является авторитетной операцией хоста для игровых ресурсов.

Следующая задача — выполнить `CheckSandboxGrantSave` вместе с полным меню проверок в Unity; затем продолжить аудит остальных путей инвентаря и LAN, которые меняют профиль или мир без подтверждённой записи.

## 2026-12-15 — Safe area сенсорного управления

- [x] По техническому аудиту мобильного управления изучены `MobileControls`, `GamePause`, точки вызова `HandleTouch` и существующий `CheckMobileInputValidation`. Кнопки и тач-зоны мобильного контроллера размещались по полному размеру экрана, поэтому вырезы и системные области могли перекрывать ввод.
- [x] Кнопки движения/прыжка/бега/удара теперь рассчитываются внутри `Screen.safeArea` в экранных координатах снизу вверх; `OnGUI` использует те же прямоугольники с преобразованием в координаты IMGUI. Размер ограничен доступной областью, пустая safe area резервно трактуется как полный экран.
- [x] Расширена editor-проверка геометрии: inset-область, отличие от полноэкранного размещения, отсутствие выхода кнопки за края и резерв для пустой области. ROADMAP обновлён.
- [x] Проверены существующие координатные преобразования `MobileControls.Draw` и `HandleTouch`, а также запуск проверки через `PickupTransactionChecks.Run`; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню проверок не запускались; safe area вырезов, поворот экрана, разные пропорции устройств и реальные касания не проверены.

Ограничения. Изменены только сенсорные элементы `MobileControls`; прочий IMGUI интерфейс игры ещё не целиком ограничен safe area. Результат является статической реализацией и не подтверждён на iOS/Android устройствах.

Следующая задача — провести аудит остальных интерактивных IMGUI экранов на безопасные зоны и адаптивность мобильных экранов, затем выполнить полное меню проверок в Unity и проверить safe area на устройствах.

## 2026-12-15 — Safe area основных игровых интерфейсов

- [x] По roadmap продолжен аудит интерактивных IMGUI экранов после мобильного ввода. Проверены координаты GUI и касаний в `PlayerInventory`, `HouseBuilder`, `GamePause`, `SandboxNetwork`, `SurvivalVitals` и `ResourceGatherer`; игровые касания переводятся в тот же верхне-левый GUI-origin.
- [x] Добавлены общие функции преобразования safe area и вписывания прямоугольников, а также editor-проверка inset области, слишком крупной панели и пустой области. Проверка подключена к `PickupTransactionChecks.Run`.
- [x] Safe area применена к панели/кнопкам инвентаря и строительства, подбору/станциям/замкам, кнопке паузы и окну паузы, HUD виталов, сообщениям смерти/профиля, подсказке добычи, панели LAN, кнопке/карте LAN и меткам карты. Hit-test использует те же вычисляемые прямоугольники, что и отрисовка соответствующих действий.
- [x] Проверены реальные пути `HandleTouch`, основные GUI-прямоугольники и запуск существующего меню editor-проверок; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и `CheckSafeAreaLayout` не запускались; IMGUI раскладка, ориентации, малые экраны и касания на iOS/Android не проверены.

Ограничения. Адаптированы основные панели и управляющие прямоугольники. Внутренние карточки инвентаря/крафта и отдельных окон хранилищ уже рисуются относительно центральной панели, но поведение на очень низком разрешении требует проверки в Unity; окно паузы на узком экране ограничивается размером доступной safe area.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckSafeAreaLayout` и предыдущие регрессионные проверки; проверить safe area, поворот, малые экраны и касания на iOS/Android. Затем продолжить аудит остальных пунктов адаптивности интерфейса.
# 2026-12-15 — Гироскопический обзор на мобильных устройствах

- [x] По roadmap выбран незавершённый пункт «Чувствительность и гироскоп». Проверены `MobileControls`, `PlayerController` и настройки паузы: чувствительность касаний уже применялась к обзору, но гироскоп не использовался.
- [x] Добавлен выключенный по умолчанию переключатель «Гироскопический обзор» в мобильное меню паузы и отдельная регулируемая чувствительность. Значения хранятся в `PlayerPrefs`; датчик включается только при включённой настройке и отключается после её сброса.
- [x] Ввод гироскопа преобразуется из угловой скорости в дельту обзора с ограничением скачков и проверкой NaN/Infinity. Для меню проверок добавлены граничные сценарии расчёта дельты. Обновлён ROADMAP.
- [x] Проверены пути настройки/чтения PlayerPrefs и порядок применения дельты к yaw/pitch. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и редакторская проверка не выполнялись; наличие датчика, направление осей, чувствительность, расход батареи и работу на iOS/Android проверить здесь нельзя.

Ограничения. Гироскопическая настройка отображается только на мобильных платформах. Чувствительность по умолчанию предварительная и требует подбора на устройствах. Safe area и предыдущие регрессионные сценарии также ожидают проверки в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckSafeAreaLayout` и новые сценарии мобильного ввода; проверить гироскоп, safe area, поворот, малые экраны и касания на iOS/Android. Unity Editor в текущей среде отсутствует.

## 2026-12-15 — Настраиваемая раскладка сенсорного управления

- [x] По ROADMAP выбран незавершённый пункт настройки сенсорного управления. Проверены реальные зоны срабатывания и рисования в `MobileControls`, а также мобильное меню `GamePause`.
- [x] Добавлена настройка размера экранных органов управления в диапазоне 75–140% и переключение зеркальной раскладки для левши/правши. Масштаб применяется к зонам нажатия и отрисованным кругам; переключение переставляет виртуальный стик, обзор и кнопки действий. Настройки сохраняются в `PlayerPrefs` и фиксируются существующей кнопкой «Сохранить настройки».
- [x] В `CheckMobileInputValidation` добавлены сценарии ограничения масштаба, обработки NaN и определения зоны стика в обеих раскладках. Обновлены статусы настройки управления и safe area в ROADMAP.
- [x] Проверены пути использования одних и тех же прямоугольников в `Update`/`OnGUI`, зеркальное назначение областей ввода и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и редакторская проверка не выполнялись; касания, читаемость на разных размерах экрана и работу с обеими руками на устройствах проверить здесь нельзя.

Ограничения. Раскладка предоставляет два зеркальных пресета и общий масштаб кнопок; индивидуальное перетаскивание каждой кнопки не реализовано. Статические сценарии проверки добавлены в существующее меню, но не были исполнены в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`; отдельно проверить масштаб и обе раскладки сенсорного управления, safe area, поворот и малые экраны на iOS/Android.
## 2026-12-15 — Настройки качества графики и частоты кадров

- [x] По roadmap выбран блок «Настройки графики и FPS 30/60». Изучены `GamePause.Start`, применение качества через дальность камеры и `QualitySettings.lodBias`, мобильное меню настроек и существующая редакторская проверка `PickupTransactionChecks.Run`.
- [x] Настройки частоты кадров ограничены поддерживаемыми значениями 30/60: повреждённое или постороннее значение PlayerPrefs нормализуется к 30 при запуске. Уровень графики нормализуется в диапазон 0–2 до применения.
- [x] Меню показывает текущий уровень графики и отмечает выбранный режим FPS. Добавлена проверка допустимых и граничных значений графики/FPS в существующее меню проверок. ROADMAP обновлён.
- [x] Проверены пути чтения PlayerPrefs и применения к `Application.targetFrameRate`, камере и `QualitySettings.lodBias`; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и запуск `CheckGraphicsSettings` не выполнялись; производительность, энергопотребление, качество изображения и фактическую частоту кадров на iOS/Android не проверяли.

Ограничения. Три графических уровня регулируют дальность камеры и LOD bias; отдельные профили теней/URP и динамическое масштабирование разрешения не добавлены. На мобильных устройствах итоговый FPS зависит от дисплея и платформы.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGraphicsSettings`, а затем проверить режимы 30/60 FPS и визуальные уровни на iOS/Android устройствах.

## 2026-12-15 — Инстансинг визуалов источников еды

- [x] По roadmap выбран реализуемый подблок мобильной оптимизации: генерация еды создавала до 2 340 отдельных primitive-визуалов поверх 220 игровых узлов ресурсов. Изучены `IslandFoodSources.Generate`, `ResourceNode`, вызов из `ResourcePersistence.InitializeNodes` и имеющийся инстансинг травы.
- [x] Визуалы листвы, ягод и источников воды заменены тремя группами `Graphics.DrawMeshInstanced`; объекты ресурсов и их сферы взаимодействия сохранены отдельно с прежними типами, запасом и расположением. Активность узлов отслеживается для скрытия собранных источников, пересборка батчей происходит только при изменении этой активности. Каждый вызов ограничен 1023 матрицами; материалы создаются с включённым instancing и освобождаются вместе с визуальным компонентом.
- [x] Добавлена статическая editor-проверка границ 0/1/1023/1024/1800 и фактического разбиения 1800 инстансов на 1023+777. Подключена к существующему меню `Island Survival/Проверить подбор в LAN`; добавлен Unity `.meta` для нового скрипта. ROADMAP обновлён.
- [x] Проверены вызов генератора, сохранение прежних `ResourceNode` идентификаторов и добычи, поиск использования primitive-визуалов и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню editor-проверок не запускались; визуальную эквивалентность, отрисовку URP и производительность на iOS/Android не проверяли.

Ограничения. Это завершает только подблок instancing для ягод и источников воды. LOD растительности и построек, pooling и потоковая загрузка остаются открытыми задачами; проверка проверяет разбиение массива, но не графический вызов в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckInstanceBatches`, и проверить генерацию, сбор ягод/воды и instancing в Unity на мобильном устройстве; затем продолжить LOD и pooling из блока мобильной оптимизации.

## 2026-12-15 — Потоковая отрисовка травы по плиткам

- [x] Изучены `IslandGrass`, `IslandFoodVisuals`, генератор terrain и настройки `game.graphics`. Трава уже генерировалась локальными плитками вокруг игрока и удаляла дальние плитки при переходе границы, но на краях карты создавала пустые плитки за terrain, а размер вызова отрисовки не имел общего предохранителя лимита Unity.
- [x] Ограничена генерация плиток пересечением радиуса игрока с границами terrain. Вызов `Graphics.DrawMeshInstanced` теперь отправляет только чанки до 1023 матриц через повторно используемый массив, без выделения нового массива на кадр. Расчёт радиуса/плотности выделен в чистые функции.
- [x] Добавлена `CheckGrassStreaming` для качества по умолчанию и крайних значений, плотности и границ 0/1/1023/1024/2047; проверка подключена к `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статически проверены фактический вызов API (перегрузка с массивом и количеством экземпляров), границы плиток, максимальный размер чанка, баланс скобок/директив и подключение проверки. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и меню редакторских проверок не запускались; terrain-границы, DrawMeshInstanced, визуальная корректность, память и производительность на iOS/Android не проверены.

Ограничения. Размер одной плитки и плотность травы остаются фиксированными профилями качества. LOD растительности и построек, pooling объектов и профилирование остаются открытыми задачами; текущая отрисовка травы — статический instancing, не проверенный в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming` и `CheckInstanceBatches`, затем проверить переходы между плитками у границ terrain и визуальную плотность на мобильных устройствах. После доступности Unity продолжить LOD и pooling из пункта 15 roadmap.

## 2026-12-15 — LOD моделей игровых станций

- [x] По roadmap продолжен подблок LOD мобильной оптимизации. Исходники показали, что генерация использовала только `lod0` столов исследования и оружейной станции, хотя для обеих моделей уже существуют три уровня; динамически создаваемый `PlayerInventory` не получал ссылки на модели в сцене.
- [x] `WorldSetupEditor` теперь явно сохраняет в создаваемом Player все три модели обеих станций и проверяет исходные GLB до генерации сцены. `PlayerInventory.CreateStationVisual` создаёт общую иерархию рендереров, отключает модельные коллайдеры, нормализует масштаб и устанавливает `LODGroup` с порогами 0.12/0.035/0.008. Сохранена совместимость с ранее назначенной одиночной моделью.
- [x] В меню `Island Survival/Проверить подбор в LAN` подключена проверка наличия рендереров и сборки обеих LOD-групп с проверкой числа уровней и порогов.
- [x] Статическая проверка Python подтвердила баланс скобок/директив трёх изменённых C#-файлов и связность сериализации моделей, создания LOD-групп и редакторской проверки. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Меню проверок, компиляция, генерация сцены, переходы LOD в камере и производительность на iOS/Android не проверены.

Ограничения. Ссылки на модели сериализуются при новой генерации острова; ранее сохранённые сцены требуют пересоздания генератором, чтобы получить эти ссылки. Проверка меню создаёт объекты в Editor и не заменяет просмотр переходов LOD в Unity.

Следующая задача — открыть Unity, выполнить `Island Survival/Проверить подбор в LAN` и пересоздать остров, чтобы проверить LOD обеих станций на дальних и ближних дистанциях; затем продолжить оставшиеся части LOD, pooling и потоковой загрузки из пункта 15 roadmap.

## 2026-12-15 — Пул мировых стопок предметов

- [x] По пункту 15 ROADMAP выбран runtime-подблок pooling. Изучены `DroppedItem.Spawn`, обычный подбор, применение серверного остатка и истечение стопок; LAN-компенсация отказа записи отдельно создаёт и откатывает временный объект.
- [x] `DroppedItem` теперь повторно использует до 64 объектов после обычного подбора, обнуления авторитетного остатка или истечения срока. Сбрасываются позиция, поворот, масштаб, скорость Rigidbody и все идентификаторы/содержимое стопки. Объект не может быть выдан повторно до следующего кадра, а неактивный запас уничтожается при смене активной сцены. Переполнение пула уничтожает объект.
- [x] Режим Editor вне Play Mode сохраняет немедленное уничтожение для изоляции существующих редакторских сценариев. Путь компенсации неуспешной LAN-записи оставлен с прямым уничтожением временного остатка.
- [x] Проверены все вызывающие `Spawn` и `ApplyWorldCount`, пути завершения стопки, сброс состояния физики и работа в редакторском режиме; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и Play Mode-проверки повторного использования/смены сцены не выполнялись; работа физики и визуала стопок на iOS/Android не проверена.

Ограничения. Пул относится только к мировым стопкам предметов и ограничен 64 объектами. LAN-ветка компенсации отказа записи специально не возвращает временный объект в пул. LOD растительности и камней уже создаются в `IslandEnvironment`, но их Unity-переходы не проверены; потоковая загрузка игровых объектов и профилирование остаются открытыми.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, затем в Play Mode проверить серию выбросов/подборов, частичный остаток, истечение, смену сцены и LAN-повтор после отказа записи. После этого продолжить потоковую загрузку объектов и контроль количества объектов из пункта 15 ROADMAP.

## 2026-12-15 — Бюджет потоковой генерации травы

- [x] По пункту 15 ROADMAP продолжена потоковая отрисовка травы. Проверены `IslandGrass.LateUpdate`, генерация матриц плитки и удаление плиток вне радиуса.
- [x] Генерация новых плиток ограничена двумя за кадр. Очередь сортируется по расстоянию от игрока, чтобы ближайшее окружение загружалось раньше дальнего; смена центра пересчитывает очередь, смена качества сбрасывает патчи и очередь.
- [x] В `CheckGrassStreaming` добавлены статические сценарии бюджета 0/1/25 плиток и приоритета ближних координат. Существующее меню LAN уже вызывает этот сценарий.
- [x] Проверены связи очереди с переходом плитки и качеством, предел генерации за кадр, баланс скобок/скобочных пар и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню проверок не запускались; кадровые пики, задержку заполнения радиуса, визуальное всплытие травы и производительность на iOS/Android не проверяли.

Ограничения. Лимит фиксирован двумя плитками за кадр для всех уровней качества и устройств; оптимальное значение нужно подтвердить профилированием в Unity. Очередь отменяется при переходе центра плитки, поэтому быстрое движение может отложить генерацию дальних плиток.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем проверить потоковую генерацию при ходьбе и беге у центра и границ terrain на iOS/Android; после этого продолжить контроль памяти, текстур и количества объектов из пункта 15 ROADMAP.

## 2026-12-15 — Очистка реестра потоковой видимости окружения

- [x] Изучен `IslandObjectVisibility` и путь истощения `ResourceNode`: неактивные игровые корни оставались в списке и продолжали занимать циклический бюджет обновления.
- [x] Реестр теперь хранит корень каждой группы и удаляет уничтоженные/неактивные корни при обходе. Удаление выполняется заменой последним элементом, синхронно обновляет список видимости и курсор, не создавая временные коллекции.
- [x] В `CheckVisibilityBudget` добавлены проверки удаления первого, среднего и последнего элемента, корректности списка и отказа для недопустимого индекса. Проверка уже вызывается общим меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статическая проверка Python подтвердила парность delimiters и директив C#, а также три случая swap-remove; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и меню проверок не запускались; очистка в Play Mode и влияние на кадры/CPU на iOS и Android не измерялись.

Ограничения. Удаление из реестра выполняется при следующем циклическом посещении записи, не более чем через полный обход списка. Корень с неактивным родителем также считается неактивным; повторная активация такого объекта требует повторной регистрации, а текущие узлы ресурсов не реактивируются без нового создания.

Следующая задача — открыть Unity и выполнить полное меню `Island Survival/Проверить подбор в LAN`; в Play Mode истощить и восстановить узлы ресурсов и проверить отсутствие визуальных изменений у активных корней. Затем профилировать CPU/GPU и память потоковой видимости и травы на целевых мобильных устройствах.

## 2026-12-15 — Ограничение временной памяти генерации terrain alphamap

- [x] По пункту 15 ROADMAP выбран блок контроля памяти генератора окружения. Проверены `IslandEnvironment.Generate`, разрешение alphamap и вызов меню editor-проверок.
- [x] Расчёт весов трёх слоёв alphamap выполняется блоками 64×64 при прежнем разрешении 512×512 и той же формуле окраски. Вместо единственного массива около 3 МиБ одновременно создаётся временный массив 48 КиБ; каждый блок записывается через `TerrainData.SetAlphamaps` с соответствующим смещением.
- [x] Добавлена проверка числа блоков, неполной границы, нулевого разрешения и расчёта временной памяти. Проверка запускается в полном editor-меню LAN и перед генерацией мира.
- [x] Статически проверены диапазоны индексов/координат, кратность профиля 512/64, подключения проверки и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция, вызовы `SetAlphamaps` в Unity и визуальное совпадение окраски terrain не проверялись.

Ограничения. Снижен только пик временной памяти массива alphamap; данные TerrainData и итоговый размер текстур terrain не уменьшены. Генератор теперь делает 64 вызова `SetAlphamaps`, их время и поведение на устройстве требуют проверки в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, затем пересоздать остров в Unity и сравнить окраску стыков блоков, время генерации и потребление памяти; после этого продолжить контроль текстур и количества объектов из пункта 15 ROADMAP.

## 2026-12-15 — Повторное использование текстур материалов построек

- [x] По пункту 15 ROADMAP выбран законченный подблок контроля текстурной памяти. Изучены `BuildingMaterials.Apply` и шесть вызовов из `HouseBuilder.Start`: при создании каждого игрока заново генерировались albedo и normal 256×256, хотя часть уровней и оттенков повторяется; текстуры не освобождались при уходе сцены.
- [x] Добавлен общий статический кэш пар текстур по уровню и точному исходному оттенку. Повторный `HouseBuilder` переиспользует готовые текстуры; шейдерные параметры материала и существующая генерация изображения сохранены. Количество ключей ограничено используемыми уровнями/оттенками, а не количеством созданных игроков.
- [x] Добавлена editor-проверка равенства одинакового ключа и разделения ключей разных уровней/оттенков; подключена к существующему `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статически проверены реальные вызовы `BuildingMaterials.Apply`, получение tint до его сброса, связывание кэшированных текстур с материалами, область видимости editor-проверки и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и меню editor-проверок не запускались; визуальную эквивалентность материалов и потребление памяти на iOS/Android не измеряли.

Ограничения. Кэш намеренно удерживает созданные текстуры между сменами сцен, чтобы исключить повторную генерацию и churn памяти. Сейчас число наборов мало и определяется фиксированными оттенками/уровнями `HouseBuilder`; последующее расширение материалов потребует пересмотра бюджета кэша. Статические проверки не подтверждают фактическое повторное использование Unity-объектов во время исполнения.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить материалы построек/повторный вход в сцену; затем продолжить контроль памяти и количества объектов из пункта 15 ROADMAP.
# 2026-12-15 — Проверка LOD окружения

- [x] Изучены генератор `IslandEnvironment`, импортированные GLB сосен/камней и меню editor-проверок. LOD-сценарии создавали три уровня, но до генерации не требовали наличия моделей, а собранные группы не проверялись на число рендереров и пороги переключения.
- [x] `IslandEnvironment.Generate` теперь проверяет шесть импортированных моделей LOD до создания окружения. Добавлена валидация собранных LODGroup сосны и камня; сценарий меню собирает оба prefab и проверяет их структуру, удаляя временные prefab после проверки.
- [x] Проверка подключена к `Island Survival/Проверить подбор в LAN`; ROADMAP обновлён. Статически сверены пути GLB и `.meta`, пороги с генератором, вызовы проверки после `SetLODs`, баланс скобок/скобочных пар; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Меню editor-проверок, импорт моделей, генерация prefab и фактические переходы LOD не запускались; визуал и производительность на iOS/Android не проверены.

Ограничения. Проверка валидирует наличие импортированных GLB с рендерерами и собранные LODGroup, но не сравнивает геометрию уровней между собой и не измеряет draw calls или GPU-время. Создание/удаление временных prefab в меню редактора требует фактического запуска в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку LOD окружения, затем сгенерировать остров в Unity и проверить переходы LOD сосен и камней на ближней/дальней дистанции; после этого продолжить задачи 15 по контролю объектов и потоковой загрузке.

## 2026-12-15 — Проверка LOD окружения

- [x] Изучены генератор `IslandEnvironment`, импортированные GLB сосен/камней и меню editor-проверок. LOD-сценарии создавали три уровня, но до генерации не требовали наличия моделей, а собранные группы не проверялись на число рендереров и пороги переключения.
- [x] `IslandEnvironment.Generate` теперь проверяет шесть импортированных моделей LOD до создания окружения. Добавлена валидация собранных LODGroup сосны и камня; сценарий меню собирает оба prefab и проверяет их структуру, удаляя временные prefab после проверки.
- [x] Проверка подключена к `Island Survival/Проверить подбор в LAN`; ROADMAP обновлён. Статически сверены пути GLB и `.meta`, пороги с генератором, вызовы проверки после `SetLODs`, баланс скобок/скобочных пар; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Меню editor-проверок, импорт моделей, генерация prefab и фактические переходы LOD не запускались; визуал и производительность на iOS/Android не проверены.

Ограничения. Проверка валидирует наличие импортированных GLB с рендерерами и собранные LODGroup, но не сравнивает геометрию уровней между собой и не измеряет draw calls или GPU-время. Создание/удаление временных prefab в меню редактора требует фактического запуска в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку LOD окружения, затем сгенерировать остров в Unity и проверить переходы LOD сосен и камней на ближней/дальней дистанции; после этого продолжить задачи 15 по контролю объектов и потоковой загрузке.
# 2026-12-15 — Потоковая видимость объектов окружения

- [x] В пункте 15 выбран автономный подблок контроля количества отрисовываемых объектов. Изучены генератор окружения, LOD-префабы, `ResourceNode`, сохранение ресурсов и вызов общего меню редакторских проверок.
- [x] Добавлен `IslandObjectVisibility`: сосны, камни и железные узлы регистрируются в компоненте окружения; расстояние до игрока определяет видимость с учётом качества графики (70/110/150 м). Обновление ограничено 128 объектами за интервал 0,25 с. Деактивируется только `LODGroup` или renderer; корневые игровые объекты и коллайдеры остаются доступны для добычи, сетевой синхронизации и восстановления сохранения.
- [x] Добавлена редакторская проверка бюджета обновления и диапазонов качества, подключённая к `Island Survival/Проверить подбор в LAN`; создан Unity `.meta`. Проверены вызовы регистрации для импортированных и прототипных деревьев, импортированных/сгенерированных камней и сохранение активного корня ресурса.
- [x] `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и меню проверок не запускались; взаимодействие LODGroup с дистанционной видимостью, визуальные переходы, CPU/GPU и производительность на iOS/Android не измерялись.

Ограничения. Лимит в 128 объектов и радиусы требуют профилирования в Unity. Регистрация хранит ссылки на renderers объектов сгенерированной сцены; при уничтожении всей сцены ссылки освобождаются вместе с компонентом. Геймплейные узлы и физические коллайдеры намеренно остаются загруженными, поэтому блок уменьшает только работу отрисовки, а не количество объектов/коллайдеров в памяти.

Следующая задача — открыть Unity и выполнить полное меню `Island Survival/Проверить подбор в LAN`; в Play Mode проверить добычу ресурсов рядом с игроком и на границе радиуса, смену уровня графики и переходы LOD. Затем продолжить оставшиеся пункты 15 по профилированию CPU/GPU и памяти.

## 2026-12-15 — Ограничение аллокаций потоковой травы

- [x] По пункту 15 проверен жизненный цикл `IslandGrass`: генерация каждого патча создавала временный `List<Matrix4x4>`, затем копировала его через `ToArray`; перемещение игрока постоянно пересоздавало матрицы для новых плиток.
- [x] Генерация пишет экземпляры напрямую в массив фиксированной максимальной ёмкости для текущего качества, а `GrassPatch` хранит число заполненных матриц отдельно. Рендер копирует и отправляет только заполненный диапазон; промежуточные список, копия `ToArray` и shrink-массив устранены.
- [x] `CheckGrassStreaming` расширена проверками ёмкости, байтов на плитку, обрезания количества и максимального resident-бюджета: 57 600 / 815 360 / 1 762 560 байт для низкого/среднего/высокого качества. Сценарий уже подключён к общему меню LAN.
- [x] Статические проверки подтвердили единственный путь генерации через выходной буфер, отсутствие промежуточного списка/`ToArray`, рассчитанные бюджеты и баланс скобок; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и меню editor-проверок не запускались; GC Alloc, время генерации, визуальная плотность и работа DrawMeshInstanced не измерены.

Ограничения. Расчёт учитывает только массивы матриц патчей; не включает managed-объекты патчей, словарь, очереди, `drawBatch`, меш и материал. При каждом новом патче массив выделяется один раз, но переиспользуется до удаления плитки; поведение при движении и смене качества требует профилирования в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем в Unity Profiler измерить GC Alloc и генерацию при ходьбе/беге для трёх уровней графики; на iOS и Android сверить FPS, память и визуальную плотность у границ terrain.

# 2026-12-15 — Атомарная сортировка инвентаря

- [x] По пункту 06 ROADMAP выбран незавершённый блок сортировки. Проверены массивы профиля на 30 слотов, выделение первых шести быстрых слотов, UI панель и уже существующие операции переноса/разделения с сохранением.
- [x] Добавлена стабильная сортировка 24 основных слотов по типу предмета. Быстрые слоты остаются на месте; пустые слоты очищаются; количество предметов и прочность инструментов сохраняются. Результат записывается одной операцией `SaveNow`, при отказе или исключении восстанавливаются все три массива. Успешная сортировка сбрасывает выбор слота для переноса.
- [x] В инвентарь добавлена русская кнопка «Сортировать». Добавлен сценарий редакторской проверки отказа/исключения/повтора, сохранности быстрых слотов, порядка типов, прочности и общего количества; сценарий подключён к меню проверки LAN. ROADMAP обновлён.
- [x] Сверены сигнатура `SaveNow`, защита `CanEditLocalStorage`, границы массивов 6–29 и координаты трёх кнопок панели. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и редакторское меню не запускались; сохранение на диск и удобство кнопки на устройствах не проверены.

Ограничения. Сортировка меняет только основные слоты и упорядочивает типы в порядке enum `ResourceKind`; она не объединяет стопки и не меняет быстрые слоты.

Следующая задача — реализовать быстрое перемещение предметов между инвентарём и открытым хранилищем с одной атомарной записью, частичным объединением, отказом/повтором и редакторской проверкой; затем выполнить полное меню проверок в Unity.

## 2026-12-15 — Имена контейнеров и быстрый перенос ресурсов

- [x] Выбран оставшийся подпункт 06 ROADMAP. Быстрый перенос выбранной стопки уже реализован; добавлены имена для ящика, сердца дома и печи. Поле ограничено 24 символами, пустое имя отклоняется. Имя меняется только после успешного SaveNow; при отказе восстанавливается прежнее имя.
- [x] Имена включены в StationRecord, локальные сохранения и сетевые снимки. Старые записи без имени получают русское имя по типу станции. В гостевом LAN поле редактирования скрыто; имя устанавливает локальный игрок или хост.
- [x] CheckStorageSave расширена проверкой захвата имени в снимок, JSON round-trip, ограничения длины и пустого ввода; сценарий уже вызывается общим меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Сверены сигнатура `SaveNow`, пути `CaptureStations`/`RestoreStations`, режим гостя LAN и вызов `CheckStorageSave` из общего меню. `git diff --check` прошёл. Unity Editor и C#-компиляторы недоступны; редакторский сценарий, восстановление из старого профиля и сетевое обновление имени не запускались.

Ограничения. Имена являются метаданными станции в существующем профиле и снимке мира; имя не меняет ключ станции (тип и позиция), поэтому переименование не создаёт дубликат и не меняет адресацию транзакций контейнера. Проверить поведение IMGUI поля на мобильной клавиатуре и LAN-синхронизацию нужно в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить переименование/повторный вход для ящика, сердца и печи, включая гостя и хоста в отдельной LAN-песочнице; затем продолжить оставшиеся незавершённые пункты раздела 06 ROADMAP.

## 2026-12-15 — Поиск рецептов крафта

- [x] По пункту 06 ROADMAP сверены очередь, выбор количества, отмена и интерфейс категорий: эти функции уже реализованы. Отсутствовал поиск рецептов.
- [x] Добавлен поиск по локализованному русскому названию с учётом регистра внутри выбранной категории. При изменении запроса пересчитывается только маленький кэшированный список результатов; выбор, страница и количество сбрасываются для исключения выбора рецепта, скрытого фильтром. Для пустого результата показывается русское сообщение.
- [x] Добавлена редакторская проверка всех рецептов, фильтра категории, нечувствительности к регистру, пустого результата и недопустимого номера категории; проверка подключена к меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статически сверены `ItemCatalog.Get(...).Name`, массивы категорий, использование отфильтрованных рецептов в выборе/отрисовке, расположение поля между вкладками и карточками; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и меню editor-проверок не запускались; ввод через экранную клавиатуру и интерфейс на устройствах не проверены.

Ограничения. Поиск выполняет подстрочное сравнение только с русским отображаемым названием предмета. Идентификаторы и названия на английском не индексируются; каталог мал и поиск кэшируется до изменения строки/категории.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, включая `CheckCraftSearch`, и проверить ввод/очистку запроса экранной клавиатурой на iOS и Android; затем продолжить незавершённые пункты раздела 06 ROADMAP.

## 2026-12-15 — Повторная оценка потоковой видимости при смене качества

- [x] В пункте 15 проверен ограниченный обход реестра `IslandObjectVisibility`. При смене уровня графики ранее обработанная часть острова сохраняла видимость по старому радиусу до полного цикла (тысячи объектов); `Register` также не защищал один корень от повторной регистрации.
- [x] При изменении настройки курсор обхода сбрасывается, сохраняя лимит 128 объектов за интервал 0,25 с. Повторная регистрация того же `GameObject` игнорируется. Добавлена проверка перезапуска курсора, уникальности реестра и наличия/активности коллайдера; проверка уже подключена к общему меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статически сверены порядок проверки качества до вычисления пакета, сохранение прежнего бюджета и отсутствие изменений корней/коллайдеров в `Register`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и меню editor-проверок не запускались; смена качества в Play Mode и частота обработки на устройстве не проверены.

Ограничения. Изменение ускоряет применение нового радиуса, но полный обход всё ещё занимает несколько интервалов для большого мира. Точные значения 70/110/150 м и бюджет требуют проверки визуального поведения и профилирования на мобильных устройствах.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, затем в Play Mode переключить все три уровня графики при нахождении у границы радиуса и убедиться, что объекты обновляются пакетами без потери добычи; после проверки продолжить профилирование памяти и CPU/GPU по пункту 15.

## 2026-12-15 — Ограничение памяти реестра видимости окружения

- [x] Продолжен пункт 15 ROADMAP о контроле памяти и количества объектов. `IslandObjectVisibility.Register` ранее хранил каждый корень и массивы Renderer без верхней границы; добавлен предел в 8192 визуально управляемых корня. Повторный корень отбрасывается до проверки лимита.
- [x] При переполнении корень не включается в distance-managed обход и сохраняет авторскую отрисовку, активность и коллайдеры. Добавлена редакторская проверка заполнения лимита, повторного отказа и отсутствия вмешательства в объект сверх лимита; общий запуск проверки уже подключён к меню LAN.
- [x] Сверены фактические вызовы `Register` и поведение текущей видимости: реестр меняет только Renderer/LODGroup, игровые корни и коллайдеры остаются активными. Выполнены статические проверки структуры кода и `git diff --check`.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и editor-сценарий не запускались; память сцены, влияние лимита на реальных островах и производительность на iOS/Android не измерялись.

Ограничения. Лимит относится только к корням, которые уже переданы в реестр, и не ограничивает генерацию самой сцены. При достижении 8192 последующие объекты сохраняют исходную отрисовку и не получают дистанционное скрытие. Требуется подтвердить бюджет по фактическому числу деревьев и камней в Unity Profiler.

Следующая задача — выполнить `CheckVisibilityBudget` через меню LAN и в Unity измерить число корней, память и CPU обхода на максимальном острове; затем продолжить контроль памяти/объектов и профилирование CPU/GPU по пункту 15.

## 2026-12-15 — Безопасный fallback визуалов еды без GPU instancing

- [x] Изучены `IslandFoodSources.Generate`, `IslandFoodVisuals.Initialize`, `ResourceNode` и пути добычи. На устройствах без instancing создавался отдельный primitive GameObject для каждой декоративной листвы, ягоды и источника воды (до 2 340 объектов), хотя игровые узлы и коллайдеры уже существуют отдельно.
- [x] При отсутствии instancing компонент визуалов теперь отключает только декоративный рендеринг до создания мешей и материалов. Удалено создание fallback-объектов; игровые узлы, запасы и коллайдеры остаются без изменений. В `CheckInstanceBatches` добавлена проверка, что отказ визуального backend не отключает `ResourceNode` или его коллайдер.
- [x] Проверены реальный вызов генерации, порядок проверки возможностей до создания графических ресурсов, сохранение исходных узлов/коллайдеров и подключение `CheckInstanceBatches` к меню редактора. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. Компиляция и editor-проверка не запускались; поддержка устройств без instancing и внешний вид декора на них не проверены.

Ограничения. На устройствах без GPU instancing декор ягодных кустов и источников воды не отображается; сбор ресурсов остаётся доступен. Этот путь выбран вместо тысяч fallback-объектов из-за ограничений мобильной памяти/CPU. Для визуальной совместимости нужен отдельный оптимизированный mesh batching backend.

Блокировки, обнаруженные при выборе следующего roadmap-блока: рюкзаки требуют миграции фиксированных 30-слотовых профилей/сетевых снимков и модели экипировки; серверный журнал боевых операций требует исходников и контракта backend, которых нет в репозитории. Полноценные иконки требуют финальных визуальных ассетов; проект уже ищет `Resources/IslandUI/Items/<id>`, но соответствующая папка отсутствует, а roadmap запрещает подменять отсутствующие финальные модели.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckInstanceBatches`, в Unity и проверить визуалы ягод/воды на поддерживаемом устройстве; затем согласовать контракт и миграцию профиля для рюкзаков или получить доступ к backend для серверного профиля участника.
# 2026-12-15 — Повторное использование batch-буферов пищевых визуалов

- [x] По пункту 15 проверен `IslandFoodVisuals`: после добавления состояния `ResourceNode` буферы визуалов перестраиваются один раз, но до этого проверки повторных аллокаций не было. Перестройка создаёт агрегирующие массивы матриц и массивы пакетов.
- [x] В существующий `CheckInstanceBatches` добавлена регрессионная проверка: два стабильных кадра не запускают перестройку, выключение узла вызывает её ровно один раз и освобождает его визуальные экземпляры, последующий кадр повторной перестройки не запускает. Общий вызов проверки уже подключён к меню LAN.
- [x] Проверены реальные пути `Initialize` → `RebuildBatches` → `LateUpdate`, сохранение отдельного состояния узла и вызов меню. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция и editor-меню не запускались; GC Alloc, FPS и память на устройствах не измерялись.

Ограничения. Проверка счётчика подтверждает, что массивы пакетов не перестраиваются в неизменном состоянии, но не измеряет байты GC Alloc и время `Graphics.DrawMeshInstanced`; нужны Unity Profiler и целевые устройства.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckInstanceBatches`, в Unity; в Profiler измерить GC Alloc и время отрисовки при стабильных источниках и истощении/восстановлении, затем проверить визуалы ягод и воды на iOS и Android.

# 2026-12-15 — Проверка исследовательского стола и кузницы

- [x] По следующему незавершённому блоку раздела 06 сверены реальные модели и зависимости: для исследовательского стола и кузницы присутствуют все LOD0–LOD2 GLB; `WorldSetupEditor` назначает их игроку, `PlayerInventory` размещает/сохраняет станции, исследование требует радиуса стола, а рецепты `CraftStation.Forge` требуют радиуса кузницы.
- [x] В существующие редакторские проверки добавлены сценарии отказа исследования за пределами радиуса стола и отказа кузницы за пределами её радиуса. Проверка кузницы дополнительно проверяет откат материалов/очереди при отказе записи и успешный повтор постановки оружейного рецепта.
- [x] Сценарии вызываются из уже подключённых `CheckResearchSave` и `CheckCraftAndWearSave`; новый пункт ROADMAP отмечен завершённым по реализации и проверкам.
- [ ] Unity Editor и C#-компиляторы недоступны. Новые редакторские сценарии и полное меню проверок не запускались; расстояния и взаимодействие станций не проверены в Play Mode или на устройствах.

Ограничения. Проверки редактора охватывают локальный режим; LAN авторитетность хоста и физическое размещение в сцене остаются предметом существующих LAN/Unity-проверок.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая новые проверки станций и `CheckInstanceBatches`, в Unity; затем проверить размещение и доступ к исследованиям/кузнице в Play Mode и на двух LAN-устройствах.

# 2026-12-15 — Расширяемые ящики хранения

- [x] По следующему незавершённому пункту 06 ROADMAP реализована вместимость деревянного ящика 12/30/48 слотов. Улучшение стоит 30 дерева и 15 камня для 30 слотов, затем 60 дерева и 30 камня для 48.
- [x] Улучшение списывает материалы и меняет массивы контейнера до одной записи профиля; отказ/исключение возвращает прежние массивы, предметы и прочность. Хост LAN также проверяет, что полный снимок станций останется в лимите перед записью. Гость видит вместимость из сетевого снимка, но не может менять её.
- [x] Существующие слоты и их идентификаторы сохраняются при расширении. Загрузка принимает только размеры 12/30/48, старый размер 12 сохраняется без миграции. Для больших контейнеров добавлена навигация страницами по 12 слотов.
- [x] В `CheckStorageSave` добавлены сценарии отказа и повтора двух уровней расширения, проверки списания и JSON round-trip вместимости; проверка вызывается существующим меню редактора. В статическом сценарии проверок также проверяются допустимые уровни размера.
- [x] Прослежены пути `CaptureStations`/`RestoreStations`, `NetworkStations`/`ApplyNetworkStations`, отправка изменений станций, обработка касаний и вызов общего меню. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; профиль/перезапуск и LAN на двух устройствах не проверены.

Ограничения. Вместимость растёт только у деревянного ящика; сердце дома остаётся на 20 слотах, печь — на 4 закреплённых слотах. Визуальная раскладка страниц и читаемость кнопки стоимости требуют проверки в Unity на телефонах. Изменение размера хостового снимка может упереться в общий лимит 120000 байт; в таком случае улучшение отклоняется до списания материалов.

Следующая задача — запустить полное меню `Island Survival/Проверить подбор в LAN`, включая сценарии `CheckStorageSave`, затем проверить сохранение/повторный вход и расширение ящика до 30/48 слотов в Unity и синхронизацию с гостем на двух устройствах.

# 2026-12-15 — Переименование контейнеров и быстрый перенос

- [x] По следующему незавершённому пункту 06 ROADMAP сверены `PlayerInventory.Storage.cs`, снимки станций и сетевые операции: ящик, сердце дома и печь сохраняют имя в профиле/снимке; гость отображает имя только для чтения. Быстрый перенос объединяет совместимые стопки перед свободными слотами, сохраняет частичный остаток и откатывает обе стороны при отказе записи. В LAN перенос использует резерв одного слота и авторитетное подтверждение хоста.
- [x] Проверен существующий `CheckStorageSave`: сценарии проверяют сериализацию имени, ограничение имени 24 символами, пустой ввод, атомарный отказ/повтор быстрого переноса, частичное объединение и ограничение закреплённых слотов печи. Отдельная новая проверка не нужна; меню запускается через общий пункт проверки LAN.
- [x] Статически прослежены `OpenStorage` → `DrawStorage`/`StorageTouch` → `SaveActiveContainerName`, `CaptureStations`/`RestoreStations`, гостевая обработка имени и `QuickTransferToStorageNetwork`; `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны. `CheckStorageSave`, компиляция, сохранение после перезапуска и LAN на двух устройствах не запускались.

Ограничения. Следующий функциональный пункт 06 — тайник на 6 слотов; подходящей модели в `Assets/_Game` не найдено. Для его полноценного визуально связанного размещения требуется исходный ассет/согласованный способ моделирования. Пункт «Костер, печь и переработка ресурсов» также требует сцены и визуальной проверки в Unity; имеющаяся печь уже реализует плавку, но костра в актуальном коде нет.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckStorageSave`, проверить имена и быстрый перенос после перезапуска и на двух LAN-устройствах; затем получить модель тайника и реализовать 6-слотовое хранилище с сохранением/сетевой синхронизацией либо продолжить следующий доступный пункт ROADMAP.

# 2026-12-15 — Регрессионная проверка пула мировых стопок

- [x] Поиск следующего доступного блока: тайник требует отсутствующую модель, а костер и новые рецепты переработки отсутствуют в проекте; не создавал неподтверждённую визуальную заглушку. Продолжен автономный подпункт 15: текущий `DroppedItem` уже переиспользует объекты, но не проверял полный жизненный цикл пула.
- [x] Добавлен `CheckPoolLifecycle`: проверяет возврат пустой стопки, запрет повторного использования в тот же кадр, обновление вида/количества/прочности/ID при повторном использовании и верхнюю границу 64 pooled-объекта. Проверка изолирует статическую очередь и восстанавливает её исходное содержимое.
- [x] Подключено к существующему меню `Island Survival/Проверить подбор в LAN`. Прослежены пути `ApplyWorldCount` → `ReturnToPool` → `TakePooledObject` → `Spawn`; проверено, что сцена продолжает очищать пул через существующий callback. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и меню editor-проверок не запускались; смена сцен и реальное повторное использование в Play Mode не проверены.

Ограничения. Проверка жизненного цикла выполняется только в Unity Editor. Она не измеряет GC Alloc, CPU или память на iOS/Android; проверка уничтожения при переполнении Unity завершает отложенно в Play Mode и здесь не подтверждалась.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, включая `CheckPoolLifecycle`, затем проверить подбор/истечение стопок, переиспользование после следующего кадра, переполнение пула и очистку при смене сцены; после этого получить исходную модель тайника и реализовать его сохранение/сетевую синхронизацию либо согласовать полноценный блок костра и рецептов переработки.
# 2026-12-15 — Атомарное сохранение тика выживания

- [x] Выбран доступный подпункт 05: обычный тик голода, жажды и кровотечения ранее менял виталы только в памяти, тогда как профиль сохранял их при других транзакциях/выходе.
- [x] `SurvivalVitals` теперь staged-рассчитывает голод, жажду и урон истощения/кровотечения и с интервалом до пяти секунд сохраняет профиль. При отказе записи значения тика откатываются и повтор записи планируется через секунду; существующий LAN combat receipt не изменён.
- [x] Добавлена editor-проверка отказа и успешного повтора с проверкой однократного изменения чисел. Подключена к общему меню проверок и сетевому аудитору.
- [x] Статически прослежены `SurvivalVitals.Update` → `TickSurvival` → `PlayerInventory.SaveVitalsTick` → `SaveNow`, готовность профиля и editor override. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция и editor-сценарий не запускались; профиль после перезапуска и работа на устройствах не проверены.

Ограничения. Локальное сохранение виталов выполняется периодически, а не на каждом кадре; при отказе профиля тик откатывается. Авторитетные серверные виталы отдельного гостевого профиля LAN остаются заблокированы отсутствием серверного профиля участника.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckSurvivalTickSave`, затем проверить сохранение виталов после перезапуска профиля; после этого продолжить следующий доступный блок раздела 05.
# 2026-12-15 — Атомарное сохранение ранений и лечения

- [x] По следующему доступному подпункту раздела 05 прослежены источники урона (`PlayerController` при падении, `HouseBuilder`/`SandboxNetwork` при взрывах), виталы, бинт и сохранение профиля. Ранение меняло здоровье и кровотечение только в памяти до очередного тика.
- [x] `SurvivalVitals.Damage` теперь staged-меняет здоровье и кровотечение и сохраняет их одной немедленной записью профиля; при отказе оба значения откатываются. Периодическое сохранение тика остаётся отдельным путём и сохраняет прежнюю частоту.
- [x] Добавлена editor-проверка отказа и успешного повтора ранения; она подключена к существующему меню `Island Survival/Проверить подбор в LAN`. Бинт уже списывается атомарно с лечением через существующий `CommitConsumable`; его поведение не дублировалось. Проверены реальные вызовы `Damage`, `SaveVitalsTick` и `SaveNow`.
- [x] `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют: компиляция и editor-проверки не запускались; сохранение после перезапуска, падение и взрыв не проверялись в Play Mode или на устройствах.

Ограничения. Авторитетные серверные виталы гостя LAN по-прежнему заблокированы отсутствием устойчивого серверного профиля участника. Изменение проверено только статически.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку ранения, в Unity; затем проверить отказ/повтор ранений и использование бинта после перезапуска профиля в Play Mode и на двух LAN-устройствах. После этого продолжить следующий доступный подпункт раздела 05.

# 2026-12-15 — Проверка доступных следующих блоков

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и актуальные исходники на `feature/unity-migration`. Рабочее дерево до правки журнала было чистым.
- [x] Проверен следующий пункт 05: авторитетное употребление ягод, воды и бинта гостем требует устойчивого серверного профиля участника; такой backend-контракт и исходники в репозитории отсутствуют. Проверено наличие Unity и компиляторов (`Unity`, `dotnet`, `csc`, `mcs`) — команды недоступны.
- [x] Проверен пункт 06: тайник и костер не имеют исходных моделей в `Assets/_Game/Models`; не создавал визуальные заглушки. Проверен пункт смерти: `DropOnDeath` уже атомарно сохраняет потерю инвентаря до появления отдельных мировых стопок, поэтому тело/мешок требует отдельного дизайна срока жизни и права на подбор, чтобы не дублировать существующие стопки.
- [x] Проверен пункт 15: существующие проверки уже покрывают бюджет реестра видимости, LOD, instancing, потоковую траву и pooling. Замер CPU/GPU/GC Alloc и сетевого трафика требует Unity Profiler/устройств и не может быть заменён статическим анализом.
- [x] `git diff --check` выполнен; код и `ROADMAP.md` не изменялись. Новая запись фиксирует блокировки и следующий конкретный шаг.
- [ ] Unity Editor, C#-компиляторы, backend исходники и недостающие модели недоступны; editor-/PlayMode-, LAN- и device-проверки не выполнялись.

Ограничения. Полноценный следующий механический блок нельзя реализовать без серверного контракта для профиля участника; визуально связанные тайник и костер нельзя завершить без исходных моделей. Unity-проверки и профилирование остаются непроверенными.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку ранения и `CheckStorageSave`, в Unity; затем проверить сохранение после перезапуска и LAN на двух устройствах. Для продолжения новых функций получить серверный контракт/исходники профиля участника и исходные модели тайника/костра; после этого вернуться к соответствующим пунктам ROADMAP.
# 2026-12-15 — Координаты мобильного ввода в безопасной области

- [x] По следующему доступному подпункту раздела 03 проверен реальный путь `MobileControls.Update`: экранные кнопки уже использовали `Screen.safeArea`, но выбор половины экрана для движения/обзора использовал полную ширину, а касание в системном inset могло начать игровой жест.
- [x] Добавлена классификация касания относительно центра safe area с проверкой принадлежности прямоугольнику. В `Update` касания вне области после передачи UI-обработчикам игнорируются; игровые кнопки и движение/обзор используют согласованную геометрию.
- [x] Расширен `CheckMobileInputValidation`: обе раскладки, граница центра, области вне inset и пустая safe area. Проверены реальные вызовы `HandleTouch`, `Jump`, `Gather`, `SetMove` и `AddLook`.
- [x] Обновлён статус подпункта мобильного управления в `ROADMAP.md`.
- [ ] `git diff --check` и статическая сверка исходников выполнены; Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют, поэтому компиляция и запуск editor-проверки не выполнялись. Устройства и Play Mode не проверялись.

Ограничения. Изменение исправляет геометрию сенсорных жестов статически; поведение при реальных вырезах/повороте устройства и конкуренции системных жестов требует проверки в Unity на телефонах.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckMobileInputValidation`, затем проверить мобильные раскладки и касания у границ safe area на iOS и Android. После этого продолжить следующий доступный независимый подпункт roadmap.

# 2026-12-15 — Сверка GLB-ассетов и LOD-проверок

- [x] Повторно прочитаны инструкции, дорожная карта, журнал, история Git и актуальные исходники на `feature/unity-migration`; дерево до этой записи было чистым.
- [x] Выбран оставшийся технический подпункт проверки моделей/LOD. Сопоставлены ссылки `WorldSetupEditor` и `IslandEnvironment` с файлами: все шесть GLB ресурсов/сосен и два инструмента имеют `.meta`; у шести GLB станций sidecar отсутствует. Три shader-файла также не имеют `.meta`.
- [x] Прослежено, что общее editor-меню вызывает проверки LOD камней, сосен, исследовательского стола и кузницы, включая наличие модели и Renderer; генератор сцены выполняет эти проверки до создания острова. Существующие LOD-пути согласуются с именами файлов.
- [x] Обновлён статус ROADMAP: исходники и ссылки сверены; создание GUID sidecar-файлов и импорт оставлены Unity Editor. `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Импорт GLB/shader, создание метаданных, компиляция, editor-меню и визуальная проверка LOD не выполнялись.

Ограничения. Не создавал `.meta` вручную: Unity должна назначить GUID и зарегистрировать импортер GLB из установленного `com.unity.cloud.gltfast`. Проверка исходников не подтверждает корректность фактического импорта и визуальных порогов LOD.

Следующая задача — открыть проект в Unity, импортировать шесть GLB станций и три shader-файла, выполнить `Island Survival/Проверить подбор в LAN` и генерацию острова; подтвердить создание `.meta`, прохождение LOD-сценариев и визуальное переключение на устройстве. После снятия этой блокировки вернуться к следующему незавершённому независимому блоку ROADMAP.

- [x] Выбран независимый подпункт 15 после сверки блокировок ближайших пунктов: гостевой LAN-профиль требует backend-контракт, тайник — отсутствующую модель, а Unity-проверки из журнала недоступны в текущей среде.
- [x] В `IslandGrass` заменены временные списки `pending`/`candidates` на фиксированный буфер до 81 ключа и курсор. При смене центра/качества очередь сбрасывается, кандидаты вставляются в порядке расстояния с row-major разрешением равенств; за кадр по-прежнему генерируется не более двух ближайших плиток.
- [x] Добавлены editor-проверки размера буфера, стабильного порядка, исчерпания курсора и отказа переполнения; существующая `CheckGrassStreaming` уже подключена к общему меню проверок.
- [x] Проверены пути смены центра/качества → заполнение очереди → генерация, отсутствие `RemoveAt(0)` и временной сортируемой коллекции; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и `CheckGrassStreaming` не запускались; реальное потоковое поведение, GC Alloc и FPS на устройствах не проверены.

Ограничения. Вставка в отсортированный буфер может сдвинуть до 80 элементов, но происходит только при смене плитки центра, а потребление очереди не перемещает элементы. Замена устраняет временные списки и сдвиг очереди на каждом кадре; фактический выигрыш CPU/GC требует Unity Profiler.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем измерить GC Alloc и время генерации травы в Unity Profiler и проверить потоковую отрисовку на целевых iOS/Android устройствах. После снятия блокировки среды продолжить следующий доступный пункт ROADMAP.

# 2026-12-15 — Фиксированная очередь плиток потоковой травы

- [x] Выбран независимый подпункт 15 после сверки блокировок ближайших пунктов: гостевой LAN-профиль требует backend-контракт, тайник — отсутствующую модель, а Unity-проверки из журнала недоступны в текущей среде.
- [x] В `IslandGrass` заменены временные списки `pending`/`candidates` на фиксированный буфер до 81 ключа и курсор. При смене центра/качества очередь сбрасывается, кандидаты вставляются в порядке расстояния с row-major разрешением равенств; за кадр по-прежнему генерируется не более двух ближайших плиток.
- [x] Добавлены editor-проверки размера буфера, стабильного порядка, исчерпания курсора и отказа переполнения; существующая `CheckGrassStreaming` уже подключена к общему меню проверок.
- [x] Проверены пути смены центра/качества → заполнение очереди → генерация, отсутствие `RemoveAt(0)` и временной сортируемой коллекции; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и `CheckGrassStreaming` не запускались; реальное потоковое поведение, GC Alloc и FPS на устройствах не проверены.

Ограничения. Вставка в отсортированный буфер может сдвинуть до 80 элементов, но происходит только при смене плитки центра, а потребление очереди не перемещает элементы. Замена устраняет временные списки и сдвиг очереди на каждом кадре; фактический выигрыш CPU/GC требует Unity Profiler.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем измерить GC Alloc и время генерации травы в Unity Profiler и проверить потоковую отрисовку на целевых iOS/Android устройствах. После снятия блокировки среды продолжить следующий доступный пункт ROADMAP.

# 2026-12-15 — Safe area исследований и сетки крафта

# 2026-12-15 — Снижение временных выделений при взрывном уроне

- [x] Изучены инструкции, roadmap, журнал, история Git и реальные пути `HouseBuilder.DetonateRaid` и `RaidProjectile`. Выбран доступный подпункт контроля памяти: каждый взрыв ранее копировал список построек через `ToArray()`, а для каждой постройки получал массив коллайдеров.
- [x] Удалена копия списка: построенный список обходится с конца, поэтому `RemovePiece` может удалять текущий элемент без выделения массива и без нарушения обхода. Расчёт ближайшей дистанции коллайдеров выделен в метод, сохраняющий поведение включённых коллайдеров и бесконечную дистанцию при отсутствии таковых.
- [x] Добавлена editor-проверка расчёта ближайшей точки BoxCollider, игнорирования отключённого коллайдера и пустого списка; подключена к общему меню проверок. Обновлён статус подпункта в `ROADMAP.md`.
- [x] Статически сверены сигнатуры и вызовы `DetonateRaid`, `RemovePiece`, `ClosestColliderDistance`; `git diff --check` прошёл. Изменённый цикл сохраняет обратный обход и не выделяет копию `placed`.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-проверка не запускались; нагрузка взрывов, GC Alloc и CPU не измерялись в Unity Profiler или на устройствах.

Ограничения. Массив коллайдеров всё ещё запрашивается для каждой постройки при детонации, поскольку состав дочерних коллайдеров может меняться при обновлении визуалов. Устранена только временная копия списка; фактическое снижение GC Alloc и целесообразность кэширования коллайдеров требуют профилирования.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая новую проверку взрывной дистанции, в Unity; затем измерить `GC Alloc` и CPU `DetonateRaid` в профайлере на сцене с плотной застройкой и проверить взрыв на целевых устройствах.

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и реальные пути отрисовки/касания `PlayerInventory`. Выбран независимый подпункт технического аудита конфликтов UI: основная панель уже подчинялась safe area, но исследовательские карточки, поиск/категории/рецепты и очередь крафта использовали прямоугольники полного экрана.
- [x] Применён существующий `ScreenRect` к hit-test областям исследований и крафта, включая исследовательскую кнопку подтверждения, поле поиска, категории, карточки рецептов, управление количеством, создание, отмену и обе полосы очереди. Связанные подписи, изображения и панели также ограничены safe area; обработка касания использует те же свойства прямоугольников, что и отрисовка.
- [x] Добавлена `CheckResearchUiSafeArea` для всех этих интерактивных областей и подключена к меню `Island Survival/Проверить подбор в LAN`. Обновлён подпункт в `ROADMAP.md`.
- [x] Выполнены статическая сверка вызовов `HandleTouch`/`DrawResearch`/`DrawCraftGrid`, проверка наличия методов и константы `QueueLimit`, `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют: компиляция и editor-сценарий не запускались. Геометрия при реальных safe area, визуальное расположение на телефонах, масштабирование текста и поведение в Play Mode не проверены.

Ограничения. Прямоугольники подгоняются к текущей safe area независимо друг от друга; при очень узкой/малой области соседние элементы могут сблизиться. Проверка editor-метода требует запуска в Unity и проверяет экранную safe area редактора, а не физические вырезы устройств.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckResearchUiSafeArea`, затем проверить исследования и крафт при вырезах/системных inset на iOS и Android. После проверки продолжить следующий независимый подпункт раздела 03; схему слотов инвентаря не менять до проектирования обратимой миграции.

# 2026-12-15 — Safe area остального инвентаря и хранилищ

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и реальные пути `PlayerInventory.HandleTouch`, `DrawSandboxGrant`, `DrawStorage` и `DrawQueueStrip`. Выбран оставшийся доступный подпункт раздела 03 по конфликтам UI: часть hit-test и IMGUI прямоугольников слотов, экипировки, быстрых операций контейнера и панели выдачи не учитывала safe area.
- [x] Согласованы экранные области отображения и касания для слотов инвентаря, экипировки, разделения/выброса/сортировки, слотов хранилищ, страниц, переименования, быстрого переноса и управления печью. Подсказка подбора, панель/улучшение замка, панель выдачи песочницы и подпись выбранного задания крафта также ограничены safe area.
- [x] Расширена существующая `CheckResearchUiSafeArea`: она теперь проверяет интерактивную геометрию инвентаря, выдачи, контейнеров, замка и подбора наряду с исследованиями и крафтом. Пункт исправления конфликтов интерфейсов в `ROADMAP.md` отмечен выполненным на уровне исходников/editor-проверки.
- [x] `git diff --check` прошёл; статически проверены сигнатуры общей `ScreenRect`, использование соответствующих rect-свойств в `HandleTouch`/`StorageTouch` и существующий вызов проверки из `Island Survival/Проверить подбор в LAN`.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-проверка не запускались. Поведение при реальных вырезах, ориентации экрана, переполнении/сближении элементов и на устройствах iOS/Android не проверено.

Ограничения. Применяется существующая стратегия подгонки каждого прямоугольника к safe area; на очень малой области несколько элементов могут сблизиться. Фактическая компоновка и доступность касаний требуют запуска редакторского сценария и проверки на устройствах.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенную `CheckResearchUiSafeArea`, затем проверить инвентарь, хранилища и крафт при системных inset на iOS и Android. После проверки открыть проект в Unity и завершить импорт/проверку GLB станций и shader meta-файлов из раздела 03.
# 2026-12-15 — Проверка блокировки импорта моделей и shader

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и актуальные ссылки моделей станций. Рабочая ветка — `feature/unity-migration`, исходное дерево было чистым.
- [x] Сверено фактическое наличие шести GLB станций (`research_table_lod0–2`, `weapon_forge_lod0–2`) и трёх shader (`IslandGrass`, `IslandOcean`, `IslandSky`). Ни у одного из этих девяти ассетов sidecar `.meta` нет.
- [x] Проверена среда командами поиска исполняемых файлов: `Unity`, `dotnet`, `csc` и `mcs` недоступны. Unity-импорт, генерацию GUID, компиляцию и editor-меню выполнить нельзя; `.meta` вручную не создавались.
- [x] Уточнена блокировка подпункта «Проверка моделей, LOD и Unity meta-файлов» в `ROADMAP.md`. `git diff --check` прошёл; других проверок Unity не заявляется.

Ограничения. Статическое наличие исходных GLB не подтверждает успешный импорт GLTFast, распознавание shader, LOD-рендереры, пороги переключения или визуальный результат. Для завершения нужны Unity `6000.3.29f1` и доступный импорт пакетов проекта.

Следующая задача — открыть `IslandSurvival` в Unity, дождаться импорта, сохранить созданные редактором `.meta` для шести GLB станций и трёх shader, затем выполнить `Island Survival/Проверить подбор в LAN`, генерацию острова и визуальную проверку LOD. После этого продолжить следующий незавершённый независимый пункт `ROADMAP.md`.

# 2026-12-15 — Валидация удалённого сохранения ресурсов

- [x] Прочитаны инструкции, ROADMAP, журнал, история Git и фактический путь загрузки `ResourcePersistence.Start`. Выбрана независимая задача аудита сохранений: удалённая оболочка раньше проверяла только ревизию/сцену/наличие списка, после чего восстанавливала записи без общей проверки локального формата.
- [x] Перед восстановлением backend payload проходит общий разбор структуры ресурсов. Некорректная ревизия, сцена, список, повторный ID, отрицательное количество или время восстановления отклоняются; загрузка продолжает использовать локальную копию. Сохраняется совместимость с legacy-узлами, отсутствующими в текущей генерации.
- [x] В `CheckResourceLoad` добавлены editor-сценарии ошибочной удалённой оболочки/payload и допустимого legacy-снимка. В `ROADMAP.md` отмечен выполненный подпункт аудита.
- [x] Статически проверены сигнатуры `ReadResources`/`TryReadRemoteSnapshot`, ветка fallback к локальному файлу и вызов `CheckResourceLoad` из проверки старта LAN; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Editor-сценарий, компиляция и ответ реального backend не запускались; сетевое сохранение не проверялось на устройствах.

Ограничения. Backend payload проходит ту же структурную валидацию, что локальная копия, включая legacy-совместимость неизвестных старых ID; строгая проверка текущих ID и верхней границы количества применяется к сетевым снимкам LAN отдельно. Некорректный успешный ответ не считается удалённой копией и не устанавливает удалённую ревизию.

Следующая задача — выполнить `CheckResourceLoad` через `Island Survival/Проверить подбор в LAN` в Unity; затем проверить валидный и повреждённый удалённый профиль с backend и восстановление из локального файла. После этого продолжить следующий независимый пункт ROADMAP; авторитетная добыча ресурсов гостем остаётся незакрытой до проектирования серверной проверки удара, предметной квитанции и согласованной записи мира с профилем.

# 2026-12-15 — Строгий разбор повреждённого JSON ресурсов

- [x] Изучены актуальные инструкции, roadmap, журнал, история Git и реальные пути локальной/удалённой загрузки `ResourcePersistence`.
- [x] `ReadResources` теперь использует `JsonUtility.FromJson` и отклоняет синтаксически повреждённый JSON или пустой результат до восстановления узлов; проверки структуры и совместимость legacy-записей сохранены.
- [x] В `CheckResourceLoad` добавлены случаи повреждённой локальной строки и удалённой оболочки. Отмечено, что сценарий требует Unity.
- [x] `git diff --check` прошёл. Статически сверены сигнатуры парсера и потребителей: `Start`, `RestoreHostResources`, `TryReadRemoteSnapshot`, а также локальный fallback.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и `CheckResourceLoad` не запускались; поведение сериализатора Unity и восстановление профиля после перезапуска не проверены.

Ограничения. Проверка синтаксиса опирается на фактическое поведение Unity `JsonUtility.FromJson`, которое здесь недоступно для запуска. Реальный backend и устройства не проверялись.

Следующая задача — выполнить `CheckResourceLoad` в Unity и проверить malformed/valid удалённые ответы, локальный fallback и восстановление ресурсов после перезапуска. Затем продолжить следующий независимый пункт ROADMAP; Unity-проверки LAN и авторитетная добыча гостем остаются незакрытыми.
# 2026-12-15 — Индивидуальный лимит рейдовых запросов LAN

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и реальные обработчики `ReceiveRaid`, `SpendToken` и `RemovePeer`. Выбран следующий независимый кодовый подпункт сетевой валидации: общий кулдаун `nextRaid` позволял одному клиенту влиять на рейдовые запросы остальных.
- [x] Заменён общий кулдаун на token-bucket каждого отправителя (burst 2, пополнение 0,5 запроса/сек). Валидные запросы остаются ограничены проверкой положения относительно аватара, а расчёт урона и радиуса остаётся на хосте. Бюджет очищается при отключении.
- [x] Добавлена проверка независимости бюджетов двух клиентов, отказа сверх burst и восстановления бюджета по времени; подключена к существующему редакторскому набору сетевых проверок. Обновлён подпункт `ROADMAP.md`.
- [x] Исправлен сценарий token-bucket: второй запрос независимого клиента входит в burst, третий отклоняется; восстановление первого клиента проверяется после накопления полного токена (`t=2.01`). Python-проверка последовательности дала ожидаемые результаты `[true, true, false, true, true, false, true]`. `git diff --check` рабочего diff прошёл. Статически сверены область видимости `MessageBudget`/`SpendToken`, единственная точка приёма клиентских рейдов, удаление состояния клиента и вызов проверки из `CheckAdmission`.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и редакторская проверка не запускались; нагрузка/задержка LAN и урон на двух устройствах не проверены.
- [x] Повторно проверены статические точки интеграции: вызов token-bucket в `ReceiveRaid`, очистка в `RemovePeer` и подключение `CheckRaidMessageBudget` в `CheckAdmission` найдены; Python-проверка всех четырёх условий прошла. `git diff --check` рабочего diff прошёл. В Unity и C# это не компилирует код и не подтверждает сетевое поведение.

Ограничения. Лимит разрешает два быстрых запроса при подключении и затем в среднем один запрос за две секунды на клиента. Фактическое влияние на игровой темп и доставку требует Unity и двух клиентов; проверка в коде токен-бакета сама по себе не подтверждает сетевое поведение.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку рейдового лимита, затем проверить частые рейды двух клиентов на хосте и убедиться, что ограничение одного клиента не задерживает второго.

# 2026-12-15 — Авторитетная детонация рейдовых снарядов LAN

- [x] Прочитаны инструкции, roadmap, журнал, история Git и реальные пути `RaidProjectile.Update`, `SandboxNetwork.ReceiveRaid`/`SendRaidEffect`, `HouseBuilder.DetonateRaid` и меню редакторских проверок.
- [x] В LAN гостевой снаряд больше не применяет локальный урон по миру/игрокам и не воспроизводит второй локальный эффект: он отправляет запрос только при готовой синхронизации, а эффект получает из авторитетной рассылки хоста. Хост применяет детонацию и рассылает результат; одиночный режим сохраняет локальную детонацию.
- [x] Добавлена проверка конечности и диапазона координат сетевого взрыва, включая граничные допустимые значения и NaN/Infinity; проверка подключена к меню `Island Survival/Проверить подбор в LAN`. Обновлён подпункт ROADMAP.
- [x] Статически сверены авторизация и вызовы отправителя/приёмника, режимы одиночной игры/хоста/гостя, готовность хоста и регистрация `sandbox.raidFx`; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; детонация, доставка подтверждения и LAN-поведение не проверены на устройствах.

Ограничения. Клиент отправляет только координату взрыва и класс заряда; хост по-прежнему проверяет близость к позе гостя и ограничивает частоту token-bucket, но полноценная серверная проверка самого снаряда/времени полёта отсутствует. Координатный диапазон ±100000 рассчитан на текущую шкалу острова, но требует сверки при внедрении масштабов мира.

Следующая задача — выполнить меню `Island Survival/Проверить подбор в LAN`, затем на хосте и двух клиентах проверить, что только хост разрушает постройки/наносит урон, гость видит ровно один эффект после ответа, а частые запросы одного клиента не ограничивают другого.
# 2026-12-15 — Авторитетная запись взрывного урона по постройкам

- [x] Прочитаны инструкции, ROADMAP, журнал, история Git и реальные пути `RaidProjectile.Update`, `SandboxNetwork.ReceiveRaid`, `HouseBuilder.DetonateRaid` и атомарной записи построек. Выбран оставшийся кодовый блок авторитетного строительства/разрушения: гостевая детонация рассылала подтверждённый эффект и урон игрокам, но не применяла урон к постройкам на хосте.
- [x] Обработчик LAN теперь делегирует взрыв хостовому `HouseBuilder` до подтверждения другим клиентам. `DetonateRaid` сохраняет прежний снимок, записывает результат, восстанавливает прежние постройки при отказе записи и только после успеха применяет локальный урон.
- [x] Для гостевого взрыва урон персонажу хоста применяется сетевым расчётом ровно один раз; локальная детонация хоста и одиночного режима также отправляет эффект только после успешной записи построек.
- [x] Статически сверены все вызовы `DetonateRaid`, тип и доступность `builder`, порядок сохранения/отката/рассылки, вызов общей LAN-проверки; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и редакторская проверка не запускались; одиночная игра, отказ дисковой записи, LAN и поведение на устройствах не проверены.

Ограничения. Клиентский запрос пока содержит только координаты и вид заряда; хост ограничивает расстояние до аватара 60 м и частоту, но не проверяет траекторию/запуск снаряда. При отказе записи соответствующий токен лимита уже расходуется, а сетевой запрос детонации не повторяется клиентом.

Следующая задача — добавить editor-сценарий успешного взрывного повреждения и отказа/отката сохранения, затем запустить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить гостевой взрыв/отказ записи на двух устройствах.

# 2026-12-15 — Editor-сценарий сохранения взрывного урона

- [x] Прочитаны инструкции, ROADMAP, журнал, история Git и реальные пути `HouseBuilder.DetonateRaid`, `TrySaveBuildings` и общего меню editor-проверок.
- [x] Добавлен editor-сценарий: отказ записи не должен менять здоровье/состав мира; успешная запись разрушает фундамент и сохраняет пустой снимок. Временный файл, резервная копия, режим LAN и тестовый мир очищаются/восстанавливаются.
- [x] Сценарий подключён к существующей `PlayerInventory.CheckLocalHostRecovery`, уже вызываемой общим меню `Island Survival/Проверить подбор в LAN`; обновлена дорожная карта.
- [x] `git diff --check` прошёл. Статически сверены область `UNITY_EDITOR`, путь временного сохранения, гейт `HostWorldStartup.CanWrite` для одиночного режима, коллайдер тестовой постройки, вызовы проверки и восстановление исходных файлов.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; одиночный взрыв и host LAN/гостевая доставка не проверялись.

Ограничения. Сценарий проверяет транзакцию на временном локальном снимке и тестовом фундаменте, но не реальное сетевое подтверждение хоста или поведение после перезапуска устройства.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, затем проверить одиночную и host LAN детонацию на двух устройствах, включая отказ сохранения, откат мира и отправку эффекта только после успешной записи.

# 2026-12-15 — Проверка детерминизма высот острова

- [x] Изучены инструкции, дорожная карта, журнал, история Git и генератор `WorldSetupEditor` вместе с редакторским меню общих проверок.
- [x] Расчёт высоты острова выделен в функцию, используемую производственной генерацией. Seed-offset вычисляются один раз на генерацию, шум и формула рельефа сохранены.
- [x] Добавлена и подключена к меню `Island Survival/Проверить подбор в LAN` проверка совпадения повторных высот для одинакового seed, различия результатов для соседних seed, допустимого диапазона высот и опускания границы острова ниже моря.
- [x] Отмечена завершённой только детерминированная генерация базового острова; биомы и POI не включены в этот статус.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Редакторское меню, компиляция и повторная генерация сцен не запускались.
- [x] Выполнены статические проверки diff и интеграционных вызовов; результаты зафиксированы отдельно после редактирования.

Ограничения. Проверка не доказывает побитовую идентичность всех созданных объектов, Terrain-данных и Unity-ассетов: для этого требуется запустить генератор в Unity. Биомы, поселения, POI и масштабируемые острова остаются незавершёнными.

Следующая задача — выполнить `Island Survival/Проверить подбор в LAN` в Unity и дважды сгенерировать одинаковый seed, затем разные seed и сравнить Terrain/Environment; после этого продолжить биомы и размещение POI.

# 2026-12-15 — Повторное использование буферов плиток травы

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, история Git и текущая реализация `IslandGrass`. Проверена среда: Unity, dotnet, csc и mcs не найдены.
- [x] Добавлен пул массивов матриц для удаляемых плиток: размер ограничен 81 массивом, повторное выделение исключается при совпадении ёмкости с текущим уровнем графики; несовместимые буферы отбрасываются при переключении качества. Очистка плиток и пула привязана к смене качества и уничтожению компонента.
- [x] Расширена `CheckGrassStreaming` проверками верхней границы пула и выделения/повторного использования для совпадающих и разных размеров; проверка уже подключена к `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [ ] Unity Editor и C#-компиляторы отсутствуют: компиляция и editor-сценарий не запускались. GC Alloc, стабильность памяти и визуальная травяная потоковая загрузка на устройствах не измерялись.
- [x] Выполняется статическая сверка изменений и `git diff --check`; она не заменяет Unity-компиляцию.

Ограничения. Пул удерживает до 81 буфера размера текущего качества, что ограничивает повторные managed allocations при перемещении по миру; при смене качества несовместимые массивы освобождаются для GC. Поведение GC и реальное потребление памяти требуют профайлера Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем измерить GC Alloc и CPU генерации плиток в Unity Profiler и проверить потоковую траву на целевых iOS/Android устройствах.
# 2026-12-15 — Авторитетное возрождение узлов ресурсов

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, история Git и реальные пути `ResourceNode`, `ResourcePersistence` и `SandboxNetwork`.
- [x] Закрыт следующий независимый кодовый подпункт раздела 04: истощённые ресурсы восстанавливаются после UTC-дедлайна, только вдали от игрока и при свободной площадке. Изменение сначала записывается локально; LAN-хост публикует новый снимок после успешной записи. Гостевой режим не запускает собственную логику возрождения.
- [x] Добавлена editor-проверка границ срока и занятости площадки и подключена к существующей проверке ресурсов при старте LAN. Обновлён ROADMAP.
- [x] Проверены реальные сигнатуры и режимы `Startup.CanWrite`, `PublishResources`/baseline и потребителей снимка; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция и editor-сценарий не запускались; реальное сохранение/повтор после отказа диска и синхронизация на двух устройствах не проверены.

Ограничения. Возрождение происходит с периодом опроса до пяти секунд. Зона защиты от игроков сейчас проверяет локальную позицию владельца компонента; для LAN-хоста это не учитывает позиции удалённых гостей. Необходим отдельный серверный учёт присутствия всех игроков перед включением механики на публичных серверах.

Следующая задача — выполнить `CheckResourceRespawn` и полное меню `Island Survival/Проверить подбор в LAN` в Unity; затем проверить срок, занятую/свободную площадку, сохранение и появление возрождённого узла у двух LAN-клиентов.
# 2026-12-15 — Сохранение авторитетной добычи ресурсов хостом

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, история Git и реальные пути `ResourceGatherer.Impact`, `ResourcePersistence.ApplyNetworkResources`/`SaveLocal` и `SandboxNetwork.ReceiveResourceChanges`.
- [x] Обнаружено, что хост применял гостевую дельту ресурса и отправлял квитанцию до локальной записи. При аварийном завершении мира гость уже мог сохранить добытый предмет, а узел на хосте восстанавливался из старого состояния.
- [x] Добавлен хостовый путь `ApplyNetworkResourceChanges`: проверяет LAN-хоста и допуск профиля, сохраняет принятый снимок до квитанции, а при отказе записи возвращает ресурсные узлы к прежнему снимку. Обработчик `sandbox.resourceChanges` теперь отправляет подтверждение/рассылку только после успешного сохранения.
- [x] Обновлён подпункт авторитетной добычи в ROADMAP.md.
- [x] Статически сверены область вызова, порядок применения/записи/подтверждения и существующая валидация снимка. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция, редакторские сценарии, отказ реальной записи, потеря соединения и повтор на двух устройствах не проверялись.

Ограничения. Хостовая операция теперь не подтверждает гостевую дельту при ошибке локальной записи, но автоматический повтор транспортного сообщения, долговечный журнал операции и серверный профиль гостя не входят в этот блок. Требуется проверка восстановления после завершения хоста и повторной отправки клиентом.

Следующая задача — добавить editor-сценарий отказа и успешной фиксации гостевой дельты ресурсов, затем запустить полный набор `Island Survival/Проверить подбор в LAN` и проверить повтор/перезапуск хоста с двумя LAN-клиентами.

# 2026-12-15 — Маркеры дома и смерти на LAN-карте

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, история Git и реальные пути LAN-карты, профиля v1, смерти игрока, станций и прав владения сердцем дома.
- [x] В профиле v1 добавлена опциональная точка последней смерти. Она записывается вместе с потерей инвентаря до создания мировых стопок; при отказе записи точка и остальные staged-данные откатываются. Старые профили без поля остаются совместимыми, координаты проходят конечностную валидацию.
- [x] LAN-карта показывает последнюю локальную точку смерти и только сердца, принадлежащие текущему игроку; точки чужих игроков не извлекаются из чужих профилей.
- [x] Расширен существующий `CheckDeathDropSave` сценарием отказа/успешного повтора метки, а `CheckProfileWorldValidation` принимает корректное поле и отклоняет NaN. Обновлён подпункт ROADMAP.
- [x] `git diff --check` прошёл; статически сверены `DropOnDeath` → `SaveNow` → создание мировых стопок, восстановление поля из профиля, legacy-валидация и источники маркеров. `Unity`, `dotnet`, `csc` и `mcs` недоступны; сборка и editor-сценарии не запускались.

Ограничения. Карта остаётся LAN-интерфейсом внутри `SandboxNetwork`; туман войны, карта одиночной игры и профильная синхронизация точек смерти между устройствами не реализованы. Маркер дома строится по уже загруженным станциям и локальной идентичности владельца.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить смерть/отказ записи, восстановление маркеров после перезапуска профиля и корректность маркеров дома в host/guest LAN; затем продолжить туман войны.

# 2026-12-15 — Валидация метаданных синхронизации профиля

- [x] Прочитаны AGENTS.md, ROADMAP.md, журнал, история Git и реальные пути локальной/удалённой загрузки `SaveData`.
- [x] До восстановления инвентаря и мира добавлена общая проверка ревизии, счётчиков и квитанции подбора хоста, GUID попытки PUT и формата базовых хэшей журнала подбора/станций. Legacy v1 без этих необязательных полей сохраняет прежнюю совместимость.
- [x] В `CheckProfileWorldValidation` добавлены отрицательная ревизия, malformed ID/хэши и невозможная квитанция; обновлён ROADMAP.
- [ ] `git diff --check` и статическая сверка пройдены; Unity, dotnet, csc, mcs недоступны, editor-сценарий и компиляция не запускались.

Ограничения. Хэш проверяется по формату 128-битной шестнадцатеричной строки; фактическое соответствие хэша содержимому журнала проверяется существующей логикой при сверке с сервером. Восстановление реальных профилей после перезапуска не проверено.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, в том числе `CheckProfileWorldValidation`, затем проверить чтение legacy v1 и отказ загрузки повреждённых метаданных до восстановления профиля.

# 2026-12-15 — Ограничение запросов контейнеров и станций LAN

- [x] Прочитаны AGENTS.md, ROADMAP.md, журнал, история Git и реальные обработчики запросов `ReceiveBoxRequest`/`ReceiveStationRequest`.
- [x] Добавлен общий token-bucket на клиента для переносов ящика, печи и сердца дома, операций с замками, улучшений и установки сердца. Лимит расходуется до разбора пакета, поэтому учитывает некорректные запросы. Отключение клиента и сброс сессии очищают бюджет.
- [x] Добавлена проверка burst из 16 команд, отказа до восстановления одного токена (4 команды/с), независимости клиента 2 и очистки бюджета отключившегося участника; включена в существующий набор проверок допуска LAN.
- [x] Обновлён ROADMAP. Статически сверены все общие обработчики, вызовы очистки и порядок ограничения до разбора; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-проверка не запускались; нагрузка/поведение на двух устройствах не проверены.

Ограничения. Лимит общий для запросов станций и контейнеров: 16 начальных сообщений и затем 4 сообщения/с для каждого отправителя. Это ограничивает всплеск повторов общего UI-протокола; баланс нужно подтвердить в Unity при параллельных действиях пользователя.

Следующая задача — выполнить `CheckStationCommandBudget` и полное меню `Island Survival/Проверить подбор в LAN` в Unity, затем проверить серию параллельных операций ящика/печи и потерю ответа на двух LAN-устройствах.
# 2026-12-15 — Сохраняемый туман войны LAN-карты

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, история Git и реальные пути карты в `SandboxNetwork` и профиля v1 в `PlayerInventory`.
- [x] Добавлена сетка исследования 10×10: открывается клетка игрока и соседние клетки в радиусе 1,5 клетки, обновление выполняется раз в две секунды. Неизведанные области LAN-карты закрыты; маркеры игрока, домов и смерти рисуются поверх слоя карты.
- [x] Состояние клеток сохраняется в локальном профиле v1, а не передаётся по LAN. Все новые клетки одного обновления сохраняются одной записью; при отказе записи группа откатывается. Исследование начинается только после готовности профиля; старый профиль без поля и формат v1 сохраняют совместимость.
- [x] `CheckProfileWorldValidation` расширен проверкой допустимой длины массива и legacy-профиля без поля. ROADMAP обновлён.
- [x] `git diff --check` прошёл; статически сверены индексирование сетки, ограничение массива в 100 элементов, профильный гейт, сохранение/откат группы и порядок отрисовки покрытия с маркерами.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарии не запускались; одиночный режим и карта на устройствах не проверены.

Ограничения. Туман войны включён только в существующей LAN-карте; карта одиночной игры и масштабирование сетки под будущие размеры острова остаются отдельными задачами. Зона открытия круглая в координатах клеток и не учитывает линию видимости/рельеф.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity и проверить сохранение открытых клеток после перезапуска, отказ записи и отображение карты у host/guest на двух устройствах; затем добавить карту для одиночного режима.

# 2026-12-15 — Карта одиночной игры

- [x] Прочитаны AGENTS.md, ROADMAP.md, DEVELOPMENT_LOG.md, Git-история и существующие механики карты в `SandboxNetwork` и сохранения `exploredMap` в профиле v1.
- [x] Добавлена отдельная карта в HUD `PlayerInventory`, активная только при `RequestedMode == 0`: рельеф острова, координатная сетка, локальная позиция и закрытие неизведанных клеток. Текстура создаётся при открытии и освобождается с компонентом.
- [x] Исследование использует прежний формат 10×10 профиля v1 и тот же радиус открытия, не синхронизируется в LAN и подтверждается в UI только после успешной записи. Старые профили без массива остаются совместимы через существующий загрузчик.
- [x] Добавлен `CheckSoloMapSave` на отказ записи, успешный повтор и повторное исследование; подключён к меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статически проверены режимный гейт, вызов `ExploreMapCells`/`SaveNow`, размеры сетки и вызов сценария; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция и editor-набор не запускались; визуальное поведение, восстановление после перезапуска и мобильная производительность не проверены.

Ограничения. Карта использует 256×256 текстуру с простым высотным раскрашиванием, как существующая LAN-карта; POI и маркеры домов/смерти для одиночной игры не входят в этот блок. Текстура строится при первом открытии карты.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, включая `CheckSoloMapSave`, затем открыть карту в одиночном режиме и проверить туман/позицию, сохранение после перезапуска профиля и отзывчивость на целевых iOS/Android устройствах.
# 2026-12-15 — Контрольные сохранения прогресса очереди крафта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и реальные пути `TickCraft`, `SaveNow`, профильного PUT и editor-проверки очереди.
- [x] Выявлено, что `craftRemaining` сохранялся при постановке/завершении рецепта и общем пятиисекундном autosave, но ход активного таймера между ними мог пропасть при уходе мобильного приложения в фон.
- [x] Добавлен одиночный checkpoint активной очереди раз в секунду. При ошибке локальной записи следующая попытка назначается через 0,25 секунды; при готовом удалённом профиле checkpoint отправляется через уже существующий guarded `PushDatabase`. LAN-песочница исключена.
- [x] Расширен `CheckCraftAndWearSave`: отказ и успешный повтор checkpoint не меняют очередь, рецепт или таймер. ROADMAP обновлён.
- [x] Выполнена статическая сверка частоты, одиночного режима, состояния базы, сериализации `remaining` в `SaveData` и подключения проверки через меню; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют. Компиляция и editor-сценарий не запускались; поведение при сворачивании приложения и удалённом конфликте профиля не проверено.

Ограничения. Контрольная точка ограничивает потерю времени интервалом примерно в секунду при успешном локальном сохранении; время между последней записью и аварийным завершением всё ещё может быть утрачено. На удалённое хранилище отправляется профиль с существующим ограничением одного активного PUT.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckCraftAndWearSave`, затем проверить восстановление оставшегося времени очереди после сворачивания/перезапуска одиночной игры и конфликт удалённого профиля в Unity.

# 2026-12-15 — Безопасное возрождение ресурсов рядом с игроками и домами

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, история Git и реальные пути `ResourcePersistence.Update`, сетевых поз `SandboxNetwork.Receive` и регистрации сердец в `PlayerInventory`.
- [x] Найден пробел в завершённой механике возрождения: проверялся только игрок, на котором расположен `ResourcePersistence`; позиции LAN-гостей и сердца дома не ограничивали появление ресурсов.
- [x] Возрождение теперь отложено в радиусе 15 м локального игрока и всех принятых LAN-позиций, а также 30 м зарегистрированных сердец дома. Повреждённые координаты трактуются как занятая зона. Существующие проверки срока UTC и физической занятости площадки сохранены.
- [x] Расширены `CheckResourceRespawn` граничными значениями радиусов 15/30 м; `CheckPoseMessages` проверяет, что позиция сетевого участника влияет на радиус и отключение удаляет её из проверки; `CheckClaimDamageSave` проверяет защитный радиус зарегистрированного сердца. Обновлён статус блока в ROADMAP.
- [x] `git diff --check` прошёл. Изменения статически сверены по вызовам и области данных: хост обновляет `peerPositions` при приёме поз и очищает запись при отключении; сердца берутся из зарегистрированного списка профиля.
- [ ] Unity Editor и C#-компиляторы недоступны на VPS; компиляция и editor-сценарии не запускались. Срок/площадку, возрождение у LAN-гостей и домов, перезапуск сохранения и поведение на устройствах не проверяли.

Ограничения. LAN-позиция участника обновляется транспортом с частотой около 10 Гц, поэтому радиус использует последнюю принятую позицию. Радиус сердца 30 м — игровой параметр, который нужно проверить на карте и целевых устройствах. Возрождение по-прежнему работает только у авторитетного LAN-хоста; клиент-гость не меняет таймер.

Следующая задача — запустить `CheckResourceRespawn`, `CheckPoseMessages`, `CheckClaimDamageSave` и полное меню `Island Survival/Проверить подбор в LAN` в Unity; затем проверить возрождение ресурсов вблизи гостя и сердца дома, сохранение после перезапуска и синхронизацию на двух LAN-устройствах.

# 2026-12-15 — Проверка фиксации гостевой добычи ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, история Git и реальные пути `ReceiveResourceChanges` → `ApplyNetworkResourceChanges` → `SaveLocal` и подтверждения авторитетным снимком.
- [x] Транзакционный участок вынесен в общий внутренний путь, который использует рабочий обработчик LAN и editor-сценарий. Добавлена проверка: отказ сохранения откатывает узел и срок возрождения, повтор после восстановления записи оставляет ресурс истощённым, повреждённая дельта отклоняется без записи.
- [x] Проверка подключена к меню `Island Survival/Проверить подбор в LAN`; ROADMAP дополнен отдельным пунктом проверки на устройствах.
- [x] `git diff --check` прошёл; статически сверены сигнатуры, валидация снимка, применение merge, восстановление из предыдущего снимка и подключение меню.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; файл профиля хоста и LAN-поведение на двух устройствах не проверены.

Ограничения. Editor-сценарий тестирует транзакционное применение на узле в памяти через подменяемый результат записи; он не моделирует реальный отказ файловой системы и подтверждение через NGO.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая проверку гостевой дельты ресурсов, затем проверить отказ/повтор сохранения и подтверждение хоста на двух LAN-устройствах.

# 2026-12-15 — Климатическое воздействие на выживание

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, история Git и реальные пути `IslandAtmosphere` → `SurvivalVitals` → периодическое сохранение показателей в `PlayerInventory`.
- [x] Добавлен производный климат острова: температура следует суточному циклу и облачности, влажность — облачности; значения показываются в HUD. Высокая влажность усиливает холодовой/тепловой стресс, жара ускоряет жажду, а экстремальная жара и холод постепенно снижают здоровье. Обычный диапазон температуры не добавляет штрафа.
- [x] Климат использует существующие синхронизируемые часы LAN и не расширяет формат профиля v1. Добавлены проверки чистых расчётов, дневной/ночной разницы, влажности, порогов и некорректных чисел в существующий `CheckSurvivalTickSave`.
- [x] `git diff --check` прошёл. Статически сверены получение `IslandAtmosphere` на том же игровом объекте, вызовы климата из `SurvivalVitals`, отсутствие новых полей в формате профиля и подключение расчётных проверок к существующему `CheckSurvivalTickSave`.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и editor-сценарии не запускались; климатический баланс и LAN-разницу на устройствах проверить здесь нельзя.

Ограничения. Климат пока одинаково вычисляется по синхронизируемому времени мира и глобальной облачности; укрытие, одежда, ветер и локальные зоны не учитываются. Пороговые значения предварительные и требуют проверки в Unity. Проверки добавлены в editor-набор, но не выполнялись.

Следующая задача — запустить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckSurvivalTickSave`, затем оценить пороги температуры/влажности в одиночном режиме и на host/guest двух LAN-устройств; после этого добавить влияние одежды и укрытия.

# 2026-12-15 — Укрытие от облачной сырости

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, Git-история и реальные компоненты `IslandAtmosphere`, `SurvivalVitals`, строительные коллайдеры и профиль экипировки.
- [x] Добавлен ограниченный по частоте (1 Гц) физический луч вверх: реальное препятствие над игроком уменьшает экспозицию к облачной влажности до 30%; при ясной погоде укрытие не меняет влажность. Отображается русская пометка укрытия в HUD.
- [x] Вынесен чистый расчёт эффективной влажности и добавлена проверка открытого/укрытого состояния, ясной погоды, границ и NaN в общее редакторское меню. Новых полей сохранения и сетевого состояния нет; климат остаётся вычисляемым локально от общей погоды.
- [x] `git diff --check` прошёл; статически сверены доступ свойства облачности, порядок климатического тика, ограничения физического запроса и подключение проверки в editor-меню.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; прохождение луча через игровые коллайдеры, укрытия из разных строительных уровней, климатический баланс и мобильная производительность не проверены.

Ограничения. Эффект сейчас регулирует влажностную составляющую стресса только при облачности; он не меняет температуру воздуха и не моделирует теплоизоляцию. Луч может считать укрытием любой коллайдер над игроком, включая естественный свес/геометрию, а в некоторых конфигурациях коллайдер самого персонажа потребует исключения по слоям.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckShelterExposure` и `CheckSurvivalTickSave`, затем проверить дождливую погоду под крышей/на открытом месте в Unity и на iOS/Android; после этого спроектировать защиту экипировки после реализации реальных предметов и переносов в восемь пока закрытых ячеек.

# 2026-12-15 — Маркеры домов и смерти на одиночной карте

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, Git-история и реальные реализации одиночной карты, сохранённой точки смерти, владельцев сердец дома и LAN-маркеров.
- [x] Одиночная карта показывает текущего игрока, принадлежащие профилю сердца дома и последнюю сохранённую точку смерти. Маркеры проецируются в ту же 10×10 сетку и отображаются только в уже открытой клетке; пользовательские подписи на русском.
- [x] В `CheckSoloMapSave` добавлена editor-проверка проекции координат, соответствия клетки и фильтра закрытых/открытых областей. Проверка восстанавливает временные данные карты после выполнения. ROADMAP обновлён.
- [x] `git diff --check` прошёл. Статически сверены `TryGetDeathPosition`, `CopyOwnedHomePositions`, `SoloMapCell`, русские подписи и вызов существующей проверки через меню.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-сценарий не запускались; визуальное расположение нескольких маркеров и сохранение/повторный вход на устройствах не проверены.

Ограничения. Домашние маркеры используют принадлежащие текущему профилю сердца, а не произвольные постройки. Места домов и смерти скрыты, пока соответствующая клетка не открыта. Карта одиночного режима не меняет LAN-карту и профиль v1.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckSoloMapSave`, затем проверить дома и точку смерти в открытых и закрытых клетках, повторный вход профиля и отображение на целевых iOS/Android устройствах.

# 2026-12-15 — Валидация таймера очереди крафта в профиле

- [x] Прочитаны инструкции, ROADMAP, журнал, история Git и реальные пути `ValidateInventory` → `Restore`/сохранение очереди; выбран независимый пункт аудита профиля после блокированных Unity- и ассетных задач.
- [x] Валидация профиля теперь отклоняет отрицательное или превышающее длительность активного рецепта время крафта и legacy-флаги lockpick сверх длины очереди. Сохранена совместимость старых v1 очередей lockpick без массива флагов.
- [x] В существующий `CheckProfileWorldValidation` добавлены сценарии отрицательного/завышенного таймера, лишнего legacy-флага и совместимости старой очереди lockpick. ROADMAP обновлён.
- [x] `git diff --check` прошёл; статически сверены `RecipeCatalog.Get`, длительность рецепта, формат `SaveData` и вызов общего валидатора перед восстановлением локального/удалённого профиля.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарии не выполнялись. Фактическое восстановление профиля и LAN не проверено.

Ограничения. Проверка сценариев добавлена в существующее меню редактора, но на этой среде не запускалась. Формат сохранения и версия профиля не менялись.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckProfileWorldValidation`, в Unity; затем проверить восстановление очереди крафта из legacy v1 и отказ загрузки профиля с повреждённым временем на тестовых устройствах.

## 2026-12-15 — Целостность метаданных очереди крафта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и история Git; изучены `SaveData`, `ValidateInventory`, восстановление и формирование очереди в `PlayerInventory.Save.cs`.
- [x] Валидация отклоняет legacy-флаг, выставленный для любого рецепта кроме отмычки, и ненулевой таймер при пустой очереди. Нулевой таймер пустой очереди и старый профиль v1 с очередью lockpick без массива флагов остаются допустимыми.
- [x] В `CheckProfileWorldValidation` добавлены сценарии отказа для неподходящего legacy-флага и таймера без рецепта, а также позитивный сценарий пустой очереди. ROADMAP уточнён.
- [x] `git diff --check` прошёл; статически проверено, что проверка выполняется до восстановления и сериализованный legacy v1 остаётся совместимым.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. Восстановление реального профиля не проверено.

Ограничения. Проверки добавлены в существующий editor-сценарий, но их выполнение требует Unity. Код профиля и версия сохранения не менялись.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckProfileWorldValidation`, в Unity; затем проверить восстановление пустой и legacy-очередей, а также отказ загрузки повреждённых метаданных очереди.
# 2026-12-15 — Проверка следующего блока: тайник на 6 слотов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальная ветка/статус и Git-история; изучены `ResourceKind`, `ItemCatalog`, постановка станций, сериализация `StationRecord`, валидация и LAN-переносы контейнеров.
- [x] Следующий независимый незавершённый игровой пункт раздела 06 — тайник на 6 слотов. Его реализация блокирована текущей архитектурой: контейнеры явно маршрутизируются как ящик/сердце/печь, а станционные записи и хостовые операции имеют проверки конкретных типов; выделенного вида тайника и модели нет. Повторно использовать вид ящика с другим размером было бы неоднозначно для сохранения и полномочий хоста.
- [x] ROADMAP дополнен точной блокировкой и необходимым условием продолжения: спроектировать отдельный тип, совместимую миграцию и полный хост-авторитетный путь.
- [x] `git diff --check` выполнен.
- [ ] Unity Editor и C#-компиляторы недоступны; сборка и editor-проверки не запускались.

Ограничения. Код игрового блока не изменён: доступные исходники не дают безопасно добавить отдельный контейнер без изменений формата профиля/снимка и всех путей LAN, а требуемая модель тайника отсутствует. Следующий шаг — подготовить дизайн отдельного типа тайника и миграции станционных записей, затем реализовать и проверить его в Unity.

## 2026-12-15 — Проверка следующего блока: тайник на 6 слотов

- [x] Повторно прочитаны инструкции, roadmap, последние записи журнала, Git-история и текущий статус ветки. Рабочее дерево до правки было чистым.
- [x] Изучены `ResourceKind`, `ItemCatalog`, постановка и демонтаж станций, `StationRecord`, валидация восстановления, сетевые ключи и транзакционные пути контейнеров в `PlayerInventory`, `PlayerInventory.Storage`, `PlayerInventory.Save` и `SandboxNetwork`.
- [x] Подтверждена блокировка: отдельного типа и модели тайника нет. Добавление его как ящика с другим числом слотов не создаст независимую идентичность в профиле/снимке и не обеспечит безопасные host-authoritative LAN-операции. ROADMAP уточнён: сначала нужна схема совместимой миграции, ключей LAN и сохранения содержимого, затем ассет и полноценный маршрут.
- [x] В рамках независимой проверки очереди крафта сверено, что один лимит `QueueLimit = 5` используется при добавлении, расчёте количества, отрисовке и валидации профиля; восстановление ограничивает длительность активного рецепта. Нового несогласованного лимита в проверенных вызовах не обнаружено, поэтому код игрового блока не менялся.
- [x] Проверена доступность `Unity`, `dotnet`, `csc`, `mcs`; компиляторы и Unity Editor отсутствуют. `git diff --check` прошёл.
- [ ] Unity-проверка миграции профиля и снимка станций, редакторские сценарии и LAN на двух устройствах не выполнялись.

Ограничения. Без проекта отдельной модели тайника и принятой схемы миграции нельзя безопасно добавлять контейнер в существующую архитектуру. Проверка очереди выполнена статически и не заменяет запуск редакторских сценариев или компиляцию C#.

Следующая задача — спроектировать и согласовать формат отдельного `Stash` в `ResourceKind`/`StationRecord` и обратимую миграцию сохранённых станций с сохранением всех слотов; после появления модели реализовать host-authoritative создание, переносы, подтверждения/возвраты LAN и редакторские сценарии отказа/повтора.

## 2026-12-15 — Валидация геометрии сетевых станций

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и история Git; изучены реальные точки входа `StationIndex`, `MergeStationChanges`, `RestoreStations` и `ApplyNetworkStations`.
- [x] Общая проверка станции теперь требует определённый `ResourceKind`, конечные координаты в пределах ±100000 и конечный yaw в пределах ±360000 градусов. Проверяются компоненты напрямую, чтобы не допускать переполнение `sqrMagnitude` на конечных экстремальных числах. Предикат используется до индексации/слияния и до восстановления сцены.
- [x] В `CheckStationMerge` добавлены сценарии для `float.MaxValue`, выхода координат/yaw за границы, `NaN` yaw и допустимых предельных значений. Формат сохранения и сетевого снимка не менялся.
- [x] `git diff --check` прошёл; статически сверены все вызовы `StationIndex` и `RestoreStations`, а также подключение `CheckStationMerge` к существующему Unity-меню LAN-проверок.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны; компиляция и editor-сценарии не запускались. Сетевой обмен и корректность выбранного диапазона на реальных островных координатах не проверены устройствами.

Ограничения. Диапазон ±100000 для координат выбран с большим запасом относительно размера генерируемого острова; это ограничение нужно сверить при будущих масштабах мира. Проверка не доказывает физическую корректность постановки станции и не заменяет авторизацию хоста.

Следующая задача — выполнить `CheckStationMerge`/`CheckStationSync` в Unity для недопустимой геометрии и сверить границы с планируемыми масштабами острова; затем продолжить проектирование отдельного типа тайника и совместимой миграции.

## 2026-12-15 — Бюджет памяти декоративных источников еды

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; изучены `IslandFoodSources` и полный цикл сборки/рисования `IslandFoodVisuals`.
- [x] В `IslandFoodVisuals` введён верхний предел 4096 матриц для каждой декоративной категории (листва, ягоды, вода). Подсчёт насыщается до выделения массивов, а копирование ограничено их фактической ёмкостью. Игровые `ResourceNode`, коллайдеры и сбор ресурсов не ограничиваются.
- [x] Расширен `CheckInstanceBatches`: проверяются пустой запрос, допустимое добавление, переход к границе бюджета, насыщение и отрицательный размер. ROADMAP отражает реализацию.
- [x] Статическая проверка Python подтвердила баланс фигурных скобок и директив в `IslandFoodVisuals.cs`, наличие ограниченных путей подсчёта/копирования и подключённые граничные условия. Для текущей генерации расчётный объём составляет 900 матриц листвы, 1440 ягод и 40 воды, ниже лимита. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) недоступны. Компиляция и `CheckInstanceBatches` в Unity не запускались; фактическое потребление памяти и визуальная плотность на iOS/Android не измерялись.

Ограничения. При превышении лимита декоративные экземпляры после первых 4096 каждой категории не отображаются; соответствующие игровые узлы остаются доступны. Лимит выбран как защитный бюджет и требует сверки с будущим размером острова и профилирования.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckInstanceBatches`, в Unity; затем продолжить ближайший доступный блок раздела 15 по измерению/ограничению памяти и количества объектов, не возвращаясь к заблокированному тайнику до появления модели и согласованной миграции.

## 2026-12-15 — Устранение копирования матриц травы при отрисовке

- [x] Прочитаны инструкции, ROADMAP, журнал, история Git и актуальные `IslandGrass`, `IslandObjectVisibility`, `IslandFoodVisuals`; выбран независимый пункт мобильной оптимизации внутри незавершённого блока раздела 15.
- [x] `IslandGrass.LateUpdate` передаёт диапазон матриц плитки напрямую в overload `Graphics.DrawMeshInstanced` с offset/count. Удалён дополнительный массив на 1023 матрицы и копирование каждой плитки каждый кадр. Предел 1023 на вызов сохранён; editor-сценарий расширен проверкой ожидаемого количества вызовов для плитки до 340 матриц и на границе API.
- [x] ROADMAP обновлён. `git diff --check` прошёл; статически проверены сигнатура offset/count и соответствие диапазона массива числу матриц.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. Снижение CPU/GC Alloc и визуальное качество не измерялись в Unity Profiler или на устройствах.

Ограничения. Оптимизация устраняет копирование массивов матриц, но не снижает число draw calls и не является измерением выигрыша CPU. Проверка editor-меню добавлена, но не исполнена в этой среде.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, в Unity; затем измерить стоимость отрисовки травы в Profiler на максимальном уровне графики и проверить изображения на iOS/Android.

## 2026-12-15 — Уточнение радиуса открытия карты одиночной игры

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; изучены реализация карты в `PlayerInventory`, поле `exploredMap` профиля v1 и подключение `CheckSoloMapSave` к editor-меню.
- [x] Радиус открытия карты задан общей константой в две клетки. Обход сетки и проверка евклидовой границы используют общий предикат; зона включает смещения (2,0), (1,1) и исключает (2,1), (0,3). Формат профиля и LAN не изменён.
- [x] `CheckSoloMapSave` расширен граничными сценариями зоны. ROADMAP отражает геометрию и отдельную Unity-проверку после перезапуска/у края острова.
- [x] `git diff --check` прошёл; статически проверено, что цикл открытия использует тот же предикат, что и граничные сценарии, и что ограничение зоны сохраняет границы сетки 10×10.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и editor-меню не запускались; сохранение после реального перезапуска и визуальное поведение на устройствах не проверены.

Ограничения. Изменение радиуса влияет только на одиночную карту; LAN-карта использует свой отдельный механизм. Открытие по-прежнему происходит с периодом два секунды и фиксируется через профиль.

Следующая задача — выполнить расширенный `CheckSoloMapSave` в Unity и проверить открытие клетки на границе радиуса, сохранение после перезапуска профиля и поведение у края острова.

## 2026-12-15 — Видимость по границам объектов окружения

- [x] Прочитаны инструкции, roadmap, журнал, текущая ветка/статус и Git-история; изучен путь регистрации и пакетного обновления `IslandObjectVisibility` для LODGroup и обычных renderer-групп.
- [x] Потоковая дистанционная видимость теперь сравнивает радиус с ближайшей точкой `Bounds`, а не только с центром группы. Крупный ресурс/объект остаётся отображённым, пока его граница входит в заданную дистанцию; недопустимые координаты или радиус не приводят к видимости.
- [x] В `CheckVisibilityBudget` добавлены случаи ровно на границе радиуса, сразу за границей, нулевой радиус, NaN и бесконечные координаты. Существующие пределы обработки 128 объектов, диапазоны качества, уникальность и бюджет реестра сохранены.
- [x] ROADMAP обновлён. `git diff --check` и статическая сверка вызова предиката/границ выполнены.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. Визуальный переход LOD и стоимость обхода на iOS/Android не измерялись.

Ограничения. Проверка дистанции опирается на сохранённые при регистрации границы LODGroup либо первого renderer; динамически меняющаяся геометрия может потребовать обновления bounds. Устройства и Unity Profiler недоступны.

Следующая задача — выполнить `CheckVisibilityBudget` в Unity и проверить крупные LOD-объекты у границы дистанции на iOS/Android; затем продолжить ближайший доступный блок раздела 15 по контролю памяти/объектов. Тайник остаётся заблокирован до модели и согласованной миграции.

## 2026-12-15 — Блокировка профилирования CPU, GPU и LAN

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена ветка `feature/unity-migration` без исходных изменений в рабочем дереве.
- [x] Проверен следующий незавершённый подпункт раздела 15: измерение CPU, GPU и сетевого трафика. Он требует работающей Unity-сцены/сборки и профайлера; статический анализ исходников не может заменить эти измерения.
- [x] Доступность `Unity`, `UnityEditor`, `dotnet`, `csc` и `mcs` проверена командами `command -v`: все пять инструментов отсутствуют. Новые измерения и проверки выполнения игры не заявляются.
- [x] В ROADMAP отмечена средовая блокировка и указано возобновление измерений на целевых мобильных устройствах и в LAN-сценарии.
- [x] `git diff --check` прошёл; изменений игрового кода нет.
- [ ] Не выполнены измерения CPU/GPU, GC Alloc и сетевого трафика; Unity Editor/Player и устройства в этой среде недоступны.

Ограничения. Без Unity Profiler и целевой сборки нельзя достоверно определить узкие места, частоту кадров, пропуски кадров, аллокации или объём LAN-сообщений. Реализация механик и их производительность на устройствах не проверялись в этой итерации.

Следующая задача — открыть сгенерированный остров в Unity, снять CPU/GPU/GC Alloc профили на мобильных целевых конфигурациях, записать сетевой трафик в LAN-сценарии с двумя устройствами и внести в ROADMAP только подтверждённые измерениями выводы.

## 2026-12-15 — Блокировка импорта Unity-ресурсов и проверки LOD

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`, исходных незакоммиченных изменений нет.
- [x] Выбран незавершённый подпункт технического аудита моделей, LOD и Unity meta-файлов: импорт ресурсов редактором и сверка LOD-ссылок.
- [x] Статически проверены каталоги моделей и ресурсов: три shader-файла существуют, у всех отсутствуют `.meta`; в Assets обнаружено 73 `.meta`. Согласно roadmap GUID вручную не создавались.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: ни одна команда не найдена. Следовательно, импорт, создание Unity-метаданных и реальные LOD-проверки здесь выполнить нельзя.
- [x] ROADMAP содержит точное условие возобновления и недостающие действия. `git diff --check` выполнен.
- [ ] Не выполнены Unity-импорт, создание трёх `.meta`, сверка ссылок LOD в Editor и запуск editor-проверок.

Ограничения. Статическая проверка наличия файлов и sidecar-метаданных не подтверждает, что Unity успешно импортирует shader или назначает корректные ссылки моделей. Игровые исходники не менялись.

Следующая задача — открыть `IslandSurvival` в Unity, импортировать ресурсы, позволить редактору создать `.meta` для `IslandGrass.shader`, `IslandOcean.shader` и `IslandSky.shader`, затем выполнить проверку LOD моделей ресурсов, сосен и станций и зафиксировать реальные результаты.
# 2026-12-15 — Очистка неактивных корней потоковой видимости

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; изучен цикл регистрации/обхода `IslandObjectVisibility` и его подключение к генерации окружения и editor-меню.
- [x] Добавлена очистка уничтоженных и деактивированных корней по 128 записей за обновление. Удаление выполняется без временных коллекций, перемещением последней записи в освободившийся слот; порядок визуальной обработки остаётся потоковым.
- [x] `CheckVisibilityBudget` расширен проверкой бюджета очистки и освобождения ссылки после деактивации. Проверка уже вызывается общим меню `Island Survival/Проверить подбор в LAN`; ROADMAP обновлён.
- [x] `git diff --check` и статическая проверка изменённых файлов выполнены.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. GC, производительность и поведение в сцене/на устройствах не измерялись.

Ограничения. Очистка проходит по реестру постепенно, поэтому неактивные ссылки могут оставаться до следующего прохода; обработка ограничена 128 проверками на интервал обновления. Активные истощённые игровые узлы сохраняются и не затрагиваются.

Следующая задача — выполнить полное меню проверок в Unity и проверить очистку деактивированных/уничтоженных корней при потоковой генерации окружения; затем продолжить ближайший доступный подпункт контроля памяти и объектов, отдельно измеряя CPU/GC Alloc в Unity Profiler.
# 2026-12-15 — Кэш коллайдеров взрывного урона построек

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, статус/ветка и Git-история; изучены создание/загрузка построек, `ApplyTier`, взрывной обход `DetonateRaid` и существующий editor-сценарий расстояния коллайдеров.
- [x] В `HouseBuilder.Placed` добавлен кэш дочерних коллайдеров. Массив создаётся при размещении и восстановлении построек; взрывной урон использует кэш, а старые/тестовые записи без него заполняются лениво. Апгрейд меняет только визуальные меши и не инвалидирует физический кэш.
- [x] Существующий `CheckRaidDistanceCalculation` расширен сверкой состава кэша с иерархией, включая выключенный дочерний коллайдер; проверка уже подключена к меню `Island Survival/Проверить подбор в LAN`. ROADMAP обновлён.
- [x] Статические Python-проверки подтвердили баланс скобок, заполнение кэша при создании/загрузке, отсутствие `GetComponentsInChildren` непосредственно в цикле взрыва и подключение editor-сценария. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. GC Alloc не измерялся Profiler, а поведение взрывов не проверено в сцене или на устройствах.

Ограничения. Кэш предполагает, что коллайдеры корня построек не меняются во время игры; текущий `ApplyTier` пересоздаёт только дочерние визуалы без коллайдеров. При будущей механике изменения физической геометрии кэш нужно инвалидировать/обновлять вместе с ней.

Следующая задача — выполнить полное меню проверок в Unity, включая `CheckRaidDistanceCalculation`, затем измерить GC Alloc взрывного обхода в Unity Profiler на целевых мобильных устройствах; отдельно провести заблокированную проверку импорта ресурсов/LOD в Unity.

## 2026-12-15 — Блокировка Unity-проверок кэша коллайдеров

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; рабочая ветка `feature/unity-migration`, изменений до этой итерации не было.
- [x] Сверена следующая задача с актуальным `CheckRaidDistanceCalculation` и его подключением к общему меню `Island Survival/Проверить подбор в LAN`. Сам сценарий и профилирование требуют Unity Editor/Player и Unity Profiler; независимого кода для корректной замены выполнения проверки не требуется.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять команд отсутствуют. В ROADMAP добавлена точная средовая блокировка.
- [x] `git diff --check` выполнен.
- [ ] Полное editor-меню и `CheckRaidDistanceCalculation` не запускались; GC Alloc и поведение взрывов в сцене/на устройствах не проверены.

Ограничения. Статический анализ не подтверждает компиляцию Unity, работу физики или эффект кэширования в рантайме; измерения производительности не выполнялись.

Следующая задача — в Unity запустить `Island Survival/Проверить подбор в LAN`, подтвердить `CheckRaidDistanceCalculation`, затем снять GC Alloc взрывного обхода на целевых iOS/Android устройствах. Если доступна Unity-редактура, отдельно выполнить блок импорта shader и проверки LOD, отмеченный в ROADMAP.

## 2026-12-15 — Исключение коллайдеров игрока из поиска укрытия

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, DEVELOPMENT_LOG, статус/ветка и Git-история; изучен тик климатического воздействия и существующее меню editor-проверок.
- [x] Поиск физического укрытия переведён на `Physics.RaycastNonAlloc` с постоянным буфером; корневые и дочерние коллайдеры игрока игнорируются. При заполнении всего буфера проверка консервативно считает игрока укрытым, чтобы неполный набор попаданий не усиливал воздействие сырости.
- [x] Добавлен `CheckShelterRaycast` в общее меню `Island Survival/Проверить подбор в LAN`: дочерний коллайдер игрока сам по себе не считается крышей, отдельная физическая крыша распознаётся, после удаления крыши открытая позиция снова определяется корректно. ROADMAP обновлён.
- [x] `git diff --check` прошёл; статически сверены сигнатура `RaycastNonAlloc`, фиксированный буфер, фильтрация и подключение сценария.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-меню не запускались. Физическое поведение в сцене и климат на устройствах не проверены.

Ограничения. При 16 и более попаданиях в луч игрок консервативно считается укрытым. Это исключает ложное усиление сырости при усечённом списке, но может дать временную защиту в очень плотной геометрии. Буфер и физический запрос повторно используются без кадрового массива.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая новый `CheckShelterRaycast`, в Unity; затем проверить луч укрытия на реальной геометрии игрока и построек на iOS/Android.

## 2026-12-15 — Устойчивость курсора потоковой очистки видимости

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, статус/ветка и Git-история; изучен цикл удаления групп в `IslandObjectVisibility` и подключение `CheckVisibilityBudget` к общему меню редакторских проверок.
- [x] Исправлена корректировка курсора очистки при swap-remove: удаление последней группы или элемента перед курсором теперь не оставляет индекс вне актуального списка.
- [x] Значение качества из `PlayerPrefs` нормализуется к поддерживаемому диапазону 0–2 до выбора дистанции видимости.
- [x] `CheckVisibilityBudget` дополнен проверками крайних значений качества, курсоров и очистки неактивных групп при курсоре у последнего элемента.
- [x] Статическая проверка исходников подтвердила соответствие счётчиков групп/видимости и подключение сценария; `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-сценарий не запускались. Профилирование и поведение в сцене/на устройствах не проверены.

Ограничения. Изменение проверено статически; фактическое выполнение Unity-сценария и стоимость очистки в Profiler не подтверждены.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckVisibilityBudget`, в Unity; затем снять стоимость потоковой очистки и видимости в Unity Profiler на целевых iOS/Android устройствах.

## 2026-12-15 — Блокировка приёмки потоковой очистки видимости

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, статус ветки и Git-история; подтверждена `feature/unity-migration`. Следующая открытая работа в разделе 15 — полная проверка `IslandObjectVisibility` в Unity и замер её стоимости.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять инструментов отсутствуют. Исходный код и editor-сценарии этой итерацией не менялись, поскольку запускать их нечем; выполнение Unity-тестов не заявляется.
- [x] ROADMAP дополнен точной блокировкой для полного editor-меню, `CheckVisibilityBudget`, профилирования и проверки на устройствах. `git diff --check` выполнен.
- [ ] Не выполнены компиляция Unity, editor-меню, EditMode/PlayMode, измерения CPU/GC Alloc и проверка на iOS/Android.

Ограничения. Существующий статический код и сценарий не подтверждают фактическое исполнение очистки/видимости, стабильность в сцене или выигрыш памяти и производительности. Unity Editor/Player, профайлер и устройства недоступны.

Следующая задача — открыть проект в Unity и выполнить `Island Survival/Проверить подбор в LAN`, отдельно подтвердив расширенный `CheckVisibilityBudget`; затем измерить стоимость очистки и потоковой видимости в Unity Profiler на целевых iOS/Android устройствах. Тайник остаётся заблокирован до модели и согласованной миграции.
# 2026-12-15 — Транзакционное употребление еды, воды и бинта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальные исходники и Git-история; проверена ветка `feature/unity-migration` и чистое исходное рабочее дерево.
- [x] В `PlayerInventory` применение ягод, воды и бинта сведено к единому маршруту с проверкой выбранного слота/стека; эффекты сохраняют прежние величины и используют атомарную запись с откатом виталов и количества.
- [x] Редакторский сценарий `CheckConsumableCommit`, уже подключённый к `Island Survival/Проверить подбор в LAN`, расширен проверкой отказа/успешной фиксации воды и бинта и запретом расхода без полезного эффекта. ROADMAP отражает завершённость этого блока.
- [x] `git diff --check` прошёл. Изменения статически сверены с `SurvivalVitals`, `ItemCatalog`, профилем и существующим вызовом editor-сценария.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; компиляция и editor-сценарий не запускались. Проверка поведения в игре и на устройствах не выполнялась.

Ограничения. Это завершает и укрепляет текущие базовые расходуемые предметы, но не добавляет приготовленную пищу: для неё понадобятся новый вид предмета и согласованная модель рецепта/станции с сериализацией и LAN-синхронизацией. Блок не подтверждён запуском Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckConsumableCommit`, в Unity; затем спроектировать совместимую модель сырой/приготовленной пищи и транзакцию её обработки в существующей печи.

## 2026-12-15 — Safe area для исследований и крафта

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, статус/ветка и Git-история; рабочая ветка `feature/unity-migration`.
- [x] Выбран независимый кодовый блок раздела 15 после того, как ближайшая задача запуска Unity-проверок оказалась заблокирована отсутствием Unity/C#-компилятора. Изучены `PlayerInventory.ResearchUI`, общая safe-area геометрия, обработчики касаний и существующий вызов `CheckResearchUiSafeArea` из общего editor-меню.
- [x] Панели исследования и крафта переведены на safe-area координаты; подписи, статус, детали рецепта, категории, элементы управления количеством и карточки очереди используют соответствующие доступные прямоугольники.
- [x] Видимая лента очереди рассчитывает размер карточек и число элементов по ширине safe area; обработка касания использует те же прямоугольники, скрытые за пределами экрана задания не выбираются.
- [x] Расширен `CheckResearchUiSafeArea`: добавлены проверки геометрии исследований/крафта, изображения карточек и ленты очереди, включая компактную safe area. Вызов уже подключён к меню `Island Survival/Проверить подбор в LAN`.
- [x] Python-проверка структуры подтвердила баланс фигурных скобок и наличие общего safe-area layout/hit testing; `git diff --check` прошёл.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; editor-сценарий и C#-компиляция не запускались. Отображение, касания, смена ориентации и поведение на устройствах не проверены.

Ограничения. Компактная очередь намеренно показывает только количество заданий, помещающееся по ширине; скрытые задания нельзя выбрать через эту ленту. Сами задания сохраняются без изменений и остаются в очереди. Статический анализ не подтверждает корректность IMGUI в рантайме.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckResearchUiSafeArea`, в Unity; проверить исследования и крафт при вырезах экрана и в портретной/альбомной ориентации на iOS/Android.

## 2026-12-15 — Приготовление ягод в существующей печи

- [x] Изучены профиль предметов, четырёхслотовая модель печи, локальный и LAN-маршруты переноса, снимки станций, валидация старых сохранений, употребление пищи и доступные editor-сценарии.
- [x] Добавлен предмет `CookedBerries` в конец `ResourceKind` и каталог с русским названием; старые числовые значения типов не сдвигаются. Приготовленная пища насыщает сильнее ягод.
- [x] Существующая печь использует прежние четыре слота: 10 ягод и 5 дерева оплачивают 30-секундную партию из 5 запечённых ягод и 2 угля. Плавка руды продолжает выпускать металл и уголь. Переход состояния остаётся единой записью станций с откатом и повтором.
- [x] Расширены локальный и хостовый LAN-переносы, выбор вида предмета в интерфейсе, проверка типов при загрузке станций. Для оплаченной партии сохраняется тип входа при нулевом остатке, чтобы перезапуск не подменял готовящуюся еду плавкой. Профиль игрока и формат сети не менялись.
- [x] В `CheckFurnaceSave` добавлены отказ/повтор старта приготовления, проверка сериализованной оплаченной партии и завершение рецепта; в `CheckFurnaceTransfer` добавлена загрузка ягод через хостовый маршрут. `CheckConsumableCommit` проверяет эффект приготовления.
- [x] `git diff --check` прошёл. Python-статическая проверка подтвердила баланс скобок и директив в пяти затронутых C#-файлах и наличие ключевых ветвей/сценариев.
- [ ] Unity Editor/Player, `dotnet`, `csc` и `mcs` отсутствуют. C#-компиляция, editor-сценарии, сохранение/перезапуск в Unity и обмен LAN между устройствами не выполнялись.

Ограничения. Из нового пищевого сырья доступны только собираемые ягоды; охота, рыбалка и сырое мясо остаются отдельными задачами. Статическая проверка не доказывает корректность `JsonUtility`, хода времени или LAN-обмена в рантайме.

Следующая задача — в Unity запустить `Island Survival/Проверить подбор в LAN`, отдельно подтвердить новые сценарии печи и употребления приготовленной пищи; затем проверить оплаченный цикл после перезапуска профиля и перенос ягод/готового продукта между двумя LAN-устройствами.

## 2026-12-15 — Атомарная перезарядка спальника при смерти

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`, исходное рабочее дерево было чистым.
- [x] Изучены `SurvivalVitals.Respawn`, `PlayerController` и `PlayerInventory.DropOnDeath`/`SaveNow`. Найден разрыв: смерть сохраняла профиль до установки 5-минутной перезарядки спальника, а последующая запись после перемещения игнорировала отказ.
- [x] `PlayerController.TryRespawn` теперь временно выставляет новый срок до callback фиксации смерти. Успешная запись перемещает персонажа; отказ или исключение откатывает срок и не перемещает его. `DropOnDeath` тем самым сериализует перезарядку вместе с потерей инвентаря.
- [x] Добавлена проверка отказа и успешного повтора срока/позиции в `CheckRespawnCooldownCommit`, подключённая к существующему меню `Island Survival/Проверить подбор в LAN`. ROADMAP уточнён: кровати и запуск Unity-проверки остаются незавершёнными.
- [x] `git diff --check` прошёл; статически сверены сигнатуры и маршрут `SurvivalVitals` → `PlayerController.TryRespawn` → `PlayerInventory.DropOnDeath`/`SaveNow`.
- [ ] Unity Editor, `dotnet`, `csc`, `mcs` недоступны; editor-меню и C#-компиляция не запускались.

Ограничения. Сценарий пока не исполнен в Unity; сериализация нового срока при реальной смерти и перезапуске профиля статически прослежена через `SaveNow`, но рантаймом не подтверждена. Кровать как отдельный тип точки возрождения не реализована.

Следующая задача — выполнить `Island Survival/Проверить подбор в LAN` в Unity и проверить смерть/отказ/повтор с перезапуском профиля; затем реализовать кровать как отдельную точку возрождения с совместимой моделью сохранения и LAN-авторитетом.

## 2026-12-15 — Блокировка отдельной точки возрождения кровати

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, история Git и актуальные исходники `PlayerController`, `PlayerInventory.Save` и `SandboxNetwork`; подтверждена рабочая ветка `feature/unity-migration`.
- [x] Проверен следующий игровой подпункт ROADMAP: кровать как отдельная точка возрождения с перезарядкой. В контроллере есть только единственный локально сохраняемый спальник; LAN не предоставляет хостового маршрута размещения точки возрождения участника. В каталоге моделей нет ассета кровати.
- [x] Реализация остановлена на проверенной блокировке, чтобы не подменять финальную модель примитивом и не создавать гостевую точку возрождения вне серверного авторитета. Конкретная блокировка и условия возобновления добавлены в `ROADMAP.md`.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все отсутствуют. `git diff --check` выполнен.
- [ ] Не выполнялись C#-компиляция, Unity editor-сценарии, LAN-проверка или проверка сохранения после перезапуска.

Ограничения. Функциональный блок кровати не реализован: отсутствуют модель и устойчивый серверный профиль/контракт участника для записи точки возрождения и восстановления операции. Связанные проверки спальника также остаются неподтверждёнными запуском Unity.

Следующая задача — получить финальную модель кровати и серверный контракт устойчивого профиля участника с квитанцией операции; затем реализовать совместимое сохранение и хост-авторитетные размещение/возрождение с editor-проверками отказа и повтора. После появления Unity выполнить меню `Island Survival/Проверить подбор в LAN` и проверить перезапуск профиля и LAN на двух устройствах.

## 2026-12-15 — Блокировка аудита Unity-ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`, исходное рабочее дерево было чистым.
- [x] Проверен следующий независимый подпункт технического аудита: метаданные и LOD Unity-ресурсов. Статический обход `IslandSurvival/Assets/_Game` обнаружил отсутствующие `.meta` у трёх shader и отсутствие всех шести GLB моделей исследовательского стола/кузницы, указанных в `WorldSetupEditor` и `PlayerInventory`.
- [x] Обновлена блокировка ROADMAP точными путями и безопасным порядком возобновления. GUID вручную не создавались, недостающие модели не подменялись.
- [x] Статическая проверка существующих `.meta`: 94 файла, некорректных GUID и дубликатов не найдено. `git diff --check` прошёл.
- [ ] Unity Editor и C#-компиляторы отсутствуют; импорт, генерация shader `.meta`, C#-компиляция, editor-сценарии и LOD-проверка не выполнялись.

Ограничения. Unity-ресурсы не готовы к полной проверке: shader sidecar `.meta` должны быть созданы Unity, а исходные GLB для двух станций отсутствуют. Статический анализ не подтверждает импорт, разрешение ссылок или визуальный результат LOD.

Следующая задача — предоставить шесть GLB (`research_table_lod0/1/2.glb`, `weapon_forge_lod0/1/2.glb`), открыть проект в Unity и импортировать три shader, чтобы редактор создал `.meta`; затем выполнить LOD-сценарии и генерацию острова. После этого продолжить следующий независимый незавершённый подпункт ROADMAP.

## 2026-12-15 — Валидация пользовательских настроек управления и звука

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальные исходники и Git-история; подтверждена рабочая ветка `feature/unity-migration`.
- [x] Изучены места чтения `PlayerPrefs`: чувствительность обзора использовалась напрямую контроллером, чувствительность гироскопа — при масштабировании ввода, громкость — при обновлении звука. Ползунки имели разные правила нормализации, а повреждённые NaN/Infinity могли попасть в управление.
- [x] В `GamePause` добавлены общие нормализаторы обычной/гироскопической чувствительности и громкости. Они применяются в UI, `PlayerController` и `IslandAudio`; существующие ключи и формат игровых профилей не менялись.
- [x] Расширен `CheckGraphicsSettings`: проверяются нижняя/верхняя границы, обычные значения, NaN и бесконечность для всех трёх параметров. Сценарий уже подключён к `Island Survival/Проверить подбор в LAN`.
- [x] `git diff --check` прошёл. Изменения статически сверены по всем чтениям этих настроек; ветка и рабочий статус проверены.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и запуск `CheckGraphicsSettings` не выполнялись; касания, управление и звук на устройствах не проверены.

Ограничения. Значения нормализуются при применении; изменение ключей PlayerPrefs сохраняется обычным действием «Сохранить настройки». Статическая проверка не доказывает runtime-поведение Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN` в Unity, включая граничные сценарии `CheckGraphicsSettings`; затем проверить сохранённые крайние/повреждённые настройки управления, гироскопа и громкости на iOS и Android. После этого продолжить следующий незаблокированный кодовый подпункт ROADMAP.
# 2026-12-15 — Валидация выбранного слота и исследованных рецептов профиля

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`.
- [x] Изучены `SaveData`, `ValidateInventory` и `Restore`: обнаружено, что выбранный слот без проверки ограничивался при загрузке, неверные изученные рецепты молча пропускались, а повреждённый таймер плавки заменялся на 30 секунд.
- [x] Добавлена предварительная проверка индекса выбранного слота, диапазона/конечности таймера плавки и допустимости/уникальности изученных рецептов. Старые v1-профили с отсутствующим `learned` остаются допустимы; активная оплаченная плавка с нулевым таймером сохраняет прежний путь завершения.
- [x] Расширен `CheckProfileWorldValidation`: покрыты отрицательная/верхняя граница hotbar, NaN/Infinity и диапазон плавки, таймер при простое, неизвестный/не-рецепт/повторный вид рецепта, а также допустимые старые/оплаченные данные.
- [x] `git diff --check` прошёл. Статически прослежено, что `ValidateInventory` вызывается перед `Restore`, а `CheckProfileWorldValidation` подключён к меню `Island Survival/Проверить подбор в LAN`; в сценарии присутствуют отказы/положительные случаи для новых полей и legacy v1.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять команд отсутствуют.
- [ ] C#-компиляция, editor-меню, десериализация Unity и проверка профиля после перезапуска не выполнялись.

Ограничения. Unity Editor/Player и C#-компиляторы недоступны. Статический анализ не подтверждает компиляцию, десериализацию `JsonUtility`, выполнение editor-сценария или сохранение после перезапуска.

Следующая задача — выполнить `CheckProfileWorldValidation` через `Island Survival/Проверить подбор в LAN` в Unity и проверить загрузку старого профиля с изученными рецептами и оплаченной плавкой после перезапуска.

## 2026-12-15 — Блокировка Unity-проверки профиля

- [x] Сверено, что `CheckProfileWorldValidation` вызывается общим editor-меню, а `ValidateInventory` выполняется до восстановления профиля.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять команд отсутствуют. `git diff --check` прошёл.
- [ ] Не запускались компиляция C#, editor-меню, проверка старого профиля или перезапуск в Unity.

Ограничения. Валидация нового индекса слота, таймера плавки и изученных рецептов уже реализована, но не подтверждена Unity runtime. Текущая среда не предоставляет Unity или C#-компилятор.

Следующая задача — выполнить `CheckProfileWorldValidation` через `Island Survival/Проверить подбор в LAN` и проверить загрузку legacy v1 с изученными рецептами/оплаченной плавкой после перезапуска; затем продолжить следующий независимый кодовый пункт ROADMAP.

## 2026-12-15 — Блокировка транзакции мешка смерти

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`.
- [x] Изучены `PlayerInventory.DropOnDeath`, `SpawnInventoryDrop`, `DropPersistence.TrackCreation`, восстановление снимка мира и вызов возрождения из `SurvivalVitals`.
- [x] Подтверждён разрыв восстановления: профиль с потерянным инвентарём записывается до создания отдельных мировых стопок; сохранение стопок выполняется отдельной подсистемой и может произойти позже. После перезапуска между этими операциями исходные предметы отсутствуют и в профиле, и в мире. Текущий код не формирует тело/единый мешок.
- [x] Не добавлялся неполный мешок или временная модель. В ROADMAP записано требование сначала связать инвентарь смерти и стопки мира идемпотентной транзакцией с восстановлением после сбоя.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять инструментов недоступны. `git diff --check` прошёл.
- [ ] Не выполнялись C#-компиляция, editor-сценарии, Unity-перезапуск профиля или проверка LAN на устройствах.

Ограничения. Блок тела/мешка с лутом заблокирован текущим раздельным протоколом сохранения профиля и мира; без журнала/квитанции между ними нельзя гарантировать отсутствие потери предметов при аварийном завершении. Unity и компиляторы в среде отсутствуют.

Следующая задача — в Unity выполнить `CheckProfileWorldValidation` и проверить загрузку legacy v1 после перезапуска; затем реализовать идемпотентную транзакцию смерти, связывающую сохранение потерянного инвентаря с созданием и восстановлением мировых стопок, после чего добавить мешок как единый маршрут подбора и LAN-синхронизации.

## 2026-12-15 — Атомарный расход выносливости в ближнем ударе

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; работа ведётся в `feature/unity-migration`.
- [x] Изучены `ResourceGatherer.Gather`, `SurvivalVitals`, `PlayerInventory.SaveVitalsTickImmediate` и сетевой маршрут `SandboxNetwork.TryMelee`. До изменения удара выносливость расходовалась только на бег и прыжок.
- [x] Добавлен фиксированный расход 8 единиц на начало каждого ближнего удара. Удар не запускается при недостаточной выносливости, смерти, паузе, неготовом профиле или отказе атомарного сохранения; отказ восстанавливает значение выносливости и состояние истощения.
- [x] Добавлена editor-проверка отказа записи, успешного повтора, порога 8 единиц и исчерпания до нуля; подключена к существующему `Island Survival/Проверить подбор в LAN`. ROADMAP отражает сделанный подблок и остающиеся блокирование/проверку Unity.
- [x] `git diff --check` прошёл. Статически прослежено, что мобильный и клавиатурный ввод сходятся в `Gather`, а расход сохраняется до запуска анимации и сетевого удара.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять отсутствуют.
- [ ] Не выполнялись C#-компиляция, editor-сценарий, проверка сохранения после перезапуска и LAN-тест на двух устройствах.

Ограничения. Это завершает только подблок выносливости на удар; активное блокирование/парирование не реализовано. LAN-авторитетность расхода выносливости атакующего не подтверждена: гостевой профиль сейчас локальный, а хост не ведёт авторитетный профиль виталов каждого участника. Требуется отдельный механизм серверного состояния участника до включения серверной проверки этого расхода.

Следующая задача — выполнить общее editor-меню в Unity, проверить сохранение и повтор удара после отказа/перезапуска, затем на двух LAN-устройствах проверить атаку и расход выносливости; после этого продолжить блокирование/парирование с серверным состоянием участника.

# 2026-12-15 — Ограничение запросов ближнего боя в LAN

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, статус ветки и Git-история; подтверждена `feature/unity-migration`, чужих изменений в рабочем дереве не было.
- [x] Проверены следующие игровые пункты и их реальные зависимости. «Спящий персонаж при выходе» требует отсутствующего постоянного серверного тела/профиля участника; LAN-удар уже имеет серверный маршрут, поэтому выбран незавершённый подпункт сетевой серверной валидации.
- [x] `ReceiveMelee` теперь применяет per-sender token bucket к каждому входящему пакету (burst 2, пополнение 2/с), включая некорректные. Состояние лимита сбрасывается при отключении участника и при сбросе сессии.
- [x] `ResolveMelee` резервирует cooldown только после проверки отправителя/цели, вида оружия, позиции, дистанции, направления и препятствий; отвергнутые запросы не блокируют следующий корректный удар.
- [x] В `CheckMeleeValidation`, уже вызываемый `Island Survival/Проверить подбор в LAN`, добавлена проверка burst/refill лимита. ROADMAP отражает закрытый кодовый подблок и незавершённые Unity/LAN-проверки.
- [x] `git diff --check` прошёл; статически сверены реальные точки вызова `ReceiveMelee` → `ResolveMelee`, общий `MessageBudget`/`SpendToken`, и очистка состояния в `RemovePeer`/`ResetClientSync`.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-меню не запускались. Удар, лимит, cooldown и урон между устройствами не проверялись в LAN.

Ограничения. Клиентский урон всё ещё зависит от последних принятых host pose samples; серверный код не моделирует серверный профиль виталов каждого гостя и поэтому не гарантирует транзакционную долговечность состояния между отключением/перезапуском. Статический анализ не подтверждает Unity runtime.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, проверить бурст/восстановление лимита и отказ геометрически некорректного запроса в Unity; затем проверить удары и подтверждённое здоровье между двумя LAN-устройствами. После этого продолжить следующий незаблокированный кодовый пункт ROADMAP.

# 2026-12-15 — Снижение здоровья по LAN-квитанции боя

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`, до начала итерации рабочее дерево было чистым.
- [x] Изучены `Receive` pose, `ResolveMelee`, `DamageRaidPeers`, `SendVitalsState`/`ReceiveVitalsState`, `SurvivalVitals` и сохранение профиля. Обнаружено, что хост отправлял гостю собственные голод, жажду и выносливость как значения цели; клиент сравнивал их со своими и отвергал квитанцию при несовпадении.
- [x] Квитанция теперь несёт только монотонный номер и абсолютное здоровье. Хост применяет урон к последнему принятому pose-sample цели, не позволяет запоздавшему pose повысить уже сниженное здоровье, клиент сохраняет только здоровье и оставляет остальные локальные виталы нетронутыми.
- [x] Запись здоровья цели транзакционна: при отказе восстанавливается предыдущее значение; подтверждённое нулевое здоровье сохраняется без нормализации к единице. Существующий editor-сценарий дополнен отказом и успешной записью нулевого здоровья; проверка новых правил снижения/монотонности добавлена в уже подключённый `CheckCombatReceiptValidation`.
- [x] ROADMAP уточнён по изменённому контракту и ограничениям LAN.
- [x] `git diff --check` прошёл; статически сверены регистрацию `sandbox.vitals1`, сериализованный размер (ulong + float), отправитель, существующие вызовы `TryApplyCombatVitals` и новый вызов `TryApplyCombatHealth`.
- [ ] Unity Editor/Player и `dotnet`, `csc`, `mcs` отсутствуют. Компиляция и editor-меню не запускались; сохранение после перезапуска и LAN на двух устройствах не проверялись.

Ограничения. Pose здоровья гостя задаётся клиентом, поэтому это не устойчивый серверный профиль. Для операции нет подтверждения и повтора после потери пакета либо отказа локальной записи; атакующий может повторить запрос, но квитанция не восстанавливает долговечное состояние при отключении/перезапуске. Рантайм-смерть и возрождение при нуле здесь не подтверждены.

Следующая задача — определить/получить контракт авторизованного backend для серверного профиля участника, журнала боевых операций и подтверждения-повтора; затем перенести расчёт и долговечное подтверждение здоровья на него и проверить восстановление потерянной квитанции в Unity и на двух устройствах.

# 2026-12-15 — Восстановление нулевого здоровья из профиля

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, статус ветки и Git-история; работа ведётся в `feature/unity-migration`, до изменений рабочее дерево было чистым.
- [x] Прослежен путь `SandboxNetwork.ReceiveVitalsState` → `PlayerInventory.TryApplyCombatHealth` → `SaveNow` → `ValidateInventory` → `Restore` → `SurvivalVitals.Restore`. Подтверждённое снижение до 0 записывалось в профиль, но при следующей загрузке отвергалось проверкой `health < 1`; прямое восстановление также поднимало здоровье до 1.
- [x] Валидатор профиля принимает здоровье в диапазоне 0–100, сохраняя отказ для отрицательного и превышающего 100 значения. `SurvivalVitals.Restore` теперь сохраняет ноль как состояние смерти. В `CheckProfileWorldValidation` добавлены сценарии принятия нулевого и отклонения отрицательного здоровья.
- [x] Статически сверены сериализуемое поле `SaveData.health`, единственный профильный диапазон, вызовы `SurvivalVitals.Restore` и обработчик нулевого здоровья; `git diff --check` прошёл.
- [ ] Unity Editor/Player и `dotnet`, `csc`, `mcs` отсутствуют. `CheckProfileWorldValidation`, компиляция, перезапуск профиля и LAN на двух устройствах не запускались.

Ограничения. Исправление позволяет корректно загрузить сохранённое состояние смерти, но не делает профиль участника серверно-авторитетным и не добавляет повтор квитанции боя после потери сетевого ответа. Проверка editor-сценария остаётся необходимой в Unity.

Следующая задача — выполнить `CheckProfileWorldValidation` в Unity и проверить профиль с нулевым здоровьем после перезапуска; затем получить контракт серверного профиля участника с журналом боевых операций и подтверждением/повтором, поскольку текущий проект не содержит исходников авторизованного backend.

## 2026-12-15 — Согласованность сохранённого спального мешка

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал; подтверждены ветка `feature/unity-migration` и состояние рабочей копии до изменений.
- [x] Изучен `ValidateInventory` и реальный путь `SaveNow` → `Restore`: мешок восстанавливается только при совпадении сцены профиля со сценой игрока, но валидатор до этого допускал `hasBag=true` при `hasPosition=false`. Это давало частично повреждённое состояние, которое тихо теряло мешок при загрузке.
- [x] `ValidateInventory` теперь отклоняет сохранённый мешок без связанной позиции/сцены до любого восстановления; добавлен случай отказа в `CheckProfileWorldValidation`. Формат и версия профиля не изменены; legacy v1 без необязательных полей остаётся разрешён.
- [x] ROADMAP уточнён по проверяемому инварианту.
- [x] `git diff --check` прошёл. `command -v` не обнаружил `Unity`, `UnityEditor`, `dotnet`, `csc` или `mcs`.
- [ ] Не запускались компиляция C#, editor-меню, загрузка профиля после перезапуска или проверка на устройствах.

Ограничения. Unity Editor/Player и C#-компиляторы отсутствуют; статический анализ не подтверждает выполнение `JsonUtility` или editor-сценария. Связанный блок смерти/мешка с лутом остаётся заблокированным: потеря инвентаря и запись отдельных мировых стопок выполняются раздельно, поэтому необходим durable idempotency journal, объединяющий профиль смерти с `DropPersistence`.

Следующая задача — выполнить `CheckProfileWorldValidation` в Unity и проверить legacy v1 после перезапуска; затем реализовать и проверить идемпотентную транзакцию смерти между профилем игрока и сохранением стопок. Для неё требуется сначала спроектировать durable-журнал/восстановление в обоих хранилищах; Unity runtime-проверка обязательна.

## 2026-12-15 — Сезонный холод, жара и снег

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный статус ветки и Git-история; подтверждена `feature/unity-migration`, рабочая копия до изменений была чистой.
- [x] Изучены `IslandAtmosphere`, `SurvivalVitals`, вызовы `CalculateAirTemperature` и подключение `CheckWeatherCalculation` к существующему editor-меню. Климат уже синхронизировал часы LAN, но температура зависела только от времени суток и облачности; снегопада не было.
- [x] Добавлен детерминированный 360-дневный сезонный температурный сдвиг на общих часах мира. Холодная и жаркая погода продолжает поступать в существующую механику климатического воздействия на виталы.
- [x] Добавлен ограниченный снежный ParticleSystem (до 256 частиц) отдельно от дождя; интенсивность зависит от осадков, температуры и ветра. HUD показывает «Снег» при холодных осадках. Созданные объекты и материалы освобождаются при уничтожении атмосферы.
- [x] Расширен `CheckWeatherCalculation`: перебираются год и часы суток, проверяются диапазон температуры, наличие снега и жарких условий вместе с дождём, штормом, туманом и ветром. Существующие двухпараметрические вызовы температуры сохранены через совместимую перегрузку.
- [x] ROADMAP обновлён по реализованному коду и обязательной Unity-проверке.
- [x] `git diff --check` прошёл; статически прослежены вызов расчёта от `worldHours`, общий LAN-источник времени, климатический путь `SurvivalVitals` и вызов редакторской проверки из общего меню.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; C#-компиляция, editor-сценарии, Play Mode, визуальная оценка снега и устройства iOS/Android не проверялись.

Ограничения. Эффекты осадков привязаны к камере и не проверяют укрытие; снега на поверхности и сезонных изменений ландшафта нет. Статический анализ не подтверждает Unity runtime или мобильную производительность. Настройка климатического цикла изменила рассчитанную температуру, но формат профиля не менялся.

Следующая задача — запустить `CheckWeatherCalculation` и `CheckSurvivalTickSave` в Unity, проверить зимний снег, летнюю жару и воздействие температуры на виталы; затем продолжить следующий незавершённый кодовый блок ROADMAP.

## 2026-12-15 — Переходы покрытий биомов острова

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код, Git-статус и история; подтверждена ветка `feature/unity-migration`, до начала итерации изменений в рабочей копии не было.
- [x] Изучены `WorldSetupEditor.Generate`, `IslandEnvironment.Generate`, alphamap-блоки 64×64 и общий editor-меню проверок. Рельеф уже детерминирован по seed, но Terrain использовал лишь траву/песок/камень; отдельные переходы сухих равнин и заболоченных низин отсутствовали.
- [x] Добавлены 5 нормализуемых покрытий Terrain: лесная трава, песчаный берег, скалы гор, сухая равнина и заболоченная низина. Вес выбирается по высоте, уклону и детерминированному шуму влажности; расчёт не создаёт массив на каждый пиксель. Alphamap остаётся блочным и ограничен временным буфером 80 КиБ вместо 5 МиБ.
- [x] Добавлена `CheckBiomeWeights` для чистых примеров берега, гор, болота, сухой равнины и смешанного перехода; подключена к общему editor-меню. Проверка alphamap бюджета согласована с пятью слоями и отношением полного буфера к плитке.
- [x] ROADMAP уточнён: кодовая часть биомных покрытий закрыта, визуальная Unity-проверка остаётся отдельной.
- [x] `git diff --check` прошёл. Статически прослежены вызов расчёта на каждом alphamap-пикселе, пять индексов слоёв и регистрация проверки в меню.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; editor-меню, компиляция, визуальная оценка покрытий и генерация сцены не выполнялись. Генератор также требует отсутствующие GLB моделей исследовательской и оружейной станций.

Ограничения. Это покрытие биомов Terrain, не отдельные игровые регионы, снег на поверхности или распределение ресурсов по биомам. Статическая проверка не подтверждает Unity-импорт, внешний вид и мобильную производительность.

Следующая задача — проверить переходы биомов на нескольких seed в Unity после восстановления шести отсутствующих GLB станций и выполнить общую проверку климата из предыдущей записи; затем продолжить следующий незаблокированный кодовый блок ROADMAP.

## 2026-12-15 — Согласованность теплового комфорта и укрытия

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный код и Git-история; подтверждены ветка `feature/unity-migration` и чистое исходное рабочее дерево.
- [x] Прослежен путь `IslandAtmosphere` → `SurvivalVitals.TickSurvival` и HUD. Найдено расхождение: расчет стресса применял влажность с поправкой на облачность/укрытие через `CalculateShelterHumidity`, а опубликованный `ThermalComfort` оценивал сырую влажность отдельно.
- [x] `ThermalComfort` теперь использует общий environmental-расчёт поверх `CalculateShelterHumidity`, поэтому HUD отражает ту же влажность среды, что и климатическое воздействие на здоровье/жажду.
- [x] Расширен существующий `CheckThermalComfort`: добавлены проверки улучшения комфорта под укрытием в дождь, отсутствия искусственной защиты в ясную погоду и безопасного fallback для некорректной облачности. Проверка уже вызывается общим меню `Island Survival/Проверить подбор в LAN`; формат сохранения и сетевой протокол не изменены.
- [x] ROADMAP уточнён по используемой общей поправке влажности.
- [x] `git diff --check` прошёл; статически сверены свойство HUD, формулы `CalculateShelterHumidity`/`CalculateEnvironmentalThermalComfort`, порядок вызова и подключение `CheckThermalComfort` к editor-меню.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; компиляция C#, editor-меню и Play Mode не запускались. Не выполнялась проверка на устройствах.

Ограничения. Это согласует расчёт показателя HUD с существующей моделью облачной сырости и укрытия; реальное намокание одежды/предметов, температура поверхностей и проверка визуального поведения укрытий не реализованы. Статический анализ не подтверждает Unity runtime.

Следующая задача — выполнить `CheckThermalComfort`, `CheckShelterExposure`, `CheckShelterRaycast`, `CheckClimateExposure` и `CheckWeatherCalculation` в Unity; затем проверить HUD под дождём и под крышей в Play Mode и продолжить следующий незаблокированный кодовый блок ROADMAP.

## 2026-12-15 — Блокировка следующего игрового блока: тайник

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая ветка, состояние рабочей копии, последние коммиты и исходники контейнеров/станций.
- [x] Проверена следующая незавершённая самостоятельная задача игрового раздела: тайник на 6 слотов. ROADMAP уже фиксирует отсутствие отдельного типа и модели, а профиль, снимок станций и LAN-маршрутизация используют явный набор текущих контейнеров.
- [x] Подтверждено, что простой кодовый обход через обычный ящик не даёт безопасной идентичности/миграции и не обеспечивает полномочия хоста. ROADMAP дополнен точной блокировкой и необходимыми входными условиями; исходники игры не менялись.
- [x] `git diff --check` прошёл; `git status` и ветка перепроверены. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны.
- [ ] Компиляция, editor-сценарии, Unity runtime и LAN на устройствах не запускались.

Ограничения. Полноценный блок требует отдельной модели тайника или принятого временного решения по ассету, схемы совместимой миграции профиля/станций и сетевого контракта хостовых операций. Создание неполного типа без этих элементов может потерять данные и нарушить LAN-инварианты.

Следующая задача — получить модель тайника и утвердить совместимый формат его идентичности/слотов в профиле и снимке станций; затем реализовать весь host-authoritative жизненный цикл (создание, загрузка, переносы, отказ/повтор, старые профили) с editor-сценариями и проверить в Unity на двух устройствах.
# 2026-12-15 — Биомная плотность потоковой травы

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, статус и история Git; подтверждена `feature/unity-migration`, исходная рабочая копия была чистой.
- [x] Изучены `IslandEnvironment.CalculateBiomeWeights` и `IslandGrass.Generate`: Terrain уже различал пять покрытий, но визуальная трава размещалась независимо от биома и могла равномерно появляться на берегу, болоте, сухой равнине и склонах.
- [x] Потоковый генератор травы теперь применяет детерминированный вес лесного покрытия по высоте, уклону и тому же шумовому входу влажности. Вероятностный отбор не меняет максимальную вместимость/память буфера плитки. Добавлены проверки нулевой плотности четырёх неподходящих типов поверхности и ненулевой лесной плотности в переходной зоне.
- [x] ROADMAP обновлён; форматы сохранений и LAN-протокол не затронуты.
- [x] `git diff --check` прошёл; статически сверены `Terrain.SampleHeight`, `GetSteepness`, детерминированный PRNG плитки, лимит матриц и подключение `CheckGrassStreaming` к меню.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и editor-меню не запускались. Внешний вид на разных seed, GC Alloc и FPS на iOS/Android не проверялись.

Ограничения. Расчёт веса повторяет пороги лесного веса Terrain, но берет мировые высоту и уклон и координатный шум плитки; статический анализ не подтверждает полное совпадение слоя на границах alphamap или производительность устройства.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая `CheckGrassStreaming`, затем визуально проверить траву на берегу, болоте, равнине и в лесу на нескольких seed в Unity; после этого выполнить заблокированные климатические и биомные проверки, указанные в ROADMAP.

## 2026-12-15 — Повторная проверка блокировки тайника

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены актуальная ветка, состояние Git и история. Работа ведётся в `feature/unity-migration`, чужих изменений до этой записи не было.
- [x] Проверены следующая незавершённая игровая задача и реальные источники станций/контейнеров. Тайник требует отдельного вида в профиле и сетевом снимке, совместимой миграции и хостового LAN-контракта; в проекте нет утверждённой схемы и модели. Создание через существующий тип ящика нарушило бы идентичность и совместимость данных.
- [x] Повторная проверка `command -v` не обнаружила `Unity`, `UnityEditor`, `dotnet`, `csc` или `mcs`. Следовательно, нельзя выполнить компиляцию или редакторские проверки, необходимые для независимой проверки кода.
- [x] ROADMAP дополнен повторно подтверждёнными входными условиями блокировки. Игровые исходники не менялись.
- [x] `git diff --check` прошёл; ветка и рабочее дерево проверены. Коммит и push не выполнялись.
- [ ] Не запускались компиляция C#, Unity Editor-сценарии, runtime, LAN или проверки устройств.

Ограничения. Полноценный следующий игровой блок заблокирован отсутствующими ассетом и согласованной схемой. Остальные доступные пункты roadmap требуют Unity Editor/Player, целевых устройств или профайлера; статически объявлять их пройденными нельзя.

Следующая задача — получить финальную модель тайника и утвердить совместимый формат его идентичности/слотов в профиле, снимке станций и LAN-операциях; затем реализовать полный хост-авторитетный жизненный цикл с проверками отказа/повтора и миграции. После этого выполнить Unity-приёмку на двух устройствах.
## 2026-12-15 — Блокировка следующего полноценного блока в текущей среде

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая ветка, состояние рабочей копии, последние коммиты и актуальные источники. Подтверждена `feature/unity-migration`, исходная рабочая копия чистая.
- [x] Сверены незавершённые пункты roadmap с кодом и предыдущими записями. Ближайшая независимая игровая задача — тайник на 6 слотов — уже зафиксирована заблокированной: нет отдельной модели и принятой схемы идентичности/миграции профиля, снимка станций и LAN-операций.
- [x] Проверки `CheckProfileWorldValidation`, LAN-синхронизации, климатических расчётов, потоковой видимости и биомов уже существуют и подключены; оставшиеся действия в этих направлениях требуют Unity Editor/Player, перезапуска профиля либо целевых устройств. Сетевой блок гостевого устойчивого профиля требует отсутствующий backend. Самостоятельной незавершённой кодовой задачи, безопасно отделимой от этих входных условий, не выявлено.
- [x] ROADMAP уточнён: аудит `SandboxNetwork` содержит завершённые кодовые подпункты, а остаток относится к средовым проверкам или заблокированным интеграциям. Игровые исходники не менялись.
- [x] `git diff --check` выполнен; ветка и рабочая копия повторно проверены. Коммит и push не выполнялись.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция, editor-сценарии, Play Mode, LAN на устройствах и тесты после перезапуска не запускались.

Ограничения. Полноценная реализация тайника без ассета и согласованной миграции способна нарушить совместимость сохранений и полномочия хоста. Для незакрытых LAN-сценариев нужны Unity и устройства; для серверного профиля участника нужны исходники и контракт backend. Результаты этих проверок не предполагаются.

Следующая задача — получить отдельную финальную модель тайника и утвердить совместимый формат его идентичности/слотов в профиле, снимке станций и host-authoritative LAN-операциях; затем реализовать полный жизненный цикл и сценарии отказа/повтора, выполнить проверки в Unity. До этого выполнить доступные Unity-проверки из разделов LAN, аудита, климата и биомов, когда появится соответствующая среда.

## 2026-12-15 — Повторная проверка блокировки тайника

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и исходники контейнеров, профиля и LAN-маршрутизации. Работа ведётся в `feature/unity-migration`.
- [x] Проверен следующий самостоятельный игровой блок — тайник на 6 слотов. Текущие контейнеры и операции LAN используют явные типы, а отдельной идентичности тайника и схемы совместимой миграции профиля/снимка нет. Подмена типом ящика нарушит сохранность идентичности и host-authoritative контракт.
- [x] Сверены оставшиеся задачи: тело/мешок после смерти требует общей идемпотентной транзакции профиля и мира; кровати требуют ассета и серверного профиля участника; проверки LAN, профиля, климата, биомов и графики требуют Unity Editor/Player, устройств или профайлера. Отдельный полноценный кодовый блок без этих входных условий не найден.
- [x] Повторно проверены отсутствующие `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; у трёх shader отсутствуют `.meta`, отсутствуют шесть GLB станций. Эти файлы нельзя корректно сгенерировать без Unity/исходных моделей.
- [x] ROADMAP дополнен результатом проверки блокировки тайника. Игровые исходники не менялись.
- [x] `git diff --check` прошёл; ветка и рабочая копия сверены. Коммит и push не выполнялись.
- [ ] Компиляция, Unity Editor-сценарии, Play Mode, LAN на устройствах и проверка сохранений после перезапуска не запускались.

Ограничения. Полноценная реализация тайника без отдельного ассета и согласованной миграции способна нарушить совместимость сохранений и полномочия хоста. Другие оставшиеся блоки либо уже имеют зафиксированные архитектурные блокировки, либо требуют недоступной среды; результаты их проверок не предполагаются.

Следующая задача — получить финальную модель тайника и утвердить совместимый формат его идентичности/слотов в профиле, снимке станций и host-authoritative LAN-операциях; затем реализовать полный жизненный цикл с проверками отказа/повтора и миграции. Параллельно выполнить уже подготовленные editor-проверки, когда станет доступна Unity.
# 2026-12-15 — Распределение ресурсов по биомам

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный статус ветки и Git-история; подтверждена `feature/unity-migration`, чужих изменений до работы не было.
- [x] Изучены генератор terrain, `ResourceNode`, `ResourcePersistence`, `IslandFoodSources` и существующий вызов `CheckBiomeWeights`. Раскраска биомов и размещение ресурсов ранее использовали разные правила; деревья, камень, руда, ягоды и вода могли появляться вне подходящих покрытий.
- [x] Общий runtime-классификатор `IslandBiomeDistribution` используется terrain-слоями и генераторами. Детерминированный отбор размещает дерево в лесу/сухих зонах, камень и железную руду преимущественно в горах, ягоды в лесу/сухих зонах, источники воды в низинах/лесу. Существующие ResourceKind, ID узлов и формат сохранений не изменены.
- [x] Расширен `CheckBiomeWeights`: проверяются крайние покрытия, нормализация перехода и совместимость ресурсов с биомами. Проверка уже вызывается общим editor-меню. Обновлён ROADMAP.
- [x] `git diff --check` прошёл. Python статически проверил баланс скобок трёх изменённых C#-файлов, наличие связей terrain/генераторов с общим классификатором и уникальность нового GUID среди Player sidecar-файлов.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют. C#-компиляция, editor-сценарии, генерация сцены, визуальная проверка нескольких seed и устройств не выполнялись.

Ограничения. Новый расчёт влажности общий и детерминированный по координатам; он убирает ранее seed-смещённый шум влажности и может изменить границы покрытия в существующих сценах. Форматы профиля/мира не изменены. Генератор острова также блокируется отсутствующими шестью GLB моделей станций; не утверждается, что распределение проверено в Unity.

Следующая задача — восстановить шесть GLB моделей исследовательского стола и кузницы, затем в Unity выполнить `CheckBiomeWeights` и общее меню, сгенерировать несколько seed и визуально сверить размещение дерева, камня, руды, ягод и воды с биомами.

## 2026-12-15 — Проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и актуальная ветка `feature/unity-migration`. До работы незакоммиченных изменений не было.
- [x] Проверен следующий игровой пункт ROADMAP: тайник на 6 слотов. Исходники `PlayerInventory`, `SandboxNetwork` и сохранения используют конкретные идентификаторы контейнеров/станций; для тайника нет отдельного ассета и утверждённого формата профиля/снимка/LAN. Реализация на типе ящика не обеспечит безопасную миграцию и host-authoritative идентичность.
- [x] Сверены независимые незавершённые пункты: оставшиеся LAN-задачи требуют Unity/двух устройств либо серверного backend; задачи графики/ресурсов требуют Unity и отсутствующих моделей; незавершённые игровые функции требуют ассетов или ранее обозначенных контрактов. Безопасного автономного полноценного блока в текущих входных условиях не выявлено.
- [x] Проверено наличие `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: недоступны. Unity-компиляция, editor-сценарии, runtime, миграция и LAN-приёмка не запускались.
- [x] ROADMAP дополнен точными входными условиями блокировки тайника. Игровые исходники не менялись.
- [x] `git diff --check` прошёл; ветка и рабочая копия проверены. Коммит и push не выполнялись.

Ограничения. Следующий кодовый блок заблокирован отсутствующими моделью и согласованной схемой совместимости. Заявлять выполнение уже подготовленных Unity-проверок без редактора нельзя.

Следующая задача — предоставить финальную модель тайника (либо утвердить временное решение) и формат миграции его идентичности/слотов в профиле, снимке станций и LAN-контракте; затем реализовать полный жизненный цикл с отказами/повторами и проверками старых профилей. Параллельно выполнить перечисленные в ROADMAP Unity-проверки, когда будет доступна Unity Editor/Player.

## 2026-12-15 — Восстановление authored-видимости при очистке реестра

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный статус/ветка и Git-история; подтверждена `feature/unity-migration`, до начала правки рабочее дерево было чистым.
- [x] Изучены регистрация, потоковое скрытие и ограниченная очистка в `IslandObjectVisibility`. Обнаружено, что `RemoveAt` восстанавливал компоненты только активного корня: для неактивного корня `Renderer.enabled`/`LODGroup.enabled` оставались изменёнными и могли сохранить дистанционное скрытие после повторной активации.
- [x] `RemoveAt` теперь восстанавливает сохранённое authored-состояние перед освобождением снимка независимо от активности GameObject. `CheckVisibilityBudget` расширен проверками очистки для изначально выключенного Renderer, дистанционно скрытого Renderer и изначально выключенного LODGroup.
- [x] ROADMAP обновлён. `git diff --check` и статическая проверка исходников выполнены; Unity/компиляторы проверены через `command -v` и отсутствуют.
- [ ] C#-компиляция и `CheckVisibilityBudget` в Unity не запускались; повторная активация в сцене, Profiler и iOS/Android не проверялись.

Ограничения. Проверка editor-метода добавлена, но Unity не доступна. При удалении ссылка на объект Unity может уже быть уничтожена; в этом случае восстановление по сохранённому компоненту невозможно, что ожидаемо для уничтоженного корня.

Следующая задача — выполнить `CheckVisibilityBudget` и полное меню `Island Survival/Проверить подбор в LAN` в Unity, проверить повторную активацию скрытого корня, затем измерить стоимость очистки/видимости в Profiler на целевых iOS/Android устройствах. Тайник остаётся заблокирован до модели и согласованной миграции.
# 2026-12-15 — Кэширование описаний предметов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, чистое исходное рабочее дерево и последние коммиты.
- [x] Прослежены обращения `ItemCatalog.Get` из UI, инвентаря, генерации выбросов и проверки сохранений. До изменения большинство случаев создавали новый `ItemDefinition` при каждом вызове, хотя его поля неизменяемы.
- [x] Все определения предметов теперь кэшируются статически. ID, русские имена, лимиты стека и прочность сохранены. Добавлена editor-проверка, которая проходит по каждому `ResourceKind`, проверяет повторную идентичность ссылки и валидность полей; она подключена к общему меню проверок.
- [x] `git diff --check` прошёл. Статически сверены все enum-значения с ветками `Get`, инициализация кэшированных определений и вызов проверки из editor-меню.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция и запуск editor-проверок не выполнялись.

Ограничения. Проверка подтверждает статическую связность исходников, но не измеряет GC Alloc или FPS в Unity. Сериализация и форматы сохранений не менялись.

Следующая задача — выполнить общее меню `Island Survival/Проверить подбор в LAN` в Unity, включая новую проверку каталога; затем профилировать сбор мусора интерфейса на целевых мобильных устройствах.
# 2026-12-15 — Визуальный fallback источников еды без GPU instancing

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены ветка, состояние Git и история. Подтверждена `feature/unity-migration`, чужих изменений до этой работы не было.
- [x] Прослежены `ResourcePersistence.Load` → `IslandFoodSources.Generate` → `IslandFoodVisuals.Initialize` и существующий вызов `CheckInstanceBatches` из общего editor-меню. Ранее отсутствие instancing выключало только batch backend, оставляя ресурсы невидимыми; отсутствие подходящего шейдера вообще прекращало генерацию игровых источников.
- [x] Генерация больше не зависит от доступности визуального шейдера batch-системы. На устройстве без GPU instancing (или при отказе batch-ресурсов) создаются простые дочерние визуалы с повторно используемыми материалами и пределом 512 объектов; деактивация/истощение игрового узла автоматически скрывает его декор. Узлы ресурсов и коллайдеры не ограничиваются. Добавлена проверка граничных значений бюджета fallback в `CheckInstanceBatches`, вызов уже связан с общим editor-меню. Форматы сохранений и LAN не менялись.
- [x] Обновлён ROADMAP. `git diff --check` прошёл; статически проверены связи генератора, fallback-ветвей, бюджетного подсчёта и editor-проверки. Проверено наличие Unity и C#-компиляторов через `command -v`.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; компиляция и запуск `CheckInstanceBatches`/общего editor-меню не выполнялись. Поведение fallback на реальном устройстве, стоимость GameObject и визуальное качество не измерялись.

Ограничения. При превышении 512 декоративных элементов последующие визуалы не создаются; все соответствующие игровые узлы и коллайдеры сохраняются и остаются доступными. Упрощённая геометрия fallback требует проверки масштаба/вида в Unity, а устройства без instancing не проверены.

Следующая задача — выполнить общее меню `Island Survival/Проверить подбор в LAN`, включая `CheckInstanceBatches`, в Unity; затем проверить fallback на целевом устройстве без GPU instancing и оценить его визуальную читаемость и стоимость.

## 2026-12-15 — Проверка актуальности блокировки импорта Unity-ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние ветки, последние коммиты и реальные пути `WorldSetupEditor`/`PlayerInventory` для моделей станций. Подтверждена ветка `feature/unity-migration`, исходная рабочая копия была чистой.
- [x] Перепроверен следующий технический подпункт ROADMAP об импорте моделей/LOD. Все шесть GLB (`research_table_lod0–2`, `weapon_forge_lod0–2`) фактически присутствуют; предыдущая формулировка об их отсутствии была устаревшей. Для каждой модели статически проверены magic/version/полная длина GLB, JSON chunk, mesh/node и embedded buffer; пути совпадают с кодом генерации и LOD-проверкой.
- [x] Проверено наличие sidecar `.meta`: отсутствуют у шести GLB и трёх shader (`IslandGrass`, `IslandOcean`, `IslandSky`). Существующие Unity GUID вручную не менялись и новые не придумывались.
- [x] Обновлена запись ROADMAP: блокируется Unity-импорт и проверка, а не наличие моделей. Пересмотрены ближайшие задачи: полноценный тайник зависит от согласованной миграции идентичности/слотов и LAN-контракта; смерть/мешок — от общей идемпотентной транзакции; оставшиеся ближайшие пункты требуют Unity/устройств или backend.
- [x] `git diff --check` прошёл. Изменены только `ROADMAP.md` и этот журнал; коммит и push не выполнялись.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; импорт, создание `.meta`, C#-компиляция, запуск editor-меню и визуальная проверка LOD не выполнялись.

Ограничения. Структурный разбор GLB не подтверждает Unity-импорт, распознавание glTFast, корректность материалов/текстур или визуальное переключение LOD. Полноценный безопасный игровой блок в ближайших пунктах при текущих входных условиях не выявлен; не добавлялась заглушка или несогласованная схема сохранения.

Следующая задача — открыть проект в Unity, импортировать шесть GLB и три shader, позволить Unity создать `.meta`, затем выполнить `WorldSetupEditor.CheckStationLodAssets`, общее меню `Island Survival/Проверить подбор в LAN` и визуальную проверку LOD. После этого выбрать следующий доступный блок ROADMAP; для тайника предварительно предоставить ассет и согласовать миграцию профиля, снимка станций и LAN-контракта.

## 2026-12-15 — Повторная проверка блокировок следующего блока

- [x] Повторно прочитаны инструкции, дорожная карта, журнал, последние коммиты и незакоммиченный статус; подтверждена ветка `feature/unity-migration`.
- [x] Проверен следующий пункт технического аудита `CheckProfileWorldValidation`: editor-сценарий существует, подключён к `PickupTransactionChecks` и проверяет миграцию профиля до восстановления. Путь вызова `ValidateInventory` и восстановление данных статически изучены; выполнение проверки после перезапуска требует Unity.
- [x] Проверены доступные локальные инструменты: `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют. Полноценные ближайшие игровые блоки также зависят от недоступного Unity runtime, финальных ассетов или ранее обозначенной схемы профиля/LAN. Новый игровой код без проверяемого контракта не добавлялся.
- [x] ROADMAP уточняет повторную блокировку проверки и остаётся с незакрытым пунктом; результаты Unity не заявлены.
- [x] `git diff --check` прошёл; изменены только `ROADMAP.md` и `DEVELOPMENT_LOG.md`. Коммит и push не выполнялись.

Ограничения. В этой среде нельзя запустить C#-компиляцию или редакторский сценарий и проверить legacy v1 после перезапуска. Текущая сессия не предоставила Unity или ассеты/схемы для заблокированных игровых пунктов.

Следующая задача — открыть проект в Unity Editor/Player, запустить `Island Survival/Проверить подбор в LAN` (включая `CheckProfileWorldValidation`), проверить старый профиль с изученными рецептами и оплаченной плавкой после перезапуска; затем выполнить оставшиеся проверки импорта GLB/shader и LOD.

## 2026-12-15 — Геометрия открытия тумана карты одиночной игры

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены актуальная ветка, состояние Git и история. Подтверждена `feature/unity-migration`, исходное дерево было чистым.
- [x] Прослежены `RevealSoloMap`, `SoloMapCell`, `ExploreMapCells`, сохранение `exploredMap` и подключённый сценарий `CheckSoloMapSave`. Обнаружено, что открытие целых клеток только по разнице их индексов давало квадратную аппроксимацию круга и не моделировало клетки, которых касается радиус.
- [x] Область открытия теперь вычисляется как расстояние от позиции игрока до ближайшей точки площади клетки, в единицах ширины/высоты клетки. Это открывает собственную клетку игрока и корректно обрабатывает край острова; сохранение всё ещё подтверждает видимость только после успешной записи. Формат профиля v1 и LAN-карта не менялись.
- [x] `CheckSoloMapSave` расширен граничными точками окружности и сценарием игрока у края острова. Проверка не вводит новые зависимости.
- [x] Выполнены статические Python-проверки граничных расстояний и связи editor-сценария с общим меню; `git diff --check` прошёл.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; компиляция C#, запуск `CheckSoloMapSave`, проверка после перезапуска профиля и проверка на устройствах не выполнялись.

Ограничения. Статические геометрические примеры подтверждают формулу, но не Unity API/runtime, сохранение реального профиля, экранное отображение или производительность. Проверку editor-сценария нужно выполнить в Unity.

Следующая задача — выполнить полное меню `Island Survival/Проверить подбор в LAN`, включая расширенный `CheckSoloMapSave`, затем проверить открытие клетки на границе радиуса, сохранение профиля после перезапуска и поведение карты у края острова в Unity.

## 2026-12-15 — Блокировка выбора следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал разработки; изучены текущая ветка, состояние рабочей копии, последние коммиты и относящиеся к ближайшим задачам исходники. Подтверждена ветка `feature/unity-migration`.
- [x] Повторно сопоставлены незавершённые ближайшие пункты с реальными зависимостями. Тайник требует отдельной идентичности и утверждённой миграции профиля/снимка станций/LAN плюс модели. Блокирование и парирование не имеют реализованного получателя урона/согласованного сетевого контракта; следующие пункты боевого урона зависят от авторитетного сетевого пути. Проверки спальника, LAN, импорта моделей и мобильной производительности требуют отсутствующих Unity Editor/Player или устройств.
- [x] Проверено наличие `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: инструменты недоступны. Полноценный независимый блок, который можно завершить без этих зависимостей или новых утверждений схемы, по текущим входным условиям не найден. Игровые исходники не менялись, чтобы не создавать локальную заглушку, несовместимый формат или непроверяемый сетевой маршрут.
- [x] ROADMAP дополнен актуальной блокировкой выбора следующего блока и точным входным условием продолжения. `git diff --check` выполнен.
- [ ] Unity-компиляция, editor-сценарии, runtime, LAN и устройства не проверялись: соответствующие инструменты и среда отсутствуют.

Ограничения. Эта итерация не реализует игровую функцию: доступные кодовые задачи либо требуют внешних контрактов/ассетов, либо Unity-приёмки. Не заявляется выполнение Unity-проверок.

Следующая задача — открыть Unity-проект и выполнить ранее подготовленные проверки в ROADMAP (включая спальник, общее меню `Island Survival/Проверить подбор в LAN`, импорт GLB/shader и LOD). Для начала реализации тайника предоставить финальную модель (либо утвердить временное решение) и согласовать отдельные идентификаторы, миграцию профиля и снимка станций, а также host-authoritative LAN-операции.

## 2026-12-15 — Проверка следующего блока: восстановление лута после смерти

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration` и чистое исходное рабочее дерево.
- [x] Прослежены фактические вызовы `DropOnDeath` → `SaveNow` → `SpawnInventoryDrop` и `DropPersistence.TrackCreation`/`SaveLocal`. Профиль фиксирует пустой инвентарь до записи стопок мира; общего идентификатора операции и журнала повторного воспроизведения между этими хранилищами нет.
- [x] Изучен `CheckDeathDropSave`: он проверяет отказ и повтор сохранения профиля, но заменяет создание стопок тестовым callback и не покрывает сбой/перезапуск между профилем и миром.
- [x] Проверена инфраструктура проекта: нет `.asmdef`, `.csproj`, `.sln` или отдельного автоматического тестового проекта. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; Unity-компиляция и editor/runtime-проверки не запускались.
- [x] ROADMAP дополнен точным результатом аудита, блокировкой проверки и конкретным порядком продолжения. Исходники игры не менялись: общий журнал требует согласованного восстановления двух durable-хранилищ; без доступной Unity-среды нельзя скомпилировать и прогнать его crash/replay-сценарии.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Игровая транзакция смерти в этой итерации не реализована и не считается проверенной. Не выполнялись Unity Editor/Player, файловые fault-injection сценарии и LAN-тесты на устройствах.

Следующая задача — выполнить в Unity `Island Survival/Проверить подбор в LAN`, включая `CheckDeathDropSave`; затем реализовать общий идемпотентный журнал смерти с восстановлением после обрыва между записью профиля и мирового снимка и editor-проверками каждого replay-сценария.

## 2026-12-15 — Повторная проверка блокировки следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние Git и последние коммиты. Подтверждена ветка `feature/unity-migration`, рабочая копия перед изменениями была чистой.
- [x] Повторно проверены ближайшие задачи и реальные зависимости контейнеров в профиле/LAN. В Assets не найден отдельный ассет тайника; схема контейнеров и сетевые команды не дают безопасно добавить отдельный тип без согласованной миграции.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все отсутствуют. Не запускались компиляция, editor-меню, runtime или устройствовые сценарии.
- [x] Обновлена запись блокировки в ROADMAP точными входными условиями. Игровые исходники не менялись, коммит и push не выполнялись.
- [x] `git diff --check` выполнен.

Ограничения. Полноценный следующий блок зависит от недоступных ассета/согласованной схемы тайника либо Unity Editor/Player для приемочных проверок уже реализованных блоков. Результаты Unity не предполагаются.

Следующая задача — предоставить модель тайника и утвердить идентификаторы, миграцию профиля/снимка станций и host-authoritative LAN-контракт; либо открыть проект в Unity и выполнить заблокированные проверки размещения спальника, общего editor-меню, импорта GLB/shader и LOD.

## 2026-12-15 — Проверка доступности следующего блока ROADMAP

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние ветки, рабочее дерево и последние коммиты. Подтверждена ветка `feature/unity-migration`.
- [x] Просмотрены Unity README и исходники игровых систем Player, Network, Storage, а также точные ближайшие блоки ROADMAP. Тайник на 6 слотов не имеет отдельного ассета и согласованной схемы миграции профиля/снимка станций/host-authoritative LAN. Серверный профиль гостя также заблокирован отсутствием исходников backend и серверного контракта.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять инструментов отсутствуют. Проверки редактора, компиляция и runtime здесь недоступны. Браузерный прототип не выбран, поскольку AGENTS.md запрещает его дальнейшее развитие.
- [x] Обновлена ROADMAP точной блокировкой выбора следующего полноценного блока и входными условиями продолжения. Игровые исходники не менялись: добавление локальной заглушки или неподтверждённой миграции нарушило бы требования совместимости и авторитетности.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Полноценная игровая функция в доступных условиях не реализована. Статический просмотр не заменяет Unity-компиляцию, editor-сценарии, сохранение после перезапуска или проверку LAN на устройствах.

Следующая задача — открыть Unity-проект и выполнить ранее подготовленные editor-проверки; для реализации тайника предоставить модель и согласовать идентификаторы, миграцию профиля/снимка станций и host-authoritative LAN-контракт.


## 2026-12-15 — Повторная проверка блокировки следующего блока ROADMAP

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая ветка, состояние Git и последние коммиты. Подтверждена `feature/unity-migration`, до обновления документов рабочее дерево было чистым.
- [x] Сверены последние записи журнала, незавершённые блоки ROADMAP и реальные зависимости систем контейнеров/станций. Тайник на 6 слотов остаётся ближайшим самостоятельным игровым пунктом, но отдельная модель и согласованный контракт миграции профиля, снимка станций и LAN-операций отсутствуют. В `Models/Stations` есть только шесть GLB исследовательской и оружейной станций.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; все инструменты недоступны. Ближайшие реализованные блоки требуют выполнения Unity Editor/Player проверок. Новый игровой код не добавлен: без входной схемы контейнера это создало бы несовместимый формат или неполный LAN-маршрут.
- [x] ROADMAP дополнен результатом повторной проверки и наличия ассетов. Выполнен `git diff --check`; коммит и push не выполнялись.
- [ ] Unity-компиляция, editor-сценарии, runtime, импорт GLB и проверки устройств не запускались.

Ограничения. Полноценный игровой блок в текущей среде заблокирован отсутствием утверждённой модели/схемы для тайника и Unity Editor/Player для приёмки подготовленных блоков. Результаты Unity не предполагаются.

Следующая задача — открыть Unity Editor/Player и выполнить ближайшие подготовленные проверки (сначала общее меню `Island Survival/Проверить подбор в LAN`, включая климатические проверки); для реализации тайника предоставить модель и согласовать идентификаторы, миграцию профиля/снимка станций и host-authoritative LAN-контракт.

## 2026-12-15 — Повторный выбор следующего блока ROADMAP

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, состояние Git и последние записи. Активная ветка — `feature/unity-migration`, исходная рабочая копия чистая.
- [x] Сверены оставшиеся пункты ROADMAP с исходниками `Player`, `Network`, `Storage` и `Editor`. Ближайшие кодовые подпункты уже реализованы и имеют editor-сценарии, но требуют Unity-приёмки. Незавершённый тайник требует отдельного ассета и согласованной миграции идентичности/слотов в профиле, снимке станций и LAN-операциях; добавление только локального кода нарушит целостность этого блока.
- [x] Проверены локальные команды `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все недоступны. Unity-проверки, C#-компиляция, runtime и тесты устройств не запускались. Отдельных каталогов тестов, `.asmdef`, `.csproj` или `.sln` в репозитории не найдено.
- [x] Полноценный независимый следующий блок, который можно безопасно реализовать без Unity и отсутствующих схем/ассетов, не найден. Игровые исходники не менялись; документация фиксирует конкретные входные условия продолжения.
- [x] `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. В этой среде нельзя подтвердить компиляцию или запуск подготовленных editor-проверок. Финальная модель тайника и контракт миграции профиля/станций/LAN не предоставлены. Результаты Unity не предполагаются.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и выполнить агрегированное меню `Island Survival/Проверить подбор в LAN`, включая проверку спальника, профиля, карты и погодных расчётов. После приёмки вернуться к тайнику с отдельной моделью и согласовать обратимую миграцию профиля, снимка станций и host-authoritative LAN-операций.

## 2026-12-15 — Проверка следующего блока и его зависимостей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние ветки и история Git. Работа ведётся в `feature/unity-migration`, до правок рабочая копия была чистой.
- [x] Сверены незакрытые пункты ROADMAP с `SandboxNetwork`, системой станций/контейнеров, `PickupTransactionChecks` и `IslandSurvival/README.md`. Ближайший самостоятельный игровой пункт — тайник на 6 слотов; текущие контейнеры и сетевые снимки требуют отдельной идентичности и обратимой миграции, а ассет тайника отсутствует. Изменение только локального кода оставило бы профиль/LAN неполными.
- [x] Проверена тестовая инфраструктура: есть ручное агрегированное editor-меню, но отдельного `.asmdef`, `.csproj`, `.sln` или каталога тестов не найдено. Команды `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны.
- [x] По ближайшим уже реализованным задачам кодовые проверки и сценарии существуют, но ожидают выполнения в Unity; серверный профиль гостя требует backend-контракт и исходники, которых нет в проекте. Выбрать их как новый самостоятельный блок в этой среде нельзя.
- [x] Блокировка и точные входные условия продолжения записаны в ROADMAP. Игровые исходники не менялись. Коммит и push не выполнялись.
- [x] `git diff --check` прошёл.
- [ ] Unity-компиляция, editor-меню, runtime, LAN на устройствах и проверка сохранений после перезапуска не выполнялись.

Ограничения. Полноценная игровая реализация в текущей среде заблокирована недостающими моделью и согласованной схемой тайника; выполнение приёмочных проверок подготовленных блоков заблокировано отсутствием Unity Editor/Player. Эти проверки не считаются успешными.

Следующая задача — в Unity `6000.3.29f1` выполнить агрегированное меню `Island Survival/Проверить подбор в LAN` и импорт GLB/shader с проверкой LOD. Для реализации тайника предоставить модель и утвердить отдельную идентичность, миграцию профиля/снимка станций и host-authoritative LAN-операции.

## 2026-12-15 — Блокировка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md` и журнал; просмотрены незакрытые задачи ROADMAP, последние коммиты и актуальные зависимости Unity-кода. Подтверждена ветка `feature/unity-migration`, изменений рабочей копии до документирования не было.
- [x] В качестве следующей незавершённой части рассмотрен блок мобильной графики: LOD, instancing, pooling и потоковая загрузка. Его самостоятельные кодовые подпункты уже выполнены; остаток требует импорта моделей/shader и запуска editor/runtime-проверок. Следующий игровой блок «Тайник на 6 слотов» требует отсутствующую отдельную модель и согласованную миграцию идентификатора/слотов в профиле, снимке станций и LAN-операциях. Другие ближайшие задачи имеют Unity/device-зависимости либо требуют серверного контракта/backend.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все недоступны. Не запускались компиляция C#, Unity editor-сценарии, runtime, LAN или тесты устройств. Игровые исходники не менялись: без Unity нельзя завершить выбранную приёмку, а частичная реализация тайника создала бы неполную миграцию.
- [x] ROADMAP дополнен результатом выбора, конкретной блокировкой и следующим действием. `git diff --check` выполнен после обновления.

Ограничения. Полноценный игровой блок в текущей среде не реализован из-за недоступности Unity и отсутствия утверждённого контракта тайника. Статический анализ не считается Unity-приёмкой; коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить агрегированное меню editor-проверок и целевые runtime/device-проверки. Для реализации тайника предоставить ассет и согласовать идентификаторы, миграцию профиля/станций и host-authoritative LAN-операции.

## 2026-12-15 — Выбор следующего блока и блокировка Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние Git, последние коммиты и реальные пути карты/погоды/смерти. Подтверждена ветка `feature/unity-migration`, исходная рабочая копия чистая.
- [x] Сопоставлены ближайшие незавершённые пункты с исходниками: туман карты одиночной игры хранится в профиле и имеет `CheckSoloMapSave`; погодный и сезонный цикл имеет `CheckWeatherCalculation`; климатический тик профиля имеет `CheckSurvivalTickSave`. Их следующий пункт — запуск в Unity/Play Mode и проверка сохранения после перезапуска, что нельзя подтвердить статическим просмотром.
- [x] Прослежен следующий независимый кодовый блок смерти: `PlayerInventory.DropOnDeath` сначала сохраняет пустой инвентарь и точку смерти, затем создаёт мировые стопки; хостовая персистентность мира пишет их отдельно. Существующий `CheckDeathDropSave` проверяет отказ записи профиля и повтор, но не сбой/перезапуск между двумя долговечными записями. Для безопасного завершения нужен общий идемпотентный журнал и сценарии восстановления обеих сторон.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять команд недоступны. Unity-компиляция, editor-меню, Play Mode, перезапуск профиля и LAN на устройствах не запускались.
- [x] ROADMAP дополнен точной блокировкой и последовательностью следующей работы. Исходники игры не менялись, чтобы не вносить непроверяемый протокол потери/дублирования предметов. Коммит и push не выполнялись.
- [x] `git diff --check` выполнен.

Ограничения. Полноценный игровой блок в этой итерации не реализован: ближайшая по очереди работа — запуск подготовленных проверок в отсутствующем Unity Editor/Player. Не заявляются результаты компиляции, editor-сценариев, runtime, перезапуска профиля или устройств.

Следующая задача — открыть проект в Unity `6000.3.29f1`, выполнить `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave` и агрегированное меню; после этого реализовать общий идемпотентный журнал смерти с crash/replay-проверками, связывающий профиль и сохранённые мировые стопки.

## 2026-12-15 — Повторная проверка доступности полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние ветки/рабочего дерева и последние коммиты. Активна `feature/unity-migration`.
- [x] Проверены актуальные исходники и привязка `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave` к ручному editor-меню. `DropOnDeath` сохраняет новый пустой профиль прежде, чем создавать мировые стопки; между профилем и `DropPersistence` нет общей crash-safe транзакции.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие тестовых проектов/сборок в репозитории. Команды и отдельный C# test project отсутствуют. Компиляция, editor/runtime-сценарии, перезапуск профиля и устройства не выполнялись.
- [x] Полноценный следующий блок в этой среде заблокирован: ближайшая готовая работа требует Unity-приёмки, а новый маршрут смерти затрагивает сохранность предметов между двумя долговечными хранилищами и требует проверки восстановления/replay. Игровые исходники не менялись.
- [x] ROADMAP и этот журнал обновлены конкретной блокировкой и следующими действиями. `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. Результаты Unity, компиляции и runtime не предполагаются. Реализация игрового блока не завершена из-за отсутствующей Unity-среды; статический анализ не подтверждает crash-safety.

Следующая задача — в Unity `6000.3.29f1` выполнить `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave` и агрегированное editor-меню; после этого реализовать и проверить идемпотентный журнал смерти между сохранением профиля и мировых стопок.

## 2026-12-15 — Проверка доступности следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая ветка, состояние рабочего дерева, последние коммиты, Unity README и исходники игровых систем. Активная ветка — `feature/unity-migration`.
- [x] Повторно сопоставлены незавершённые пункты ROADMAP с реальными зависимостями. Готовые изменения профиля, карты, погоды и смерти ожидают editor/runtime-приёмки; транзакция смерти связывает профиль и сохранение мировых стопок и требует crash/replay-проверок. Тайник требует отдельную модель и согласованный контракт миграции профиля, снимка станций и LAN.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять команд отсутствуют. Отдельной тестовой инфраструктуры C# в проекте нет.
- [x] Полноценный независимый блок, который можно безопасно реализовать и проверить в доступной среде, не найден. Игровые исходники не менялись; ROADMAP дополнен результатом выбора и конкретным следующим шагом.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.
- [ ] Unity-компиляция, editor/runtime-сценарии, сохранение после перезапуска, LAN и устройства не проверялись.

Ограничения. Реализация следующего игрового блока заблокирована отсутствием Unity Editor/Player и входных данных для тайника. Статический анализ не подтверждает работу Unity или crash-safety; результаты тестов не предполагаются.

Следующая задача — в Unity `6000.3.29f1` выполнить `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave` и агрегированное меню; после приёмки реализовать идемпотентный crash-safe журнал смерти с проверками восстановления/replay. Для тайника предоставить модель и согласовать миграцию профиля/станций и host-authoritative LAN-контракт.

## 2026-12-15 — Повторная проверка блокировки следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние ветки/рабочего дерева, последние коммиты и Unity README. Активна `feature/unity-migration`, исходники до этой записи не менялись.
- [x] Сверены оставшиеся действия roadmap с реальной инфраструктурой и editor-меню. Ближайшие незавершённые проверки уже подготовленных систем требуют Unity Editor/Player и проверки после перезапуска профиля; отдельной `.sln`, `.csproj` или `.asmdef` тестовой сборки нет. Отдельная модель тайника и утверждённая схема миграции профиля/снимка станций/LAN также отсутствуют.
- [x] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны. Компиляция C#, editor-сценарии, runtime, LAN и проверка на устройствах не запускались. Игровые исходники не менялись, поскольку доступного способа завершить и проверить независимый полноценный блок нет.
- [x] ROADMAP дополнен результатом проверки и последовательностью следующего действия. `git diff --check` выполнен после обновления.

Ограничения. Полноценная игровая реализация в этой итерации заблокирована Unity Editor/Player; отдельный блок тайника дополнительно заблокирован отсутствующими моделью и согласованной миграцией. Статический анализ не считается компиляцией или Unity-приёмкой; результаты тестов не предполагаются. Коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить агрегированное меню `Island Survival/Проверить подбор в LAN` и перезапускные проверки профиля; после приёмки продолжить тайник с отдельной моделью и согласованной миграцией профиля, снимка станций и host-authoritative LAN-операций.

## 2026-12-15 — Выбор следующего блока: Unity-приёмка сохранений и климата

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены актуальная ветка, состояние рабочего дерева, последние коммиты и зависимости Unity-кода. Работа ведётся в `feature/unity-migration`, до этой итерации изменений не было.
- [x] Сверены ближайшие незавершённые пункты с исходниками: `SurvivalVitals`/`IslandAtmosphere` уже реализуют климатический стресс, укрытие и комфорт; `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave` и агрегированное меню остаются к исполнению в Unity. Проверка смерти между профилем и `DropPersistence` требует отдельного crash-safe журнала и replay-сценариев.
- [x] Проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: недоступны. Unity Editor/Player и C#-сборка в этой среде не запускались; новые игровые исходники не менялись, поскольку ближайший выбранный блок — выполнение Unity-сценариев.
- [x] ROADMAP дополнен выбранным блоком, причиной блокировки и точной последующей задачей.
- [x] `git diff --check` выполнен после обновления документации.

Ограничения. Полноценный игровой блок в этой итерации не реализован: выбранная ближайшая приемка требует Unity Editor/Player, отсутствующего на VPS. Статический просмотр кода не подтверждает компиляцию, выполнение editor-сценариев, сохранение после перезапуска, LAN или работу на устройствах. Коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave` и агрегированное меню `Island Survival/Проверить подбор в LAN`; затем реализовать идемпотентный crash-safe журнал смерти между сохранением профиля и `DropPersistence` с проверками отказа, перезапуска и replay.

## 2026-12-15 — Проверка следующего полноценного блока

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, состояние рабочего дерева, история Git и документация Unity-проекта. Активна `feature/unity-migration`.
- [x] Сопоставлены ближайшие незавершённые пункты с реальными зависимостями: подготовленные проверки сохранений, LAN и климата запускаются только из Unity Editor/Player; отдельный контейнер «Тайник» требует отдельной модели и утверждённой миграции профиля/станций/сетевого снимка; авторитетные профили гостей требуют backend-контракта и серверных исходников.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; эти инструменты недоступны. Unity-компиляция, editor/runtime-сценарии и проверки на устройствах не запускались.
- [x] Игровые исходники не менялись: доступный независимый полноценный блок, который можно реализовать и достоверно проверить в текущей среде без нарушения существующих сохранений или сетевой авторитетности, не найден.
- [x] `ROADMAP.md` дополнен актуальной блокировкой и точной последовательностью продолжения. Выполнен `git diff --check`.

Ограничения. Игровая реализация и приемочные Unity-проверки заблокированы отсутствием Unity Editor/Player и C#-компилятора. Отдельная модель тайника, согласованная схема миграции и серверный backend-контракт отсутствуют. Статический анализ не подтверждает компиляцию, поведение Unity, сохранение после перезапуска или сетевую работу. Коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и выполнить агрегированное меню `Island Survival/Проверить подбор в LAN`, включая перечисленные в ROADMAP сценарии профиля, мира, контейнеров и климата; затем реализовать crash-safe журнал смерти с отказом/повтором и replay-проверками. Для тайника предоставить отдельную модель и утвердить идентификаторы/миграцию профиля и снимка станций/LAN; для серверных профилей предоставить backend-контракт и исходники.

## 2026-12-15 — Выбор следующего блока и блокировка Unity-приёмки

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены активная ветка `feature/unity-migration`, состояние рабочего дерева, последний коммит, ближайшие незавершённые пункты и реальные сигнатуры editor-проверок.
- [x] Выбран ближайший полноценный пункт: приемка существующих транзакций сохранений, климата и синхронизации через `Island Survival/Проверить подбор в LAN`. В `PickupTransactionChecks` подтверждены вызовы `CheckSoloMapSave`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave`, `CheckVisibilityBudget` и расчёта дистанции рейда.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие отдельной C#-сборки/тестового проекта: инструменты и проект отсутствуют. Unity-проверки, компиляция, LAN и перезапускные сценарии не запускались.
- [x] Исходники игры не изменялись: выбранный блок состоит из выполнения Unity Editor-проверок, недоступных в текущей среде. Другие ближайшие полные блоки заблокированы отсутствующими ассетом и согласованной миграцией тайника либо серверным контрактом. Записана точная следующая задача.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Игровая реализация в этой итерации заблокирована отсутствием Unity Editor/Player и C#-компилятора. Статическая проверка подтверждает наличие вызовов в меню, но не прохождение тестов, корректность runtime, crash-safety, LAN или работу на устройствах. Результаты Unity-тестов не заявляются.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN` и профильные проверки после перезапуска; зафиксировать реальные результаты. После приемки реализовать crash-safe журнал смерти с отказом/повтором/replay-проверками. Тайник продолжать после предоставления отдельного ассета и согласования миграции профиля, снимка станций и LAN-контракта.

## 2026-12-15 — Повторный выбор следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены состояние Git и последние коммиты. Активная ветка — `feature/unity-migration`, рабочее дерево до правки документации было чистым.
- [x] Проверены незавершённые пункты технического аудита, игрового мира, LAN, смерти и инвентаря; просмотрены доступные editor-сценарии в `PickupTransactionChecks` и актуальный состав Unity-исходников.
- [x] Проверено наличие Unity/C# инструментов и отдельной тестовой инфраструктуры: `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`, `.sln`, `.csproj`, `.asmdef` отсутствуют. Имеющиеся игровые проверки привязаны к Unity Editor; доступной отдельной сборки C# нет.
- [x] Следующий самостоятельный кодовый блок безопасно не выделен: ближайшие завершённые реализации ожидают Unity-приёмки; crash-safe смерть требует проверки восстановления двух хранилищ; тайник требует финальную модель и совместимый host-authoritative контракт миграции.
- [x] Игровые исходники не менялись. В `ROADMAP.md` добавлены точная блокировка и следующее действие. Коммит и push не выполнялись.
- [x] Выполнен `git diff --check`.

Ограничения. Полноценная игровая реализация в этой итерации заблокирована отсутствием Unity Editor/Player и C#-компилятора. Не запускались компиляция, Unity-сценарии, runtime, LAN или проверки устройств; результатов таких проверок не заявляется.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить агрегированное меню `Island Survival/Проверить подбор в LAN` и перезапускные проверки профиля; затем реализовать идемпотентный crash-safe журнал смерти с editor-проверками восстановления/replay. Тайник продолжить после получения отдельной модели и согласования схемы профиля, снимка станций и LAN.
## 2026-12-15 — Повторная проверка выбора полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, активная ветка, последние коммиты и `IslandSurvival/README.md`. Активна `feature/unity-migration`.
- [x] Сверены оставшиеся задачи roadmap с исходниками Unity. Ближайшие открытые пункты — editor/runtime-приёмка уже реализованных транзакций сохранений, синхронизации, климата и видимости; следующие крупные системы требуют Unity runtime, целевых устройств, ассета/согласованной схемы миграции либо backend-контракта.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все недоступны. `rg --files` не обнаружил `.sln`, `.csproj`, `.asmdef` или отдельного C# test project; поиск `TODO`, `FIXME`, `NotImplementedException` в игровых Scripts/Editor не выявил незавершённых заглушек. Найденный `PickupTransactionChecks.cs` привязан к Unity Editor.
- [x] Полноценный блок игровой реализации в этой среде безопасно не выбран: кодовый путь с сохранениями или LAN нельзя достоверно собрать и проверить; Unity-приёмка является ближайшей задачей roadmap. Игровые исходники не менялись.
- [x] ROADMAP дополнен результатом проверки и точным следующим действием. `git diff --check` выполнен.

Ограничения. Не выполнялись Unity-компиляция, editor/runtime-сценарии, профилирование, перезапускные проверки, LAN и проверка на устройствах. Статический поиск не подтверждает корректность сборки или runtime. Коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить агрегированное меню `Island Survival/Проверить подбор в LAN`, включая проверки сохранений и климата, затем провести перезапускные профильные проверки и LAN-проверку на двух устройствах.

## 2026-12-15 — Проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, состояние рабочего дерева, последние коммиты и очереди незавершённых задач. Активная ветка — `feature/unity-migration`.
- [x] Изучены реальные зависимости генератора мира, проверки GLB/LOD, агрегированного `PickupTransactionChecks` и наиболее рискованных путей сохранения/DropPersistence. Ближайший блок — Unity-приёмка импортированных моделей/shader и подготовленных editor-сценариев; GLB статически проверены ранее, а генератор/editor-checks требуют импортированных Unity-ассетов.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`, `.csproj`, `.asmdef`: среда и отдельный C# test project отсутствуют. Unity-компиляция, editor/runtime-сценарии, сохранение после перезапуска, LAN и устройства не запускались.
- [x] Полноценный независимый игровой блок, который можно завершить и подтвердить доступными средствами без риска для форматов сохранения или сетевой авторитетности, не найден. Исходники игры не менялись; ROADMAP дополнен результатом выбора и блокировкой.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Следующий блок заблокирован отсутствием Unity Editor/Player и C#-компилятора. Статический анализ не подтверждает Unity-импорт, компиляцию или runtime. Для блока «Тайник на 6 слотов» дополнительно нужны отдельная модель и согласованный контракт миграции профиля/станций/LAN.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и выполнить агрегированное меню `Island Survival/Проверить подбор в LAN`, включая проверки сохранений и климата, затем провести перезапускные проверки профиля и LAN на двух устройствах. После этой приемки реализовать crash-safe журнал смерти с отказом/повтором/replay-проверками; тайник продолжать после предоставления модели и согласования миграции.

## 2026-12-15 — Проверка следующего блока и фиксация блокировки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, состояние рабочего дерева, последние коммиты и актуальные незавершённые пункты.
- [x] Сопоставлены ближайшие задачи с реальными исходниками и зависимостями: подготовленные проверки сохранений, LAN, климата, графики и LOD исполняются через Unity Editor; новые транзакции смерти/контейнеров требуют отказных и crash/replay-сценариев. Тайник на 6 слотов не имеет отдельной модели и согласованной миграции профиля/станций/LAN.
- [x] Повторно проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; инструменты недоступны. Отдельных `.sln`, `.csproj`, `.asmdef` и тестового проекта нет. Unity-компиляция и editor/runtime/LAN/device-проверки не запускались.
- [x] Полноценный игровой блок в текущей среде не реализован: ближайший блок — Unity-приёмка, которую здесь выполнить нельзя; изменение рискованных путей сохранения без компиляции и требуемых отказных проверок небезопасно. Результаты Unity-тестов не заявляются.
- [x] В `ROADMAP.md` записаны блокировка и точная следующая задача. Выполнен `git diff --check`. Коммит и push не выполнялись.

Ограничения. Unity Editor/Player и C#-компиляторы отсутствуют, поэтому импорт ассетов, компиляция, сценарии сохранения после перезапуска, LAN и проверки на устройствах не выполнены. Кроме отсутствующих инструментов, тайник требует отдельной модели и согласованного контракта миграции. Игровые исходники не менялись.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN` и сценарии перезапуска профиля/LAN на двух устройствах, записать реальные результаты и затем выбрать следующий полноценный игровой блок.

## 2026-12-15 — Выбор следующего блока и блокировка Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и активная ветка `feature/unity-migration`.
- [x] Сверены ближайшие незавершённые пункты с исходниками: `PickupTransactionChecks` вызывает проверки карты, климата, тика выживания и смерти; агрегированное меню и остальные editor-сценарии требуют Unity Editor.
- [x] Проверена среда командами `command -v` для `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; ни один инструмент не найден. Поиск Unity-проекта не обнаружил `.sln`, `.csproj` или `.asmdef` для независимой C#-проверки.
- [x] Полноценный игровой блок в текущей среде не реализован: ближайший блок — импорт ассетов и Unity-приёмка. Изменение транзакций сохранений без компиляции и требуемых отказных/replay-проверок не завершало бы безопасно связанный блок. Игровые исходники не менялись.
- [x] Обновлён раздел блокировки в `ROADMAP.md` с найденными вызовами и точным следующим действием. Выполнен `git diff --check`.

Ограничения. Не выполнялись Unity-компиляция, editor/runtime-сценарии, импорт GLB/shader, проверка после перезапуска, LAN или тесты на устройствах. Их результаты не заявляются. Коммит и push не выполнялись.

Следующая задача — в Unity `6000.3.29f1` импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN`, профильные проверки после перезапуска и LAN на двух устройствах; записать реальные результаты. Затем выбрать следующий игровой блок и реализовать с отказными и повторными проверками.

## 2026-12-15 — Проверка доступности следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены активная ветка `feature/unity-migration`, последние коммиты и чистое исходное состояние рабочего дерева.
- [x] Изучены актуальные пункты roadmap, Unity README, погодные/витальные исходники и связанные editor-проверки. Подготовленные проверки ближайших законченных реализаций требуют Unity Editor; тайник требует отдельного финального ассета и согласованной миграции профиля/станций и LAN-контракта.
- [x] Проверена среда: `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; `.sln`, `.csproj`, `.asmdef` и отдельный C# test project не обнаружены. Модели тайника среди моделей станций нет.
- [x] Игровые исходники не менялись: полноценный безопасный блок нельзя завершить без Unity-приёмки либо необходимых входных данных тайника. В `ROADMAP.md` зафиксированы блокировка и точные условия возобновления.
- [x] Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, editor/runtime-сценарии, импорт моделей/shader, проверка сохранений после перезапуска, LAN или тесты на устройствах. Статический просмотр кода не подтверждает результаты этих проверок.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и выполнить `Island Survival > Проверить подбор в LAN` с профильными сценариями перезапуска; записать фактический результат. После приемки продолжить crash-safe журнал смерти с editor-проверками. Тайник реализовывать после получения отдельной модели и утверждения схемы идентификаторов, миграции профиля/станций и host-authoritative LAN-операций.

## 2026-12-15 — Повторная проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, Git-история и исходное чистое состояние.
- [x] Изучены актуальные пункты roadmap, Unity-исходники и реальные editor-вызовы. Ближайшая задача — Unity-приёмка импортированных GLB/shader и подготовленных проверок; транзакции сохранений/LAN требуют отказных и повторных сценариев.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; инструменты недоступны. Отдельных `.sln`, `.csproj`, `.asmdef` и тестовой сборки C# нет. Тайник на 6 слотов также заблокирован отсутствующими моделью и согласованной миграцией профиля/станций/LAN.
- [x] Полноценный игровой блок, который можно безопасно реализовать и достоверно проверить здесь, не найден. Игровые исходники не менялись; блокировка и точное следующее действие внесены в `ROADMAP.md`.
- [x] `git diff --check` выполнен. Коммит и push не выполнялись.

Ограничения. Unity-компиляция, импорт ассетов, editor/runtime-сценарии, перезапускные проверки, LAN и тесты на устройствах не запускались. Результаты Unity-тестов не заявляются.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, запустить `Island Survival/Проверить подбор в LAN` и выполнить профильные проверки перезапуска и LAN на двух устройствах; затем выбрать следующий полноценный игровой блок.

## 2026-12-15 — Выбор следующего блока и блокировка Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, состояние рабочего дерева до этой записи и последние коммиты. Активна `feature/unity-migration`.
- [x] Сверены ближайшие задачи ROADMAP с реальными вызовами `PickupTransactionChecks`, `PlayerInventory.DropOnDeath`, `PlayerController.TryRespawn` и `SurvivalVitals.Respawn`. Имеющийся `CheckDeathDropSave` охватывает отказ/повтор в памяти; crash-safe журнал смерти требует дополнительного согласования восстановления профиля и `DropPersistence` после перезапуска.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; все инструменты отсутствуют. Отдельных `.sln`, `.csproj`, `.asmdef` и самостоятельного C# test project нет.
- [x] Полноценный игровой блок в этой среде не реализован: следующим пунктом остаётся импорт ассетов и Unity-приёмка реализованных сохранений/климата/LAN. Новая транзакция смерти без Unity-компиляции и crash/replay-проверок не могла бы считаться завершённой. Исходники игры не менялись.
- [x] В `ROADMAP.md` записаны причина блокировки и точные условия возобновления. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, импорт GLB/shader, editor/runtime-сценарии, проверки после перезапуска профиля, LAN или тесты на устройствах. Результаты Unity-тестов не заявляются.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN`, затем профильные проверки перезапуска и LAN на двух устройствах. После фактической приемки реализовать crash-safe журнал смерти с отказом/повтором/replay-проверками. Для тайника сначала получить отдельную модель и согласовать миграцию профиля, станций и LAN-контракт.
## 2026-12-15 — Проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `feature/unity-migration`, статус Git, последние коммиты и актуальные исходники/зависимости ближайших пунктов.
- [x] Сверены незавершённые задачи: ближайшая приёмка GLB/shader и уже подготовленных editor-проверок требует Unity Editor/Player и LAN-устройств. Журнал смерти требует crash/replay-проверок между профилем и `DropPersistence`; тайник требует отдельной модели и согласованной миграции профиля, станций и LAN.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: недоступны. Отдельной `.sln`, `.csproj`, `.asmdef` или тестовой C#-сборки нет. Полноценный игровой блок, который можно безопасно реализовать и подтвердить здесь, не найден; исходники игры не менялись.
- [x] Обновлены ROADMAP и этот журнал. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, импорт ассетов, editor/runtime-сценарии, проверки после перезапуска, LAN и тесты на устройствах. Статический анализ не подтверждает их результаты.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN`, профильные сценарии перезапуска и LAN на двух устройствах; затем реализовать crash-safe журнал смерти с отказом/повтором/replay-проверками. Для тайника нужны отдельная модель и согласованная миграция профиля/станций/LAN.

## 2026-12-15 — Блокировка ближайшей Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, исходный статус Git и последние изменения. Работа ведётся в `feature/unity-migration`, исходные файлы до этой записи не имели изменений.
- [x] Сверены ближайшие открытые пункты roadmap с реальными точками запуска: агрегированное Editor-меню `Island Survival/Проверить подбор в LAN` запускает проверки погоды, тика выживания, сохранения карты, смерти и бюджета видимости. README прямо указывает, что это Editor-сценарии, а не автоматически запускаемый CI-набор.
- [x] Подтверждена версия проекта `6000.3.29f1`; проверена папка моделей станций: доступны шесть LOD-файлов исследовательского стола и кузницы. Отдельной модели тайника нет.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; все недоступны. Отдельные `.sln`, `.csproj` и `.asmdef` не найдены.
- [x] Полноценная игровая реализация в этом ходе не выполнена: ближайшая задача требует Unity Editor/Player и LAN-устройств, а тайник дополнительно заблокирован отсутствующими моделью и согласованной миграцией профиля/станций/LAN. Игровые исходники не менялись; результаты Unity-тестов не заявляются.
- [x] В `ROADMAP.md` записаны конкретные зависимости и следующее действие. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, импорт GLB/shader, Editor/runtime-проверки, проверка после перезапуска профиля, LAN или тесты на целевых устройствах. Статические проверки подтверждают только наличие вызовов/файлов и не заменяют эти сценарии.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, запустить `Island Survival/Проверить подбор в LAN`, затем выполнить профильные проверки перезапуска и LAN на двух устройствах и записать фактический результат. После приёмки выбрать следующий самостоятельный игровой блок.

## 2026-12-15 — Повторная проверка доступности блока

- [x] Повторно прочитаны инструкции, ROADMAP, журнал, Unity README, актуальные исходники и история Git. Подтверждена ветка `feature/unity-migration`.
- [x] Проверены реальные незавершённые зависимости: агрегированные проверки и импорт ассетов требуют Unity Editor/Player; LAN-приёмка требует устройств; журнал смерти связывает профиль и `DropPersistence` и нуждается в crash/replay-проверках; тайник требует отдельную модель и согласованный контракт миграции.
- [x] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельная тестовая C#-сборка недоступны. Полноценный игровой блок, который можно безопасно реализовать и достоверно проверить в этой среде, не найден; исходники игры не менялись.
- [x] ROADMAP и журнал обновлены. Коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, импорт GLB/shader, Editor/runtime-проверки, сценарии после перезапуска, LAN или тесты на устройствах. `git diff --check` проверяет только формат diff и не заменяет эти проверки.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN` и профильные сценарии перезапуска; затем провести LAN-приёмку на двух устройствах. После фактической проверки выбрать следующий игровой блок.

## 2026-12-15 — Повторная проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, Git-история и рабочее дерево до правки документации.
- [x] Изучены актуальные пункты и зависимости: снег на поверхности отмечен отдельной задачей; `IslandAtmosphere` реализует только локальные частицы, а Terrain использует пять слоёв биомов и генератор. Сохранностные сценарии запускаются из Editor-меню `Island Survival/Проверить подбор в LAN`.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и поиск `.sln`, `.csproj`, `.asmdef`: инструменты и самостоятельный C# test project отсутствуют.
- [x] Игровые исходники не менялись: покрытие Terrain и Unity-приёмку нельзя полноценно реализовать и подтвердить без Unity в этой среде. Результаты Unity-тестов не заявляются.
- [x] Обновлён `ROADMAP.md` с причиной блокировки и точным следующим действием; `git diff --check` выполнен.

Ограничения. Не выполнялись Unity-компиляция, импорт GLB/shader, Editor/runtime-сценарии, проверки после перезапуска профиля или LAN на устройствах. Проверка ограничилась чтением исходников/вызовов и доступности инструментов.

Следующая задача — в Unity `6000.3.29f1` импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN` и профильные проверки после перезапуска; затем выбрать следующий полноценный кодовый блок. Коммит и push не выполнялись.

## 2026-12-15 — Выбор следующего блока: Unity-приёмка и импорт ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `feature/unity-migration`, рабочее дерево и последние коммиты.
- [x] Выбран следующий пункт ROADMAP: выполнить `CheckProfileWorldValidation`, импортировать GLB/shader в Unity и проверить LOD. Реальная проверка размещена в Unity Editor; GLB/shader требуют Unity-импорта и создания importer metadata редактором.
- [x] Сверены зависимости и точки проверки в `IslandSurvival/README.md`, `ROADMAP.md` и `PickupTransactionChecks.cs`. Unity Editor/Player, `dotnet`, `csc`, `mcs` и отдельный C# test project отсутствуют. Python backend-зависимости (`fastapi`, `pydantic`, `psycopg`, `httpx`) также не установлены; backend прямо обозначен как локальное хранилище снимков, а не authoritative game server.
- [x] Игровые исходники не менялись: следующий полноценный блок требует недоступной Unity-среды; реализацию или результаты редакторских/устройственных проверок без неё заявлять нельзя. Коммит и push не выполнялись.
- [x] `git diff --check` выполнен после обновления roadmap и журнала.

Ограничения. Не выполнялись Unity-компиляция, импорт GLB/shader, editor-сценарии, runtime, перезапускные проверки профиля или LAN на устройствах. Статический анализ не подтверждает прохождение этих проверок.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить `CheckProfileWorldValidation`, импорт GLB/shader и проверку LOD; затем запустить агрегированное меню `Island Survival/Проверить подбор в LAN`, включая профильные проверки сохранений и перезапуска.

## 2026-12-15 — Проверка следующего полноценного блока и блокировка зависимостей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, Git-история и рабочее дерево до правки документации.
- [x] Сверены ближайшие задачи с исходниками: расход выносливости удара уже атомарно сохраняется в `SurvivalVitals.TrySpendMeleeStamina`; `SandboxNetwork` авторитетно валидирует удары гостя и сохраняет подтверждённое здоровье. Оставшаяся часть блока рукопашного боя — блокирование — требует host-authoritative stamina/guard состояния участника, которого текущий LAN-контракт и локальный профиль гостя не предоставляют.
- [x] Проверены все пять инструментов (`Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`), наличие самостоятельного C#-проекта (`.sln`/`.csproj`/`.asmdef`) и backend-зависимости Python (`fastapi`, `pydantic`, `psycopg`, `httpx`): отсутствуют. Unity README подтверждает, что агрегированные проверки доступны только из Editor-меню; snow Terrain и GLB/shader требуют Unity-импорта/визуальной проверки, а тайник дополнительно заблокирован моделью и схемой миграции.
- [x] Полноценный игровой блок, который можно безопасно реализовать и достоверно подтвердить доступными средствами, не найден. Игровые исходники не менялись; Unity-тесты и LAN-проверки не запускались. В ROADMAP записаны результаты проверки и конкретные условия продолжения.
- [x] `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. Не выполнялись Unity-компиляция, импорт ассетов, Editor/runtime-сценарии, проверки после перезапуска, LAN на устройствах или профилирование. Статический анализ подтверждает только наличие связей в исходниках и не является результатом этих проверок.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader и выполнить агрегированные Editor-проверки. Для завершения рукопашного блока требуется авторитетный профиль участника с состоянием stamina/guard и LAN-приёмка на двух устройствах.
## 2026-12-15 — Блокировка следующего полноценного блока средой

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, статус Git и последние коммиты.
- [x] По ближайшему пункту roadmap изучены `PickupTransactionChecks` и вызовы `CheckProfileWorldValidation`, `CheckWeatherCalculation`, `CheckSurvivalTickSave`, `CheckDeathDropSave`. Все сценарии запускаются через Unity Editor; импорт GLB/shader и проверка LOD также требуют редактора.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: ни одна команда недоступна. Игровые исходники не менялись, Unity-проверки не запускались. Блок реализации заблокирован отсутствием требуемой Unity-среды; результаты не выдумывались.
- [x] В ROADMAP зафиксированы блокировка и точная задача возобновления. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись компиляция C#, Unity Editor/runtime-сценарии, импорт GLB/shader, проверка после перезапуска профиля или LAN на устройствах.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival/Проверить подбор в LAN`, затем записать фактические результаты.

## 2026-12-15 — Снежное покрытие высокогорья

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, статус Git, последние коммиты и реальные вызовы генератора Terrain/editor-проверок.
- [x] Выбран независимый подпункт блока биомов: постоянное покрытие снежных вершин. В `IslandBiomeDistribution` добавлен ограниченный расчёт покрытия по высоте и уклону с безопасным отказом на NaN/Infinity.
- [x] `IslandEnvironment` создаёт шестой TerrainLayer снега и альфа-весом заменяет только часть горного камня. Переход начинается выше 100 м над морем; крутые склоны сохраняют большую долю открытой скалы. Вес снега вычитается из горного веса, сумма слоёв остаётся нормализованной.
- [x] Editor-сценарий `CheckBiomeWeights` расширен проверкой отсутствия снега на низине, полного покрытия высокой вершины, открытой скалы на крутом склоне, NaN и суммы весов. Проверка alphamap обновлена с пяти до шести слоёв: временный блок 64×64 занимает 98 304 байта (96 КиБ), полный alphamap — 6 МиБ.
- [x] Изменены `IslandBiomeDistribution.cs`, `IslandEnvironment.cs`, `ROADMAP.md` и этот журнал. Проверено соответствие числа слоёв выделяемому массиву и вызов `CheckBiomeWeights` из общего Editor-меню; `git diff --check` завершился без ошибок.

Ограничения. Unity Editor, Unity Player и C#-компиляторы недоступны. `CheckBiomeWeights` не запускался; генерация Terrain, отображение слоя, несколько seed и производительность на iOS/Android не проверялись. Существующие сцены не мигрировали автоматически: новый слой появится при повторной генерации управляемой сцены. Сезонное изменение снежного слоя не реализовано.

Следующая задача — в Unity `6000.3.29f1` запустить `Island Survival/Проверить подбор в LAN`, проверить снежные вершины на нескольких seed и мобильную производительность, затем выполнить оставшуюся импорт/LOD-приёмку GLB и shader. Сезонное изменение покрытия Terrain требует отдельной реализации и проверки.

## 2026-12-15 — Проверка следующего блока: распределение ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальная история и рабочее дерево до правки документации.
- [x] Прослежены реальные вызовы генерации: редакторский `WorldSetupEditor.Generate(seed)` передаёт seed в `IslandEnvironment.Generate`, где seed участвует в детерминированном выборе кандидатов и размещении деревьев/камней; suitability берётся из общего `IslandBiomeDistribution`. Ягоды и вода создаются runtime отдельно из `ResourcePersistence.InitializeNodes` через `IslandFoodSources.Generate()` с фиксированным seed `42018`.
- [x] Проверен контракт постоянных идентификаторов ресурсов: `ResourcePersistence.InitializeNodes` строит ID из типа и координат узла, а эти ID используются в сохранённых ресурсных снимках. Смена seed runtime-источников без миграционной/обратносуместимой проверки может отсоединить старые остатки и таймеры от узлов, поэтому такую правку нельзя считать безопасной.
- [x] Подтверждено, что `CheckBiomeWeights` проверяет классификатор и suitability, но фактические узлы, повторяемость на нескольких seed и восстановление сохранения проверяются только в Unity. Модели исследовательской и оружейной станций необходимы генератору; ранее зафиксировано, что импорт/LOД этих моделей ещё не принят.
- [x] Проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие `.sln`, `.csproj`, `.asmdef`: инструменты и самостоятельный C# test project отсутствуют. Игровые исходники не менялись, Unity-тесты не запускались и не заявляются.
- [x] В ROADMAP добавлена конкретная блокировка и инструкция приёмки. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не выполнялись C#-компиляция, Unity Editor/Player, импорт моделей, генерация сцен, сравнение ресурсов на нескольких seed, перезапуск ресурсного профиля или мобильная проверка. Статический анализ подтверждает поток вызовов и контракт ID, но не прохождение runtime-приёмки.

Следующая задача — восстановить/импортировать модели станций в Unity `6000.3.29f1`, выполнить `Island Survival/Проверить подбор в LAN`, затем на нескольких seed сравнить размещение ресурсов по биомам и повторяемость ID, проверить восстановление сохранения после перезапуска. После этого выбрать следующий незавершённый полноценный блок. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, Git-история и чистое состояние исходников перед документацией.
- [x] Выбран ближайший незавершённый блок: Unity-приёмка импорта GLB/shader, LOD и подготовленных проверок профиля/мира. По `IslandSurvival/README.md` и `PickupTransactionChecks.cs` эти проверки запускаются вручную из Unity Editor.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие отдельной `.sln`/`.csproj`/`.asmdef`: все недоступны. Ближайшие остальные игровые задачи также требуют Unity, устройства, отдельной модели или авторитетного backend-контракта. Полноценный независимый игровой блок, который можно реализовать и достоверно проверить в текущей среде, не найден.
- [x] Игровые исходники не менялись: без доступного компилятора/редактора нельзя безопасно внедрить или принять Unity-функциональность. Обновлены ROADMAP и этот журнал; коммит и push не выполнялись.
- [x] `git diff --check` выполнен после обновления документации.

Ограничения. Не выполнялись C#-компиляция, Unity Editor/runtime-проверки, импорт GLB/shader, профильные проверки после перезапуска или LAN на устройствах. Это блокировка среды, а не успешное завершение игрового блока.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, выполнить `Island Survival/Проверить подбор в LAN` и профильные проверки после перезапуска; затем зафиксировать реальные результаты и выбрать следующий игровой блок. Коммит и push не выполнять.
## 2026-12-15 — Блокировка следующего полноценного блока: журнал смерти

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальная история и отсутствие исходных изменений до этой итерации.
- [x] Выбран следующий незавершённый полноценный блок: crash-safe транзакция смерти, связывающая сохранение инвентаря и мировых стопок. Исходники `PlayerInventory.DropOnDeath`, `SaveData`, `DropPersistence.RestoreDrops`, `TrackCreation` и `SaveLocal` подтверждают порядок: сначала сохраняется очищенный профиль, затем создаются стопки, а в LAN-хосте их снимок сохраняется отдельно.
- [x] Изучен `CheckDeathDropSave`: текущая редакторская проверка подменяет callback создания стопок и покрывает отказ/повтор записи профиля, но не отказ или перезапуск между профилем и сохранением мира. `IslandSurvival/README.md` подтверждает, что агрегированные проверки запускаются вручную из Unity Editor.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и файлов `.sln`, `.csproj`, `.asmdef`: редактор, компиляторы и отдельная тестовая инфраструктура отсутствуют. Изменение двух постоянных форматов и их replay без компиляции и проверки восстановления после перезапуска нельзя безопасно принять в текущей среде.
- [x] Игровые исходники не менялись; Unity-компиляция, Editor/runtime и LAN-проверки не запускались. В ROADMAP добавлена конкретная блокировка и порядок продолжения. Выполнен `git diff --check`; коммит и push не выполнялись.

Ограничения. Не проверены сериализация и восстановление журнала в Unity, аварийное завершение между записями, повтор после перезапуска и LAN-хост. Статический анализ подтверждает порядок вызовов, но не безопасность будущего протокола.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить `Island Survival > Проверить подбор в LAN` и `CheckDeathDropSave`; затем реализовать durable ID/журнал смерти с восстановлением на каждом шаге записи и Editor-сценариями отказа и перезапуска. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка выбора следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, история и состояние рабочего дерева до этой записи.
- [x] По текущему ROADMAP выбран ближайший блок: Unity-приёмка импортированных GLB/shader, профилей и LAN через `Island Survival/Проверить подбор в LAN`. Проверены вызовы editor-сценариев в `PickupTransactionChecks` и README, где подтверждено ручное выполнение через Unity Editor.
- [x] Прослежены реальные исходники смерти: `PlayerInventory.DropOnDeath` фиксирует пустой инвентарь и точку смерти в профиле через `SaveNow`, затем создаёт мировые стопки; `DropPersistence` отдельно сохраняет мир и восстанавливает его при старте. `CheckDeathDropSave` проверяет отказ/повтор только в памяти с подменённым callback создания стопок. Roadmap требует перед новым журналом выполнить Unity-приёмку и покрыть межфайловое восстановление/replay.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие `.sln`, `.csproj`, `.asmdef`: отсутствуют. Независимые открытые пункты зависят от Editor/Player, LAN-устройств, отсутствующего backend-контракта или отсутствующей модели тайника. Без редактора нельзя безопасно принять новый протокол двух durable-хранилищ; исходники игры не менялись.
- [x] В ROADMAP и журнал внесены конкретная блокировка и порядок продолжения. Выполнен `git diff --check`; Unity-компиляция, editor/runtime, импорт ассетов и LAN на устройствах не запускались. Коммит и push не выполнялись.

Ограничения. Статический анализ подтверждает поток вызовов, но не Unity-компиляцию, работу сериализации, crash/replay после перезапуска или сетевую корректность. Механики не объявляются проверенными на устройствах.

Следующая задача — открыть Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN` и сценарии восстановления профиля после перезапуска; затем провести LAN-приёмку на двух устройствах. После неё реализовать durable журнал смерти с отказными и replay-проверками. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка выбора полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md` и `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, статус рабочего дерева до этой записи и последние коммиты.
- [x] Проверены незавершённые игровые пункты и реальные зависимости: ближайшие кодовые блоки уже имеют реализации и editor-сценарии, но их запуск, импорт GLB/shader, LOD, восстановление после перезапуска и LAN требуют Unity Editor/Player или устройств. Тайник требует отдельной модели и согласованной миграции профиля/станций/LAN; авторитетные операции боя и выживания — серверного профиля участника.
- [x] Повторная проверка `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` не нашла доступных исполняемых файлов. Самостоятельного `.sln`/`.csproj`/`.asmdef` и тестового C#-проекта нет. Изменения долговечных протоколов смерти/контейнеров без компиляции и проверки replay после перезапуска не образуют безопасно завершённый блок.
- [x] Полноценный игровой блок, который можно реализовать и достоверно проверить доступными средствами, не найден. Игровые исходники не менялись; Unity-компиляция, editor/runtime-сценарии, импорт ассетов и LAN-проверки не запускались.
- [x] В ROADMAP и журнал внесены причина блокировки и конкретный порядок возобновления. `git diff --check` выполнен после обновления документов; коммит и push не выполнялись.

Ограничения. Текущая проверка подтверждает только доступность инструментов и статические связи в исходниках. Она не доказывает компиляцию C#, работу Unity, сохранение после перезапуска, визуальное качество или сетевую корректность на устройствах.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, выполнить `Island Survival/Проверить подбор в LAN`, затем проверить восстановление старых профилей после перезапуска и отдельную LAN-сессию на двух устройствах. После фиксации реальных результатов выбрать следующий независимый игровой блок. Коммит и push не выполнять.
## 2026-12-15 — Проверка следующего полноценного блока: взрывной обход построек

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальная история и рабочее дерево до правок.
- [x] Проверены реальные исходники `HouseBuilder`: кэш дочерних коллайдеров заполняется при создании/загрузке `Placed`, используется в `DetonateRaid`, а editor-проверка `CheckRaidDistanceCalculation` сравнивает состав с `GetComponentsInChildren`, включая выключенный дочерний коллайдер, и проверяет расчёт дистанции.
- [x] Выбран ближайший незавершённый подпункт оптимизации взрывного обхода: фактическое измерение CPU/GC Alloc в Unity Profiler и запуск агрегированного editor-меню. Кодовый кэш уже существует, поэтому не добавлялась дублирующая механика.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельные `.sln`/`.csproj`/`.asmdef`: недоступны. `CheckRaidDistanceCalculation`, Unity-компиляция и профилирование не запускались. Игровые исходники не менялись.
- [x] ROADMAP и этот журнал обновлены конкретным следующим действием; `git diff --check` выполнен.

Ограничения. Статический анализ подтверждает, что код кэширует коллайдеры, но не подтверждает компиляцию Unity, выполнение editor-сценария или эффект на CPU/GC Alloc. Устройства и Unity Profiler в этой среде недоступны. Коммит и push не выполнялись.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить `Island Survival/Проверить подбор в LAN` (включая `CheckRaidDistanceCalculation`) и измерить CPU/GC Alloc взрывного обхода в Unity Profiler на целевых мобильных устройствах; после фиксации результатов выбрать следующий полноценный блок. Коммит и push не выполнять.

## 2026-12-15 — Блокировка следующего полноценного блока: Unity-приёмка

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, последние коммиты и чистое состояние до обновления документации.
- [x] Изучены актуальные исходники `SurvivalVitals`, `IslandAtmosphere`, editor-проверки и Unity README. Температура, влажность, укрытие, тепловой комфорт и погодные воздействия уже реализованы; добавлять их повторно означало бы дублирование.
- [x] Выбрана следующая незавершённая задача из ROADMAP: Unity-приёмка `CheckProfileWorldValidation`, импорт GLB/shader и проверка LOD, после чего — агрегированное меню `Island Survival > Проверить подбор в LAN`.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`, `.csproj`, `.asmdef`: исполняемые файлы и тестовый C#-проект отсутствуют. Unity-сценарии ручные по `IslandSurvival/README.md`; без Editor/Player их выполнение и импорт ресурсов невозможны. Другие ближайшие незавершённые игровые операции требуют серверного контракта, ассета либо Unity/runtime/LAN-приёмки.
- [x] Игровые исходники не менялись: полноценный новый блок, который можно безопасно реализовать и проверить доступными средствами, не найден. Unity-компиляция, Editor/Player, импорт GLB/shader, LOD и LAN-тесты не запускались.
- [x] В ROADMAP и журнал внесены блокировка и точное следующее действие. Коммит и push не выполнялись.

Ограничения. Выполнен только статический анализ исходников и наличие инструментов; он не подтверждает компиляцию C#, поведение в Unity, загрузку профиля после перезапуска, импорт ресурсов или сетевую работу на устройствах.

Следующая задача — открыть Unity `6000.3.29f1`, выполнить `CheckProfileWorldValidation`, импортировать GLB/shader и принять LOD, затем запустить `Island Survival > Проверить подбор в LAN`; после фиксации результатов выбрать независимый полноценный блок. Коммит и push не выполнять.

## 2026-12-15 — Блокировка следующего полноценного блока: Unity-приёмка

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая история Git и ветка `feature/unity-migration`.
- [x] Выбрана ближайшая незавершённая задача: импорт GLB/shader с проверкой LOD и запуск агрегированного меню `Island Survival > Проверить подбор в LAN`. README указывает Editor-only запуск; `PickupTransactionChecks` подключает `CheckProfileWorldValidation`.
- [x] Проверены реальные пути ассетов: присутствуют GLB LOD исследовательского стола и кузницы, а также `IslandGrass.shader`, `IslandOcean.shader`, `IslandSky.shader`. Наличие файлов не заменяет импорт и проверку в Editor.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`/`.csproj`/`.asmdef`: исполняемые файлы и тестовый C#-проект отсутствуют. Unity-приёмку выполнить в этой среде нельзя.
- [x] Новый игровой код не менялся: ближайшие альтернативы зависят от Editor/Player, целевых LAN-устройств, модели либо серверного контракта. В ROADMAP и журнал внесена точная блокировка и следующий шаг.
- [x] Выполнен `git diff --check`. Unity-компиляция, Editor/runtime, импорт GLB/shader, LOD и LAN-тесты не запускались; коммит и push не выполнялись.

Ограничения. Результат подтверждает только статический анализ путей/вызовов и отсутствие инструментов. Он не подтверждает компиляцию, успешный импорт, LOD, сохранность после перезапуска или сетевую работу на устройствах.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD и запустить `Island Survival > Проверить подбор в LAN`, включая `CheckProfileWorldValidation`; затем записать фактические результаты и выбрать следующий полноценный блок. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка выбора полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, последние коммиты и отсутствие исходных изменений до этой записи.
- [x] Проверены реальные зависимости ближайших открытых задач: `CheckProfileWorldValidation`, проверки сохранений и климата, импорт GLB/shader, LOD и агрегированное меню запускаются/принимаются через Unity Editor/Player. `IslandSurvival/README.md` указывает ручной запуск Editor-проверок.
- [x] Сверены независимые альтернативы с кодом и roadmap: crash-safe смерть связывает отдельные постоянные записи профиля и мира и требует crash/replay-проверок; тайник требует отдельной модели и согласованной миграции/host-authoritative LAN; авторитетный профиль гостя требует исходников backend и серверного контракта. Другие найденные игровые пункты требуют Unity runtime, LAN-устройств или профайлера либо уже имеют реализацию и подготовленные проверки.
- [x] Проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и поиск `.sln`, `.csproj`, `.asmdef`: инструменты и самостоятельный C# test project отсутствуют. Unity-компиляция, Editor/Player, импорт ресурсов, сценарии после перезапуска, LAN и профилирование не запускались.
- [x] Полноценный игровой блок, который можно безопасно реализовать и достоверно проверить в текущей среде, не найден. Игровые исходники не менялись; ROADMAP и этот журнал дополнены точной блокировкой и следующим действием. `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. Зафиксирован результат статического анализа зависимостей и доступности инструментов, а не Unity-приёмка. Он не подтверждает компиляцию C#, работу сериализации, импорт/LOD, сохранение после перезапуска или LAN на устройствах.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранения после перезапуска и LAN на двух устройствах. После фиксации реальных результатов выбрать следующий полноценный игровой блок. Коммит и push не выполнять.
## 2026-12-15 — Повторная проверка выбора полноценного блока

- [x] По запросу повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, история Git, Unity README, реальные вызовы агрегированного `PickupTransactionChecks.Run` и ближайшие открытые пункты roadmap.
- [x] Выбрана ближайшая незавершённая задача: Unity-приёмка импорта GLB/shader и LOD, запуск `CheckProfileWorldValidation`/агрегированного Editor-меню, затем проверки профиля после перезапуска и LAN на двух устройствах. Осмотр исходников подтвердил, что Editor-проверки уже существуют и подключены; оставшиеся альтернативы требуют Unity runtime, LAN-устройств, серверного контракта или отсутствующей модели тайника.
- [x] Проверены исполняемые файлы `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие отдельного `.sln`/`.csproj`/`.asmdef`: ничего из перечисленного недоступно. Unity-компиляция, Editor/Player, импорт/LOD, перезапускные и LAN-проверки не запускались. Старый браузерный прототип не изменялся согласно инструкции проекта.
- [x] Полноценный игровой блок, который можно реализовать и достоверно проверить в текущей среде, не найден. Игровые исходники не изменялись; ROADMAP и этот журнал дополнены точным действием для возобновления. Коммит и push не выполнялись.

Ограничения. Выполнены только чтение исходников, Git-истории и проверка доступности инструментов. Это не подтверждает компиляцию C#, поведение в Unity, загрузку профиля после перезапуска, импорт GLB/shader, LOD или LAN на устройствах. По просьбе тесты не запускались сверх статических доступных проверок.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить LOD, выполнить `CheckProfileWorldValidation` и `Island Survival > Проверить подбор в LAN`, затем проверить профиль после перезапуска и LAN на двух устройствах. После записи фактических результатов выбрать следующий независимый игровой блок. Коммит и push не выполнять.

## 2026-12-15 — Проверка альтернативного блока серверного сохранения

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальная история и границы незавершённых задач.
- [x] Изучен `persistence/app.py`: модуль явно объявлен локальным хранилищем снимков, не авторитетным игровым сервером. В нём есть optimistic revision для снимков и базовая регистрация/вход с bearer-сессиями; нет реализации симуляции мира, серверной валидации игровых операций или утверждённого контракта выделенного сервера. Выдавать его за следующий завершённый игровой блок было бы неверно.
- [x] Повторно проверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельной C#-сборки/тестового проекта: инструменты и проект отсутствуют. Unity-приёмка и LAN/устройственные проверки не выполнялись.
- [x] Полноценный безопасный блок по текущей дорожной карте без Unity-приёмки или серверного контракта не найден. Игровые и backend-исходники не менялись; в ROADMAP внесена конкретная причина блокировки и следующий шаг. Коммит и push не выполнялись.
- [x] `git diff --check` выполнен после обновления документации.

Ограничения. Статический просмотр backend-файла не проверяет SQL, HTTP, аутентификацию или интеграцию. Не запускались Unity, C#-компиляция, сетевые/устройственные сценарии и тесты backend. Это не подтверждает runtime-корректность ни одной из этих систем.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить LOD, выполнить `CheckProfileWorldValidation` и `Island Survival > Проверить подбор в LAN`, после чего записать результаты перезапуска профиля и LAN на двух устройствах. Для раздела серверов до начала реализации отдельно определить авторитетный API/схему игровых операций и доступное интеграционное окружение. Коммит и push не выполнять.

## 2026-12-15 — Блокировка выбора следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `IslandSurvival/README.md`, актуальный `PickupTransactionChecks.Run`, соответствующие проверки профиля и погоды, ближайшие незавершённые пункты и история Git. Подтверждена ветка `feature/unity-migration`.
- [x] Выбрана ближайшая незавершённая задача: запуск `CheckProfileWorldValidation`, импорт GLB/shader и проверка LOD, затем агрегированное меню `Island Survival > Проверить подбор в LAN`. Код Editor-проверок существует и подключён, но для его исполнения и Unity-импорта необходим Unity Editor/Player.
- [x] Перепроверены доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие отдельного C# test project; все недоступны. Проверены независимые варианты: тайник заблокирован отсутствием модели и согласованной миграции профиля/станций/LAN, устойчивый серверный профиль участника — отсутствием backend-контракта и исходников авторитетного сервера. Реализация межфайловой транзакции смерти требует Unity-компиляции и crash/replay-проверок, недоступных в этой среде.
- [x] Безопасного полноценного игрового блока, который можно здесь реализовать и достоверно проверить, не найдено. Игровые исходники не менялись; Unity Editor/Player, импорт ассетов, editor-сценарии, перезапускные и LAN-проверки не запускались. Не заявляется результат Unity-тестов.
- [x] ROADMAP и этот журнал обновлены с блокировкой и точным следующим действием. Коммит и push не выполнялись.

Ограничения. Выполнены статический просмотр исходников и проверка наличия инструментов; они не подтверждают компиляцию или поведение Unity, импорт ресурсов, сохранение после перезапуска либо LAN на устройствах. Доступная проверка `git diff --check` выполнена после обновления документов.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранения после перезапуска и LAN на двух устройствах. Коммит и push не выполнять.

## 2026-12-15 — Блокировка выбора полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены актуальные пункты roadmap, Unity README, реальные вызовы `CheckProfileWorldValidation` и агрегированного `PickupTransactionChecks.Run`, а также последние коммиты. Подтверждена ветка `feature/unity-migration`.
- [x] Ближайший незавершённый блок — Unity-приёмка: импорт GLB/shader, проверка LOD, запуск `CheckProfileWorldValidation` и агрегированного Editor-меню, затем проверка профиля после перезапуска и LAN на двух устройствах. Проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и наличие `.sln`/`.csproj`/`.asmdef`; все инструменты и самостоятельный C# test project отсутствуют.
- [x] Проверены альтернативы: тайнику на 6 слотов нужны отдельная модель и согласованная схема миграции профиля/станций/LAN; новая транзакция между профилем и миром требует Unity-компиляции и crash/replay-приёмки. Без этих входных условий нельзя завершить независимый безопасный игровой блок.
- [x] Игровые исходники не менялись. Unity Editor/Player, C#-компиляция, импорт ресурсов, редакторские сценарии, проверки перезапуска и LAN не запускались; результаты Unity не заявляются. В ROADMAP и журнал внесены причина блокировки и следующий конкретный шаг. Коммит и push не выполнялись.

Ограничения. Выполнены только статический анализ путей/вызовов и проверка наличия инструментов. Это не подтверждает компиляцию или поведение Unity, импорт GLB/shader, LOD, сохранность после перезапуска либо LAN на устройствах.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, выполнить `CheckProfileWorldValidation` и `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. После записи фактических результатов выбрать следующий полноценный блок. Коммит и push не выполнять.
## 2026-12-15 — Отзыв сессии локального API

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; выбрана независимая часть пункта «Безопасная авторизация и сессии» в `persistence/app.py`. Проверена текущая реализация bearer-сессий: токен хранится в виде SHA-256-хэша, срок жизни задаётся БД, endpoint отзыва отсутствовал.
- [x] Добавлен `DELETE /v2/session`: маршрут требует уже проверенную bearer-сессию и удаляет из таблицы `sessions` только запись соответствующего токена; возвращает HTTP 204. Остальные активные сессии аккаунта остаются действующими.
- [x] ROADMAP дополнен выполненной частью и оставляет общую серверную авторизацию открытой до полной приёмки.
- [x] `python3 -m py_compile persistence/app.py` и итоговый `git diff --check` завершились успешно.

Ограничения. FastAPI, Pydantic, psycopg, pytest и httpx в среде отсутствуют; endpoint нельзя импортировать, интеграционно проверить через HTTP или проверить с PostgreSQL. Unity-проверки к этому backend-изменению не относятся. Это только отзыв текущей сессии: политика смены пароля, отзыв всех сессий и интеграционная проверка полного цикла остаются незакрытыми. Коммит и push не выполнялись.

Следующая задача — выполнить интеграционную проверку регистрации, входа, доступа к снимку и отзыва сессии с PostgreSQL; затем закрывать остальные требования пункта авторизации по утверждённому серверному контракту. Коммит и push не выполнять.
## 2026-12-15 — Смена пароля и отзыв сессий локального API

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; выбрано продолжение независимого backend-пункта «Безопасная авторизация и сессии». Изучены схема `accounts`/`sessions`, текущая scrypt-проверка пароля, bearer-аутентификация и endpoint отзыва текущей сессии.
- [x] В `persistence/app.py` добавлен `PUT /v2/password` с моделью смены пароля. Маршрут требует авторизованную сессию, блокирует строку аккаунта, сверяет текущий пароль через `secrets.compare_digest`, записывает новый salted scrypt-хэш и удаляет все сессии аккаунта. Обновление хэша и отзыв сессий выполняются в одной транзакции psycopg; ошибка проверки не меняет БД.
- [x] Обновлён пункт авторизации в ROADMAP. `python3 -m py_compile persistence/app.py` и `git diff --check` завершились успешно.

Ограничения. FastAPI, Pydantic и psycopg доступны как объявленные зависимости проекта, но не установлены в этой среде; PostgreSQL и HTTP-клиент для интеграционного сценария также отсутствуют. Endpoint не импортировался и не запускался, сценарии неверного текущего пароля, повторного входа с новым паролем и отказа старых сессий не проверены. Unity к этому backend-блоку не относится. Коммит и push не выполнялись.

Следующая задача — поднять persistence API с PostgreSQL в разрешённой среде и проверить регистрацию, вход с несколькими сессиями, неверный и успешный `PUT /v2/password`, отказ старых токенов, вход новым паролем и `DELETE /v2/session`; затем закрыть серверную приёмку авторизации либо записать конкретные оставшиеся дефекты. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, история и чистое исходное рабочее дерево. Изучены ближайшие задачи и текущая реализация авторизации в `persistence/app.py`, схема БД и `persistence/compose.yaml`.
- [x] Ближайший незавершённый независимый блок — интеграционная приёмка безопасной авторизации: регистрация, несколько сессий, смена пароля, отзыв токенов и owned saves. Код смены пароля и отзыва сессии уже реализован; менять его без исполнения сквозного сценария не образует проверенный полноценный блок.
- [x] Проверены окружение и средства: Python 3.10 доступен; `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn`, PostgreSQL и `psql` отсутствуют. Docker CLI обнаружен, но запуск контейнеров запрещён правилами VPS и не выполнялся. Unity/C# и отдельный C# test project недоступны; игровые пункты требуют Editor/runtime, устройств или отсутствующих входных данных (тайник — отдельная модель и контракт миграции).
- [x] Безопасный полноценный блок, который можно реализовать и достоверно проверить здесь, не найден. Игровые/API исходники не менялись; Unity и backend интеграционные тесты не запускались. ROADMAP и журнал уточнены с точным блокирующим набором зависимостей и сценарием возобновления. Коммит и push не выполнялись.

Ограничения. Выполнены только статический анализ исходников, проверка доступности программ и Python-импортов. Они не подтверждают компиляцию/работу Unity или HTTP/PostgreSQL-поведение API. `git diff --check` выполнен после обновления документации.

Следующая задача — в разрешённой среде с зависимостями из `persistence/requirements.txt` и PostgreSQL поднять persistence API и выполнить полный сценарий авторизации, смены пароля, отзыва одиночной сессии и доступа к owned save; после записи фактических результатов закрыть блок либо указать точные дефекты. Коммит и push не выполнять.

## 2026-12-15 — Проверка доступности следующего блока

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены текущая ветка `feature/unity-migration`, история Git, ближайшие незавершённые пункты и исходники, на которые ссылается приоритетный Unity-блок.
- [x] Выбран ближайший незакрытый блок: сквозная приёмка безопасной авторизации локального persistence API (регистрация, несколько сессий, смена пароля, отзыв сессий и доступ к снимку). Кодовые маршруты уже реализованы; следующий пункт ROADMAP именно интеграционный.
- [x] Проверена среда: Python 3 доступен; `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn`, PostgreSQL, `psql`, Unity Editor/Player, `dotnet`, `csc`, `mcs` и Blender недоступны. Docker не запускался в соответствии с ограничениями VPS. Игровые альтернативы требуют Unity/устройств, отсутствующего ассета или согласованного серверного контракта.
- [x] Полноценный блок нельзя достоверно реализовать или принять при доступных зависимостях. Игровые и API исходники не менялись; Unity и HTTP/PostgreSQL проверки не запускались. В ROADMAP внесена причина блокировки и следующий конкретный шаг.
- [x] `git diff --check` выполнен после обновления документации. Коммит и push не выполнялись.

Ограничения. Это проверка наличия инструментов и статический обзор исходников; она не подтверждает компиляцию Unity, работу API, SQL, авторизацию или восстановление профиля. Результаты Unity-тестов не заявляются.

Следующая задача — в разрешённой среде с зависимостями `persistence/requirements.txt` и PostgreSQL выполнить сквозной сценарий регистрации, нескольких сессий, смены пароля, отзыва текущей сессии и доступа к owned save. После фиксации результата вернуться к Unity-приёмке GLB/shader, LOD и агрегированного меню. Коммит и push не выполнять.

## 2026-12-15 — Проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md` и `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, история и состояние рабочего дерева до этой записи. Проверены актуальные пункты ROADMAP, Unity README, Editor-точки входа и исходники persistence API.
- [x] Ближайшая игровая задача — импорт GLB/shader, проверка LOD и запуск `CheckProfileWorldValidation` вместе с меню `Island Survival/Проверить подбор в LAN`. В `PickupTransactionChecks.Run` проверки подключены, но требуют Unity Editor.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: исполняемые файлы не найдены. Проверены Python-модули `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn`: все отсутствуют. Нет доступной среды PostgreSQL и самостоятельного C# test project.
- [x] Следующий независимый серверный пункт — интеграционный сценарий регистрации, нескольких bearer-сессий, смены пароля, отзыва токенов и доступа к сохранению. Он уже реализован частями, но не может быть полноценно принят без указанных зависимостей и PostgreSQL. Игровые/API исходники не менялись; Unity и HTTP/PostgreSQL проверки не запускались.
- [x] В ROADMAP и журнал внесена точная блокировка и условия возобновления. `git diff --check` выполнен; коммит и push не выполнялись.

Ограничения. Выполнены только статический просмотр кода и проверка наличия инструментов/модулей. Они не подтверждают компиляцию или runtime-поведение Unity и persistence API, импорт ресурсов, сохранение после перезапуска либо LAN на устройствах. Результаты Unity-тестов не заявляются.

Следующая задача — выполнить Unity-приёмку в Unity `6000.3.29f1`: импортировать GLB/shader, проверить LOD, запустить `CheckProfileWorldValidation` и агрегированное меню, затем проверить перезапуск профиля и LAN на двух устройствах. Если работа продолжится по backend, поднять API с `persistence/requirements.txt` и PostgreSQL и выполнить полный сценарий авторизации и доступа к owned save. Коммит и push не выполнять.

## 2026-12-15 — Повторная проверка доступности блока

- [x] Прочитаны инструкции, ROADMAP и DEVELOPMENT_LOG; подтверждены ветка `feature/unity-migration`, актуальное состояние исходников и история Git. Выбран ближайший незавершённый независимый блок — интеграционная проверка persistence API: регистрация, несколько сессий, смена пароля, отзыв токена и доступ к owned save.
- [x] Изучены `persistence/app.py`, `requirements.txt` и compose-конфигурация. Маршруты уже реализованы, но требуют FastAPI/Pydantic/psycopg и PostgreSQL. Проверка среды: Python 3.10 есть; все три пакета, `pytest`, `httpx`, `uvicorn`, PostgreSQL/`psql`, Unity Editor/Player и C#-компиляторы отсутствуют. Docker не запускался согласно ограничениям VPS.
- [x] Отдельный безопасный тестовый блок не найден: криптографические функции определены в модуле с отсутствующими runtime-зависимостями, а локальных контрактных тестов и зафиксированного внешнего криптографического контракта нет. Не добавлялись тесты, которые нельзя выполнить или которые лишь повторили бы реализацию. Игровые/API исходники не менялись.
- [x] ROADMAP дополнен причиной блокировки и точным следующим действием. `git diff --check` выполнен после обновления документации. Unity, HTTP и PostgreSQL проверки не запускались; результаты не заявляются. Коммит и push не выполнялись.

Ограничения. Статический просмотр маршрутов и наличие Python не подтверждают авторизацию, транзакции SQL, конкурентное поведение или сохранение после перезапуска. Unity-приёмка и LAN на устройствах также недоступны.

Следующая задача — в разрешённой среде установить зависимости из `persistence/requirements.txt`, поднять PostgreSQL и выполнить сквозной сценарий регистрации, нескольких сессий, неверного/успешного `PUT /v2/password`, отказа старых токенов, входа новым паролем, `DELETE /v2/session` и доступа к owned save. Затем выполнить Unity-приёмку GLB/shader, LOD и агрегированного editor-меню. Коммит и push не выполнять.

## 2026-12-15 — Проверка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, последние коммиты и чистое исходное рабочее дерево.
- [x] Выбран ближайший незакрытый блок ROADMAP: Unity-приёмка импорта GLB/shader, моделей LOD, `CheckProfileWorldValidation` и агрегированного меню `Island Survival/Проверить подбор в LAN`. Проверены реальные вызовы `PickupTransactionChecks.Run`, `WorldSetupEditor` и LOD-проверок: они используют `UnityEditor`, `AssetDatabase`, `GameObject` и runtime-сцены; проверки профиля и сетевых транзакций требуют Unity runtime.
- [x] Повторно проверены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; исполняемые файлы недоступны. Отдельных `.sln`, `.csproj` и `.asmdef` нет. Поэтому импорт, компиляция, Editor-проверки, профильный перезапуск и LAN на устройствах не выполнялись.
- [x] Полноценный безопасный блок в доступной среде не найден: ближайшие кодовые подпункты уже связаны с editor-проверками, а новые транзакции требуют компиляции и crash/replay-приёмки. Игровые исходники не менялись; результаты Unity-тестов не заявляются. В ROADMAP и журнале записана блокировка и точное действие для возобновления.
- [x] `git diff --check` выполнен после обновления документов. Коммит и push не выполнялись.

Ограничения. Выполнены только просмотр исходников и проверка наличия инструментов/проектов. Это не подтверждает корректность Unity-компиляции, импорт GLB/shader, работу LOD, профильное восстановление или LAN.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить LOD, запустить `CheckProfileWorldValidation` и полное меню `Island Survival/Проверить подбор в LAN`, затем выполнить профильные проверки после перезапуска и LAN на двух устройствах. Зафиксировать только фактические результаты; коммит и push не выполнять.

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `IslandSurvival/README.md`, модельные GLB, реальные пути их загрузки в `WorldSetupEditor`/`IslandEnvironment` и история Git. Выбрана автономная статическая часть незавершённого пункта «Проверка моделей, LOD и Unity meta-файлов».
- [x] Добавлен `tools/validate_game_models.py` без внешних зависимостей. Он валидирует GLB v2/chunk-структуру, встроенный бинарный буфер и изображения, диапазоны bufferView, треугольный режим, индексы и бюджеты для 14 используемых моделей: камень, исследовательский стол, кузница, сосна, топор и кирка.
- [x] `python3 tools/validate_game_models.py` завершился успешно: все 14 файлов структурно валидны, содержат треугольники и укладываются в бюджеты. Фактические диапазоны: камень 3000/800/200; стол 2852/1200/300; кузница 3007/1500/400; сосна 5000/1500/300; топор 4000; кирка 3111.
- [x] `python3 -m py_compile tools/validate_game_models.py` и `git diff --check` завершились успешно. ROADMAP обновлён; коммит и push не выполнялись.

Ограничения. Unity Editor/Player и C#-компиляторы недоступны. Не выполнялись Unity-импорт, генерация `.meta`, проверка материалов/шейдеров, LODGroup или визуального качества; статический GLB-анализ не подтверждает Unity runtime и устройство.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB и shader, выполнить проверку LOD и агрегированное меню `Island Survival > Проверить подбор в LAN`, включая `CheckProfileWorldValidation`; зафиксировать реальные Editor-результаты. Коммит и push не выполнять.

## 2026-12-16 — Повторная проверка доступности полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `IslandSurvival/README.md`; сверены ветка, состояние рабочего дерева, история Git и доступные исходники/проверки. Работа выполняется на `feature/unity-migration`; коммиты и push не выполнялись.
- [x] Выбран ближайший незавершённый блок: Unity-приёмка импорта GLB/shader и LOD, `CheckProfileWorldValidation`, агрегированного меню `Island Survival > Проверить подбор в LAN`, проверок профиля после перезапуска и LAN на двух устройствах.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; команды отсутствуют. Отдельных `.sln`, `.csproj`, `.asmdef` нет. Документация проекта указывает, что editor-сценарии запускаются вручную в Unity и не являются автоматическим CI-набором.
- [x] Проверены возможные независимые альтернативы: незавершённые игровые блоки зависят от Unity/runtime, LAN-устройств, профайлера, отсутствующих ассетов или серверного контракта. Persistence API требует недоступных FastAPI/Pydantic/psycopg/pytest/httpx/uvicorn и PostgreSQL; Docker запрещён инструкциями среды. Браузерный прототип не развивается согласно AGENTS.md.
- [x] Изменены только `ROADMAP.md` и `DEVELOPMENT_LOG.md`: зафиксирована блокировка и точная следующая задача. Игровой код/API не менялся, поскольку полноценный блок, который можно безопасно реализовать и подтвердить здесь, не найден.
- [x] Проверка: `git status --short --branch` и `git diff --check` выполнены; дифф содержит только эти два документа и не имеет ошибок whitespace. Unity-компиляция, Unity Editor/Player, импорт моделей, editor-сценарии, перезапускные проверки и LAN не запускались.

Ограничения: статический анализ не подтверждает компиляцию C#, работу сериализации Unity, импорт ресурсов, сохранение после перезапуска или сетевой обмен на устройствах. Не отмечать эти проверки выполненными.

Следующая задача: открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить LOD; выполнить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранение профиля после перезапуска и LAN на двух устройствах. Зафиксировать реальные результаты и после приёмки выбрать следующий кодовый блок.

## 2026-12-16 — Разделение локальной игры и LAN-профилей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; до правок изучены `git status`, полный diff шести незакоммиченных игровых файлов и журнал. Ветка — `feature/unity-migration`; существующие изменения сохранены.
- [x] Прослежены `LocalSession`, `MainMenu.LaunchIsland`, `PlayerInventory.InitializeSave/LoadDatabase`, `DropPersistence`, `ResourcePersistence`, `HouseBuilder`, `SandboxNetwork` и подключение `PickupTransactionChecks.Run` к Editor-меню. Solo при активной авторизации теперь отключает persistence API для инвентаря и использует локальную запись; профиль инвентаря получает отдельный файл для каждой сцены с чтением прежнего v1 пути.
- [x] Безопасность legacy-миграции усилена: исходный общий профиль переносится только при совпадении записанной сцены, без-сценовый или другой остров блокирует восстановление до мутации состояния, исходный файл остаётся на месте. Неуспешная запись мигрированной копии закрывает профиль. Добавлен `CheckSceneSaveMigration` для успешного переноса, чужой сцены и отсутствующей сцены; подключён к агрегированному Editor-набору.
- [x] Существующие правки Drop/Resource/HouseBuilder ограничивают удалённое чтение режимом LAN, `SandboxNetwork` не рисует LAN-статус в solo, а `CheckMeleeBudget` проверяет burst и границы пополнения токенов. Сигнатуры backend-вызовов и вход режима сверены по исходникам.
- [x] Фактические доступные проверки: `python3 tools/validate_game_models.py` — успешно, все 14 GLB соответствуют структуре и заданным бюджетам; `python3 -m py_compile tools/validate_game_models.py` — успешно; `git diff --check` — успешно.
- [ ] Unity Editor/C#-компиляция и новый `CheckSceneSaveMigration` не запускались: Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не выполнены профильный перезапуск, импорт GLB/shader, LOD и LAN на устройствах. Коммит и push не выполнялись.

Ограничения. Локальная solo-сессия авторизованного пользователя теперь использует отдельное локальное сохранение; существующая авторизованная база используется в sandbox/LAN. Legacy-файл без сцены намеренно не мигрируется автоматически, поскольку нельзя достоверно определить остров; его исходник сохраняется, а профиль блокируется. Статические проверки не подтверждают Unity-компиляцию или runtime.

Следующая задача — открыть проект в Unity `6000.3.29f1`, выполнить агрегированное меню `Island Survival > Проверить подбор в LAN`, включая `CheckProfileWorldValidation` и `CheckSceneSaveMigration`; проверить миграцию legacy-профиля и сохранение после перезапуска, затем импорт GLB/shader, LOD и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.
## 2026-12-16 — Проверка LOD и Unity sidecar

- [x] Прочитаны инструкции, ROADMAP и журнал; проверены ветка `feature/unity-migration`, актуальные пути загрузки моделей станций и LOD-порогов, состояние Git и существующие Unity sidecar.
- [x] Выбран статически завершаемый подпункт аудита моделей. `tools/validate_game_models.py` дополнен проверкой строгого уменьшения количества треугольников LOD0 → LOD2 для камня, исследовательского стола, кузницы и сосны, а также формата/уникальности GUID имеющихся `.meta` для моделей и shader.
- [x] Запуск `python3 tools/validate_game_models.py` успешен: все 14 GLB соответствуют бюджету; ряды LOD равны 3000/800/200 (камень), 2852/1200/300 (стол), 3007/1500/400 (кузница), 5000/1500/300 (сосна). Все проверенные существующие GUID валидны и уникальны.
- [x] Проверка выявила 9 отсутствующих sidecar `.meta`: шесть GLB станций и три shader. Валидатор сообщает их статусом `BLOCKED`, не создаёт GUID вручную и не принимает Unity-импорт за выполненный.
- [x] `python3 -m py_compile tools/validate_game_models.py` и `git diff --check` выполнены успешно. Коммит и push не выполнялись.

Ограничения. Unity Editor, C#-компиляторы и устройства недоступны. Не проверены Unity-импорт GLB/shader, материалы, фактическое переключение `LODGroup`, компиляция C# или Editor-сценарии. Статическое уменьшение треугольников не подтверждает визуальную корректность LOD.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать шесть GLB станций и три shader, позволить Unity создать `.meta`, проверить материалы и LOD, затем выполнить `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`; записать только фактические результаты.

## 2026-12-16 — Повторная проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `IslandSurvival/README.md`; подтверждены ветка `feature/unity-migration`, актуальные исходники и чистое исходное рабочее дерево.
- [x] Выбран ближайший незавершённый блок: Unity-приёмка GLB/shader/LOD и запуск `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированного Editor-меню LAN. Проверены реальные исходники: `PickupTransactionChecks` подключает профильные проверки к Editor-меню; загрузка станционных моделей и настройка LOD выполняются в `WorldSetupEditor`/`IslandEnvironment`.
- [x] Доступная статическая часть повторно проверена: `python3 tools/validate_game_models.py` завершился с кодом 0. Все 14 GLB укладываются в бюджеты; ряды треугольников: камень 3000/800/200, стол 2852/1200/300, кузница 3007/1500/400, сосна 5000/1500/300. Валидатор сообщил об отсутствии 9 обязательных `.meta`: шесть моделей станций и три shader.
- [x] `python3 -m py_compile tools/validate_game_models.py` и `git diff --check` выполнены. Проверка команд показала, что `Unity`, `UnityEditor`, `dotnet`, `csc` и `mcs` недоступны. Unity-импорт, C#-компиляция, Editor-сценарии, профильный перезапуск и LAN на устройствах не запускались.
- [x] Игровые исходники не менялись: полноценное завершение выбранного блока заблокировано отсутствием Unity и требуемых редакторских sidecar. ROADMAP и этот журнал дополнены фактическим результатом; коммит и push не выполнялись.

Ограничения. Python-проверка подтверждает структуру GLB и статический бюджет полигонов, но не Unity-импорт, компиляцию C#, материалы, реальное переключение LOD или сериализацию сохранений.

Следующая задача — в Unity `6000.3.29f1` импортировать шесть GLB станций и три shader, позволить редактору создать `.meta`, проверить материалы и фактическую работу LOD; затем запустить `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`, включая профильный перезапуск и LAN-проверку. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Регрессионные тесты GLB-валидатора

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `tools/validate_game_models.py`, состояние ветки/рабочего дерева и история Git. Выбрана автономная статическая часть незавершённого аудита моделей: валидатор игровых GLB не имел автоматических регрессионных тестов.
- [x] Добавлен `tests/test_validate_game_models.py` на стандартном `unittest`: успешный разбор индексированной GLB-сетки, отклонение неверной сигнатуры, внешнего буфера, bufferView вне объявленного буфера, индекса вершины вне диапазона и примитива не в режиме TRIANGLES. Валидатор сообщает путь временного fixture вместо аварии при вычислении относительного пути.
- [x] `python3 -m unittest discover -s tests -v` — успешно, 6 тестов прошли. `python3 tools/validate_game_models.py` — код 0; все 14 GLB соответствуют бюджетам, все четыре ряда LOD строго уменьшаются, все 17 обязательных `.meta` присутствуют с корректными уникальными GUID. `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` выполнены успешно. Коммит и push не выполнялись.

Ограничения. Тесты покрывают только статический Python-валидатор, не игровую логику. Unity Editor, Unity Player и C#-компиляторы недоступны; не выполнялись импорт GLB/shader, проверка материалов/LODGroup, профильные Editor-сценарии, перезапуск сохранений или LAN на устройствах. Наличие `.meta` и статическая валидность GUID не подтверждают результат импорта Unity.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, проверить импорт шести GLB станций и трёх shader, материалы и реальный LOD; запустить `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем выполнить профильную проверку после перезапуска и LAN на двух устройствах. Зафиксировать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Повторная проверка блокировки Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `IslandSurvival/README.md`, последние коммиты и реальные пути импорта моделей/проверок в `WorldSetupEditor`, `IslandEnvironment` и `PickupTransactionChecks`. Ветка — `feature/unity-migration`, исходное рабочее дерево чистое.
- [x] Повторно выполнен `python3 tools/validate_game_models.py`: успешно проверены все 14 GLB, бюджеты треугольников, четыре возрастающих по LOD ряда и все 17 обязательных `.meta` с корректными уникальными GUID. Уточнена и исправлена устаревшая запись ROADMAP о девяти отсутствующих sidecar.
- [x] `python3 -m unittest discover -s tests -v` — успешно, 6 тестов прошли. `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` выполнен без ошибок.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`, `.csproj`, `.asmdef`: отсутствуют. Unity-приёмка импорта/materials/LOD, `CheckProfileWorldValidation`, агрегированное меню, перезапускные проверки профиля и LAN на устройствах не запускались.
- [x] Полноценная следующая задача ROADMAP — Unity-приёмка моделей, шейдеров и сохранений — заблокирована отсутствием Unity Editor/Player. Другие кандидаты требуют Unity/runtime/устройств, отсутствующую модель и согласованный LAN-контракт либо backend с PostgreSQL. Игровые исходники не менялись; не заявлять статическую проверку как Unity-приёмку. После открытия Unity следующим независимым кодовым блоком выбрать crash-safe журнал смерти с проверками отказа, повтора и восстановления.
- [x] Обновлена только ROADMAP и этот журнал. Проверка `git diff --check` выполнена; коммит и push не выполнялись.

Следующая задача — открыть проект в Unity `6000.3.29f1`, выполнить импорт GLB/shader, проверить материалы и LOD, запустить `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранение после перезапуска и LAN на двух устройствах. После фактической приёмки приступить к crash-safe журналу смерти с проверками отказа/повтора/replay.

## 2026-12-16 — Статический аудит Unity metadata

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; сверены ветка `feature/unity-migration`, чистое исходное рабочее дерево и последние коммиты. Выбран независимый подпункт технического аудита Unity `.meta` из-за блокировки ближайшей Unity-приёмки.
- [x] В `tools/validate_game_models.py` GUID теперь проверяются на формат и уникальность по всем sidecar в `IslandSurvival/Assets`, сохраняя проверку наличия 17 обязательных metadata для моделей и shader.
- [x] В `tests/test_validate_game_models.py` добавлены три сценария для дубликатов GUID с разным регистром, некорректного значения и повторного поля GUID.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 9/9 успешно; `python3 tools/validate_game_models.py` — успешно, все 14 GLB в бюджетах и все четыре ряда LOD строго убывают; 105 `.meta` GUID валидны и уникальны. `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Проверка доступных инструментов подтвердила отсутствие Unity, UnityEditor, dotnet, csc и mcs. Не запускались Unity-компиляция, импорт GLB/shader, проверка материалов/реального LOD, Editor-сценарии, перезапуск профиля и LAN на устройствах. Статические проверки не считаются Unity-приёмкой.

Ограничения: изменения закрывают только статическую целостность Unity GUID и регрессии Python-валидатора; они не подтверждают Unity-импорт или игровой runtime. Коммит и push не выполнялись.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; запустить `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранение профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Проверка границ mesh-accessor в GLB

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `tools/validate_game_models.py`, его тесты, реальные GLB accessors и состояние ветки. Ветка — `feature/unity-migration`; начальное рабочее дерево было чистым.
- [x] В продолжение статического аудита моделей валидатор теперь проверяет корректность componentType/type/count, выравнивание смещений, допустимый byteStride и полное размещение каждого mesh-атрибута и индексов в пределах назначенного bufferView и embedded BIN. Для индексов отдельно проверяются unsigned SCALAR и компактное представление.
- [x] Добавлены три регрессии: accessor выходит за bufferView, смещение accessor не выровнено по компоненту, атрибут ссылается на отсутствующий accessor. Существующие fixtures обновлены до выровненной индексированной сетки.
- [x] `python3 -m unittest discover -s tests -v` — успешно, 12 тестов прошли. `python3 tools/validate_game_models.py` — код 0: все 14 GLB соответствуют бюджетам, четыре ряда LOD строго уменьшаются, все 17 обязательных `.meta` на месте, 105 GUID валидны и уникальны. `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Изменены только валидатор, его тесты, ROADMAP и этот журнал. Unity Editor/Player и C#-компиляторы не запускались: Unity-импорт, материалы, фактическое переключение LOD, Editor-сценарии профиля, сохранение после перезапуска и LAN-проверка остаются неподтверждёнными. Коммит и push не выполнялись.

Ограничения. Закрыт статический подпункт проверки размещения mesh-данных GLB; это не завершает Unity-приёмку раздела моделей и не подтверждает компиляцию или runtime.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, проверить импорт GLB и shader, материалы и фактическую работу LOD; затем запустить `CheckProfileWorldValidation`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`, проверить профиль после перезапуска и LAN на двух устройствах. Зафиксировать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Crash-safe журнал смерти

- [x] Прочитаны инструкции, дорожная карта и журнал; подтверждена ветка `feature/unity-migration`, изучены `DropOnDeath`, `SaveNow`, `SaveData`, `DropPersistence` и его восстановление/подтверждение стопок.
- [x] Профиль v1 получил необязательный валидируемый список потерянных при смерти стопок со стабильными GUID, координатами, количеством, прочностью и сроком жизни. Старые профили без этого поля остаются совместимыми. Журнал записывается в той же атомарной записи, что очищение переносимого инвентаря.
- [x] После допуска `DropPersistence` восстанавливает стопки по сохранённым ID, повторно сохраняет мир и закрывает журнал профиля только после успешной записи. Повтор после сбоя записи мира использует тот же ID и не создаёт вторую активную стопку. Для гостя LAN запись профиля сохраняется до подтверждения ID хостовым снимком; для remote world save подтверждение ожидает успешный PUT.
- [x] `CheckDeathDropSave` теперь проверяет откат журнала при отказе записи профиля и сериализацию/валидацию восстановленной записи. Добавлен `CheckDeathJournalRecovery`: отказ первой записи мира, успешный повтор и повтор закрытой операции без дубликата; проверка подключена к `Island Survival > Проверить подбор в LAN`.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 12/12 успешно; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, ряды LOD и 105 GUID; `git diff --check` — без ошибок.
- [x] Проверка доступных инструментов не обнаружила `Unity`, `UnityEditor`, `dotnet`, `csc` или `mcs`. C#-компиляция, Editor-сценарии, реальное аварийное завершение между записями, перезапуск профиля и LAN на двух устройствах не запускались. Коммит и push не выполнялись.

Ограничения. Новый протокол проверен только статически и через добавленный, но не запущенный Editor-сценарий. Подтверждение remote/LAN-пути и межзапускное восстановление требуется принять в Unity; завершение всей механики смерти, тело/мешок с лутом и устройствовая проверка остаются открытыми.

Следующая задача — открыть Unity `6000.3.29f1`, дождаться компиляции, выполнить `CheckDeathDropSave`, `CheckDeathJournalRecovery` и `Island Survival > Проверить подбор в LAN`; затем проверить аварийный перезапуск после записи профиля до записи мира и подтверждение гостевого выброса хостом в отдельной LAN-сессии. Зафиксировать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Повторная проверка следующего блока

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md` и `DEVELOPMENT_LOG.md`; изучены состояние ветки/рабочего дерева и последние записи. Выбран ближайший незавершённый блок: Unity-приёмка GLB/shader/LOD, проверка профиля и запуск Editor-сценариев crash-safe журнала смерти и агрегированного меню LAN. Сам журнал уже реализован предыдущей итерацией.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`: все пять отсутствуют. Отдельные `.sln`, `.csproj`, `.asmdef` и `.asmref` в `IslandSurvival` не найдены. Компиляция C#, Unity Editor/PlayMode, импорт ассетов, перезапускное восстановление и LAN-проверка на устройствах не выполнялись.
- [x] Рассмотрены ближайшие независимые игровые пункты ROADMAP: их реализация или полноценная приёмка требует Unity/runtime, LAN-устройств, отдельной модели либо серверного контракта. Без доступных средств нельзя завершить и проверить следующий связанный блок; реализацию без компиляции не выдавать за готовую.
- [x] `python3 -m unittest discover -s tests -v` — успешно, 12 тестов прошли. `python3 tools/validate_game_models.py` — успешно: проверены все 14 GLB, четыре ряда LOD и 105 GUID `.meta`. `git diff --check` — без ошибок. Эти проверки статические и не подтверждают Unity-импорт или игровой runtime.
- [x] Игровые исходники не менялись. ROADMAP и этот журнал дополнены фактической блокировкой и точной следующей задачей. Коммит и push не выполнялись.

Ограничения. Следующий блок заблокирован отсутствием Unity Editor/Player и C#-компилятора. Не запускались Unity-сценарии, импорт/проверка материалов и LOD, аварийное восстановление после перезапуска и LAN на устройствах.

Следующая задача — открыть проект в Unity `6000.3.29f1`, дождаться компиляции, импортировать GLB/shader и проверить материалы/LOD; выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Проверка доступности следующего блока

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md` и `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, чистое исходное рабочее дерево и последние коммиты. Выбран ближайший незавершённый блок ROADMAP: Unity-приёмка GLB/shader/LOD и проверок профиля/LAN.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`, `.csproj`, `.asmdef`, `.asmref`: все отсутствуют. Unity-компиляцию, Editor/PlayMode, импорт ассетов, проверки сохранения после перезапуска и LAN на двух устройствах выполнить нельзя.
- [x] Проверена независимая возможность работы с persistence API: модули `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn` отсутствуют; PostgreSQL недоступен. Полноценная интеграционная проверка этой альтернативы невозможна.
- [x] Доступные проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 12/12; `python3 tools/validate_game_models.py` — 14 GLB в бюджетах, четыре ряда LOD убывают, 17 нужных `.meta` присутствуют, 105 GUID валидны и уникальны; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Игровые исходники не менялись: новый игровой блок здесь нельзя полноценно скомпилировать и принять; тайник дополнительно заблокирован отсутствующими моделью и согласованной миграцией/host-authoritative контрактом. Обновлены только ROADMAP и DEVELOPMENT_LOG. Unity-приёмка не объявлена выполненной. Коммит и push не выполнялись.

Ограничения. Статические тесты проверяют Python-валидатор, а не Unity-импорт, игровые C#-пути или runtime. Не выполнялись Editor-сценарии, межзапускное восстановление профиля, LAN-проверки и устройствовое профилирование.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. После фактической приёмки выбрать следующий независимый кодовый блок. Коммит и push не выполнять.

## 2026-12-16 — Проверка атрибутов мобильных GLB-мешей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальные исходники валидатора и регрессии. Ближайшая Unity-приёмка GLB/shader и Editor-проверок недоступна на VPS, поэтому выбран независимый кодовый подпункт технического аудита мобильных моделей.
- [x] `tools/validate_game_models.py` проверяет у каждого примитива обязательные FLOAT `POSITION` VEC3, `NORMAL` VEC3 и `TEXCOORD_0` VEC2, одинаковое число вершин этих атрибутов и отсутствие NaN/Infinity в их данных. Проверка учитывает byteStride при чтении значений.
- [x] В `tests/test_validate_game_models.py` fixture содержит полный мобильный меш; добавлены регрессии отсутствующего NORMAL, несовпадающего числа вершин и NaN в POSITION.
- [x] `python3 -m unittest discover -s tests -v` — успешно, 15/15 тестов. `python3 tools/validate_game_models.py` — код 0: проверены все 14 GLB, бюджеты, четыре возрастающих ряда LOD, 17 обязательных `.meta` и 105 уникальных GUID. `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` завершились без ошибок.
- [x] Unity Editor/Player и C#-компиляторы не запускались: импорт GLB/shader, материалы, реальные LOD-переходы, Editor-проверки, профильный перезапуск и LAN на устройствах не проверены. Изменены валидатор, его тесты, ROADMAP и этот журнал. Коммит и push не выполнялись.

Ограничения. Проверка подтверждает статическую целостность атрибутов трёхмерных мешей, а не корректность их визуального вида, Unity-импорта, освещения или поведения в runtime.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Проверка графа ссылок GLB

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены история, состояние ветки и фактические GLB. Ближайшая Unity-приёмка заблокирована отсутствием Unity Editor/Player и C#-компилятора, поэтому выполнен независимый подпункт технического аудита моделей из ROADMAP.
- [x] `tools/validate_game_models.py` проверяет ссылки GLB между сценами, корневыми узлами и деревом узлов; запрещает циклы, повторных родителей и дубли детей/корней. Проверяются mesh у node, material у примитива, texture у material, image/sampler у texture. Валидация включена в основной проход до подсчёта треугольников.
- [x] В `tests/test_validate_game_models.py` добавлены четыре регрессии: цикл узлов, корневой узел с родителем, неверная ссылка материала на texture и неверный source texture на image.
- [x] Проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 19/19; `python3 tools/validate_game_models.py` — код 0 для 14 GLB, четырёх убывающих LOD-рядов, обязательных sidecar и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Изменены валидатор, его тесты, ROADMAP и этот журнал. Unity Editor/Player и C#-компиляторы не запускались: Unity-импорт, визуальная проверка материалов, реальные LOD-переходы, Editor-сценарии, профильный перезапуск и LAN не проверены. Коммит и push не выполнялись.

Ограничения. Закрыт статический подпункт целостности графа ссылок GLB; это не подтверждает соответствие полной glTF-схеме, результат импорта Unity или игровой runtime.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, проверить импорт GLB и shader, материалы и фактические переходы LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`; проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Повторная проверка блокировки Unity-приёмки

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены история, актуальная ветка `feature/unity-migration`, Unity-проект и статический GLB-валидатор с тестами. Рабочее дерево до этой записи было чистым.
- [x] Выбран ближайший незавершённый блок: импорт GLB/shader, проверка материалов/LOD и запуск Editor-проверок профиля/LAN. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны; отдельные `.sln`, `.csproj`, `.asmdef`, `.asmref` отсутствуют. Unity-приёмку выполнить нельзя. Независимые подпункты аудита моделей в ROADMAP уже отмечены выполненными; остальные игровые пункты требуют Unity/runtime, LAN-устройств, профайлера или входных данных, а серверная альтернатива требует недоступных зависимостей и PostgreSQL. Игровые исходники не менялись.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 19/19 успешно; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре убывающих LOD-ряда, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Обновлены ROADMAP и этот журнал фактической блокировкой и точной следующей задачей. Unity-компиляция, импорт ассетов, Editor/PlayMode, проверка сохранений после перезапуска и LAN на устройствах не запускались. Коммит и push не выполнялись.

Ограничения. Полноценный независимый блок, который можно реализовать и принять доступными средствами, не найден. Статические проверки не подтверждают Unity-импорт, игровые C#-пути или runtime.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и LOD, выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. После фактической приёмки выбрать следующий реализуемый блок. Коммит и push не выполнять.

## 2026-12-16 — Проверка структуры GLB-контейнера

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, состояние рабочего дерева, последние коммиты и фактический код GLB-валидатора. Unity-приёмка импорта/LOD остаётся ближайшим незавершённым блоком, но Unity Editor/Player и C#-компиляторы недоступны; выполнен независимый подпункт технического аудита моделей из ROADMAP.
- [x] `tools/validate_game_models.py` теперь проверяет объектную форму JSON-корня, типы массивов и записей buffers/bufferViews/images, единственность BIN chunk, выравнивание длин chunk и диапазон byteLength с учётом только допустимого padding. Неизвестный URI буфера отклоняется явно. Ошибочные документы завершаются диагностируемой `ValueError`.
- [x] Добавлены четыре регрессионных теста: не-объектный JSON-корень, некорректная запись buffer, дублированный BIN chunk и невыровненная длина chunk.
- [x] Проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 23/23; `python3 tools/validate_game_models.py` — код 0, все 14 GLB соответствуют бюджетам, четыре LOD-ряда убывают, 17 обязательных `.meta` присутствуют, 105 GUID валидны и уникальны; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Обновлены валидатор, его тесты, ROADMAP и этот журнал. Unity Editor/Player, C#-компиляция, импорт GLB/shader, визуальная оценка материалов/LOD и игровые Editor/LAN-сценарии не запускались. Коммит и push не выполнялись.

Ограничения. Закрыт статический подпункт проверки структуры GLB; это не подтверждает полную glTF-совместимость, Unity-импорт, внешний вид материалов или поведение LOD в runtime.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и фактические переходы LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Блокировка следующего полноценного блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, актуальные исходники, состояние рабочей копии до изменений и последние коммиты. Выбран ближайший незавершённый блок ROADMAP: Unity-приёмка GLB/shader, материалов/LOD и подготовленных Editor-проверок профиля, смерти и LAN.
- [x] Проверена доступность `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельных `.sln`, `.csproj`, `.asmdef`, `.asmref`: команды и проекты отсутствуют. Unity-компиляцию, импорт, Editor/PlayMode, проверку после перезапуска и LAN на устройствах выполнить нельзя.
- [x] Рассмотрен следующий независимый пункт — сквозная проверка persistence API. Модули `fastapi`, `pydantic`, `psycopg`, `pytest`, `httpx`, `uvicorn` недоступны; PostgreSQL в этой среде также недоступен. Полноценную API-приёмку выполнить нельзя.
- [x] Доступные проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 23/23; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре ряда LOD, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Игровые исходники не менялись: полноценный следующий блок нельзя достоверно реализовать и принять доступными средствами, а независимая API-альтернатива требует отсутствующих зависимостей и PostgreSQL. ROADMAP и этот журнал дополнены точной блокировкой. Коммит и push не выполнялись.

Ограничения. Статические тесты проверяют Python-валидатор, а не Unity-импорт, игровые C#-пути, межзапускное восстановление или runtime. Unity-сценарии, LAN и устройствовая проверка не выполнялись.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. После этой приёмки провести сквозную проверку persistence API в окружении с зависимостями из `persistence/requirements.txt` и PostgreSQL. Коммит и push не выполнять.

## 2026-12-16 — Повторная проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, изучены актуальные исходники, дерево проекта и последние коммиты. Подтверждены ветка `feature/unity-migration` и чистое исходное рабочее дерево.
- [x] Выбран ближайший незавершённый блок ROADMAP: Unity-приёмка импорта GLB/shader, материалов/LOD и проверок профиля/LAN. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельные `.sln`, `.csproj`, `.asmdef`, `.asmref` недоступны. Для Editor/PlayMode, проверки восстановления после перезапуска и LAN на устройствах требуется Unity runtime. Независимая сквозная проверка persistence API требует недоступных FastAPI/Pydantic/psycopg/pytest/httpx/uvicorn и PostgreSQL. Все отмеченные статические подпункты GLB/.meta аудита уже реализованы.
- [x] Выполнены доступные проверки: `python3 -m unittest discover -s tests -v` — 32/32 успешно; `python3 tools/validate_game_models.py` — 14 GLB в пределах бюджетов, четыре LOD-ряда строго убывают, 17 обязательных sidecar и 105 GUID корректны и уникальны; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` завершились без ошибок.
- [x] Игровые исходники не менялись: полноценный связанный блок невозможно корректно реализовать и принять без Unity/целевых устройств, а другие ближайшие функции требуют отсутствующего ассета или согласованного серверного контракта. Unity-компиляция, импорт, Editor/PlayMode, проверка после перезапуска и LAN не запускались.

Ограничения. Python-проверки подтверждают только регрессии статического GLB-валидатора и структуру файлов; они не подтверждают Unity-импорт, C#-компиляцию, игровые транзакции, сохранение после перезапуска или сетевую работу.

Следующая задача — в Unity `6000.3.29f1` импортировать GLB/shader и проверить материалы/LOD; выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. После фактической приёмки выбрать следующий независимый кодовый блок. Коммит и push не выполнять.


## 2026-12-16 — Устранение кадровых аллокаций при отрисовке травы

- [x] Прочитаны инструкции, ROADMAP и DEVELOPMENT_LOG; подтверждены ветка `feature/unity-migration`, исходно чистое рабочее дерево и последние коммиты. Выбран незавершённый подпункт мобильной оптимизации травы: проверка показала, что `IslandGrass.LateUpdate` всё ещё выделял новый `Matrix4x4[]` и копировал матрицы для каждой плитки каждый кадр, хотя текущие качества генерируют максимум 340 экземпляров на плитку и API принимает до 1023.
- [x] Для штатных размеров плитки `Graphics.DrawMeshInstanced` теперь получает постоянный массив `patch.matrices` и число живых экземпляров напрямую. Для будущей плитки больше лимита оставлен ограниченный fallback с одним переиспользуемым буфером; число вызовов и лимит 1023 сохранены. Расширена `CheckGrassStreaming`: она проверяет прямую ветку на всех трёх уровнях качества и граничные значения 1023/1024.
- [x] В ROADMAP уточнено фактическое поведение — прямой вызов для штатных плиток и переиспользуемый буфер для превышения лимита.
- [x] Проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 23/23; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре ряда LOD, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок. Статическая сверка исходника подтвердила прямой `DrawMeshInstanced(...patch.matrices, patch.count...)`, отсутствие выделения `new Matrix4x4[count]` в цикле отрисовки и ограниченный fallback.
- [x] Unity Editor/Player и C#-компиляторы недоступны; `CheckGrassStreaming`, компиляция C#, Profiler и проверка на мобильных устройствах не запускались. Изменены `IslandGrass.cs`, ROADMAP и этот журнал. Коммит и push не выполнялись.

Ограничения. Устранено выделение временного массива и копирование для текущих плиток; это не является измерением GC Alloc или подтверждением производительности в Unity/device runtime. Oversized fallback статически проверен по коду, Unity-сценарий не исполнен.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и LOD, выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckGrassStreaming` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить сохранение после перезапуска профиля и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Статическая проверка PBR-материалов GLB

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и актуальные исходники валидатора; подтверждены ветка `feature/unity-migration` и отсутствие чужих изменений до этой итерации. Следующий блок Unity-приёмки GLB/shader остаётся недоступным без Unity Editor, поэтому расширен связанный автономный подпункт технического аудита импортируемых GLB.
- [x] `tools/validate_game_models.py` проверяет PBR factor и strength на числовую конечность и допустимый диапазон, векторы на форму, `alphaMode`, `doubleSided`, UV-наборы, MIME встроенных PNG/JPEG и допустимые enum фильтрации/обёртки sampler. Проверка выполняется для всех используемых GLB через уже существующий граф ссылок.
- [x] Добавлены 5 регрессионных тестов для NaN, выхода roughness за диапазон, неверного sampler enum, отрицательного `texCoord` и неподдерживаемого MIME.
- [x] Фактические проверки: `python3 -m unittest discover -s tests -v` — 28/28 успешно; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты полигонов, 4 ряда LOD, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` завершились без ошибок.
- [x] Изменены валидатор, его тесты, ROADMAP и этот журнал. Unity Editor/Player и C#-компиляторы не запускались: фактический Unity-импорт, материал/shader rendering, LOD-переходы, Editor-проверки, профильный перезапуск и LAN не проверены. Коммит и push не выполнялись.

Ограничения. Статическая проверка охватывает используемые core glTF PBR-поля и встроенные текстуры; она не заменяет полную схему glTF, импорт Unity, визуальную оценку материала или runtime.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и переходы LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и агрегированное меню `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Проверка фактических сигнатур встроенных GLB-текстур

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный валидатор и история Git; рабочая ветка — `feature/unity-migration`, до этой итерации изменений в рабочем дереве не было. Выбран доступный независимый подпункт графического аудита из раздела 14: заявленный MIME встроенных текстур сверялся с JSON, но байты изображения не проверялись.
- [x] `tools/validate_game_models.py` теперь проверяет диапазон каждого image bufferView в бинарных данных GLB и соответствие PNG signature/IHDR либо JPEG SOI сигнатуры заявленному MIME. Проверка подключена к основному проходу до подсчёта треугольников.
- [x] Добавлены четыре регрессионных теста: корректные PNG и JPEG сигнатуры, MIME/байты другого формата и выход image bufferView за BIN-данные.
- [x] Фактические проверки успешны: `python3 -m unittest discover -s tests -v` — 32/32; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре убывающих LOD-ряда, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` завершились без ошибок.
- [x] Обновлены валидатор, тесты, ROADMAP и этот журнал. Unity Editor/Player и C#-компиляторы недоступны; Unity-компиляция, импорт GLB/shader, визуальная оценка материалов/LOD и Editor/LAN-проверки не запускались. Коммит и push не выполнялись.

Ограничения. Проверяется формат по сигнатуре и границы встроенных изображений, но не полная целостность PNG/JPEG, Unity-импорт, отображение материалов или runtime. Статический анализ не подтверждает игровые C#-пути.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и переходы LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery` и `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Повторная проверка доступности следующего блока

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены последние коммиты, ветка `feature/unity-migration`, текущее состояние исходников и актуальные проверки валидатора моделей. Рабочее дерево до правки документации было чистым.
- [x] Следующий незавершённый полноценный блок — Unity-приёмка импорта GLB/shader, материалов/LOD и проверок профиля/LAN. Команды `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; отдельные `.sln`, `.csproj`, `.asmdef`, `.asmref` не найдены. Интеграционная альтернатива persistence API требует недоступных зависимостей и PostgreSQL. Необходимые Editor, межзапускные и LAN-проверки выполнить нельзя.
- [x] Повторно выполнена доступная проверка независимого статического подпункта: `python3 -m unittest discover -s tests -v` — 32/32 успешно; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре убывающих ряда LOD, 17 обязательных `.meta` и 105 корректных уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` — без ошибок.
- [x] Полноценный блок в этой среде заблокирован, новых игровых изменений не внесено. Обновлены ROADMAP и этот журнал; `git diff --check` выполнен после правки без ошибок. Unity-компиляция/импорт, Editor/PlayMode, проверка после перезапуска, LAN на устройствах и профилирование не запускались. Коммит и push не выполнялись.

Ограничения. Статические тесты подтверждают только GLB-валидатор и метаданные. Они не подтверждают Unity-импорт, корректность отображения материалов, runtime-переходы LOD, сохранность после перезапуска или сетевую работу.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и LOD, выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить профиль после перезапуска и LAN на двух устройствах. Коммит и push не выполнять.

## 2026-12-16 — Повторная проверка блокировки следующего блока

- [x] По текущему запросу прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены последние коммиты и актуальное состояние исходников. Рабочая ветка — `feature/unity-migration`, изменений до этой итерации не было.
- [x] Выбран ближайший незавершённый блок: Unity-приёмка импорта GLB/shader, материалов/LOD и подготовленных проверок профиля/LAN. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельные `.sln`, `.csproj`, `.asmdef`, `.asmref` отсутствуют. Python-пакеты FastAPI, Pydantic, psycopg, pytest, httpx и uvicorn недоступны; PostgreSQL также недоступен.
- [x] Доступные проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 32/32; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре ряда LOD, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Повторная проверка не выявила незавершённого независимого статического подпункта GLB-аудита. Игровые исходники не менялись: Unity-приёмку нельзя подтвердить доступными средствами, а остальные ближайшие игровые задачи требуют Unity/runtime/LAN-устройств или недостающих входных данных. Не объявлять эти проверки выполненными по статическому анализу.
- [x] Обновлены ROADMAP и этот журнал. Unity-компиляция, импорт GLB/shader, визуальная оценка материалов/LOD, Editor/PlayMode, проверка после перезапуска профиля и LAN на устройствах не запускались. Коммит и push не выполнялись.

Ограничения. Доступные Python-проверки подтверждают только регрессии валидатора моделей и статические свойства GLB/.meta. Они не подтверждают Unity-импорт, игровые C#-пути, межзапускное восстановление или сетевую работу.

Следующая задача — открыть проект в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; запустить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckSceneSaveMigration` и агрегированное меню `Island Survival > Проверить подбор в LAN`; затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Коммит и push не выполнять.

## 2026-12-16 — Проверка доступности следующего блока

- [x] По запросу прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, изучены последние коммиты и актуальные исходники. Рабочая ветка — `feature/unity-migration`; до изменений документации рабочее дерево было чистым.
- [x] Выбран ближайший незавершённый блок: Unity-приёмка импорта GLB/shader, материалов/LOD и подготовленных проверок профиля/LAN. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и отдельные `.sln`, `.csproj`, `.asmdef`, `.asmref` отсутствуют. Перезапуск профиля и проверка LAN требуют Unity runtime и целевых устройств. API-приёмка также недоступна без зависимостей и PostgreSQL. Уже реализованные статические подпункты GLB-аудита не подменяют эту приёмку.
- [x] Доступные проверки завершились успешно: `python3 -m unittest discover -s tests -v` — 32/32; `python3 tools/validate_game_models.py` — код 0 для 14 GLB, бюджетов треугольников, четырёх убывающих LOD-рядов, 17 обязательных `.meta` и 105 уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` — без ошибок.
- [x] Полноценная игровая реализация в этой среде не выполнялась: ближайший roadmap-блок требует недоступной Unity-приёмки, а независимые доступные статические проверки соответствующего аудита уже завершены. Не объявлять Unity/runtime-поведение проверенным по Python-валидатору.
- [x] Обновлены ROADMAP и этот журнал. `git diff --check` выполнен после правки; коммит и push не выполнялись.

Ограничения. Не запускались Unity-компиляция, импорт GLB/shader, визуальная оценка материалов и LOD, Editor/PlayMode, проверка после перезапуска профиля, LAN на двух устройствах или профилирование.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader, проверить материалы и LOD, выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckSceneSaveMigration` и `Island Survival > Проверить подбор в LAN`; затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Блокировка следующего полноценного блока

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальное состояние исходников и последние коммиты. Рабочая ветка — `feature/unity-migration`, исходное рабочее дерево было чистым.
- [x] Выбран следующий полноценный блок по ROADMAP: Unity-приёмка импорта GLB/shader, материалов/LOD и подготовленных проверок профиля/LAN. Блок заблокирован: `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` отсутствуют; отдельного C#-проекта/тестовой сборки нет. Импорт, C#-компиляцию, Editor/PlayMode, проверку после перезапуска и LAN на устройствах выполнить нельзя. Независимые статические подпункты GLB/.meta-аудита уже реализованы.
- [x] Доступные проверки выполнены: `python3 -m unittest discover -s tests -v` — 32/32; `python3 tools/validate_game_models.py` — код 0, проверены 14 GLB, бюджеты треугольников, четыре убывающих LOD-ряда, 17 обязательных `.meta` и 105 корректных уникальных GUID; `python3 -m py_compile tools/validate_game_models.py tests/test_validate_game_models.py` и `git diff --check` — без ошибок.
- [x] Игровые исходники не менялись: новый игровой блок нельзя безопасно реализовать и полноценно принять без Unity/C#-среды. Обновлены ROADMAP и этот журнал. Unity/runtime-проверки не запускались; коммит и push не выполнялись.

Ограничения. Успешные Python-проверки подтверждают только регрессии статического валидатора и структуру имеющихся GLB/.meta. Они не подтверждают Unity-импорт, отображение материалов, runtime-переходы LOD, игровые C#-пути, сохранение после перезапуска или сетевую работу.

Следующая задача — открыть `IslandSurvival` в Unity `6000.3.29f1`, импортировать GLB/shader и проверить материалы/LOD; выполнить `CheckProfileWorldValidation`, `CheckDeathDropSave`, `CheckDeathJournalRecovery`, `CheckSceneSaveMigration` и `Island Survival > Проверить подбор в LAN`, затем проверить восстановление профиля после перезапуска и LAN на двух устройствах. Коммит и push не выполнять.

## 2026-12-16 — Надёжный запуск острова из главного меню

- [x] Изучены инструкции, ROADMAP, журнал, история Git и реальные пути запуска `MainMenu` / инициализации профиля. Выбран приоритетный пробел загрузки одиночной игры: при недоступной сцене пользователь видел только запись в Console, а асинхронного статуса и блокировки повторных нажатий не было.
- [x] В `MainMenu` добавлена предварительная проверка имени/доступности сцены и допустимого режима, сообщение об ошибке на русском и валидация IPv4 для LAN. Запрошенный режим и адрес устанавливаются только после того, как Unity вернула `AsyncOperation`; solo явно устанавливает режим 0, сохраняя изоляцию локального профиля даже при существующей авторизованной сессии.
- [x] Загрузка сцены переведена на `LoadSceneAsync`: меню показывает прогресс и перекрывает повторный ввод. Ошибка создания операции возвращает пользователя в меню с сообщением и не меняет параметры сессии. Обновлены ROADMAP и этот журнал.
- [x] Доступная проверка `git diff --check` завершилась без ошибок; diff исходников просмотрен. Команды Unity/UnityEditor и C#-компиляторы не установлены, отдельной C#-сборки нет, поэтому Unity-компиляция и PlayMode/устройство не проверялись. Ранее выполненные Python-проверки GLB не повторялись, поскольку не относятся к изменённому коду. Коммит и push не выполнялись.

Ограничения. Статический анализ не подтверждает отображение прогресса на устройстве, наличие сцены в Build Settings, фактическое solo-восстановление профиля или подключение LAN. Исходные файлы сохранений не затрагивались.

Следующая задача — проверить запуск и ошибки загрузки в Unity `6000.3.29f1`, затем запустить `CheckSceneSaveMigration`, `CheckProfileWorldValidation` и агрегированное меню `Island Survival > Проверить подбор в LAN`; проверить восстановление solo-профиля после перезапуска и LAN на двух устройствах. Записать только фактические результаты; коммит и push не выполнять.

## 2026-12-16 — Буферизация запросов поиска ресурсов

- [x] Изучены `ResourceGatherer.FindTarget`, путь вызова из `Update` и зависимости Unity Physics. Поиск цели выполняется каждый кадр и ранее создавал массивы через `Physics.RaycastAll` и `Physics.SphereCastAll`.
- [x] В `ResourceGatherer` добавлены переиспользуемые ограниченные буферы по 32 попадания для обоих запросов. Результаты сортируются по расстоянию встроенной сортировкой без временных делегатов; фильтрация персонажа, препятствий, узлов ресурсов и fallback `SphereCast` сохранена. Editor-сценарий `CheckHitOrdering` добавлен в агрегированное меню `Island Survival > Проверить подбор в LAN`.
- [x] `git diff --check` завершился без ошибок. Целевая статическая проверка подтвердила, что `FindTarget` использует только `RaycastNonAlloc`/`SphereCastNonAlloc`, оба вызова заполняют поля буферов компонента и сценарий сортировки подключён к меню.
- [x] Обновлена ROADMAP. Коммит и push не выполнялись.

Ограничения. Unity Editor, Unity-компилятор и профайлер на VPS отсутствуют. `CheckHitOrdering`, C#-компиляция, фактическое поведение физического запроса, мобильный GC Alloc/CPU и сцена на устройствах не проверялись. Буферы ограничены 32 попаданиями; поведение при заполненном буфере остаётся предметом следующей реализации.

Следующая задача — сделать запросы добычи устойчивыми к заполнению 32-элементного буфера: безопасно расширять его с ограниченным верхним пределом и повторять запрос, чтобы плотная сцена не скрывала ближайшую цель; добавить проверку граничного заполнения. Коммит и push не выполнять.

## 2026-12-16 — Устойчивый поиск цели добычи в плотной сцене

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный код `ResourceGatherer` и история Git. Выбрана указанная последней записью журнала задачу: результаты `RaycastNonAlloc`/`SphereCastNonAlloc` могли обрезаться при заполнении буфера из 32 попаданий.
- [x] `ResourceGatherer` теперь повторяет raycast и spherecast после удвоения буфера до предела 256. Если и максимальный буфер заполнен, поиск прекращает выбор цели как неоднозначный, не атакуя потенциально неверный объект. В обычной сцене исходные массивы переиспользуются без роста.
- [x] Добавлены `CheckHitBufferGrowth` для 40 коллайдеров и `CheckMaximumHitBufferBoundary` для 257 коллайдеров; сценарии проверяют расширение обоих типов запросов, ближайшее попадание и отказ при заполнении лимита. Оба сценария подключены к `Island Survival > Проверить подбор в LAN`. ROADMAP обновлён.
- [x] `git diff --check` завершился без ошибок; diff исходников и подключения сценариев просмотрен. Проверка доступности инструментов подтвердила отсутствие `Unity`, `UnityEditor`, `dotnet`, `csc` и `mcs`.

Ограничения. Editor-сценарии, C#-компиляция, физические запросы Unity и профилирование на мобильном устройстве не запускались. Нельзя считать проверенными фактические результаты Physics API и выделения при росте буфера; Unity-приёмка оставлена открытой. Сохранения и сетевые файлы не затрагивались. Коммит и push не выполнялись.

Следующая задача — провести исходниковый аудит загрузки solo-профиля при активной авторизованной сессии, подготовить сценарий проверки изоляции локального профиля и исправить выявленные расхождения в игровом коде; Unity-приёмку запускать только в доступной Unity-среде.

## 2026-12-16 — Изоляция локального профиля одиночной игры

- [x] Изучены `AGENTS.md`, `ROADMAP.md`, журнал, последние коммиты и реальные пути запуска/сохранения `MainMenu`, `PlayerInventory`, `DropPersistence`, `ResourcePersistence` и `HouseBuilder`. Продолжена последняя кодовая задача журнала — аудит solo-профиля при активной авторизации.
- [x] В `PlayerInventory` выделена настройка хранилища профиля. `useDatabase` теперь всегда определяется парой «есть авторизация и выбран режим LAN»; solo принудительно работает локально даже при включённом в инспекторе флаге базы. При авторизации локальный профиль продолжает адресоваться ID игрока; файлы LAN сохраняют отдельный префикс.
- [x] Добавлен Editor-сценарий `CheckSoloProfileIsolation`: он проверяет локальную маршрутизацию с активной авторизацией (в том числе при `databaseWorld = sandbox-01`), сохранение отдельного сетевого LAN-маршрута и локальный режим без авторизации при изначально включённом `useDatabase`. Сценарий подключён к агрегированному пункту `Island Survival > Проверить подбор в LAN`.
- [x] ROADMAP обновлён: кодовая часть закрыта, ручная Unity-приёмка оставлена открытой. `git diff --check` завершился без ошибок; статически просмотрены точки вызова `ConfigureProfileStorage`, условие запуска `LoadDatabase`, формирование `SavePath` и регистрация Editor-сценария.
- [x] Unity Editor/Player и C#-компиляторы отсутствуют, поэтому C#-компиляция, выполнение Editor-сценария, реальный запуск solo после авторизации и проверка восстановления сохранения не выполнялись. Существующие файлы сохранений не читались и не изменялись. Коммит и push не выполнялись.

Ограничения. Статический анализ подтверждает, что solo не вызывает `LoadDatabase` через `useDatabase` и использует обычный локальный путь профиля. Он не подтверждает Unity-компиляцию или восстановление профиля в runtime; также не проверялись Build Settings и LAN-подключение на устройствах.

Следующая задача — в Unity `6000.3.29f1` выполнить `CheckSoloProfileIsolation`, запустить solo с активной авторизацией и проверить локальный профиль после перезапуска; проверить ошибочную/не включённую в Build сцену, LAN-подключение и состояние меню во время загрузки. Коммит и push не выполнять.

## 2026-12-16 — Буферизация проверки площадки возрождения ресурсов

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальный исходник `ResourcePersistence` и регистрацию Editor-проверок. Unity-приёмка загрузки solo-профиля пропущена согласно инструкции; выбран независимый блок производительности из задачи возрождения ресурсов.
- [x] Заменён allocating `Physics.OverlapBox` в цикле возрождения на переиспользуемый буфер `Physics.OverlapBoxNonAlloc`. При заполнении буфер растёт вдвое до 256 результатов; если и максимальный буфер заполнен, площадка считается занятой, поэтому неоднозначный запрос не вызывает преждевременное возрождение. Слои, ориентация, обработка триггеров, TerrainCollider и собственных ResourceNode сохранены.
- [x] Добавлен `CheckRespawnOverlapBuffer`: 40 препятствий в области должны вызвать рост буфера и блокировать возрождение. Сценарий подключён к существующему пункту `Island Survival/Проверить подбор в LAN`; ROADMAP обновлён.
- [x] `git diff --check` завершился без ошибок. Просмотрены реальные сигнатуры вызова, переиспользование буфера и регистрация сценария.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; компиляция, выполнение сценария и проверка физического запроса в Unity не запускались. Профилирование на iOS/Android не выполнялось. Сохранения и сетевые файлы не затрагивались. Коммит и push не выполнялись.

Ограничения. Статический анализ подтверждает сохранение параметров прежнего `OverlapBox` и безопасное поведение при заполненном лимите, но фактическую выдачу `OverlapBoxNonAlloc` и выделения можно подтвердить только в Unity; производительный эффект на мобильных устройствах не измерен.

Следующая задача — проверить и реализовать восстановление локального сохранения ресурсов из `.bak` после повреждения основного JSON и прерывания записи, не продвигая сомнительный `.tmp`; добавить отказ/повтор в Editor-сценарий. Unity-приёмку уже заблокированных задач не повторять; коммит и push не выполнять.

## 2026-12-16 — Восстановление локального сохранения ресурсов

- [x] Изучены инструкции, ROADMAP, журнал, история Git и реальные пути `ResourcePersistence.Start`, `ReadResources`, `SaveLocal` и регистрации Editor-проверок. Выбрана незаблокированная реализационная задача по локальному восстановлению ресурсов.
- [x] Solo-загрузка сначала принимает только валидный основной JSON. При его отсутствии/повреждении читает и валидирует `.bak`; сомнительный `.tmp` не открывается и не продвигается. Основной файл восстанавливается через отдельный `.recovery.tmp` из валидированной резервной копии, без замены/удаления самой копии. Если обе копии непригодны либо восстановление не записалось, загрузка остаётся заблокированной с ошибкой.
- [x] Добавлен `CheckLocalBackupRecovery`: проверка повреждённого и отсутствующего основного файла, отказа ремонта и успешного повтора, сохранности `.bak` и игнорирования `.tmp`, а также отказа на повреждённой резервной копии. Сценарий зарегистрирован в агрегированном меню; ROADMAP обновлён.
- [x] `git diff --check` завершился без ошибок. Статически сверены вызов загрузчика solo, валидация через существующий `ReadResources`, атомарное восстановление через доступную в проекте сигнатуру `File.Replace`, сохранность `.bak` и подключение Editor-сценария.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и запуск `CheckLocalBackupRecovery`, аварийное прерывание записи в Unity и проверка после перезапуска не выполнялись. Файлы пользовательских сохранений не читались и не изменялись. Коммит и push не выполнялись.

Ограничения. Проверка сценария и поведение файловых операций в целевом Unity runtime требуют Unity Editor/Player. Ошибки, когда одновременно повреждены primary и `.bak`, намеренно блокируют загрузку вместо сброса мира.

Следующая задача — выполнить `CheckLocalBackupRecovery` в Unity `6000.3.29f1`, затем проверить восстановление локальных ресурсов после прерывания записи и перезапуска профиля. Unity-заблокированную приёмку solo и LAN повторно не выполнять до доступности Unity; коммит и push не выполнять.

## 2026-12-16 — Согласование одиночной добычи с сохранением

- [x] Повторно изучены инструкции, ROADMAP, журнал, история Git и реальные пути `ResourceGatherer.Impact`, `ResourceNode.Harvest`, `PlayerInventory.Add` и `ResourcePersistence.SaveLocal`. Unity-приёмка восстановления ресурсов пропущена; найден отдельный пробел: одиночный сбор изменял ресурс и инвентарь без немедленной согласованной записи.
- [x] Добавлен транзакционный путь для solo. Истощение узла сохраняется до начисления; начисление требует полного свободного места и успешной записи профиля. При отказе записи профиля узел возвращается к прежнему количеству и сроку возрождения, после чего выполняется компенсационная запись мира. При отказе первой записи мира начисление не начинается. LAN-путь оставлен под существующей авторитетной обработкой.
- [x] Добавлен `CheckLocalHarvestCommit` в агрегированное Editor-меню: отказ записи профиля проверяет откат и компенсацию, успешная запись проверяет единственное начисление, отказ записи ресурса проверяет отсутствие изменения профиля.
- [x] `git diff --check` завершился без ошибок. Статически сверены сигнатуры `SaveNow`, `Add`, `LocalWorldReady`, `ResourceNode.Harvest`, `Startup.CanWrite`, новый вызов из `Impact` и регистрация сценария.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Компиляция и `CheckLocalHarvestCommit` не запускались; сохранения, аварийное завершение между двумя записями и восстановление после перезапуска не проверялись. Коммит и push не выполнялись.

Ограничение. Между файлом ресурсов и файлом профиля пока нет долговечного журнала общей операции. Сбой процесса после сохранения истощения, но до сохранения профиля, может оставить добытый предмет невыданным; статический анализ и Editor-сценарий в памяти этого не закрывают. Обычные отказы записи обрабатываются откатом; если компенсационная запись мира тоже неудачна, восстановленное состояние повторно попадёт в периодический снимок.

Следующая задача — реализовать crash-safe журнал одиночной добычи, связывающий запись инвентаря и ресурса, с идемпотентным replay после перезапуска и сценариями сбоя на каждой стадии. Не повторять Unity-приёмку резервной копии до доступности Unity; коммит и push не выполнять.

## 2026-12-16 — Crash-safe журнал одиночной добычи

- [x] Повторно изучены инструкции, roadmap, актуальные `ResourcePersistence`, `ResourceNode`, `PlayerInventory.Save` и `PlayerInventory`, вызовы `ResourceGatherer` и регистрацию Editor-сценария. Выбрана указанная предыдущей записью журнала следующая кодовая задача; блок уже готовой Unity-приёмки пропущен.
- [x] Добавлен отдельный долговечный журнал операции добычи с уникальным ID, сценой, ID узла, типом/количеством предмета и целевым состоянием узла. Журнал записывается атомарно до сохранения мира. Solo-загрузка применяет целевое состояние узла, затем выдаёт предмет с профильно-сохранённой квитанцией операции и удаляет журнал только после обеих записей.
- [x] Повтор восстановления идемпотентен: повторная выдача с той же квитанцией не добавляет предмет снова; после успешного сохранения мира/профиля незавершённый журнал можно безопасно обработать повторно. Ошибочный, несовместимый или неразрешимый журнал блокирует готовность ресурсов. LAN-путь не менялся; формат старых профилей совместим, поле квитанции необязательное.
- [x] Расширен `CheckLocalHarvestCommit`: проверяются отказ записи журнала без изменения узла, отказ сохранения профиля с последующим replay, повторное восстановление без дубля, успешная транзакция, replay после отказа записи мира и повтор после отказа удаления журнала при уже сохранённой квитанции. Сценарий уже подключён к агрегированному Editor-меню.
- [x] `git diff --check` завершился без ошибок. Статически прослежены порядок `ResourcePersistence.Start`/восстановления, сериализация/загрузка квитанции в профиле, проверки адресации узла и границы режимом solo. Рабочее дерево до этой задачи было чистым; коммит и push не выполнялись.

Ограничения. Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. C#-компиляция, выполнение `CheckLocalHarvestCommit`, реальный аварийный перезапуск на каждой стадии, профиль после перезапуска и устройства не проверялись. Журнал и Editor-сценарий ограничены локальным solo; при несоответствии ID узла загрузка останавливается, чтобы не потерять добычу.

Следующая задача — в Unity `6000.3.29f1` выполнить расширенный `CheckLocalHarvestCommit` и пройти реальные перезапуски после отказа записи журнала, мира, профиля и удаления журнала; записать фактические результаты. До доступности Unity не повторять этот пункт и продолжать следующую независимую кодовую задачу. Коммит и push не выполнять.

## 2026-12-16 — Безопасное место возрождения

- [x] Изучены инструкции, актуальные ROADMAP/журнал и пути `SurvivalVitals.Respawn`, `PlayerController.TryRespawn`, сохранения спальника и регистрации агрегированного Editor-меню. Unity-приёмка crash-safe добычи пропущена; выбран самостоятельный пробел возрождения: текущий код перемещал игрока прямо внутрь препятствия у спальника или стартовой точки.
- [x] `PlayerController` теперь до фиксации смерти проверяет капсулу `CharacterController` через переиспользуемый буфер `Physics.OverlapCapsuleNonAlloc`. Для занятого спальника пробует восемь близких позиций; если спальник и стартовая точка заняты или запрос неоднозначен из-за заполнения буфера, отказывает в возрождении без списания инвентаря и без изменения срока перезарядки. При успехе сохраняется прежний путь коммита смерти и 5-минутная перезарядка применяется только при выборе спальника.
- [x] Добавлен `CheckRespawnClearance`: проверяет обход препятствия у спальника и отказ при полностью занятой области, включая неизменность позиции/перезарядки. Сценарий подключён к `Island Survival > Проверить подбор в LAN`; ROADMAP обновлён.
- [x] `git diff --check` завершился без ошибок. Статически просмотрены порядок поиска безопасной точки до `commitDeath`, rollback срока при отказе, обработка собственного коллайдера и переполненного буфера, а также регистрация сценария.
- [ ] Unity Editor/Player и C#-компиляторы отсутствуют. Компиляция и запуск `CheckRespawnClearance`/общего меню не выполнялись; физический запрос и перезапуск профиля не проверялись. Существующие сохранения не читались и не менялись. Коммит и push не выполнялись.

Ограничения. Запрос проверяет свободный объём капсулы, но не проверяет пригодность поверхности/опору под найденной соседней точкой; требуется Unity-проверка на реальной геометрии острова. При заполнении 32-попадного буфера кандидат консервативно считается занятым.

Следующая задача — связать прочность использованного инструмента с квитанцией локальной добычи: сейчас `ResourceGatherer.Impact` сначала завершает `TryCommitLocalHarvest`, а затем отдельной записью вызывает `WearTool`, поэтому аварийный выход между ними сохраняет добытый предмет без износа. Расширить journal/replay, сохранить совместимость старых записей без поля износа и добавить сбой/повтор в `CheckLocalHarvestCommit`. Не повторять заблокированную Unity-приёмку до доступности Unity; коммит и push не выполнять.

## 2026-12-16 — Клиентский flow серверного списка и конечная ошибка соединения (P0)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`, история Git и реальные цепочки `MainMenu`, `LocalSession`, `SandboxNetwork`, `PlayerController`, `ResourceGatherer`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence` и `DropPersistence`. Подтверждено: `ResourceGatherer.Awake` собирает игровые компоненты на объекте игрока; `SandboxNetwork.StartSession(1)` ожидает профиль/четыре readiness-состояния и `OpenSession` создаёт только `StartHost()`; режим клиента повторяет подключение и запрашивает четыре snapshot.
- [x] В главном меню выделены отдельные действия одиночной игры, сетевой игры и LAN-песочницы. Сетевой экран открывается только после успешной проверки существующей сессии `/v2/session`, отображает «Наш остров — Island 39» и не просит игрока вводить игровой IP. Адрес игры читается из конфигурационного `PlayerPrefs` ключа `server.game.address` (значение по умолчанию `192.168.0.121`); API остаётся отдельным URL из текущего профиля. Игровой статус честно обозначается как проверяемый при подключении, поскольку API на `8010` не является gameplay health endpoint.
- [x] LAN-клиенту добавлены 45 секунд на установление соединения и получение полного initial snapshot. По истечении показывается русская ошибка с действиями «Повторить» и «В меню» вместо бесконечной загрузки. В `CheckAdmission` добавлена проверка поведения срока до дедлайна, на границе и после дедлайна.
- [x] `ROADMAP.md` дополнен только подзадачами P0; прежние игровые пункты не выбраны. Существующую отдельную LAN-песочницу и solo flow не перенаправлял.
- [x] Доступная проверка `git diff --check` прошла без ошибок. Статически просмотрены реальные вызовы авторизации, выбор адреса только в конфигурации, порядок вызова `LaunchIsland`, четыре флага initial sync и 45-секундные переходы состояния.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) в среде отсутствуют; компиляция, Editor checks, runtime и разрешение UI на iOS/Android не выполнялись. Проверка на Mac и двух устройствах не проводилась.

Ограничения и блокировки. Это клиентская защита меню, она **не является авторизацией на игровом сервере**: текущий NGO сервер принимает соединение без проверки bearer token. Реальный выделенный режим пока отсутствует: `SandboxNetwork` создаётся на игровом Player, а его текущий серверный запуск требует `PlayerInventory`/legacy host profile и вызывает `StartHost()`. На checkout Build Settings включён только `Assets/Scenes/SampleScene.unity`; сцена Island 39 и пользовательские Mac save-файлы здесь отсутствуют. Не запускались Mac Editor/Build, миграция пользовательских файлов, launchd, Docker/Persistence API и предотвращение сна.

Следующая задача P0 — спроектировать и реализовать отдельный server-authority lifecycle с `StartServer()` и server-side admission по bearer token, вынести общий `Island 39` снимок из legacy-профиля в изолированный server world с резервируемой идемпотентной миграцией и добавить проверку существующей сцены/компонентов перед Mac build. Сначала получить реальную Island 39 сцену и подтверждённые legacy saves на Mac; пользовательский шаг: открыть проект в Unity `6000.3.29f1`, не перезаписывая исходные saves, включить существующую сцену Island 39 в Build Settings и выполнить отдельную Mac Dedicated Server сборку по последующей инструкции. Коммит и push не выполнялись.

## 2026-12-16 — Безопасная проверка сцены для Mac Dedicated Server (P0)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`, проверена ветка `feature/unity-migration`, история Git и рабочее дерево. Изучены `MainMenu.LaunchIsland/LoadIsland`, `SandboxNetwork.StartSession/OpenSession/Connect`, `HostWorldStartup`, загрузка мира в `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, и станций в `PlayerInventory.Save`. Подтверждено, что текущий сетевой режим запускается с объекта Player, а общие службы завязаны на компоненты этого объекта и host profile; простая замена `StartHost()` на `StartServer()` не создаст рабочий мир.
- [x] Добавлен Editor-пункт `Island Survival/Validate Mac Dedicated Server Scene`. Он требует ровно одну сцену с точным именем `Island 39` в Build Settings, проверяет, что запись включена и соответствующий `SceneAsset` доступен. `SampleScene`, отсутствие или выключенная сцена дают конкретную ошибку вместо подтверждения preflight. Скрипт не открывает, не создаёт и не изменяет сцену или сохранения.
- [x] В ROADMAP отмечен только этот узкий preflight. Проверка не считается реализацией dedicated-сервера, его сборкой или проверкой состава сцены.
- [x] Проведены статические проверки: просмотрены реальные вызовы сцены и компонентов, `EditorBuildSettings.scenes`/`SceneAsset` API и изменённый diff; `git diff --check` завершился без ошибок. Сверено, что Build Settings checkout содержит только `Assets/Scenes/SampleScene.unity`, а `Island 39` отсутствует.
- [ ] Проверка Editor-пункта, C#-компиляция, Mac Dedicated Server build и runtime не выполнялись: на VPS отсутствуют Unity и сцена Island 39. Пользовательский Mac и его saves не читались и не изменялись. Коммит и push не выполнялись.

Ограничения и блокировки. Dedicated lifecycle пока не реализован: `SandboxNetwork` создаёт `NetworkManager` только после загрузки игровой сцены и требует `PlayerInventory`/записи legacy host profile. Серверный допуск также не реализован: существующий `/v2/session` валидирует bearer через HTTP, но безопасный одноразовый admission ticket для игрового UDP-канала отсутствует. Прямая отправка bearer в NGO/UDP раскрывала бы секрет; требуется защищённый API-контракт билета (выдача по HTTPS, одноразовая проверка/погашение сервером) либо защищённый транспорт.

Следующая задача P0 — на Mac открыть проект в Unity `6000.3.29f1`, восстановить доступ к подтверждённой сцене `Island 39` и добавить её в Build Settings, затем выполнить новый Editor preflight (он сейчас должен завершаться ошибкой из-за отсутствующей сцены). После этого реализовать независимый от Player `DedicatedServerBootstrap`/`StartServer()` lifecycle с отдельным server-world storage, начав с fail-closed scene/component validation; до выдачи защищённых admission tickets API не передавать bearer через игровой транспорт. Не трогать исходные сохранения Island 39. Коммит и push не выполнять.

## 2026-12-16 — Адаптивная раскладка главного меню (P0)

- [x] Повторно сверены `AGENTS.md`, `ROADMAP.md`, журнал, `PRIORITY_MAC_SERVER.md`, ветка/история и рабочее дерево. Изучены `MainMenu`/`MainMenuSetup`, `SandboxNetwork` startup/reconnect и реальные компоненты shared state. Подтверждено, что текущий сетевой `SandboxNetwork` создаётся на объекте игрока и использует соседние `HouseBuilder`, `ResourcePersistence`, `DropPersistence` и `PlayerInventory`; это не готовая основа для отдельного процесса без игрока.
- [x] Главное меню теперь выбирает `CanvasScaler.matchWidthOrHeight` по ориентации: портрет масштабируется по ширине, альбомная ориентация — по высоте. Safe Area и масштаб пересчитываются при смене размеров/ориентации. Кнопки главного меню занимают широкую колонку в портретной ориентации; кнопки карточек LAN и серверов используют широкую внутреннюю область и адаптируются после поворота.
- [x] Добавлена Editor-проверка расчётов ориентационного масштаба и горизонтальных границ; она включена в агрегированный пункт `Island Survival > Проверить подбор в LAN` и доступна отдельно через `Island Survival > Check Responsive Menu Layout`.
- [x] Устранено перекрытие мобильных кнопок «Меню» и «Карта»: касание больше не перехватывается паузой. Добавлена проверка Safe Area/непересечения на компактном портрете, телефоне с вырезом и альбомном экране; десктопная позиция «Меню» сохранена.
- [x] После успешной регистрации/входа меню автоматически проверяет выданную сессию через `/v2/session` и переходит к списку серверов. Разбор некорректного JSON-ответа авторизации оставляет понятную ошибку вместо преждевременного завершения корутины.
- [x] Статическая проверка `git diff --check` прошла без ошибок. Просмотрены вызовы `CanvasScaler`, anchors, Safe Area и регистрация Editor-проверки.
- [ ] Unity Editor/Player и C#-компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют; Editor-сценарии, компиляция и визуальная проверка iOS/Android на разных разрешениях/ориентациях не выполнялись. Существующие Mac-сцена и saves не читались и не менялись. Коммит и push не выполнялись.

Ограничения и блокировки. Это частичная адаптация меню/HUD, не завершение P0. Полная мобильная раскладка инвентаря/крафта/строительства и UI runtime остаются открыты. В checkout отсутствуют сцена `Island 39` и реализация Persistence API; поэтому здесь нельзя проверить комплект игровых компонентов сцены, безопасно мигрировать подтверждённый Mac legacy-профиль или согласовать серверный ticket-контракт. Bearer-токен не передавать в UDP/NGO. P0-файл `.priority-task-done` не создан.

Следующая задача — P0.1: на пользовательском Mac получить/открыть именно подтверждённую сцену `Island 39`, проверить состав её игровых объектов и включить оригинал в Build Settings без генерации/замены сцены и без записи в исходные saves; передать checkout/API-контракт, если он ведётся отдельно. После фактической доступности сцены продолжить независимый `DedicatedServerBootstrap` + server-world storage и защищённый server-side admission. До этого продолжать только независимые подзадачи P0 (mobile HUD и UI проверки), не выбирать другие блоки ROADMAP. Коммит и push не выполнять.

## 2026-12-16 — Конечное ожидание запуска LAN-хоста (P0)

- [x] Повторно прослежена цепочка `SandboxNetwork.StartSession(1)`: она ждёт профиль и стартовые загрузчики мира до вызова `OpenSession`, но локального предельного времени ожидания не имела. В отличие от клиентского 45-секундного таймаута, зависший загрузчик мог оставить запуск хоста в ожидании.
- [x] Добавлен 45-секундный дедлайн по `Time.unscaledTime`. При превышении хост не открывает `NetworkManager`, `hostLoadFailure` получает русскую причину, которая выводится существующим экраном ошибки LAN. Solo и клиентский режим не менялись.
- [x] В существующий Editor-сценарий `CheckAdmission` добавлены проверки до дедлайна, на границе и после неё. `ROADMAP.md` отмечает только эту подзадачу P0 как выполненную.
- [x] `git diff --check` прошёл. Python-статическая проверка подтвердила соответствие 45-секундной константы, наличие проверки внутри цикла ожидания до `open`, публикацию причины через `hostLoadFailure` и вызов проверок границы из `CheckAdmission`.
- [ ] Unity Editor/Player и C#-компиляторы отсутствуют; компиляция и Editor-сценарий не запускались. Не выполнялись Mac Dedicated Server build, runtime, сеть UDP и проверки двух устройств.

Ограничения и блокировки. Таймаут ограничивает текущий LAN-host startup, который по-прежнему запускает `StartHost()` после загрузки профиля игрока. Он не реализует выделенный сервер, не создаёт независимый server-world storage и не даёт server-side допуска по токену. Без защищённого одноразового admission ticket bearer нельзя передавать через NGO/UDP. В checkout нет исходной сцены `Island 39` и подтверждённых Mac saves; исходники и сохранения пользователя не читались и не менялись. `.priority-task-done` не создан.

Следующая задача P0 — на Mac открыть проект в Unity `6000.3.29f1`, восстановить именно существующую сцену `Island 39` и включить её в Build Settings, не генерируя/заменяя сцену и не изменяя исходные saves. Затем выполнить `Validate Mac Dedicated Server Scene` и продолжить независимый `DedicatedServerBootstrap` с `StartServer()` и server-world path. Для безопасного server-side admission сначала согласовать/реализовать одноразовый ticket-контракт Persistence API; bearer через игровой UDP не отправлять. Коммит и push не выполнять.

## 2026-12-16 — Одноразовый admission-ticket контракт Persistence API (P0)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверена ветка `feature/unity-migration`, история и чистота исходного рабочего дерева. Прослежены `SandboxNetwork.StartSession/OpenSession/Connect`, `NetworkManager`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `LocalSession` и авторизационные endpoints `persistence/app.py`.
- [x] В существующий Persistence API добавлены `POST /v2/game-ticket` и `POST /internal/v2/game-ticket/consume`. Билет ограничен `Island 39`, выдаётся только активной bearer-сессии по HTTPS, имеет 45-секундный срок, сохраняется как SHA-256 и атомарно погашается один раз. Он связан с исходной сессией через FK: logout/отзыв/истечение сессии делает билет непригодным. Погашение требует отдельного `GAME_SERVER_SHARED_SECRET` длиной не менее 32 символов; secret не попадает в клиентский API-ответ.
- [x] Добавлены stdlib-only `persistence/admission.py`, три unit-проверки вспомогательных примитивов, включение модуля в API image, Compose-переменная секрета и описание контракта/ограничений TLS в `persistence/README.md`.
- [x] Реальные проверки: `python3 -m py_compile persistence/app.py persistence/admission.py tests/test_game_admission_ticket.py` завершился успешно; `python3 -m unittest tests.test_game_admission_ticket` — 3 теста прошли; `git diff --check` прошёл без ошибок.
- [ ] FastAPI/psycopg/httpx не установлены в среде (`python3` сообщил `ModuleNotFoundError: fastapi`), PostgreSQL недоступен; HTTP/API+DB интеграционный тест, миграция и контейнерный запуск не выполнялись. Unity Editor, C# compiler, Island 39 scene и Mac save-файлы здесь отсутствуют; NGO callback допуска, Dedicated Server lifecycle/build/runtime и приёмка на Mac/устройствах не выполнялись.

Ограничения и известные проблемы. Текущий `persistence/compose.yaml` не настраивает HTTPS. Новые ticket endpoints поэтому намеренно недоступны на текущем plain HTTP адресе до установки TLS reverse proxy и применения HTTPS URL на клиентах/сервере. Билетный контракт ещё не вызван из Unity и не подключён к callback допуска `NetworkManager`; игровой NGO transport остаётся незашифрованным UDP, поэтому передавать билет через него без защиты нельзя. Это не готовая авторизация игрового сервера и не основание объявлять сервер онлайн. Выделенный сервер по-прежнему требует независимого от Player/Profile server-authority lifecycle и реального scene/world-комплекта. Проверенная копия Build Settings содержит только `SampleScene`; Island 39 и Mac saves не читались и не менялись.

Следующая задача P0 — реализовать и статически проверить NGO server-side admission/client ticket request без передачи bearer, одновременно подготовив требуемый HTTPS API endpoint для Mac и безопасную передачу ticket; затем строить DedicatedServerBootstrap/StartServer поверх независимого server-world root. Для проверки сцены пользователь на Mac должен открыть исходный проект в Unity `6000.3.29f1`, восстановить именно существующую `Island 39` и включить её в Build Settings без замены сцены и изменения saves; затем выполнить `Island Survival/Validate Mac Dedicated Server Scene`. Не запускать Mac или устройство тесты как выполненные на VPS. Коммит и push не выполнялись; `.priority-task-done` не создан.

## 2026-12-16 — Исправление пересечения мобильных кнопок и ошибок авторизации (P0)

- [x] Повторно проверены `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`, ветка `feature/unity-migration`, история и состояние дерева. Рабочих изменений до этой задачи не было. Изучены реальные реализации `MobileControls`, `GamePause`, меню авторизации/серверов и текущие ограничения Dedicated Server/scene.
- [x] В `MobileControls` отодвинуты друг от друга прямоугольники касания/отрисовки «Прыжок», «Бег» и «Удар». Ранее на альбомных разрешениях вертикальные зоны «Прыжок» и «Бег» пересекались, причём обработчик касания первым выбирал прыжок. В существующую Editor-проверку добавлена геометрическая проверка Safe Area и попарных пересечений для четырёх портретных/альбомных/вырезных размеров, обеих раскладок рук и максимального масштаба кнопок.
- [x] В `MainMenu` убрано отображение англоязычного `UnityWebRequest.error` при регистрации/входе; сетевые и HTTP-ошибки отображаются русскими сообщениями, включая требование HTTPS.
- [x] `DedicatedServerBuildPreflight` теперь после проверки Build Settings читает `Island 39` и проверяет, что `SandboxNetwork` и его текущие общие зависимости (`PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`) находятся на одном GameObject, как требует реальный `GetComponent()`-путь. Если сцена не открыта, она загружается аддитивно и закрывается в `finally`; уже открытую сцену инструмент оставляет открытой. Код не сохраняет и не изменяет сцену. Успешный диалог отдельно сообщает, что это ещё не Dedicated Server lifecycle/build.
- [x] ROADMAP отмечает только эти конкретные подзадачи P0 выполненными.
- [x] Проверки: независимый Python-расчёт той же геометрии прошёл для 4 размеров × 2 раскладок; Python `py_compile` прошёл для API/ticket-модуля и теста; `python3 -m unittest tests.test_game_admission_ticket` — 3 теста прошли; `git diff --check` прошёл. Изменённый diff просмотрен.
- [ ] Unity Editor/C#-компилятор отсутствуют; новая Editor-проверка и сборка/проверка интерфейса на iOS/Android не запускались. Python-расчёт не является Unity runtime-проверкой.

Ограничения и блокировки. Dedicated Server и server-side admission по-прежнему не реализованы. NGO использует незашифрованный UDP; одноразовый ticket из HTTPS API нельзя передавать через `ConnectionApprovalData` как секрет, так как его можно перехватить и повторно предъявить. Нужен защищённый игровой транспорт либо протокол владения с доказуемой защитой от перехвата/гонки, и интеграция API/NGO. Сборка API сейчас не поднимает HTTPS. Также в checkout отсутствуют подтверждённая сцена `Island 39` и пользовательские Mac save-файлы; нельзя проверить компоненты сцены, подключить server-world storage или мигрировать legacy-профиль. Сохранения Mac не читались и не менялись. `.priority-task-done` не создан.

Следующая задача P0 — продолжить доступную реализацию server-authority и защищённого server-side admission после получения состава настоящей сцены. Точный шаг на Mac: открыть проект в Unity `6000.3.29f1`, восстановить именно существующую сцену `Island 39`, включить исходную сцену (не `SampleScene`) в Build Settings без изменения файлов saves и запустить `Island Survival/Validate Mac Dedicated Server Scene`; затем передать перечень игровых объектов/компонентов сцены и доступ к её ассетам в checkout. До этого не создавать пустой мир/миграцию. Продолжить следующую независимую подзадачу P0, не переходя к другим разделам ROADMAP. Коммит и push не выполнялись.

## 2026-12-16 — Запрет передачи учётных данных через HTTP (P0)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, история и чистота исходного рабочего дерева. Прослежены реальные корутины регистрации/входа, проверки сессии, авторизации перед подключением и выхода в `MainMenu`.
- [x] `MainMenu` теперь нормализует URL API и принимает только HTTPS без userinfo, query и fragment. HTTP блокируется до отправки пароля на `/v2/register`/`/v2/login` и до отправки bearer при проверке/отзыве сессии. Для небезопасного старого URL сессия очищается перед сетевым запросом; logout не отправляет токен и сообщает об ошибке.
- [x] Добавлена Editor-проверка валидного HTTPS base URL и отказа для HTTP, URL с встроенными credentials, query, fragment и относительного адреса; проверка включена в `Island Survival > Check Secure Authentication URLs` и агрегированное меню `Island Survival > Проверить подбор в LAN`. ROADMAP отмечает только эту подзадачу.
- [x] Реальные доступные проверки: `git diff --check` прошёл; Python-assertions подтвердили общий HTTPS guard в регистрации/входе, проверке сессии, допуске к подключению и logout; `python3 -m py_compile persistence/app.py persistence/admission.py tests/test_game_admission_ticket.py` прошёл; `python3 -m unittest tests.test_game_admission_ticket` — 3 теста прошли.
- [ ] Unity Editor/C#-компиляторы и Mac здесь отсутствуют; новая Editor-проверка, C#-компиляция, UI runtime, API/TLS интеграция и подключение к игровому серверу не запускались.

Ограничения и проблемы. Persistence API Compose по-прежнему не настраивает TLS и слушает HTTP, поэтому новая защита намеренно делает текущий HTTP deployment непригодным для регистрации/входа до настройки HTTPS. Серверный NGO admission всё ещё не подключён; короткий ticket нельзя отправлять через незашифрованный UDP. В checkout нет сцены `Island 39` и подтверждённых Mac saves. Ничего из Mac scene/save каталога не читалось и не менялось. `.priority-task-done` не создан.

Следующая задача P0 — на Mac включить TLS для Persistence API и задать HTTPS URL в Unity, не ослабляя блокировку HTTP; затем открыть проект в Unity `6000.3.29f1`, восстановить именно существующую сцену `Island 39`, включить оригинал в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать состав игровых объектов/компонентов сцены и доступ к ней в checkout; после этого продолжить `DedicatedServerBootstrap`/`StartServer()` и server-world path. Не трогать исходные saves; коммит и push не выполнять.

## 2026-12-16 — Доверенная HTTPS-схема за TLS proxy для API (P0)

- [x] Повторно проверены инструкции, P0-план, ветка/история и чистое исходное рабочее дерево. Изучены текущие FastAPI ticket/session routes, Compose и Dockerfile. Найдено: даже при TLS termination `request.url.scheme` оставался бы `http`, потому что API запускался без безопасной обработки proxy-схемы; билетные маршруты продолжили бы отвечать `426`.
- [x] Добавлен stdlib ASGI middleware: защищённые `/v2/` и `/internal/v2/` пути требуют HTTPS до обработки маршрутом; HTTPS за proxy признаётся только при явном allowlist IP/CIDR и ровно одном `X-Forwarded-Proto: https`. Не доверять wildcard, неизвестным адресам, повторам и цепочкам значений. Compose передаёт `TRUSTED_HTTPS_PROXY_IPS`, Dockerfile включает middleware в API image; документация требует ограничить API порт proxy и не включать устройства клиентов в proxy CIDR.
- [x] Добавлены 6 dependency-free ASGI unit-проверок для прямого HTTP, spoofed header, доверенного TLS proxy, HTTP/duplicate/chained forwarded headers, прямого HTTPS, `/health` и валидации allowlist.
- [x] Реальные проверки прошли: `python3 -m py_compile persistence/app.py persistence/admission.py persistence/https_proxy.py tests/test_game_admission_ticket.py tests/test_https_proxy.py`; `python3 -m unittest tests.test_game_admission_ticket tests.test_https_proxy` — 9 тестов прошли; `git diff --check` прошёл.
- [x] Полный доступный набор `python3 -m unittest discover -s tests` — 44 теста прошли.
- [ ] FastAPI/PostgreSQL/Docker интеграционные проверки не запускались: пакеты `fastapi`, `psycopg`, `pydantic`, `httpx` и `starlette` в среде отсутствуют; Docker и системные пакеты устанавливать нельзя. Unity, Mac и TLS proxy не запускались.

Ограничения и проблемы. Это устраняет несовместимость API с HTTPS reverse proxy и закрывает `/v2/` от прямого HTTP, но не устанавливает/настраивает TLS proxy на Mac. Серверный NGO admission всё ещё не интегрирован; билет нельзя передавать через открытый UDP. Dedicated `StartServer`, независимый world storage и безопасная миграция Island 39 также не реализованы; checkout не содержит сцену и подтверждённые saves. Не проверены реальные FastAPI middleware lifecycle, контейнерная сеть, сертификаты и Unity runtime.

Точный следующий шаг на Mac: восстановить именно существующую сцену `Island 39`, открыть её в Unity `6000.3.29f1`, включить оригинал в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Отдельно развернуть Persistence API за TLS proxy, ограничить порт 8010 только proxy и задать `TRUSTED_HTTPS_PROXY_IPS` равным адресу/CIDR proxy; затем проверить `/v2/session` и `/v2/game-ticket` по HTTPS, убедившись, что прямой HTTP даёт 426. Передать в checkout состав игровых объектов/компонентов сцены для продолжения server-authority lifecycle и безопасного server-world path. Исходные saves не читать/не менять с VPS. `.priority-task-done` не создан; коммит и push не выполнялись.


## 2026-12-16 — Server-only snapshots общего мира Island 39 (P0)

- [x] Повторно проверены инструкции, P0-документы, ветка `feature/unity-migration`, история и состояние рабочего дерева. Прослежены API snapshot schema и существующие per-account `/v2/saves/{world}/{kind}`. Unity API, FastAPI routes и server-ticket scope разделены; исходные файлы Mac не читались.
- [x] Добавлены `GET` и `PUT /internal/v2/world/{world_id}/{kind}` только для `Island 39` и общих `buildings`, `stations`, `resources`, `drops`. Endpoint требует отдельный `X-Game-Server-Key`/`GAME_SERVER_SHARED_SECRET`; middleware уже принудительно требует HTTPS для `/internal/v2/`. Shared rows используют owner scope `__server_world__` и не совпадают с per-account snapshots.
- [x] Запись использует compare-and-swap: revision `0` создаёт только отсутствующую запись, ненулевая revision обновляет лишь актуальную строку; duplicate/stale write даёт HTTP 409. GET отсутствующего снимка даёт 404. Пустые или неподходящие world/kind fail closed. Добавлены stdlib unit-проверки допустимой области мира.
- [x] Обновлены `persistence/README.md` и P0 в `ROADMAP.md` с точным контрактом и ограничениями.
- [x] Проверки: `python3 -m py_compile persistence/app.py persistence/admission.py tests/test_game_admission_ticket.py` прошёл; `python3 -m unittest tests.test_game_admission_ticket` — 4 теста прошли; полный доступный `python3 -m unittest discover -s tests` — 45 тестов прошли; `git diff --check` прошёл. Изменённый diff просмотрен.
- [ ] FastAPI/PostgreSQL/Docker интеграционные проверки не запускались: нужные FastAPI/Psycopg зависимости и Docker в VPS недоступны/не устанавливались. Unity C# compile, Dedicated Server, scene/runtime и два клиента не проверялись. Новые endpoints пока не вызываются Unity.

Ограничения и проблемы. Это реализует API storage path для server-owned snapshot-ов, но не server-authority lifecycle, не запуск `StartServer()`, не загрузку/сохранение snapshots из Unity и не миграцию legacy saves. Не копировать `__server_world__` из аккаунтных профилей автоматически. Перед первым импортом существующих `Island 39` данных требуется подтверждённая сцена, валидированные снимки и резервируемая миграция. Сцены `Island 39` и подтверждённых Mac saves в checkout нет; оригиналы не открывались и не менялись. TLS proxy на Mac не настроен. `.priority-task-done` не создан; commit/push не выполнялись.

Следующая задача P0: на Mac в Unity `6000.3.29f1` восстановить именно существующую сцену `Island 39`, включить оригинал в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать фактическую иерархию `SandboxNetwork`/игровых компонентов. Сцена и prefab-композиция нужны, чтобы добавить Dedicated Server bootstrap к реальному lifecycle, а не создавать параллельный или пустой world root. Отдельно развернуть Persistence API за TLS proxy, ограничить доступ к порту API и проверить `/internal/v2/world/Island%2039/{kind}` на Mac с 404/созданием/revision-CAS/409, не используя и не перезаписывая legacy saves. Затем подключить Unity server snapshot client и продолжить независимый `StartServer()`/server-world flow.

## Уточнение после проверки официального API Unity Transport (P0)

Проверены `Packages/packages-lock.json` и документация Unity для NGO/Unity Transport: проект резолвит `com.unity.transport` 2.7.4; `UnityTransport` поддерживает `SetClientSecrets` и `SetServerSecrets`, а транспорт может использовать защищённый UDP с проверкой сертификата сервера. Поэтому передача короткого admission ticket по открытому UDP — устранимая текущая конфигурация, а не неизбежное ограничение NGO. Методы в проект не добавлены, сертификаты не созданы и UTP runtime не проверен. Следующая доступная кодовая подзадача P0 — ввести fail-closed certificate config для сетевого клиента/будущего dedicated server; закрытый ключ хранить только вне мобильной сборки и загружать на Mac из конфигурации сервера. После этого подключить ticket request/approval. Источники: [Unity Transport secure client/server](https://mp-docs.dl.it.unity3d.com/transport/current/secure-connection/) и [NGO UnityTransport API](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.Transports.UTP.UnityTransport.html). Эти сведения не меняют факт, что текущий игровой транспорт остаётся незашифрованным.

## 2026-12-16 — Повторная проверка текущего приоритета P0

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, последние коммиты и чистое исходное дерево. Изучены `MainMenu.AuthorizeAndConnect`, `SandboxNetwork.StartSession/OpenSession/Connect`, NGO начальный sync, `PlayerInventory` и контракт `persistence/app.py` для игровых билетов и общих снимков.
- [x] Подтверждён разрыв server-side admission: клиент перепроверяет `/v2/session`, затем загружает сцену и запускает `StartClient()`. Unity не запрашивает `/v2/game-ticket`; в NGO отсутствуют включённый `ConnectionApproval` и серверное атомарное потребление билета. До текущей правки ни один путь не настраивал transport secrets; теперь fail-closed client setup вызван только из авторизованного flow, а dedicated server path всё ещё отсутствует. Передачу билета до серверной TLS/approval интеграции не включать.
- [x] Подтверждено, что текущий общий lifecycle mode 1 ждёт `PlayerInventory.HostProfileReady` и поднимает LAN host; dedicated server без профиля и локального игрока не реализован. `InitialSyncReady` проверяет четыре состояния для LAN client, но серверные `/internal/v2/world/...` снимки пока не подключены к Unity.
- [x] Проверки: `python3 -m unittest discover -s tests` — 45 тестов прошли; `git diff --check` прошёл. В окружении доступны Python 3.10.12; `unity`/`Unity` и `dotnet` не найдены. C# компиляция и Unity Editor сценарии не запускались.
- [x] Добавлен `NetworkTransportSecurity`: авторизованный клиентский запуск требует PEM CA из `Resources/Island39ServerCA`, настраивает `UnityTransport.SetClientSecrets` для `island39.local` и fail closed при отсутствии/ошибке конфигурации. LAN flow не включает этот флаг и остаётся отдельной песочницей. Серверный метод читает PEM certificate/private key только по внешним путям окружения `ISLAND39_SERVER_CERTIFICATE_FILE` и `ISLAND39_SERVER_PRIVATE_KEY_FILE`; секретный ключ не сериализован в клиентские Assets. Добавлен Editor-пункт проверки структуры PEM и описана конфигурация в README.
- [x] ROADMAP уточнён по подтверждённому разрыву допуска. `DEVELOPMENT_LOG.md`, `ROADMAP.md`, `IslandSurvival/README.md` и UTP security scripts изменены; сцена и сохранения не менялись. `.priority-task-done`, commit и push не создавались.

Ограничения. Checkout содержит только `SampleScene` в Build Settings, подтверждённой сцены `Island 39` и Mac saves нет. Persistence API настроен на HTTP в исходном локальном deployment; защищённый HTTPS proxy/сертификаты не предоставлены. Без настоящей сцены нельзя проверить root-композицию и подключить существующие сериализаторы мира; без TLS/сертификата нельзя безопасно передать короткий ticket NGO серверу. Это блокирует безопасное завершение интеграции, но не закрывает P0. Unity/устройства/Mac не проверялись.

Точные следующие действия пользователя на Mac:
1. В Unity `6000.3.29f1` открыть именно рабочую копию проекта с локальными ассетами, восстановить исходную сцену `Island 39` (не создавать замену из `SampleScene`), включить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать результат проверки и перечень объектов/компонентов на игровом root; не перемещать и не импортировать поверх оригиналы save-файлов.
2. Развернуть Persistence API только за TLS reverse proxy, закрыть прямой доступ клиентов к порту 8010, задать узкий `TRUSTED_HTTPS_PROXY_IPS` и HTTPS URL с проверяемым сертификатом. Проверить `/v2/session`, выдачу `/v2/game-ticket` по HTTPS, отказ на HTTP (426), затем проверить внутренний consume с отдельным server secret и тестовыми билетами. Не публиковать секреты и не затрагивать `Island 39` saves.
3. После получения состава сцены и CA/server certificate продолжить P0-код: fail-closed UTP security config, NGO approval с одноразовым consume, затем отдельный dedicated `StartServer`/общие server snapshots и безопасная миграция.

Серверный UTP loader пока не вызывается, так как dedicated bootstrap отсутствует; клиентский CA asset отсутствует в checkout, поэтому авторизованное подключение fail closed до добавления доверенного CA после выпуска сертификатов. Метод проверки PEM только проверяет структуру границ, а не криптографическую корректность/цепочку сертификатов. C# компиляция, Editor-пункт, UTP handshake, Dedicated Server, API/TLS интеграция и устройства не проверялись. До этого не реализован безопасный dedicated lifecycle и не закрыта Unity runtime проверка; другие пункты ROADMAP остаются отложены. Маркер `READY_FOR_UNITY_TEST` намеренно не создан.

## 2026-12-16 — Настройка корневого каталога игровых сохранений (P0, частично заблокировано)

- [x] Повторно проверены инструкции, P0-список, актуальный лог, ветка и рабочее дерево. Проверено, что профиль игрока, постройки, drops и ресурсы строят локальные пути отдельно напрямую от `Application.persistentDataPath`; конфигурируемый каталог должен быть общим и не смешивать существующие namespace режимов.
- [x] Добавлен fail-closed `PersistencePaths`: без переменной окружения используется прежний `Application.persistentDataPath`; `ISLAND39_DATA_DIR` принимается только как абсолютный нормализуемый путь и отклоняет относительный путь и корень диска. Путь подключён к сериализаторам профиля игрока, построек и drops. Добавлена Editor-проверка резолвера и её вызов из агрегированного сценария проверок.
- [ ] Полная интеграция заблокирована: `IslandSurvival/Assets/_Game/Scripts/Player/ResourcePersistence.cs` принадлежит `nobody:nogroup` с режимом `0664`; текущий пользователь не является владельцем или участником группы и не может менять файл. Я не менял владельца/права и не заменял файл. Поэтому `ISLAND39_DATA_DIR` пока не управляет сохранением ресурсов, и dedicated запуск не должен использовать его до завершения интеграции.
- [x] `git diff --check` прошёл; `python3 -m unittest discover -s tests` — 45 тестов прошли (это проверки существующего Python API, не Unity-изменений). Статический поиск подтвердил, что `PlayerInventory.Save`, `HouseBuilder` и `DropPersistence` используют общий resolver, а `ResourcePersistence` пока остался на `Application.persistentDataPath` из-за недоступного на запись файла. `unity`/`Unity` и `dotnet` не найдены; C# compile, Editor-сценарий, Mac и устройства не запускались.
- [ ] Dedicated bootstrap, `StartServer()`, server-owned четыре snapshot, server-side ticket approval, миграция legacy `Island 39`, build/launchd и интеграционные проверки двух клиентов остаются незавершёнными. `.priority-task-done` не создан.

Следующий точный шаг на Mac/VPS checkout: восстановить изменяемый оригинал `ResourcePersistence.cs` без изменения содержимого saves и без замены локального исходника пользователя; затем завершить перевод всех четырёх сериализаторов на единый root и выполнить Editor-проверку `Check Dedicated Server Data Directory`. На Mac открыть именно существующую сцену `Island 39` в Unity `6000.3.29f1`, включить исходник в Build Settings и запустить `Validate Mac Dedicated Server Scene`; передать фактический состав root-объекта/ассеты. Пока это не сделано, не запускать сборку/миграцию поверх `Island 39`. После разблокировки продолжить интеграцию server-world snapshot API и dedicated bootstrap в P0. Unity compile/runtime и API/Mac/device проверки не заявляются.

## 2026-12-16 — Устойчивый адрес авторизованного Mac-сервера (P0)

- [x] Адрес игрового сервера по умолчанию в авторизованном меню изменён с DHCP-IP `192.168.0.121` на `island39.local`, совпадающий с CN уже настроенного CA-проверяемого UTP-соединения. LAN-песочница и её ввод IP не менялись. Игровой порт остаётся 7777/UDP.
- [x] Добавлена fail-closed проверка переопределённого значения `server.game.address`: разрешены hostname/IP без схемы, пути, порта или управляющих символов; добавлена Editor-проверка хороших/плохих адресов в существующий агрегированный сценарий.
- [x] По `Packages/packages-lock.json` подтверждены NGO 2.14.0 и Unity Transport 2.7.4; официальный changelog NGO указывает hostname support в `SetConnectionData` начиная с NGO 2.4 при UTP >= 2.4. Это подтверждает API-совместимость, но не работу Bonjour DNS на Mac/iOS.
- [x] `git diff --check` прошёл, статические проверки конфигурации данных и исходников прошли, `python3 -m unittest discover -s tests` — 45 тестов прошли (backend; не Unity).
- [ ] Не проверены/не реализованы: разрешение `island39.local` в сети пользователя, фактическое health/online состояние UDP-сервера, dedicated StartServer, NGO approval и ticket consume. Unity Editor, C# compile, Mac и устройства недоступны на VPS.

Точная проверка пользователя на Mac после восстановления существующего проекта: назначить Mac Bonjour/local hostname `island39.local` и проверить разрешение имени с обоих устройств; сертификат сервера должен содержать это имя; включить iOS local-network permission, если ОС блокирует Bonjour/локальное соединение; выполнить авторизованное подключение по умолчанию без ввода IP. Не выдавать успешную авторизацию API за online игрового UDP-сервера. Точный дальнейший кодовый шаг P0 остаётся безопасное завершение общего data root после разблокировки `ResourcePersistence.cs`, затем server snapshot/ticket/`StartServer()` интеграция. Маркер готовности Unity не создан.

## 2026-12-16 — iOS объяснение доступа к локальной сети (P0)

- [x] Добавлен Unity iOS post-build hook, который идемпотентно записывает русский `NSLocalNetworkUsageDescription` в `Info.plist`. Это объяснение соответствует авторизованному соединению по UDP и `.local`; дополнительные типы `NSBonjourServices` не нужны для текущего прямого соединения без browse/register.
- [x] Основание перепроверено по Apple Developer Documentation: локальные исходящие UDP-пакеты и разрешение имени `.local` требуют local-network access; приложение должно содержать `NSLocalNetworkUsageDescription`. Код не пытается автоматически получить/обойти согласие пользователя.
- [ ] Не запускались iOS post-build hook, генерация Xcode-проекта, первый системный prompt, пользовательское разрешение и соединение на устройствах: Unity/Mac/iOS устройства отсутствуют. Android разрешения/сетевое поведение также требуют проверки на целевой версии ОС.

Следующий точный шаг пользователя: в Unity `6000.3.29f1` собрать iOS проект, проверить наличие `NSLocalNetworkUsageDescription` в созданном `Info.plist`, установить на устройство, разрешить Local Network и проверить разрешение `island39.local`/UDP 7777. Затем выполнить тот же авторизованный сценарий на Android и сверить системные разрешения. Это не заменяет незавершённые Dedicated Server lifecycle, серверный допуск, snapshots/миграцию и отсутствие исходной сцены в checkout.

## 2026-12-16 — Исправление hostname при запуске авторизованного сервера (P0)

- [x] Повторно прочитаны инструкции, P0-приоритет, ROADMAP и актуальный код `MainMenu`. Прослежена цепочка адреса: серверный список выбирает `island39.local`, но `LaunchIsland` повторно проверял только IPv4 и отклонял hostname до загрузки сцены.
- [x] Добавлена отдельная нормализация адреса запуска: авторизованный путь (`requireSession`) принимает только валидный hostname/IP без схемы, порта или пути; LAN-песочница по-прежнему принимает только IPv4. Ошибка LAN теперь сообщает требование IPv4 по-русски.
- [x] В существующую Editor-проверку `CheckGameHostConfiguration` добавлены случаи авторизованного `island39.local`, запрета hostname в LAN и принятия IPv4 в LAN. Обновлена соответствующая запись P0 в ROADMAP.
- [x] Доступные проверки: `git diff --check` прошёл; `python3 -m unittest discover -s tests` — 45 тестов прошли. Изменённый C# diff просмотрен.
- [ ] Unity Editor/C#-компилятор отсутствуют; Editor-проверка, C# compilation, разрешение Bonjour `.local`, игровой UDP handshake и устройства не проверялись. Python API tests не проверяют изменённый C#.

Ограничения и точная следующая задача P0.1: общий каталог данных по-прежнему не подключён к ресурсному сериализатору — `ResourcePersistence.cs` в текущем checkout принадлежит `nobody:nogroup`, а агент не имеет права записи; файл и права не менялись. В checkout также отсутствуют исходная сцена `Island 39` и подтверждённые Mac saves. Следующий шаг: предоставить в рабочей копии изменяемый оригинал `ResourcePersistence.cs` (или восстановить его обычными средствами владельца checkout без изменения содержимого saves), подключить `PersistencePaths` в ресурсный сериализатор и пройти Editor-проверку каталога; на Mac открыть существующую сцену `Island 39` и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. После этих входных условий продолжить dedicated lifecycle и серверные snapshots. `.priority-task-done` не создан; Unity/Mac/устройства не проверялись, commit/push не выполнялись.

## 2026-12-16 — Компактная панель паузы на мобильных экранах (P0.3)

- [x] Во время проверки доступных подзадач P0 найден дефект `GamePause`: панель ограничивалась Safe Area, но содержимое настроек рисовалось без прокрутки, а размеры кнопок уменьшались пропорционально панели. На компактном экране и при включённом гироскопе действия внизу панели могли быть недоступны.
- [x] Панель теперь центрируется и ограничивает ширину/высоту Safe Area; все настройки помещены в scroll view с 48 px высотой кнопок. Геометрическая Editor-проверка дополнена компактной Safe Area; агрегированная проверка `Island Survival > Проверить подбор в LAN` уже вызывает `GamePause.CheckGraphicsSettings`.
- [x] Изменены `GamePause.cs`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`. Исходные сцены, сохранения и конфигурация Git не затрагивались.
- [x] `git diff --check` прошёл. `python3 -m unittest discover -s tests -v` — 45/45 прошли; они не покрывают изменённый C#.
- [ ] Unity Editor, C# compilation, Editor menu и iOS/Android runtime не доступны на VPS; кодовая проверка раскладки здесь не запускалась и не считается выполненной.
- [ ] Блокеры P0 остаются: изменяемый оригинал `ResourcePersistence.cs` недоступен из-за владельца `nobody:nogroup`; сцена `Island 39` и подтверждённые Mac saves отсутствуют в checkout. Dedicated bootstrap/`StartServer`, загрузка четырёх серверных snapshots, NGO ticket approval/consume и Mac launchd не реализованы.

Точная следующая задача P0: получить изменяемый оригинал `ResourcePersistence.cs` без изменения Mac saves, а также открыть на Mac исходную сцену `Island 39` и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. После снятия этих блокеров подключить единый data root ко всем четырём сериализаторам, затем продолжить dedicated `StartServer` lifecycle и интеграцию server snapshots/admission. Пользовательская Mac-проверка: `Island Survival > Проверить подбор в LAN` после изменения панели, затем визуально проверить прокрутку паузы на компактном iOS/Android экране в портретной и альбомной ориентации. Маркер `.priority-task-done` не создан.
# 2026-12-16 — Повторная проверка блокеров P0

- [x] Перечитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration` и отсутствие изменений до начала работы.
- [x] Изучены `SandboxNetwork.StartSession/OpenSession/Connect`, `MainMenu` авторизованного flow, `NetworkTransportSecurity`, все доступные сериализаторы, ticket/snapshot API, Editor preflight и конфигурация сцены. Существующий режим `StartSession(1)` ждёт профиль и четыре загрузчика и вызывает `StartHost`; авторизованный клиент только проверяет `/v2/session`, затем загружает сцену. NGO approval, ticket issue/consume и dedicated bootstrap не подключены.
- [x] Перепроверен прежний блокер прав: `ResourcePersistence.cs` — `nobody:nogroup`, `0664`; текущий процесс — `survival-agent`, отдельная группа. Владелец, права и файл не изменялись. Перепроверен `EditorBuildSettings.asset`: включена только `Assets/Scenes/SampleScene.unity`; исходной сцены `Island 39` в checkout нет.
- [x] Реальная доступная проверка: `python3 -m unittest discover -s tests -v` — 45/45 прошли (backend Python, не Unity/C#). `git diff --check` прошёл. В окружении не найдены Unity Editor и `dotnet`.
- [ ] Новая игровая функциональность в этой проверке не изменена: безопасная реализация `StartServer`, admission и общего сохранения зависит от недоступного для записи исходника `ResourcePersistence.cs` и состава отсутствующей реальной сцены. Не создавать пустую сцену и не обходить проверку сертификатов/серверного допуска.
- [ ] P0 остаётся открытым. Не созданы `.priority-task-done`, commit или push. Unity, Mac, API/TLS интеграция, Dedicated Server и устройства не запускались.

Точная следующая задача: в рабочем checkout восстановить владельцем доступный для записи оригинальный `IslandSurvival/Assets/_Game/Scripts/Player/ResourcePersistence.cs`, не меняя содержимое пользовательских saves; затем в Unity `6000.3.29f1` открыть проект с локальными ассетами Mac, проверить наличие именно существующей сцены `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать фактический состав сетевого root и результат preflight. После этого подключить все четыре сериализатора к общему каталогу, затем реализовать отдельный `StartServer` lifecycle, ticket admission и серверные snapshots; собирать и запускать только после проверок снимков/ревизий и сцены.

## 2026-12-16 — Проверка доступных частей P0

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное задание `PRIORITY_MAC_SERVER.md`; изучены история последних пяти коммитов и рабочее дерево. Ветка — `feature/unity-migration`, изменений до проверки не было.
- [x] Прослежены реальные участки `MainMenu` (регистрация, вход, выход, `/v2/session`, список Island 39, авторизованный переход), `SandboxNetwork` (стартовый режим, host profile gate, `StartHost`, snapshot readiness/retry/timeout), `NetworkTransportSecurity`, `PersistencePaths` и Editor preflight. Python API уже содержит `/v2/game-ticket`, атомарный consume и четыре CAS snapshot endpoints; Unity их не вызывает и NGO `ConnectionApproval`/consume отсутствует.
- [x] Подтверждены блокеры безопасной реализации P0.1: `ResourcePersistence.cs` принадлежит `nobody:nogroup`, текущая учётная запись не имеет права записи; Build Settings содержит только `SampleScene`, а исходной сцены `Island 39` в checkout нет. Владельцы, права, сцены и сохранения не менялись.
- [x] `python3 -m unittest discover -s tests -v` — 45/45 прошли (Python API, HTTPS proxy и валидатор моделей; эти тесты не проверяют Unity/C# или NGO интеграцию).
- [ ] Unity Editor и `dotnet` отсутствуют. Не запускались C# compilation, Editor menu/preflight, Dedicated Server, Persistence API/TLS на Mac, игровая сеть и iOS/Android устройства. Эти результаты не считаются проверенными.
- [ ] В этой итерации безопасная Unity-функциональность P0 не изменена: подключение `StartServer` без общего каталогa для всех четырёх сериализаторов и без реальной сцены могло бы запустить пустое/неполное состояние либо переписать Island 39. Не создавались `.priority-task-done`, commit или push.

Точная следующая последовательность P0: (1) владелец рабочего checkout предоставляет изменяемый оригинал `ResourcePersistence.cs`, сохраняя исходное содержимое; (2) на Mac в проект с исходной сценой и локальными ассетами открыть `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`, передав результат и состав сетевого root; (3) подключить `PersistencePaths` ко всем четырём сериализаторам и добавить проверку/резервируемую миграцию исходных snapshot-файлов; (4) только после этого реализовать dedicated bootstrap, серверные snapshots, TLS server secrets и NGO ticket approval/consume. Далее подготовить и проверить Mac Dedicated build/launchd и выполнить двухклиентский сценарий перезапуска. До этих этапов маркер готовности не создавать.

## 2026-12-16 — Подготовка пользовательского launchd для P0.1

- [x] Повторно проверены `AGENTS.md`, актуальный P0/ROADMAP, последние записи журнала, ветка `feature/unity-migration`, рабочие изменения и исходники меню, сетевого lifecycle, сериализаторов, UTP security и scene preflight. До этой правки рабочее дерево было чистым.
- [x] Добавлен `tools/mac-island39-server/`: пользовательская launchd-обёртка управления, headless runner с `caffeinate`, генерация приватного per-user plist, лог-файлы и инструкция по подготовке конфигурации. Установка и запуск закрыты до подтверждённого dedicated bootstrap и существующего исполняемого Mac build; секреты не встраиваются в plist и не выводятся в логи. Скрипты не копируют и не меняют legacy saves.
- [x] Обновлены `IslandSurvival/README.md` и P0 в `ROADMAP.md`, чтобы отделить подготовленные deployment-файлы от ещё не реализованного/не проверенного сервера.
- [x] Проверки: `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` — успешно; `python3 -m unittest discover -s tests -v` — 45/45 прошли; `git diff --check` — успешно. Python-тесты проверяют backend и валидатор моделей, не launchd или Unity.
- [ ] Не запускались Mac `launchctl`/`plutil`/`caffeinate`, Unity build, C# compilation, API/TLS deployment, dedicated runtime, сеть, сон/перезапуск Mac или два мобильных клиента. Скрипты подготовлены, но не являются работающей серверной сборкой.
- [ ] Незавершённый `ResourcePersistence.cs` по-прежнему принадлежит `nobody:nogroup` и не доступен процессу для записи; Build Settings checkout содержит только `SampleScene`, оригинальная `Island 39` и подтверждённые legacy saves здесь отсутствуют. Не изменялись владельцы/права, сцены и файлы сохранений. `StartServer`, единый каталог четырёх сериализаторов, безопасная миграция, ticket approval/consume и snapshots из Unity остаются незавершёнными. `.priority-task-done`, commit и push не создавались.

Точный следующий шаг для пользователя на Mac/владельца checkout: предоставить в рабочей копии изменяемый оригинал `IslandSurvival/Assets/_Game/Scripts/Player/ResourcePersistence.cs`, не меняя его содержимое и saves; затем в Unity `6000.3.29f1` открыть проект с локальными ассетами, проверить именно исходную сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`, передав результат и состав `SandboxNetwork` root. До этих входных условий нельзя безопасно подключить полный общий каталог, миграцию и dedicated lifecycle. После их получения следующая независимая P0-последовательность: общий data root всех четырёх сериализаторов и резервируемая миграция, затем `StartServer`/snapshots/admission и Mac-сборка; launchd-обёртки устанавливать только после проверки реального bootstrap.

## 2026-12-16 — Единый каталог локальных снимков мира (P0.1)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, git history и чистота дерева перед правками. Изучены пути сериализации построек, станций/профилей, ресурсов и drops.
- [x] Проверка текущего окружения показала, что `ResourcePersistence.cs` теперь доступен для записи (`survival-agent:survival-agent`, `0664`), в отличие от предыдущих записей. Этот файл не заменялся и не перезаписывался целиком.
- [x] Исправлено расхождение: `ResourcePersistence` использовал напрямую `Application.persistentDataPath` и игнорировал `ISLAND39_DATA_DIR`. Пути построек, ресурсов и drops теперь создаются общим `PersistencePaths.WorldSnapshotPath`; профиль и станции уже используют тот же `PersistencePaths.RootDirectory`. Имена файлов и разделение solo/LAN/profile сохранены.
- [x] Расширен Editor preflight каталога: ожидаемые пути solo, LAN и профильного снимка проверяются вместе с нормализацией/отказом для опасных путей. Обновлены P0 статусы в `ROADMAP.md` и пункт меню `Check Dedicated Server Data Directory`.
- [x] Доступные проверки: `git diff --check` прошёл; статические Python assertions подтвердили использование общего helper всеми тремя world serializers и отсутствие прямого `Application.persistentDataPath` в `ResourcePersistence.PathName`; `python3 -m unittest discover -s tests -v` — 45/45 прошли. Python suite не проверяет изменённый C#.
- [ ] Unity Editor и `dotnet` отсутствуют; Editor preflight, C# compilation, Mac build, сериализацию/восстановление saves и выполнение на устройствах не запускал. Build Settings checkout всё ещё включает только `SampleScene`, исходная сцена `Island 39` и подтверждённые Mac save-файлы здесь отсутствуют; оригинальные saves не читались и не менялись.
- [ ] P0 остаётся открытым: dedicated bootstrap/`StartServer`, server-owned stations, безопасная миграция legacy `Island 39`, вызовы snapshot API из Unity и NGO ticket approval/consume не реализованы; TLS на Persistence API и Mac/два устройства не проверены. `.priority-task-done`, commit и push не создавались.

Точный следующий шаг на Mac: открыть исходный Unity проект с локальными ассетами, не меняя saves; добавить именно существующую сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать результат и объектный состав `SandboxNetwork` root. После подтверждения сцены продолжить P0.1: отдельный `StartServer` bootstrap с загрузкой/сохранением снимков всех четырёх world states и транзакционной миграцией станций из legacy host profile; до проверки snapshot/backup/revision и scene identity сервер не запускать. На VPS продолжать доступные независимые P0.2/P0.3 улучшения; маркер готовности не создавать.

## 2026-12-16 — Повторная проверка доступной реализации P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, полное задание `PRIORITY_MAC_SERVER.md`; изучены последние коммиты и подтверждена ветка `feature/unity-migration`. Рабочее дерево до правки было чистым.
- [x] Повторно прослежены фактические вызовы: `SandboxNetwork.StartSession(1)` ждёт `HostProfileReady` и готовность четырёх сериализаторов; `OpenSession/Connect` создаёт NGO `NetworkManager` и вызывает `StartHost()` для LAN. Точки `ConnectionApproval` и Unity-вызовы `/v2/game-ticket`, `/internal/v2/game-ticket/consume` и `/internal/v2/world/...` отсутствуют. `NetworkTransportSecurity.TryConfigureServer` существует, но не вызывается.
- [x] Проверено, что общие локальные пути уже подключены к `HouseBuilder`, `ResourcePersistence`, `DropPersistence` и profile/stations loader. Backend имеет ticket API и CAS snapshots; это не составляет игровую интеграцию.
- [x] Реальный Python suite: `python3 -m unittest discover -s tests -v` — 45/45 passed. Это проверки backend-примитивов/HTTPS middleware и валидатора моделей; они не покрывают Unity C#, NGO, БД интеграцию, API endpoints с PostgreSQL или игровой runtime. `git diff --check` прошёл перед обновлением этого журнала.
- [ ] Unity Editor и `dotnet` в окружении отсутствуют. Build Settings checkout содержит только `SampleScene`; оригинальная сцена `Island 39`, локальные ассеты и подтверждённые Mac save-файлы недоступны. Unity-компиляция, Editor preflight, Dedicated Server, API/TLS на Mac, launchd, UDP-соединение и устройства не запускались.
- [ ] Без сцены и сетевого root нельзя безопасно отделить общий профиль станций от игрока-хоста, подтвердить отсутствие камеры/UI на сервере или проверить миграцию старого профиля; голый `StartServer()` оставил бы существующие host-profile gates и не обеспечил бы начальные snapshot. Изменения C# в этом аудите не делались. Сцена и saves не создавались/не изменялись. `.priority-task-done`, commit и push не создавались.

Точный следующий шаг на Mac: в оригинальном проекте Unity `6000.3.29f1` открыть именно существующую `Island 39`, не изменять каталог `~/Library/Application Support/DefaultCompany/IslandSurvival/`, включить исходную сцену в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать результат и состав объекта `SandboxNetwork`, включая player/camera/UI и `PlayerInventory`. После этого продолжить P0.1 с server-owned загрузкой и backup/migration четырёх snapshots и legacy stations, затем CAS API, TLS/UTP и ticket approval. Только после компиляции и проверки этой интеграции собирать и запускать Mac Dedicated Server; P0.2/P0.3 оставлять в приоритете до завершения P0.

## 2026-12-16 — Unity-клиентский билет и NGO admission (P0.2)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `PRIORITY_MAC_SERVER.md`; проверены `feature/unity-migration`, история и чистое исходное дерево. По реальным вызовам подтверждено: клиент до этого только перепроверял `/v2/session`, затем загружал сцену; endpoint билета и атомарный consume в Unity не вызывались.
- [x] `MainMenu.AuthorizeAndConnect` после активной сессии запрашивает `/v2/game-ticket` по HTTPS, проверяет `world_id == Island 39`, срок не более 45 секунд и допустимый формат билета. Bearer отправляется только API; HTTP redirect отключён. Повреждённый/просроченный ответ не запускает игру.
- [x] Авторизованный клиент передаёт только короткий билет через NGO `NetworkConfig.ConnectionData`; перед подключением обязателен fail-closed `SetClientSecrets`. На успешном соединении билет удаляется из статического состояния и конфигурации NGO. При разрыве/reconnect клиент получает новый билет активной сессией; первоначальный таймаут не сбрасывается бесконечно при повторных отказах.
- [x] Для существующего server/host path добавлен opt-in `ISLAND39_REQUIRE_GAME_TICKET=1`: до запуска host требуется HTTPS API URL, server secret длиной не менее 32 символов и внешние UTP server certificate/key. Включается NGO `ConnectionApproval`; сервер принимает ограниченный payload, отправляет ticket на `/internal/v2/game-ticket/consume` с отдельным `X-Game-Server-Key`, отключает redirect, сверяет фактический ответ API (`player_id`, `world_id`) и fail-closed отказывает при таймауте, ошибке, повторном/истёкшем билете или неверном мире. Секреты и билет не пишутся в логи. Это ещё не Dedicated `StartServer` bootstrap.
- [x] В Editor-проверку UTP добавлены случаи валидации формата ticket и HTTPS API URL. Документация API, Mac env-конфигурации и актуальная версия Unity Transport сверены по `Packages/packages-lock.json`: NGO `2.14.0`, UTP `2.6.0` (исправлено прежнее неверное упоминание `2.7.4`).
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 45/45 прошли; `git diff --check` прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошёл; статические assertions подтвердили совпадение путей/полей client → NGO → API, `player_id`/world response и HTTPS gate. Это не компиляция Unity/C# и не интеграционный тест NGO.
- [ ] `Unity`/`dotnet` отсутствуют. Editor-пункт `Check UTP Certificate Configuration`, C# compilation, API/PostgreSQL с TLS proxy, сертификаты, UTP handshake, consume/replay, Mac build, выделенный сервер, UDP и устройства не запускались.

Блокеры P0 остаются: checkout содержит только `SampleScene`, нет исходной сцены `Island 39` и подтверждённых Mac save-файлов; выделенного bootstrap/`StartServer`, загрузки и CAS-сохранения четырёх world snapshots из Unity и резервируемой миграции построек/drops/resources/stations нет. TLS proxy и клиентский CA/server certificate не предоставлены. Исходные saves, сцены и права файлов не менялись. `.priority-task-done`, commit и push не создавались.

Точный следующий шаг на Mac: (1) открыть оригинальный Unity-проект `6000.3.29f1` с локальными ассетами, включить исходную `Island 39` (не `SampleScene`) в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`, передав результат и состав игрового root; не трогать исходные saves; (2) настроить API за TLS proxy с узким `TRUSTED_HTTPS_PROXY_IPS`, выдать CA/server certificate и заполнить секреты только в защищённом `server.env`; интеграционный тест допуска выполнять только после реализации Dedicated bootstrap. Следующая кодовая задача того же P0 — на подтверждённой сцене реализовать server-owned `StartServer`, четыре начальных snapshot и reconnect через server world store с CAS/backup-проверками; затем сделать идемпотентную миграцию legacy Island 39, Dedicated build и macOS launchd приёмку. До этих условий маркер готовности не создавать.

## 2026-12-16 — Проверки CAS-снимков общего мира (P0.4)

- [x] Изучены актуальные `/internal/v2/world/{world_id}/{kind}` endpoints и их SQL: общий owner `__server_world__`, только четыре состояния `Island 39`, создание на revision 0 без перезаписи, обновление через compare-and-swap. Эти операции не относятся к инвентарю игрока.
- [x] SQL/CAS-операции вынесены в `persistence/world_snapshots.py`; HTTP handlers в `persistence/app.py` преобразуют ошибки области/отсутствия в 404, конфликт ревизии в 409. Публичный контракт и обязательный server-secret dependency сохранены.
- [x] Добавлены исполняемые fake-DB проверки: create/read/update с ревизиями, повторное создание не затирает существующий снимок, stale revision не меняет данные, server stations не затрагивают player stations, чужие world/kind и отсутствующий snapshot отклоняются. Также проверен fail-closed примитив server secret.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 50/50 прошли; `python3 -m py_compile persistence/world_snapshots.py tests/test_server_world_snapshots.py` — успешно; `git diff --check` — успешно. Тесты snapshots используют подмену DB и не запускают PostgreSQL/API приложение.
- [ ] `fastapi`, `pydantic`, `psycopg` отсутствуют в окружении; HTTP route, PostgreSQL, TLS proxy и реальная API интеграция не запускались. Unity Editor/`dotnet`, C# compilation, dedicated bootstrap/`StartServer`, сцена Island 39, Mac build/launchd и два клиента не проверялись.
- [ ] P0 остаётся открытым: Unity не вызывает server-world endpoints; нет выделенного lifecycle без профиля-хоста, общей загрузки четырёх snapshots, безопасной миграции legacy построек/drops/resources/stations или подтверждённого запуска Mac сервера. Сцена и Mac saves в checkout отсутствуют; существующие пользовательские файлы не читались и не менялись. `.priority-task-done`, commit и push не создавались.

Точная следующая кодовая задача P0.1: добавить fail-closed dedicated bootstrap в `SandboxNetwork` с отдельным server mode и `NetworkManager.StartServer()`, без client camera/UI и host profile; связать четыре сериализатора со snapshot API revision/backup lifecycle, затем реализовать и проверить идемпотентную миграцию legacy станций/снимков. Точный шаг пользователя на Mac перед сборкой: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/`, включить исходную сцену `Island 39` в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать результат вместе с составом `SandboxNetwork` root. Не создавать сцену из `SampleScene`; Dedicated build/launchd и двухустройственную проверку выполнять после реализации bootstrap и миграции.

## 2026-12-16 — Проверки хранения билетов игрового допуска (P0.2/P0.4)

- [x] Повторно прочитаны инструкции, P0, ROADMAP и журнал; проверены ветка `feature/unity-migration`, история и чистое исходное дерево. По реальным маршрутам `/v2/game-ticket` и `/internal/v2/game-ticket/consume` прослежены повторная проверка активной сессии, привязка билета к сессии, 45-секундный срок и атомарный SQL `DELETE ... RETURNING`.
- [x] SQL выдачи/погашения вынесен без изменения HTTP контракта в `persistence/game_admission.py`; маршруты `persistence/app.py` продолжают проверять HTTPS и server secret, а выдача повторно проверяет владельца и срок сессии в транзакции. Добавлены fake-DB проверки digest-only хранения, однократного погашения, отказа при повторе/неверном мире/истёкшем билете/сессии и отзыве сессии.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 55/55 прошли; `python3 -m py_compile persistence/game_admission.py persistence/app.py tests/test_game_admission_storage.py` — успешно; `git diff --check` — успешно. Изменённый модуль сам по себе использует только Python standard library.
- [ ] Тесты используют SQL-shaped fake DB, не реальный PostgreSQL и не конкурентные транзакции; FastAPI зависимости, API/TLS, Unity, NGO, Dedicated Server, Mac и устройства здесь не запускались.
- [ ] P0 остаётся открытым: в checkout только `SampleScene`, нет исходной сцены и подтверждённых Mac saves, TLS proxy/сертификатов, Unity Dedicated bootstrap/`StartServer`, Unity-вызовов четырёх CAS snapshots и безопасной миграции. Пользовательские файлы не читались и не менялись. `.priority-task-done`, commit и push не создавались.

Точная следующая задача: в оригинальном Unity-проекте на Mac включить существующую `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`, передав результат и состав объекта `SandboxNetwork`; не менять legacy saves. После этого продолжить тот же P0.1: server-owned lifecycle без `HostProfileReady`, загрузка четырёх снимков с ревизиями/backup и идемпотентная миграция. До этого не активировать launchd gate и не считать backend fake-тесты фактической авторизацией игрового сервера.

## 2026-12-16 — Запрет перенаправлений запросов с учётными данными (P0.2)

- [x] Повторно прочитаны инструкции, P0, ROADMAP и журнал; подтверждены `feature/unity-migration`, чистое исходное дерево до работы и актуальные вызовы API в UI, профиле, построениях, ресурсах и drops.
- [x] Найден пробел: HTTPS URL API не запрещал HTTP redirect на registration/login, session validation/revocation и ряде запросов с bearer/dev token. В `LocalSession.PreventRedirects` добавлен общий fail-closed helper (`redirectLimit = 0`); он применяется до отправки ко всем найденным credential-bearing UnityWebRequest, включая session/ticket и сохранения профиля/мира. Ticket-запросы переведены на тот же helper вместо разрозненной настройки redirectLimit.
- [x] Editor-проверка безопасного URL теперь также создаёт API request и проверяет, что helper выставляет `redirectLimit == 0`. Добавлена отметка в ROADMAP.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 55/55 прошли; статическая проверка всех `Authorization` и `X-Dev-Token` вызовов подтвердила guard для каждого запроса; `git diff --check` и `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошли.
- [ ] Python suite не компилирует и не выполняет изменённый C#. Editor-проверка не запускалась: Unity Editor и `dotnet` отсутствуют. Реальные redirect response, TLS, API, NGO и устройства не проверялись.
- [ ] P0 остаётся открытым: `SandboxNetwork` по-прежнему запускает `StartHost`, server snapshots API не подключены из Unity, общие станции завязаны на host profile, безопасная legacy migration не реализована. В checkout только `SampleScene`; исходная `Island 39` и Mac saves недоступны. `.priority-task-done`, commit и push не создавались.

Точная следующая задача P0.1 на Mac: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/`, включить именно существующую сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать результат и состав root `SandboxNetwork` (включая PlayerInventory, камеру, игрока и UI). Это необходимо, чтобы отделить legacy станции от player profile и безопасно связать dedicated server snapshots. После получения scene layout продолжить server-owned bootstrap/`StartServer`, четыре начальных snapshot, backup/revision migration и ticket consume. До реализации и доступных проверок не снимать launchd gate и не создавать маркер готовности.

## 2026-12-16 — Повторная проверка блокеров P0 и план двухустройственной приёмки

- [x] Сверены фактические вызовы `SandboxNetwork.StartSession/OpenSession/Connect`, NGO approval и таймаута клиента; serializers `HouseBuilder`, `ResourcePersistence`, `DropPersistence`; путь legacy stations в `PlayerInventory.Save.cs`; Compose API и Mac launchd wrappers. Ветка — `feature/unity-migration`, дерево было чистым до этой правки.
- [x] Подтверждено, что текущий startup `RequestedMode == 1` ожидает `HostProfileReady` и запускает `StartHost`; все четыре snapshots инициализируются текущими локальными сериализаторами, Unity-вызовов CAS world endpoints нет. `PlayerInventory` совмещает личный профиль и world stations. Простая замена на `StartServer()` не выполняет загрузку общего мира и может инициализировать пустой профиль.
- [x] Повторно подтверждено: Build Settings checkout содержит `SampleScene`, исходной сцены `Island 39` и подтверждённых Mac saves здесь нет. На VPS не найдены Unity Editor и `dotnet`. Серверную миграцию и отключение камеры/UI без исходной сцены и безопасного разделения профиля не реализовывал; оригинальные saves не читались и не менялись.
- [x] В `tools/mac-island39-server/README.md` добавлена точная двухустройственная приёмка после реализации bootstrap: использовать сохранённую копию оригинальных файлов; проверить сцену; настроить отдельный каталог; запустить launchd; проверить одинаковый существующий мир на двух аккаунтах; закрыть клиентов; перезапустить сервер; сверить мир и раздельные инвентари по логам. Сценарий не выдаётся за проведённый тест. В `ROADMAP.md` отмечена подготовка инструкции.
- [x] Проверки: `python3 -m unittest discover -s tests -v` — 55/55 passed; `python3 -m py_compile persistence/game_admission.py persistence/world_snapshots.py persistence/https_proxy.py tests/test_game_admission_storage.py tests/test_server_world_snapshots.py` — успешно; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` — успешно; `git diff --check` — успешно.
- [ ] Python tests используют fake DB и не проверяют HTTP/API/PostgreSQL concurrency. Не выполнялись C# compilation, Unity Editor/preflight, Dedicated Server, API/TLS, launchd, UDP, Mac sleep/restart или два устройства. Фактических результатов этих проверок нет.
- [ ] P0 остаётся открытым. Dedicated `StartServer`, server-owned загрузка/CAS-save четырёх snapshots, безопасная миграция построек/resources/drops/stations, серверное ticket admission и Mac Dedicated build не готовы; `.priority-task-done` не создавался. Commit и push не выполнялись.

Точный следующий шаг пользователя на Mac: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами; **не менять** `~/Library/Application Support/DefaultCompany/IslandSurvival/`; проверить, что существует прежняя сцена `Island 39`, включить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать результат и состав объекта с `SandboxNetwork`, включая наличие `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камеры, player prefab и UI. На Mac отдельно подтвердить расположение валидных save и `.bak` без открытия на запись. После получения этого входа продолжить реализацию `StartServer` с отдельным server-owned профилем станций, четырёх снимков и резервируемой миграции; до этого не включать launchd gate и не создавать `.priority-task-done`.

## 2026-12-16 — ASGI проверка игрового допуска (P0)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, последние коммиты и исходное чистое дерево. Изучены реальные маршруты `POST /v2/game-ticket` и `POST /internal/v2/game-ticket/consume`, middleware HTTPS, SQL-адаптер и существующие fake-DB проверки.
- [x] Добавлен `tests/test_game_admission_api.py`: ASGI-проверка реальных FastAPI маршрутов на активную bearer-сессию, HTTPS-only выдачу, выдачу только server key, валидацию тела, однократное погашение и отказ повтора. Тест использует SQL-shaped DB и не требует PostgreSQL.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 55 passed, 1 skipped; новый ASGI тест пропущен, потому что FastAPI отсутствует в окружении. `python3 -m py_compile tests/test_game_admission_api.py` и `git diff --check` прошли. Зависимости не устанавливались.
- [ ] Не проверены реальные FastAPI маршруты в исполнении, PostgreSQL, TLS proxy, Unity C#, NGO, Dedicated Server, launchd, UDP, Mac и устройства. Unity Editor, `dotnet`, FastAPI и psycopg в этом окружении отсутствуют; scene/save источники Mac недоступны и не читались.
- [ ] P0 остаётся открытым. Ранее записанный риск подтверждён: текущий LAN lifecycle использует `StartHost()` и профиль `PlayerInventory`, а не отдельный `StartServer`; CAS world endpoints пока не вызываются из Unity. Маркер `.priority-task-done` не создавался; commit/push не выполнялись.

Точная следующая задача P0: запустить новый ASGI тест в окружении Persistence API с зависимостями из `persistence/requirements.txt`, затем продолжить реализацию server-owned runtime (четыре snapshot + билетный admission) на основании проверки исходной сцены на Mac. На Mac открыть исходный Unity `6000.3.29f1` проект, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/`, включить существующую `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать результат и состав root `SandboxNetwork` с `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камерой, player prefab и UI. До сборки/запуска сервера оставить launchd gate закрытым.

## 2026-12-16 — Перепроверка доступных P0 подзадач и проверок

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное ТЗ `PRIORITY_MAC_SERVER.md`; подтверждены ветка `feature/unity-migration`, HEAD `77e2c65` и чистое исходное дерево. Прослежены актуальные `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission, снимки, авторизация и карточка сервера.
- [x] По исходникам подтверждено: сетевой UI требует авторизацию и перепроверяет `/v2/session`, затем получает короткий ticket; `SandboxNetwork` погашает его только в настроенном opt-in host lifecycle. Отдельного Dedicated `StartServer` режима нет: `RequestedMode == 1` ожидает `HostProfileReady`, использует компоненты `PlayerInventory`/загрузчики на сцене и запускает `StartHost`. Unity-вызовов CAS snapshot API нет. Server card не показывает ложный online; текущая кнопка обновляет сессию, а реальная доступность требует health-протокола игрового процесса, который зависит от ещё не созданного dedicated bootstrap.
- [x] Повторно подтверждена необходимость входа с Mac: в Build Settings репозитория только `SampleScene`, нет исходной сцены `Island 39` и подтверждённых legacy saves/backup. Оригиналы на Mac не читались и не менялись. Подмена сцены, включение непроверенного `StartServer` или миграция без сериализованного снимка и фактической привязки станций небезопасны.
- [x] Проверки VPS: `python3 -m unittest discover -s tests -v` — 58 passed, 1 skipped; единственный skip — `test_game_admission_api`, потому что отсутствуют FastAPI/Pydantic/httpx и API requirements не устанавливались. `python3 -m py_compile` по API/CAS тестам и модулям прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошёл; `git diff --check` прошёл.
- [ ] Unity Editor, `dotnet`, `csc`, `mcs`, FastAPI, Pydantic, psycopg и httpx в окружении отсутствуют. Не запускались C# compilation, Editor preflight, PostgreSQL, ASGI API, TLS/UTP, Dedicated Server, launchd, Mac или два мобильных клиента. Статические и fake-DB проверки не считаются их заменой.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан. Из доступных независимых частей P0.2/P0.3 текущие кодовые механизмы уже есть; оставшиеся функциональные пробелы (Dedicated runtime, игровой health/status, миграция, фактическое server-side admission) зависят от недостающей сцены/серверного lifecycle. Commit и push не выполнялись.

Точное следующее действие пользователя на Mac: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/`, включить именно существующую `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены, результат preflight и состав объекта с `SandboxNetwork` (включая `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камеры, player prefab и UI). Отдельно подтвердить расположение валидных файлов и `.bak`, не открывая их на запись. После получения этого входа реализовать server-owned `StartServer`, загрузку/сохранение четырёх snapshot с ревизиями и резервированием, затем миграцию legacy станций/снимков и игровой health probe. Не включать launchd gate и не создавать маркер до завершения доступной реализации и реальных проверок.

## 2026-12-16 — Игровой heartbeat и настоящий статус карточки Island 39 (P0.2/P0.4)

- [x] Повторно сверены инструкции, P0, ROADMAP, журнал, текущая ветка `feature/unity-migration`, код главного меню и реальные маршруты Persistence API. Исходное дерево было чистым; не изменялись сцена, `.meta`, saves, CI/CD или настройки Git.
- [x] Persistence API получил таблицу статуса игрового процесса, приватный `PUT /internal/v2/game-server/island-39/heartbeat` с HTTPS и существующим game-server key, фиксированным миром и счётчиком 0–64, а также публичный `GET /v2/game-server/island-39/status`. `online` действует 20 секунд после heartbeat; офлайн/устаревший процесс не публикует число игроков. Ответ статуса запрещено кэшировать.
- [x] Карточка «Наш остров — Island 39» после проверки авторизованной сессии запрашивает игровой статус через API и показывает по-русски online с количеством игроков, offline или недоступность статуса. Кнопка обновления теперь обновляет и сессию, и статус.
- [x] Добавлены dependency-free проверки свежего и устаревшего heartbeat, изоляции `Island 39`, диапазона и отсутствия записи при недопустимых данных; добавлен ASGI маршрутный тест HTTPS, server key, валидации количества и публичного ответа. В README API описаны адреса и интервал heartbeat.
- [x] Проверки VPS: `python3 -m unittest discover -s tests -v` — 61 passed, 1 skipped; `python3 -m py_compile persistence/app.py persistence/game_server_status.py tests/test_game_server_status.py tests/test_game_admission_api.py` — успешно; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` — успешно; `git diff --check` — успешно.
- [ ] ASGI маршрутный тест пропущен вместе с модулем `test_game_admission_api`, так как FastAPI отсутствует; зависимости не устанавливались. PostgreSQL схему/запросы, Unity C#, Editor, NGO/UTP, Mac и устройства проверить не удалось. Новый heartbeat пока не вызывается Unity Dedicated Server: это требует `StartServer` bootstrap, который отсутствует. Поэтому карточка без heartbeat корректно показывает offline, и готовность реального игрового сервера не подтверждена.
- [ ] P0 остаётся открытым. Не создавались `.priority-task-done`, commit или push.

Точный шаг пользователя на Mac: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами; не менять и не открывать на запись `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; проверить наличие прежней сцены `Island 39`, включить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены, итог preflight и состав объекта с `SandboxNetwork` (PlayerInventory, HouseBuilder, ResourcePersistence, DropPersistence, камеры, player prefab и UI), а также подтвердить расположение валидных файлов сохранений. Следующая кодовая задача этого же P0 — на основании этой сцены реализовать отдельный server-owned `StartServer` lifecycle, подключить четыре ревизионных snapshots/миграцию и ticket admission, затем отправлять heartbeat из реального игрового процесса; до этого launchd gate не открывать.

## 2026-12-16 — Ограничение мобильного джойстика Safe Area (P0.3)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, текущее дерево и исходники мобильного ввода, меню, `SandboxNetwork`, сохранений, server snapshots и launchd wrappers.
- [x] Геометрия `MobileControls` показала, что круг джойстика при масштабе 1.4 мог выходить за Safe Area: его центр оставался на 15% ширины, а радиус становился больше бокового отступа. Центр отрисовки теперь ограничивается доступной Safe Area с учётом радиуса; ограничение действует для начального и текущего touch центра, логика вектора перемещения не меняется.
- [x] Существующая `CheckSafeAreaLayout` расширена размерами 320×568, 568×320 и широким экраном с inset; проверяются обе стороны раскладки и максимальный масштаб. Меню запуска этой проверки уже есть в `PickupTransactionChecks`.
- [x] Проверки VPS: `python3 -m unittest discover -s tests -v` — 61 passed, 1 skipped; один skip — ASGI модуль API из-за отсутствующих зависимостей Persistence API. `py_compile` API/SQL-модулей и доступных dependency-free тестов прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошёл; `git diff --check` прошёл.
- [ ] Unity Editor и C# компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют, поэтому изменённый C# не скомпилирован, Editor-геометрия не исполнялась, устройства не проверялись. Полная suite не покрывает Unity-код.
- [ ] P0 остаётся открытым: в checkout есть только `SampleScene`, нет исходной сцены `Island 39` и Mac saves; отдельного `StartServer`, Unity CAS snapshots, server-owned станций, heartbeat lifecycle и безопасной миграции ещё нет. Не создавать `.priority-task-done`; commit/push не выполнялись.

Точное следующее действие пользователя на Mac: в исходном проекте Unity `6000.3.29f1`, не меняя `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`, открыть существующую сцену `Island 39`, включить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены, полный текст preflight, состав root `SandboxNetwork` (включая `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камеры, player prefab и UI) и расположение подтверждённых снимков/резервных копий. До получения этого входа безопасный dedicated bootstrap и миграцию не включать; затем продолжить P0.1 с серверным lifecycle и четырьмя snapshot.

## 2026-12-16 — Повторная доступная проверка P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `6e1699b` и чистое исходное дерево. Повторно прослежены `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, серверные snapshots API, карточка сервера, четыре сериализатора мира, Safe Area и macOS wrappers.
- [x] Подтверждено по исходникам: отдельного `StartServer()` и server-owned начального/повторного snapshot lifecycle в Unity нет; режим `RequestedMode == 1` ожидает локальный `PlayerInventory.HostProfileReady` и использует `StartHost()`. Серверные CAS endpoints и heartbeat API не вызываются из Unity. В сетевом меню есть проверка сессии, билет, карточка `Island 39` с API heartbeat status; host-side ticket consume остаётся opt-in. Эти части не считать готовым dedicated server или доказанной серверной авторизацией.
- [x] Build Settings checkout содержит только `IslandSurvival/Assets/Scenes/SampleScene.unity`. Исходной `Island 39`, её компонентов и подтверждённых файлов/резервных копий Mac здесь нет. Оригинальные сцены, `.meta` и saves не читались и не менялись; запускать миграцию, подменять сцену или открывать launchd gate небезопасно.
- [x] Фактические проверки: `python3 -m unittest discover -s tests -v` — 61 passed, 1 skipped; пропущен ASGI модуль `test_game_admission_api`, потому что не установлены требования Persistence API. `py_compile` API/SQL модулей и доступных тестов прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошёл; `git diff --check` прошёл. Ветка осталась чистой до изменений отчётности.
- [ ] Не найдены `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs`; FastAPI/Pydantic/psycopg/httpx также недоступны. C# компиляция, Editor preflight/тесты, ASGI/PostgreSQL/TLS, NGO/UTP, Dedicated Server, launchd, Mac sleep/restart и два мобильных клиента не запускались. Python fake-DB/shell/static проверки не подтверждают runtime.
- [ ] Кодовой фикс не внесён: безопасная реализация связанного Dedicated lifecycle зависит от исходной сцены, состава root `SandboxNetwork` и форматов legacy snapshots/stations, которых нет в checkout. Независимая оставшаяся P0 проверка — запустить `tests/test_game_admission_api.py` в окружении Persistence API с уже утверждёнными `persistence/requirements.txt`; после получения scene preflight продолжить server-owned `StartServer`, четыре CAS snapshots, резервируемую идемпотентную миграцию, ticket consume и heartbeat из реального процесса. P0 открыт, `.priority-task-done` не создан; commit/push не выполнялись.

Точный запрос к пользователю на Mac: открыть оригинальный Unity `6000.3.29f1` проект, не изменять `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; проверить прежнюю `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь и полный результат проверки, состав объекта `SandboxNetwork` (включая камеры, player prefab и UI), а также расположение валидных файлов мира и резервных копий. До этого не создавать `.priority-task-done` и не открывать `ISLAND39_DEDICATED_SERVER_READY`.

## 2026-12-16 — Проверка приоритета P0 на HEAD 0b5556b

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ. Проверены ветка `feature/unity-migration`, HEAD `0b5556b` и чистое исходное дерево. По истории HEAD содержит только последнюю правку ROADMAP/журнала; игровые исходники совпадают с описанным ранее состоянием.
- [x] Повторно прослежены фактические сигнатуры и вызовы `SandboxNetwork.Start/StartSession/OpenSession/Connect`, NGO admission и initial sync, `PlayerInventory`/станции, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, persistence CAS/status API и мобильный flow `MainMenu`. Режим `RequestedMode == 1` ждёт загрузку host profile и запускает `StartHost()`; станции зависят от `PlayerInventory`. Unity Dedicated lifecycle, server-owned загрузка/запись четырёх CAS snapshots и heartbeat из Unity процесса отсутствуют. API/wrapper подготовлены, но сами по себе не создают работающий игровой сервер.
- [x] Независимые P0 части меню/авторизации/списка серверов, endpoint и offline status, Safe Area, CAS/ticket/status контрактов и Mac wrapper уже присутствуют; не обнаружен автономный исправимый дефект, который можно безопасно реализовать без Unity-компиляции и проверки целевой сцены/серилизации. Не подменял `StartHost` одним вызовом `StartServer`: это обошло бы профильные станции, а загрузку и сохранение shared snapshots не обеспечило бы.
- [x] Доступная проверка `python3 -m unittest discover -s tests -v`: 68 тестов обнаружено, 67 passed, 1 skipped. Пропущен `test_game_admission_api`, так как FastAPI, Pydantic, psycopg и httpx не установлены; зависимости не устанавливались. Успешно выполнены `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check`.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и зависимости ASGI API отсутствуют. В доступной копии в Build Settings только `SampleScene`; исходная сцена `Island 39`, локальные ассеты, компоненты реальной сцены и подтверждённые legacy saves/`.bak` на VPS недоступны. C# compilation, Editor scene preflight, API/PostgreSQL/TLS integration, NGO/UTP, Dedicated Player, launchd, mDNS/DHCP и два мобильных клиента не запускались. Исходные сцены, `.meta`, saves и резервные копии не читались и не менялись.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан; commit/push не выполнялись. Этот проход не менял игровой код: без фактической сцены и снимков нельзя реализовать и проверить связанный dedicated bootstrap/миграцию, а потенциальные частичные изменения рискуют пустым состоянием мира или потерей станций/предметов.

Следующий точный шаг пользователя на Mac: в исходном проекте Unity `6000.3.29f1` не изменять `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; открыть прежнюю сцену `Island 39`, проверить включение её исходного файла в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать полный Console audit и путь сцены, фактические компоненты root-объекта `SandboxNetwork` (включая `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, NetworkManager/player prefab, камеры и Canvas), а также наличие и расположение `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций. Не запускать миграцию и не менять originals. После получения продолжить только P0.1: отдельный `StartServer` без профиля игрока, четыре server-owned snapshot с резервированием/CAS, безопасная миграция, ticket admission и heartbeat; затем выполнить доступные Unity/Mac проверки.

## 2026-12-16 — Проверка конфигурации до установки launchd (P0.1/P0.4)

- [x] Изучены актуальные `run.sh`, `launch-agent.sh` и shell integration tests. До изменения `install` проверял gate и исполняемый файл, но не полный admission/TLS конфиг и отдельность data dir; `KeepAlive` мог повторять процесс, который сразу отказывает в запуске.
- [x] Добавлен безопасный `run.sh --validate`: он повторно использует проверки обычного запуска (ticket admission, HTTPS API, длина server key, читаемые сертификат/ключ, исполняемый файл, отдельный абсолютный каталог данных, порт) и завершает проверку до создания логов или запуска Unity. Неизвестные аргументы отклоняются.
- [x] `launch-agent.sh install` запускает этот preflight до генерации plist и вызова `launchctl`; README описывает порядок. Секреты остаются только в owner-managed `server.env` и не печатаются.
- [x] В `tests/test_mac_server_wrapper.py` добавлены успех полного preflight без запуска процесса, отказ неизвестному аргументу, отсутствие секрета в выводе и интеграционная проверка: плохой конфиг останавливает `launch-agent.sh install` до создания plist. Целевая suite: 5 passed. Полная `python3 -m unittest discover -s tests -v`: 63 passed, 1 skipped; пропущен `test_game_admission_api`, так как отсутствуют FastAPI/Pydantic/httpx и API requirements не устанавливались. `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Это проверка shell-кода на VPS, не `launchctl`/`plutil`/`caffeinate` или Mac runtime. Unity Editor, C# compiler, исходная `Island 39` сцена и legacy saves на VPS отсутствуют; отдельного `StartServer`, Unity CAS snapshot lifecycle, безопасной миграции станций/мира и heartbeat из реального процесса всё ещё нет. Сцена и saves не читались и не менялись.
- [ ] P0 остаётся открытым. `.priority-task-done` не создан, commit/push не выполнялись.

Следующий точный шаг пользователя на Mac: открыть исходный Unity `6000.3.29f1` проект, не изменяя `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; убедиться, что именно прежняя сцена `Island 39` включена в Build Settings, затем выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь/полный результат и состав объекта `SandboxNetwork` (камера, UI, player prefab и компоненты сериализаторов), а также подтвердить расположение валидных snapshots и резервных копий. Продолжение реализации после этого входа: отдельный `StartServer` без `PlayerInventory` хоста, server-owned загрузка/сохранение четырёх CAS snapshots и билетный admission, затем идемпотентная резервируемая миграция и heartbeat из Unity; до проверки не включать launchd gate.

## 2026-12-16 — Повторная проверка блокеров P0 на HEAD fce28be

- [x] Повторно прочитаны инструкции, ROADMAP, журнал и P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `fce28be` и исходно чистое дерево. Изучены реальные `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `PersistencePaths`, меню авторизации/серверов, Editor preflight и launchd wrappers.
- [x] Актуальный код подтверждает блокировку отдельного игрового сервера: сетевой режим `1` ждёт `PlayerInventory.HostProfileReady`, использует host-загрузчики с тем же профилем и вызывает `StartHost()`. Серверные CAS endpoints для четырёх общих состояний и heartbeat API существуют в Persistence API, но Unity к ним не обращается. Бездумная замена на `StartServer()` обойдёт профильные условия, не загрузит серверные снимки и не обеспечит станции/билетную проверку.
- [x] Кодовый preflight `Island Survival > Validate Mac Dedicated Server Scene` требует исходную `Island 39` в Build Settings и `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence` на одном объекте по текущим `GetComponent()`-вызовам. Checkout содержит только `SampleScene`; исходная сцена, её фактическая иерархия и Mac saves недоступны. Оригиналы, `.meta` и saves не читались и не менялись.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 64 passed, 1 skipped; пропуск `test_game_admission_api` вызван отсутствием FastAPI/Pydantic/psycopg/httpx. `py_compile` существующих API, SQL-модулей и тестов прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли. Проверено наличие инструментов: Unity/UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют.
- [ ] Не запускались C# compilation, Editor scene preflight, ASGI/PostgreSQL/TLS, NGO/UTP, Mac Dedicated Server/launchd или два мобильных клиента. Python тесты fake-DB и статический просмотр не подтверждают runtime.
- [ ] Без scene preflight и снимков/ревизий нельзя безопасно реализовать связанный dedicated lifecycle, четыре snapshot, миграцию legacy станций/мира и последующий игровой heartbeat. Независимые доступные P0 элементы на этом checkout уже имеют код/проверки: HTTPS регистрация/вход и session UI, ticket client/backend contract, heartbeat status contract, адаптивное меню/Safe Area и fail-closed macOS wrappers; их реальные runtime проверки остаются открыты. Кодовый фикс в этой итерации не вносился, кроме документации текущего результата. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: в оригинальном Unity-проекте `6000.3.29f1`, не открывая на запись и не меняя `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`, открыть существующую сцену `Island 39`, включить её единственной записью в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены, полный итог preflight и фактическую иерархию объекта `SandboxNetwork` (включая `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камеру, player prefab и UI), а также путь/имена проверенных файлов и `.bak`, не копируя их поверх серверных данных. После получения результата продолжить только P0.1: отделить server-owned bootstrap от profile/host path, интегрировать ticket consume и четыре CAS snapshots с резервируемой идемпотентной миграцией, добавить heartbeat и повторно пройти scene/build проверки. Пока этого нет, не открывать `ISLAND39_DEDICATED_SERVER_READY`, не запускать миграцию и не создавать `.priority-task-done`.

## 2026-12-16 — Endpoint игрового сервера в авторизованном списке (P0.2)

- [x] Изучены актуальные `MainMenu`, `SandboxNetwork`, Persistence API status/heartbeat и endpoint `GET /v2/game-server/island-39/status`. Ранее игровой endpoint брался клиентом из локального `PlayerPrefs`; API сообщал только heartbeat, из-за чего смена DHCP требовала ручного локального адреса.
- [x] API теперь возвращает `host`/`port` рядом с online/offline статусом. Настройки `ISLAND39_GAME_HOST` и `ISLAND39_GAME_PORT` переданы через Compose, проверяются перед выдачей (валидный DNS hostname и порт `1..65535`); defaults — `island39.local:7777`. README требует использовать стабильное Bonjour/mDNS имя Mac и сертификат с соответствующим именем.
- [x] Unity server-list запоминает только проверенный endpoint для `Island 39`, проверяет свежий online ещё раз перед запросом билета, отказывает при offline/ошибочном endpoint и передаёт полученный UDP-порт `SandboxNetwork`. Удалено использование `PlayerPrefs[server.game.address]`; игрок не вводит gameplay IP. LAN-песочница сохраняет прежний ввод IPv4 и порт по умолчанию 7777.
- [x] Добавлены dependency-free тесты формата endpoint, порта, scope, переменных окружения и offline/online payload; добавлен ASGI test для отказа невалидной конфигурации. Фактически выполнено: `python3 -m unittest tests.test_game_server_status -v` — 5 passed; `python3 -m unittest discover -s tests -v` — 66 passed, 1 skipped. `py_compile` API/изменённых тестов, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] ASGI маршрутный тест не исполнился: `tests.test_game_admission_api` пропущен при импорте из-за отсутствующих FastAPI/Pydantic/psycopg/httpx. Unity Editor, `dotnet`, `csc`, `mcs`, Mac и мобильные устройства недоступны; Unity/C# код не скомпилирован, mDNS/DHCP, TLS identity, UDP-подключение, API/PostgreSQL и runtime не проверялись. Тест Python helper не подтверждает Unity-поведение.
- [ ] P0 остаётся открытым: нет отдельного `StartServer`, Unity server-owned CAS snapshots и heartbeat lifecycle; не выполнена безопасная миграция legacy мира/stations. Исходная `Island 39` сцена и Mac saves отсутствуют в checkout. `.priority-task-done`, commit и push не создавались.

Следующий точный шаг пользователя на Mac: открыть исходный Unity `6000.3.29f1` проект, не меняя `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; убедиться, что прежняя сцена `Island 39` включена в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать путь/результат, состав объекта `SandboxNetwork` и расположение проверенных снимков/резервных копий. До этого продолжать только независимые части P0 и не включать миграцию или launchd gate.

## 2026-12-16 — Перепроверка доступных P0 подзадач и интеграционных блокеров

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, HEAD `8bc380d` и исходно чистое дерево. Прослежены фактические вызовы меню авторизации/списка серверов, `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и четырёх initial snapshots, а также сериализаторы построек, ресурсов, drops и станций.
- [x] Подтверждён доступный сетевой UI flow: список закрыт без активной сессии, перед показом/подключением выполняется `GET /v2/session`, перед билетом повторно читается свежий heartbeat и endpoint `Island 39`; API/игровые порты разделены (HTTP(S) API конфигурацией, UDP из игрового status). Это исходный кодовой контракт, не runtime-проверка.
- [x] Повторно подтверждено, что подключить dedicated lifecycle к текущему host-коду как отдельную замену `StartHost()` небезопасно: режим 1 ожидает `PlayerInventory.HostProfileReady`; `HostLoadFailure` включает профиль/станции; `PlayerInventory.Save` обслуживает профильные и host pickup операции; станции применяются/сохраняются через него; сценовые сериализаторы требуют готовую конкретную сцену. Unity checkout имеет только `SampleScene`, нет исходной `Island 39`, её компонентов и Mac snapshots. Не менялись сцены, `.meta`, saves, данные и существующий host/LAN runtime.
- [x] Фактическая проверка `python3 -m unittest discover -s tests -v`: 66 passed, 1 skipped. Пропущен `test_game_admission_api`, потому что не установлены FastAPI/Pydantic/psycopg/httpx. Предыдущие shell/API статические проверки остаются описанными в более ранних записях; в этой итерации C# и Unity не запускались.
- [ ] Unity/UnityEditor и C# компиляторы (`dotnet`, `csc`, `mcs`) отсутствуют. Не запускались ASGI/PostgreSQL/TLS, NGO/UTP, dedicated player, launchd, mDNS/DHCP и два устройства. Тесты Python не подтверждают runtime игры.
- [ ] Кодовый P0 фикс в этой итерации не внесён: оставшиеся доступные по тексту требования уже имеют клиент/API scaffolding, но dedicated интеграция блокируется отсутствующей сценой и неподтверждённой связью legacy-профиля станций с серверным состоянием. Это не закрытие P0 и не признание всех пунктов реализованными. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: открыть оригинальный проект Unity `6000.3.29f1`, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`, открыть существующую сцену `Island 39`, проверить её запись в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь/полный результат preflight, фактическую иерархию объекта `SandboxNetwork` с камерами, UI и player prefab, а также список имён и расположение проверенных снимков/резервных копий. После этого продолжать только P0.1: отделить серверный bootstrap от профиля игрока и реализовать server-owned snapshots, резервируемую идемпотентную миграцию и heartbeat из реального процесса.
## 2026-12-16 — Восстановление после ошибки запуска LAN (P0.3)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, текущее состояние Git и фактические lifecycle `SandboxNetwork`, меню ошибки и Safe Area helpers. Рабочее дерево было чистым до изменений.
- [x] В `SandboxNetwork.OnGUI` при отказе загрузки профиля/мира LAN добавлены действия «Повторить» (перезагрузка текущей игровой сцены) и «В меню» (сброс сетевого режима и переход в меню). Действия не вызывают сохранение и не меняют данные профиля.
- [x] Добавлен Editor-предпросмотр геометрии обеих кнопок для компактного портретного экрана, портретного экрана с inset, альбомного экрана и широкого экрана; проверяются отсутствие перекрытия и попадание в Safe Area. Проверку включили в меню `Island Survival > Проверить подбор в LAN`.
- [x] Фактические доступные проверки: `python3 -m unittest discover -s tests -v` — 66 passed, 1 skipped; `py_compile` API/CAS/status модулей и соответствующих тестов прошёл; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` прошёл; `git diff --check` прошёл.
- [ ] ASGI API тест пропущен, так как требования Persistence API (FastAPI/Pydantic/psycopg/httpx) не установлены; не устанавливались. Unity/UnityEditor и `dotnet`, `csc`, `mcs` отсутствуют, поэтому C# компиляция и новый Editor layout check фактически не исполнялись. Mac Dedicated player, launchd, TLS/PostgreSQL, NGO/UTP и мобильные устройства не проверялись.
- [ ] P0 остаётся открытым. Режим `RequestedMode == 1` по-прежнему ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`; Unity не подключён к четырём server-owned CAS snapshots и heartbeat; legacy migration stations/world не реализована. В checkout нет исходной сцены `Island 39` и Mac saves. Не создавались `.priority-task-done`, commit или push.

Точное следующее действие пользователя на Mac: открыть исходный проект Unity `6000.3.29f1`, не менять `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`, включить существующую сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены, полный результат preflight, иерархию объекта `SandboxNetwork` с компонентами, камерами, UI и player prefab, а также расположение/имена проверенных snapshots и резервных копий. После этих данных продолжить только P0.1: отдельный lifecycle `StartServer` без профиля игрока, четыре server-owned snapshot с ревизиями/резервированием, безопасная миграция и heartbeat из реального процесса. До реализации и доступных проверок оставить launchd gate закрытым.

## 2026-12-16 — Повторная проверка текущего приоритета P0 на HEAD 6b3abd3

- [x] Прочитаны `AGENTS.md`, актуальные `ROADMAP.md` и `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, HEAD `6b3abd3` и чистое исходное дерево. Повторно прослежены фактические режимы `SandboxNetwork`, admission, initial sync, host-profile/station persistence, shared-world CAS API, heartbeat, Editor scene preflight и launchd wrappers.
- [x] Подтверждено по исходникам, что dedicated runtime ещё не реализован: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и вызывает `StartHost()`; Unity не вызывает server-owned snapshot endpoints и не отправляет gameplay heartbeat; станции остаются в профиле `PlayerInventory`. API snapshot/ticket/heartbeat контракты и wrapper scaffolding сами по себе не обеспечивают работу Unity-сервера.
- [x] Фактическая проверка `python3 -m unittest discover -s tests -v`: 66 passed, 1 skipped. Пропущен `test_game_admission_api`: FastAPI, Pydantic, psycopg и httpx не установлены; зависимости не устанавливались. `python3 -m py_compile` API/CAS/status модулей и соответствующих тестов прошёл. `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] В этом окружении отсутствуют Unity/UnityEditor, `dotnet`, `csc`, `mcs`; Build Settings checkout не содержит исходную сцену `Island 39`, и Mac saves недоступны. Не выполнялись C# compilation, Editor scene validation, ASGI/PostgreSQL/TLS, NGO/UTP, dedicated player, launchd, mDNS/DHCP или два устройства. Исходные сцены, `.meta`, saves и `.bak` не читались и не менялись.
- [ ] Без сцены и подтверждённого legacy snapshot нельзя безопасно отделить серверное хранение станций от player profile и сделать backup/CAS migration так, чтобы исключить пустую инициализацию или дублирование предметов. Поэтому в этой итерации не менялся игровой/API-код и не снимался fail-closed запускной gate. Это блокировка входными данными Mac, а не утверждение о завершении доступной реализации. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: открыть оригинальный Unity `6000.3.29f1` проект с локальными ассетами; **не менять** `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; убедиться, что прежняя сцена `Island 39` включена в Build Settings, затем выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать путь сцены и полный результат, фактический состав объекта `SandboxNetwork` (включая `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, камеры, player prefab и UI), а также расположение/имена проверенных snapshots и резервных копий. После получения этого входа продолжить только P0.1: отделить server bootstrap от профиля, подключить четыре CAS snapshots, ticket consume и heartbeat, затем реализовать резервируемую идемпотентную миграцию. Пока эти исправления не реализованы и проверены, не создавать `.priority-task-done` и не включать `ISLAND39_DEDICATED_SERVER_READY=1`.

## 2026-12-16 — Read-only audit сцены для подготовки P0.1

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и `PRIORITY_MAC_SERVER.md`; проверена ветка `feature/unity-migration`, HEAD `87c50e0`, исходное рабочее дерево было чистым.
- [x] В `DedicatedServerBuildPreflight` добавлен read-only отчёт: исходный путь сцены, путь `SandboxNetwork`, все компоненты на его объекте, иерархические пути камер и Canvas (с отметкой вложенности относительно `SandboxNetwork`), `NetworkManager` и его player prefab. Существующий обязательный компонентный gate сохранён. Открытая для preflight сцена закрывается без сохранения; код отчёта не читает и не записывает save-файлы.
- [x] Выполнены реальные проверки: `python3 -m unittest discover -s tests -v` — 66 passed, 1 skipped; `python3 -m py_compile persistence/*.py tests/*.py`; `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh`; `git diff --check` — успешно. Пропущен только `test_game_admission_api`, поскольку FastAPI/Pydantic/psycopg/httpx не установлены; не устанавливались.
- [ ] Не запускались C# compilation, Editor preflight, Unity Player, API/PostgreSQL/TLS, NGO/UTP, Mac launchd и мобильные клиенты: Unity/UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Python suite и статический просмотр не подтверждают C# или игровой runtime.
- [ ] P0 остаётся открытым. Режим `RequestedMode == 1` по-прежнему ждёт профиль и вызывает `StartHost()`; Unity не использует четыре server-owned CAS snapshots и не отправляет heartbeat. Dedicated bootstrap, миграция построек/ресурсов/drops/stations и сцена `Island 39` не проверены. Изменён только Editor preflight; запускной gate не менялся. `.priority-task-done`, commit и push не создавались.

Следующий точный шаг пользователя на Mac: в оригинальном Unity `6000.3.29f1` выполнить `Island Survival > Validate Mac Dedicated Server Scene`, скопировать из Console полный read-only audit и результат проверки Build Settings. Отдельно сообщить только пути/имена исходных snapshots и `.bak`, их наличие и подтверждённую ревизию/резервную копию; **не копировать поверх, не редактировать и не запускать миграцию на оригиналах**. Это разблокирует проектирование следующей связанной части P0.1: server bootstrap без профиля игрока и привязка всех четырёх CAS snapshots к реальной сцене.

## 2026-12-16 — Исправление stop/start LaunchAgent в P0.1

- [x] По актуальному checkout `feature/unity-migration` изучены инструкции, ROADMAP, журнал, полное P0 ТЗ, `SandboxNetwork`, меню авторизации, launchd wrappers и связанные проверки. Исходное дерево было чистым на HEAD `3afe925`.
- [x] Исправлена независимая ошибка deployment wrapper: `stop` выгружает LaunchAgent, но прежний `start` всегда делал `kickstart`, который не загружает выгруженную задачу. `start` теперь проверяет конфигурацию, выполняет `bootstrap` для выгруженного plist и `kickstart` для уже загруженного; `stop` безопасно повторяется. README Mac обновлён.
- [x] Добавлены тесты с изолированным fake `launchctl`: обычный цикл start → stop → start загружает задачу повторно через `bootstrap`; start уже загруженной задачи использует `kickstart`. `python3 -m unittest tests.test_mac_server_wrapper -v` — 7 passed. Полная suite `python3 -m unittest discover -s tests -v` — 67 passed, 1 skipped (`test_game_admission_api`: отсутствуют FastAPI/Pydantic/psycopg/httpx). `py_compile` API и тестовых модулей, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Это не подтверждает `launchctl` или Dedicated Player на Mac: тесты запускают shell-скрипт с подменённым `launchctl`; Unity/C# и Mac недоступны на VPS. Не запускались сцена preflight, Dedicated Server, API/PostgreSQL/TLS, NGO/UTP или мобильные устройства.
- [ ] P0 остаётся открытым: `SandboxNetwork` всё ещё использует `StartHost()` и профиль хоста для режима 1; Unity не подключён к четырём server-owned CAS snapshots и не отправляет heartbeat; безопасная миграция построек/ресурсов/drops/stations не реализована. Нельзя создавать `.priority-task-done`.

Следующий точный шаг пользователя на Mac: в оригинальном Unity `6000.3.29f1` запустить `Island Survival > Validate Mac Dedicated Server Scene`, передать полный audit, путь и Build Settings сцены `Island 39`, состав `SandboxNetwork`/`NetworkManager`/камер/Canvas/player prefab, а также имена/пути существующих снимков и `.bak`, не изменяя их. Затем продолжить P0.1 на подтверждённой сцене/формате сохранений; запуск wrapper и сборку выполнять только после реализации и проверки Dedicated bootstrap.

## 2026-12-16 — Повторная проверка P0 и доступных окружению частей

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `84007c6` и исходно чистое дерево. Изучены текущие lifecycle `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и четырёх initial snapshots, загрузчики/сохранение `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, меню входа/списка серверов, мобильные Safe Area helpers, Editor scene preflight и Mac wrappers.
- [x] Подтверждено: режим `RequestedMode == 1` по-прежнему ждёт host profile и запускает `StartHost()`; у Unity нет server-owned CAS snapshot lifecycle/станций и heartbeat. В checkout Build Settings содержит только `SampleScene`, нет исходной сцены `Island 39` и Mac saves. Подмена lifecycle на `StartServer()` сейчас не обеспечит загрузку/сохранение четырёх состояний и может обойти профильную защиту станций. Исходные сцены, `.meta`, saves и `.bak` не читались и не менялись.
- [x] Перепроверены доступные независимые P0.2/P0.3 части: вход/регистрация, проверка и очистка сессии, билет, повторная онлайн-проверка перед подключением, endpoint из API, русские статусы и таймаут initial sync, Safe Area/масштабирование и отдельная LAN-песочница. Дополнительного безопасного локального исправления по просмотренному коду не выявлено; новых игровых изменений не внесено.
- [x] Фактические проверки: `python3 -m unittest discover -s tests -v` — 67 passed, 1 skipped из 68; пропущен `test_game_admission_api`, так как зависимости Persistence API не установлены. `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не запускались ASGI API integration, PostgreSQL/TLS, Editor scene preflight, C# compilation, NGO/UTP, dedicated player, launchd, mDNS/DHCP или мобильные устройства. Python и shell-проверки не подтверждают игровой runtime.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Следующий кодовой шаг — только после предоставления фактического Mac scene audit и расположения/валидности файлов legacy-снимков/станций, чтобы спроектировать dedicated bootstrap и безопасную миграцию по реальной сцене и данным.

Точное действие пользователя на Mac: в исходном проекте Unity `6000.3.29f1` открыть существующую сцену `Island 39`, проверить включение её исходного файла в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`. Передать полный Console audit и путь сцены; подтвердить состав объекта `SandboxNetwork` (все компоненты, камеры/Canvas, player prefab), а также расположение, наличие и `.bak` у `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и legacy-профиля со станциями. Не запускать миграцию и не менять originals/backups.

# 2026-12-16 — Согласование legacy-аудита с версиями buildings (P0.1)

- [x] Повторно сверены `AGENTS.md`, актуальный P0, `ROADMAP.md`, журнал, ветка `feature/unity-migration` и фактические загрузчики: `HouseBuilder.RestoreBuildings` принимает версии 1 и 2; CAS snapshot API также допускает обе.
- [x] Исправлен `tools/mac-island39-server/audit-legacy-saves.py`: read-only аудит теперь принимает версии buildings 1/2 и продолжает отклонять неподдерживаемые версии. Добавлены два регрессионных теста на обе допустимые версии и отказ версии 3. Проверка не читала Mac saves; тесты использовали только временные файлы.
- [x] Проверки: `python3 -m unittest tests.test_legacy_save_audit -v` — 7 passed; `python3 -m unittest discover -s tests -v` — 88 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile tools/mac-island39-server/audit-legacy-saves.py tests/test_legacy_save_audit.py` и `git diff --check` прошли.
- [ ] Не запускались Unity/Editor/C# compilation, Editor scene preflight, API/PostgreSQL/TLS integration, Dedicated Player, launchd, миграция и мобильные устройства. Тесты Python/fake data не подтверждают Unity/runtime и не проверяют исходные Mac snapshots.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. `RequestedMode == 1` по-прежнему зависит от host profile и запускает `StartHost`; Unity не загружает/сохраняет четыре server-owned snapshots и не отправляет heartbeat. Исходная `Island 39`, Mac saves/profile stations и CA Resource недоступны на VPS.

Точное следующее действие пользователя на Mac: из исходного Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report с путём, иерархией `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и компонентами. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/валидность/revision/count для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy station profile, плюс подтвердить проверенный отдельный backup и public CA resource. Оригиналы и backups не изменять. После получения продолжить только P0.1: dedicated server-owned bootstrap, четыре snapshot, авторизованный admission, миграцию и heartbeat.

## 2026-12-16 — Повторная проверка актуальных доступных частей P0 на HEAD defb1bb

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `defb1bb` и исходно чистое дерево. Прослежены `SandboxNetwork` bootstrap/initial sync/admission, `PlayerInventory` profile/stations, world serializers, API ticket/status/CAS contracts, меню авторизации/сервера и macOS wrappers.
- [x] Подтверждено, что `RequestedMode == 1` всё ещё ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Unity не читает/пишет четыре server-owned CAS snapshots и не отправляет heartbeat; станционная persistence связана с host profile. API contracts и shell wrappers не обеспечивают dedicated gameplay runtime. Замена одного вызова на `StartServer()` пропустит загрузку/проверку shared state, player admission и station lifecycle.
- [x] Сверены зависимости и текущее покрытие независимых частей P0.2/P0.3: API выдаёт hostname/UDP port вместе с online heartbeat; клиент перепроверяет session и server status перед одноразовым билетом; авторизованный UI не просит gameplay IP; endpoint/CAS/ticket/security/wrapper имеют существующие dependency-free проверки. Новая автономная правка без изменения неподтверждённой scene/data интеграции не выявлена.
- [x] Фактические проверки этого checkout: `python3 -m unittest discover -s tests -v` — 67 passed, 1 skipped (ASGI-модуль `test_game_admission_api` пропущен, потому что FastAPI/Pydantic/psycopg/httpx не установлены); `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` завершились успешно.
- [ ] В окружении отсутствуют Unity/UnityEditor, `dotnet`, `csc`, `mcs` и зависимости Persistence API. Не выполнены C# compile, Editor preflight, API/PostgreSQL/TLS integration, NGO/UTP, Dedicated Server, launchd, mDNS/DHCP и мобильные проверки. Сцена `Island 39`, `.meta`, Mac saves и `.bak` в этом checkout недоступны; оригиналы не читались и не менялись. Статические и Python fake-DB/shell проверки не подтверждают runtime.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан; commit/push не выполнялись. Следующий шаг на Mac: в исходном Unity `6000.3.29f1` проекте оставить legacy saves и `.bak` неизменёнными, включить существующую сцену `Island 39` в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать путь сцены, полный read-only audit компонентов/камер/Canvas/NetworkManager/player prefab на объекте `SandboxNetwork`, а также расположение/имена файлов `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, legacy-профиля станций и их `.bak`. После этих входных данных продолжить только P0.1: dedicated `StartServer`, server-owned four-snapshot lifecycle, ticket consume, резервируемая идемпотентная миграция и heartbeat из реального процесса.
## 2026-12-16 — Защита legacy-каталога в P0.1 Mac wrapper

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены чистое исходное дерево и ветка `feature/unity-migration` на HEAD `98adcd8`. По исходникам подтверждено, что текущий игровой режим `RequestedMode == 1` по-прежнему ждёт host profile и вызывает `StartHost()`; Unity runtime не загружает/сохраняет четыре server-owned CAS snapshots и не шлёт heartbeat.
- [x] Исправлен независимый P0.1 safety gate в `tools/mac-island39-server/run.sh`: canonical path preflight теперь отклоняет равный legacy data path, его потомка и родителя, предотвращая пересечение каталогов серверных данных и профиля. Добавлены wrapper-тесты для всех трёх отказов и разрешённого sibling data path. README уточняет правило.
- [x] Проверки: `python3 -m unittest tests.test_mac_server_wrapper -v` — 9 passed; `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` завершились успешно.
- [ ] Проверки wrapper выполнялись на Linux с временными тестовыми путями и не запускали launchd/Mac Unity. Symlink resolution реализован через `Path.resolve()`, но отдельный тест на symlink не добавлен. Не выполнялись C# compile, Unity Editor/scene preflight, Dedicated Player, API/PostgreSQL/TLS, NGO/UTP или мобильная приёмка. `Island 39` scene, Mac saves и `.bak` из VPS недоступны; оригиналы не читались и не менялись.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Следующая точная задача пользователя на Mac: в оригинальном Unity `6000.3.29f1` проекте проверить Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный audit и пути legacy snapshots/станций/`.bak`, не изменяя originals. После этого продолжить P0.1: разработать и интегрировать отдельный server-owned `StartServer` lifecycle, четыре CAS snapshot load/save, station migration, ticket admission и heartbeat по подтверждённой сцене/форматам; launchd gate не включать до Unity проверки.

## 2026-12-16 — Перепроверка текущего P0 на HEAD 3b0ca32

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное описание P0 из задания; проверены ветка `feature/unity-migration`, HEAD `3b0ca32` и чистое исходное рабочее дерево. Изучены текущие `SandboxNetwork` bootstrap, NGO initial sync/admission, `PlayerInventory`/станции, сериализаторы мира, меню auth/server list, API snapshot/status/ticket контракты и Mac wrappers.
- [x] Подтверждено по исходникам: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`; Unity не использует server-owned CAS snapshots и не отправляет heartbeat. Build Settings этой копии содержит только `SampleScene`; оригинальная сцена `Island 39`, локальные Mac assets и legacy saves недоступны. Подмена одного метода на `StartServer()` пропустит server-owned загрузку мира, станций, admission и сохранение, поэтому такое изменение небезопасно.
- [x] Повторно проверены независимые доступные P0.2/P0.3 функции: регистрация/вход и session validation, повторная авторизация перед билетом, проверка heartbeat/endpoint перед подключением, русские offline/error статусы, таймаут initial sync, Safe Area/адаптивный Canvas и отдельный LAN flow. Дополнительной самостоятельной ошибки, безопасно исправимой без сцены/TLS-конфигурации и совместимого server snapshot lifecycle, в просмотренных путях не выявлено. Игровые исходники, сцены, `.meta` и saves не менялись.
- [x] Фактические проверки: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped; пропущен `test_game_admission_api`, так как зависимости Persistence API не установлены. `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` завершились успешно.
- [ ] Unity/UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не запускались ASGI/PostgreSQL/TLS integration, Editor scene preflight, C# compilation, NGO/UTP, Dedicated Player, launchd, mDNS/DHCP или мобильные устройства. Тесты Python/fake DB и shell не подтверждают игровой runtime.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя на Mac: в исходном проекте Unity `6000.3.29f1` проверить, что существующая `Island 39` включена в Build Settings, затем выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit и путь сцены, состав/иерархию `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `NetworkManager`, player prefab, камер и Canvas. Также сообщить пути и наличие `.bak` для legacy-файлов `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и профильных станций. Не редактировать, не перемещать и не перезаписывать originals/backups. После этих входных данных продолжить только P0.1: отдельный `StartServer`, server-owned four-snapshot lifecycle, резервируемая идемпотентная миграция, ticket admission и heartbeat.


## 2026-12-16 — Перепроверка доступных P0 и интеграционных блокеров на HEAD 145b9fe

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, HEAD `145b9fe` и исходно чистое дерево. Прослежены `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission/ticket consume, `PlayerInventory` profile/stations, world serializers, API auth/status/heartbeat/CAS, `MainMenu` и macOS wrappers.
- [x] Подтверждено по исходникам, что режим `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady` и затем вызывает `StartHost()`. Unity не загружает/сохраняет четыре server-owned CAS snapshots и не отправляет heartbeat. API ticket consume и approval сейчас подключены только к существующему host lifecycle. В checkout `IslandSurvival/Assets/Scenes` присутствует только `SampleScene`; оригинальная сцена `Island 39`, её Mac-иерархия и legacy saves недоступны.
- [x] Независимые доступные P0.2/P0.3 пути повторно проверены: регистрация/вход, HTTPS-only URL validation, проверка и отзыв сессии, повторная авторизация перед билетом, игровая status/endpoint карточка, offline/error state, адаптация Canvas к Safe Area/ориентации и сохранение отдельного LAN-пути уже имеют реализации. Подключать Dedicated runtime или миграцию без фактической сцены/снимков небезопасно; дополнительной исправимой локальной проблемы в просмотренных путях не выявлено. Игровые исходники, сцены, `.meta` и saves в этой итерации не менялись.
- [x] Выполнены доступные проверки: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped; пропущен `test_game_admission_api`, так как отсутствуют FastAPI/Pydantic/psycopg/httpx. `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Unity/UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не запускались C# compilation, Editor scene preflight, API/PostgreSQL/TLS integration, NGO/UTP, Dedicated Server, launchd, mDNS/DHCP или мобильные устройства. Тесты Python/shell не подтверждают игровой runtime. Mac TLS proxy/certificate и текущий API deployment не подтверждены.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Следующее точное действие пользователя на Mac: в оригинальном Unity `6000.3.29f1` выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный read-only audit, путь исходной сцены и Build Settings; подтвердить компоненты/иерархию `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `NetworkManager`, player prefab, камер/Canvas/UI. Отдельно сообщить пути/имена и наличие `.bak` для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и legacy-профиля станций; не редактировать, не перезаписывать, не перемещать originals и backups. После получения продолжить только P0.1: отделить server bootstrap от профиля и загрузить/сохранить четыре серверных snapshots без создания нового пустого мира; затем реализовать миграцию, heartbeat и Dedicated admission с проверками.
## 2026-12-16 — Подготовка TLS-сертификатов игрового транспорта (P0.1/P0.2)

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `14d2698` и исходно чистое дерево. Изучены `SandboxNetwork` host/client lifecycle, `NetworkTransportSecurity`, UTP 2.6.0/NGO 2.14.0 зависимостях проекта, `MainMenu`, dedicated preflight и Mac wrappers. Подтверждено, что клиентский TLS fail-closed требует отсутствующий `Assets/Resources/Island39ServerCA.txt`; Dedicated lifecycle и Mac scene/saves всё ещё отсутствуют.
- [x] Добавлен `tools/mac-island39-server/create-transport-certificates.sh`: в указанном пользовательском каталоге он создаёт приватный root CA и server key с правами `0600`, публичные сертификаты с `0644`, подписывает серверный сертификат именем `island39.local` (CN+SAN), проверяет цепочку и hostname и прекращает работу при любом конфликте выходных файлов. Запрос и временный конфиг очищаются; секреты не печатаются. `tools/mac-island39-server/README.md` описывает запуск на Mac, отдельные пути сертификата/ключа, перенос только публичного CA в Unity Resources, отказ от перезаписи существующего ресурса и хранение приватного CA key вне рабочей директории сервера после выпуска.
- [x] Добавлен `tests/test_transport_certificates.py`: OpenSSL создаёт сертификаты только во временной директории; проверяются chain/hostname, Unix-права, отсутствие оставленного CSR и отказ повторного запуска при существующих файлах/даже висячей symlink без изменения существующего сертификата.
- [x] Проверки VPS: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped из-за отсутствующих требований `test_game_admission_api`; новая проверка сертификатов прошла на OpenSSL 3.0.2. `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh tools/mac-island39-server/create-transport-certificates.sh` и `git diff --check` прошли. Проверена официальная схема UTP server authentication: серверный сертификат подписан CA, а клиент доверяет этому CA и проверяет серверное имя.
- [ ] Это Linux/OpenSSL и unit-контракт, не Mac/LibreSSL, Unity Transport TLS handshake или mobile build. Не выполнялись C# compilation, Editor scene preflight, ASGI/PostgreSQL integration, Dedicated Player, launchd, Unity TLS/NGO runtime, Mac и устройства. Исходная сцена `Island 39`, локальные ассеты, saves и `.bak` из checkout недоступны; не создавались и не менялись. CA/ключи для настоящего Mac не создавались.
- [ ] P0 остаётся открытым: `RequestedMode == 1` по-прежнему ждёт профиль и вызывает `StartHost()`; Unity не загружает/сохраняет четыре server-owned CAS snapshots и не отправляет heartbeat. `.priority-task-done`, commit и push не создавались.

Точный следующий шаг на Mac: из исходного Unity `6000.3.29f1` проекта выполнить read-only `Island Survival > Validate Mac Dedicated Server Scene`, передать полный audit/ошибку, путь существующей сцены `Island 39`, Build Settings и иерархию `SandboxNetwork`/`PlayerInventory`/`HouseBuilder`/`ResourcePersistence`/`DropPersistence`/`NetworkManager`/player prefab/Camera/Canvas. Не менять существующие сохранения `~/Library/Application Support/DefaultCompany/IslandSurvival/` и `.bak`; сообщить расположение и ревизии трёх JSON snapshots и legacy-профиля станций. После подтверждения CA/серверный сертификат выпускать отдельной командой из инструкции; в Unity Resources копировать только CA и только если файла назначения ещё нет. Затем продолжить P0.1 на подтверждённой сцене/форматах данных: отдельный `StartServer`, загрузка/сохранение snapshots и резервируемая миграция, ticket admission и heartbeat. Не устанавливать `ISLAND39_DEDICATED_SERVER_READY=1` и не создавать маркер.
## 2026-12-16 — Перепроверка блокеров интеграции P0 на HEAD d47794a

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `d47794a` и исходно чистое дерево. Прослежены текущие `SandboxNetwork` start/admission/client retry/initial sync, `MainMenu` auth/status/ticket flow, `LocalSession`, TLS middleware и Compose настройки.
- [x] Подтверждено, что игровой процесс всё ещё не имеет Dedicated bootstrap: `StartSession(1)` ждёт профильные загрузчики, а `OpenSession(true)` вызывает `StartHost()`. Серверные CAS snapshot/heartbeat API не вызываются из Unity. Данные профиля станций остаются legacy state.
- [x] Подтверждено, что Unity клиент требует HTTPS для авторизации и билетных запросов, а Persistence API отклоняет открытый HTTP для `/v2/` и `/internal/v2/`; `persistence/compose.yaml` не задаёт TLS. Не ослаблялась проверка HTTPS и не предлагалась отправка паролей/токенов открытым текстом. UTP CA ресурс `Island39ServerCA.txt` отсутствует.
- [x] В checkout доступны только `SampleScene.unity` и её `.meta`; исходная сцена `Island 39`, локальные ассеты, Mac saves и legacy-профиль станций недоступны. Создание/миграция без них может записать пустой мир поверх исходного либо потерять связанные станции, поэтому не выполнялась.
- [x] VPS-проверки: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped (`test_game_admission_api`, не установлены требования Persistence API); `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Не выполнялись Unity/C# compilation, Editor scene preflight, HTTPS API/PostgreSQL integration, UTP TLS handshake, NGO Dedicated runtime, запуск Docker/launchd на Mac и проверка двух устройств. На VPS отсутствуют Unity, `dotnet`, `csc`, `mcs`; runtime это не подтверждает.
- [ ] P0 остаётся открытым; код текущей итерации не менялся, потому что независимые Unity lifecycle и TLS trust зависят от недоступной исходной сцены, Mac identity/CA и подтверждённых legacy снимков. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: в оригинальном Unity `6000.3.29f1` открыть проект и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit, путь исходной сцены `Island 39`, Build Settings и иерархию `SandboxNetwork` с `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `NetworkManager`, player prefab, Camera и Canvas. Не изменяя файлы в `~/Library/Application Support/DefaultCompany/IslandSurvival/` и их `.bak`, сообщить для buildings/resources/drops имена, размеры, ревизии/содержимое верхнего уровня и расположение legacy-профиля станций; подтвердить, что резервная копия проверена. Также сообщить, как Persistence API на Mac будет доступен по HTTPS с именем `island39.local` и где будет храниться доверенный CA. После этого продолжить P0.1: отдельный `StartServer` bootstrap с загрузкой только подтверждённых server snapshots, идемпотентной резервируемой миграцией станций/мира, heartbeat и запуском Dedicated build; затем выполнить кодовые и Mac/устройственные проверки. До этого маркер готовности запрещён.

## 2026-12-16 — Исправление адреса API по умолчанию (P0.2)

- [x] Прочитаны инструкции, дорожная карта, журнал и полное P0 ТЗ; проверены ветка `feature/unity-migration`, `HEAD 12ec09d`, чистое исходное дерево до изменения и актуальная история Git. Просмотрены реальные `MainMenu`/`LocalSession`, сетевой адрес игрового сервера, требования HTTPS в Unity и Persistence API, compose и Mac server scripts.
- [x] В профиле заменён заведомо отвергаемый default `http://192.168.0.121:8010` на `https://island39.local:8010`; подпись поля уточнена как «Адрес API (HTTPS)», чтобы не путать API на порту 8010 с игровым UDP/7777. Добавлена проверка в существующий Editor URL preflight, что default проходит HTTPS-нормализацию без изменения адреса. Существующий пользовательский `PlayerPrefs[server.url]` сохраняется без миграции.
- [x] Полная VPS suite: `python3 -m unittest discover -s tests -v` — 71 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API). Успешны `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh tools/mac-island39-server/create-transport-certificates.sh` и `git diff --check`.
- [ ] Это кодовая правка и статическая проверка; Unity Editor/C# компиляторы отсутствуют, Editor preflight не выполнялся. HTTPS endpoint пока не доступен одной этой правкой: Compose не настраивает TLS proxy, а доверенный API CA и TLS handshake на iOS/Android не проверялись. Mac, API/PostgreSQL, Dedicated runtime и устройства не запускались.
- [ ] P0 остаётся открытым: `SandboxNetwork` в режиме 1 всё ещё ждёт профиль и вызывает `StartHost()`; Unity не подключает четыре server-owned CAS snapshots и heartbeat; исходные `Island 39` сцена и legacy saves отсутствуют в checkout. `.priority-task-done`, commit и push не создавались.

Следующий точный шаг пользователя на Mac остаётся read-only: выполнить `Island Survival > Validate Mac Dedicated Server Scene` в исходном Unity `6000.3.29f1`, передать полный audit и расположение/ревизии snapshots, `.bak` и legacy-профиля станций, не изменяя оригиналы. Дополнительно требуется подтвердить конфигурацию HTTPS для API `island39.local:8010` и способ доверия CA мобильными клиентами. После этих входных данных продолжить только P0.1: Dedicated bootstrap, подтверждённые server snapshots/миграция, ticket admission и heartbeat; до scene/save/API trust проверки не включать launchd gate и не создавать маркер.

## 2026-12-16 — Read-only аудит legacy-снимков для Mac (P0.1)

- [x] Перепрочитаны `AGENTS.md`, актуальный `ROADMAP.md`, журнал и P0 ТЗ; проверена ветка `feature/unity-migration`. Прослежены пути профильных сохранений `PlayerInventory.Save.cs`, настройки отдельного `ISLAND39_DATA_DIR` и существующие Mac-инструкции. Подтверждено, что scene/runtime/migration нельзя безопасно подключить без исходной сцены и подтверждённых форматов/ревизий Mac saves.
- [x] Добавлен `tools/mac-island39-server/audit-legacy-saves.py`: read-only отчёт размеров, SHA-256, стабильности чтения, JSON-validity, root schema keys и collection counts для `buildings/resources/drops`, `.bak` и кандидатов player profile, включая возможный sandbox profile со станциями. Не выводятся значения инвентаря, symlink не разыменуется. Обновлён Mac README с командой запуска и ограничениями результата.
- [x] Добавлены тесты valid JSON/backup/hash/schema, отсутствие приватных значений в отчёте, неизменность источников, malformed JSON, symlink, отсутствующий каталог.
- [x] Проверки VPS после P0.2 интеграционного конфига: `python3 -m unittest tests.test_legacy_save_audit tests.test_https_deployment -v` — 5 passed; общая `python3 -m unittest discover -s tests -v` — 77 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API). Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check`.
- [ ] Не запускались Unity/Editor/C# compilation, API/PostgreSQL/TLS, Dedicated Player, launchd, NGO/UTP или мобильные устройства. Скрипт ещё необходимо выполнить пользователю на Mac после остановки игры; исходные saves и `.bak` на VPS отсутствуют и не менялись.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя на Mac: из исходного проекта Unity `6000.3.29f1` выполнить `Island Survival > Validate Mac Dedicated Server Scene`, затем остановить игру и выполнить `python3 ./audit-legacy-saves.py` из `tools/mac-island39-server` (либо передать ей точный каталог). Передать полный scene audit и вывод save audit; не редактировать/перемещать/перезаписывать originals и `.bak`. После входных данных продолжить Dedicated lifecycle, четыре snapshot load/save, идемпотентную резервируемую migration, server-side ticket admission и heartbeat. Маркер готовности не создавать.

## 2026-12-16 — Настройка HTTPS reverse proxy для Persistence API (P0.2)

- [x] Повторно прослежена реальная цепочка `MainMenu` → `https://island39.local:8010` → `/v2/session`, server status и game ticket; API middleware отклоняет HTTP и требует доверенный `X-Forwarded-Proto` от явного proxy. Исходный `persistence/compose.yaml` напрямую публиковал HTTP только на `127.0.0.1:8010`, поэтому не соответствовал URL приложения и был недоступен мобильным устройствам.
- [x] Compose изменён: порт host `8010` ведёт только к Nginx TLS proxy; API больше не публикуется на host, доступен только на private bridge; приватный API ключ и сертификат монтируются в proxy read-only; `X-Forwarded-Proto` устанавливается proxy, API доверяет только его фиксированному IP. Добавлена TLS конфигурация `persistence/nginx-island39.conf`, инструкции переменных сертификата, bind IP, firewall/router и переноса доверия CA.
- [x] Добавлены статические контрактные проверки: нет API host port, адрес proxy совпадает с HTTPS trust allowlist, host TLS `8010`/container TLS `8443`, имя `island39.local`, backend и запрет пересылки клиентского forwarded scheme. Новые две проверки прошли вместе с read-only save audit; общая suite — 77 passed, 1 skipped; `py_compile`, `bash -n`, `git diff --check` успешны.
- [ ] Не запускались Compose, Docker, Nginx, PostgreSQL, TLS handshake или API; на Mac требуется проверить, что subnet `172.30.39.0/24` свободна, запустить по конфигурации с существующим сертификатом, убедиться в `https://island39.local:8010/health` и проверить защищённые login/session endpoints. Unity client пока не реализует явное доверие к локальному CA для `UnityWebRequest`, поэтому мобильную авторизацию нельзя считать готовой и нельзя обходить проверку сертификата.
- [ ] Следующий шаг на Mac остаётся read-only scene/save audit, после чего подтвердить свободность Docker subnet и выполнить API TLS smoke-check. В коде следующая независимая P0.2 задача — спроектировать fail-closed Unity API certificate trust, который использует тот же публичный CA и не ослабляет hostname/chain validation. P0/P0.1 runtime и остальные integration gaps остаются открытыми; `.priority-task-done` не создавать.
## 2026-12-16 — Защита deployment-секретов при диагностическом запуске (P0.1)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное описание P0; проверены ветка `feature/unity-migration`, `HEAD edb49e7` и чистое исходное дерево. Повторно прослежены Mac launch wrappers, требования admission/TLS и текущие Dedicated build gates.
- [x] Найдена разница в защите wrapper-ов: `run.sh` отключал xtrace перед `source server.env`, а `launch-agent.sh install` делал это только после чтения файла. При запуске диагностики командой `bash -x launch-agent.sh install` трассировка могла раскрыть `ISLAND39_GAME_SERVER_SHARED_SECRET` и остальные значения конфигурации.
- [x] В `tools/mac-island39-server/launch-agent.sh` отключена трассировка сразу после проверки прав файла и до его загрузки. В `tests/test_mac_server_wrapper.py` добавлен тест, который передаёт уникальный синтетический секрет, запускает wrapper с `bash -x`, проверяет ожидаемый отказ на отсутствующем тестовом сертификате и отсутствие секрета в stdout/stderr.
- [x] Проверки VPS: `python3 -m unittest tests.test_mac_server_wrapper -v` — 13 passed; `python3 -m unittest discover -s tests -v` — 81 passed, 1 skipped (`test_game_admission_api`, отсутствуют Persistence API requirements); `bash -n tools/mac-island39-server/run.sh tools/mac-island39-server/launch-agent.sh` и `git diff --check` прошли.
- [ ] Это Linux/synthetic-secret и fake-launchctl проверки, не macOS `launchd` и не проверка реального deployment. Не выполнялись Unity/C# compilation, Editor scene preflight, Dedicated Player, API/PostgreSQL/TLS runtime, migration, NGO/UTP или мобильная приёмка. Исходная сцена `Island 39`, локальные ассеты, Mac saves и `.bak` отсутствуют в checkout; originals не читались и не менялись.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя на Mac: в оригинальном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit и точный путь сцены. Остановив игру, выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server` и передать metadata-отчёт для трех world JSON, `.bak` и legacy-профиля станций, не изменяя файлы. Отдельно подтвердить наличие API HTTPS сертификата/доверенного CA и свободность Compose subnet `172.30.39.0/24`. После этого продолжить только P0.1: отделить Dedicated `StartServer()` от host profile, подключить четыре server-owned CAS snapshots и heartbeat, затем реализовать резервируемую идемпотентную миграцию по подтверждённым форматам.

## 2026-12-16 — Перепроверка блокеров P0 на HEAD 36ea973

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, `HEAD 36ea973` и исходно чистое дерево. Прослежены `SandboxNetwork.StartSession/OpenSession/Connect`, NGO approval и четыре initial snapshot, `PlayerInventory`/станции, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu/session/ticket/status, CAS API, scene preflight и Mac launch wrappers.
- [x] Подтверждено: режим 1 всё ещё ожидает профиль/станции хоста и вызывает `StartHost()`; Unity игровая сторона не вызывает server-owned snapshot CAS endpoints и heartbeat. `InitialSyncReady` проверяет клиентское получение четырёх LAN snapshot, но это не заменяет загрузку сервером достоверного состояния до запуска и сохранение с ревизиями. `PlayerInventory` хранит станционные состояния в legacy host profile. `EditorBuildSettings` текущего checkout содержит только `SampleScene`, поэтому проверить исходную сцену и ее реальные компоненты здесь нельзя.
- [x] Перепроверены доступные независимые P0.2/P0.3 пути: русские регистрация/вход и session validation/logout, endpoint/status карточка без ввода игрового IP, выдача одноразового билета с проверкой на текущем host path, timeout/error состояния, мобильные Safe Area/layout проверки и fail-closed Mac wrapper. Без подключения Dedicated lifecycle отдельная правка этих уже реализованных путей не сделала бы сервер пригодным; добавлять замену `StartHost()` на `StartServer()` до подтверждения сцены и форматов saves небезопасно. В этой итерации игровые исходники, assets, сцены и `.meta` не изменялись.
- [x] VPS-проверки: `python3 -m unittest discover -s tests -v` — 81 тест пройден, 1 модуль пропущен (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Не запускались Unity/Editor, C# compilation, API/PostgreSQL/TLS integration, Dedicated Player, Mac launchd, NGO/UTP или мобильные устройства. На VPS отсутствуют Unity, `dotnet`, `csc`, `mcs`; исходная сцена, локальные ассеты, Mac saves и `.bak` недоступны. Оригиналы не читались и не менялись. Проверки Python/shell не подтверждают runtime.
- [ ] P0.1 не завершён; `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя на Mac: открыть исходный Unity `6000.3.29f1` проект с существующей сценой `Island 39`, включить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit и путь сцены. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций без копирования/редактирования originals. После этих входных данных продолжить только P0.1: Dedicated bootstrap, server-owned four-snapshot load/save и heartbeat, раздельные аккаунтные профили, резервируемая идемпотентная миграция и ticket admission.

## 2026-12-16 — Перепроверка P0 на HEAD 0688f42

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `0688f42` и чистое исходное дерево. Повторно прослежены `MainMenu`/`LocalSession`, auth/session/status/ticket API, `SandboxNetwork` host lifecycle и initial sync, `PlayerInventory`/станции, world snapshot CAS, TLS, scene preflight и Mac wrappers.
- [x] Подтверждено: сетевое меню требует авторизованную сессию и живой status от игрового heartbeat, выдаёт короткоживущий одноразовый ticket; серверная проверка ticket существует только в текущем host path. Четыре snapshot CAS endpoint и heartbeat API существуют, но Dedicated Unity runtime их не вызывает; `RequestedMode == 1` по-прежнему ждёт host profile и запускает `StartHost()`. Это не соответствует постоянно работающему headless серверу и не сохраняет четыре общих состояния через API.
- [x] Проверено, что текущий checkout содержит в Build Settings только `SampleScene`, нет подтверждённой сцены `Island 39` и `Assets/Resources/Island39ServerCA.txt`; локальные Mac saves недоступны. Без проверки исходной сцены, сериализаторов и форматов снимков нельзя безопасно подключить серверный loader/migration: сервер может принять пустые состояния, потерять объекты или затереть существующий мир. Не заменялись сцена, сохранения, сертификаты и ассеты.
- [x] Доступные проверки VPS: `python3 -m unittest discover -s tests -v` — 81 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Проверена конфигурация Build Settings; доступных Unity/UnityEditor/`dotnet`/`csc`/`mcs` нет.
- [ ] Не запускались Unity/C# compilation, Editor preflight, ASGI/PostgreSQL/TLS runtime, NGO/UTP, Dedicated Player, Mac launchd, миграция и мобильные устройства. Результаты Python/shell не подтверждают игровой runtime. `.priority-task-done`, commit и push не создавались.

Следующий точный шаг пользователя на Mac: в оригинальном Unity `6000.3.29f1` проекте открыть прежнюю сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit, фактическую иерархию `SandboxNetwork`/`NetworkManager`/камер/Canvas/player prefab и путь сцены. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций и подтвердить проверенную резервную копию. Уточнить, как HTTPS API `island39.local:8010` будет доверен мобильными клиентами и где хранится только публичный CA. Не изменять оригиналы или backups. После этих входных данных продолжить только P0.1: Dedicated bootstrap без профиля игрока, загрузка/сохранение четырёх server-owned снимков, раздельные аккаунтные профили, резервируемая идемпотентная миграция, ticket admission и heartbeat. До реализации и доступных проверок P0 остаётся открытым, маркер готовности не создавать.

## 2026-12-16 — Уникальность сетевого координатора в preflight сцены (P0.1)

- [x] Повторно изучены `AGENTS.md`, `ROADMAP.md`, журнал, актуальный P0 и checkout на ветке `feature/unity-migration`; начальное дерево было чистым на `HEAD 7559ea1`. Прослежены `DedicatedServerBuildPreflight`, `SandboxNetwork.OpenSession` и создание динамического `NetworkManager`.
- [x] Исправлен `IslandSurvival/Assets/_Game/Editor/DedicatedServerBuildPreflight.cs`: scene audit теперь собирает все `SandboxNetwork` во всех корнях сцены, отклоняет ноль и больше одного экземпляра, а успешный read-only отчёт фиксирует ровно один экземпляр. Это предотвращает ложный успех preflight для сцены, где несколько координаторов конкурировали бы за единственный `NetworkManager`.
- [x] Код статически перепроверен вместе с вызовами `GetComponentsInChildren<SandboxNetwork>(true)`, проверкой компонентов на объекте координатора и `finally`, который закрывает только открытую для проверки сцену. Оригинальные сцены, `.meta`, saves и backups не менялись.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 81 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Эти Python/shell проверки не компилируют C#.
- [ ] Не запускались Unity Editor/C# compilation и меню scene preflight: на VPS в `EditorBuildSettings` доступна только `SampleScene`, нет исходной сцены `Island 39`, Unity Editor, `dotnet`, `csc` или `mcs`. Это не результат Unity-сценовой проверки. Тест уникальности необходимо выполнить в исходном Mac-проекте `6000.3.29f1`.
- [ ] Dedicated lifecycle всё ещё ждёт профиль и вызывает `StartHost()`; Unity не подключает server-owned CAS snapshots и heartbeat. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: открыть исходный проект, включить существующую сцену `Island 39` в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report/ошибку. Затем остановить игру и выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать metadata для `buildings/resources/drops`, `.bak` и legacy-профиля станций, не изменяя оригиналы. После входных данных продолжить только P0.1: Dedicated `StartServer` bootstrap с загрузкой/сохранением четырёх проверенных snapshots, server-side ticket admission/heartbeat и резервируемая идемпотентная миграция.
## 2026-12-16 — Перепроверка P0 и доступной интеграционной поверхности на HEAD 4521e53

- [x] По прямому приоритету повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное `PRIORITY_MAC_SERVER.md`; проверены ветка `feature/unity-migration`, HEAD `4521e53` и исходно чистое дерево. Изучены `SandboxNetwork` start/approval/initial-sync, `PlayerInventory` station save/profile, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu/session/ticket/status, backend CAS endpoints, scene preflight и Mac deployment wrappers.
- [x] Подтверждено, что API аутентификации, одноразового game ticket, четырёх CAS snapshots и heartbeat уже существуют, но не интегрированы в Unity Dedicated lifecycle. Режим `RequestedMode == 1` всё ещё ждёт `HostProfileReady` и вызывает `StartHost()`; API admission callback подключён к host path. Замена только на `StartServer()` создала бы процесс без подтверждённой серверной загрузки/сохранения четырёх общих состояний и без независимого профиля игрока.
- [x] Проверено, что checkout содержит только `IslandSurvival/Assets/Scenes/SampleScene.unity`, отсутствует `IslandSurvival/Assets/Resources/Island39ServerCA.txt`; оригинальная сцена `Island 39`, локальные ассеты, подтверждённые legacy-снимки и профиль станций доступны только на Mac. Без scene preflight и read-only audit нельзя безопасно подключить серверные snapshot writes или миграцию: пустой/неполный снимок способен затереть прогресс. Ни сцены, ассеты, `.meta`, saves, backups, CA, ни игровые исходники не менялись.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — `Ran 81 tests`, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Не запускались Unity/Editor/C# compilation, API/PostgreSQL/TLS integration, Dedicated Player, реальный Mac `launchd`, NGO/UTP или устройства. Не заявлять эти проверки успешными; Python/fake-service проверки не подтверждают игровой runtime.
- [ ] P0 остаётся незавершённым; `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя на Mac: открыть **исходный** проект Unity `6000.3.29f1`, включить существующую сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report, путь сцены и audit компонентов. Затем остановить игру и из `tools/mac-island39-server` выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только metadata/валидность/ревизии для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций; не изменять originals/backups. Также подтвердить публичный API CA для Unity Resources и наличие резервной копии. После этого продолжить исключительно P0.1: безопасный Dedicated bootstrap, server-owned four-snapshot load/save, профиль каждого аккаунта, идемпотентная резервируемая миграция, ticket admission и heartbeat.

## 2026-12-16 — Порт из каталога в карточке Island 39 (P0.2)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, `HEAD bd2c8fc` и чистое исходное дерево. Повторно прослежены фактические вызовы меню к `/v2/game-server/island-39/status`, проверка `world_id`/host/port и запуск клиента с `island39Port`.
- [x] Исправлена карточка списка серверов в `IslandSurvival/Assets/_Game/Scripts/UI/MainMenu.cs`: вместо жёсткого «Mac • игровой порт UDP 7777» теперь показывается нейтральное состояние проверки и затем только порт из валидированного ответа каталога. Состояния ошибочного/некорректного status ответа очищают подпись и больше не оставляют ложное `7777` или вечное «Проверяем…». Добавлена проверка форматирования стандартного, настраиваемого и отсутствующего порта.
- [x] В `IslandSurvival/Assets/_Game/Editor/MainMenuSetup.cs` добавлена команда `Island Survival > Проверить каталог Island 39`, которая вызывает существующий Editor preflight endpoint/мирового ID и проверяет подпись порта.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — `Ran 81 tests`, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Не запускались Unity Editor, C# compilation, Editor menu checks, API/PostgreSQL/TLS, Dedicated Player, Mac launchd или мобильные устройства. На VPS отсутствуют Unity, `dotnet`, `csc`, `mcs`; Python/shell проверки не подтверждают Unity/runtime.
- [ ] P0 остаётся открытым. Режим `RequestedMode == 1` по-прежнему зависит от host profile и вызывает `StartHost()`; Unity не подключает server-owned four-snapshot CAS load/save и heartbeat. Исходная сцена `Island 39`, Mac saves и legacy station profile недоступны; не создавались `.priority-task-done`, commit или push.

Следующий шаг на Mac: открыть оригинальный Unity `6000.3.29f1` проект, включить существующую сцену `Island 39` в Build Settings, запустить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console audit/путь сцены/иерархию компонентов. Затем остановить игру и запустить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций. Не редактировать и не перемещать originals/backups. Затем продолжить только P0.1 с подтверждёнными сценой и данными.

## 2026-12-16 — Прямая перепроверка P0 на HEAD 9430a1e

- [x] По прямому приоритету прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное P0 ТЗ; проверены ветка `feature/unity-migration`, HEAD `9430a1e` и чистое исходное дерево. Повторно изучены реальные вызовы `MainMenu`/`LocalSession`, `SandboxNetwork` startup, approval, initial sync/reconnect, `PlayerInventory` legacy profile/stations, world serializers, `/internal/v2/world` CAS snapshots, heartbeat, Editor scene preflight и Mac wrappers.
- [x] P0.2/P0.3 реализованные пути повторно проверены статически: регистрация/вход, повторная server-side session validation и admission ticket, каталог с реальным игровым heartbeat/host/port, ошибки/таймауты, Safe Area и проверки размещения мобильных action controls. При этой перепроверке отдельного исправимого дефекта в этих путях не выявлено.
- [x] Подтверждён открытый связанный блок P0.1: `RequestedMode == 1` ожидает legacy host profile и через `OpenSession(true)` вызывает `StartHost()`; Unity не подключает server-owned CAS load/save четырёх видов снимков и heartbeat; legacy stations хранятся в player profile. Доступны только `SampleScene` и соответствующие tracked assets; исходная `Island 39`, Mac saves/profile, оригинальная иерархия и доверенный CA resource отсутствуют. Запуск Dedicated без чтения этих входных данных не обеспечивает корректный мир и может перезаписать прогресс, поэтому `StartServer()` в отрыве от snapshot bootstrap не вносился.
- [x] Реальные проверки: `python3 -m unittest discover -s tests -v` — `Ran 81 tests`, `OK (skipped=1)`; пропущен ASGI integration модуль `test_game_admission_api` из-за отсутствующих требований Persistence API. Python компилятор и shell syntax проверяются отдельными командами этого отчёта.
- [ ] Не запускались Unity/Editor/C# compilation, scene preflight, Persistence API/PostgreSQL/TLS runtime, NGO/UTP Dedicated Player, реальный macOS launchd/caffeinate и два мобильных клиента. Python/fake-service/shell проверки не являются Unity или интеграционной проверкой.
- [ ] P0 остаётся блокирован входными данными и Unity/Mac runtime-приёмкой; `.priority-task-done`, commit и push не создавались. Следующий шаг пользователя: в оригинальном Unity `6000.3.29f1` открыть исходную `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit и путь сцены. Остановив игру, из `tools/mac-island39-server` выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только metadata/валидность/ревизии для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций, плюс подтверждение проверенной отдельной резервной копии и способа добавить публичный API CA в Unity Resources. Оригиналы и backups не изменять. Затем продолжить только P0.1.

## 2026-12-16 — Валидация серверных снимков перед CAS-записью (P0.1/P0.4)

- [x] По актуальному приоритету изучены `AGENTS.md`, `ROADMAP.md`, журнал, `PRIORITY_MAC_SERVER.md`, ветка `feature/unity-migration`, текущее дерево и фактические DTO/ограничения `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `PlayerInventory.Save` и backend CAS API.
- [x] `persistence/world_snapshots.py` теперь до подключения к БД проверяет, что запрос содержит ожидаемую коллекцию каждого реального snapshot-типа; `buildings.version` равен 1 или 2; `resources` и `drops` указывают сцену `Island 39`; station snapshot содержит не более 500 записей; сериализованный payload не превосходит 120000 байт NGO world-message лимита и не содержит невалидные JSON-числа. Некорректный snapshot API отклоняет HTTP 422; CAS, раздельный server owner и player snapshots сохранены.
- [x] Добавлены проверки отказа для отсутствующих/неверных полей, иной сцены, элемента неверного типа, превышения лимита станций/байт и NaN; проверки подтверждают отказ до открытия соединения с БД.
- [x] `python3 -m unittest tests.test_server_world_snapshots -v` — 8 passed. Полная suite `python3 -m unittest discover -s tests -v` — 83 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API). Это dependency-free contract/unit проверка, не PostgreSQL/API runtime.
- [ ] P0.1 остаётся незавершённым: `RequestedMode == 1` всё ещё зависит от профиля игрока и запускает `StartHost()`; Unity не использует API snapshots/heartbeat, server-owned migration не реализована. Кодовые изменения не являются Dedicated runtime проверкой.
- [ ] Проверено, что Unity/UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; scene preflight, C# compilation, API/PostgreSQL/TLS runtime, Mac build/launchd и устройства не запускались. Не создавались `.priority-task-done`, commit или push.

Следующий точный шаг пользователя на Mac: открыть **исходный** Unity `6000.3.29f1`, включить прежнюю сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console audit (путь, иерархия `SandboxNetwork`/`NetworkManager`/камер/Canvas/player prefab). Затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/валидность для трёх snapshot-файлов, `.bak` и legacy-профиля станций и подтвердить отдельную проверенную резервную копию. Подтвердить также публичный CA resource. Оригиналы и backups не редактировать, не перемещать и не перезаписывать. После входных данных продолжить только Dedicated server bootstrap, migration и runtime checks P0.1.

## 2026-12-16 — Повторная проверка прямого P0 на HEAD ac3c025

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md` и полное `PRIORITY_MAC_SERVER.md`; проверена ветка `feature/unity-migration`, HEAD `ac3c025` и исходно чистое дерево. Изучены реальные `SandboxNetwork.StartSession`/`OpenSession`/`InitialSyncReady`, admission callback, client retry/timeout, `PlayerInventory` station profile, локальные snapshot пути и Editor scene preflight.
- [x] Подтверждены открытые требования P0.1: режим `RequestedMode == 1` ждёт `HostProfileReady` и запускает `StartHost()`; `HostLoadFailure` требует профиль и станции; четыре server-owned CAS snapshots и heartbeat не подключены в Unity. Dedicated bootstrap без игроков требует изменения этой цепочки и загрузчиков. Сейчас checkout содержит только `SampleScene`, нет исходной сцены `Island 39`, фактических Mac save snapshots/profile и `Assets/Resources/Island39ServerCA.txt`. Без scene audit и read-only аудита исходных файлов нельзя подтвердить server object/component lifecycle, проверить все исходные снимки и безопасно мигрировать станции/мир. Переключение на пустой или частичный серверный state могло бы потерять прогресс; запускной gate `ISLAND39_DEDICATED_SERVER_READY` оставлен закрытым.
- [x] Проверена доступная suite: `python3 -m unittest discover -s tests -v` — `Ran 85 tests`, `OK (skipped=1)`. Пропущен `test_game_admission_api`, потому что зависимости Persistence API не установлены. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Проверялись API unit/fake DB, shell preflight с fake launchctl, статический код и синтаксис; это не подтверждает Unity runtime.
- [ ] Не запускались Unity/Editor/C# compilation, scene preflight, API/PostgreSQL/TLS integration, NGO/UTP Dedicated Player, Mac launchd/caffeinate, миграция и два мобильных клиента. Нет Unity, `dotnet`, `csc` и `mcs`; сцена и сохранения Mac не смонтированы в checkout.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан. Изменены только статусные записи `ROADMAP.md` и `DEVELOPMENT_LOG.md`; исходники, сцены, `.meta`, saves, backups, runner, `AGENTS.md`, commit и push не менялись/не создавались.

Точное следующее действие на Mac: в **исходном** Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report с путём, всеми `SandboxNetwork`, компонентами, камерами, Canvas, NetworkManager/player prefab. Остановить игру и выполнить из `tools/mac-island39-server`: `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только имена/размеры/hash/валидность/ревизии и количества для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и кандидата legacy-профиля станций, а также подтвердить отдельную проверенную резервную копию. Передать расположение/план включения только публичного API CA `Island39ServerCA.txt`. Ничего в оригинальных файлах или `.bak` не менять. По этим входным данным продолжить только P0.1: реализовать server-owned `StartServer` bootstrap с загрузкой четырёх проверенных snapshots до admission, разделить общий мир и аккаунтные профили, выполнить резервируемую идемпотентную миграцию и подключить heartbeat; затем пройти Unity/Mac/two-device acceptance.

## 2026-12-16 — Ошибки раннего отказа сетевого запуска (P0.3)

- [x] Сверены `AGENTS.md`, `ROADMAP.md`, журнал и P0; подтверждены ветка `feature/unity-migration`, `HEAD 93c523d`, чистое исходное дерево до локальной правки. Прослежены `SandboxNetwork.StartSession` → `OpenSession` → `Connect`, мобильный экран ошибки и существующие Editor-check admission.
- [x] В `SandboxNetwork` добавлен общий маршрутизатор раннего отказа запуска в состояние хоста либо клиента. Уже существующий `NetworkManager`, некорректный UDP-порт, отказ конфигурации ticket/UTP и `false` от `StartHost`/`StartClient` теперь отображают причину на соответствующем экране, вместо неопределённого состояния без `net` или ожидания сетевого таймаута. Для пустой причины задан fail-closed текст на русском.
- [x] В существующий Editor-check admission добавлены проверки разведения ошибок хоста/клиента и fallback для пустой причины.
- [x] VPS-проверки: `python3 -m unittest discover -s tests -v` — 85 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Проверка новой логики в Unity Editor не выполнена: Unity/C# компилятор отсутствуют, Editor-check не запускался. API/PostgreSQL/TLS runtime, Dedicated Player, Mac launchd и мобильные устройства не запускались. Эти результаты статические и не подтверждают runtime.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Код `RequestedMode == 1` по-прежнему ждёт host profile и вызывает `StartHost()`; четыре server-owned snapshot и heartbeat в Unity не интегрированы. Не обнаружены в checkout исходная сцена `Island 39`, Mac saves/profile stations и публичный CA Resource; оригиналы не читались/не изменялись.

Точное следующее действие пользователя на Mac: в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report. Остановив игру, выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только metadata/валидность/revision/count для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy-профиля станций, подтвердить отдельную проверенную резервную копию и наличие только публичного CA Resource. Ничего в originals и backups не менять. Следующий кодовый блок — только P0.1: Dedicated bootstrap с server-owned загрузкой/сохранением четырёх snapshots, разделением аккаунтных профилей, резервируемой идемпотентной миграцией, admission ticket и heartbeat по подтверждённым сцене/форматам.
## 2026-12-16 — Атомарная первичная миграция shared snapshots (P0.1/P0.4)

- [x] Сверены инструкции пользователя, roadmap, журнал, текущая ветка `feature/unity-migration`, HEAD `841c7e1`, API CAS snapshots и существующий scope `Island 39`/server owner. Рабочее дерево до правки было чистым.
- [x] В `persistence/world_snapshots.py` добавлен create-only перенос полного набора `buildings`, `drops`, `resources`, `stations`: все payload проходят имеющуюся структурную и лимитную валидацию до подключения к БД; `buildings.version` принимает только точный integer 1/2 (не `bool`/`float`); все четыре строки создаются в одной PostgreSQL-транзакции с начальной revision 1. Повтор разрешён только при полном совпадении четырёх snapshot и revision 1. Частичное существующее состояние, более поздняя revision или отличающийся payload возвращают конфликт без замены данных.
- [x] В `persistence/app.py` добавлен HTTPS-only `/internal/v2/world/{world_id}/migrate-legacy`, защищённый существующим `X-Game-Server-Key`; пользовательский bearer token и player owner не принимаются. Обновлён контрактный `persistence/README.md`.
- [x] Добавлены fake-DB unit проверки создания и точного повторного запроса, отказа при частичном/отличающемся мире, полного набора и валидации payload до подключения к БД.
- [x] `python3 -m unittest tests.test_server_world_snapshots -v` — 13 passed. Полная suite `python3 -m unittest discover -s tests -v` — 92 passed, 1 skipped (`test_game_admission_api`: FastAPI/psycopg requirements отсутствуют). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Это fake-DB контрактный тест, не PostgreSQL concurrency/transaction, ASGI/HTTPS/TLS или Unity интеграция. Проверка реальных API endpoint невозможна: FastAPI и psycopg отсутствуют. Исходные Mac saves и сцена недоступны; backup, экспорт и вызов миграции не выполнялись. Dedicated Unity `StartServer`, server-owned four-snapshot load/save, auth identity/profile binding и heartbeat всё ещё не реализованы. Unity/Editor/C# compilation, Mac build/launchd и два мобильных клиента не проверялись. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: из исходного Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report с иерархией компонентов, NetworkManager/player prefab, камер и Canvas. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count/backup metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy station profile, плюс подтвердить отдельную проверенную резервную копию и публичный API CA. Оригиналы не изменять. После получения результатов продолжить P0.1: безопасный экспорт этих проверенных данных и подключение `StartServer` bootstrap с четырьмя snapshot, per-account profile identity, reconnect/save и heartbeat; endpoint миграции не вызывать до проверки исходных сцены/снимков/резервной копии.

## 2026-12-16 — Масштабирование главного меню для портретной ориентации (P0.3)

- [x] Повторно прочитаны инструкции, roadmap, журнал и актуальные исходники/история; подтверждены `feature/unity-migration`, `HEAD 3f39cef` и отсутствие чужих изменений до этой правки. Сверена последовательность авторизации, статуса сервера и существующие проверки мобильной раскладки.
- [x] В `MainMenu` настроено отдельное базовое разрешение CanvasScaler для портретной ориентации `1080×1920` и альбомной `1920×1080`. При смене разрешения или ориентации обновляются и `referenceResolution`, и режим масштабирования. Ранее портретный интерфейс использовал базовую ширину 1920 px, из-за чего масштабировал шрифты и поля слишком мелко на компактных экранах.
- [x] В существующий Editor-check добавлены ожидаемые базовые разрешения для портретного телефона `320×568`, базового портрета `1080×1920` и альбомных размеров `844×390`/`1920×1080`.
- [x] Доступные проверки: `python3 -m unittest discover -s tests -v` — 92 passed, 1 skipped (не установлены зависимости Persistence API); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли.
- [ ] Unity Editor/C# compile и новый `CheckResponsiveLayout` не запускались: Unity и C# компиляторы отсутствуют. Python tests не покрывают этот C# helper; реальная визуальная проверка iOS/Android не выполнялась.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. P0.1 блокирует завершение общего объёма: `RequestedMode == 1` по-прежнему требует host profile и вызывает `StartHost`; Dedicated `StartServer`, server-owned four-snapshot load/save, heartbeat и account profile binding не интегрированы. Исходная сцена `Island 39`, Mac saves/profile stations и CA Resource отсутствуют в checkout. Остальные части меню/auth/server status уже имеют код, но нуждаются в Unity/Mac/device integration checks.

Точный следующий шаг на Mac: из исходного Unity `6000.3.29f1` открыть исходную сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report с hierarchy/components/cameras/Canvas/player prefab. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count и backup metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и legacy station profile; подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы и `.bak` не менять. Затем продолжить только P0.1: Dedicated bootstrap и четыре server-owned snapshots, account identity/profile binding, heartbeat и Mac runtime-приёмка.
## 2026-12-16 — Перепроверка доступных P0-путей на HEAD 8131b2d

- [x] Прочитаны `AGENTS.md`, актуальный верхний статус `ROADMAP.md`, последние записи `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, `HEAD 8131b2d` и чистое исходное дерево. Прослежены реальные цепочки `SandboxNetwork.StartSession`/`OpenSession`/NGO approval, `PlayerInventory` profile/stations, world loaders (`HouseBuilder`, `ResourcePersistence`, `DropPersistence`), four CAS endpoints, game-ticket/status/heartbeat API и Mac launch wrappers.
- [x] Подтвержден критический блокер P0.1: режим `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady`, использует профиль хоста для допуска и запускает `StartHost()`. В Unity отсутствуют Dedicated `StartServer` bootstrap, вызовы server-owned CAS snapshots и heartbeat; endpoint миграции API существует, но его нельзя безопасно вызвать без аудита реальной сцены/исходных файлов и проверенной резервной копии. Checkout содержит только `Assets/Scenes/SampleScene.unity`; исходная сцена `Island 39`, Mac saves/profile stations и CA Resource недоступны. Подмена сцены или экспорт непроверенного профиля создаст риск потери состояния.
- [x] Доступные части P0.2/P0.3 повторно проверены статически: регистрация/вход/session/logout, свежий status check до одноразового билета, русский flow ошибок, responsive Canvas layout и существующие проверки мобильных зон уже реализованы в текущих исходниках. Новая независимая кодовая ошибка в просмотренных путях не установлена; Unity-проверка этих C# изменений здесь недоступна.
- [x] `python3 -m unittest discover -s tests -v` — `Ran 92 tests`, `OK (skipped=1)`. Пропущен модуль API из-за отсутствующих требований Persistence API. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Unit suite включает helper/fake-DB и shell проверки; она не подтверждает ASGI/PostgreSQL/TLS или Unity runtime.
- [ ] Unity/Unity Editor, `dotnet`, `csc`, `mcs`, реальная сцена и Mac не доступны в этой среде. Не выполнялись C# compilation, Editor scene preflight, API/PostgreSQL/TLS integration, Dedicated Player, миграция, launchd, сон Mac или проверка двух устройств. Исходники игры не менялись; `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: открыть **исходный** Unity `6000.3.29f1`, открыть прежнюю сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report с иерархией сетевого root, `NetworkManager`, player prefab, Camera и Canvas. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/status/revision/count/backup metadata для трёх world snapshots и legacy profile stations и подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы и `.bak` не менять. После этих входных данных продолжить только P0.1: Dedicated `StartServer` lifecycle, загрузка/сохранение общего мира через четыре CAS snapshots, account-owned player profiles, безопасная миграция, heartbeat и Mac/two-device acceptance.
## 2026-12-16 — Строгая версия buildings в аудите legacy saves (P0.1/P0.4)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальные исходники и история; подтверждены ветка `feature/unity-migration`, HEAD `452ffc9` и отсутствие изменений рабочего дерева до этой правки.
- [x] Исправлен `tools/mac-island39-server/audit-legacy-saves.py`: поле `version` снимка построек должно иметь точный тип integer и значение 1 или 2. JSON `true`, `false`, `1.0`, `2.0` больше не проходят проверку как допустимые версии.
- [x] В `tests/test_legacy_save_audit.py` добавлен регрессионный тест всех четырёх недопустимых значений; существующая проверка версии 3 обновлена под точное сообщение ошибки.
- [x] Проверки: `python3 -m unittest tests.test_legacy_save_audit -v` — 8 passed; `python3 -m unittest discover -s tests -v` — 93 passed, 1 skipped (`Persistence API requirements are not installed`); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Тесты создавали только временные fixture-файлы. Реальные Mac saves не читались; Unity/C# compilation, PostgreSQL/HTTPS integration, Dedicated Player, Mac launchd и два мобильных клиента не запускались. Исправление audit не реализует server-owned lifecycle.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. Код `RequestedMode == 1` всё ещё требует host profile и вызывает `StartHost`; Dedicated `StartServer`, четыре server-owned snapshot, heartbeat и авторизованная привязка аккаунта к серверному игроку не реализованы. В checkout доступна только `SampleScene`, поэтому подключение к настоящему `Island 39` без её проверки небезопасно.

Точное следующее действие на Mac: открыть **исходный** проект Unity `6000.3.29f1`, добавить существующую сцену `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать полный Console report с иерархией `SandboxNetwork`, компонентами, `NetworkManager`/player prefab, Camera и Canvas. Остановить игру и из `tools/mac-island39-server` выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count и backup metadata для `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и найденного legacy station profile, подтвердить отдельную проверенную резервную копию и наличие только публичного API CA. Оригиналы и `.bak` не менять. После этих входных данных продолжить только P0.1: безопасный Dedicated bootstrap, server-owned snapshots, account binding, initial sync/reconnect failure и heartbeat, затем Mac build/launchd и двухустройственная приёмка.
# 2026-12-16 — Повторная проверка прямого P0 после HEAD e1f042e

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, `HEAD e1f042e` и чистое исходное рабочее дерево. Изучены актуальные `SandboxNetwork` start/approval/initial-sync/reconnect/timeout, `PlayerInventory` station persistence, world loaders, MainMenu auth/server status, API CAS/migration/status contracts и Mac launch wrappers.
- [x] Полная доступная suite `python3 -m unittest discover -s tests -v`: 93 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [x] Повторная проверка не выявила дополнительной безопасной точечной правки в просмотренных P0-путях. Авторизация перед каталогом серверов, API game-ticket, проверка одноразового билета на host стороне, server-status UI, начальная синхронизация четырёх клиентских снимков с timeout/retry/error и Mac config preflight уже представлены кодом.
- [ ] P0.1 остаётся критическим незавершённым блоком: `RequestedMode == 1` по-прежнему требует host player profile и вызывает `StartHost()`. Dedicated `StartServer()`, server-owned four-snapshot lifecycle, account-owned player spawn/profile binding и heartbeat не интегрированы в Unity. Миграционный API endpoint имеет fake-DB contract coverage, но его нельзя безопасно вызывать без исходной сцены, read-only аудита исходных saves/stations и отдельной проверенной резервной копии.
- [ ] В среде отсутствуют Unity Editor/CLI, `dotnet`, `csc`, исходная сцена `Island 39`, Mac saves/profile stations и публичный API CA. В проекте найдена только `Assets/Scenes/SampleScene.unity`. C# compilation, Editor scene preflight, PostgreSQL/HTTPS runtime, Dedicated Player, Mac launchd и два устройства не запускались. Не выдавать статические проверки за Unity/runtime-приёмку.
- [ ] `.priority-task-done`, commit и push не создавались. Другие пункты ROADMAP не выбирались.

Точное следующее действие пользователя на Mac: открыть **исходный** Unity `6000.3.29f1`, открыть прежнюю сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report с иерархией/компонентами `SandboxNetwork`, `NetworkManager`, player prefab, Camera и Canvas. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count/backup metadata трёх world snapshot и legacy station profile, подтвердить отдельный проверенный backup и наличие публичного API CA. Не изменять оригиналы или `.bak`. После этого продолжить исключительно P0.1 с server-owned Dedicated lifecycle и безопасной миграцией.

## 2026-12-16 — Разводка мобильных кнопок строительства (P0.3)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный код и история; подтверждены ветка `feature/unity-migration`, `HEAD 469647c` и чистое исходное рабочее дерево. Проверены `HouseBuilder`, `MobileControls`, `GamePause`, меню и текущие Unity Editor-checks.
- [x] Исправлено пересечение экранных кнопок строительства «Повернуть» и «Установить» с мобильными зонами прыжка/удара/бега. На iOS/Android их положение зависит от ориентации и Safe Area; desktop раскладка не менялась.
- [x] В `HouseBuilder.CheckMobileBuildActionLayout` добавлена проверка Safe Area и пересечений с кнопкой паузы, картой, остальным интерфейсом строительства и зонами мобильного управления для компактного и базового портрета, портрета с вырезом, компактного альбомного экрана, альбомного экрана с вырезом и планшетного размера. Проверка подключена к существующему меню `Island Survival > Проверить подбор в LAN`.
- [x] Проверки VPS: `python3 -m unittest discover -s tests -v` — 93 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Вспомогательная геометрическая проверка формул прошла для шести Safe Area и обеих настроек руки.
- [ ] Unity Editor/C# compilation и новый `CheckMobileBuildActionLayout` не запускались: Unity, `dotnet`, `csc` и `mcs` отсутствуют. Python suite и геометрическая проверка не являются компиляцией или runtime-проверкой C#. Реальные iOS/Android разрешения, вырезы и визуальное отсутствие перекрытий требуют проверки в Unity и на устройствах.
- [ ] P0 остаётся открытым, `.priority-task-done`, commit и push не создавались. P0.1 не завершён: режим `RequestedMode == 1` по-прежнему запускает `StartHost()` с профилем локального игрока; Unity Dedicated `StartServer`, server-owned four-snapshot lifecycle, account-owned player spawn/profile, heartbeat и интеграция CAS snapshot API отсутствуют. Без исходной сцены `Island 39`, read-only аудита Mac snapshots/stations, отдельного проверенного backup и CA нельзя безопасно подключить и мигрировать существующий мир. Checkout содержит только `SampleScene`.
- [ ] Не запускались PostgreSQL/HTTPS/TLS integration, Dedicated Player, Mac launchd и проверка двух мобильных клиентов; Mac saves и оригиналы/`.bak` не читались и не менялись.

Точное следующее действие пользователя на Mac: открыть оригинальный Unity `6000.3.29f1`, открыть прежнюю сцену `Island 39`, добавить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Проверить подбор в LAN`; передать полный Console report и результат проверок. Затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`. Передать только schema/status/revision/count/backup metadata трёх snapshot и legacy station profile; подтвердить отдельную проверенную копию исходных saves и наличие публичного API CA. Оригиналы и `.bak` не менять. После этих входных данных продолжить только P0.1 Dedicated/server-owned persistence/account binding и затем Mac build/launchd и P0.4 приёмку на двух устройствах.

## 2026-12-16 — Защита первичной миграции от пустого Island 39 (P0.1)

- [x] Прочитаны AGENTS.md, ROADMAP.md и DEVELOPMENT_LOG.md; подтверждены `feature/unity-migration`, `HEAD dafb2a2` и чистое исходное рабочее дерево. Изучены migration endpoint и `migrate_legacy_server_world`, схемы snapshot, текущие server-owned CAS contract tests и Unity world loaders.
- [x] Первичная миграция через `/internal/v2/world/Island 39/migrate-legacy` отклоняет структурно корректные, но пустые `buildings.pieces` и `drops.drops` до открытия database connection. Это не позволяет случайному пустому экспорту создать пустое серверное состояние поверх подтверждённого населённого Island 39. Пустой `resources.nodes` остаётся разрешённым, так как подтверждённый снимок ресурсов не содержит изменённых узлов. Повторный запуск миграции и сравнение четырёх исходных payload не изменены.
- [x] В `tests/test_server_world_snapshots.py` добавлены тесты отказа для пустых построек/drops и принятия пустого снимка ресурсов. `persistence/README.md` описывает правило.
- [x] Проверки: `python3 -m unittest tests.test_server_world_snapshots -v` — 14 passed; `python3 -m unittest discover -s tests -v` — 94 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены); `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh`, `git diff --check` завершились с кодом 0. Unit tests используют fake database, не подтверждают PostgreSQL/HTTPS runtime.
- [ ] Исходные Mac saves не читались и не менялись. Unity Editor/CLI, C# compiler, оригинальная сцена Island 39 и API CA в checkout отсутствуют. Не запускались Unity compilation/Editor-check, Dedicated Player, PostgreSQL/HTTPS, миграция на Mac, launchd и два устройства.
- [ ] Критическая архитектура P0 остаётся незавершённой: `RequestedMode == 1` использует `StartHost()` и профиль хост-игрока; Unity Dedicated `StartServer`, четыре server-owned snapshot lifecycle, привязка авторизованного player profile и heartbeat не реализованы. `.priority-task-done` не создан; commit/push не выполнялись.

Точное следующее действие на Mac: открыть исходный Unity `6000.3.29f1`, открыть прежнюю сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report (путь, иерархия `SandboxNetwork`/`NetworkManager`, player prefab, Camera, Canvas). Затем остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/status/revision/count/backup metadata трёх world snapshots и legacy station profile и подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы и `.bak` не менять. По результатам реализовывать Dedicated lifecycle и миграцию; другие блоки ROADMAP отложены.

## 2026-12-16 — Уникальность reconciliation ID в снимках Island 39 (P0.1)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и реальные validators/serializers `ResourcePersistence`, `DropPersistence`, shared-world API и Mac audit. Подтверждены ветка `feature/unity-migration`, исходный `HEAD e6a8f90` и чистое исходное рабочее дерево.
- [x] `persistence/world_snapshots.py`: перед БД проверяется наличие ID и уникальность ресурсов (с учётом правил Unity) и drops (регистронезависимо, как словарь сверки в Unity). Проверка используется и для CAS writes, и для атомарной legacy migration.
- [x] `tools/mac-island39-server/audit-legacy-saves.py`: read-only аудит распознаёт повторяющиеся IDs ресурсов и выбросов, отрицательные счётчики ресурсов; сохраняет приватность и не выводит значения ID.
- [x] Добавлены fake-DB/API и временные file audit регрессии, включая drop IDs, различающиеся только регистром. Профильный прогон — 23 passed. Полная `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Тесты работали только с временными фиктивными файлами/БД. Реальные Mac saves не читались. Unity/C# compilation, Editor scene checks, API/PostgreSQL/HTTPS runtime, Dedicated Player, миграция, launchd и два мобильных клиента не запускались.
- [ ] P0 остаётся незавершённым: `RequestedMode == 1` всё ещё ожидает host profile и запускает `StartHost`; Dedicated `StartServer`, server-owned four-snapshot lifecycle, heartbeat и account-bound server player lifecycle не реализованы. `.priority-task-done`, commit и push не создавались.

Точное следующее действие пользователя на Mac: в оригинальном Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`; передать Console report с иерархией сетевого координатора, `NetworkManager`/player prefab, Camera и Canvas. Остановить игру и из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count/backup metadata snapshots и legacy station profile, подтвердить отдельный проверенный backup и наличие публичного API CA. Оригиналы и `.bak` не изменять. После этого продолжить исключительно P0.1 с Dedicated bootstrap, server-owned four-snapshot load/save/initial sync, heartbeat и account binding; затем собрать/запустить Mac Player и проверить два устройства. Unity/устройства/Mac работу на VPS не выполняли.

## 2026-12-16 — Повторная проверка прямого P0 (HEAD 50eb62e)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, HEAD `50eb62e` и чистое исходное рабочее дерево. Изучены `SandboxNetwork` startup/approval/initial sync/reconnect timeout, `PlayerInventory` legacy profile/station readiness, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu auth/server list, API ticket/CAS/heartbeat и Mac wrappers.
- [x] Повторная проверка P0.2–P0.3: регистрация/вход и валидация живой сессии предшествуют списку серверов; каталог сообщает адрес/статус heartbeat игрового процесса; кнопка подключения блокируется при offline/невалидном endpoint; ручной IP остаётся в отдельной LAN-песочнице. В просмотренных потоках не выявлена конкретная безопасная точечная правка.
- [x] `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли. Тестовые фикстуры используют временные файлы/fake DB; реальные Mac saves не читались.
- [ ] P0.1 не завершён: режим `RequestedMode == 1` по-прежнему ждёт host player profile и вызывает `StartHost()`. Четыре server-owned snapshot не загружаются/сохраняются Unity-процессом, heartbeat из Unity отсутствует, а `player_id` из одноразового билета сейчас не сохраняется в server-side identity mapping. Переключать сервер на `StartServer()` поверх текущей загрузки станций из профиля host-игрока небезопасно без проверки сцены и структуры legacy profile; это требует связанного изменения lifecycle и снимков.
- [ ] P0.2–P0.4 также не имеют Unity/runtime-приёмки. В окружении не найдены Unity Editor/CLI или C# компилятор; в checkout есть только `Assets/Scenes/SampleScene.unity`. Исходная `Island 39`, Mac saves/profile stations и публичный API CA недоступны. C# compilation, Editor scene preflight, PostgreSQL/HTTPS integration, Dedicated Player, launchd и проверка на двух устройствах не выполнялись.
- [ ] `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac: открыть исходный Unity `6000.3.29f1`, открыть прежнюю сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и передать полный Console report с иерархией/компонентами `SandboxNetwork`, `NetworkManager`, player prefab, Camera и Canvas. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/status/revision/count/backup metadata трёх world snapshot и legacy station profile, подтвердить отдельную проверенную копию исходных файлов и наличие публичного API CA. Оригиналы и `.bak` не менять. По этим проверенным входным данным продолжить P0.1; затем собрать/запустить Mac Dedicated Player через launchd и выполнить сценарий двух устройств из `tools/mac-island39-server/README.md`.

## 2026-12-16 — Проверка прямого приоритета P0 на HEAD 75668bc

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальный код и Git-история; подтверждены ветка `feature/unity-migration`, `HEAD 75668bc` и чистое исходное рабочее дерево. Изучены `SandboxNetwork.StartSession`/`OpenSession`/`Connect`/`InitialSyncReady`, ticket approval и привязка аккаунта, `PlayerInventory`/станции, загрузчики buildings/resources/drops, CAS/migration/status API, Mac wrapper и Dedicated scene preflight.
- [x] Подтвержден критический P0.1: для `RequestedMode == 1` Unity ждёт legacy-профиль хост-игрока и вызывает `StartHost()`. Server-owned четыре snapshot и heartbeat существуют в Persistence API, но не вызываются игровым процессом; инвентарь/станции и локальные сериализаторы используются текущим host lifecycle. Простая замена на `StartServer()` создала бы процесс без безопасного server-owned load/save, а также без проверенной сцены/источника legacy-станций. Не менялись исходная сцена, сохранения, `.bak`, авторизация или sandbox.
- [x] Повторно проверены доступные части P0.2/P0.3 и инфраструктурные проверки: текущий код содержит регистрацию/вход и session validation перед списком серверов, игровой статус по свежему heartbeat, безопасный ticket approval, русский UI и responsive/mobile layout. В просмотренных путях не установлено конкретной безопасной дополнительной правки без Unity runtime или Mac scene audit.
- [x] `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Unit tests используют фиктивные данные и не проверяют PostgreSQL/HTTPS runtime.
- [ ] Unity/UnityEditor, `dotnet`, `csc`, `mcs`, исходная сцена `Island 39`, Mac saves/profile stations и публичный API CA недоступны. Checkout содержит только `Assets/Scenes/SampleScene.unity`. C# compilation, Editor scene checks, API/PostgreSQL/TLS integration, Dedicated Player, миграция, launchd и устройства не запускались. Не выдавать статические проверки за Unity/runtime-приёмку.
- [ ] Не создан `.priority-task-done`; P0 остаётся открытым. Commit/push не выполнялись.

Точное следующее действие на Mac: открыть оригинальный Unity `6000.3.29f1` и сцену `Island 39`, включить её в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать полный Console report с путём/иерархией `SandboxNetwork`, `NetworkManager`, player prefab, Camera, Canvas и результатом CA-проверки. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/status/revision/count/backup metadata трёх world snapshots и legacy station profile, подтвердить отдельную проверенную копию исходных файлов. Оригиналы и `.bak` не менять. После этого продолжить исключительно P0.1: Dedicated bootstrap на `StartServer()`, server-owned four-snapshot/station загрузка и CAS-сохранение, account-owned player profile, initial sync/reconnect failure и heartbeat; затем собрать/запустить Mac Dedicated Player через launchd и выполнить двухустройственную приёмку.
## 2026-12-17 — Перепроверка прямого приоритета P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и актуальные цепочки P0 в Unity/API/Mac deployment. Подтверждены ветка `feature/unity-migration`, `HEAD f5228f1` и чистое исходное рабочее дерево.
- [x] Прослежены `SandboxNetwork.StartSession`/`Connect`/`StartHost`, admission ticket consume и server-side account mapping, startup/readiness профиля игрока и world loaders `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, `PlayerInventory` stations; сверены shared-world CAS/migration и heartbeat API. Установлено, что `RequestedMode == 1` ждёт legacy host profile и запускает `StartHost`; Unity dedicated `StartServer`, server-owned snapshots/stations, account-owned player lifecycle и heartbeat не интегрированы. Простая замена метода запуска не обеспечивает правильный source-of-truth и может потерять/подменить состояние мира.
- [x] Повторно проверены MainMenu auth/session/server catalog, игровая endpoint validation, launch flow, responsive layout/Safe Area Editor checks, Mac wrapper fail-closed configuration. P0.2/P0.3 подготовлены в коде; отдельной безопасной точечной правки в просмотренных потоках не выявлено. P0.1/Mac deployment preflight требует исходную `Island 39` и audit legacy station profile перед изменением lifecycle.
- [x] `python3 -m unittest discover -s tests -v` — 95 passed, 1 skipped (`test_game_admission_api`: отсутствуют зависимости Persistence API). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/audit-legacy-saves.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. API suite тестирует fake DB; это не подтверждает PostgreSQL/HTTPS runtime.
- [ ] В checkout только `IslandSurvival/Assets/Scenes/SampleScene.unity`; Unity/UnityEditor, `dotnet`, `csc`, `mcs`, исходные Mac scene/saves/profile stations и публичный API CA недоступны. Unity/C# compilation, Editor scene/CA checks, Dedicated Player, snapshot migration, PostgreSQL/HTTPS integration, launchd и два устройства не запускались. Не выдавать статический анализ за runtime-приёмку.
- [ ] P0 остаётся открытым, `.priority-task-done` не создавался; commit/push не выполнялись.

Точное следующее действие на Mac: в исходном проекте Unity `6000.3.29f1` открыть существующую сцену `Island 39`, добавить её в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console report с путём/иерархией `SandboxNetwork`, `NetworkManager`, player prefab, Camera, Canvas и CA-результатом. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать лишь schema/status/revision/count/backup metadata трёх world snapshots и legacy station profile, подтвердить отдельный проверенный backup и доступность публичного API CA. Оригиналы и `.bak` не менять. Далее продолжить только P0.1: интеграция server-owned snapshots/stations/CAS, Dedicated `StartServer`, безопасная миграция, account-owned player profile, initial sync/retry/timeout и heartbeat; собрать/проверить Mac Dedicated Player/launchd и провести двухустройственную приёмку.
# 2026-12-17 — Перепроверка доступной реализации прямого P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, актуальный журнал и Git-история; подтверждены ветка `feature/unity-migration`, `HEAD 14fa1e8` и чистое исходное рабочее дерево. Изучены запуск/допуск `SandboxNetwork`, загрузка и сохранение buildings/resources/drops/stations, account profile, initial sync, CAS/migration/heartbeat API и Mac wrappers.
- [x] Подтверждена незавершённость P0.1: `RequestedMode == 1` ожидает профиль игрока-хоста и вызывает `StartHost`; четыре shared-world CAS snapshots и heartbeat не включены в Unity lifecycle, станции берутся из legacy профиля. Учетная привязка билетного подключения в текущем host path не заменяет account-owned player lifecycle Dedicated Server.
- [x] Перепроверены доступные P0.2/P0.3/P0.4 backend, migration, shell preflight/launchd и тестовые маршруты; нового безопасного отдельного дефекта не обнаружено. Переход к Dedicated lifecycle зависит от исходного Mac отчёта сцены `Island 39`, выбора legacy профиля станций и подтверждённой отдельной копии сохранений. Этих входов нет в checkout; изменение lifecycle без них создало бы риск для подтверждённого мира. Исходная сцена, saves, `.bak` и секреты не читались и не менялись.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Fake DB/временные файлы не подтверждают PostgreSQL/HTTPS runtime.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` и исходная Island 39 отсутствуют; Unity compilation/Editor checks, API TLS/PostgreSQL, Dedicated Player, миграция, launchd и два мобильных клиента не запускались. Не выдавать доступные статические проверки за runtime-приёмку.
- [ ] P0 остаётся открытым. `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac: открыть исходный Unity `6000.3.29f1`, включить существующую `Island 39` в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console reports и CA status. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/validity/revision/count/backup metadata трёх snapshot и подтверждённого legacy station profile, подтвердить отдельный полный проверенный backup. Не передавать inventory/secret/private-key contents и не изменять оригиналы или `.bak`. После получения отчётов продолжить Dedicated server-owned snapshots/stations/CAS, `StartServer`, account-owned profile, initial sync failure/retry и heartbeat; затем выполнить Mac build/launchd и двухустройственную приёмку.
## 2026-12-17 — Перепроверка и доступные проверки прямого приоритета P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; изучены `git status`, последние коммиты и актуальные сигнатуры/вызовы `SandboxNetwork` start/approval/initial sync, `PlayerInventory` profile/stations, world loaders/savers, MainMenu и shared-world API. Подтверждены ветка `feature/unity-migration`, `HEAD baf1bbb`, исходно чистое рабочее дерево.
- [x] Повторно подтверждено, что `RequestedMode == 1` ожидает `HostProfileReady` и запускает `NetworkManager.StartHost()`. Server-owned `buildings/resources/drops/stations` GET/CAS и gameplay heartbeat реализованы в Persistence API, но не вызываются Unity lifecycle; станции загружаются из legacy профиля игрока-хоста. Одного вызова `StartServer()` недостаточно: отсутствует server-owned snapshot/station startup/save, account-owned player lifecycle и интеграция heartbeat. Эти связные изменения требуют исходной сцены и подтверждённого источника станций/проверенной отдельной копии существующего мира.
- [x] Перепроверены доступные P0.2/P0.3/P0.4 маршруты и Mac run/launchd preflight. Авторизация и проверка сессии происходят до списка; онлайн состояние списка опирается на свежий игровой heartbeat, а подключение получает одноразовый ticket и сервер проверяет его через API. Mac wrappers fail closed без Dedicated готовности и ticket/TLS secrets. В просмотренных независимых P0.2–P0.4 потоках новой конкретной безопасной правки не найдено.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Unit/API тесты используют fake DB и временные копии; PostgreSQL/TLS/API runtime не проверяли.
- [ ] В checkout есть только `IslandSurvival/Assets/Scenes/SampleScene.unity`; Unity/UnityEditor и `dotnet`, `csc`, `mcs` отсутствуют. Исходная `Island 39`, Mac saves/profile stations, API CA, Dedicated Player и устройства недоступны. Unity compilation, scene/CA Editor checks, миграция, Dedicated Player, launchd и два клиента не запускались. Не выдавать статический анализ за runtime-приёмку.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac в рамках P0.1: в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить меню `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-отчёты и только публичный CA status. Остановить игру; из каталога `tools/mac-island39-server` выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata трёх world snapshots и выбранного профиля станций, подтвердить отдельный полный проверенный backup. Не изменять исходную сцену, saves или `.bak`. После получения этих входов реализовать Unity server-owned four-snapshot/station CAS lifecycle, Dedicated `StartServer`, account-owned player profile, initial sync failure/retry и heartbeat; затем выполнить Mac build/launchd и двухустройственную приёмку.

## 2026-12-17 — Перепроверка P0 на HEAD f161c00

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка `feature/unity-migration`, `HEAD f161c00` и чистое исходное дерево. Сверены фактические вызовы `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission/initial sync, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, профильные станции `PlayerInventory`, Dedicated scene preflight, API CAS/migration/heartbeat и Mac wrappers.
- [x] Подтверждена незавершённость P0.1: режим `RequestedMode == 1` ожидает legacy host profile и вызывает `StartHost()`. Unity не загружает/сохраняет shared CAS snapshots и станции, не создаёт account-owned player lifecycle и не отправляет heartbeat. Замена на `StartServer()` без этих зависимых путей не даст работающего Dedicated мира и может пропустить восстановление существующих данных. P0.2–P0.4 повторно изучены; новой конкретной безопасной независимой правки не выявлено.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: недоступны `fastapi`, `pydantic`, `psycopg`, `httpx`). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Unit-тесты API используют fake DB; API/PostgreSQL/TLS runtime не проверялись.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; в checkout есть только `SampleScene`, нет исходной сцены Island 39, Mac saves/profile stations и CA. Не выполнялись C# compilation, Editor scene/transport checks, Dedicated build/runtime, миграция, PostgreSQL/HTTPS integration, launchd и двухустройственная проверка. Статический анализ не является runtime-приёмкой.
- [ ] P0 остаётся открытым. `.priority-task-done`, commit и push не создавались.

Точное следующее действие на Mac: открыть оригинальный Unity `6000.3.29f1` проект с существующей сценой `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-отчёты и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только имена/размеры/hash/validity/revision/count/backup metadata трёх world snapshots и подтверждённого station profile, подтвердить отдельный полный проверенный backup. Не передавать inventory/secret/private-key contents, не менять оригиналы или `.bak`. После этих входов продолжить server-owned bootstrap/CAS/stations, резервируемую миграцию и account-owned профиль, затем Dedicated build/launchd и два устройства.
## 2026-12-17 — Перепроверка P0 и доступных регрессий на HEAD 0e2c494

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и история; подтверждены ветка `feature/unity-migration`, `HEAD 0e2c494` и исходно чистое рабочее дерево. Изучены фактические `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, `PlayerInventory` профили/станции, загрузчики/сохранители `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, Dedicated scene preflight, API snapshot/CAS/migration/heartbeat и Mac wrappers.
- [x] Подтверждено: `RequestedMode == 1` ожидает загрузку host profile и вызывает `StartHost()`. Unity пока не загружает и не сохраняет server-owned четыре CAS snapshots/станции, не использует account-owned профиль игрока для Dedicated жизненного цикла и не отправляет gameplay heartbeat. API и безопасные миграционные/Mac инструменты уже есть, но их наличие не реализует Unity Dedicated lifecycle.
- [x] Повторно проверены доступные потоки P0.2–P0.4 и их регрессии. В checkout нет исходной сцены `Island 39`, отчёта её компонентов, выбранного legacy station profile и подтверждения отдельной полной проверенной копии Mac saves. Нового независимого исправления, безопасно завершимого в просмотренных P0 потоках без этих входов и Unity Editor, не найдено. Сцену и Mac данные не читали и не изменяли.
- [x] `python3 -m unittest discover -s tests -v` — 105 тестов пройдены, 1 пропущен: `test_game_admission_api`, поскольку отсутствуют зависимости Persistence API. Тесты API используют fake DB/временные файлы и не подтверждают PostgreSQL/TLS runtime.
- [ ] Unity/UnityEditor, `dotnet`, `csc`, `mcs`, исходная Island 39, Mac saves/stations, CA, Dedicated Player и устройства здесь недоступны. Unity-компиляция и Editor checks, PostgreSQL/HTTPS integration, миграция, launchd, Dedicated runtime и два клиента не проверялись. Не выдавать статический просмотр за runtime-приёмку.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались.

**Точный следующий шаг на Mac в рамках P0:** открыть оригинальный проект Unity `6000.3.29f1` и существующую сцену `Island 39`; включить её единственной в Build Settings; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать Console reports с иерархией `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх world snapshots и выбранного legacy station profile и подтвердить отдельный полный проверенный backup. Не передавать inventory/secret/private-key contents и не изменять originals или `.bak`. После получения входов реализовать server-owned snapshots/stations/CAS, Dedicated `StartServer`, безопасную миграцию и account-owned профиль; затем интегрировать initial sync timeout/retry и heartbeat, собрать/проверить Mac Dedicated Player/launchd и выполнить двухустройственную приёмку.
## 2026-12-17 — Перепроверка доступной работы прямого приоритета P0 на HEAD d5a18f7

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, `HEAD d5a18f7` и чистое исходное дерево. Изучена история Git и реальные пути `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, `PlayerInventory`/станции, загрузчики `HouseBuilder`/`ResourcePersistence`/`DropPersistence`, MainMenu, server snapshot/CAS/migration/status API, Dedicated scene preflight и Mac launchd wrappers.
- [x] Подтверждено, что `RequestedMode == 1` ожидает legacy host profile и вызывает `StartHost()`. Unity lifecycle не загружает/не сохраняет четыре server-owned CAS snapshots и станции, не создаёт account-owned player lifecycle для Dedicated Server и не отправляет gameplay heartbeat. API ticket/session path проверяет подключение на сервере; menu до списка проверяет session, каталог показывает heartbeat status, а мобильный layout использует Safe Area. В просмотренных независимых P0.2–P0.4 потоках конкретной безопасной правки не найдено.
- [x] Доступная проверка `python3 -m unittest discover -s tests -v`: 105 passed, 1 skipped (`test_game_admission_api`: не установлены требования Persistence API). Запрос завершился `OK (skipped=1)`. Тесты Python/fake DB не доказывают Unity, PostgreSQL, HTTPS или TLS runtime.
- [ ] Unity/UnityEditor и `dotnet`, `csc`, `mcs` отсутствуют; checkout содержит только `IslandSurvival/Assets/Scenes/SampleScene.unity`. Исходная `Island 39`, Mac saves/profile stations, публичный API CA, Dedicated Player и устройства недоступны. Unity compilation, Editor scene/CA checks, Dedicated build/runtime, миграция, PostgreSQL/HTTPS integration, launchd и два клиента не проверялись. Оригинальные сцена, saves и `.bak` не читались и не менялись.
- [ ] P0 остаётся открытым. `.priority-task-done`, commit и push не создавались.

**Следующий точный шаг пользователя на Mac в рамках P0.1:** открыть исходный Unity `6000.3.29f1` проект и существующую сцену `Island 39`; включить её единственной в Build Settings; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать Console-отчёт с иерархией `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/validity/revision/count/backup metadata трёх shared snapshots и подтверждённого station profile, подтвердить отдельный полный проверенный backup. Не передавать inventory/secret/private-key contents и не изменять originals или `.bak`. После получения этих входов реализовать server-owned snapshots/stations/CAS, безопасную миграцию и account-owned профиль, затем Dedicated `StartServer`, initial sync/retry/timeout, heartbeat, Mac build/launchd и двухустройственную приёмку. До этих этапов marker запрещён.

## 2026-12-17 — Перепроверка текущей ветки и доступной части P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, `HEAD 308d63d`, исходно чистое дерево. Изучены актуальные цепочки `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и four-snapshot initial sync, `PlayerInventory`/станции, загрузчики `HouseBuilder`/`ResourcePersistence`/`DropPersistence`, MainMenu, API CAS/migration/heartbeat и Mac wrappers.
- [x] Подтверждено фактическое состояние: `RequestedMode == 1` ожидает `HostProfileReady` и вызывает `StartHost()`. Серверные snapshot API не подключены к Unity lifecycle; станции берутся из профиля хоста, отдельный Dedicated account-owned player lifecycle и Unity heartbeat отсутствуют. Безопасный переход зависит от сцены/серилизуемых компонентов и выбранного legacy station profile, чтобы загрузить существующий `Island 39` до admission и не сохранить пустые данные поверх него. В checkout нет Mac-отчёта сцены, read-only save audit или подтверждения независимой проверенной копии.
- [x] Повторно проверены доступные независимые маршруты P0.2–P0.4. В коде уже есть авторизация до каталога серверов, ticket admission на сервере, server-heartbeat status, ожидание четырёх initial snapshot, таймаут startup, сообщение ошибки и retry/возврат в меню, адаптивная Safe Area раскладка; новой отдельной безопасной правки в просмотренных потоках не установлено. Новая функциональность не подменялась документацией/заглушками.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: требования Persistence API отсутствуют); завершилось `OK (skipped=1)`. Suite использует fake DB/временные файлы и не подтверждает PostgreSQL/HTTPS runtime.
- [ ] `py_compile`/`bash -n` в этой итерации отдельно не запускались: исходники и скрипты не менялись. Unity/UnityEditor и C# компиляторы отсутствуют; Unity Editor/compile, PostgreSQL/HTTPS/TLS, Dedicated Player, Mac launchd, миграция и два устройства не проверялись. Это не Unity runtime-приёмка.
- [ ] P0 остаётся открытым. `.priority-task-done`, commit и push не создавались; игровой код, сцены, `.meta`, saves, `.bak`, runner, CI/CD и Git settings не менялись.

**Точное следующее действие на Mac в рамках P0.1:** в оригинальном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-отчёты с путём/иерархией `SandboxNetwork`, `NetworkManager`, player prefab, Camera, Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json`, `.bak` и выбранного legacy-профиля станций; подтвердить отдельную полную проверенную копию. Не передавать inventory/секреты/закрытые ключи и не менять исходные файлы или `.bak`. После этих входов реализовать server-owned snapshots/stations/CAS, Dedicated `StartServer`, безопасную миграцию и account-owned profile lifecycle, затем heartbeat и Mac/two-device acceptance.

## 2026-12-17 — Перепроверка и доступные проверки P0 (HEAD 82ea227)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, `HEAD 82ea227` и исходно чистое дерево. Изучены текущие методы `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, источники/загрузчики четырёх снимков и станций, Dedicated preflight, API snapshot/CAS/migration/heartbeat и Mac wrappers.
- [x] Сверено, что P0.2–P0.4 содержат auth/register/login, серверную проверку одноразового игрового билета, каталог по игровому heartbeat, initial sync четырёх состояний с таймаутом, retry/error UI и Safe Area. P0.1 не готов: `RequestedMode == 1` ожидает профиль `PlayerInventory` и в итоге запускает `StartHost()`; Unity не подключает server-owned CAS snapshots/stations, отдельный account-owned Dedicated player lifecycle и heartbeat.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: отсутствуют требования Persistence API); завершилось `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0. Python/fake-DB проверки не являются PostgreSQL/HTTPS runtime.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; в checkout есть только `SampleScene`. Исходная `Island 39`, Mac saves/profile stations, Dedicated Player, API CA и устройства недоступны. Unity/C# compilation, Editor checks, Dedicated build/runtime, миграция, PostgreSQL/HTTPS integration, launchd и двухустройственный сценарий не проверялись.
- [ ] Без отчёта оригинальной сцены, read-only аудита legacy-файлов/станций и подтверждённой отдельной копии данных нельзя безопасно реализовать server bootstrap и источник состояния мира: новая загрузка/запись рискует обойти или заменить существующий прогресс. `.priority-task-done` не создан; commit/push не выполнялись.

**Следующий точный шаг на Mac:** в исходном проекте Unity `6000.3.29f1` включить существующую `Island 39` единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene`, затем `Island Survival > Check UTP Certificate Configuration`. Передать Console-отчёт с иерархией `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать schema/validity/revision/count/backup metadata трёх world snapshots и выбранного legacy station profile и подтвердить отдельную полную проверенную копию. Не передавать содержимое инвентаря/секреты/закрытые ключи и не менять originals или `.bak`. После получения входов выполнить P0.1 server-owned snapshots/stations/CAS, Dedicated `StartServer`, безопасную миграцию, account-owned player lifecycle и heartbeat; затем Mac build/launchd и приёмку на двух устройствах.
## 2026-12-17 — Закрепление API авторизации Island 39 (P0.2)

- [x] Изучен реальный `MainMenu.Authenticate`/`LocalSession.TrustApiRequest`: до правки экран принимал произвольный HTTPS URL. Для host, отличного от `island39.local`, custom CA pinning Island 39 не применяется, поэтому логин/пароль могли отправляться на сторонний origin с обычной системной TLS-валидацией.
- [x] Удалено поле API URL из экрана профиля. Регистрация и вход используют кодовую конфигурацию `https://island39.local:8010`; проверка API URL допускает только этот origin/path, в том числе нормализованный регистр/завершающий slash, и отвергает сторонний hostname/IP. Изменены `MainMenu.cs` и описание подключения в `IslandSurvival/README.md`. LAN IP-поле отдельной песочницы не затронуто.
- [x] Расширен существующий Editor self-check `CheckSecureApiUrlParsing`: принимает только настроенный endpoint и отклоняет сторонний HTTPS origin и IPv4 API endpoint. Self-check требует запуска из Unity Editor и фактически здесь не запускался.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: не установлены зависимости Persistence API). `py_compile` persistence/tests/tools, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Не запускались C# compilation, Unity Editor self-checks, сцена Island 39, Dedicated Player, API/PostgreSQL/HTTPS runtime и устройства. VPS не имеет Unity/C# compiler; исходная Island 39 и Mac данные отсутствуют в checkout. Эти результаты не являются Unity/runtime проверкой.
- [ ] P0 остаётся открытым. Режим 1 по-прежнему ждёт профиль игрока-хоста и запускает `StartHost`; Dedicated server-owned snapshots/stations/CAS, account-owned player lifecycle и Unity heartbeat не интегрированы. `.priority-task-done`, commit и push не создавались.

**Следующий точный шаг пользователя на Mac в рамках P0.1:** открыть оригинальный проект Unity `6000.3.29f1` с существующей сценой `Island 39`; включить её единственной в Build Settings; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-отчёты и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать schema/validity/revision/count/backup metadata трёх shared snapshots и выбранного station profile, не содержимое инвентаря/секретов; подтвердить отдельный полный проверенный backup. Не изменять исходные файлы или `.bak`. После получения входов подключить серверные snapshots/stations/CAS, Dedicated `StartServer`, безопасную миграцию и account-owned профиль; затем интегрировать heartbeat и перейти к Mac build/launchd и двум устройствам.
## 2026-12-17 — Перепроверка доступной реализации P0 (HEAD 210e971)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, `HEAD 210e971` и чистое исходное дерево. Повторно прослежены фактические режимы/approval/таймауты `SandboxNetwork`, загрузка построек, ресурсов, drops и станций, auth/ticket/catalog flow в `MainMenu`/Persistence API, Dedicated scene preflight и Mac wrappers.
- [x] Подтверждено, что текущий режим `RequestedMode == 1` требует готовый профиль игрока и запускает `StartHost()`. Server-owned четыре snapshot/CAS и станции, Dedicated account-owned player lifecycle и heartbeat в Unity ещё не подключены. В доступных auth/menu/heartbeat потоках отдельной завершённой правки, которую можно безопасно отделить от этого lifecycle и отсутствующих Mac входов, при повторном просмотре не найдено; простая замена метода запуска не выполнялась.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: не установлены зависимости Persistence API), завершилось `OK (skipped=1)`. Suite использует fake DB и временные файлы.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `git diff --check` завершились с кодом 0.
- [ ] Unity/UnityEditor и C#-компиляторы отсутствуют; в checkout есть только `SampleScene`. Исходная сцена `Island 39`, Mac saves/profile stations, Dedicated Player, API CA и устройства недоступны. Unity/C# compilation, Editor self-checks, PostgreSQL/HTTPS/TLS integration, миграция, Dedicated build/runtime, launchd и two-device acceptance не запускались. Статические/Python проверки не подтверждают runtime.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан; commit/push не выполнялись. Исходники игры, сцены, `.meta`, saves, `.bak`, AGENTS/CI/CD и Git settings в этой итерации не изменялись.

**Следующий точный шаг на Mac:** в оригинальном Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-аудит сетевой иерархии и только публичный CA status. Затем остановить игру и запустить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать schema/validity/revision/count/backup metadata `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и выбранного legacy station profile и подтвердить отдельную полную проверенную копию. Оригиналы и `.bak` не менять; inventory/секреты/ключи не передавать. Получив входы, продолжить связанный Dedicated/server-owned persistence/account lifecycle/heartbeat блок P0.1, затем Mac build/launchd и двухустройственную приёмку.
## 2026-12-17 — Перепроверка доступной реализации P0 (HEAD `00979a8`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, `HEAD 00979a8` и чистое исходное рабочее дерево. Изучены актуальные `SandboxNetwork.StartSession/OpenSession/Connect`, NGO admission и initial sync, `PlayerInventory`/источник станций, серверные загрузчики мира, snapshot API/CAS/migration, каталог статуса и Mac wrappers.
- [x] Подтверждено, что `RequestedMode == 1` ожидает загрузку `PlayerInventory` и использует `StartHost()`. Server-owned snapshots/stations/CAS, Dedicated account-owned player lifecycle и Unity heartbeat не подключены. В текущем checkout есть только `SampleScene`, нет Editor-отчёта по оригинальной `Island 39`, аудита Mac saves/profile stations или подтверждения независимой проверенной копии. Изменять startup на `StartServer()` без этих источников состояния небезопасно.
- [x] Повторная проверка не выявила новой отдельной безопасной задачи P0.2–P0.4: доступные кодовые пути уже содержат авторизацию до списка, серверную проверку game ticket, heartbeat-based server status, four-snapshot initial sync с timeout/retry/error, адаптивную Safe Area раскладку. Python-покрытие API/CAS/migration и Mac wrappers уже имеется. Код в этой итерации не менялся.
- [x] `python3 -m unittest discover -s tests -v` — 105 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены); завершилось `OK (skipped=1)`. Тесты Python/fake DB не доказывают Unity, PostgreSQL, HTTPS/TLS или production runtime.
- [ ] Unity/UnityEditor и C# компиляторы отсутствуют; Unity Editor/compile, сцена Island 39, Dedicated build/runtime, API/PostgreSQL/TLS integration, миграция, launchd и два устройства не проверялись. В этой итерации не запускались `py_compile`/`bash -n`, поскольку соответствующие исходники не менялись.
- [ ] P0 остаётся открытым. `.priority-task-done`, commit и push не создавались; игровой код, сцены, `.meta`, saves, `.bak`, AGENTS/CI/CD и Git settings не менялись.

**Точный следующий шаг на Mac в рамках P0.1:** в исходном проекте Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать Console-отчёт с сетевой иерархией и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать schema/validity/revision/count/backup metadata трёх shared snapshots и подтверждённого профиля станций, подтвердить отдельную полную проверенную копию. Не передавать inventory/секреты/ключи и не менять originals/`.bak`. После получения входов подключить server-owned snapshots/stations/CAS, Dedicated/account-owned lifecycle и heartbeat, затем выполнить Mac build/launchd и приёмку на двух устройствах.

## 2026-12-17 — Внутренний CAS API профилей игроков для P0.1

- [x] Повторно прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, исходное дерево было чистым. Изучены профильные `GET/PUT /v2/saves/{world}/player`, ticket consume и CAS для общих снимков. Выявлен пробел: после расходования game ticket Dedicated process получал account UUID, но не имел ограниченного внутреннего маршрута для хранения соответствующего аккаунтного профиля.
- [x] Добавлен внутренний Persistence API `GET/PUT /internal/v2/player/{player_id}`: HTTPS + тот же приватный ключ игрового сервера; UUID нормализуется, scope зафиксирован на `Island 39`, SQL зафиксирован на `kind='player'`. Revision 0 создаёт профиль только при отсутствии, следующие записи используют CAS; конфликт, отсутствующий профиль, превышение signed Int64, невалидный JSON и payload больше 8 MiB отклоняются. API не позволяет записывать под `__server_world__` или в другие миры. Обновлена документация Persistence API.
- [x] Добавлены 5 dependency-free fake-DB тестов: создание/CAS и разделение двух аккаунтов, конфликт/404, ограничения UUID/world, лимит payload/NaN/revision и отсутствие пересечения с server-owned снимками.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), завершилось `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Это API-основание ещё не интегрировано в Unity: Dedicated `StartServer`, потребление ticket в игровом процессе, profile load/save/default creation, shared four-snapshot lifecycle/stations/CAS и heartbeat остаются незавершёнными. Unity/UnityEditor и C#-компиляторы недоступны; в checkout найдена только `SampleScene`, нет Mac-отчёта по `Island 39`/CA, аудита saves/station profile и подтверждения отдельной полной проверенной копии. Не проверялись API с ASGI/PostgreSQL/HTTPS runtime, Unity compilation, Dedicated build, launchd и два устройства.
- [ ] `.priority-task-done`, commit и push не создавались. Originals/`.bak`, сцены, `.meta`, AGENTS, CI/CD и Git settings не менялись.

**Следующая точная задача в P0.1:** на Mac в исходном Unity `6000.3.29f1` открыть имеющуюся `Island 39`, включить её единственной в Build Settings и запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать иерархию `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata трёх world snapshots и выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak`, не передавать inventory/секреты/ключи. После этих входов связать server bootstrap с четырьмя shared snapshots/stations/CAS/migration, подключить account API после ticket consume, затем Dedicated `StartServer`, heartbeat, Mac build/launchd и двухустройственную приёмку.

## 2026-12-17 — Unity heartbeat игрового процесса для каталога Island 39 (P0.1)

- [x] Прочитаны инструкции, дорожная карта, журнал; подтверждены ветка `feature/unity-migration`, исходный `HEAD 1981be1` и чистое исходное рабочее дерево. Изучены Unity `SandboxNetwork` startup/auth path, `LocalSession.TrustApiRequest`, HTTPS CA verification, API `PUT /internal/v2/game-server/island-39/heartbeat` и публичный TTL status endpoint.
- [x] Подключена отправка heartbeat авторитетным Unity сетевым процессом при включённом `ISLAND39_REQUIRE_GAME_TICKET=1` и успешной серверной настройке существующего API URL/key. Отправляется только точный API route, JSON count из реального `ConnectedClientsIds`, с текущим HTTPS trust helper и существующим `X-Game-Server-Key`; период 5 секунд. Невалидный диапазон 0–64 пропускается, сетевые/API ошибки логируются без заголовков, body или ключа и повторяются следующим циклом. По остановке компонента coroutine отменяется; API TTL помечает устаревший процесс офлайн.
- [x] Добавлен Unity Editor self-check JSON-сериализации для count 0, 1, 64 и отказа -1/65; он включён в `Island Survival > Check UTP Certificate Configuration`. Обновлена Persistence API документация, чтобы точно отличать интеграцию server-authority heartbeat от ещё не реализованного Dedicated `StartServer()` bootstrap.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), завершилось `OK (skipped=1)`. Suite включает API heartbeat status contract и другие fake-DB проверки; это не HTTPS/PostgreSQL runtime.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны. C# compilation, Editor self-check, защищённый запрос к API, status listing после heartbeat и Mac runtime не проверялись. На Mac нужно выполнить `Island Survival > Check UTP Certificate Configuration` после импорта обновлённого кода; затем требуется API TLS/gameplay network runtime.
- [ ] P0 остаётся открытым: `SandboxNetwork` всё ещё вызывает `StartHost()`; Dedicated server-owned snapshots/stations/CAS, безопасная legacy migration, account-owned player lifecycle/default profile и heartbeat именно в проверенном `StartServer()` deployment не завершены. Исходная `Island 39`, аудит saves/station profile и подтверждение внешней проверенной копии всё ещё отсутствуют. Не запускались Mac build/launchd/two-device acceptance; `.priority-task-done`, commit и push не создавались.

**Следующая точная задача P0.1 на Mac:** открыть оригинальный Unity `6000.3.29f1`, включить существующую `Island 39` единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` плюс `Island Survival > Check UTP Certificate Configuration`; передать Console иерархию `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать schema/validity/revision/count/backup metadata трёх shared snapshots и подтверждённого station profile, подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После этих входов реализовать и подключить Dedicated bootstrap и CAS источники мира, миграцию и account-owned профиль; далее проверить сборку, запуск без Editor, launchd и два устройства.
## 2026-12-17 — Перепроверка прямого приоритета P0 (HEAD `8aee732`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, исходное рабочее дерево чистое. Прослежены реальные `SandboxNetwork.StartSession/OpenSession/Connect`, admission ticket, four-snapshot initial sync, heartbeat, загрузчики `HouseBuilder`/`ResourcePersistence`/`DropPersistence`, хранение станций в `PlayerInventory`, player profile API, legacy migration и Mac/launchd wrappers.
- [x] Подтверждено по исходникам: `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Dedicated `StartServer()`, server-owned CAS загрузка/сохранение четырёх общих snapshots/stations, account-owned lifecycle и heartbeat в Dedicated запуске не подключены. Backend API и Mac deployment scaffolding уже есть; wrapper намеренно блокирует запуск до готового Dedicated bootstrap.
- [x] Подтверждено, что текущий checkout содержит только `SampleScene`; оригинальной сцены `Island 39`, Editor-отчёта её сетевой иерархии, Mac-аудита saves/station profile и подтверждения отдельной полной проверенной копии нет. Unity/UnityEditor и C#-компиляторы недоступны; `Island39ServerCA.txt` в проекте отсутствует. Не переключать текущий host lifecycle на `StartServer()` и не создавать пустые снимки.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), завершилось `OK (skipped=1)`. Suite использует fake DB/временные файлы и не подтверждает production runtime.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `git diff --check` завершились с кодом 0.
- [ ] Не запускались Unity/C# compilation и Editor self-checks, PostgreSQL/HTTPS/TLS integration, миграция, Dedicated build/runtime, launchd и два мобильных клиента. Не выполнялись Mac-запись данных или устройствовая проверка.
- [ ] P0 остаётся незавершённым: Dedicated topology и безопасная интеграция данных не реализованы/проверены; поэтому `.priority-task-done` не создан. Код и тесты не изменены; AGENTS.md, CI/CD, Git settings, scenes, `.meta`, saves и `.bak` не менялись; commit/push не выполнялись.

**Точная следующая задача P0.1 на Mac:** открыть исходный Unity `6000.3.29f1` проект и существующую `Island 39`, включить её единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata трёх shared snapshots и подтверждённого station profile, подтвердить отдельную полную проверенную копию. Не менять оригиналы/`.bak`, не передавать inventory/секреты/ключи. После получения результатов реализовать Dedicated `StartServer`, server-owned snapshots/stations/CAS, безопасную миграцию, account-owned player lifecycle и heartbeat; затем выполнить Mac build/launchd/two-device acceptance.

## 2026-12-17 — Перепроверка доступной реализации прямого P0 (HEAD `8499550`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, актуальные исходники и Git-история; подтверждены `feature/unity-migration`, `HEAD 8499550` и чистое исходное рабочее дерево. Изучены `SandboxNetwork` startup/admission/initial sync/heartbeat, загрузка buildings/resources/drops и профильное хранение станций, `MainMenu` auth/catalog/connection flow, Persistence API CAS/migration и Mac wrappers.
- [x] Подтверждено: `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady`, `OpenSession(true)` вызывает только `StartHost()`. Серверные четыре CAS snapshot и account-profile endpoints доступны на API, но не используются Unity Dedicated lifecycle; станции остаются в профиле `PlayerInventory`. Переключение метода запуска без этих загрузчиков/сохранителей не является безопасной реализацией.
- [x] По актуальному checkout доступны только `IslandSurvival/Assets/Scenes/SampleScene.unity`; оригинальной `Island 39`, отчёта Editor по сетевой иерархии, Mac-аудита saves/station profile, подтверждения отдельной полной проверенной копии и `Assets/Resources/Island39ServerCA.txt` нет. Убедиться в структуре исходной сцены и legacy station profile на VPS нельзя. P0.2–P0.4 пути авторизации, server list, retry/timeout/error и Safe Area просмотрены; отдельного независимого дефекта по исходникам не найдено.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), завершилось `OK (skipped=1)`. Тесты используют fake DB/временные файлы и не являются Unity/API/PostgreSQL/TLS runtime проверкой.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. C# compilation, Editor scene/CA checks, PostgreSQL/HTTPS integration, Dedicated build/runtime, миграция, launchd и два мобильных клиента не проверялись. На Mac не обращались; никаких saves или `.bak` не читали и не меняли.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан; commit/push не выполнялись. Исходники игры, сцены, `.meta`, saves, `.bak`, AGENTS/CI/CD и настройки Git не изменялись. Обновлены только status в ROADMAP и этот журнал.

**Точный следующий шаг P0.1 на Mac:** в исходном Unity `6000.3.29f1` открыть существующую сцену `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; выполнить из `tools/mac-island39-server` read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata `buildings-Island 39.json`, `resources-Island 39.json`, `drops-Island 39.json` и однозначно выбранного station profile, а также подтвердить отдельную полную проверенную копию. Оригиналы и `.bak` не менять; inventory, секреты и ключи не передавать. Затем продолжить P0.1 реализацией и проверкой Dedicated bootstrap по подтверждённым сцене/форматам.

## 2026-12-17 — Перепроверка доступной реализации прямого P0 (HEAD `8fbbf39`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD 8fbbf39`, исходное рабочее дерево чистое. Прослежены текущие `SandboxNetwork` startup/admission/initial sync/heartbeat, server-side account binding, профильная сериализация `PlayerInventory`, меню auth/server catalog, backend CAS endpoints, legacy audit/migration и Mac wrappers.
- [x] Подтверждено по исходникам: после ticket consume account UUID сохраняется только в памяти для client ID и проверки игровых сообщений; Unity GET/PUT `/internal/v2/player/{player_id}` не вызывает и account-owned профиль не восстанавливает/сохраняет. `RequestedMode == 1` всё ещё ожидает локальный `PlayerInventory.HostProfileReady`; `OpenSession(true)` включает ticket admission при конфигурации, но запускает `StartHost()`. Dedicated `StartServer()` и server-owned загрузка/запись четырёх CAS snapshots плюс станций не подключены.
- [x] Повторно проверены доступные соседние блоки P0.2–P0.4: сетевое меню требует авторизованную сессию до каталога; каталог использует короткоживущий heartbeat статус игрового процесса и endpoint API, мобильный пользователь не вводит игровой IP; ошибки/повтор и Safe Area реализованы. Отдельной независимой незавершённой исправимой правки в этих проверенных путях не найдено.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: не установлены зависимости Persistence API), итог `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Checkout содержит только `IslandSurvival/Assets/Scenes/SampleScene.unity`; Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Исходная `Island 39`, её Editor-аудит, публичный CA status, read-only метаданные Mac saves/station profile и подтверждение отдельной полной проверенной копии недоступны. Без фактического подтверждения сцены и выбранного station profile нельзя безопасно подключить серверное восстановление и сохранить мир без риска перезаписи или потери данных. Unity/C# compilation, Editor self-checks, PostgreSQL/HTTPS runtime, Dedicated build/launchd и two-device acceptance не проводились.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Код, сцены, `.meta`, saves, `.bak`, AGENTS/CI/CD и настройки Git не изменялись. Обновлена только status-запись ROADMAP и данный журнал.

**Следующий точный шаг P0.1 на Mac:** открыть оригинальный Unity `6000.3.29f1` проект с существующей сценой `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены и Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas, только статус публичного CA, read-only отчёт `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server` с validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, а также подтверждение отдельной полной проверенной копии. Не передавать inventory/секреты/ключи и не менять originals/`.bak`. После получения входов подключить Dedicated `StartServer`, server-owned four-snapshot/station CAS lifecycle, migration, account-owned player lifecycle и heartbeat; затем выполнить Mac build/launchd и двухустройственную приёмку.
## 2026-12-17 — Перепроверка доступной реализации прямого P0 (HEAD `3f4fc3a`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD 3f4fc3a`, исходное рабочее дерево чистое. Прослежены создание сетевого корня и компоненты сцены, `SandboxNetwork.StartSession/OpenSession/Connect`, ticket admission, four-snapshot initial sync, загрузчики shared world и хранение станций в `PlayerInventory`, MainMenu authorization/catalog, backend CAS endpoints и Mac deployment scaffolding.
- [x] Подтверждено по исходникам: режим `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и готовность локальных загрузчиков, `OpenSession(true)` вызывает `StartHost()`. Server-owned CAS загрузка/сохранение snapshots и станций, account-owned Unity profile lifecycle и Dedicated `StartServer()` не подключены. Переключение вызова на `StartServer()` без этих источников данных и без проверки настоящей сцены не является безопасной реализацией.
- [x] Повторно просмотрены P0.2–P0.4: вход/проверка сессии происходят до каталога; каталог использует игровой heartbeat status/advertised endpoint; защищённый сетевой путь получает адрес из конфигурации каталога, не из пользовательского IP-поля; startup timeout/error/retry и Safe Area реализованы. Отдельной независимой незавершённой исправимой правки в просмотренных путях не выявлено.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), завершилось `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py` и `bash -n tools/mac-island39-server/*.sh` завершились с кодом 0.
- [ ] В checkout только `IslandSurvival/Assets/Scenes/SampleScene.unity`; Unity, UnityEditor, `dotnet`, `csc`, `mcs` недоступны. Оригинальная `Island 39`, Editor-аудит её иерархии, read-only метаданные Mac saves/station profile, публичный CA status и подтверждение отдельной полной проверенной копии не предоставлены. Unity/C# compilation, Editor self-checks, PostgreSQL/HTTPS runtime, Dedicated build/runtime/launchd и два мобильных клиента не проверялись.
- [ ] P0 остаётся открытым, `.priority-task-done` не создан; commit/push не выполнялись. Исходники игры, сцены, `.meta`, saves, `.bak`, AGENTS/CI/CD и настройки Git не изменялись. Обновлены только status в ROADMAP и этот журнал.

**Точный следующий шаг на Mac:** открыть исходный Unity `6000.3.29f1` проект с существующей `Island 39`, включить её единственной в Build Settings, запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak`, не передавать inventory/секреты/ключи. После этих входов реализовать проверенный Dedicated bootstrap и CAS источники мира/станций; затем Mac build/launchd/two-device acceptance.
# 2026-12-17 — Перепроверка доступных P0-работ

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, исходники и недавняя Git-история; подтверждены `feature/unity-migration`, `HEAD 8e17b79` и чистое исходное рабочее дерево. Изучены `MainMenu` auth/session/catalog/connect, `SandboxNetwork` start/admission/initial sync/heartbeat, загрузка мира/ресурсов/drops/станций и account profile API, legacy audit/migration и Mac wrappers.
- [x] Подтвержден критический P0.1 разрыв: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady`, использует профильный путь и запускает `StartHost()`. Dedicated `StartServer()` и server-owned CAS bootstrap четырёх shared snapshots/stations, их сохранение и account-owned profile lifecycle в Unity не подключены. Переключение одного вызова на `StartServer()` без этих источников данных и настоящей сцены может создать пустое состояние и затереть существующий прогресс.
- [x] Повторно проверены доступные независимые P0.2–P0.4 составляющие: авторизация/session check до игрового каталога; игровой heartbeat и status; адрес каталога из конфигурации, game ticket server-side admission; profile/world CAS API и legacy import; клиентские timeout/error/retry и Safe Area; Mac launchd fail-closed wrapper. Из исходников и имеющихся контрактов в этих участках отдельное безопасное дефектное исправление не выявлено. Checkout содержит только `SampleScene`, нет настоящей `Island 39`, отчёта Editor-аудита, Mac metadata saves/station profile, публичного CA status и подтверждения отдельной полной проверенной копии. Unity/C# компиляторы и Mac недоступны.
- [x] `python3 -m unittest discover -s tests -v` — 110 passed, 1 skipped (`test_game_admission_api`: требования Persistence API отсутствуют), завершилось `OK (skipped=1)`. Suite использует контрактные/fake-DB проверки и временные файлы; она не подтверждает API/PostgreSQL/TLS production runtime.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` завершились с кодом 0.
- [ ] Не выполнялись Unity/C# compilation, Editor self-checks, HTTPS/PostgreSQL integration, реальная миграция, Dedicated build/runtime/launchd и два мобильных клиента. Mac saves, сцены и `.bak` не читались и не изменялись. `.priority-task-done`, commit и push не создавались.
- [x] Обновлены актуальный статус `ROADMAP.md` и этот журнал. AGENTS.md, CI/CD, Git-настройки, game source, сцены, `.meta`, saves и `.bak` не изменялись.

**Точная следующая задача P0.1 на Mac:** в исходном проекте Unity `6000.3.29f1` открыть существующую `Island 39`; включить её единственной в Build Settings; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не передавать inventory/секреты/ключи и не менять originals/`.bak`. После получения входов подключить Dedicated lifecycle, server-owned CAS snapshots/stations, безопасную миграцию и account-owned profile; затем Mac build/launchd и two-device acceptance.

## 2026-12-17 — Перепроверка доступного объёма прямого P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD b531738`, исходное рабочее дерево чистое. Просмотрены Git-история, `SandboxNetwork` startup/admission/initial sync, `MainMenu`/`LocalSession`, компоненты shared snapshot/profile persistence, Editor dedicated-scene preflight и Mac deployment wrappers.
- [x] Подтверждён незавершённый P0.1: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady`, использует profile-bound legacy host loaders и `OpenSession(true)` запускает `StartHost()`. Server-owned CAS snapshot/station bootstrap/save и account-owned profile lifecycle не включены в Unity dedicated lifecycle. Без исходной `Island 39` и Mac audit выбранного station profile подключать серверную запись было бы небезопасно.
- [x] Перепроверены доступные P0.2–P0.4 auth/session/catalog/ticket admission, timeout/error/retry и Safe Area code paths; отдельной независимой безопасной правки по доступным исходникам не найдено. Результат является статическим обзором.
- [x] `python3 -m unittest discover -s tests -v`: 110 passed, 1 skipped (`test_game_admission_api`: Persistence API dependencies отсутствуют). `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `git diff --check` прошли с кодом 0. `python3 tools/validate_game_models.py`: 14 GLB и LOD ordering, 111 Unity `.meta` GUID прошли проверки.
- [ ] В окружении отсутствуют Unity, UnityEditor, `dotnet`, `csc`, `mcs`; доступна только `SampleScene`. Не проверены C# compilation, Editor scene/CA checks, PostgreSQL/HTTPS runtime, Mac Dedicated build/launchd, saves migration, сон Mac и два устройства. На Mac не обращались; сцены/saves/`.bak` не читали и не меняли.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Изменены только status записи `ROADMAP.md` и этот журнал.

**Точный следующий шаг P0.1 на Mac:** открыть оригинальный Unity `6000.3.29f1` проект с существующей `Island 39`, включить её единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем остановить игру и из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не менять originals/`.bak`, не передавать inventory/секреты/ключи. После этих входов продолжить Dedicated lifecycle/CAS интеграцию и проверки P0 на Mac.

# 2026-12-17 — P0.1: валидация drop-снимков перед миграцией мира

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD 42ea41e`, исходное рабочее дерево было чистым. Проверены реальные требования `DropPersistence.ValidId/ValidStack`, сериализуемые поля `DroppedItem`, API CAS в `persistence/world_snapshots.py`, legacy audit/migration и существующие contract tests.
- [x] Исправлен дефект целостности P0.1: API, read-only аудит и миграционный dry-run теперь отвергают drop ID не в формате Unity Guid `N`, нулевой GUID, невалидные `ResourceKind`, count вне 1–1000, expiry вне положительного Int64, durability вне Int32 и координаты позиции вне конечного диапазона Unity float. Раньше API и migration tool принимали такие записи, а `DropPersistence` пропускал их при восстановлении, что могло скрыть/потерять предметы после миграции.
- [x] Добавлены тесты отказа до DB write и до создания backup; обновлены фиктивные snapshots с Unity-совместимыми записями. Изменены `persistence/world_snapshots.py`, `tools/mac-island39-server/audit-legacy-saves.py`, `tools/mac-island39-server/migrate-legacy-world.py` и соответствующие тесты. Настоящие saves, сцены, `.meta`, AGENTS/CI/CD и Git настройки не изменялись.
- [x] Целевые тесты API/audit/migration: 35 passed. Полная `python3 -m unittest discover -s tests -v`: 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), итог `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Это тестирование API контрактов с fake DB и временными fixtures. Unity/C# compilation, Editor scene/CA checks, PostgreSQL/HTTPS runtime, реальная Mac migration, Dedicated Player/build/launchd и два мобильных устройства не проверялись. На Mac не обращались; оригиналы и `.bak` не читались и не менялись.
- [ ] P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. Dedicated lifecycle по-прежнему не подключён: `RequestedMode == 1` использует локальный профиль и `StartHost()`. Server-owned четыре snapshot/station CAS lifecycle, account-owned profile lifecycle и heartbeat Unity требуют продолжения после Mac scene/save audit. Checkout содержит только `SampleScene`; исходная `Island 39`, данные аудита saves/station profile, публичный CA status и подтверждение отдельной полной проверенной копии отсутствуют.

**Следующий шаг на Mac, P0.1:** остановить игру; в Unity `6000.3.29f1` открыть оригинальную `Island 39`, включить её единственной в Build Settings, запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только schema/validity/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не передавать инвентарь/токены/секреты/ключи и не менять originals/`.bak`. При чистом отчёте выполнить dry-run мигратора с явным профилем и новым внешним backup-dir; apply не запускать до проверок сцены и backup. После получения результатов реализовать/подключить Dedicated `StartServer` bootstrap с server-owned snapshots/stations, account profile lifecycle и heartbeat, затем выполнить Mac build/launchd/two-device acceptance.
# 2026-12-17 — P0: точность heartbeat и проверка доступных путей

- [x] Сверены `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, ветка и исходники. Ветка `feature/unity-migration`; начальное рабочее дерево было чистым.
- [x] В `SandboxNetwork` исправлено число игроков в status heartbeat: Dedicated server не считается игроком по собственному local client ID, а `StartHost` сохраняет подсчёт хоста как игрока. В имеющийся Editor контракт `CheckGameServerHeartbeatSerialization` добавлены проверки null/empty, только server ID, удалённых клиентов Dedicated и локального host-player. Это не включает `StartServer` lifecycle.
- [x] Доступные проверки завершились: `python3 -m unittest discover -s tests -v` — 112 passed, 1 skipped (`test_game_admission_api`: Persistence API dependencies отсутствуют), `OK`; `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`; `bash -n tools/mac-island39-server/*.sh`; `python3 tools/validate_game_models.py` — 14 GLB, 4 LOD-ряда и 111 GUID прошли; `git diff --check`.
- [ ] C# compilation и запуск Editor-контракта не выполнялись: Unity/UnityEditor и C#-компиляторы отсутствуют. Исходная `Island 39` отсутствует (в Assets/Scenes только `SampleScene`). Не доступны Mac scene audit, metadata audit snapshots/station profile, публичный CA status и подтверждение проверенной отдельной копии. Не проверены PostgreSQL/HTTPS runtime, миграция, Dedicated build/runtime/launchd и два устройства.
- [x] Оригинальные сцены, saves, `.bak`, AGENTS.md, CI/CD, Git-настройки не изменялись. `.priority-task-done`, commit и push не создавались.

**Точная следующая задача P0.1 на Mac:** открыть оригинальный проект Unity `6000.3.29f1` и существующую `Island 39`; оставить её единственной включённой сценой Build Settings; выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не передавать inventory/секреты/ключи и не менять originals/`.bak`. После получения входов подключить Dedicated lifecycle/CAS и account profile; затем выполнить Mac build/launchd/two-device acceptance.

# 2026-12-17 — Перепроверка доступной работы P0

- [x] Повторно изучены инструкции, актуальные исходники и история Git; ветка `feature/unity-migration`, `HEAD a0a51b7`, исходное рабочее дерево чистое.
- [x] Подтверждён открытый P0.1: `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Dedicated `StartServer()` с server-owned загрузкой/записью четырёх snapshot и станций и account-owned profile lifecycle Unity не интегрирован. Checkout содержит только `SampleScene`; исходная `Island 39`, её Console audit, read-only audit metadata Mac saves/station profile, публичный CA status и подтверждение отдельной полной проверенной копии отсутствуют. Не переключать одиночный вызов на `StartServer()` без этих входов.
- [x] Перепроверены доступные P0.2–P0.4: registration/login/session validation до списка, single-use game-ticket admission, gameplay heartbeat и configured endpoint, timeout/error/retry/Safe Area и fail-closed Mac wrappers. Нового независимого исправимого дефекта не найдено. Убедились, что middleware защищает `/internal/v2/` HTTPS до route handlers; добавлены конкретные world snapshot URLs в route cases `tests/test_https_proxy.py`.
- [x] `python3 -m unittest discover -s tests -v`: 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`. После расширения route cases `python3 -m unittest tests.test_https_proxy -v`: 6 passed.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/runtime/launchd, проверка сна Mac и два устройства. Сцены/saves/`.bak` не читались и не менялись.
- [x] Изменён `tests/test_https_proxy.py` и обновлены этот журнал и `ROADMAP.md`. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. AGENTS.md, CI/CD, Git-настройки и игровые исходники не менялись.

**Следующий точный шаг P0.1 на Mac:** открыть исходный Unity `6000.3.29f1` проект с существующей `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Остановить игру; запустить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только schema/validity/revision/count/backup metadata трёх shared snapshots и выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После этих входов продолжить Dedicated lifecycle/CAS/account profile, затем Mac build/launchd/two-device acceptance.
# 2026-12-17 — Перепроверка доступного объёма прямого P0 (HEAD `b933b28`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD b933b28`, рабочее дерево исходно чистое. Просмотрены Git-история и реальные исходники `SandboxNetwork`, `PlayerInventory`, Main Menu, API admission/profile/world CAS, legacy audit/migration и Mac launchd wrappers.
- [x] Подтверждён открытый P0.1: `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady`, использует profile-bound локальные loaders и `OpenSession(true)` вызывает `StartHost()`. Server-owned четыре snapshot/station CAS lifecycle, безопасная legacy migration и account-owned Unity profile lifecycle не подключены. Смена только `StartHost()` на `StartServer()` обойдёт необходимость загрузить и проверить существующее Island 39, поэтому без исходной сцены, выбранного station profile и audit/backup подтверждения такую запись не включать.
- [x] Перепроверены доступные P0.2–P0.4: registration/login/session check до каталога; one-time game-ticket server admission; heartbeat/game-server endpoint; retry/timeout/error и Safe Area; Mac config/launchd gate. Исправлен независимый P0.1 preflight дефект в `IslandSurvival/Assets/_Game/Editor/DedicatedServerBuildPreflight.cs`: scene preflight теперь отклоняет любую дополнительную включённую сцену, а Editor contract self-check проверяет допустимый набор и отказ при включённом `SampleScene`. Checkout содержит только `SampleScene`; оригинальная сцена, CA status, read-only metadata Mac saves/station profile и подтверждение отдельной полной проверенной копии отсутствуют.
- [x] `python3 -m unittest discover -s tests -v`: 113 tests, 112 passed, 1 skipped (`test_game_admission_api`: Persistence API requirements не установлены), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 ряда LOD, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/runtime/launchd, проверка сна Mac и два устройства. Mac saves, сцены и `.bak` не читались и не менялись; Python tests не подтверждают runtime интеграцию.
- [x] Изменён Editor preflight C# и обновлены этот журнал и `ROADMAP.md`. Unity/C# compilation и новый Editor self-check не запускались: Unity/компиляторы отсутствуют. API, tools, сцены, `.meta`, AGENTS.md, CI/CD и Git settings не менялись; P0 остаётся открытым, `.priority-task-done`, commit и push не создавались.

**Точная следующая задача P0.1 на Mac:** в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не изменять originals/`.bak`, не передавать inventory/секреты/ключи. После этих входов продолжить server-owned Dedicated lifecycle/CAS, legacy migration и account-owned profile; затем Mac build/launchd/two-device acceptance.

# 2026-12-17 — Перепроверка доступной работы прямого P0 (HEAD `3551424`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены ветка, исходники и недавняя история. Ветка `feature/unity-migration`, checkout исходно чистый.
- [x] Прослежены реальные вызовы `MainMenu` (register/login/session/list/ticket/scene launch), `LocalSession`, `SandboxNetwork` (режимы 0/1/2, local snapshot loaders, initial sync, client timeout/retry, ticket admission и heartbeat), Editor preflight, API snapshot/admission/profile и Mac launch wrappers. Нового независимого исправимого дефекта в доступных P0.2–P0.4 путях не выявлено.
- [x] Подтверждён открытый P0.1: для `RequestedMode == 1` требуется локальный `PlayerInventory.HostProfileReady`; `OpenSession(true)` запускает `StartHost()`. Server-owned Dedicated `StartServer()` bootstrap и интеграция CAS мира/станций/account-owned профилей отсутствуют. Не переключать текущий путь на `StartServer()` отдельно от загрузки и проверки исходного мира.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` завершились успешно.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; в checkout есть только `SampleScene`, нет исходной `Island 39`. Не выполнялись C# compilation, Editor self-checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/launchd, проверка сна Mac и два устройства. Mac saves, `.bak`, сцены и CA не читались и не менялись.
- [x] Обновлены текущий статус в `ROADMAP.md` и эта запись. Код не изменён: доступные сетевые UI/API пути уже имеют проверяемые контракты, а безопасное подключение Dedicated persistence требует Mac scene/save audit. `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD и Git settings не менялись.

**Точная следующая задача P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` проекте открыть существующую `Island 39`, оставить её единственной включённой сценой в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; сообщить только schema/validity/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/секреты/ключи. По результатам продолжить P0.1 Dedicated server-owned bootstrap/CAS, account-profile lifecycle, затем Mac build/launchd и two-device acceptance.

# 2026-12-17 — Перепроверка текущего P0 (HEAD `9f1f3e4`)

- [x] Прочитаны инструкции, roadmap, журнал, Git-история и реальные Unity/Persistence/Mac wrapper цепочки на `feature/unity-migration`; дерево до работы было чистым.
- [x] Прослежены режимы `SandboxNetwork`, загрузка четырёх частей мира и станций через `PlayerInventory`/`HouseBuilder`/`ResourcePersistence`/`DropPersistence`, initial sync и ticket admission, auth/catalog/heartbeat, server-world/profile CAS API, legacy migration и launchd preflight. P0.1 по-прежнему не имеет Dedicated `StartServer()` и server-owned world/profile lifecycle. Подключать запуск к существующим локальным loaders без исходной сцены, проверенного аудита сохранений и выбранного station profile небезопасно. В повторно просмотренных P0.2–P0.4 путях нового самостоятельного исправимого дефекта не найдено.
- [x] `python3 -m unittest discover -s tests -v`: 113 tests, 112 passed, 1 skipped (`test_game_admission_api`: Persistence API dependencies отсутствуют), `OK (skipped=1)`.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют; в checkout только `SampleScene.unity`. Исходная `Island 39`, её Editor audit, Mac metadata audit snapshots/profile, CA status и подтверждение отдельной полной проверенной копии недоступны. Не выполнялись C# compilation, Editor self-checks, HTTPS/PostgreSQL runtime, миграция, Dedicated build/runtime/launchd, проверка сна Mac и два устройства. Mac originals/`.bak` не читались и не менялись.
- [x] Обновлён статус в `ROADMAP.md` и журнал. Код не изменён: самостоятельная интеграция Dedicated lifecycle здесь зависит от отсутствующих подтверждений исходной сцены и сохранений. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD и Git settings не менялись.

**Следующий точный шаг P0.1 на Mac:** в исходном Unity `6000.3.29f1` проекте оставить существующую `Island 39` единственной сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх shared snapshots и выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После входов реализовать и проверить Dedicated bootstrap/CAS/account profile lifecycle, затем Mac build/launchd и two-device acceptance.
# 2026-12-17 — Перепроверка доступного объёма P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout `feature/unity-migration`, `HEAD 91e3583`, рабочее дерево до правки отчётов чистое. Прослежены `SandboxNetwork` startup/initial sync/ticket admission, локальные загрузчики общего мира и станций, auth/catalog API, world/profile CAS, migration audit/tool и Mac service wrappers.
- [x] Подтверждено, что клиент initial sync требует world/resources/drops/stations, повторяет запрос недостающих snapshots и имеет startup timeout/error. При этом dedicated lifecycle не подключён: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady`, использует profile-bound loaders и `OpenSession(true)` вызывает `StartHost()`. Переход на `StartServer()` без источника подтверждённых снимков/станций опасен.
- [x] Повторно проверены P0.2–P0.4: registration/login до каталога, one-time ticket server admission, игровой heartbeat/status, retry/timeout/error и Safe Area; независимого доступного исправления без входов для P0.1 не выявлено. В этой итерации игровые исходники не менялись.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` недоступны; в checkout только `SampleScene.unity`. Оригинальная `Island 39`, её Editor audit, metadata audit Mac snapshots/выбранного station profile, CA status и подтверждение отдельной полной проверенной копии отсутствуют. Не запускались C# compilation, Editor self-checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/launchd, проверка сна Mac и два устройства. Mac saves и `.bak` не читались и не менялись.
- [x] Обновлены статус `ROADMAP.md` и этот журнал. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены и исходные данные не изменялись.

**Следующий точный шаг P0.1 на Mac:** в исходном Unity `6000.3.29f1` проекте открыть существующую `Island 39`, оставить её единственной включённой сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После получения результатов продолжить P0.1 Dedicated server-owned bootstrap/CAS/account profile lifecycle; затем Mac build/launchd/sleep/two-device acceptance.
# 2026-12-17 — Перепроверка доступной работы P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, `HEAD 5615944`. Прослежены реальные пути `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu, Persistence API, legacy migration и Mac wrappers.
- [x] Подтверждено, что P0.1 всё ещё не завершён: режим `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady` и вызывает `StartHost()`; Dedicated `StartServer()`, server-owned lifecycle четырёх shared snapshots/станций и account-owned Unity profile не подключены. Переключать сервер без источника подтверждённых снимков небезопасно.
- [x] Повторная сверка P0.2–P0.4 не выявила отдельного доступного дефекта: auth/session до списка, одноразовый admission ticket, game-server heartbeat/status, client initial sync retry/timeout/error и Safe Area имеют связанные реализации и проверки. В этой итерации игровых исходников не менялось.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов обнаружено, 112 passed, 1 skipped (`test_game_admission_api`: не установлены требования Persistence API), `OK (skipped=1)`.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` завершились успешно.
- [ ] Нет Unity/UnityEditor, `dotnet`, `csc`, `mcs`; checkout содержит только `SampleScene.unity`. Не выполнялись C# compilation, Editor audit/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated build/runtime/launchd, проверка сна Mac и тест на двух устройствах. Исходная `Island 39` и Mac saves/`.bak` не читались и не менялись.
- [x] Обновлены этот журнал и статус P0 в `ROADMAP.md`. Код не менялся, поскольку оставшиеся связанные серверные изменения зависят от недостающих Mac scene/save audit, а P0.2–P0.4 повторно проверены. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD и Git settings не менялись.

**Следующий точный шаг P0.1 на Mac:** в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, оставить её единственной сценой Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`; передать путь сцены, Console audit сетевой иерархии и только CA status. Остановить игру и выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. Затем подключить Dedicated server-owned bootstrap/CAS/account profile и продолжить приёмку P0 на Mac.
# 2026-12-17 — Перепроверка доступной работы прямого P0 (HEAD `f72d0c7`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, проверены ветка, актуальные исходники и недавняя Git-история. Ветка `feature/unity-migration`, checkout до отчётных правок чистый.
- [x] Прослежены реальные вызовы `MainMenu`/`LocalSession` (регистрация, вход, session check, каталог, ticket, переход в сцену), `SandboxNetwork` (режимы 0/1/2, profile-gated `StartHost()`, четыре клиентских initial snapshots, timeout/retry, admission и heartbeat), Unity loaders, Persistence API CAS и Mac migration/launch wrappers. P0.2–P0.4 повторно проверены; нового доступного независимого дефекта не выявлено.
- [x] Подтверждена незавершённость P0.1: Dedicated `StartServer()` и server-owned lifecycle shared world/stations/account profiles отсутствуют. Исходная `Island 39`, её Editor audit, metadata audit Mac snapshots/выбранного station profile, CA status и подтверждение отдельной полной проверенной копии на VPS недоступны; checkout содержит только `SampleScene.unity`. Оригинальные Mac saves и `.bak` не читались и не менялись. Переключать `StartHost()` без проверки сцены/снимков небезопасно.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: требования Persistence API не установлены), `OK (skipped=1)`.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` завершились с кодом 0; валидатор сообщил 14 GLB, правильный LOD порядок для четырёх модельных рядов и 111 уникальных `.meta` GUID.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, миграция, Dedicated Mac build/runtime/launchd, sleep prevention и проверка двух устройств. Проведённые Python проверки не являются Unity/runtime интеграционной проверкой.
- [x] Обновлён статус в `ROADMAP.md` и этот журнал. Игровой код в этой итерации не менялся: доступные P0.2–P0.4 пути проверены, а связанная Dedicated реализация требует отсутствующие Mac scene/save inputs. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались. `AGENTS.md`, CI/CD, Git settings, сцены и `.meta` не изменялись.

**Точная следующая задача P0.1 на Mac:** в исходном Unity `6000.3.29f1` проекте открыть существующую `Island 39`, включить её единственной сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/секреты/ключи. После результатов продолжить P0.1 Dedicated bootstrap/CAS/account profile lifecycle, затем Mac build/launchd/sleep и двухустройственную приёмку.
# 2026-12-17 — Перепроверка доступной работы прямого P0 (HEAD `79b9d8a`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, проверены ветка, дерево и история. Работа ведётся в `feature/unity-migration`; дерево было чистым до этой записи.
- [x] Повторно прослежены фактические вызовы `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, MainMenu, Persistence API, Mac migration audit и launchd wrappers. P0.1 по-прежнему не подключён: `RequestedMode == 1` ожидает локальный профиль и вызывает `StartHost()`; Dedicated `StartServer()` и server-owned snapshots/stations/account-profile lifecycle отсутствуют. Отдельные доступные пути P0.2–P0.4 повторно сверены, новый независимый дефект не найден.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] В окружении не обнаружены Unity, UnityEditor, `dotnet`, `csc`, `mcs`; в checkout только `SampleScene.unity`. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, миграция реальных saves, Dedicated Mac build/runtime/launchd, проверка сна или два устройства. Исходные сцена, Mac saves и `.bak` не читались и не менялись.
- [x] Обновлены статус P0 в `ROADMAP.md` и эта запись. Игровые исходники не менялись: интеграция Dedicated зависит от отсутствующих оригинальной сцены и подтверждённых снимков; оставшиеся доступные части P0 повторно проверены. `.priority-task-done`, commit и push не создавались; `AGENTS.md`, CI/CD и Git settings не менялись.

**Точный следующий шаг P0.1 на Mac:** в оригинальном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Остановить игру; из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После входов продолжить Dedicated bootstrap/CAS/account profile lifecycle и затем Mac build/launchd/sleep/two-device acceptance. P0 остаётся открытым, `.priority-task-done` отсутствует.

# 2026-12-17 — Перепроверка доступных работ прямого P0 (HEAD `f37cebb`)

# 2026-12-17 — Перепроверка доступной работы прямого P0 (HEAD `c861f5e`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; проверены checkout, ветка, история и актуальные вызовы Unity/Persistence/Mac tooling. Ветка `feature/unity-migration`, checkout был чистым до этой записи.
- [x] Прослежены `MainMenu` (register/login/session/catalog/ticket), `SandboxNetwork` (режимы 0/1/2, profile-gated `StartHost()`, четыре клиентских initial snapshots, admission, dedicated heartbeat), `PlayerInventory`/`HouseBuilder`/`ResourcePersistence`/`DropPersistence`, CAS API, legacy audit/migration и Mac wrappers. Повторная сверка P0.2–P0.4 не выявила нового независимого дефекта, который можно исправить отдельно от отсутствующего Dedicated lifecycle.
- [x] Подтверждена незавершённость P0.1: нет Dedicated `StartServer()` и server-owned lifecycle snapshots/станций/account profiles; `RequestedMode == 1` ожидает локальный профиль и вызывает `StartHost()`. Build Settings в checkout содержит только `SampleScene`, нет исходной `Island 39` и CA. Не обнаружены Unity/UnityEditor, `dotnet`, `csc`, `mcs`; Mac scene audit, read-only audit snapshots/station profile, CA status и подтверждение отдельной полной проверенной копии отсутствуют. Исходные Mac saves и `.bak` не читались и не менялись. Переключение старта/записи мира до проверки реальных сцены и сохранений небезопасно.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: требования Persistence API отсутствуют), `OK (skipped=1)`.
- [x] `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/runtime/launchd, проверка сна Mac и проверка двух устройств. Статические и Python-проверки не являются Unity runtime-приёмкой.
- [x] Обновлены текущий статус в `ROADMAP.md` и этот журнал. Код не изменён: доступные части P0 проверены, а интеграция Dedicated lifecycle безопасно зависит от недостающих Mac scene/save audit. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta` и saves не изменялись.

**Следующая точная задача P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/секреты/ключи. После результатов продолжить server-owned Dedicated bootstrap/CAS/account-profile lifecycle; далее выполнить Mac build/launchd/sleep/two-device acceptance.

# 2026-12-17 — Перепроверка прямого P0 (HEAD `dbe84af`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; checkout на `feature/unity-migration`, исходное дерево чистое. Прослежены реальные пути `MainMenu`/`LocalSession`, `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, Persistence API, legacy audit/migration и Mac launchd wrappers.
- [x] P0.2–P0.4 и доступные инструменты P0.1 повторно сверены: auth/session до каталога и ticket; список использует heartbeat игрового сервера; клиент получает четыре initial snapshots с retry/timeout; UI имеет Safe Area/layout checks; legacy audit/migration проверяют схему/источники/revisions и fail closed; обёртки Mac защищают конфигурацию/ключ и требуют готовый Dedicated bootstrap. Нового независимого исправимого дефекта в доступных путях не выявлено.
- [x] Подтверждён главный блокер P0.1: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и вызывает `StartHost()`; Dedicated `StartServer()` и server-owned lifecycle shared snapshots/stations/account profiles отсутствуют. В checkout только `SampleScene.unity`; оригинальная `Island 39`, Unity/Editor/C# compiler, Mac scene/CA audit, read-only audit исходных snapshots и выбранного station profile и подтверждение полной внешней проверенной копии недоступны. Оригинальные Mac saves и `.bak` не читались и не менялись. Переключать запуск/запись без подтверждения мира небезопасно.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`, зависимости Persistence API отсутствуют), `OK (skipped=1)`. `py_compile`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID) и `git diff --check` прошли.
- [ ] Не выполнялись C# compilation, Unity Editor/runtime, HTTPS/PostgreSQL API integration, реальная миграция, Mac Dedicated build/runtime/launchd, проверка предотвращения сна или два устройства. Python/static checks не подтверждают Unity runtime. Зависимости FastAPI/Pydantic/psycopg/httpx/uvicorn в окружении отсутствуют.
- [x] Игровые исходники не менялись: доступные независимые части P0 проверены, а интеграция Dedicated lifecycle зависит от отсутствующих входов Mac; внесён только отчёт статуса в ROADMAP и этот журнал. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta` и saves не менялись.

**Следующий точный шаг P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть исходную `Island 39`, включить её единственной в Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA/status. Затем из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх snapshots и однозначно выбранного station profile, подтвердить отдельную полную проверенную копию originals и `.bak`. Не менять источники и не передавать inventory/токены/секреты/закрытые ключи. После результатов реализовать Dedicated bootstrap/CAS/account-profile lifecycle; далее выполнить Mac build/launchd/sleep и двухустройственную приёмку.

# 2026-12-17 — Перепроверка приоритета P0 (HEAD `ea94bff`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и Git-история; подтверждены `feature/unity-migration` и чистое исходное рабочее дерево. Изучены актуальные цепочки MainMenu/auth/session/catalog/ticket, `SandboxNetwork`, четыре загрузчика/сохранителя, Persistence CAS/status/admission, Mac migration audit/tool и launchd wrappers.
- [x] Перепроверены доступные подзадачи P0.2–P0.4: каталог использует свежий Dedicated heartbeat; авторизация и билет стоят до сетевого перехода; four-snapshot client sync имеет retry/timeout; русские состояния и Safe Area доступны в UI. Соответствующие contract checks есть в исходниках. Нового конкретного безопасно исправимого дефекта в этих путях не найдено.
- [ ] P0.1 остаётся незавершённым: `RequestedMode == 1` зависит от `PlayerInventory.HostProfileReady` и запускает `StartHost()`; Unity Dedicated `StartServer()` и server-owned lifecycle shared world/stations/account profiles отсутствуют. Checkout содержит только `SampleScene.unity`; недоступны оригинальная сцена и Editor audit `Island 39`, metadata audit Mac snapshots и выбранного station profile, CA status и подтверждение отдельной полной проверенной копии. Оригинальные Mac saves и `.bak` не читались и не менялись. Без этих входов startup/persistence может записать неверный пустой мир.
- [x] `python3 -m unittest discover -s tests -v`: 113 tests, 112 passed, 1 skipped (`test_game_admission_api`: Persistence API requirements отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, 4 ряда LOD, 111 GUID) и `git diff --check` завершились успешно.
- [ ] В окружении не обнаружены Unity/UnityEditor, `dotnet`, `csc`, `mcs`; отсутствуют FastAPI/Pydantic/psycopg/httpx/uvicorn. Не выполнялись C# compilation, Editor audit, API/PostgreSQL runtime, миграция, Mac Dedicated build/runtime/launchd/sleep или two-device acceptance. Python/static checks не подтверждают Unity/runtime.
- [x] Обновлены текущий статус в `ROADMAP.md` и эта запись. Unity/Persistence игровые исходники не менялись: P0.2–P0.4 проверены, а доступная связанная Dedicated реализация заблокирована отсутствующими Mac scene/save audit. P0 остаётся открытым; `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD/Git settings, сцены, `.meta` и saves не менялись.

**Точный следующий шаг P0.1 на Mac:** остановить игру; открыть существующую `Island 39` в оригинальном Unity `6000.3.29f1`, включить её единственной сценой Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит сетевой иерархии и только CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata shared snapshots и однозначно выбранного station profile и подтвердить отдельную проверенную полную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После результатов продолжить Dedicated lifecycle/CAS/account-profile integration, Mac build/launchd/sleep и двухустройственную проверку.
# 2026-12-17 — Перепроверка и продолжение прямого P0 (HEAD `346174e`)

# 2026-12-17 — Актуальная проверка доступного объёма P0 (HEAD `a72fdf1`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал и свежая Git-история; проверены ветка `feature/unity-migration` и исходно чистое дерево. Прослежены меню/сессия, Unity сетевой bootstrap, профили, Persistence API, мигратор и Mac wrappers.
- [x] Перепроверены P0.2–P0.4: регистрация/вход и session validation идут перед каталогом; билет проверяет игровой сервер; каталог полагается на свежий Dedicated heartbeat; клиент получает четыре snapshots с retry/timeout; UI использует Safe Area. Независимого дефекта для безопасного отдельного исправления не найдено.
- [ ] P0.1 всё ещё не реализован: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Dedicated `StartServer()` и server-owned lifecycle общих CAS snapshots, станций и account profiles отсутствует. Checkout содержит только `SampleScene.unity`. Оригинальная `Island 39`, Editor audit сцены, read-only audit исходных Mac snapshots и выбранного station profile, статус публичного CA и подтверждение отдельной полной проверенной копии недоступны. Оригинальные saves и `.bak` не читались и не менялись; записывать или переключать мир до этих проверок небезопасно.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API), `OK (skipped=1)`. Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` (14 GLB, 4 ряда LOD, 111 GUID).
- [ ] Нет Unity/UnityEditor и `dotnet`/`csc`/`mcs`; зависимости FastAPI/Pydantic/psycopg/httpx/uvicorn отсутствуют. Не запускались C# compilation, Editor audit, API/PostgreSQL/TLS runtime, migration, Mac build/launchd/sleep или два устройства. Python/static checks не подтверждают Unity/device поведение.
- [x] Обновлена актуальная проверка `ROADMAP.md` и эта запись. Unity/Persistence игровые исходники не менялись: доступный P0.1 блок требует Mac-данных; независимых задач в P0.2–P0.4 не обнаружено. `.priority-task-done`, commit и push не создавались. Не изменялись AGENTS.md, CI/CD/Git settings, сцены, `.meta`, saves и `.bak`.

**Точный шаг для пользователя на Mac:** остановить игру; открыть исходный проект Unity `6000.3.29f1` с `Island 39`, оставить эту сцену единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию originals и `.bak`. Не менять оригиналы и не передавать inventory/токены/секреты/ключи. После этих входов продолжить Dedicated lifecycle/CAS/account-profile integration, сборку и launchd на Mac, затем проверку двух устройств. P0 остаётся открытым; маркер готовности не создан.

# 2026-12-17 — Проверка доступных P0 подзадач и блокера Dedicated (HEAD `979b9fd`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены ветка `feature/unity-migration`, HEAD `979b9fd` и исходно чистое дерево. Изучены свежая история и реальные вызовы `MainMenu`/`LocalSession`, `SandboxNetwork`, `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, API admission/status/CAS/profile, legacy audit/migration и Mac launch wrappers.
- [x] Повторно проверены независимые P0.2–P0.4: регистрация/вход и session validation перед каталогом; одноразовый admission ticket проверяется игровым сервером; состояние списка опирается на Dedicated heartbeat; четыре initial snapshots имеют retry/timeout; главное меню имеет русские auth/server flows, Safe Area и адаптивные состояния. Нового конкретного исправимого дефекта в этих путях не найдено.
- [ ] P0.1 остаётся незавершённым: `SandboxNetwork.RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Отдельный `StartServer()` и server-owned load/save lifecycle для мира, станций и account profiles не подключены. Checkout содержит только `SampleScene.unity`; нет исходной сцены `Island 39`, Editor audit её сетевой иерархии/CA, read-only audit исходных Mac snapshots и выбранного station profile, а также подтверждения отдельной полной проверенной копии. Оригинальные saves и `.bak` не читались и не менялись. Переключать startup или запись до этих входов небезопасно.
- [x] `python3 -m unittest discover -s tests -v`: 113 tests, 112 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API), `OK (skipped=1)`. Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, LOD и 111 GUID) и `git diff --check`.
- [ ] Не обнаружены Unity/UnityEditor и `dotnet`/`csc`/`mcs`; зависимости FastAPI/Pydantic/psycopg/httpx/uvicorn отсутствуют. Не выполнялись C# compilation, Editor audit, API/PostgreSQL/TLS runtime, реальная миграция, Dedicated Mac build/runtime/launchd/sleep или two-device acceptance. Python/static checks не подтверждают Unity/device поведение.
- [x] Обновлены актуальный статус `ROADMAP.md` и этот журнал. Unity/Persistence игровые исходники не менялись: основной Dedicated lifecycle заблокирован отсутствующими Mac-входами, а отдельной незавершённой доступной подзадачи P0.2–P0.4 не обнаружено. `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не менялись.

**Следующий точный шаг P0.1 на Mac:** остановить игру; открыть существующую `Island 39` в Unity `6000.3.29f1`, оставить её единственной включённой сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/пароли/ключи. После получения результатов реализовать Dedicated lifecycle/CAS/account-profile integration, затем Mac build/launchd/sleep и двухустройственную приёмку. P0 остаётся открытым, `.priority-task-done` отсутствует.

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, чистое исходное дерево и актуальный HEAD. Изучены фактические вызовы auth/catalog/ticket в `MainMenu`/`LocalSession`, режимы запуска `SandboxNetwork`, загрузчики/сохранители четырёх world-снимков и профильных станций, Persistence CAS/admission/status API, Mac audit/migration и launchd wrappers.
- [x] Перепроверены доступные пути P0.2–P0.4: сессия проверяется до каталога, подключение выдаёт одноразовый admission ticket, список использует heartbeat Dedicated-сервера, клиент запрашивает отсутствующие начальные snapshots повторно и имеет таймаут, мобильные панели используют Safe Area. Нового конкретного изолированного дефекта в этих реализованных путях не найдено.
- [ ] P0.1 остаётся незавершённым: `RequestedMode == 1` ожидает `PlayerInventory.HostProfileReady` и запускает `StartHost()`. Dedicated `StartServer()` и server-owned CAS lifecycle общих snapshots/станций/профилей не интегрирован. Оригинальная сцена `Island 39`, её Editor audit, Mac save audit и выбранный station profile, CA status и подтверждение отдельной полной проверенной копии отсутствуют. Checkout содержит только `SampleScene.unity`; saves и `.bak` не читались и не менялись. Переключать startup/write path без этих входов рискованно для исходного мира.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API), итог `OK (skipped=1)`. Успешно выполнены `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` (14 GLB, 4 ряда LOD, 111 GUID). Проверка `command -v` не нашла Unity/UnityEditor, `dotnet`, `csc`, `mcs`; модулей FastAPI/Pydantic/psycopg/httpx/uvicorn также нет. `git diff --check` выполнен.
- [ ] Не выполнялись C# compilation, Editor audit, API/PostgreSQL/TLS runtime, реальная миграция, Dedicated Mac build/runtime/launchd/sleep и проверка на двух устройствах. Python suite и статический GLB-аудит не подтверждают Unity/device поведение. Код игровых/API инструментов в этой итерации не менялся; отчётность обновлена. `.priority-task-done`, commit и push не создавались.

**Точный следующий шаг на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, запустить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, полный Console audit сетевой иерархии (без секретов) и только CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata четырёх необходимых снимков и однозначного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/пароли/ключи. После получения этих входов реализовать и проверить Dedicated lifecycle/CAS/account profile; затем Mac build/launchd/sleep и two-device acceptance. P0 остаётся открытым, маркер готовности не создавать.
# 2026-12-17 — Перепроверка текущей доступной реализации прямого P0 (HEAD `a4ed778`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, HEAD и чистое исходное дерево. Изучены свежая история и актуальные вызовы `MainMenu`/`LocalSession`, `SandboxNetwork`, профильных компонентов, Persistence API, Mac audit/migration и deployment wrappers.
- [x] Повторно проверены доступные потоки P0.2–P0.4: регистрация/вход и session validation предшествуют каталогу; ticket выдаётся перед подключением и проверяется сервером; статус берётся из heartbeat игрового процесса; четыре initial snapshots запрашиваются повторно с таймаутом; ошибки подключения возвращают понятное состояние; меню/layout использует Safe Area. Независимого конкретного исходникового дефекта, который можно безопасно исправить без входных данных Mac, не выявлено. В `tools/mac-island39-server/README.md` уже есть будущий сценарий двухклиентской приёмки.
- [ ] P0.1 не завершён: режим `RequestedMode == 1` ждёт `PlayerInventory.HostProfileReady` и запускает `StartHost()`; Unity Dedicated `StartServer()` и server-owned lifecycle shared snapshots/stations/account profiles/heartbeat не интегрированы. В checkout только `SampleScene`; отсутствуют исходная сцена `Island 39`, её Editor audit, read-only audit исходных Mac snapshots и явно выбранного station profile, CA status и подтверждение отдельной полной проверенной копии. Оригинальные Mac saves и `.bak` не читались и не менялись. Переключение server startup/write path без этих проверок может выбрать пустой или неверный мир.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`: зависимости Persistence API не установлены), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` прошли с кодом 0; валидатор проверил 14 GLB, 4 ряда LOD, 111 GUID.
- [ ] Unity, UnityEditor, `dotnet`, `csc`, `mcs` отсутствуют. Не выполнялись C# compilation, Editor scene/CA checks, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/runtime/launchd/sleep или два устройства. Статические/Python проверки не являются Unity или device acceptance.
- [x] Обновлён актуальный статус `ROADMAP.md` и эта запись. Unity/Persistence игровые исходники не менялись, поскольку доступный dedicated integration path небезопасно продолжать без сцены и аудита реальных данных; `.priority-task-done`, commit и push не создавались. Не изменялись AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak`.

**Следующий точный шаг на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile, подтвердив отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/секреты/ключи. После входов продолжить P0.1 Dedicated server-owned lifecycle/CAS/account profile, затем Mac build/launchd/sleep и two-device acceptance.

# 2026-12-17 — Перепроверка P0 и доступных проверок (HEAD `57be83d`)

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, свежая история и исходники; ветка `feature/unity-migration`, исходное рабочее дерево чистое. Прослежены меню/сессия, `SandboxNetwork`, профильные компоненты и API авторизации, статуса, snapshots и profiles, migration tooling и Mac wrappers.
- [x] Повторная сверка P0.2–P0.4 не обнаружила независимого исправимого дефекта. Auth/ticket, heartbeat-backed каталог, четыре начальных snapshot с retry/timeout и mobile Safe Area уже имеют исходную реализацию и контрактные проверки.
- [ ] P0.1 заблокирован входными данными Mac: `RequestedMode == 1` по-прежнему зависит от host profile и `StartHost()`; Unity Dedicated `StartServer()` и server-owned CAS lifecycle не интегрированы. В checkout есть только `SampleScene.unity`. Исходная `Island 39`, её Editor audit, metadata audit исходных saves/выбранной station profile, CA status и подтверждение отдельной полной проверенной копии недоступны. Saves/`.bak` не читались и не менялись; менять запуск или писать shared world без проверки сцены и снимков небезопасно. В P0.2–P0.4 других независимых задач не найдено.
- [x] `python3 -m unittest discover -s tests -v`: 113 тестов, 112 passed, 1 skipped (`test_game_admission_api`, отсутствуют зависимости Persistence API), `OK (skipped=1)`. Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh` и `python3 tools/validate_game_models.py` (14 GLB, 4 LOD ряда, 111 GUID).
- [ ] Нет Unity/UnityEditor и C# compiler (`dotnet`, `csc`, `mcs`); нет runtime-зависимостей FastAPI/Pydantic/psycopg/httpx/uvicorn. Не выполнялись C# compilation, Editor audit, API/PostgreSQL/TLS runtime, реальная миграция, Mac Dedicated build/runtime/launchd/sleep или два устройства. Успешные Python/static проверки не подтверждают Unity/device поведение.
- [x] Обновлены актуальный статус `ROADMAP.md` и этот журнал. Игровые исходники не менялись, поскольку для безопасной интеграции отсутствуют необходимые данные сцены и legacy-миров. `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не менялись.

**Точный следующий шаг P0.1 на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть исходную `Island 39`, включить её единственной сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Затем из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх world snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/токены/секреты/ключи. Получив входы, продолжить Dedicated lifecycle/CAS/account profile; после интеграции выполнить Mac build/launchd/sleep и two-device acceptance.

# 2026-12-17 — P0.1: валидация общих снимков станций по Unity loader

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`; подтверждены `feature/unity-migration`, исходно чистое дерево и фактические контракты `PlayerInventory.NetworkStations`, `ApplyNetworkStations`/`StationIndex`, server snapshot API, read-only audit и legacy migration tool.
- [x] Исправлен доступный дефект целостности P0.1: shared snapshot API, Mac audit и мигратор теперь проверяют допустимые `ResourceKind` станций (ResearchTable, WeaponForge, WoodenStorage, ClaimCore, Furnace), конечные и ограниченные Unity Vector3/yaw после float32-преобразования, и уникальность station reconciliation key после округления до двух знаков. API также требует все 11 boolean capability flags, сериализуемые `PlayerInventory.NetworkStations`; отсутствующие flags ранее молча выключали возможности у клиентов. Мигратор записывает эти flags в imported station snapshot.
- [x] Read-only аудит отмечает неподдерживаемый/повторный station record невалидным и продолжает выводить только метаданные и ошибки схемы; исходные значения станций/инвентаря не печатаются. Мигратор отказывает до создания резервной копии при невалидных данных. Оригинальные Mac saves и `.bak` не доступны, не читались и не менялись.
- [x] Добавлены регрессионные проверки API, migration tool и audit, включая invalid enum, NaN/Infinity, превышение диапазона, совпадение ключей после Unity округления, обязательные capability flags и отсутствие создания backup при ошибке.
- [x] `python3 -m unittest discover -s tests -q`: 116 tests, 115 passed, 1 skipped (`test_game_admission_api`: Persistence API dependencies отсутствуют), `OK (skipped=1)`. `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, LOD ordering, 111 GUID) и `git diff --check` завершились с кодом 0.
- [ ] Unity Editor/C# compilation и runtime, API/PostgreSQL/TLS integration, Editor scene/CA audit, реальный migration apply, Mac Dedicated build/launchd/sleep и двухустройственная приёмка не запускались: нет Unity/C# toolchain и входных данных/доступа Mac. Python tests используют фиктивные данные/БД и не подтверждают Unity/device поведение.
- [x] Обновлены текущий статус ROADMAP и этот журнал. P0.1 остаётся открытым: `SandboxNetwork.RequestedMode == 1` по-прежнему запускает `StartHost()` после локального профиля; Dedicated `StartServer()` и server-owned shared snapshot/account profile lifecycle не интегрированы. `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не менялись.

**Следующий точный шаг на Mac:** остановить игру; открыть существующую `Island 39` в Unity `6000.3.29f1`, оставить её единственной включённой сценой Build Settings и выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console-аудит `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Затем из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; сообщить только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию. Не менять originals/`.bak` и не передавать inventory/секреты/ключи. После получения результатов продолжить Dedicated lifecycle/CAS/account profile integration, затем Mac build/launchd/sleep и двухустройственную приёмку.
# 2026-12-17 — Перепроверка доступной работы прямого P0

- [x] Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, Git-история; подтверждены `feature/unity-migration`, HEAD `8e62c68` и чистое исходное рабочее дерево.
- [x] Повторно прослежены реальные цепочки `SandboxNetwork` (режимы 0/1/2, profile-gated `StartHost`, admission ticket, binding account ID, initial sync и heartbeat), `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`, persistence CAS API, legacy audit/migration и Mac wrappers. P0.2–P0.4 уже имеют auth/session/catalog/ticket, heartbeat status, четыре initial snapshots с retry/timeout, русские состояния и Safe Area; отдельного нового исправимого дефекта не найдено.
- [ ] P0.1 не завершён: Dedicated `StartServer()` и server-owned shared world/station/account-profile lifecycle отсутствуют. В checkout только `SampleScene`; исходная `Island 39` и CA, scene/CA Editor audit, metadata audit исходных Mac snapshots и выбранного station profile, а также подтверждение отдельной полной проверенной копии недоступны. Saves/`.bak` не читались и не менялись. Переключение старта/записи мира до проверки сцены и снимков небезопасно.
- [x] `python3 -m unittest discover -s tests -q`: 116 tests, 1 skipped, `OK (skipped=1)`. Успешны `python3 -m py_compile persistence/*.py tests/*.py tools/mac-island39-server/*.py tools/validate_game_models.py`, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, LOD ordering, 111 GUID) и `git diff --check`.
- [ ] Проверка доступности инструментов: отсутствуют Unity/UnityEditor и `dotnet`, `csc`, `mcs`. Не выполнялись C# compilation, Editor scene/CA audit, HTTPS/PostgreSQL runtime, реальная миграция, Dedicated Mac build/runtime/launchd/sleep и двухустройственная приёмка. Python/static checks не подтверждают Unity/device поведение.
- [x] Обновлён актуальный статус `ROADMAP.md` и этот журнал. P0 остаётся открытым, `.priority-task-done`, commit и push не создавались; AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не изменялись.

**Точный следующий шаг на Mac:** остановить игру; в исходном Unity `6000.3.29f1` открыть существующую `Island 39`, включить её единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только публичный CA status. Затем выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"` из `tools/mac-island39-server`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию originals/`.bak`. Не менять источники и не передавать inventory/токены/секреты/ключи. После получения результатов продолжить P0.1 Dedicated/CAS/profile lifecycle, затем Mac build/launchd/sleep и двухустройственную приёмку.
# 2026-12-17 — Перепроверка и доступные проверки прямого P0

- Прочитаны `AGENTS.md`, `ROADMAP.md`, журнал, актуальные исходники и недавняя история Git. Подтверждены ветка `feature/unity-migration`, `HEAD addc29c` и чистое исходное рабочее дерево.
- Прослежены `SandboxNetwork.StartSession/OpenSession/Connect`, режимы 0/1/2, profile-gated `StartHost`, admission ticket и binding аккаунта, четыре initial snapshots/retry/timeout, heartbeat; `PlayerInventory`, `HouseBuilder`, `ResourcePersistence`, `DropPersistence`; MainMenu auth/catalog; Persistence CAS/profile API, мигратор и fail-closed Mac wrappers.
- Подтверждён открытый связанный блок P0.1: Unity Dedicated `StartServer()` и server-owned lifecycle общих snapshots/станций и account-owned player profiles не подключены. Доступные loaders ещё зависят от профиля host. Нельзя считать безопасной интеграцией простую замену `StartHost()` на `StartServer()`.
- P0.2–P0.4 повторно сверены по исходникам; их auth/catalog/admission, online heartbeat, client initial sync/error handling и mobile Safe Area уже реализованы и имеют contract checks. Нового независимого исправимого дефекта в этих областях не найдено.
- Безопасная реализация оставшейся интеграции требует Mac-входов: в checkout присутствует только `SampleScene`, нет исходной `Island 39`; отсутствуют Editor scene/CA audits, read-only metadata audit трёх shared snapshots и однозначно выбранного station profile, подтверждение отдельной полной проверенной копии. Оригинальные Mac saves и `.bak` не читались и не менялись. Запуск Dedicated/write path без сцены и валидированных ревизий способен загрузить неверный/пустой мир или подменить прогресс.
- Проверки: `python3 -m unittest discover -s tests -q` — 116 тестов, `OK (skipped=1)`; пропущен API ASGI test: зависимости Persistence API не установлены. `py_compile` persistence/tests/Mac tools/model validator, `bash -n tools/mac-island39-server/*.sh`, `python3 tools/validate_game_models.py` (14 GLB, LOD, 111 GUID) и `git diff --check` завершились с кодом 0. `Unity`, `UnityEditor`, `dotnet`, `csc`, `mcs` недоступны. Не выполнялись C# compilation, Editor audit, API/PostgreSQL/TLS runtime, migration apply, Mac Dedicated build/runtime/launchd/sleep или два устройства.
- Обновлён актуальный статус `ROADMAP.md` и этот журнал. Игровые исходники не менялись: доступный безопасный P0.1 блок зависит от недоступного Mac-аудита, независимых P0.2–P0.4 дефектов не найдено. `.priority-task-done` не создан, потому что P0.1 не завершён; commit/push не выполнялись. AGENTS.md, CI/CD, Git-настройки, сцены, `.meta`, saves и `.bak` не изменялись.

**Следующий точный шаг пользователя на Mac:** остановить игру; открыть исходный Unity `6000.3.29f1`, включить подтверждённую исходную `Island 39` единственной в Build Settings, выполнить `Island Survival > Validate Mac Dedicated Server Scene` и `Island Survival > Check UTP Certificate Configuration`. Передать путь сцены, Console audit `SandboxNetwork`/`NetworkManager`/player prefab/Camera/Canvas и только статус публичного CA. Затем из `tools/mac-island39-server` выполнить read-only `python3 ./audit-legacy-saves.py "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"`; передать только validity/schema/revision/count/backup metadata трёх shared snapshots и однозначно выбранного station profile и подтвердить отдельную полную проверенную копию originals/`.bak`. Не менять originals, не запускать миграцию и не передавать inventory/токены/пароли/секреты/ключи. После получения результатов продолжить P0.1 Dedicated server-owned bootstrap/CAS/account profile lifecycle; далее Mac build/launchd/sleep и двухустройственная приёмка.
