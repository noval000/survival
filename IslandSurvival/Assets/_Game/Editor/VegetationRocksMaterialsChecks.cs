using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R23: vegetation, rocks and natural materials.
    // The environment is already implemented — grass streaming, pine/rock LOD
    // assets, procedural rocks, berry bushes/water springs and the wood/stone/
    // iron/berries/water nodes with respawn. This command validates the
    // deterministic contract without touching scenes, Build Settings or saves:
    // grass geometry and streaming limits, procedural rock geometry, per-biome
    // resource suitability, the pine/rock LOD assets, natural-material respawn
    // and harvest conservation, the tool-dependent gathering yield and the food
    // source instancing batches. The actual rendering and harvesting still
    // require the Mac and Unity 6000.3.29f1.
    public static class VegetationRocksMaterialsChecks
    {
        [MenuItem("Island Survival/Проверить растительность, камни и природные материалы")]
        public static void ValidateVegetationRocksMaterials()
        {
            IslandGrass.CheckGrassStreaming();
            RockModels.CheckRockGeometry();
            IslandEnvironment.CheckBiomeWeights();
            IslandEnvironment.CheckEnvironmentLodAssets();
            ResourceNode.CheckResourceNodeContract();
            ResourceGatherer.CheckGatheringYields();
            IslandFoodVisuals.CheckInstanceBatches();

            EditorUtility.DisplayDialog("Проверка растительности, камней и природных материалов",
                "Проверены контракт растительности (трава, сосны, кусты и источники воды), камней " +
                "(процедурная геометрия и LOD-модели) и природных материалов (добыча дерева, камня, " +
                "железа, ягод и воды, восстановление источников и соответствие биомам). Фактическое " +
                "отображение и добыча подтверждаются в Unity на Mac.",
                "ОК");
        }
    }
}
