using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private const int RecipesPerPage = 6;
        private readonly struct CraftLayout
        {
            internal readonly Rect Safe;
            private readonly float width;
            internal CraftLayout(Rect safe)
            {
                Safe = safe;
                width = Mathf.Min(safe.width * (safe.width < safe.height * 1.5f ? .966f : .872f), safe.height * 1.61f);
            }

            // Modal workspace, from left to right: categories, recipe browser, selected item.
            // Every pointer path uses these same rectangles.
            internal Rect R(float x, float y, float w, float h) =>
                new Rect(Safe.center.x + width * (x - .5f), Safe.y + Safe.height * y, width * w, Safe.height * h);
            internal Rect Card => R(0, .11f, 1, .874f);
            internal Rect Title => R(.019f, .117f, .962f, .057f);
            internal Rect Category(int i) => R(.018f, .19f + i * .086f, .178f, .08f);
            internal Rect Search => R(.211f, .19f, .331f, .08f);
            internal Rect Clear => R(.548f, .19f, .061f, .08f);
            internal Rect Results => R(.211f, .281f, .398f, .414f);
            internal Rect Recipe(int i) => R(.211f + i % 2 * .203f, .281f + i / 2 * .14f, .195f, .131f);
            internal Rect Page(int i) => R(.211f + i * .135f, .706f, .128f, .08f);
            internal Rect Detail => R(.624f, .19f, .358f, .596f);
            private Rect Header => R(.636f, .205f, .334f, .152f);
            internal Rect DetailPicture
            {
                get
                {
                    Rect header = Header;
                    float size = Mathf.Min(header.height, header.width * .28f);
                    return new Rect(header.x, header.center.y - size / 2f, size, size);
                }
            }
            private Rect HeaderText(Rect rect)
            {
                rect.xMin = DetailPicture.xMax + Header.width * .025f;
                return rect;
            }
            internal Rect Name => HeaderText(R(.636f, .205f, .334f, .068f));
            internal Rect Description => HeaderText(R(.636f, .277f, .334f, .08f));
            internal Rect Station => R(.636f, .366f, .334f, .045f);
            internal Rect Cost(int i, int total = 3)
            {
                float step = .34f / Mathf.Max(1, total);
                return R(.636f + i * step, .422f, step - .006f, .107f);
            }
            internal Rect Duration => R(.636f, .54f, .334f, .05f);
            internal Rect Quantity(int i) => R(.636f + i * .085f, .6f, .079f, .08f);
            internal Rect Action => R(.636f, .691f, .334f, .082f);
            internal Rect Status => R(.018f, .796f, .964f, .056f);
            internal Rect Job(int i) => R(.018f + i * .155f, .863f, .149f, .105f);
            internal Rect Cancel => R(.793f, .863f, .189f, .105f);
            internal Rect ResearchTitle => R(.025f, .12f, .72f, .075f);
            internal Rect ResearchClose => R(.765f, .12f, .21f, .075f);
            internal Rect ResearchResources => R(.025f, .21f, .95f, .075f);
            internal Rect ResearchNode(int i) => R(.025f + (i % 3) * .32f, .305f + (i / 3) * .205f, .31f, .195f);
            internal Rect ResearchStatus => R(.025f, .72f, .95f, .095f);
            internal Rect ResearchConfirm => R(.755f, .841f, .22f, .098f);
            internal Rect StationEntry(bool research, bool both) =>
                new Rect(Safe.x + Safe.width * (research || !both ? .61f : .701f),
                    Safe.y + Safe.height * .433f, Safe.width * (both ? .083f : .174f), Safe.height * .076f);
        }

        private CraftLayout CraftPanel => new CraftLayout(GameplayHudLayout.Current.Safe);
        private Rect ResearchEntry => FieldAction(1);
        private Rect ForgeEntry => FieldAction(NearStation(researchStations) ? 2 : 1);
        private bool researchOpen;
        private int researchSelection = -1;
        private static readonly ResourceKind[] ResearchNodes =
            { ResourceKind.BuildingHammer, ResourceKind.WoodenStorage, ResourceKind.WoodenSpear,
              ResourceKind.Cleaver, ResourceKind.Cudgel, ResourceKind.Harpoon };
        private static readonly string[] ResearchBranches = { "Строительство", "Хозяйство", "Оружие", "Кузница", "Вручную", "Кузница" };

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
            IslandArt.DrawStill(layout.Card, ArtSurface.StationPanel);
            float font = layout.Safe.height * .026f;
            StationArtwork.Heading(layout.ResearchTitle, "Исследовательский стол", "research", IslandTheme.Accent);
            InventoryButton(layout.ResearchClose, "Закрыть", true, icon: "close");
            bool sandbox = SandboxNetwork.CreativeMode;
            if (sandbox)
                StationArtwork.Heading(layout.ResearchResources, "Свободный крафт: все рецепты доступны", "learned", CraftArtwork.Ready);
            else
            {
                CraftArtwork.Requirement(StationArtwork.Region(layout.ResearchResources, 0, 0, .49f, 1),
                    Art(ResourceKind.Wood), "Дерево", Count(ResourceKind.Wood), 50);
                CraftArtwork.Requirement(StationArtwork.Region(layout.ResearchResources, .51f, 0, .49f, 1),
                    Art(ResourceKind.Stone), "Камень", Count(ResourceKind.Stone), 25);
            }
            for (int i = 0; i < ResearchNodes.Length; i++)
            {
                Rect rect = layout.ResearchNode(i);
                ResourceKind kind = ResearchNodes[i];
                var recipe = RecipeCatalog.Get(kind);
                bool learned = IsLearned(recipe);
                bool available = ResearchBlockReason(recipe).Length == 0;
                ArtState state = StationArtwork.State(rect, true, i == researchSelection);
                if (!learned && !available && state == ArtState.Normal) state = ArtState.Disabled;
                StationArtwork.ResearchCard(rect, Art(kind), ResearchBranches[i], ItemCatalog.Get(kind).Name,
                    ItemDescription(kind), learned ? "Изучено" : available ? "Можно изучить" : "Недоступно",
                    learned, available, state);
            }
            string reason = researchSelection < 0 ? "Выберите рецепт для исследования" :
                ResearchBlockReason(RecipeCatalog.Get(ResearchNodes[researchSelection]));
            SystemArtwork.Notice(layout.ResearchStatus, string.IsNullOrEmpty(inventoryMessage) ?
                (reason.Length == 0 ? "Будет потрачено 50 дерева и 25 камня" : reason) : inventoryMessage,
                reason.Length > 0 && researchSelection >= 0 ? NoticeTone.Error : NoticeTone.Info,
                font, messageFeedback.Sample(inventoryMessage));
            StationArtwork.Command(layout.ResearchConfirm, researchSelection >= 0 &&
                IsLearned(RecipeCatalog.Get(ResearchNodes[researchSelection])) ? "Уже изучено" : "Изучить рецепт",
                "research", StationArtwork.State(layout.ResearchConfirm, reason.Length == 0, true));
        }

        private int craftSelection;
        private int craftQuantity = 1;
        private TouchScreenKeyboard craftKeyboard;
        private GUIStyle craftSearchStyle;
        private bool craftSearchFocused;
        private CraftRecipe[] selectedCraftQueue;

        // The seventh craft category lists worn gear. Crafting a gear recipe
        // equips the result immediately (see CraftGear), so there is no queue,
        // quantity or output-slot handling for gear.
        private const int GearCategory = 6;
        private static readonly GearKind[] AllGearCraftItems = (GearKind[])System.Enum.GetValues(typeof(GearKind));
        private static readonly string[] GearSlotGlyphs = { "head", "body", "legs", "feet", "pack" };
        private int gearSelection;
        private int gearPage;
        private bool GearCategoryActive => craftCategory == GearCategory;
        private GearKind[] GearCraftItems => FilterGearItems(craftSearch);
        private int GearPages => Mathf.Max(1, (GearCraftItems.Length + RecipesPerPage - 1) / RecipesPerPage);

        private static GearKind[] FilterGearItems(string query)
        {
            var source = AllGearCraftItems;
            string normalized = (query ?? "").Trim();
            if (normalized.Length == 0) return source;
            var matches = new List<GearKind>(source.Length);
            foreach (var kind in source)
                if (GearCatalog.Get(kind).Name.IndexOf(normalized, System.StringComparison.CurrentCultureIgnoreCase) >= 0)
                    matches.Add(kind);
            return matches.ToArray();
        }

        private string GearCraftBlockReason(GearRecipe recipe)
        {
            if (!saveReady) return "Профиль недоступен";
            if (SandboxNetwork.CreativeMode) return "";
            if (recipe.Station == CraftStation.Forge && !CanUseForge) return "Подойдите к кузнице";
            if (Count(ResourceKind.Wood) < recipe.Wood || Count(ResourceKind.Stone) < recipe.Stone ||
                Count(ResourceKind.Metal) < recipe.Metal) return "Не хватает материалов";
            return "";
        }

        private static string GearDescription(GearDefinition definition)
        {
            string slot = EquipmentNames[(int)definition.Slot];
            string effect = definition.Slot == EquipSlot.Backpack
                ? "+" + definition.BackpackBonus + " к вместимости инвентаря"
                : definition.Armor + " к защите";
            return "Слот: " + slot + ". " + effect + ".";
        }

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
            gearSelection = 0;
            gearPage = 0;
        }

        private static ArtState CraftState(Rect rect, bool enabled = true, bool active = false)
        {
            return IslandArt.State(enabled, active, HudArtwork.PointerPressed(rect));
        }

        private static void CraftButton(Rect rect, string title, bool enabled = true, bool active = false, string icon = null)
        {
            if (Event.current.type == EventType.Repaint)
                CraftArtwork.Command(rect, title, CraftState(rect, enabled, active), icon);
        }

        private void DrawCraftSearch(CraftLayout layout)
        {
            if (Application.isMobilePlatform)
            {
                CraftButton(layout.Search, string.IsNullOrEmpty(craftSearch) ? "Поиск рецепта" : craftSearch, icon: "search");
                return;
            }
            if (craftSearchStyle == null) craftSearchStyle = new GUIStyle(GUI.skin.textField);
            craftSearchStyle.fontSize = Mathf.Max(12, Mathf.FloorToInt(layout.Search.height * .33f));
            craftSearchStyle.alignment = TextAnchor.MiddleLeft;
            float iconSize = layout.Search.height * .52f;
            craftSearchStyle.padding.left = Mathf.CeilToInt(layout.Search.height * .9f);
            if (Event.current.type == EventType.MouseDown && !layout.Search.Contains(Event.current.mousePosition))
                GUI.FocusControl(null);
            GUI.SetNextControlName("CraftRecipeSearch");
            SetCraftSearch(GUI.TextField(layout.Search, craftSearch ?? "", 40, craftSearchStyle));
            craftSearchFocused = GUI.GetNameOfFocusedControl() == "CraftRecipeSearch";
            IslandArt.DrawIcon(new Rect(layout.Search.x + layout.Search.height * .2f,
                layout.Search.center.y - iconSize / 2f, iconSize, iconSize), "search", IslandTheme.MutedText);
            if (!craftSearchFocused && string.IsNullOrEmpty(craftSearch))
            {
                Rect prompt = layout.Search;
                prompt.xMin += craftSearchStyle.padding.left;
                GameplayHud.Label(prompt, "Поиск рецепта", craftSearchStyle.fontSize, IslandTheme.MutedText, TextAnchor.MiddleLeft);
            }
        }

        private int MaxCraft(CraftRecipe recipe)
        {
            if (!saveReady) return 0;
            if (SandboxNetwork.CreativeMode) return Mathf.Min(QueueLimit, FreeFor(recipe.Output));
            if (!IsLearned(recipe) || (recipe.Station == CraftStation.Forge && !CanUseForge)) return 0;
            int count = QueueLimit - jobs.Count;
            if (recipe.Wood > 0) count = Mathf.Min(count, Count(ResourceKind.Wood) / recipe.Wood);
            if (recipe.Stone > 0) count = Mathf.Min(count, Count(ResourceKind.Stone) / recipe.Stone);
            if (recipe.Units > 0) count = Mathf.Min(count, Count(recipe.Component) / recipe.Units);
            if (recipe.Metal > 0) count = Mathf.Min(count, Count(ResourceKind.Metal) / recipe.Metal);
            return Mathf.Max(0, count);
        }

        private string CraftBlockReason(CraftRecipe recipe, int quantity)
        {
            if (!saveReady) return "Профиль недоступен";
            if (SandboxNetwork.CreativeMode)
                return FreeFor(recipe.Output) < quantity ? "Нет места в инвентаре" : "";
            if (!IsLearned(recipe)) return "Изучите рецепт за исследовательским столом";
            if (recipe.Station == CraftStation.Forge && !CanUseForge) return "Подойдите к кузнице";
            if (QueueLimit - jobs.Count < quantity) return "Не хватает места в очереди";
            if (recipe.Units > 0 && Count(recipe.Component) < recipe.Units * quantity)
                return "Не хватает: " + ItemCatalog.Get(recipe.Component).Name;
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
            for (int i = 0; i < CraftCategories.Length; i++)
                if (layout.Category(i).Contains(point))
                {
                    SelectCraftCategory(i);
                    inventoryMessage = "";
                    return;
                }
            if (GearCategoryActive) { GearCraftGridTouch(point, layout); return; }
            var recipes = CraftItems;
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
            if (jobs.Count > 0 && layout.Cancel.Contains(point))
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
                string result = SandboxNetwork.CreativeMode ? "Создано" : "Добавлено в очередь";
                inventoryMessage = added == craftQuantity ? $"{result}: {added}" :
                    $"{result}: {added} из {craftQuantity}. Не удалось сохранить все задания";
                return;
            }
            else return;
            inventoryMessage = "";
        }

        private void GearCraftGridTouch(Vector2 point, CraftLayout layout)
        {
            var items = GearCraftItems;
            gearPage = Mathf.Clamp(gearPage, 0, GearPages - 1);
            gearSelection = items.Length > 0 ? Mathf.Clamp(gearSelection, 0, items.Length - 1) : 0;
            int nextPage = layout.Page(0).Contains(point) ? gearPage - 1 :
                layout.Page(2).Contains(point) ? gearPage + 1 : gearPage;
            if (nextPage != gearPage)
            {
                nextPage = Mathf.Clamp(nextPage, 0, GearPages - 1);
                if (nextPage != gearPage) { gearPage = nextPage; gearSelection = gearPage * RecipesPerPage; inventoryMessage = ""; }
                return;
            }
            int start = gearPage * RecipesPerPage;
            for (int i = 0; i < RecipesPerPage && start + i < items.Length; i++)
                if (layout.Recipe(i).Contains(point)) { gearSelection = start + i; inventoryMessage = ""; return; }
            if (items.Length == 0) return;
            var recipe = GearRecipeCatalog.Get(items[gearSelection]);
            if (layout.Action.Contains(point))
            {
                var definition = GearCatalog.Get(recipe.Output);
                if (equippedGear[(int)definition.Slot] == recipe.Output)
                { inventoryMessage = definition.Name + " уже надета"; return; }
                string reason = GearCraftBlockReason(recipe);
                if (reason.Length != 0) { inventoryMessage = reason; return; }
                bool ok = CraftGear(recipe.Output);
                inventoryMessage = ok
                    ? definition.Name + (SandboxNetwork.CreativeMode ? " надета" : " изготовлена и надета")
                    : "Не удалось изготовить снаряжение";
                return;
            }
            inventoryMessage = "";
        }

        private static readonly string[] CraftCategoryIcons = { "bag", "hammer", "attack", "forge", "crate", "shield", "equipment" };

        private void DrawCraftGrid()
        {
            var layout = CraftPanel;
            if (Event.current.type == EventType.Repaint)
            {
                string cardTitle = "Крафт   /   " + CraftCategories[Mathf.Clamp(craftCategory, 0, CraftCategories.Length - 1)];
                string cardReadout = SandboxNetwork.CreativeMode ? "Песочница"
                    : GearCategoryActive ? "Экипировка" : $"Очередь   {jobs.Count} / {QueueLimit}";
                var card = layout.Card;
                if (jobs.Count == 0 || GearCategoryActive) card.yMax = layout.Status.yMax + layout.Safe.height * .016f;
                GameplayHud.Card(card, layout.Title, cardTitle, "hammer", cardReadout, ArtSurface.CraftPanel);
            }
            DrawCraftSearch(layout);
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < CraftCategories.Length; i++)
            {
                Rect category = layout.Category(i);
                CraftArtwork.Category(category, CraftCategories[i], CraftCategoryIcons[i], CraftState(category, active: i == craftCategory));
            }
            CraftButton(layout.Clear, "", !string.IsNullOrEmpty(craftSearch), icon: "close");
            if (GearCategoryActive) { DrawGearCraftGrid(layout); return; }
            var recipes = CraftItems;
            if (recipes.Length == 0)
                CraftArtwork.Empty(layout.Results, "Рецептов нет. Измените запрос или категорию");
            int start = craftPage * RecipesPerPage;
            for (int i = 0; i < RecipesPerPage && start + i < recipes.Length; i++)
            {
                ResourceKind kind = recipes[start + i];
                var recipe = RecipeCatalog.Get(kind);
                Rect rect = layout.Recipe(i);
                string reason = CraftBlockReason(recipe, 1);
                bool available = reason.Length == 0;
                bool selected = start + i == craftSelection;
                bool needsResearch = !available && saveReady && !SandboxNetwork.CreativeMode && !IsLearned(recipe);
                bool needsForge = !available && saveReady && !SandboxNetwork.CreativeMode &&
                    !needsResearch && recipe.Station == CraftStation.Forge && !CanUseForge;
                ArtState state = CraftState(rect, active: selected);
                if (!available && state == ArtState.Normal) state = ArtState.Disabled;
                CraftArtwork.Recipe(rect, Art(kind), ItemCatalog.Get(kind).Name,
                    available ? "Доступно" : needsResearch ? "Не изучено" : needsForge ? "Нужна кузница" : reason,
                    available ? "ready" : needsResearch ? "blueprint" : "shortage",
                    available ? CraftArtwork.Ready : CraftArtwork.Missing,
                    state);
            }
            CraftButton(layout.Page(0), "Назад", craftPage > 0, icon: "back");
            GameplayHud.Label(layout.Page(1), $"{craftPage + 1} / {CraftPages}", layout.Safe.height * .025f, IslandTheme.MutedText);
            CraftButton(layout.Page(2), "Далее", craftPage + 1 < CraftPages, icon: "arrow");

            IslandArt.DrawStill(layout.Detail, ArtSurface.CraftPicture);
            string block = "";
            if (recipes.Length > 0)
            {
                var recipe = RecipeCatalog.Get(recipes[craftSelection]);
                block = CraftBlockReason(recipe, craftQuantity);
                DrawCraftDetails(layout, recipe, block);
            }
            else CraftArtwork.Empty(layout.Detail, "Нет выбранного рецепта");
            string hint = !string.IsNullOrEmpty(inventoryMessage) ? inventoryMessage : block;
            if (!string.IsNullOrEmpty(hint))
                SystemArtwork.Notice(layout.Status, hint, block.Length > 0 || outputBlocked ? NoticeTone.Error : NoticeTone.Info,
                    layout.Safe.height * .025f, messageFeedback.Sample(inventoryMessage));
            else if (jobs.Count > 0)
                GameplayHud.Label(layout.Status, "Выберите задание для отмены", layout.Safe.height * .023f,
                    IslandTheme.MutedText, TextAnchor.MiddleLeft);
            DrawQueueStrip(true);
        }

        private void DrawCraftDetails(CraftLayout layout, CraftRecipe recipe, string block)
        {
            float font = layout.Safe.height * .026f;
            string title = ItemCatalog.Get(recipe.Output).Name;
            CraftArtwork.Picture(layout.DetailPicture, Art(recipe.Output), title);
            GameplayHud.Label(layout.Name, title, font * 1.19f, IslandTheme.TextColor, emphasis: true);
            GameplayHud.WrappedLabel(layout.Description, ItemDescription(recipe.Output), font * .85f);
            bool sandbox = SandboxNetwork.CreativeMode;
            string station = sandbox ? "Свободный крафт" : recipe.Station == CraftStation.Hand ? "Вручную" :
                CanUseForge ? "Кузница" : "Нужна кузница";
            if (recipe.Station == CraftStation.Forge && !sandbox)
                StationArtwork.Heading(layout.Station, station + "  ·  Есть / нужно", "forge",
                    CanUseForge ? CraftArtwork.Ready : CraftArtwork.Missing);
            else CraftArtwork.Signal(layout.Station, "work", sandbox ? station : station + "  ·  Есть / нужно", IslandTheme.MutedText);
            if (sandbox)
            {
                Rect free = layout.Cost(0, 1);
                IslandArt.DrawStill(free, ArtSurface.CraftEnough);
                GameplayHud.WrappedLabel(free,
                    $"Без затрат материалов\nМожно разместить предметов: {FreeFor(recipe.Output)}", font);
            }
            else
            {
                DrawCraftCosts(layout, recipe.Wood * craftQuantity, recipe.Stone * craftQuantity, recipe.Metal * craftQuantity,
                    recipe.Component, recipe.Units * craftQuantity);
            }
            CraftArtwork.Signal(layout.Duration, "waiting",
                sandbox ? "Выдача сразу" : $"{recipe.Seconds * craftQuantity:F0} с   ·   Количество {craftQuantity}", IslandTheme.MutedText);
            CraftArtwork.Quantity(layout.Quantity(0), "minus", CraftState(layout.Quantity(0), craftQuantity > 1));
            IslandArt.DrawStill(layout.Quantity(1), ArtSurface.CraftPicture);
            GameplayHud.Label(layout.Quantity(1), craftQuantity.ToString(), font * 1.25f, IslandTheme.TextColor, emphasis: true);
            CraftArtwork.Quantity(layout.Quantity(2), "plus", CraftState(layout.Quantity(2), craftQuantity < QueueLimit));
            CraftButton(layout.Quantity(3), "Макс.", MaxCraft(recipe) > 0);
            CraftArtwork.Confirm(layout.Action, (sandbox ? "Получить ×" : "Создать ×") + craftQuantity,
                CraftState(layout.Action, block.Length == 0));
        }

        private void DrawGearCraftGrid(CraftLayout layout)
        {
            var items = GearCraftItems;
            gearPage = Mathf.Clamp(gearPage, 0, GearPages - 1);
            gearSelection = items.Length > 0 ? Mathf.Clamp(gearSelection, 0, items.Length - 1) : 0;
            if (items.Length == 0)
                CraftArtwork.Empty(layout.Results, "Снаряжение не найдено");
            int start = gearPage * RecipesPerPage;
            for (int i = 0; i < RecipesPerPage && start + i < items.Length; i++)
            {
                GearKind kind = items[start + i];
                var recipe = GearRecipeCatalog.Get(kind);
                var definition = GearCatalog.Get(kind);
                Rect rect = layout.Recipe(i);
                string reason = GearCraftBlockReason(recipe);
                bool available = reason.Length == 0;
                bool selected = start + i == gearSelection;
                bool worn = equippedGear[(int)definition.Slot] == kind;
                bool needsForge = !available && saveReady && !SandboxNetwork.CreativeMode &&
                    recipe.Station == CraftStation.Forge && !CanUseForge;
                ArtState state = CraftState(rect, active: selected);
                if (!available && state == ArtState.Normal) state = ArtState.Disabled;
                string status = worn && available ? "Надето" :
                    available ? "Доступно" : needsForge ? "Нужна кузница" : reason;
                CraftArtwork.GearRecipe(rect, GearSlotGlyphs[(int)definition.Slot], definition.Name, status,
                    available ? "ready" : "shortage", available ? CraftArtwork.Ready : CraftArtwork.Missing, state);
            }
            CraftButton(layout.Page(0), "Назад", gearPage > 0, icon: "back");
            GameplayHud.Label(layout.Page(1), $"{gearPage + 1} / {GearPages}", layout.Safe.height * .025f, IslandTheme.MutedText);
            CraftButton(layout.Page(2), "Далее", gearPage + 1 < GearPages, icon: "arrow");

            IslandArt.DrawStill(layout.Detail, ArtSurface.CraftPicture);
            if (items.Length > 0) DrawGearCraftDetails(layout, GearRecipeCatalog.Get(items[gearSelection]));
            else CraftArtwork.Empty(layout.Detail, "Нет выбранного снаряжения");
            string selectedReason = items.Length > 0
                ? GearCraftBlockReason(GearRecipeCatalog.Get(items[gearSelection])) : "";
            string hint = !string.IsNullOrEmpty(inventoryMessage) ? inventoryMessage :
                selectedReason.Length > 0 ? selectedReason :
                SandboxNetwork.CreativeMode ? "Снаряжение выдаётся сразу" :
                "Снаряжение надевается сразу после изготовления";
            SystemArtwork.Notice(layout.Status, hint, selectedReason.Length > 0 ? NoticeTone.Error : NoticeTone.Info,
                layout.Safe.height * .034f, messageFeedback.Sample(inventoryMessage));
        }

        private void DrawGearCraftDetails(CraftLayout layout, GearRecipe recipe)
        {
            float font = layout.Safe.height * .026f;
            var definition = GearCatalog.Get(recipe.Output);
            bool sandbox = SandboxNetwork.CreativeMode;
            IslandArt.DrawStill(layout.DetailPicture, ArtSurface.CraftPicture);
            IslandArt.DrawInventoryIcon(IslandMotion.Scale(layout.DetailPicture, .55f),
                GearSlotGlyphs[(int)definition.Slot], IslandTheme.TextColor);
            GameplayHud.Label(layout.Name, definition.Name, font * 1.15f, IslandTheme.Accent, emphasis: true);
            GameplayHud.WrappedLabel(layout.Description, GearDescription(definition), font * .85f);
            string station = sandbox ? "Свободный крафт" : recipe.Station == CraftStation.Hand ? "Изготовление вручную" :
                CanUseForge ? "Кузница рядом" : "Требуется кузница поблизости";
            if (recipe.Station == CraftStation.Forge && !sandbox)
                StationArtwork.Heading(layout.Station, station, "forge",
                    CanUseForge ? CraftArtwork.Ready : CraftArtwork.Missing);
            else CraftArtwork.Signal(layout.Station, "work", station, IslandTheme.MutedText);
            if (sandbox)
            {
                Rect free = layout.Cost(0, 1);
                IslandArt.DrawStill(free, ArtSurface.CraftEnough);
                GameplayHud.WrappedLabel(free, "Без затрат материалов\nСнаряжение выдаётся сразу", font);
            }
            else
            {
                DrawCraftCosts(layout, recipe.Wood, recipe.Stone, recipe.Metal);
            }
            CraftArtwork.Signal(layout.Duration, "waiting", sandbox ? "Выдача сразу" : "Изготовление сразу", IslandTheme.MutedText);
            bool worn = equippedGear[(int)definition.Slot] == recipe.Output;
            bool canEquip = !worn && GearCraftBlockReason(recipe).Length == 0;
            GameplayHud.Label(layout.R(.636f, .6f, .334f, .08f), EquipmentNames[(int)definition.Slot],
                font * .9f, IslandTheme.MutedText);
            CraftArtwork.Confirm(layout.Action, worn ? "Надето" : sandbox ? "Надеть" : "Изготовить и надеть",
                CraftState(layout.Action, canEquip));
        }

        private void DrawCraftCosts(CraftLayout layout, int wood, int stone, int metal,
            ResourceKind component = ResourceKind.Wood, int units = 0)
        {
            int total = (wood > 0 ? 1 : 0) + (stone > 0 ? 1 : 0) + (metal > 0 ? 1 : 0) + (units > 0 ? 1 : 0);
            int i = 0;
            if (wood > 0) DrawCraftCost(layout.Cost(i++, total), ResourceKind.Wood, wood);
            if (stone > 0) DrawCraftCost(layout.Cost(i++, total), ResourceKind.Stone, stone);
            if (metal > 0) DrawCraftCost(layout.Cost(i++, total), ResourceKind.Metal, metal);
            if (units > 0) DrawCraftCost(layout.Cost(i, total), component, units);
        }

        private void DrawCraftCost(Rect rect, ResourceKind kind, int required)
        {
            CraftArtwork.Requirement(rect, Art(kind), kind == ResourceKind.Metal ? "Металл" : ItemCatalog.Get(kind).Name,
                Count(kind), required);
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

                // R30: the craft card and its heading row stay inside the Safe
                // Area, and the heading sits above the first content row.
                void RequireInside(Rect rect)
                {
                    if (rect.width <= 0f || rect.height <= 0f || rect.xMin < safe.xMin - .01f ||
                        rect.yMin < safe.yMin - .01f || rect.xMax > safe.xMax + .01f || rect.yMax > safe.yMax + .01f)
                        throw new System.InvalidOperationException("Карточка или заголовок крафта вне безопасной области");
                }
                RequireInside(layout.Card);
                RequireInside(layout.Title);
                if (!layout.Card.Contains(layout.Title.center) ||
                    layout.Title.Overlaps(layout.Category(0)) || layout.Title.Overlaps(layout.Search) ||
                    layout.Title.Overlaps(layout.Detail))
                    throw new System.InvalidOperationException("Заголовок крафта пересекает содержимое панели");

                var details = new System.Collections.Generic.List<Rect>
                    { layout.DetailPicture, layout.Name, layout.Description, layout.Station, layout.Duration, layout.Action };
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
            if (Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            var current = jobs.Count == 0 ? null : jobs.Peek();
            float target = current == null ? 0f : Mathf.Clamp01(1f - craftRemaining / Mathf.Max(.01f, current.Seconds));
            float progress = craftMeter.Sample(current, target, now);
            if (!full)
            {
                if (current == null) return;
                Rect rect = GameplayHudLayout.Current.QueueReadout(MirroredHud, UsesTouchHud);
                IslandArt.DrawStill(rect, ArtSurface.CraftPanel);
                string status = outputBlocked ? "Нет места" : Mathf.CeilToInt(craftRemaining) + " с";
                CraftArtwork.Signal(CraftArtwork.Region(rect, .04f, .04f, .92f, .64f),
                    outputBlocked ? "shortage" : "work",
                    $"{ItemCatalog.Get(current.Output).Name} • {status} • {jobs.Count} из {QueueLimit}",
                    outputBlocked ? CraftArtwork.Missing : IslandTheme.TextColor);
                CraftArtwork.Progress(CraftArtwork.Region(rect, .04f, .73f, .92f, .18f),
                    progress, outputBlocked, !outputBlocked, now);
                return;
            }
            var layout = CraftPanel;
            bool validSelection = CraftJobSelectionValid();
            int i = 0;
            foreach (var job in jobs)
            {
                if (i >= QueueLimit) break;
                Rect rect = layout.Job(i);
                bool running = i == 0;
                bool blocked = running && outputBlocked;
                string status = running ? (blocked ? "Нет места" : Mathf.CeilToInt(craftRemaining) + " с") : "Ожидает";
                CraftArtwork.Job(rect, Art(job.Output), ItemCatalog.Get(job.Output).Name, status,
                    running ? progress : 0f, running, blocked,
                    CraftState(rect, active: validSelection && selectedCraftJob == i), now);
                i++;
            }
            if (jobs.Count > 0)
                CraftButton(layout.Cancel, "Отменить", validSelection, icon: "close");
        }
    }
}
