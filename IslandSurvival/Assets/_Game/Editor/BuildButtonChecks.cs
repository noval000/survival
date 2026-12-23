using System;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R14: one "Построить" button opens a compact selection
    // of the five construction pieces. The tab is the only "Построить" control
    // — the placement confirmation is "Разместить" — and the compact cards stay
    // comfortably tappable inside the right build panel. Like the other release
    // checks this validates the deterministic layout without touching scenes,
    // Build Settings or saves; the actual one-tap build flow still requires
    // Play Mode on the Mac and on devices.
    public static class BuildButtonChecks
    {
        [MenuItem("Island Survival/Проверить одну кнопку «Построить»")]
        public static void ValidateSingleBuildButton()
        {
            ConstructionHudLayout.CheckSingleBuildButton();

            EditorUtility.DisplayDialog("Проверка одной кнопки «Построить»",
                "Проверена одна кнопка «Построить»: вкладка открывает компактный выбор из пяти конструкций, " +
                "подтверждение размещения называется «Разместить», а карточки выбора остаются внутри панели и " +
                "не меньше порога касания. Фактический поток одного касания подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
