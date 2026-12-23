using System;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R20: the mobile controls and the gameplay HUD must
    // stay inside the Safe Area, never overlap, and keep comfortable touch
    // targets across phone and tablet resolutions and on screens with a notch,
    // punch hole or other cutout. Like the other release checks this validates
    // the deterministic contract without touching scenes, Build Settings or
    // saves; actual thumb reach and comfort on real hardware still require
    // Play Mode on the Mac and on devices.
    public static class ResolutionCutoutTabletChecks
    {
        [MenuItem("Island Survival/Проверить управление на разных разрешениях, вырезах и планшетах")]
        public static void ValidateControlsAcrossResolutionsCutoutsAndTablets()
        {
            GameplayHudLayout.CheckControlsAcrossResolutionsCutoutsAndTablets();

            EditorUtility.DisplayDialog("Проверка управления на разных разрешениях, вырезах и планшетах",
                "Проверены сенсорные зоны (джойстик, удар, прыжок, бег) и игровой HUD: на телефонах, " +
                "планшетах и экранах с вырезом они остаются внутри безопасной области, не пересекаются " +
                "между собой и с постоянными элементами и сохраняют компактные пороги касания. Фактическое " +
                "удобство на устройствах подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
