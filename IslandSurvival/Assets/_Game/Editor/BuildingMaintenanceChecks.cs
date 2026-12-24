using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R28: building, placement, upgrade and base maintenance.
    // The placement (foundation snapping, wall/doorway/roof edges), the five
    // pieces and tiers, the upgrade/repair costs and materials, the progressive
    // upkeep rate and the per-tier decay durations were already implemented in
    // HouseBuilder and driven by PlayerInventory. This command validates the
    // deterministic part — the pure derivations the runtime applies on every
    // place/upgrade/repair/upkeep tick — without touching scenes, Build Settings
    // or saves; the actual build flow, tiering and decay still need Play Mode on
    // the Mac and devices.
    public static class BuildingMaintenanceChecks
    {
        [MenuItem("Island Survival/Проверить строительство, размещение, улучшение и обслуживание базы")]
        public static void ValidateBuildingMaintenance()
        {
            HouseBuilder.CheckBuildingContract();
            HouseBuilder.CheckMobileBuildActionLayout();

            EditorUtility.DisplayDialog("Проверка строительства, размещения, улучшения и обслуживания базы",
                "Проверены каталог конструкций и уровней, геометрия размещения (фундамент 3 м, стены/проёмы на краю, " +
                "крыша 3,1 м), стоимость и материалы улучшения и ремонта, прогрессивная ставка содержания, назначение " +
                "ресурсов по уровням и сроки износа. Фактический поток строительства и износ подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
