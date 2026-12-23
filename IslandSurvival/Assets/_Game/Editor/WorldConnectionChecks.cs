using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of the "create a world, select a
    // server and connect without typing an IP" path. Like the scene and menu
    // checks, the live API and Unity transport cannot run on the VPS, so this
    // command validates the wiring and contracts on the Mac and keeps the
    // runtime-only parts explicit: actually creating a world, refreshing the
    // server list and connecting still need the running API and Play Mode on
    // the Mac and on devices.
    public static class WorldConnectionChecks
    {
        [MenuItem("Island Survival/Проверить создание мира и подключение")]
        public static void ValidateWorldConnection()
        {
            MainMenu.CheckSecureApiUrlParsing();
            MainMenu.CheckGameHostConfiguration();
            MainMenu.CheckServerListSessionGate();
            MainMenu.CheckServerListLoadingState();
            MainMenu.CheckResponsiveLayout();

            EditorUtility.DisplayDialog("Проверка создания мира и подключения",
                "Проверены режимы создания мира (одиночная игра, локальная песочница и сетевая игра), " +
                "локальная песочница с «Создать игру» и «Подключиться», список серверов и подключение без ручного ввода адреса. " +
                "Фактическое создание мира, обновление списка и подключение подтверждаются только с работающим API и в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
