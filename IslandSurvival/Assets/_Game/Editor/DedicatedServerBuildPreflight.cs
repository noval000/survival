using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using IslandSurvival.Player;

namespace IslandSurvival.Editor
{
    public static class DedicatedServerBuildPreflight
    {
        private const string RequiredSceneName = "Island 39";
        private const string DedicatedBuildName = "Island39Server.app";

        [MenuItem("Island Survival/Validate Mac Dedicated Server Scene")]
        public static void ValidateConfiguredScene()
        {
            try
            {
                CheckEnabledSceneSelectionContract();
            }
            catch (Exception exception)
            {
                Debug.LogError("Dedicated Server build selection self-check: " + exception.Message);
                EditorUtility.DisplayDialog("Проверка Build Settings не пройдена",
                    "Внутренняя проверка выбора сцен завершилась ошибкой. Подробности записаны в Console.", "ОК");
                return;
            }

            string[] scenePaths = AssetDatabase.FindAssets("t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => string.Equals(Path.GetFileNameWithoutExtension(path), RequiredSceneName,
                    StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            if (!TryResolveUniqueIslandScenePath(scenePaths, out string scenePath, out string error))
            {
                Debug.LogError("Dedicated Server scene preflight: " + error);
                EditorUtility.DisplayDialog("Проверка сцены не пройдена", error, "ОК");
                return;
            }

            if (!TryValidateSceneComponents(scenePath, out error, out string audit))
            {
                Debug.LogError("Dedicated Server scene preflight: " + error);
                EditorUtility.DisplayDialog("Проверка сцены не пройдена", error, "ОК");
                return;
            }

            Debug.Log("Dedicated Server scene audit (read-only; Build Settings не изменялись):\n" + audit);
            EditorUtility.DisplayDialog("Проверка Dedicated Server",
                "Сцена Island 39 найдена и содержит обязательные компоненты. Отчёт иерархии записан в Console. Проверка не меняет Build Settings. Для сборки сцену нужно отдельно включить в Build Settings.",
                "ОК");
        }

        // Batch entry point uses exactly the same scene audit as the interactive build.
        public static void BuildOnlineMac()
        {
            string target = Environment.GetEnvironmentVariable("ISLAND39_BUILD_OUTPUT");
            if (!Application.isBatchMode || string.IsNullOrEmpty(target) || !Path.IsPathRooted(target) ||
                Path.GetFileName(target) != DedicatedBuildName || File.Exists(target) || Directory.Exists(target))
                throw new InvalidOperationException("Требуется новый абсолютный путь к Island39Server.app");
            CheckDedicatedBuildOptionsContract();
            var scenes = EditorBuildSettings.scenes;
            if (!TryValidateBuildScenes(scenes, out string error) ||
                !TryValidateSceneComponents(scenes, out error, out _))
                throw new InvalidOperationException(error);
            var report = BuildPipeline.BuildPlayer(CreateDedicatedBuildOptions(GetEnabledIslandScenePath(scenes), target));
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Ошибка сборки сервера Island 39");
        }

        [MenuItem("Island Survival/Build Mac Dedicated Server")]
        public static void BuildMacDedicatedServer()
        {
            try
            {
                CheckDedicatedBuildOptionsContract();
            }
            catch (Exception exception)
            {
                Debug.LogError("Dedicated Server build self-check: " + exception.Message);
                EditorUtility.DisplayDialog("Сборка остановлена",
                    "Внутренняя проверка параметров сборки завершилась ошибкой. Подробности записаны в Console.", "ОК");
                return;
            }

            if (!TryValidateBuildScenes(EditorBuildSettings.scenes, out string error) ||
                !TryValidateSceneComponents(EditorBuildSettings.scenes, out error, out string audit))
            {
                Debug.LogError("Dedicated Server build preflight: " + error);
                EditorUtility.DisplayDialog("Сборка остановлена", error, "ОК");
                return;
            }

            Debug.Log("Dedicated Server scene audit (read-only):\n" + audit);
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX))
            {
                const string moduleError = "Модуль сборки macOS не установлен в Unity. Установите его через Unity Hub на Mac и повторите сборку.";
                Debug.LogError("Dedicated Server build preflight: " + moduleError);
                EditorUtility.DisplayDialog("Сборка остановлена", moduleError, "ОК");
                return;
            }

