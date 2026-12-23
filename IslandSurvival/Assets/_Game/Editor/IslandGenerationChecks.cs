using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R21: island generation by seed and biome diversity.
    // The generator (WorldSetupEditor) must be deterministic for a seed, change
    // the island for a different seed and sink the edges below sea level; the
    // resulting heightfield must then yield a diverse island (coast, forest,
    // highland and a moisture-split inland), and the shared classifier
    // (IslandBiomeDistribution) must stay normalized and reach every biome.
    // Like the other release checks this validates the deterministic contract
    // without touching scenes, Build Settings or saves; the actual generated
    // scene still requires the Mac and Unity 6000.3.29f1.
    public static class IslandGenerationChecks
    {
        [MenuItem("Island Survival/Проверить генерацию острова по seed и разнообразие биомов")]
        public static void ValidateIslandGenerationAndBiomes()
        {
            WorldSetupEditor.CheckGenerationDeterminism();
            IslandBiomeDistribution.CheckBiomeDiversity();
            WorldSetupEditor.CheckIslandBiomeDiversity();
            IslandEnvironment.CheckBiomeWeights();

            EditorUtility.DisplayDialog("Проверка генерации острова по seed и разнообразия биомов",
                "Проверены генерация острова по seed (детерминированность, различие по seed и опускание " +
                "краёв под уровень моря) и разнообразие биомов: высотное поле острова даёт берег, лес, " +
                "возвышенности и разделённый влажностью внутренний пояс, а классификатор биомов " +
                "нормализован и достигает всех биомов. Фактическая сцена генерируется на Mac.",
                "ОК");
        }
    }
}
