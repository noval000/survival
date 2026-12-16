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
                "Проверены путь по умолчанию, нормализация абсолютного пути и отказ для относительного пути и корня диска.", "ОК");
        }
    }
}
