# R30 — охват экранов едиными компонентами

Оформление дорабатывается вручную после просмотра главного меню, HUD, инвентаря, крафта и строительства в Game View. Владелец отклонил вариант от 25 декабря с фоновыми рамками и мелкими подписями. Автоматическому агенту передана техническая очередь с R41.

`IslandArt.MakeSurface` создаёт и кеширует матовые поверхности для uGUI и IMGUI.
Палитра задана в `IslandTheme`, основные знаки в `IslandArt.NavigationGlyph`.
Панорама, иллюстрации предметов и персонажа загружаются из ресурсов проекта.
`GameplayHud.Heading` и `GameplayHud.Card` разделяют заголовок и содержимое.
`SystemArtwork.Window` и `SystemArtwork.Notice` используют общие цвета и отступы.

## Таблица охвата

| # | Экран/группа | Единые компоненты | Место в коде |
| --- | --- | --- | --- |
| 1 | Главное меню, вход, серверы, подключение, настройки | поверхности `SystemPanel`/`MenuPrimary`/`MenuSecondary`/`AccountField`, `IslandButton`, уведомления SystemUI (`system: true`) | `MainMenu.Presentation.cs`, `MainMenu.Access.cs`, `IslandButton.cs` |
| 2 | Игровой HUD и контекстные действия | вкладки `GameplayHud.Tab`, поверхности `HudPanel`/`HudSlot`/`HudAction`, прицел/подсказка `HudArtwork.Reticle`/`TargetHint`, ситуативные `HudArtwork.ContextAction`/`StationArtwork.Command`/`ConstructionArtwork.Command`, мини-карта и компас | `PlayerInventory.cs`, `SandboxNetwork.cs`, `ResourceGatherer.cs`, `PlayerInventory.Visual.cs` |
| 3 | Инвентарь, экипировка и быстрые слоты | поверхности `InventoryPanel`/`InventorySlot`/`HudSlot`, заголовки `GameplayHud.Heading` («Экипировка»/«Инвентарь»), `InventoryArtwork.Equipment`, уведомление `SystemArtwork.Notice` | `PlayerInventory.Panel.cs`, `PlayerInventory.Visual.cs` |
| 4 | Крафт, рецепты и очереди | карточка `GameplayHud.Card` (CraftPanel), `CraftArtwork.Recipe`/`Job`/`Requirement`/`Quantity`/`Progress`, уведомление `SystemArtwork.Notice` | `PlayerInventory.ResearchUI.cs` |
| 5 | Строительство и выбор конструкции | карточки `GameplayHud.Card` (BuildPanel: «Постройка»/«Обслуживание»/«Замок»), `ConstructionArtwork.Choice`/`Command` | `HouseBuilder.cs`, `PlayerInventory.cs` |
| 6 | Станции и контейнеры | заголовки `StationArtwork.Heading`, `StationArtwork.Capacity`/`Command`/`FurnaceBay`/`Status`/`Dial` | `PlayerInventory.Storage.cs`, `PlayerInventory.ResearchUI.cs` |
| 7 | Карта, пауза, уведомления и системные окна | `GameplayHud.DrawMapBase` (заголовок карты), `SystemArtwork.Window` (пауза/выход/ошибка), `SystemArtwork.Notice`/`Button` | `GameplayHud.cs`, `PlayerInventory.cs`, `SandboxNetwork.cs`, `GamePause.cs` |

## Как проверяется

- `tools/validate_ui_coverage.py` — перечитывает исходники, подтверждает семь
  групп и состав общих компонентов, выводит сводку покрытия.
- `Island Survival/Проверить охват всех экранов` — Editor-команда, вызывает
  `CheckCoverageContract` (через отражение сверяет, что общие компоненты и точки
  входа экранов существуют) и детерминированные договоры поверхностей/окон/
  раскладок (`IslandArt.CheckRuntimeSurfaceContract`,
  `SystemArtwork.CheckSystemWindowContract`, `GameplayHudLayout.CheckLayout`,
  `ConstructionHudLayout.CheckLayout`, `PlayerInventory.CheckInventoryPanelLayout`,
  `MainMenu.CheckResponsiveLayout`).
- `tests/test_ui_coverage.py` — dependency-free тест покрытия.

## Визуальная приёмка

Статические проверки подтверждают подключение компонентов и часть геометрии. Статус R30 остаётся `[~]`. Для проверки запустить Unity 6000.3.29f1, дождаться импорта, открыть игровую сцену через главное меню. Сравнить снимки Game View при размере около 944 × 555, на телефоне с вырезом и на планшете.

1. В меню видны три режима, «Настройки» и «Профиль» на одной линии. Проверить все переходы и отображение реальной ошибки сети.
2. Во время движения центр свободен, указатели и панель слотов остаются в безопасной зоне при смене руки. Проверить одновременно активную очередь и показатели.
3. Открыть инвентарь. Проверить пустые и занятые ячейки, пять мест экипировки, 24 места рюкзака, перенос в шесть быстрых слотов и сортировку.
4. В крафте последовательно выбрать все категории. Проверить поиск, длинные русские названия, отсутствие лишних ресурсов, выбор количества, добавление и отмену заданий.
5. Нажать «Построить», выбрать деталь, повернуть, сменить, разместить и закрыть. Проверить стоимость и случай нехватки дерева.
6. Дополнительно открыть станцию, контейнер, карту, паузу и настройки. Проверить контраст и отклик. Общая программа проверки в `docs/design/UI_ACCEPTANCE.md`.
