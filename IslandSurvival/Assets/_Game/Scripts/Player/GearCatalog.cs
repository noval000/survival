using System;

namespace IslandSurvival.Player
{
    // Equipment slots follow the existing five-slot panel (Шапка, Куртка,
    // Штаны, Ботинки, Рюкзак). Armor pieces reduce incoming damage; the
    // backpack extends the carried inventory (the capacity bonus is exposed
    // through PlayerInventory.BackpackBonus and wired to the main grid in a
    // follow-up that migrates the fixed slot arrays).
    public enum EquipSlot { Head = 0, Body = 1, Legs = 2, Feet = 3, Backpack = 4 }

    public enum GearKind
    {
        ClothCap, ClothJacket, ClothPants, ClothBoots,
        SmallPack, MediumPack, LargePack, HikingPack
    }

    public sealed class GearDefinition
    {
        public readonly string Id;
        public readonly string Name;
        public readonly EquipSlot Slot;
        public readonly int Armor;
        public readonly int BackpackBonus;

        public GearDefinition(string id, string name, EquipSlot slot, int armor = 0, int backpackBonus = 0)
        {
            Id = id;
            Name = name;
            Slot = slot;
            Armor = armor;
            BackpackBonus = backpackBonus;
        }
    }

    public static class GearCatalog
    {
        public const int SlotCount = 5;

        private static readonly GearDefinition ClothCap =
            new GearDefinition("cloth_cap", "Шапка", EquipSlot.Head, armor: 2);
        private static readonly GearDefinition ClothJacket =
            new GearDefinition("cloth_jacket", "Куртка", EquipSlot.Body, armor: 4);
        private static readonly GearDefinition ClothPants =
            new GearDefinition("cloth_pants", "Штаны", EquipSlot.Legs, armor: 3);
        private static readonly GearDefinition ClothBoots =
            new GearDefinition("cloth_boots", "Ботинки", EquipSlot.Feet, armor: 2);
        private static readonly GearDefinition SmallPack =
            new GearDefinition("small_pack", "Малый рюкзак", EquipSlot.Backpack, backpackBonus: 6);
        private static readonly GearDefinition MediumPack =
            new GearDefinition("medium_pack", "Средний рюкзак", EquipSlot.Backpack, backpackBonus: 12);
        private static readonly GearDefinition LargePack =
            new GearDefinition("large_pack", "Большой рюкзак", EquipSlot.Backpack, backpackBonus: 18);
        private static readonly GearDefinition HikingPack =
            new GearDefinition("hiking_pack", "Походный рюкзак", EquipSlot.Backpack, backpackBonus: 24);

        public static GearDefinition Get(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.ClothCap: return ClothCap;
                case GearKind.ClothJacket: return ClothJacket;
                case GearKind.ClothPants: return ClothPants;
                case GearKind.ClothBoots: return ClothBoots;
                case GearKind.SmallPack: return SmallPack;
                case GearKind.MediumPack: return MediumPack;
                case GearKind.LargePack: return LargePack;
                case GearKind.HikingPack: return HikingPack;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static bool FitsSlot(GearKind kind, EquipSlot slot) => Get(kind).Slot == slot;

        // Single source of truth for the total armor of an equipped set, shared by
        // the local player (PlayerInventory.ArmorRating) and the LAN host's peer
        // armor reduction (SandboxNetwork.PeerArmorRating).
        public static int ArmorRatingOf(GearKind?[] equipped)
        {
            if (equipped == null) return 0;
            int total = 0;
            for (int i = 0; i < equipped.Length; i++)
                if (equipped[i].HasValue) total += Get(equipped[i].Value).Armor;
            return total;
        }

#if UNITY_EDITOR
        internal static void CheckGearCatalog()
        {
            foreach (GearKind kind in Enum.GetValues(typeof(GearKind)))
            {
                var first = Get(kind);
                var second = Get(kind);
                if (!ReferenceEquals(first, second) || string.IsNullOrEmpty(first.Id) ||
                    string.IsNullOrEmpty(first.Name) || !Enum.IsDefined(typeof(EquipSlot), first.Slot))
                    throw new InvalidOperationException("Некорректное или не кэшированное снаряжение: " + kind);
                if ((first.Armor > 0) == (first.BackpackBonus > 0))
                    throw new InvalidOperationException("Снаряжение должно давать либо броню, либо вместимость: " + kind);
                if (first.Armor < 0 || first.BackpackBonus < 0)
                    throw new InvalidOperationException("Отрицательный эффект снаряжения: " + kind);
                if (first.Slot == EquipSlot.Backpack && first.BackpackBonus <= 0)
                    throw new InvalidOperationException("Рюкзак без бонуса вместимости: " + kind);
                if (first.Slot != EquipSlot.Backpack && first.Armor <= 0)
                    throw new InvalidOperationException("Броня без показателя защиты: " + kind);
            }
            if (SlotCount != Enum.GetValues(typeof(EquipSlot)).Length)
                throw new InvalidOperationException("Число слотов экипировки не совпадает с перечислением");
            if (Get(GearKind.HikingPack).BackpackBonus != 24 || Get(GearKind.ClothJacket).Armor != 4)
                throw new InvalidOperationException("Неверные значения бонусов снаряжения");
        }
#endif
    }

