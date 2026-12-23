using System;
using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R12: the gameplay action buttons (Удар/Прыжок/Бег) live
    // on the right side of the default right-handed layout with the joystick on
    // the left, and the mirrored layout is their horizontal reflection. Like the
    // other release checks this validates the deterministic layout without
    // touching scenes, Build Settings or saves; the actual thumb reach and
    // comfort still require Play Mode on the Mac and on devices.
    public static class ActionButtonsRightChecks
    {
        [MenuItem("Island Survival/Проверить расположение кнопок действий справа")]
        public static void ValidateActionButtonsRight()
        {
            MobileControls.CheckActionButtonsRight();

            EditorUtility.DisplayDialog("Проверка расположения кнопок действий справа",
                "Проверены игровые кнопки действий (удар, прыжок, бег): в обычной раскладке они справа, " +
                "джойстик слева, зеркальная раскладка — их горизонтальное отражение; кнопки внутри " +
                "безопасной области, не пересекают джойстик и друг друга и не меньше компактного порога касания. " +
                "Фактическое удобство под большим пальцем подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
