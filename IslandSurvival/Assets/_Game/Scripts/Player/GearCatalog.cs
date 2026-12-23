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
}
