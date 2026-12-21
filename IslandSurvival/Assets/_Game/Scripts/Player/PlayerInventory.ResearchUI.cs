using IslandSurvival.UI;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private const int RecipesPerPage = 6;
        private readonly struct CraftLayout
        {
            internal readonly Rect Safe;
            internal CraftLayout(Rect safe) => Safe = safe;
            internal Rect R(float x, float y, float w, float h) =>
                new Rect(Safe.x + Safe.width * x, Safe.y + Safe.height * y, Safe.width * w, Safe.height * h);
            internal Rect Category(int i) => R(.025f + i * .16f, .12f, .15f, .085f);
            internal Rect Search => R(.025f, .218f, .395f, .083f);
            internal Rect Clear => R(.43f, .218f, .115f, .083f);
            internal Rect Recipe(int i) => R(.025f + i % 2 * .263f, .315f + i / 2 * .118f, .257f, .11f);
            internal Rect Page(int i) => R(.025f + i * .175f, .675f, .17f, .075f);
            internal Rect Detail => R(.56f, .218f, .415f, .532f);
            internal Rect Name => R(.573f, .225f, .389f, .06f);
            internal Rect Description => R(.573f, .29f, .389f, .072f);
            internal Rect Station => R(.573f, .37f, .389f, .045f);
            internal Rect Cost(int i) => R(.573f + i * .13f, .423f, .127f, .105f);
            internal Rect Duration => R(.573f, .535f, .389f, .041f);
            internal Rect Quantity(int i) => R(.573f + i * .098f, .584f, .095f, .076f);
            internal Rect Action => R(.573f, .669f, .389f, .073f);
            internal Rect Status => R(.025f, .758f, .95f, .065f);
            internal Rect Job(int i) => R(.025f + i * .146f, .835f, .14f, .14f);
            internal Rect Cancel => R(.765f, .835f, .21f, .14f);
            internal Rect ResearchTitle => R(.025f, .12f, .72f, .075f);
            internal Rect ResearchClose => R(.765f, .12f, .21f, .075f);
            internal Rect ResearchResources => R(.025f, .21f, .95f, .075f);
            internal Rect ResearchNode(int i) => R(.025f + i * .32f, .305f, .31f, .40f);
            internal Rect ResearchStatus => R(.025f, .72f, .95f, .095f);
            internal Rect ResearchConfirm => R(.30f, .83f, .40f, .135f);
            internal Rect StationEntry(bool research, bool both) => both
                ? R(research ? .34f : .503f, .395f, .157f, .08f)
                : R(.34f, .395f, .32f, .08f);
        }

        private CraftLayout CraftPanel => new CraftLayout(GameplayHudLayout.Current.Safe);
        private Rect ResearchEntry => CraftPanel.StationEntry(true, NearStation(forgeStations));
        private Rect ForgeEntry => CraftPanel.StationEntry(false, NearStation(researchStations));
        private bool researchOpen;
        private int researchSelection = -1;
        private static readonly ResourceKind[] ResearchNodes =
            { ResourceKind.BuildingHammer, ResourceKind.WoodenStorage, ResourceKind.WoodenSpear };
        private static readonly string[] ResearchBranches = { "Строительство", "Хозяйство", "Оружие" };

        private void OpenForgeCraft()
        {
            if (!NearStation(forgeStations)) return;
            ToggleCraft();
            SelectCraftCategory(2);
            SetCraftSearch("");
        }

        private void OpenResearch()
        {
            if (!NearStation(researchStations)) return;
            if (!expanded) Toggle();
            CloseInventoryKeyboard();
            craftOpen = false;
            activeStorage = null;
            moveFrom = -1;
            researchOpen = true;
            inventoryMessage = "";
            researchSelection = -1;
        }

        private bool ResearchAffordable => Count(ResourceKind.Wood) >= 50 && Count(ResourceKind.Stone) >= 25;
        private string ResearchBlockReason(CraftRecipe recipe)
        {
            if (IsLearned(recipe)) return "Рецепт уже изучен";
            if (!NearStation(researchStations)) return "Подойдите к исследовательскому столу";
            if (!saveReady) return "Профиль недоступен";
            return ResearchAffordable ? "" : "Для исследования нужно 50 дерева и 25 камня";
        }

        private void ResearchTouch(Vector2 point)
        {
            var layout = CraftPanel;
            if (layout.ResearchClose.Contains(point)) { Toggle(); return; }
            for (int i = 0; i < ResearchNodes.Length; i++)
                if (layout.ResearchNode(i).Contains(point))
                {
                    researchSelection = i;
                    inventoryMessage = "";
                    return;
                }
            if (researchSelection < 0 || !layout.ResearchConfirm.Contains(point)) return;
            var recipe = RecipeCatalog.Get(ResearchNodes[researchSelection]);
            string reason = ResearchBlockReason(recipe);
            if (reason.Length == 0) Research(recipe);
            else inventoryMessage = reason;
        }

        private void DrawResearch()
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = CraftPanel;
            float font = layout.Safe.height * .035f;
            GameplayHud.Label(layout.ResearchTitle, "Исследовательский стол", font * 1.3f, IslandTheme.Accent, emphasis: true);
            InventoryButton(layout.ResearchClose, "Закрыть", true);
            bool sandbox = SandboxNetwork.RequestedMode != 0;
            GameplayHud.Label(layout.ResearchResources, sandbox ? "Свободный крафт: все рецепты доступны" :
                $"Дерево: {Count(ResourceKind.Wood)} / 50     Камень: {Count(ResourceKind.Stone)} / 25",
                font, sandbox || ResearchAffordable ? IslandTheme.TextColor : IslandTheme.Accent);
            for (int i = 0; i < ResearchNodes.Length; i++)
            {
                Rect rect = layout.ResearchNode(i);
                ResourceKind kind = ResearchNodes[i];
                bool learned = IsLearned(RecipeCatalog.Get(kind));
                IslandArt.Draw(rect, learned && i != researchSelection ? ArtSurface.Success : ArtSurface.Card,
                    IslandArt.State(true, i == researchSelection));
                GameplayHud.Label(new Rect(rect.x, rect.y, rect.width, rect.height * .15f),
                    ResearchBranches[i], font, IslandTheme.Accent);
                var art = Art(kind);
                var picture = new Rect(rect.x + rect.width * .1f, rect.y + rect.height * .17f, rect.width * .8f, rect.height * .38f);
                if (art) GUI.DrawTexture(picture, art, ScaleMode.ScaleToFit, true);
                else GameplayHud.WrappedLabel(picture, ItemDescription(kind), font);
                GameplayHud.WrappedLabel(new Rect(rect.x, rect.y + rect.height * .56f, rect.width, rect.height * .22f),
                    ItemCatalog.Get(kind).Name, font * 1.25f);
                GameplayHud.Label(new Rect(rect.x, rect.y + rect.height * .8f, rect.width, rect.height * .16f),
                    learned ? "Изучено" : ResearchAffordable ? "Можно изучить" : "Не хватает ресурсов",
                    font, learned ? IslandTheme.TextColor : IslandTheme.Accent);
            }
            string reason = researchSelection < 0 ? "Выберите рецепт для исследования" :
                ResearchBlockReason(RecipeCatalog.Get(ResearchNodes[researchSelection]));
            messageFeedback.Draw(layout.ResearchStatus, inventoryMessage,
                reason.Length > 0 ? ArtSurface.Error : ArtSurface.Notice);
            GameplayHud.WrappedLabel(layout.ResearchStatus, string.IsNullOrEmpty(inventoryMessage) ?
                (reason.Length == 0 ? "Будет потрачено 50 дерева и 25 камня" : reason) : inventoryMessage, font);
            InventoryButton(layout.ResearchConfirm, researchSelection >= 0 &&
                IsLearned(RecipeCatalog.Get(ResearchNodes[researchSelection])) ? "Уже изучено" : "Изучить рецепт",
                reason.Length == 0, true);
        }

        private int craftSelection;
        private int craftQuantity = 1;
        private TouchScreenKeyboard craftKeyboard;
        private GUIStyle craftSearchStyle;
        private bool craftSearchFocused;
        private CraftRecipe[] selectedCraftQueue;

        private void CloseCraftSearch()
        {
            craftSearchFocused = false;
            if (craftKeyboard == null) return;
            craftKeyboard.active = false;
            craftKeyboard = null;
        }

        private void UpdateCraftSearch()
        {
            if (!expanded || !craftOpen || GamePause.Paused)
            {
                CloseCraftSearch();
                return;
            }
            if (craftKeyboard == null || craftKeyboard.status == TouchScreenKeyboard.Status.Visible) return;
            if (craftKeyboard.status == TouchScreenKeyboard.Status.Done)
                SetCraftSearch(craftKeyboard.text);
            CloseCraftSearch();
        }

        private void SetCraftSearch(string value)
        {
            if (craftSearch == value) return;
            craftSearch = value;
            inventoryMessage = "";
        }

        private void DrawCraftSearch(CraftLayout layout)
        {
            if (Application.isMobilePlatform)
            {
                InventoryButton(layout.Search, string.IsNullOrEmpty(craftSearch) ? "Поиск по названию" : craftSearch, true, surface: ArtSurface.Field);
                return;
            }
            if (craftSearchStyle == null) craftSearchStyle = new GUIStyle(GUI.skin.textField);
            craftSearchStyle.fontSize = Mathf.Max(1, Mathf.FloorToInt(layout.Search.height * .42f));
            if (Event.current.type == EventType.MouseDown && !layout.Search.Contains(Event.current.mousePosition))
                GUI.FocusControl(null);
            GUI.SetNextControlName("CraftRecipeSearch");
            SetCraftSearch(GUI.TextField(layout.Search, craftSearch ?? "", 40, craftSearchStyle));
            craftSearchFocused = GUI.GetNameOfFocusedControl() == "CraftRecipeSearch";
            if (!craftSearchFocused && string.IsNullOrEmpty(craftSearch))
                GameplayHud.Label(layout.Search, "Поиск по названию", layout.Search.height * .42f, IslandTheme.MutedText);
        }

        private int MaxCraft(CraftRecipe recipe)
        {
            if (!saveReady) return 0;
            if (SandboxNetwork.RequestedMode != 0) return Mathf.Min(QueueLimit, FreeFor(recipe.Output));
            if (!IsLearned(recipe) || (recipe.Station == CraftStation.Forge && !CanUseForge)) return 0;
            int count = QueueLimit - jobs.Count;
            if (recipe.Wood > 0) count = Mathf.Min(count, Count(ResourceKind.Wood) / recipe.Wood);
            if (recipe.Stone > 0) count = Mathf.Min(count, Count(ResourceKind.Stone) / recipe.Stone);
            if (recipe.Metal > 0) count = Mathf.Min(count, Count(ResourceKind.Metal) / recipe.Metal);
            return Mathf.Max(0, count);
        }

        private string CraftBlockReason(CraftRecipe recipe, int quantity)
        {
            if (!saveReady) return "Профиль недоступен";
            if (SandboxNetwork.RequestedMode != 0)
                return FreeFor(recipe.Output) < quantity ? "Нет места в инвентаре" : "";
            if (!IsLearned(recipe)) return "Изучите рецепт за исследовательским столом";
            if (recipe.Station == CraftStation.Forge && !CanUseForge) return "Подойдите к кузнице";
            if (QueueLimit - jobs.Count < quantity) return "Не хватает места в очереди";
            if (Count(ResourceKind.Wood) < recipe.Wood * quantity ||
                Count(ResourceKind.Stone) < recipe.Stone * quantity ||
                Count(ResourceKind.Metal) < recipe.Metal * quantity) return "Не хватает материалов";
            return "";
        }

        private void ClearCraftJobSelection()
        {
            selectedCraftJob = -1;
            selectedCraftQueue = null;
        }

        private bool CraftJobSelectionValid()
        {
            if (selectedCraftQueue == null || selectedCraftQueue.Length != jobs.Count ||
                selectedCraftJob < 0 || selectedCraftJob >= jobs.Count) return false;
            int i = 0;
            foreach (var job in jobs)
                if (!ReferenceEquals(job, selectedCraftQueue[i++])) return false;
            return true;
        }

        private void CraftGridTouch(Vector2 point)
        {
            if (craftKeyboard != null) return;
            var layout = CraftPanel;
            if (!layout.Search.Contains(point)) craftSearchFocused = false;
            if (layout.Search.Contains(point))
            {
                if (Application.isMobilePlatform)
                    craftKeyboard = TouchScreenKeyboard.Open(craftSearch ?? "", TouchScreenKeyboardType.Default,
                        false, false, false, false, "Поиск рецепта", 40);
                return;
            }
            if (layout.Clear.Contains(point)) { SetCraftSearch(""); return; }
            var recipes = CraftItems;
            for (int i = 0; i < CraftCategories.Length; i++)
                if (layout.Category(i).Contains(point))
                {
                    SelectCraftCategory(i);
                    inventoryMessage = "";
                    return;
                }
            int nextPage = layout.Page(0).Contains(point) ? craftPage - 1 :
                layout.Page(2).Contains(point) ? craftPage + 1 : craftPage;
            if (nextPage != craftPage)
            {
                nextPage = Mathf.Clamp(nextPage, 0, CraftPages - 1);
                if (nextPage != craftPage)
                {
                    craftPage = nextPage;
                    craftSelection = craftPage * RecipesPerPage;
                    craftQuantity = 1;
                    inventoryMessage = "";
                }
                return;
            }
            int start = craftPage * RecipesPerPage;
            for (int i = 0; i < RecipesPerPage && start + i < recipes.Length; i++)
                if (layout.Recipe(i).Contains(point))
                {
                    craftSelection = start + i;
                    craftQuantity = 1;
                    inventoryMessage = "";
                    return;
                }
            for (int i = 0; i < jobs.Count && i < QueueLimit; i++)
                if (layout.Job(i).Contains(point))
                {
                    selectedCraftJob = i;
                    selectedCraftQueue = jobs.ToArray();
                    inventoryMessage = "";
                    return;
                }
            if (layout.Cancel.Contains(point))
            {
                if (!CraftJobSelectionValid())
                {
                    ClearCraftJobSelection();
                    inventoryMessage = "Выберите задание в очереди";
                }
                else
                {
                    bool canceled = CancelCraftAt(selectedCraftJob);
                    inventoryMessage = canceled ? "Задание отменено" : "Не удалось отменить: проверьте место в инвентаре и сохранение";
                    if (canceled) ClearCraftJobSelection();
                }
                return;
            }
            if (recipes.Length == 0) return;
            var recipe = RecipeCatalog.Get(recipes[craftSelection]);
            if (layout.Quantity(0).Contains(point)) craftQuantity = Mathf.Max(1, craftQuantity - 1);
            else if (layout.Quantity(2).Contains(point)) craftQuantity = Mathf.Min(QueueLimit, craftQuantity + 1);
            else if (layout.Quantity(3).Contains(point))
            {
                int max = MaxCraft(recipe);
                if (max > 0) craftQuantity = max;
            }
            else if (layout.Action.Contains(point))
            {
                string reason = CraftBlockReason(recipe, craftQuantity);
                if (reason.Length != 0) { inventoryMessage = reason; return; }
                ClearCraftJobSelection();
                int added = 0;
                for (int i = 0; i < craftQuantity; i++)
                {
                    if (!Craft(recipe.Output)) break;
                    added++;
                }
                string result = SandboxNetwork.RequestedMode != 0 ? "Создано" : "Добавлено в очередь";
                inventoryMessage = added == craftQuantity ? $"{result}: {added}" :
                    $"{result}: {added} из {craftQuantity}. Не удалось сохранить все задания";
                return;
            }
            else return;
            inventoryMessage = "";
        }

        private void DrawCraftGrid()
        {
            var layout = CraftPanel;
            DrawCraftSearch(layout);
            var recipes = CraftItems;
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < CraftCategories.Length; i++)
                InventoryButton(layout.Category(i), CraftCategories[i], true, i == craftCategory, ArtSurface.Tab);
            InventoryButton(layout.Clear, "Сбросить", !string.IsNullOrEmpty(craftSearch));
            if (recipes.Length == 0)
                GameplayHud.WrappedLabel(layout.R(.025f, .35f, .52f, .28f), "Рецепты не найдены\nИзмените запрос или категорию", layout.Safe.height * .043f);
            int start = craftPage * RecipesPerPage;
            for (int i = 0; i < RecipesPerPage && start + i < recipes.Length; i++)
            {
                ResourceKind kind = recipes[start + i];
                var recipe = RecipeCatalog.Get(kind);
                Rect rect = layout.Recipe(i);
                IslandArt.Draw(rect, ArtSurface.Card, IslandArt.State(true, start + i == craftSelection));
                var art = Art(kind);
                float left = art ? Mathf.Min(rect.height, rect.width * .25f) : 0f;
                if (art) GUI.DrawTexture(new Rect(rect.x + 2, rect.y + 2, left - 4, rect.height - 4), art, ScaleMode.ScaleToFit, true);
                var label = new Rect(rect.x + left + 2, rect.y + 1, rect.width - left - 4, rect.height * .59f);
                GameplayHud.Label(label, ItemCatalog.Get(kind).Name, rect.height * .34f, IslandTheme.TextColor, emphasis: true);
                string reason = CraftBlockReason(recipe, 1);
                label.y = rect.y + rect.height * .6f;
                label.height = rect.height * .36f;
                GameplayHud.Label(label, reason.Length == 0 ? "Доступно" : !IsLearned(recipe) ? "Не изучено" :
                    recipe.Station == CraftStation.Forge && !CanUseForge ? "Нужна кузница" : reason, rect.height * .29f,
                    reason.Length == 0 ? IslandTheme.MutedText : IslandTheme.Accent);
            }
            InventoryButton(layout.Page(0), "Назад", craftPage > 0);
            GameplayHud.Label(layout.Page(1), $"{craftPage + 1} / {CraftPages}  •  {recipes.Length}", layout.Safe.height * .03f, IslandTheme.TextColor);
            InventoryButton(layout.Page(2), "Далее", craftPage + 1 < CraftPages);

            GameplayHud.Panel(layout.Detail);
            string block = "";
            if (recipes.Length > 0)
            {
                var recipe = RecipeCatalog.Get(recipes[craftSelection]);
                block = CraftBlockReason(recipe, craftQuantity);
                DrawCraftDetails(layout, recipe, block);
            }
            else GameplayHud.WrappedLabel(layout.Detail, "Нет выбранного рецепта", layout.Safe.height * .04f);
            string hint = !string.IsNullOrEmpty(inventoryMessage) ? inventoryMessage : block.Length > 0 ? block :
                SandboxNetwork.RequestedMode != 0 ? "Предметы выдаются сразу" : $"Очередь: {jobs.Count} / {QueueLimit}";
            messageFeedback.Draw(layout.Status, inventoryMessage,
                block.Length > 0 || outputBlocked ? ArtSurface.Error : ArtSurface.Notice);
            GameplayHud.WrappedLabel(layout.Status, hint, layout.Safe.height * .034f);
            DrawQueueStrip(true);
        }

        private void DrawCraftDetails(CraftLayout layout, CraftRecipe recipe, string block)
        {
            float font = layout.Safe.height * .035f;
            GameplayHud.Label(layout.Name, ItemCatalog.Get(recipe.Output).Name, font * 1.15f, IslandTheme.Accent, emphasis: true);
            GameplayHud.WrappedLabel(layout.Description, ItemDescription(recipe.Output), font * .85f);
            bool sandbox = SandboxNetwork.RequestedMode != 0;
            string station = sandbox ? "Свободный крафт" : recipe.Station == CraftStation.Hand ? "Изготовление вручную" :
                CanUseForge ? "Кузница рядом" : "Требуется кузница поблизости";
            GameplayHud.Label(layout.Station, sandbox ? station : station + "  •  Запас / расход",
                font * .85f, IslandTheme.MutedText);
            if (sandbox)
                GameplayHud.WrappedLabel(layout.R(.573f, .423f, .389f, .105f),
                    $"Без затрат материалов\nМожно разместить предметов: {FreeFor(recipe.Output)}", font);
            else
            {
                DrawCraftCost(layout.Cost(0), ResourceKind.Wood, recipe.Wood * craftQuantity);
                DrawCraftCost(layout.Cost(1), ResourceKind.Stone, recipe.Stone * craftQuantity);
                DrawCraftCost(layout.Cost(2), ResourceKind.Metal, recipe.Metal * craftQuantity);
            }
            GameplayHud.Label(layout.Duration, sandbox ? "Выдача сразу" : $"Время: {recipe.Seconds * craftQuantity:F0} сек.  •  Выход: {craftQuantity}",
                font * .83f, IslandTheme.MutedText);
            InventoryButton(layout.Quantity(0), "−", craftQuantity > 1);
            GameplayHud.Label(layout.Quantity(1), craftQuantity.ToString(), font * 1.25f, IslandTheme.TextColor, emphasis: true);
            InventoryButton(layout.Quantity(2), "+", craftQuantity < QueueLimit);
            InventoryButton(layout.Quantity(3), "Макс.", MaxCraft(recipe) > 0);
            InventoryButton(layout.Action, block.Length == 0 ? (sandbox ? "Получить ×" : "В очередь ×") + craftQuantity :
                block, block.Length == 0, true);
        }

        private void DrawCraftCost(Rect rect, ResourceKind kind, int required)
        {
            int available = Count(kind);
            GameplayHud.Panel(rect);
            rect = DrawInlineItemArt(rect, kind);
            GameplayHud.Label(new Rect(rect.x, rect.y, rect.width, rect.height * .45f), (kind == ResourceKind.Metal ? "Металл" : ItemCatalog.Get(kind).Name),
                rect.height * .29f, IslandTheme.MutedText);
            GameplayHud.Label(new Rect(rect.x, rect.y + rect.height * .45f, rect.width, rect.height * .52f),
                required == 0 ? "—" : $"{available} / {required}", rect.height * .34f,
                available >= required ? IslandTheme.TextColor : IslandTheme.Accent, emphasis: true);
        }

