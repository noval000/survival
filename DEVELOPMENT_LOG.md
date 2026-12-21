# Журнал разработки Island Survival

## 2026-12-21 — актуальная сводка

- Удалены повторяющиеся P0 отчёты и дублирующие записи; уникальные игровые требования собраны в `ROADMAP.md` и распределены по P0–P3.
- Учтена предоставленная информация: на Mac существует `Assets/_Game/Generated/Island 39.unity`; правило Git `Generated` исключает сцену из checkout.
- Учтены сообщённые ошибки Unity C#: `NetworkTransportSecurity.cs` CS0246 (`StringBuilder`) и `SandboxNetwork.cs` CS1501 (`CopyTo`). P0 остаётся открытым.
- Значимый предыдущий статический анализ: LAN server startup остаётся связан с player/profile loaders и `StartHost()`; playerless Dedicated bootstrap и Unity-side apply/CAS для четырёх shared snapshots не подтверждены.
- В прежних записях доступные auth/session/ticket/catalog, initial-sync guards и Safe Area/HUD проверялись статически; это не подтверждает Unity runtime, сеть или устройства.
- Текущая работа ограничена реорганизацией документации. Игровые исходники, сцены, `AGENTS.md` и Git settings не менялись.
- Проверка этой работы: лимиты строк и наличие ключевых блокировок сверены командами `wc -l`/поиском текста; игровые тесты не запускались по требованию.
- Ограничения: Unity Editor и Mac сцена недоступны в checkout; текущие C# ошибки не исправлены; compile/runtime и двухклиентская приёмка не выполнены.
- Следующий шаг: исправить CS0246/CS1501 в Unity-проекте, затем выполнить compile и read-only audit фактической Mac `Island 39` сцены, сохраняя P0 открытым до полной проверки.
