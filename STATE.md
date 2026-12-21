# Текущее состояние

- Ветка проекта: `feature/unity-migration`.
- P0 открыт; завершённым не считать.
- На Mac есть `Assets/_Game/Generated/Island 39.unity`; Git исключает её правилом `Generated`, поэтому сцены нет в доступном checkout.
- Сообщены две ошибки Unity C#: `NetworkTransportSecurity.cs` CS0246 (`StringBuilder`) и `SandboxNetwork.cs` CS1501 (`CopyTo`).
- P0 также требует playerless Dedicated lifecycle и Unity apply/save с revision-CAS для четырёх shared snapshots.
- Для сцено-зависимой интеграции нужен read-only audit фактической сцены и подтверждение её wiring; не подменять её `SampleScene`.
- Unity compile/runtime, Dedicated runtime и двухклиентская приёмка не подтверждены.
- Mac save migration и запись мира не считать проверенными.
- Реальная блокировка сейчас: C# compile errors; Unity Editor/сцена недоступны в этом окружении для проверки исправлений и wiring.
- Следующий шаг: исправить обе C# ошибки, выполнить Unity compile, затем read-only audit `Island 39` и продолжить Dedicated lifecycle/snapshot CAS.
- Не отмечать P0 завершённым до подтверждения всех блокирующих интеграционных проверок.
