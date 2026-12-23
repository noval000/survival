using System;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R16: reduce panels and fonts while preserving
    // readability and comfortable touch zones. The shared IMGUI font shrinks to
    // the readable floor (IslandTheme.GuiFontSize == Compact.MinReadableFont),
    // the side display panels (vitals, network, claim status) become smaller,
    // and the primary touch targets (tabs, quick slots) stay at or above the
    // compact floor. Like the other release checks this validates the
    // deterministic layout without touching scenes, Build Settings or saves;
    // the actual visual feel still requires Play Mode on the Mac and on devices.
    public static class CompactPanelsFontsChecks
    {
        [MenuItem("Island Survival/Проверить компактные панели и шрифты")]
        public static void ValidateCompactPanelsAndFonts()
        {
            GameplayHudLayout.CheckCompactPanelsAndFonts();

            EditorUtility.DisplayDialog("Проверка компактных панелей и шрифтов",
                "Проверено уменьшение панелей и шрифтов: базовый шрифт уменьшен до читаемого минимума, " +
                "боковые панели (характеристики, сеть, статус дома) уменьшены, а вкладки и быстрые слоты " +
                "остаются не меньше порога касания. Фактическое визуальное восприятие подтверждается только " +
                "в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
