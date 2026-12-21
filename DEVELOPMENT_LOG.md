# Журнал разработки Island Survival

## 2026-12-21 — актуальная сводка

- P0.07: добавлен integration test существующих `/v2/register`, `/v2/login`, `/v2/session`, logout и серверного consume: повторная регистрация/неверный пароль отклоняются, logout отзывает сессию и делает её ранее выданный игровой билет непригодным.
- Изменён компонент: `tests/test_game_admission_api.py`; API/Unity код не менялся, параллельная система авторизации не добавлялась.
- Проверки: admission storage suite — 5 passed; `py_compile` теста и `git diff --check` прошли. API integration suite не исполнился: `fastapi` отсутствует. Unity approval/runtime не проверялись.
- Ограничение: тестовый fake DB для новых account/session SQL путей добавлен, но фактические API маршруты не прогнаны без FastAPI; P0.07 остаётся открытой.
- Следующий шаг: запустить `python3 -m unittest discover -s tests -p test_game_admission_api.py -v` в окружении с Persistence API dependencies, затем проверить NGO approval на Unity host/server.

- P0.04 prerequisite: добавлен `System.Text` для `StringBuilder`; копирование NGO admission payload заменено индексным копированием массива для совместимости с фактическим API `NativeArray`.
- Проверка: статический diff/поиск подтверждает наличие namespace и отсутствие вызова `request.Payload.CopyTo(payload)`; Unity compile и runtime не выполнялись.
- Следующая задача P0.04: реализовать playerless dedicated startup, не зависящий от локального `PlayerInventory`/`HostProfileReady`; общий revision-CAS четырёх snapshot типов остаётся незавершённым.

- Удалены повторяющиеся P0 отчёты и дублирующие записи; уникальные игровые требования собраны в `ROADMAP.md` и распределены по P0–P3.
- Учтена предоставленная информация: на Mac существует `Assets/_Game/Generated/Island 39.unity`; правило Git `Generated` исключает сцену из checkout.
- Ранее сообщённые причины CS0246 (`StringBuilder`) и CS1501 (`CopyTo`) исправлены в исходниках; Unity compilation не подтверждена.
- Значимый предыдущий статический анализ: LAN server startup остаётся связан с player/profile loaders и `StartHost()`; playerless Dedicated bootstrap и Unity-side apply/CAS для четырёх shared snapshots не подтверждены.
- В прежних записях доступные auth/session/ticket/catalog, initial-sync guards и Safe Area/HUD проверялись статически; это не подтверждает Unity runtime, сеть или устройства.
- Текущая работа ограничена реорганизацией документации. Игровые исходники, сцены, `AGENTS.md` и Git settings не менялись.
- Проверка этой работы: лимиты строк и наличие ключевых блокировок сверены командами `wc -l`/поиском текста; игровые тесты не запускались по требованию.
- Ограничения: Unity Editor и Mac сцена недоступны в checkout; текущие C# ошибки не исправлены; compile/runtime и двухклиентская приёмка не выполнены.
- Следующий шаг: исправить CS0246/CS1501 в Unity-проекте, затем выполнить compile и read-only audit фактической Mac `Island 39` сцены, сохраняя P0 открытым до полной проверки.
