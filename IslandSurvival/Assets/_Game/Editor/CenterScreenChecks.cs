using System;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R13: the centre of the gameplay screen stays free for
    // the game world — only the reticle and its contextual target hint live
    // there, while every permanent control stays on the edges. Like the other
    // release checks this validates the deterministic layout without touching
    // scenes, Build Settings or saves; the actual feel of the free centre still
    // requires Play Mode on the Mac and on devices.
    public static class CenterScreenChecks
    {
        [MenuItem("Island Survival/Проверить свободный центр экрана")]
        public static void ValidateCenterScreenFree()
        {
            GameplayHudLayout.CheckCenterScreenFree();

            EditorUtility.DisplayDialog("Проверка свободного центра экрана",
                "Проверен центр игрового экрана: прицел и контекстная подсказка цели сохранены внутри " +
                "безопасной области, а все постоянные кнопки (вкладки, характеристики, сеть, карта, " +
                "быстрый ряд и мобильные действия) остаются по краям и не занимают центральную зону. " +
                "Фактическое ощущение свободного центра подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
