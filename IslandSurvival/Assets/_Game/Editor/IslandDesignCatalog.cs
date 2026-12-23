using System;
using System.Collections.Generic;
using IslandSurvival.UI;

namespace IslandSurvival.Editor
{
    // The catalog refers to the same enum and sprite resolver as the game.
    internal static class IslandDesignCatalog
    {
        internal static readonly string[] Groups = { "Основа", "Главное меню", "Профиль и сеть", "Игровой HUD",
            "Инвентарь", "Крафт", "Строительство", "Станции", "Системный интерфейс" };
        internal static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };

        internal readonly struct Entry
        {
            internal readonly ArtSurface Surface;
            internal readonly int Group;
            internal readonly string Title;
            internal bool Interactive => (int)Surface < (int)ArtSurface.Panel;

            internal Entry(ArtSurface surface, int group, string title)
            {
                Surface = surface;
                Group = group;
                Title = title;
            }
        }

        internal static readonly Entry[] Entries = {
            new Entry(ArtSurface.Primary, 0, "Основная кнопка"),
            new Entry(ArtSurface.Secondary, 0, "Второстепенная кнопка"),
            new Entry(ArtSurface.Tab, 0, "Вкладка"),
            new Entry(ArtSurface.Field, 0, "Поле ввода"),
            new Entry(ArtSurface.Slot, 0, "Ячейка"),
            new Entry(ArtSurface.Card, 0, "Карточка"),
            new Entry(ArtSurface.Action, 0, "Круглая кнопка"),
            new Entry(ArtSurface.JoystickTrack, 0, "Основание джойстика"),
            new Entry(ArtSurface.JoystickKnob, 0, "Колпачок джойстика"),
            new Entry(ArtSurface.Panel, 0, "Панель"),
            new Entry(ArtSurface.Notice, 0, "Сообщение"),
            new Entry(ArtSurface.Success, 0, "Успех"),
            new Entry(ArtSurface.Error, 0, "Ошибка"),
            new Entry(ArtSurface.Track, 0, "Основание шкалы"),
            new Entry(ArtSurface.Amber, 0, "Прогресс"),
            new Entry(ArtSurface.Health, 0, "Здоровье"),
            new Entry(ArtSurface.Hunger, 0, "Голод"),
            new Entry(ArtSurface.Thirst, 0, "Жажда"),
            new Entry(ArtSurface.Energy, 0, "Выносливость"),
            new Entry(ArtSurface.ProgressError, 0, "Остановленный прогресс"),
            new Entry(ArtSurface.MenuPrimary, 1, "Основное действие меню"),
            new Entry(ArtSurface.MenuSecondary, 1, "Навигация меню"),
            new Entry(ArtSurface.AccountField, 2, "Поле профиля"),
            new Entry(ArtSurface.AccessPanel, 2, "Панель профиля"),
            new Entry(ArtSurface.AccessInfo, 2, "Информация"),
            new Entry(ArtSurface.AccessWaiting, 2, "Ожидание"),
            new Entry(ArtSurface.AccessSuccess, 2, "Успешное подключение"),
            new Entry(ArtSurface.AccessOffline, 2, "Нет соединения"),
            new Entry(ArtSurface.AccessError, 2, "Ошибка подключения"),
            new Entry(ArtSurface.HudAction, 3, "Действие игрока"),
            new Entry(ArtSurface.HudStickTrack, 3, "Основание джойстика"),
            new Entry(ArtSurface.HudStickKnob, 3, "Колпачок джойстика"),
            new Entry(ArtSurface.HudNav, 3, "Навигация"),
            new Entry(ArtSurface.HudSlot, 3, "Быстрый слот"),
            new Entry(ArtSurface.HudPanel, 3, "Панель характеристик"),
            new Entry(ArtSurface.HudHint, 3, "Подсказка"),
            new Entry(ArtSurface.HudTrack, 3, "Основание шкалы"),
            new Entry(ArtSurface.HudHealth, 3, "Здоровье"),
            new Entry(ArtSurface.HudHunger, 3, "Голод"),
            new Entry(ArtSurface.HudThirst, 3, "Жажда"),
            new Entry(ArtSurface.HudEnergy, 3, "Выносливость"),
            new Entry(ArtSurface.InventorySlot, 4, "Ячейка предмета"),
            new Entry(ArtSurface.InventoryEquipment, 4, "Ячейка экипировки"),
            new Entry(ArtSurface.InventoryAction, 4, "Команда инвентаря"),
            new Entry(ArtSurface.InventoryPanel, 4, "Панель инвентаря"),
            new Entry(ArtSurface.InventoryDetail, 4, "Описание предмета"),
            new Entry(ArtSurface.InventoryBadge, 4, "Количество предметов"),
            new Entry(ArtSurface.InventoryLift, 4, "Переносимая стопка"),
            new Entry(ArtSurface.InventoryTarget, 4, "Допустимая цель"),
            new Entry(ArtSurface.InventoryBlocked, 4, "Заблокированная цель"),
            new Entry(ArtSurface.CraftCard, 5, "Карточка рецепта"),
            new Entry(ArtSurface.CraftCommand, 5, "Команда крафта"),
            new Entry(ArtSurface.CraftDial, 5, "Круглый регулятор"),
            new Entry(ArtSurface.CraftPanel, 5, "Панель крафта"),
            new Entry(ArtSurface.CraftPicture, 5, "Чертёж"),
            new Entry(ArtSurface.CraftEnough, 5, "Материал в наличии"),
            new Entry(ArtSurface.CraftMissing, 5, "Недостаток материала"),
            new Entry(ArtSurface.CraftUnused, 5, "Нет требования"),
            new Entry(ArtSurface.CraftEmpty, 5, "Пустая очередь"),
            new Entry(ArtSurface.CraftTrack, 5, "Основание шкалы"),
            new Entry(ArtSurface.CraftFill, 5, "Изготовление"),
            new Entry(ArtSurface.CraftBlockedFill, 5, "Выдача заблокирована"),
            new Entry(ArtSurface.BuildCard, 6, "Карточка конструкции"),
            new Entry(ArtSurface.BuildCommand, 6, "Команда строительства"),
            new Entry(ArtSurface.BuildDial, 6, "Круглый инструмент"),
            new Entry(ArtSurface.BuildPanel, 6, "Панель строительства"),
            new Entry(ArtSurface.BuildTrack, 6, "Основание шкалы"),
            new Entry(ArtSurface.BuildSafeFill, 6, "Прочность"),
            new Entry(ArtSurface.BuildRiskFill, 6, "Риск разрушения"),
            new Entry(ArtSurface.StationCard, 7, "Карточка исследования"),
            new Entry(ArtSurface.StationCommand, 7, "Команда станции"),
            new Entry(ArtSurface.StationDial, 7, "Круглая команда"),
            new Entry(ArtSurface.StationPanel, 7, "Панель станции"),
            new Entry(ArtSurface.StationTrack, 7, "Основание шкалы"),
            new Entry(ArtSurface.StationFill, 7, "Обработка"),
            new Entry(ArtSurface.StationBlockedFill, 7, "Обработка остановлена"),
            new Entry(ArtSurface.SystemCommand, 8, "Системная команда"),
            new Entry(ArtSurface.SystemDial, 8, "Регулятор настроек"),
            new Entry(ArtSurface.SystemPanel, 8, "Панель паузы"),
            new Entry(ArtSurface.SystemTrack, 8, "Основание шкалы"),
            new Entry(ArtSurface.SystemFill, 8, "Прогресс загрузки"),
            new Entry(ArtSurface.SystemInfo, 8, "Информация"),
            new Entry(ArtSurface.SystemWaiting, 8, "Ожидание"),
            new Entry(ArtSurface.SystemSuccess, 8, "Успех"),
            new Entry(ArtSurface.SystemOffline, 8, "Нет соединения"),
            new Entry(ArtSurface.SystemError, 8, "Ошибка")
        };

        internal static void CheckCoverage()
        {
            var surfaces = new HashSet<ArtSurface>();
            foreach (var entry in Entries)
            {
                if (!surfaces.Add(entry.Surface) || entry.Group < 0 || entry.Group >= Groups.Length ||
                    string.IsNullOrWhiteSpace(entry.Title))
                    throw new InvalidOperationException("Некорректная запись каталога: " + entry.Surface);
            }
            foreach (ArtSurface surface in Enum.GetValues(typeof(ArtSurface)))
                if (!surfaces.Contains(surface)) throw new InvalidOperationException("В каталоге отсутствует поверхность: " + surface);
        }
    }
}