    // Crafting recipes produce worn gear directly: there is no unequipped gear
    // pile, and the fixed equipment slots are the only storage (see the comment
    // in PlayerInventory: "Worn gear lives only in the equipment slots"). A
    // recipe therefore equips its output immediately after paying materials.
    public sealed class GearRecipe
    {
        public readonly GearKind Output;
        public readonly int Wood, Stone, Metal;
        public readonly CraftStation Station;

        public GearRecipe(GearKind output, int wood, int stone, int metal = 0,
            CraftStation station = CraftStation.Hand)
        {
            Output = output;
            Wood = wood;
            Stone = stone;
            Metal = metal;
            Station = station;
        }
    }

    public static class GearRecipeCatalog
    {
        private static readonly GearRecipe ClothCap = new GearRecipe(GearKind.ClothCap, 20, 0);
        private static readonly GearRecipe ClothJacket = new GearRecipe(GearKind.ClothJacket, 40, 0);
        private static readonly GearRecipe ClothPants = new GearRecipe(GearKind.ClothPants, 30, 0);
        private static readonly GearRecipe ClothBoots = new GearRecipe(GearKind.ClothBoots, 25, 0);
        private static readonly GearRecipe SmallPack = new GearRecipe(GearKind.SmallPack, 30, 0);
        private static readonly GearRecipe MediumPack = new GearRecipe(GearKind.MediumPack, 50, 10);
        private static readonly GearRecipe LargePack = new GearRecipe(GearKind.LargePack, 60, 20, metal: 20, station: CraftStation.Forge);
        private static readonly GearRecipe HikingPack = new GearRecipe(GearKind.HikingPack, 80, 30, metal: 30, station: CraftStation.Forge);

        public static GearRecipe Get(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.ClothCap: return ClothCap;
                case GearKind.ClothJacket: return ClothJacket;
                case GearKind.ClothPants: return ClothPants;
                case GearKind.ClothBoots: return ClothBoots;
                case GearKind.SmallPack: return SmallPack;
                case GearKind.MediumPack: return MediumPack;
                case GearKind.LargePack: return LargePack;
                case GearKind.HikingPack: return HikingPack;
                default: return null;
            }
        }

#if UNITY_EDITOR
        internal static void CheckGearRecipes()
        {
            foreach (GearKind kind in Enum.GetValues(typeof(GearKind)))
            {
                var first = Get(kind);
                var second = Get(kind);
                if (!ReferenceEquals(first, second) || first == null || first.Output != kind)
                    throw new InvalidOperationException("Некорректный или не кэшированный рецепт снаряжения: " + kind);
                if (first.Wood < 0 || first.Stone < 0 || first.Metal < 0)
                    throw new InvalidOperationException("Отрицательная стоимость снаряжения: " + kind);
                if (first.Wood + first.Stone + first.Metal <= 0)
                    throw new InvalidOperationException("Пустая стоимость снаряжения: " + kind);
                if (!Enum.IsDefined(typeof(CraftStation), first.Station))
                    throw new InvalidOperationException("Неверная станция снаряжения: " + kind);
                var definition = GearCatalog.Get(kind);
                if (first.Metal > 0 && first.Station != CraftStation.Forge)
                    throw new InvalidOperationException("Металлическое снаряжение требует кузницы: " + kind);
            }
            if (Get(GearKind.HikingPack).Metal != 30 || Get(GearKind.ClothJacket).Wood != 40)
                throw new InvalidOperationException("Неверные значения стоимости снаряжения");
        }
#endif
    }
}
