using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandSurvival.Editor
{
    // Read-only audit of the "main menu -> appearing in the world" path. Unity
    // cannot be run on the VPS, so — like the Island 39 scene and material
    // checks — this command validates the deterministic wiring on the Mac:
    //
    //   1. Build Settings keep MainMenu at scene index 0 (the "В меню" action
    //      reloads scene 0) and contain exactly one enabled Island 39 scene;
    //   2. the MainMenu component references that same island scene through its
    //      serialized `islandScene` field;
    //   3. the island scene contains a player object that can appear in the
    //      world: CharacterController + PlayerController + PlayerInventory +
    //      ResourceGatherer (which, at runtime, adds the world systems), a
    //      camera tagged "MainCamera" and an active Terrain.
    //
    // The actual scene load, Netcode start and first rendered frame still need
    // Play Mode on the Mac and on devices; this is a static wiring audit that
    // never changes scenes, Build Settings or saves.
    public static class MenuToWorldChecks
    {
        private const string MenuSceneName = "MainMenu";
        private const string IslandSceneName = "Island 39";

        [MenuItem("Island Survival/Проверить путь меню → мир")]
        public static void ValidateMenuToWorld()
        {
            CheckBuildSettingsContract();

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (!TryValidateMenuBuildOrder(buildScenes, out string error) ||
                !TryResolveEnabledBuildScene(buildScenes, MenuSceneName, out string menuPath, out error) ||
                !TryResolveEnabledBuildScene(buildScenes, IslandSceneName, out string islandPath, out error))
            {
                Fail(error);
                return;
            }

            if (!TryReadMenuIslandScene(menuPath, out string referencedScene, out error))
            {
                Fail(error);
                return;
            }

            if (!string.Equals(Path.GetFileNameWithoutExtension(referencedScene), IslandSceneName,
                    StringComparison.Ordinal))
            {
                Fail("Главное меню ссылается на сцену \"" + referencedScene + "\" вместо Island 39.");
                return;
            }

            if (!string.Equals(referencedScene, islandPath, StringComparison.Ordinal))
            {
                Fail("Главное меню ссылается на \"" + referencedScene +
                     "\", а Build Settings содержит \"" + islandPath +
                     "\". Укажите одну и ту же сцену Island 39.");
                return;
            }

            if (!TryAuditWorldEntry(islandPath, out string audit, out List<string> errors, out List<string> warnings))
            {
                Fail(string.Join("\n", errors));
                return;
            }

            Debug.Log("Menu -> world path audit (read-only):\n" + audit);
            if (warnings.Count > 0)
                Debug.LogWarning("Menu -> world path warnings:\n" + string.Join("\n", warnings));

            EditorUtility.DisplayDialog("Проверка пути меню → мир",
                "Главное меню (сцена 0) ссылается на включённую сцену Island 39, а сцена острова содержит игрока и мир, необходимые для появления в мире." +
                (warnings.Count > 0 ? " Есть некритичные замечания — см. Console." : "") +
                " Фактическая загрузка сцены, запуск сети и первый кадр проверяются в Play Mode на Mac и устройствах.",
                "ОК");
        }

        internal static bool TryValidateMenuBuildOrder(EditorBuildSettingsScene[] scenes, out string error)
        {
            error = null;
            if (scenes == null || scenes.Length == 0)
            {
                error = "Build Settings не содержит сцен.";
                return false;
            }

            if (scenes[0] == null || !scenes[0].enabled ||
                !string.Equals(Path.GetFileNameWithoutExtension(scenes[0].path), MenuSceneName,
                    StringComparison.Ordinal))
            {
                error = "Сцена 0 в Build Settings должна быть включённой MainMenu: действие «В меню» перезагружает сцену 0.";
                return false;
            }

            return true;
        }

        internal static bool TryResolveEnabledBuildScene(EditorBuildSettingsScene[] scenes, string fileName,
            out string path, out string error)
        {
            path = null;
            error = null;
            if (scenes == null || scenes.Length == 0)
            {
                error = "Build Settings не содержит сцен.";
                return false;
            }

            string[] matches = scenes
                .Where(scene => scene != null && scene.enabled &&
                    string.Equals(Path.GetFileNameWithoutExtension(scene.path), fileName,
                        StringComparison.Ordinal))
                .Select(scene => scene.path)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (matches.Length == 0)
            {
                error = "В Build Settings нет включённой сцены " + fileName + ".";
                return false;
            }

            if (matches.Length > 1)
            {
                error = "Сцена " + fileName + " включена в Build Settings несколько раз. Оставьте одну запись.";
                return false;
            }

            path = matches[0];
            return true;
        }

        internal static bool TryReadMenuIslandScene(string menuPath, out string referencedScene, out string error)
        {
            referencedScene = null;
            error = null;
            if (string.IsNullOrEmpty(menuPath) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(menuPath))
            {
                error = "Не найдена сцена MainMenu по пути " + menuPath + ".";
                return false;
            }

            Scene loaded = SceneManager.GetSceneByPath(menuPath);
            bool openedForValidation = !loaded.IsValid() || !loaded.isLoaded;
            try
            {
                if (openedForValidation)
                    loaded = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Additive);

                MainMenu menu = null;
                foreach (var root in loaded.GetRootGameObjects())
                {
                    if (!root) continue;
                    menu = root.GetComponentInChildren<MainMenu>(true);
                    if (menu) break;
                }

                if (!menu)
                {
                    error = "В сцене MainMenu не найден компонент MainMenu.";
                    return false;
                }

                var serialized = new SerializedObject(menu);
                var property = serialized.FindProperty("islandScene");
                referencedScene = property != null ? property.stringValue : null;
                if (string.IsNullOrWhiteSpace(referencedScene))
                {
                    error = "Компонент MainMenu не содержит путь к сцене острова (поле islandScene пусто).";
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Не удалось прочитать сцену MainMenu: " + exception.GetType().Name + ".";
                return false;
            }
            finally
            {
                if (openedForValidation && loaded.IsValid() && loaded.isLoaded)
                    EditorSceneManager.CloseScene(loaded, true);
            }
        }

        internal static bool TryAuditWorldEntry(string islandPath, out string audit, out List<string> errors,
            out List<string> warnings)
        {
            audit = null;
            errors = new List<string>();
            warnings = new List<string>();

            if (string.IsNullOrEmpty(islandPath) ||
                !string.Equals(Path.GetFileNameWithoutExtension(islandPath), IslandSceneName,
                    StringComparison.Ordinal) ||
                !AssetDatabase.LoadAssetAtPath<SceneAsset>(islandPath))
            {
                errors.Add("Путь должен указывать на существующую исходную сцену Island 39.");
                return false;
            }

            Scene loaded = SceneManager.GetSceneByPath(islandPath);
            bool openedForValidation = !loaded.IsValid() || !loaded.isLoaded;
            try
            {
                if (openedForValidation)
                    loaded = EditorSceneManager.OpenScene(islandPath, OpenSceneMode.Additive);

                GameObject[] roots = loaded.GetRootGameObjects();
                var players = new List<GameObject>();
                var terrains = new List<Terrain>();
                var lights = new List<Light>();
                var cameras = new List<Camera>();

                foreach (var root in roots)
                {
                    if (!root) continue;
                    foreach (var controller in root.GetComponentsInChildren<PlayerController>(true))
                        if (controller) players.Add(controller.gameObject);
                    foreach (var terrain in root.GetComponentsInChildren<Terrain>(true))
                        if (terrain) terrains.Add(terrain);
                    foreach (var light in root.GetComponentsInChildren<Light>(true))
                        if (light) lights.Add(light);
                    foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                        if (camera) cameras.Add(camera);
                }

                if (players.Count == 0)
                {
                    errors.Add("В Island 39 не найден объект игрока с PlayerController.");
                    return false;
                }
                if (players.Count > 1)
                {
                    errors.Add("В Island 39 найдено несколько объектов с PlayerController (" + players.Count +
                               "). Оставьте одного игрока.");
                    return false;
                }

                GameObject player = players[0];
                var report = new StringBuilder();
                report.AppendLine("Scene: " + islandPath);
                report.AppendLine("Player: " + HierarchyPath(player.transform));

                if (!player.GetComponent<CharacterController>())
                    errors.Add("У игрока нет CharacterController — управление и возрождение не заработают.");
                if (!player.GetComponent<PlayerInventory>())
                    errors.Add("У игрока нет PlayerInventory — профиль и станции не загрузятся.");
                if (!player.GetComponent<ResourceGatherer>())
                    errors.Add("У игрока нет ResourceGatherer — в Awake не будут добавлены системы мира (постройки, ресурсы, предметы, атмосфера).");
                if (!player.GetComponent<MobileControls>())
                    warnings.Add("У игрока нет MobileControls — сенсорное управление не будет подключено.");

                var playerCamera = player.GetComponentInChildren<Camera>(true);
                if (!playerCamera || !playerCamera.CompareTag("MainCamera"))
                    warnings.Add("У игрока нет камеры с тегом MainCamera — обзор и мини-карта могут не работать.");

                if (terrains.Count == 0)
                    errors.Add("В Island 39 нет Terrain — появление на поверхности и карта не заработают.");
                if (terrains.Count > 1)
                    warnings.Add("В Island 39 несколько Terrain (" + terrains.Count + ") — используется первый активный.");

                bool directional = lights.Any(light => light && light.type == LightType.Directional);
                if (!directional)
                    warnings.Add("В Island 39 нет направленного источника света (солнца).");

                report.AppendLine("World: terrains=" + terrains.Count + ", cameras=" + cameras.Count +
                                  ", directional lights=" + (directional ? 1 : 0));
                report.AppendLine("Runtime world systems are added in Awake: SandboxNetwork, IslandAudio, GamePause, " +
                                  "SurvivalVitals (PlayerController) and HouseBuilder, DropPersistence, " +
                                  "ResourcePersistence, IslandAtmosphere, IslandGrass (ResourceGatherer).");
                report.AppendLine("Errors: " + errors.Count + ", warnings: " + warnings.Count);

                audit = report.ToString();
                return errors.Count == 0;
            }
            catch (Exception exception)
            {
                errors.Add("Не удалось безопасно прочитать сцену Island 39: " + exception.GetType().Name + ".");
                return false;
            }
            finally
            {
                if (openedForValidation && loaded.IsValid() && loaded.isLoaded)
                    EditorSceneManager.CloseScene(loaded, true);
            }
        }

        internal static void CheckBuildSettingsContract()
        {
            var valid = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Generated/Island 39.unity", true)
            };
            if (!TryValidateMenuBuildOrder(valid, out _) ||
                !TryResolveEnabledBuildScene(valid, MenuSceneName, out string menuPath, out _) ||
                menuPath != "Assets/_Game/Scenes/MainMenu.unity" ||
                !TryResolveEnabledBuildScene(valid, IslandSceneName, out string islandPath, out _) ||
                islandPath != "Assets/_Game/Generated/Island 39.unity")
                throw new InvalidOperationException("Корректный порядок сборки меню и острова должен приниматься");

            if (TryValidateMenuBuildOrder(null, out _) ||
                TryValidateMenuBuildOrder(Array.Empty<EditorBuildSettingsScene>(), out _) ||
                TryResolveEnabledBuildScene(null, MenuSceneName, out _, out _) ||
                TryResolveEnabledBuildScene(valid, "Other", out _, out _))
                throw new InvalidOperationException("Пустой или неверный список сцен должен отклоняться");

            var wrongOrder = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Generated/Island 39.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/MainMenu.unity", true)
            };
            if (TryValidateMenuBuildOrder(wrongOrder, out string orderError) ||
                string.IsNullOrEmpty(orderError) || !orderError.Contains("сцена 0"))
                throw new InvalidOperationException("Остров на месте сцены 0 должен блокировать возврат в меню");

            var disabledMenu = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Scenes/MainMenu.unity", false),
                new EditorBuildSettingsScene("Assets/_Game/Generated/Island 39.unity", true)
            };
            if (TryResolveEnabledBuildScene(disabledMenu, MenuSceneName, out _, out _))
                throw new InvalidOperationException("Выключенная сцена меню не должна считаться доступной");

            var duplicateIsland = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Generated/Island 39.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Generated/Island 39.unity", true)
            };
            if (TryResolveEnabledBuildScene(duplicateIsland, IslandSceneName, out _, out string duplicateError) ||
                string.IsNullOrEmpty(duplicateError))
                throw new InvalidOperationException("Дубликат включённой Island 39 должен блокировать запуск");
        }

        private static void Fail(string error)
        {
            Debug.LogError("Menu -> world path check: " + error);
            EditorUtility.DisplayDialog("Проверка пути меню → мир не пройдена", error, "ОК");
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
