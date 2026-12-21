# Текущее состояние

- Ветка проекта: `feature/unity-migration`.
- P0 открыт; завершённым не считать.
- На Mac есть `Assets/_Game/Generated/Island 39.unity`; Git исключает её правилом `Generated`, поэтому сцены нет в доступном checkout.
- Текущая итерация P0.07: API lifecycle test теперь проверяет независимый login token, его session и ticket, logout/отзыв ticket, а также сохранение регистрации-сессии.
- Проверки этого изменения: `py_compile` и `git diff --check` прошли; API integration suite пропущен, поскольку FastAPI отсутствует; Unity runtime не проверялся.
- P0.07 остаётся открытой: фактические API маршруты не прогнаны без зависимостей; NGO admission и Dedicated runtime не подтверждены.
- Для сцено-зависимой интеграции нужен read-only audit фактической сцены и подтверждение её wiring; не подменять её `SampleScene`.
- Unity compile/runtime, Dedicated runtime и двухклиентская приёмка не подтверждены.
- Mac save migration и запись мира не считать проверенными.
- Следующий шаг P0.07: запустить `test_game_admission_api.py` с Persistence API dependencies; затем на Unity проверить NGO approval для invalid/reused ticket и logout до consume.
- Не отмечать P0 завершённым до подтверждения всех блокирующих интеграционных проверок.