#if UNITY_EDITOR
        internal void CheckResearchUiSafeArea()
        {
            foreach (Rect safe in new[]
            {
                GameplayHudLayout.Current.Safe, new Rect(0, 0, 480, 240), new Rect(0, 0, 568, 320),
                new Rect(40, 12, 844, 366), new Rect(80, 40, 2300, 1060),
                new Rect(80, 20, 1120, 700), new Rect(160, 40, 1780, 850),
                new Rect(0, 0, 1024, 768), new Rect(48, 24, 320, 568)
            })
            {
                var layout = new CraftLayout(safe);
                var hud = new GameplayHudLayout(safe);
                void CheckGroup(Rect area, System.Collections.Generic.List<Rect> elements)
                {
                    for (int i = 0; i < elements.Count; i++)
                    {
                        Rect rect = elements[i];
                        if (rect.width <= 0f || rect.height <= 0f || rect.xMin < area.xMin - .01f ||
                            rect.yMin < area.yMin - .01f || rect.xMax > area.xMax + .01f || rect.yMax > area.yMax + .01f)
                            throw new System.InvalidOperationException("Элемент крафта или исследования вне безопасной области");
                        for (int j = 0; j < i; j++)
                            if (rect.Overlaps(elements[j]))
                                throw new System.InvalidOperationException("Перекрытие элементов крафта или исследования");
                    }
                }
                var craft = new System.Collections.Generic.List<Rect>
                    { layout.Search, layout.Clear, layout.Detail, layout.Status, layout.Cancel };
                var research = new System.Collections.Generic.List<Rect>
                    { layout.ResearchTitle, layout.ResearchClose, layout.ResearchResources, layout.ResearchStatus, layout.ResearchConfirm };
                for (int i = 0; i < 6; i++)
                {
                    craft.Add(hud.Tab((HudTab)i));
                    research.Add(hud.Tab((HudTab)i));
                }
                for (int i = 0; i < CraftCategories.Length; i++) craft.Add(layout.Category(i));
                for (int i = 0; i < RecipesPerPage; i++) craft.Add(layout.Recipe(i));
                for (int i = 0; i < QueueLimit; i++) craft.Add(layout.Job(i));
                for (int i = 0; i < 3; i++)
                {
                    craft.Add(layout.Page(i));
                    research.Add(layout.ResearchNode(i));
                }
                CheckGroup(safe, craft);
                CheckGroup(safe, research);
                var details = new System.Collections.Generic.List<Rect>
                    { layout.Name, layout.Description, layout.Station, layout.Duration, layout.Action };
                for (int i = 0; i < 3; i++) details.Add(layout.Cost(i));
                for (int i = 0; i < 4; i++) details.Add(layout.Quantity(i));
                CheckGroup(layout.Detail, details);
                var inventory = new InventoryLayout(hud);
                var furnace = new System.Collections.Generic.List<Rect>
                    { inventory.NameField, inventory.NameSave, inventory.FurnaceToggle, inventory.Transfer,
                        inventory.Row(inventory.Side, 4.28f, .29f), inventory.Row(inventory.Side, 6.16f, .72f) };
                for (int i = 0; i < 4; i++) furnace.Add(inventory.StorageSlot(i, true));
                CheckGroup(inventory.Side, furnace);
                CheckGroup(safe, new System.Collections.Generic.List<Rect>
                    { layout.StationEntry(true, true), layout.StationEntry(false, true),
                        StorageOpenButton(hud), hud.Vitals, hud.Network });
                CheckGroup(safe, new System.Collections.Generic.List<Rect>
                    { layout.StationEntry(true, false), StorageOpenButton(hud), hud.Vitals, hud.Network });
            }
            Rect actual = CraftPanel.Safe;
            void CheckContained(Rect rect)
            {
                if (rect.xMin < actual.xMin - .01f || rect.yMin < actual.yMin - .01f ||
                    rect.xMax > actual.xMax + .01f || rect.yMax > actual.yMax + .01f)
                    throw new System.InvalidOperationException("Элемент инвентаря вне безопасной области");
            }
            foreach (Rect rect in new[] { ToggleRect, CraftToggleRect, LockRect, LockUpgradeRect, PickupRect,
                InventoryPanel.Pack, InventoryPanel.Side, SplitRect, DropRect, SortRect, QuickStorageTransferRect,
                StorageUpgradeRect, StoragePageBackRect, StoragePageNextRect, ContainerNameRect,
                ContainerNameSaveRect, FurnaceToggleRect }) CheckContained(rect);
            for (int i = 0; i < EquipmentNames.Length; i++) CheckContained(EquipmentRect(i));
            for (int i = 0; i < Capacity; i++) CheckContained(SlotRect(i, i >= HotbarSize));
            for (int i = 0; i < 12; i++) CheckContained(StorageSlotRect(i));
        }

        internal void CheckCraftPresentation()
        {
            // This check uses an inactive temporary player and in-memory UI state.
            var axe = RecipeCatalog.Get(ResourceKind.StoneAxe);
            jobs.Enqueue(axe);
            jobs.Enqueue(axe);
            selectedCraftJob = 1;
            selectedCraftQueue = jobs.ToArray();
            if (!CraftJobSelectionValid())
                throw new System.InvalidOperationException("Не выбрано второе одинаковое задание");
            jobs.Dequeue();
            if (CraftJobSelectionValid())
                throw new System.InvalidOperationException("После завершения задания сохранён устаревший выбор");
            ClearCraftJobSelection();
            jobs.Clear();
            if (CraftJobSelectionValid())
                throw new System.InvalidOperationException("Выбрано задание в пустой очереди");
            int mode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                kinds[0] = ResourceKind.Wood;
                counts[0] = axe.Wood * 2;
                if (MaxCraft(axe) != 2 || CraftBlockReason(axe, 2).Length != 0 ||
                    CraftBlockReason(axe, 3).Length == 0)
                    throw new System.InvalidOperationException("Неверное отображение количества и стоимости рецепта");
                if (CraftBlockReason(RecipeCatalog.Get(ResourceKind.WoodenSpear), 1).Length == 0)
                    throw new System.InvalidOperationException("Доступен неизученный рецепт");
                SandboxNetwork.RequestedMode = 1;
                if (CraftBlockReason(RecipeCatalog.Get(ResourceKind.WoodenSpear), 1).Length != 0)
                    throw new System.InvalidOperationException("Свободный крафт требует исследования или кузницы");
            }
            finally
            {
                SandboxNetwork.RequestedMode = mode;
                counts[0] = 0;
                saveReady = false;
            }
        }
