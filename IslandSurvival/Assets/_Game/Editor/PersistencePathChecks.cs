using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    public static class PersistencePathChecks
    {
        [MenuItem("Island Survival/Check Dedicated Server Data Directory")]
        private static void Check()
        {
            PersistencePaths.CheckRootResolution();
            EditorUtility.DisplayDialog("Проверка каталога данных",
                "Проверены путь по умолчанию, нормализация абсолютного пути, отказ для относительного пути и корня диска, а также имена снимков одиночного мира и LAN-песочницы.", "ОК");
        }
    }
}
