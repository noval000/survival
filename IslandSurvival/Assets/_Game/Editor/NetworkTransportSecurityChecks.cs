using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    public static class NetworkTransportSecurityChecks
    {
        [MenuItem("Island Survival/Check UTP Certificate Configuration")]
        private static void Check()
        {
            NetworkTransportSecurity.CheckPemValidation();
            SandboxNetwork.CheckAdmissionTicketValidation();
            SandboxNetwork.CheckAuthenticatedPlayerBinding();
            SandboxNetwork.CheckGamePortConfiguration();
            EditorUtility.DisplayDialog("Проверка транспорта", "Проверены формат PEM, правила допуска, привязка аккаунта к сетевому клиенту, HTTPS-адрес API и настройка игрового UDP-порта. Для клиента добавьте публичный CA как Resources/Island39ServerCA.txt; закрытый ключ хранится только на сервере.", "ОК");
        }
    }
}
