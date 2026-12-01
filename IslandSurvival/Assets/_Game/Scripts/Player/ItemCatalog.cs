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
        public static ItemDefinition Get(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Wood: return Wood;
                case ResourceKind.Stone: return Stone;
                case ResourceKind.StoneAxe: return Axe;
                case ResourceKind.StonePickaxe: return Pickaxe;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        private static readonly ItemDefinition Wood = new ItemDefinition("wood", "Дерево", 1000);
        private static readonly ItemDefinition Stone = new ItemDefinition("stone", "Камень", 1000);
        private static readonly ItemDefinition Axe = new ItemDefinition("stone_axe", "Топор", 1, 60);
        private static readonly ItemDefinition Pickaxe = new ItemDefinition("stone_pickaxe", "Кирка", 1, 60);
    }

    public sealed class CraftRecipe
    {
        public readonly ResourceKind Output;
        public readonly int Wood, Stone;
        public readonly float Seconds;
        public readonly CraftStation Station;
        public readonly bool RequiresResearch;
        public CraftRecipe(ResourceKind output, int wood, int stone, CraftStation station = CraftStation.Hand, bool requiresResearch = false, float seconds = 10f)
        { Output = output; Wood = wood; Stone = stone; Station = station; RequiresResearch = requiresResearch; Seconds = seconds; }
    }

    public static class RecipeCatalog
    {
        private static readonly CraftRecipe Axe = new CraftRecipe(ResourceKind.StoneAxe, 30, 0);
        private static readonly CraftRecipe Pickaxe = new CraftRecipe(ResourceKind.StonePickaxe, 20, 30, seconds: 15f);
        public static CraftRecipe Get(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.StoneAxe: return Axe;
                case ResourceKind.StonePickaxe: return Pickaxe;
                default: return null;
            }
        }
    }
}
