# R30 — охват экранов едиными компонентами

Сводка того, какие экраны проекта переведены на единые компоненты мобильного
редизайна (ГЛАВНЫЙ ПРИОРИТЕТ R30). Документ сверяется автоматически —
`tools/validate_ui_coverage.py` перечитывает исходники и подтверждает каждый
маркер ниже, а Editor-команда `Island Survival/Проверить охват всех экранов`
(`Assets/_Game/Editor/UiCoverageChecks.cs`) проверяет договор в Unity без сцены.

Единый набор компонентов: текстурированные поверхности `IslandArt.DrawStill`
(86 семейств `ArtSurface`), заголовки `GameplayHud.Heading` (янтарная риска +
иконка + полужирный заголовок + сводка), карточки `GameplayHud.Card`
(поверхность + заголовок + делитель `GameplayHud.Divider`), системные окна
`SystemArtwork.Window` (SystemPanel + системный заголовок + делитель) и
уведомления `SystemArtwork.Notice` на едином семействе SystemUI. Меню (uGUI)
использует `IslandButton`, `IslandTheme.StyleText/StyleField` и поверхности
`MenuPrimary`/`MenuSecondary`/`SystemPanel`/`SystemCommand`/`SystemTrack`/
`SystemFill`/`SystemDial`/`AccountField`.

## Таблица охвата

| # | Экран/группа | Единые компоненты | Место в коде |
| --- | --- | --- | --- |
| 1 | Главное меню, вход, серверы, подключение, настройки | поверхности `SystemPanel`/`MenuPrimary`/`MenuSecondary`/`AccountField`, `IslandButton`, уведомления SystemUI (`system: true`) | `MainMenu.Presentation.cs`, `MainMenu.Access.cs`, `IslandButton.cs` |
| 2 | Игровой HUD и контекстные действия | вкладки `GameplayHud.Tab`, поверхности `HudPanel`/`HudSlot`/`HudAction`, прицел/подсказка `HudArtwork.Reticle`/`TargetHint`, ситуативные `HudArtwork.ContextAction`/`StationArtwork.Command`/`ConstructionArtwork.Command`, мини-карта и компас | `PlayerInventory.cs`, `SandboxNetwork.cs`, `ResourceGatherer.cs`, `PlayerInventory.Visual.cs` |
| 3 | Инвентарь, экипировка и быстрые слоты | поверхности `InventoryPanel`/`InventorySlot`/`HudSlot`, заголовки `GameplayHud.Heading` («Экипировка»/«Инвентарь»), `InventoryArtwork.Equipment`, уведомление `SystemArtwork.Notice` | `PlayerInventory.Panel.cs`, `PlayerInventory.Visual.cs` |
| 4 | Крафт, рецепты и очереди | карточка `GameplayHud.Card` (CraftPanel), `CraftArtwork.Recipe`/`Empty`/`Job`/`Requirement`/`Quantity`/`Progress`, уведомление `SystemArtwork.Notice` | `PlayerInventory.ResearchUI.cs` |
| 5 | Строительство и выбор конструкции | карточки `GameplayHud.Card` (BuildPanel: «Постройка»/«Обслуживание»/«Замок»), `ConstructionArtwork.Card`/`Command` | `HouseBuilder.cs`, `PlayerInventory.cs` |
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

## Статус

Семь групп подключены к единым runtime-компонентам; статические проверки и
dependency-free тесты проходят. Это подтверждает структуру интеграции, но не
внешний вид в игре. Визуальная приёмка в Play Mode на Mac и устройствах ещё не
выполнялась. R30 отмечена `[~]` в `RELEASE_ROADMAP.md` и ожидает просмотра
владельцем; снимки фактического Game View должны быть сделаны в Unity, поскольку
контактные листы в `previews/` показывают отдельные ресурсы, а не работающие экраны.
См. `docs/design/UI_ACCEPTANCE.md`.