            string parent = EditorUtility.SaveFolderPanel("Папка для новой сборки Dedicated Server", "", "");
            if (string.IsNullOrWhiteSpace(parent)) return;
            string output = Path.Combine(parent, DedicatedBuildName);
            if (Directory.Exists(output) || File.Exists(output))
            {
                const string existsError = "Выбранная папка уже содержит Island39Server.app. Выберите новую папку, чтобы не перезаписать существующую сборку.";
                Debug.LogError("Dedicated Server build preflight: " + existsError);
                EditorUtility.DisplayDialog("Сборка остановлена", existsError, "ОК");
                return;
            }

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(CreateDedicatedBuildOptions(
                    GetEnabledIslandScenePath(EditorBuildSettings.scenes), output));
            }
            catch (Exception exception)
            {
                Debug.LogError("Dedicated Server build failed: " + exception.GetType().Name + ".");
                EditorUtility.DisplayDialog("Сборка не завершена",
                    "Unity прервала сборку. Подробности записаны в Console. Исходные сохранения не затрагивались.", "ОК");
                return;
            }

            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                string result = report == null ? "нет отчёта Unity" : report.summary.result.ToString();
                Debug.LogError("Dedicated Server build failed: " + result + ".");
                EditorUtility.DisplayDialog("Сборка не завершена",
                    "Результат сборки: " + result + ". Исходные сохранения не затрагивались.", "ОК");
                return;
            }

            Debug.Log("Mac Dedicated Server build succeeded: " + output + " (" +
                      report.summary.totalSize + " bytes).");
            EditorUtility.DisplayDialog("Сборка завершена",
                "macOS Dedicated Server собран в:\n" + output +
                "\n\nЭто подтверждает только сборку. Игровой runtime и миграция сохранений требуют отдельной проверки на Mac.", "ОК");
        }

        internal static BuildPlayerOptions CreateDedicatedBuildOptions(string scenePath, string outputPath)
        {
            return new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneOSX,
                subtarget = (int)StandaloneBuildSubtarget.Server,
                options = BuildOptions.StrictMode
            };
        }

        private static string GetEnabledIslandScenePath(EditorBuildSettingsScene[] scenes)
        {
            if (scenes != null)
                foreach (var scene in scenes)
                    if (scene.enabled && string.Equals(Path.GetFileNameWithoutExtension(scene.path), RequiredSceneName,
                            StringComparison.Ordinal))
                        return scene.path;
            throw new InvalidOperationException("Не найдена включённая исходная сцена Island 39.");
        }

        private static void CheckDedicatedBuildOptionsContract()
        {
            const string scene = "Assets/Scenes/Island 39.unity";
            const string output = "/tmp/Island39Server.app";
            BuildPlayerOptions options = CreateDedicatedBuildOptions(scene, output);
            if (options.scenes == null || options.scenes.Length != 1 || options.scenes[0] != scene ||
                options.locationPathName != output || options.target != BuildTarget.StandaloneOSX ||
                options.subtarget != (int)StandaloneBuildSubtarget.Server ||
                options.options != BuildOptions.StrictMode)
                throw new InvalidOperationException("macOS Server target должен собирать только исходную Island 39 в строгом режиме.");
        }

        internal static bool TryValidateBuildScenes(EditorBuildSettingsScene[] scenes, out string error)
        {
            error = null;
            if (scenes == null || scenes.Length == 0)
            {
                error = "Build Settings не содержит сцен. Добавьте существующую сцену Island 39 на Mac; SampleScene не является заменой.";
                return false;
            }

            if (!TryValidateEnabledSceneSelection(scenes, out error)) return false;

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

        private static bool TryValidateEnabledSceneSelection(EditorBuildSettingsScene[] scenes, out string error)
        {
            error = null;
            int enabledIslandCount = 0;
            foreach (var scene in scenes)
            {
                if (!scene.enabled) continue;
                if (string.Equals(Path.GetFileNameWithoutExtension(scene.path), RequiredSceneName,
                        StringComparison.Ordinal))
                    enabledIslandCount++;
            }

            // Build Settings is shared by mobile and server targets. The mobile
            // build needs its menu scene enabled, while BuildPlayerOptions below
            // explicitly selects only Island 39 for the Dedicated target.
            if (enabledIslandCount != 1)
            {
                error = "Для Dedicated-сборки включите ровно одну подтверждённую сцену Island 39. Остальные сцены проекта могут оставаться включёнными для мобильной сборки.";
                return false;
            }

            return true;
        }

        private static void CheckEnabledSceneSelectionContract()
        {
            CheckIslandSceneResolutionContract();
            CheckRuntimeNetworkManagerSelectionContract();
            CheckUniqueRuntimeComponentsContract();

            var valid = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Island 39.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false)
            };
            if (!TryValidateEnabledSceneSelection(valid, out _))
                throw new InvalidOperationException("Единственная включённая Island 39 должна приниматься.");

            var mobileBuildScenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Island 39.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
            };
            if (!TryValidateEnabledSceneSelection(mobileBuildScenes, out string error))
                throw new InvalidOperationException("Сцены меню и мобильной сборки не должны блокировать Dedicated-сборку: " + error);

            BuildPlayerOptions dedicated = CreateDedicatedBuildOptions(
                "Assets/Scenes/Island 39.unity", "/tmp/Island39Server.app");
            if (dedicated.scenes == null || dedicated.scenes.Length != 1 ||
                dedicated.scenes[0] != "Assets/Scenes/Island 39.unity")
                throw new InvalidOperationException("Dedicated-сборка должна содержать только Island 39, даже если Build Settings включает мобильные сцены.");

            var duplicateIsland = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Island 39.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Island 39.unity", true)
            };
            if (TryValidateEnabledSceneSelection(duplicateIsland, out _))
                throw new InvalidOperationException("Дублирующаяся включённая сцена Island 39 должна блокировать Dedicated-сборку.");
        }

        private static void CheckIslandSceneResolutionContract()
        {
            string[] candidates = { "Assets/Island 39.unity", "Assets/Island 39.unity.meta",
                "Assets/Other.unity", "Assets/Scenes/Island 39 Copy.unity" };
            if (!TryResolveUniqueIslandScenePath(candidates, out string path, out _) ||
                path != "Assets/Island 39.unity" ||
                TryResolveUniqueIslandScenePath(new[] { "Assets/Island 39.unity", "Assets/Scenes/Island 39.unity" }, out _, out _) ||
                TryResolveUniqueIslandScenePath(Array.Empty<string>(), out _, out _) ||
                TryResolveUniqueIslandScenePath(null, out _, out _))
                throw new InvalidOperationException("Поиск единственной исходной сцены Island 39 без изменения Build Settings");
        }

        internal static bool TryValidateSceneComponents(EditorBuildSettingsScene[] scenes, out string error) =>
            TryValidateSceneComponents(scenes, out error, out _);

        internal static bool TryValidateSceneComponents(EditorBuildSettingsScene[] scenes, out string error,
            out string audit)
        {
            string path = null;
            if (scenes != null)
                foreach (var scene in scenes)
                    if (scene.enabled && string.Equals(Path.GetFileNameWithoutExtension(scene.path), RequiredSceneName,
                            StringComparison.Ordinal))
                    {
                        path = scene.path;
                        break;
                    }

            return TryValidateSceneComponents(path, out error, out audit);
        }

        internal static bool TryValidateSceneComponents(string path, out string error, out string audit)
        {
            error = null;
            audit = null;
            if (string.IsNullOrEmpty(path))
            {
                error = "Не указан путь к исходной сцене Island 39.";
                return false;
            }
            if (!string.Equals(Path.GetFileNameWithoutExtension(path), RequiredSceneName,
                    StringComparison.Ordinal) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                error = "Путь должен указывать на существующую исходную сцену Island 39.";
                return false;
            }

            Scene loaded = SceneManager.GetSceneByPath(path);
            bool openedForValidation = !loaded.IsValid() || !loaded.isLoaded;
            try
            {
                if (openedForValidation)
                    loaded = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                GameObject[] roots = loaded.GetRootGameObjects();
                var profiles = roots.SelectMany(root => root.GetComponentsInChildren<PlayerInventory>(true)).ToArray();
                if (profiles.Length != 1 || !profiles[0].enabled || !profiles[0].gameObject.activeInHierarchy)
                {
                    error = "Для сервера требуется ровно один активный объект PlayerInventory в Island 39.";
                    return false;
                }
                // WorldSetupEditor serializes the inventory. The original controller
                // and gatherer add network/save components only in Awake. Validate
                // their expected runtime placement without editing the user's scene.
                GameObject rig = profiles[0].gameObject;
                bool ValidRuntimeSlot<T>() where T : MonoBehaviour
                {
                    int count = CountComponents<T>(roots);
                    if (count == 0) return true;
                    T component = rig.GetComponent<T>();
                    return count == 1 && component != null && component.enabled;
                }
                if (!ValidRuntimeSlot<SandboxNetwork>() || !ValidRuntimeSlot<HouseBuilder>() ||
                    !ValidRuntimeSlot<ResourcePersistence>() || !ValidRuntimeSlot<DropPersistence>())
                {
                    error = "Сетевые компоненты дублируются, отключены или находятся вне объекта PlayerInventory.";
                    return false;
                }
                if (!TryValidateRuntimeNetworkManagerSelection(CountSceneNetworkManagers(roots), out error))
                    return false;
                audit = BuildSceneAudit(path, roots, rig);
                return true;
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

        internal static bool TryResolveUniqueIslandScenePath(string[] paths, out string path, out string error)
        {
            path = null;
            error = null;
            if (paths == null)
            {
                error = "Unity не вернула список сцен проекта. Откройте исходный проект Island Survival.";
                return false;
            }

            var matches = paths.Where(candidate => !string.IsNullOrWhiteSpace(candidate) &&
                string.Equals(Path.GetFileNameWithoutExtension(candidate), RequiredSceneName,
                    StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).ToArray();
            if (matches.Length == 0)
            {
                error = "В открытом проекте не найдена исходная сцена Island 39. Получите её на Mac; не создавайте пустую сцену и не заменяйте существующий мир.";
                return false;
            }
            if (matches.Length != 1)
            {
                error = "Найдено несколько файлов сцены с именем Island 39. Устраните неоднозначность и повторите read-only проверку.";
                return false;
            }

            path = matches[0];
            return true;
        }

        private static int CountSceneNetworkManagers(GameObject[] roots)
        {
            return CountComponents<NetworkManager>(roots);
        }

        private static int CountComponents<T>(GameObject[] roots) where T : Component
        {
            int count = 0;
            foreach (var root in roots)
                count += root.GetComponentsInChildren<T>(true).Length;
            return count;
        }

        internal static bool TryValidateUniqueRuntimeComponents(int inventoryCount, int builderCount,
            int resourceCount, int dropCount, out string error)
        {
            error = null;
            if (inventoryCount == 1 && builderCount == 1 && resourceCount == 1 && dropCount == 1)
                return true;

            error = "В Island 39 ожидается ровно по одному PlayerInventory, HouseBuilder, " +
                    "ResourcePersistence и DropPersistence на сетевом объекте. Найдено: " +
                    "PlayerInventory=" + inventoryCount + ", HouseBuilder=" + builderCount +
                    ", ResourcePersistence=" + resourceCount + ", DropPersistence=" + dropCount +
                    ". Удалите дубли или восстановите исходную сцену перед сборкой.";
            return false;
        }

        internal static void CheckUniqueRuntimeComponentsContract()
        {
            if (!TryValidateUniqueRuntimeComponents(1, 1, 1, 1, out _) ||
                TryValidateUniqueRuntimeComponents(2, 1, 1, 1, out string duplicateInventory) ||
                string.IsNullOrEmpty(duplicateInventory) || !duplicateInventory.Contains("PlayerInventory=2") ||
                TryValidateUniqueRuntimeComponents(1, 1, 2, 1, out string duplicateResources) ||
                string.IsNullOrEmpty(duplicateResources) || !duplicateResources.Contains("ResourcePersistence=2") ||
                TryValidateUniqueRuntimeComponents(1, 1, 1, 0, out string missingDrops) ||
                string.IsNullOrEmpty(missingDrops) || !missingDrops.Contains("DropPersistence=0"))
                throw new InvalidOperationException("Проверка уникальности scene runtime-компонентов Dedicated Server");
        }

        internal static bool TryValidateRuntimeNetworkManagerSelection(int sceneNetworkManagerCount,
            out string error)
        {
            error = null;
            if (sceneNetworkManagerCount == 0) return true;
            error = "В сцене уже размещено NetworkManager (" + sceneNetworkManagerCount +
                    "). SandboxNetwork создаёт NetworkManager динамически; удалите компонент из сцены, иначе запуск LAN/Dedicated будет отклонён.";
            return false;
        }

        internal static void CheckRuntimeNetworkManagerSelectionContract()
        {
            if (!TryValidateRuntimeNetworkManagerSelection(0, out _) ||
                TryValidateRuntimeNetworkManagerSelection(1, out string singleError) ||
                string.IsNullOrEmpty(singleError) || !singleError.Contains("динамически") ||
                TryValidateRuntimeNetworkManagerSelection(2, out _))
                throw new InvalidOperationException("Проверка динамического NetworkManager Dedicated сцены");
        }

        private static string BuildSceneAudit(string scenePath, GameObject[] roots, GameObject networkObject)
        {
            var report = new StringBuilder();
            report.AppendLine("Scene: " + scenePath);
            report.AppendLine("SandboxNetwork: " + HierarchyPath(networkObject.transform));
            report.AppendLine("SandboxNetwork in scene: " + CountComponents<SandboxNetwork>(roots) + " (one at runtime)");
            report.AppendLine("Runtime component counts: PlayerInventory=" + CountComponents<PlayerInventory>(roots) +
                ", HouseBuilder=" + CountComponents<HouseBuilder>(roots) +
                ", ResourcePersistence=" + CountComponents<ResourcePersistence>(roots) +
                ", DropPersistence=" + CountComponents<DropPersistence>(roots));
            report.AppendLine("Full scene hierarchy (active state and component types):");
            foreach (var root in roots)
                AppendHierarchyAudit(report, root.transform, 0);

            report.Append("Components on SandboxNetwork object: ");
            var components = networkObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (i > 0) report.Append(", ");
                report.Append(components[i] ? components[i].GetType().Name : "Missing Script");
            }
            report.AppendLine();

            int cameraCount = 0;
            int canvasCount = 0;
            int networkManagerCount = 0;
            foreach (var root in roots)
            {
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                {
                    cameraCount++;
                    report.AppendLine("Camera: " + HierarchyPath(camera.transform) +
                        (camera.transform.IsChildOf(networkObject.transform) ? " [under SandboxNetwork]" : ""));
                }
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    canvasCount++;
                    report.AppendLine("Canvas: " + HierarchyPath(canvas.transform) +
                        (canvas.transform.IsChildOf(networkObject.transform) ? " [under SandboxNetwork]" : ""));
                }
                foreach (var manager in root.GetComponentsInChildren<NetworkManager>(true))
                {
                    networkManagerCount++;
                    string playerPrefab = manager.NetworkConfig != null && manager.NetworkConfig.PlayerPrefab
                        ? manager.NetworkConfig.PlayerPrefab.name
                        : "не назначен / NetworkManager создаётся кодом";
                    report.AppendLine("NetworkManager: " + HierarchyPath(manager.transform) +
                        "; player prefab: " + playerPrefab);
                }
            }

            report.AppendLine("Scene totals: cameras=" + cameraCount + ", canvases=" + canvasCount +
                ", NetworkManagers=" + networkManagerCount + ". Отчёт только читает сцену; saves не затрагиваются.");
            return report.ToString();
        }

        private static void AppendHierarchyAudit(StringBuilder report, Transform transform, int depth)
        {
            if (!transform) return;
            report.Append(' ', Math.Min(depth, 64) * 2);
            report.Append(transform.gameObject.activeSelf ? "[active] " : "[inactive] ");
            report.Append(HierarchyPath(transform));
            report.Append(" | ");
            var components = transform.GetComponents<Component>();
            if (components.Length == 0)
            {
                report.AppendLine("<no components>");
            }
            else
            {
                for (int i = 0; i < components.Length; i++)
                {
                    if (i > 0) report.Append(", ");
                    report.Append(components[i] ? components[i].GetType().Name : "Missing Script");
                }
                report.AppendLine();
            }

            for (int i = 0; i < transform.childCount; i++)
                AppendHierarchyAudit(report, transform.GetChild(i), depth + 1);
        }

        private static string HierarchyPath(Transform transform)
        {
            if (!transform) return "<null>";
            var path = new StringBuilder(transform.name);
            while (transform.parent)
            {
                transform = transform.parent;
                path.Insert(0, transform.name + "/");
            }
            return path.ToString();
        }
    }
}