#endif

        private void DrawQueueStrip(bool full)
        {
            if (jobs.Count == 0)
            {
                craftMeter.Sample(0f, Time.unscaledTime, true);
                if (!full) return;
            }
            if (!full)
            {
                if (Event.current.type != EventType.Repaint) return;
                var job = jobs.Peek();
                Rect rect = GameplayHudLayout.Current.CompactVitals(MirroredHud, UsesTouchHud);
                GameplayHud.Panel(rect);
                string status = outputBlocked ? "Нет места" : Mathf.CeilToInt(craftRemaining) + " с";
                GameplayHud.Label(rect, $"Крафт: {ItemCatalog.Get(job.Output).Name} • {status} • {jobs.Count} из {QueueLimit}",
                    rect.height * .6f, IslandTheme.TextColor);
                float progress = Mathf.Clamp01(1f - craftRemaining / Mathf.Max(.01f, job.Seconds));
                IslandArt.Progress(new Rect(rect.x + 2f, rect.yMax - rect.height * .08f, rect.width - 4f, rect.height * .08f),
                    craftMeter.Sample(progress, Time.unscaledTime, true),
                    outputBlocked ? ArtSurface.ProgressError : ArtSurface.Amber, !outputBlocked);
                return;
            }
            var layout = CraftPanel;
            bool validSelection = CraftJobSelectionValid();
            if (jobs.Count == 0)
            {
                Rect empty = layout.R(.025f, .835f, .734f, .14f);
                GameplayHud.Panel(empty);
                GameplayHud.Label(empty, "Очередь пуста", layout.Safe.height * .04f, IslandTheme.MutedText);
            }
            int i = 0;
            foreach (var job in jobs)
            {
                if (i >= QueueLimit) break;
                Rect rect = layout.Job(i);
                IslandArt.Draw(rect, ArtSurface.Card, IslandArt.State(true, validSelection && selectedCraftJob == i));
                Rect content = DrawInlineItemArt(new Rect(rect.x + 2, rect.y, rect.width - 4, rect.height * .58f), job.Output);
                GameplayHud.WrappedLabel(content,
                    ItemCatalog.Get(job.Output).Name, rect.height * .24f);
                string state = i == 0 ? (outputBlocked ? "Нет места" : Mathf.CeilToInt(craftRemaining) + " с") : "Ожидает";
                GameplayHud.Label(new Rect(rect.x, rect.y + rect.height * .6f, rect.width, rect.height * .26f),
                    state, rect.height * .23f, IslandTheme.MutedText);
                float progress = i == 0 ? Mathf.Clamp01(1f - craftRemaining / Mathf.Max(.01f, job.Seconds)) : 0f;
                var bar = new Rect(rect.x + 2, rect.yMax - rect.height * .09f, rect.width - 4, rect.height * .065f);
                IslandArt.Progress(bar, i == 0 ? craftMeter.Sample(progress, Time.unscaledTime, true) : 0f,
                    i == 0 && outputBlocked ? ArtSurface.ProgressError : ArtSurface.Amber, i == 0 && !outputBlocked);
                i++;
            }
            InventoryButton(layout.Cancel, validSelection ? "Отменить задание" : $"Очередь: {jobs.Count} / {QueueLimit}", validSelection);
        }
    }
}
