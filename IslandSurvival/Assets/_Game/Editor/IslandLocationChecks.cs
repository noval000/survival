using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R24: diverse locations and places to explore.
    // The locations framework is a deterministic catalogue of five biome-tied
    // exploration sites (coastal wreck, forest camp, mountain lookout, dry
    // ruins, marsh shack) with Russian names, descriptions and a declared loot
    // list. This command validates the deterministic contract without touching
    // scenes, Build Settings or saves: the catalogue is complete and its loot is
    // valid, the placement yields every kind on a synthetic island (spacing,
    // spawn clearance, seed determinism), and the real seed-39 island hosts a
    // diverse set of sites. The actual 3D landmark models and the loot grant
    // (R25) are separate follow-ups; placement is accepted in Unity on the Mac.
    public static class IslandLocationChecks
    {
        [MenuItem("Island Survival/Проверить разнообразные локации и места исследования")]
        public static void ValidateLocations()
        {
            LocationCatalog.CheckLocationCatalog();
            IslandLocations.CheckPlacementContract();
            WorldSetupEditor.CheckLocationDiversity();

            EditorUtility.DisplayDialog("Проверка разнообразных локаций и мест исследования",
                "Проверены каталог локаций (пять биомных мест с русскими названиями, описаниями и " +
                "содержимым), детерминированное размещение на синтетическом острове (все виды, " +
                "отступы, отступ от точки появления, детерминированность по seed) и разнообразие " +
                "локаций на острове 39. Фактические 3D-модели локаций и выдача содержимого " +
                "подтверждаются отдельно в Unity на Mac.",
                "ОК");
        }
    }
}
