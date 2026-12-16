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
            EditorUtility.DisplayDialog("Проверка транспорта", "Проверка формата PEM прошла. Для защищённого клиента добавьте публичный CA как Resources/Island39ServerCA.txt; закрытый ключ в сборку клиента не добавляется.", "ОК");
        }
    }
}
