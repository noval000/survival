# Текущее состояние

- Ветка проекта: `feature/unity-migration`.
- P0 открыт; завершённым не считать.
- На Mac есть `Assets/_Game/Generated/Island 39.unity`; Git исключает её правилом `Generated`, поэтому сцены нет в доступном checkout.
- Текущая итерация P0.04: устранены причины двух ранее сообщённых ошибок C# (`StringBuilder` и `NativeArray.CopyTo`); компиляция Unity не запускалась.
- P0.04 остаётся открытой: playerless Dedicated lifecycle и Unity apply/save с revision-CAS для четырёх shared snapshots ещё не реализованы.
- Для сцено-зависимой интеграции нужен read-only audit фактической сцены и подтверждение её wiring; не подменять её `SampleScene`.
- Unity compile/runtime, Dedicated runtime и двухклиентская приёмка не подтверждены.
- Mac save migration и запись мира не считать проверенными.
- Проверка этого блока: статически сверены namespace `StringBuilder` и байтовая копия admission payload; Unity Editor отсутствует.
- Следующий шаг: выполнить Unity compile на Mac, затем реализовать отдельный playerless startup без ожидания `PlayerInventory.HostProfileReady`.
- Не отмечать P0 завершённым до подтверждения всех блокирующих интеграционных проверок.
