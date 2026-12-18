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
            SandboxNetwork.CheckPendingSecureJoinCleanup();
            if (!NetworkTransportSecurity.TryValidateClientCaResource(out string caError))
            {
                UnityEngine.Debug.LogError("UTP CA configuration: " + caError);
                EditorUtility.DisplayDialog("Проверка транспорта не пройдена", caError, "ОК");
                return;
            }
            SandboxNetwork.CheckAdmissionTicketValidation();
            SandboxNetwork.CheckAuthenticatedPlayerBinding();
            SandboxNetwork.CheckGameApprovalPlayerObjectPolicy();
            SandboxNetwork.CheckGamePortConfiguration();
            SandboxNetwork.CheckGameServerHeartbeatSerialization();
            EditorUtility.DisplayDialog("Проверка транспорта", "Проверены публичный CA X.509, его срок действия и право подписи сертификатов, точное DNS-имя API в Subject Alternative Name, правила допуска, привязка аккаунта к сетевому клиенту, HTTPS-адрес API, настройка игрового UDP-порта и формат heartbeat. Закрытый ключ хранится только на сервере.", "ОК");
        }
    }
}
