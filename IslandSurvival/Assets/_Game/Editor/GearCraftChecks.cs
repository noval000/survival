using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R18 (crafting, stations and containers). Crafting,
    // station and container interfaces were already implemented (recipe
    // catalog, queue, research table, weapon forge, furnace, 12/30/48-slot
    // storage, container naming and quick transfer). The missing piece was
    // obtaining gear through crafting: the five equipment slots were equippable
    // (R17) but had no acquisition path. This command checks the deterministic
    // part of that — the gear recipe catalog, the CraftGear path (materials,
    // forge gate, free LAN grant and save rollback) and the gear craft category
    // in the panel. Live feel and device rendering still require Play Mode on
    // the Mac and on devices; armor wiring into networked combat (R34) and
    // backpack capacity migration are separate follow-ups.
    public static class GearCraftChecks
    {
        [MenuItem("Island Survival/Проверить крафт снаряжения")]
        public static void ValidateGearCrafting()
        {
            GearRecipeCatalog.CheckGearRecipes();

            var root = new GameObject("Проверка крафта снаряжения");
            root.SetActive(false); // Keep Awake from loading the real profile.
            try
            {
                var inventory = root.AddComponent<PlayerInventory>();
                inventory.CheckGearCrafting();
                inventory.CheckResearchUiSafeArea();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            EditorUtility.DisplayDialog("Проверка крафта снаряжения",
                "Проверены каталог рецептов снаряжения, изготовление и надевание с откатом записи (материалы, " +
                "кузница, свободный LAN-крафт), геометрия категории «Снаряжение» и совместимость с существующей панелью крафта. " +
                "Фактическое поведение на экране и на устройствах подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
