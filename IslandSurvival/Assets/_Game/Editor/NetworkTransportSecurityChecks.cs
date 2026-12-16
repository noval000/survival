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
            EditorUtility.DisplayDialog("Проверка транспорта", "Проверены формат PEM, правила допуска и безопасный HTTPS-адрес API. Для клиента добавьте публичный CA как Resources/Island39ServerCA.txt; закрытый ключ хранится только на сервере.", "ОК");
        }
    }
}
