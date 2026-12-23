using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R22: terrain, coast, water, lighting, sky and fog.
    // The environment contract is already implemented (six tiled terrain
    // surfaces, a coastal-depth texture for the ocean shader, the IslandSky and
    // IslandOcean shaders and the runtime atmosphere that drives sun, ambient,
    // fog and water). This command validates the deterministic part: the pure
    // derivations IslandAtmosphere applies to RenderSettings and the ocean/sky
    // materials (fog density, sun direction/colour, twilight, sunlight, coastal
    // depth) plus the committed terrain textures and environment shaders.
    // Like the other release checks it touches no scenes, Build Settings or
    // saves; the actual rendering still requires the Mac and Unity 6000.3.29f1.
    public static class TerrainCoastAtmosphereChecks
    {
        [MenuItem("Island Survival/Проверить рельеф, берег, воду, освещение, небо и туман")]
        public static void ValidateTerrainCoastAtmosphere()
        {
            IslandAtmosphere.CheckAtmosphereAndEnvironment();
            EnvironmentVisualChecks.CheckTerrainSurfaceAssets();

            EditorUtility.DisplayDialog("Проверка рельефа, берега, воды, освещения, неба и тумана",
                "Проверены согласованный контракт окружения: туман остаётся в заданном диапазоне и растёт с " +
                "погодой, направление и цвет солнца корректны для всего цикла суток, глубина прибрежной зоны " +
                "соответствует береговой полосе, а шесть тайловых текстур рельефа и шейдеры неба, воды и травы " +
                "присутствуют и корректны. Фактическое отображение подтверждается в Unity на Mac.",
                "ОК");
        }
    }
}
