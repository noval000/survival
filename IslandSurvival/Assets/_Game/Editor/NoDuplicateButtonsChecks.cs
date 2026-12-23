using System;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R15: no duplicate buttons and actions shown only by
    // situation. The map has a single tappable entry (the «Карта» tab) while the
    // minimap is a read-only display; the six navigation tabs are distinct; and
    // the situational action lane (station placement/consume and pickup) stays
    // inside the Safe Area, clear of the permanent controls, the quickbar and the
    // mobile thumb zones. Like the other release checks this validates the
    // deterministic layout without touching scenes, Build Settings or saves; the
    // actual on-screen feel still requires Play Mode on the Mac and on devices.
    public static class NoDuplicateButtonsChecks
    {
        [MenuItem("Island Survival/Проверить отсутствие дублирующих кнопок")]
        public static void ValidateNoDuplicateButtons()
        {
            GameplayHudLayout.CheckNoDuplicateButtons();

            EditorUtility.DisplayDialog("Проверка отсутствия дублирующих кнопок",
                "Проверено отсутствие дублирующих кнопок: у карты одна точка входа — вкладка «Карта», " +
                "мини-карта остаётся только индикатором, шесть вкладок навигации различны, а ситуативные " +
                "действия (установка/использование, подбор) не пересекаются с постоянными элементами и зонами " +
                "управления. Фактическое поведение подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
