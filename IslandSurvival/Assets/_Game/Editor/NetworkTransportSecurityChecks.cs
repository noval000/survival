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
            SandboxNetwork.CheckGameServerHeartbeatSerialization();
            EditorUtility.DisplayDialog("Проверка транспорта", "Проверены формат PEM, правила допуска, привязка аккаунта к сетевому клиенту, HTTPS-адрес API, настройка игрового UDP-порта и формат heartbeat игрового сервера. Для клиента добавьте публичный CA как Resources/Island39ServerCA.txt; закрытый ключ хранится только на сервере.", "ОК");
        }
    }
}
