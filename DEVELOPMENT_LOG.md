# Журнал разработки Island Survival

## 2026-12-21 — актуальная сводка

- P0.09: расширена геометрическая проверка мобильного HUD; теперь она обнаруживает пересечение джойстика с кнопками прыжка, бега и удара и проверяет границы Safe Area.
- Изменён `IslandSurvival/Assets/_Game/Scripts/Player/MobileControls.cs`; проверки уже перебирают обе ориентации экранов и обе раскладки рук при максимальном масштабе.
- `git diff --check` прошёл. Unity Editor, iOS/Android runtime и устройства на VPS отсутствуют; запуск Unity проверки не подтверждён.
- P0.09 остаётся открытой до проверки Unity/mobile runtime и фактического отсутствия перекрытий на устройствах. Следующий шаг: запустить `MobileControls.CheckMobileInputValidation` в Editor и проверить Safe Area на iOS/Android в обеих ориентациях.

## 2026-12-21 — предыдущая значимая работа

- P0.07: API lifecycle test охватывает независимые registration/login tickets; logout отзывает login ticket, registration ticket погашается один раз.
- Статически сверено: ticket связан с bearer-сессией, consume проверяет активную сессию атомарно; NGO закрывает допуск при отказе API. API test запуск заблокирован отсутствующим FastAPI, runtime не подтверждён.
- Предыдущий игровой блок исправил ссылки `StringBuilder` и заменил несовместимый `NativeArray.CopyTo` индексным копированием. Unity compile/runtime не подтверждены.
- Известные ограничения: Island 39 сцена на Mac игнорируется Git правилом `Generated`; Dedicated lifecycle, миграция сохранений, API/NGO runtime и двухклиентская приёмка остаются неподтверждёнными.
