using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IslandSurvival.Player;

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
                if (!TryValidateSceneComponents(EditorBuildSettings.scenes, out error))
                {
                    Debug.LogError("Dedicated Server scene preflight: " + error);
                    EditorUtility.DisplayDialog("Проверка сцены не пройдена", error, "ОК");
                    return;
                }

                EditorUtility.DisplayDialog("Проверка Dedicated Server",
                    "Сцена Island 39 найдена, включена в Build Settings и содержит текущий комплект компонентов LAN-мира. Dedicated Server lifecycle и источник миграции всё ещё требуют реализации и отдельной проверки.",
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

        internal static bool TryValidateSceneComponents(EditorBuildSettingsScene[] scenes, out string error)
        {
            error = null;
            string path = null;
            if (scenes != null)
                foreach (var scene in scenes)
                    if (scene.enabled && string.Equals(Path.GetFileNameWithoutExtension(scene.path), RequiredSceneName,
                            StringComparison.Ordinal))
                    {
                        path = scene.path;
                        break;
                    }

            if (string.IsNullOrEmpty(path))
            {
                error = "Сначала включите существующую сцену Island 39 в Build Settings.";
                return false;
            }

            Scene loaded = SceneManager.GetSceneByPath(path);
            bool openedForValidation = !loaded.IsValid() || !loaded.isLoaded;
            try
            {
                if (openedForValidation)
                    loaded = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                GameObject[] roots = loaded.GetRootGameObjects();
                GameObject networkObject = null;
                foreach (var root in roots)
                {
                    var network = root.GetComponentInChildren<SandboxNetwork>(true);
                    if (network)
                    {
                        networkObject = network.gameObject;
                        break;
                    }
                }

                if (!networkObject)
                {
                    error = "В Island 39 не найден SandboxNetwork. Сцена не соответствует текущему LAN lifecycle.";
                    return false;
                }

                var missing = new System.Collections.Generic.List<string>();
                if (!networkObject.GetComponent<PlayerInventory>()) missing.Add(nameof(PlayerInventory));
                if (!networkObject.GetComponent<HouseBuilder>()) missing.Add(nameof(HouseBuilder));
                if (!networkObject.GetComponent<ResourcePersistence>()) missing.Add(nameof(ResourcePersistence));
                if (!networkObject.GetComponent<DropPersistence>()) missing.Add(nameof(DropPersistence));
                if (missing.Count == 0) return true;

                error = "На объекте SandboxNetwork сцены Island 39 отсутствуют компоненты: " +
                        string.Join(", ", missing) + ". Текущие сетевые загрузчики получают их через GetComponent().";
                return false;
            }
            catch (Exception exception)
            {
                error = "Не удалось безопасно прочитать сцену Island 39: " + exception.GetType().Name + ".";
                return false;
            }
            finally
            {
                if (openedForValidation && loaded.IsValid() && loaded.isLoaded)
                    EditorSceneManager.CloseScene(loaded, true);
            }
        }
    }
}
