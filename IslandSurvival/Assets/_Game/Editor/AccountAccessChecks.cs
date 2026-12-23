using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of the account access path:
    // registration, login, logout, session validation and password change
    // ("восстановление доступа"). Like the scene and menu checks, the live API
    // and Unity transport cannot run on the VPS, so this command validates the
    // wiring and contracts on the Mac and keeps the runtime-only parts explicit:
    // actual registration, login, logout and password change still need the
    // running API and Play Mode on the Mac and on devices.
    public static class AccountAccessChecks
    {
        [MenuItem("Island Survival/Проверить регистрацию, вход и выход")]
        public static void ValidateAccountAccess()
        {
            MainMenu.CheckSecureApiUrlParsing();
            MainMenu.CheckActiveSessionAuthenticationGuard();
            MainMenu.CheckAccountSessionUiState();
            MainMenu.CheckPasswordChangeUiState();
            MainMenu.CheckResponsiveLayout();

            EditorUtility.DisplayDialog("Проверка регистрации, входа и выхода",
                "Проверены адрес API авторизации, охрана активной сессии, состояния формы входа/профиля, " +
                "вход в смену пароля и геометрия всех экранов, включая экран смены пароля. " +
                "Фактическая регистрация, вход, выход и смена пароля подтверждаются только с работающим API и в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
