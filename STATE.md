# Текущее состояние

- Ветка проекта: `feature/unity-migration`.
- P0 открыт; завершённым не считать.
- На Mac есть `Assets/_Game/Generated/Island 39.unity`; Git исключает её правилом `Generated`, поэтому сцены нет в доступном checkout.
- Текущая итерация P0.07: lifecycle test расширен проверкой независимых registration/login tickets; logout отзывается только login ticket, registration ticket погашается один раз.
- Проверка: запуск `python3 -m unittest tests.test_game_admission_api -v` заблокирован отсутствующим FastAPI; тесты не исполнялись. Unity runtime не проверялся.
- Статическая сверка: API ticket привязан к session hash, consume атомарно проверяет активную сессию; NGO отклоняет admission при ошибке API. Это не подтверждает runtime.
- P0.07 остаётся открытой: API integration и NGO admission runtime не подтверждены.
- Для сцено-зависимой интеграции нужен read-only audit фактической сцены и подтверждение её wiring; не подменять её `SampleScene`.
- Unity compile/runtime, Dedicated runtime и двухклиентская приёмка не подтверждены.
- Mac save migration и запись мира не считать проверенными.
- Следующий шаг P0.07: запустить `test_game_admission_api.py` с Persistence API dependencies; затем проверить в Unity invalid/reused ticket и logout до consume.
- Не отмечать P0 завершённым до подтверждения всех блокирующих интеграционных проверок.
