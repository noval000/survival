using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public static class DedicatedServerBuildPreflight
    {
        private const string RequiredSceneName = "Island 39";

        [MenuItem("Island Survival/Validate Mac Dedicated Server Scene")]
        public static void ValidateConfiguredScene()
        {
            if (TryValidateBuildScenes(EditorBuildSettings.scenes, out string error))
            {
                EditorUtility.DisplayDialog("Проверка Dedicated Server",
                    "Сцена Island 39 найдена и включена в Build Settings. Перед сборкой проверьте компоненты серверного мира и источник legacy-сохранений.",
                    "ОК");
                return;
            }

            Debug.LogError("Dedicated Server build preflight: " + error);
            EditorUtility.DisplayDialog("Сборка остановлена", error, "ОК");
        }

        internal static bool TryValidateBuildScenes(EditorBuildSettingsScene[] scenes, out string error)
        {
            error = null;
            if (scenes == null || scenes.Length == 0)
            {
                error = "Build Settings не содержит сцен. Добавьте существующую сцену Island 39 на Mac; SampleScene не является заменой.";
                return false;
            }

            int matches = 0;
            foreach (var scene in scenes)
            {
                if (!string.Equals(Path.GetFileNameWithoutExtension(scene.path), RequiredSceneName,
                        StringComparison.Ordinal)) continue;

                matches++;
                if (!scene.enabled)
                {
                    error = "Сцена Island 39 есть в Build Settings, но выключена. Включите исходную сцену, не заменяя её SampleScene.";
                    return false;
                }

                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path))
                {
                    error = "Файл сцены Island 39 недоступен по пути " + scene.path + ". Получите исходную сцену на Mac; генератор и SampleScene не подходят для миграции сохранений.";
                    return false;
                }
            }

            if (matches == 0)
            {
                error = "В Build Settings отсутствует включённая сцена Island 39. На Mac добавьте подтверждённую исходную сцену; не создавайте пустую сцену поверх существующего мира.";
                return false;
            }
            if (matches > 1)
            {
                error = "Сцена Island 39 указана в Build Settings несколько раз. Оставьте одну включённую запись.";
                return false;
            }

            return true;
        }
    }
}
