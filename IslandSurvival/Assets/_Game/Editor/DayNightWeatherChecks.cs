using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R27: the day/night cycle, the weather and the
    // atmospheric effects. The cycle (world clock, sun rotation and lighting),
    // the weather (overcast/rain/wind/fog, air temperature and humidity) and
    // the atmospheric effects (rain/snow emitters, fog, sky and ocean
    // materials) were already implemented in IslandAtmosphere and synchronised
    // across LAN players by SandboxNetwork. This command validates the
    // deterministic part — the pure derivations the runtime applies every
    // frame — without touching scenes, Build Settings or saves; the actual sky,
    // fog and precipitation still need Play Mode on the Mac and devices.
    public static class DayNightWeatherChecks
    {
        [MenuItem("Island Survival/Проверить цикл дня и ночи, погоду и атмосферные эффекты")]
        public static void ValidateDayNightWeather()
        {
            IslandAtmosphere.CheckDayNightCycle();
            IslandAtmosphere.CheckWeatherCalculation();
            IslandAtmosphere.CheckAtmosphereAndEnvironment();
            SandboxNetwork.CheckClockSync();

            EditorUtility.DisplayDialog("Проверка цикла дня и ночи, погоды и атмосферных эффектов",
                "Проверены замыкание суток на 24 часа и чередование дня и ночи, движение и возврат солнца, " +
                "температурный профиль дня, русские подписи погоды и сетевая синхронизация часов, а также " +
                "погодный цикл (дождь, шторм, туман, ветер, снег, жара) и атмосферные эффекты (туман, небо, " +
                "солнце, береговая вода). Фактическое отображение подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
