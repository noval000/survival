using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of the R30 system-window and notification block. The pause
    // panel, its exit confirmation and the connection-failure dialog now compose
    // through the single `SystemArtwork.Window` (SystemPanel surface + shared
    // amber-tick heading + accent divider), and every menu/notice surface uses
    // the one SystemUI notice family. Like the other release checks this
    // validates the deterministic contract without touching scenes, Build
    // Settings or saves; the actual window feel still requires Play Mode on the
    // Mac and on devices.
    public static class SystemWindowsChecks
    {
        [MenuItem("Island Survival/Проверить системные окна и уведомления")]
        public static void ValidateSystemWindowsAndNotices()
        {
            SystemArtwork.CheckSystemWindowContract();
            GamePause.CheckSystemLayout();
            GamePause.CheckGraphicsSettings();
            SandboxNetwork.CheckStartupFailureActionsLayout();
            MainMenu.CheckResponsiveLayout();

            EditorUtility.DisplayDialog("Проверка системных окон и уведомлений",
                "Проверены единые системные окна и уведомления: пауза, подтверждение выхода и диалог " +
                "ошибки подключения разделяют одно окно «поверхность → заголовок → делитель», а все " +
                "уведомления меню и игры используют единое семейство SystemUI. Фактический вид окна " +
                "подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
