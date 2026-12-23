using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R17 (inventory, equipment and quick access). Inventory
    // and quick access were already implemented (24 main + 6 quick slots,
    // transfer/split/sort/merge/durability, hotbar selection). The missing piece
    // was functional equipment: the five slots were decorative. This command
    // checks the deterministic part of that — the gear catalog, equipping and
    // unequipping with rollback, the armor rating and backpack bonus, the save
    // round-trip, the item conservation primitives, and the equipment panel
    // geometry. The live feel and device rendering still require Play Mode on
    // the Mac and on devices; armor wiring into networked combat and backpack
    // capacity expansion are separate follow-ups.
    public static class InventoryEquipmentChecks
    {
        [MenuItem("Island Survival/Проверить инвентарь, экипировку и быстрый доступ")]
        public static void ValidateInventoryEquipmentQuickAccess()
        {
            GearCatalog.CheckGearCatalog();

            var equipmentRoot = new GameObject("Проверка экипировки");
            equipmentRoot.SetActive(false); // Keep Awake from loading the real profile.
            try
            {
                var inventory = equipmentRoot.AddComponent<PlayerInventory>();
                inventory.CheckEquipmentConservation();
                inventory.CheckInventoryConservation();
            }
            finally
            {
                Object.DestroyImmediate(equipmentRoot);
            }

            PlayerInventory.CheckInventoryPanelLayout();

            EditorUtility.DisplayDialog("Проверка инвентаря, экипировки и быстрого доступа",
                "Проверены снаряжение (слоты, надевание/снятие с откатом, броня и вместимость рюкзака, сохранение в профиле), " +
                "сохранность предметов инвентаря (24 основных и 6 быстрых слотов, перенос, разделение, сортировка, объединение, прочность) " +
                "и геометрия панели экипировки. Фактическое поведение на экране и на устройствах подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
