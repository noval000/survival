using System;

namespace IslandSurvival.Player
{
    public enum CraftStation { Hand, Forge }
    public sealed class ItemDefinition
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int StackLimit, Durability;
        public ItemDefinition(string id, string name, int stackLimit, int durability = 0)
        { Id = id; Name = name; StackLimit = stackLimit; Durability = durability; }
    }

    public static class ItemCatalog
    {
        private static readonly ItemDefinition Scrap = new ItemDefinition("scrap", "Лом", 50, 0);
        private static readonly ItemDefinition Webbing = new ItemDefinition("webbing", "Стропа", 30, 0);
        private static readonly ItemDefinition Ferrule = new ItemDefinition("ferrule", "Втулка", 30, 0);
        private static readonly ItemDefinition Cleaver = new ItemDefinition("cleaver", "Тесак", 1, 95);
        private static readonly ItemDefinition Cudgel = new ItemDefinition("cudgel", "Дубинка", 1, 125);
        private static readonly ItemDefinition Harpoon = new ItemDefinition("harpoon", "Гарпун", 1, 85);
        private static readonly ItemDefinition RaidGrenade = new ItemDefinition("raid_grenade", "Рейдовая граната", 5);
        private static readonly ItemDefinition RaidCharge = new ItemDefinition("raid_charge", "Заряд С-4", 3);
        private static readonly ItemDefinition SleepingBag = new ItemDefinition("sleeping_bag", "Спальный мешок", 1);
        private static readonly ItemDefinition Berries = new ItemDefinition("berries", "Ягоды", 20);
        private static readonly ItemDefinition CookedBerries = new ItemDefinition("cooked_berries", "Запечённые ягоды", 20);
        private static readonly ItemDefinition DrinkingWater = new ItemDefinition("drinking_water", "Питьевая вода", 10);
        private static readonly ItemDefinition Bandage = new ItemDefinition("bandage", "Бинт", 10);
        private static readonly ItemDefinition IronOre = new ItemDefinition("iron_ore", "Железная руда", 500);
        private static readonly ItemDefinition Metal = new ItemDefinition("metal", "Металлический слиток", 500);
        private static readonly ItemDefinition Charcoal = new ItemDefinition("charcoal", "Древесный уголь", 500);
        private static readonly ItemDefinition FurnaceDefinition = new ItemDefinition("furnace", "Печь", 5);
        public static ItemDefinition Get(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Scrap: return Scrap;
                case ResourceKind.Webbing: return Webbing;
                case ResourceKind.Ferrule: return Ferrule;
                case ResourceKind.Cleaver: return Cleaver;
                case ResourceKind.Cudgel: return Cudgel;
                case ResourceKind.Harpoon: return Harpoon;
                case ResourceKind.RaidGrenade: return RaidGrenade;
                case ResourceKind.RaidCharge: return RaidCharge;
                case ResourceKind.SleepingBag: return SleepingBag;
                case ResourceKind.Berries: return Berries;
                case ResourceKind.CookedBerries: return CookedBerries;
                case ResourceKind.DrinkingWater: return DrinkingWater;
                case ResourceKind.Bandage: return Bandage;
                case ResourceKind.Lockpick: return Lockpick;
                case ResourceKind.IronOre: return IronOre;
                case ResourceKind.Metal: return Metal;
                case ResourceKind.Charcoal: return Charcoal;
                case ResourceKind.Furnace: return FurnaceDefinition;
                case ResourceKind.Wood: return Wood;
                case ResourceKind.Stone: return Stone;
                case ResourceKind.StoneAxe: return Axe;
                case ResourceKind.StonePickaxe: return Pickaxe;
                case ResourceKind.ResearchTable: return ResearchTable;
                case ResourceKind.WeaponForge: return WeaponForge;
                case ResourceKind.BuildingHammer: return BuildingHammer;
                case ResourceKind.WoodenSpear: return WoodenSpear;
                case ResourceKind.ClaimCore: return ClaimCore;
                case ResourceKind.WoodenStorage: return WoodenStorage;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        private static readonly ItemDefinition Lockpick = new ItemDefinition("lockpick", "Отмычка", 5);
        private static readonly ItemDefinition ClaimCore = new ItemDefinition("claim_core", "Сердце убежища", 1);
        private static readonly ItemDefinition ResearchTable = new ItemDefinition("research_table", "Исследовательский стол", 5, 0);
        private static readonly ItemDefinition WeaponForge = new ItemDefinition("weapon_forge", "Кузница", 5, 0);
        private static readonly ItemDefinition BuildingHammer = new ItemDefinition("building_hammer", "Молоток", 1, 100);
        private static readonly ItemDefinition WoodenSpear = new ItemDefinition("wooden_spear", "Копьё", 1, 80);
        private static readonly ItemDefinition WoodenStorage = new ItemDefinition("wooden_storage", "Деревянный ящик", 5, 0);
        private static readonly ItemDefinition Wood = new ItemDefinition("wood", "Дерево", 1000);
        private static readonly ItemDefinition Stone = new ItemDefinition("stone", "Камень", 1000);
        private static readonly ItemDefinition Axe = new ItemDefinition("stone_axe", "Топор", 1, 60);
        private static readonly ItemDefinition Pickaxe = new ItemDefinition("stone_pickaxe", "Кирка", 1, 60);

#if UNITY_EDITOR
        internal static void CheckDefinitions()
        {
            foreach (ResourceKind kind in Enum.GetValues(typeof(ResourceKind)))
            {
                var first = Get(kind);
                var second = Get(kind);
                if (!ReferenceEquals(first, second) || string.IsNullOrEmpty(first.Id) ||
                    string.IsNullOrEmpty(first.Name) || first.StackLimit <= 0 || first.Durability < 0)
                    throw new InvalidOperationException("Некорректное или не кэшированное описание предмета: " + kind);
            }
        }
#endif
    }

    public sealed class CraftRecipe
    {
        public readonly ResourceKind Output;
        public readonly int Wood, Stone, Metal;
        public readonly float Seconds;
        public readonly CraftStation Station;
        public readonly bool RequiresResearch;
        public readonly ResourceKind Component;
        public readonly int Units;
        public CraftRecipe(ResourceKind output, int wood, int stone, CraftStation station = CraftStation.Hand, bool requiresResearch = false, float seconds = 10f, int metal = 0,
            ResourceKind component = ResourceKind.Wood, int units = 0)
        { Component = component; Units = units; Output = output; Wood = wood; Stone = stone; Metal = metal; Station = station; RequiresResearch = requiresResearch; Seconds = seconds; }
    }

    public static class RecipeCatalog
    {
        private static readonly CraftRecipe Cleaver = new CraftRecipe(ResourceKind.Cleaver, 15, 0,
            CraftStation.Forge, true, 24f, 12, ResourceKind.Scrap, 4);
        private static readonly CraftRecipe Cudgel = new CraftRecipe(ResourceKind.Cudgel, 55, 10,
            CraftStation.Hand, true, 12f, 0, ResourceKind.Webbing, 2);
        private static readonly CraftRecipe Harpoon = new CraftRecipe(ResourceKind.Harpoon, 65, 0,
            CraftStation.Forge, true, 35f, 20, ResourceKind.Ferrule, 3);
        private static readonly CraftRecipe Furnace = new CraftRecipe(ResourceKind.Furnace, 100, 200, seconds: 45f);
        private static readonly CraftRecipe Lockpick = new CraftRecipe(ResourceKind.Lockpick, 0, 0, seconds: 1800f, metal: 20);
        private static readonly CraftRecipe ClaimCore = new CraftRecipe(ResourceKind.ClaimCore, 150, 30, seconds: 30f);
        private static readonly CraftRecipe Axe = new CraftRecipe(ResourceKind.StoneAxe, 30, 0);
        private static readonly CraftRecipe Pickaxe = new CraftRecipe(ResourceKind.StonePickaxe, 20, 30, seconds: 15f);
        private static readonly CraftRecipe ResearchTable = new CraftRecipe(ResourceKind.ResearchTable, 150, 100, CraftStation.Hand, false, 30f);
        private static readonly CraftRecipe WeaponForge = new CraftRecipe(ResourceKind.WeaponForge, 200, 300, CraftStation.Hand, false, 60f);
        private static readonly CraftRecipe BuildingHammer = new CraftRecipe(ResourceKind.BuildingHammer, 50, 20, CraftStation.Hand, true, 10f);
        private static readonly CraftRecipe WoodenSpear = new CraftRecipe(ResourceKind.WoodenSpear, 80, 20, CraftStation.Forge, true, 20f);
        private static readonly CraftRecipe WoodenStorage = new CraftRecipe(ResourceKind.WoodenStorage, 100, 0, CraftStation.Hand, true, 15f);
        public static CraftRecipe Get(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Cleaver: return Cleaver;
                case ResourceKind.Cudgel: return Cudgel;
                case ResourceKind.Harpoon: return Harpoon;
                case ResourceKind.RaidGrenade: return new CraftRecipe(kind,0,0,CraftStation.Forge,false,60f,100);
                case ResourceKind.RaidCharge: return new CraftRecipe(kind,0,0,CraftStation.Forge,false,120f,300);
                case ResourceKind.SleepingBag: return new CraftRecipe(kind,100,0,seconds:20f);
                case ResourceKind.Bandage: return new CraftRecipe(kind,20,0,seconds:5f);
                case ResourceKind.Furnace: return Furnace;
                case ResourceKind.Lockpick: return Lockpick;
                case ResourceKind.StoneAxe: return Axe;
                case ResourceKind.StonePickaxe: return Pickaxe;
                case ResourceKind.ResearchTable: return ResearchTable;
                case ResourceKind.WeaponForge: return WeaponForge;
                case ResourceKind.BuildingHammer: return BuildingHammer;
                case ResourceKind.WoodenSpear: return WoodenSpear;
                case ResourceKind.ClaimCore: return ClaimCore;
                case ResourceKind.WoodenStorage: return WoodenStorage;
                default: return null;
            }
        }

#if UNITY_EDITOR
        // Recipes gated behind the weapon forge or the research table must stay
        // declared that way, or the runtime gates silently stop applying.
        private static readonly ResourceKind[] ForgeGatedRecipes = {
            ResourceKind.Cleaver, ResourceKind.Harpoon, ResourceKind.WoodenSpear, ResourceKind.RaidGrenade, ResourceKind.RaidCharge
        };
        private static readonly ResourceKind[] ResearchGatedRecipes = {
            ResourceKind.BuildingHammer, ResourceKind.WoodenSpear, ResourceKind.WoodenStorage, ResourceKind.Cleaver, ResourceKind.Cudgel, ResourceKind.Harpoon
        };

        // Deterministic contract for the regular (non-gear) recipe catalog. The
        // live craft loop runs in Play Mode, but a broken catalog entry would
        // corrupt every craft, queue and material spend, so it is checked here.
        internal static void CheckRecipes()
        {
            foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
            {
                var recipe = Get(kind);
                if (recipe == null) continue;
                if (recipe.Output != kind)
                    throw new System.InvalidOperationException("Рецепт выдаёт не тот предмет: " + kind);
                if (recipe.Wood < 0 || recipe.Stone < 0 || recipe.Metal < 0)
                    throw new System.InvalidOperationException("Рецепт с отрицательной стоимостью материалов: " + kind);
                if (recipe.Seconds <= 0 || float.IsNaN(recipe.Seconds) || float.IsInfinity(recipe.Seconds))
                    throw new System.InvalidOperationException("Рецепт с недопустимой длительностью: " + kind);
                if (!System.Enum.IsDefined(typeof(CraftStation), recipe.Station))
                    throw new System.InvalidOperationException("Рецепт с неизвестной станцией: " + kind);
                var item = ItemCatalog.Get(recipe.Output);
                if (item.StackLimit <= 0)
                    throw new System.InvalidOperationException("Рецепт выдаёт предмет без вместимости: " + kind);
            }
            foreach (var kind in ForgeGatedRecipes)
                if (Get(kind) == null || Get(kind).Station != CraftStation.Forge)
                    throw new System.InvalidOperationException("Рецепт кузницы не помечен кузницей: " + kind);
            foreach (var kind in ResearchGatedRecipes)
                if (Get(kind) == null || !Get(kind).RequiresResearch)
                    throw new System.InvalidOperationException("Рецепт исследования не помечен исследованием: " + kind);
        }
#endif
    }
}
