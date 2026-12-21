# Текущее состояние

- Ветка проекта: `feature/unity-migration`.
- P0 открыт; завершённым не считать.
- На Mac есть `Assets/_Game/Generated/Island 39.unity`; Git исключает её правилом `Generated`, поэтому сцены нет в доступном checkout.
- Текущая итерация P0.07: добавлен API integration test lifecycle регистрации, входа, проверки/отзыва сессии и блокировки ticket после logout.
- Проверка storage admission: 5 тестов прошли; синтаксис тестового файла и `git diff --check` прошли. API integration suite не запустился: FastAPI отсутствует; Unity runtime не проверялся.
- P0.07 остаётся открытой: новый API integration test требует установленных проектных зависимостей; Unity admission approval и Dedicated runtime не подтверждены.
- Для сцено-зависимой интеграции нужен read-only audit фактической сцены и подтверждение её wiring; не подменять её `SampleScene`.
- Unity compile/runtime, Dedicated runtime и двухклиентская приёмка не подтверждены.
- Mac save migration и запись мира не считать проверенными.
- Проверка этого блока: `python3 -m unittest discover -s tests -p test_game_admission_storage.py -v` — 5 passed; `py_compile` теста и `git diff --check` — успешно; FastAPI API suite недоступен.
- Следующий шаг P0.07: на окружении с Persistence API dependencies запустить `test_game_admission_api.py`; затем проверить NGO approval на Unity host/server, включая invalid/reused ticket и logout перед consume.
- Не отмечать P0 завершённым до подтверждения всех блокирующих интеграционных проверок.
