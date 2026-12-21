# Журнал разработки Island Survival

## 2026-12-21 — актуальная сводка

- P0.07: расширен существующий API lifecycle test: ticket/logout теперь проходят через отдельную сессию `/v2/login`, и проверяется, что logout не отзывает сессию регистрации.
- Изменён компонент: `tests/test_game_admission_api.py`; production API и Unity admission не менялись.
- Проверки: API suite вызван, пропущен unittest из-за отсутствующего FastAPI; `py_compile` и `git diff --check` прошли. Unity runtime не проверялся.
- Ограничение: статический/тестовый сценарий не исполняется здесь без Persistence API зависимостей; NGO approval не подтверждён.
- Следующий шаг P0.07: запустить API lifecycle suite с проектными зависимостями, затем проверить NGO approval на Unity для invalid/reused ticket и logout до consume.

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
