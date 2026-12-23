using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using IslandSurvival.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandSurvival.Editor
{
    // Read-only audit of the original `Island 39` scene: materials (renderer
    // material slots, shaders, terrain layers) and object references (missing
    // scripts, missing meshes, and the serialized model references on the player
    // components). The scene itself lives only on the Mac and is excluded from
    // Git by the `Generated` rule, so this validation must be run there.
    public static class Island39SceneChecks
    {
        private const string SceneName = "Island 39";
        private const string InternalErrorShader = "Hidden/InternalErrorShader";

        [MenuItem("Island Survival/Проверить сцену Island 39")]
        public static void ValidateScene()
        {
            CheckLodReferenceContract();

            string[] candidates = AssetDatabase.FindAssets("t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => string.Equals(Path.GetFileNameWithoutExtension(path), SceneName,
                    StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            if (!DedicatedServerBuildPreflight.TryResolveUniqueIslandScenePath(candidates, out string scenePath,
                    out string resolveError))
            {
                Fail(resolveError);
                return;
            }

            if (!TryAuditScene(scenePath, out string audit, out List<string> errors, out List<string> warnings))
            {
                Fail(string.Join("\n", errors));
                return;
            }

            Debug.Log("Island 39 material/reference audit (read-only):\n" + audit);
            if (warnings.Count > 0)
                Debug.LogWarning("Island 39 material/reference warnings:\n" + string.Join("\n", warnings));

            EditorUtility.DisplayDialog("Проверка сцены Island 39",
                "Материалы и ссылки объектов исходной сцены Island 39 корректны: нет пропавших скриптов, пустых мешей, материалов без рабочего шейдера и пустых слоёв рельефа." +
                (warnings.Count > 0 ? " Есть некритичные замечания о ссылках моделей — см. Console." : "") +
                " Подробный отчёт записан в Console. Проверка не изменяет сцену, Build Settings и сохранения.",
                "ОК");
        }

        internal static bool TryAuditScene(string scenePath, out string audit, out List<string> errors,
            out List<string> warnings)
        {
            audit = null;
            errors = new List<string>();
            warnings = new List<string>();

            if (string.IsNullOrEmpty(scenePath) ||
                !string.Equals(Path.GetFileNameWithoutExtension(scenePath), SceneName, StringComparison.Ordinal) ||
                !AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath))
            {
                errors.Add("Путь должен указывать на существующую исходную сцену Island 39.");
                return false;
            }

            Scene loaded = SceneManager.GetSceneByPath(scenePath);
            bool openedForValidation = !loaded.IsValid() || !loaded.isLoaded;
            try
            {
                if (openedForValidation)
                    loaded = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

                GameObject[] roots = loaded.GetRootGameObjects();
                var report = new StringBuilder();
                report.AppendLine("Scene: " + scenePath);
                report.AppendLine("Root objects: " + roots.Length);

                CollectReferenceProblems(roots, errors, warnings, report);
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

        private static void CollectReferenceProblems(GameObject[] roots, List<string> errors, List<string> warnings,
            StringBuilder report)
        {
            int rendererCount = 0;
            int materialSlotCount = 0;
            int meshCount = 0;
            int skinnedMeshCount = 0;
            int terrainCount = 0;
            int missingScriptCount = 0;

            foreach (var root in roots)
            {
                if (!root) continue;

                // Missing scripts surface as null entries in GetComponents<Component>().
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!transform) continue;
                    var components = transform.GetComponents<Component>();
                    foreach (var component in components)
                    {
                        if (component) continue;
                        missingScriptCount++;
                        errors.Add("Пропавший скрипт (Missing Script) на объекте: " + HierarchyPath(transform));
                    }
                }

                // Materials: renderer material slots and their shaders.
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!renderer) continue;
                    rendererCount++;
                    var materials = renderer.sharedMaterials;
                    if (materials == null || materials.Length == 0)
                    {
                        errors.Add("Рендерер без материалов: " + HierarchyPath(renderer.transform));
                        continue;
                    }
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materialSlotCount++;
                        var material = materials[i];
                        if (!material)
                        {
                            errors.Add("Пустой материал (слот " + i + "): " + HierarchyPath(renderer.transform));
                            continue;
                        }
                        var shader = material.shader;
                        if (!shader || shader.name == InternalErrorShader || ShaderUtil.ShaderHasError(shader))
                            errors.Add("Материал без рабочего шейдера: " + material.name + " на " +
                                HierarchyPath(renderer.transform));
                    }
                }

                // Object meshes.
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter) continue;
                    meshCount++;
                    if (!filter.sharedMesh)
                        errors.Add("Пустой меш (MeshFilter): " + HierarchyPath(filter.transform));
                }
                foreach (var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!skinned) continue;
                    skinnedMeshCount++;
                    if (!skinned.sharedMesh)
                        errors.Add("Пустой меш (SkinnedMeshRenderer): " + HierarchyPath(skinned.transform));
                }

                // Terrain materials (layers act as the terrain's materials).
                foreach (var terrain in root.GetComponentsInChildren<Terrain>(true))
                {
                    if (!terrain) continue;
                    terrainCount++;
                    if (!terrain.terrainData)
                    {
                        errors.Add("Рельеф без TerrainData: " + HierarchyPath(terrain.transform));
                        continue;
                    }
                    var layers = terrain.terrainData.terrainLayers;
                    if (layers == null || layers.Length == 0)
                    {
                        errors.Add("Рельеф без слоёв материалов: " + HierarchyPath(terrain.transform));
                        continue;
                    }
                    for (int i = 0; i < layers.Length; i++)
                    {
                        var layer = layers[i];
                        if (!layer)
                        {
                            errors.Add("Пустой слой рельефа (" + i + "): " + HierarchyPath(terrain.transform));
                            continue;
                        }
                        if (!layer.diffuseTexture)
                            errors.Add("Слой рельефа без текстуры: " + layer.name + " на " +
                                HierarchyPath(terrain.transform));
                    }
                }
            }

            CollectSerializedReferences(roots, warnings);

            report.AppendLine("Scene totals: renderers=" + rendererCount + ", material slots=" + materialSlotCount +
                ", meshes=" + meshCount + ", skinned meshes=" + skinnedMeshCount + ", terrains=" + terrainCount +
                ", missing scripts=" + missingScriptCount);
            report.AppendLine("Errors: " + errors.Count + ", warnings: " + warnings.Count);
        }

        private static void CollectSerializedReferences(GameObject[] roots, List<string> warnings)
        {
            foreach (var root in roots)
            {
                if (!root) continue;

                foreach (var inventory in root.GetComponentsInChildren<PlayerInventory>(true))
                {
                    if (!inventory) continue;
                    var serialized = new SerializedObject(inventory);
                    foreach (var field in new[] { "researchTableModel", "weaponForgeModel" })
                    {
                        var property = serialized.FindProperty(field);
                        if (property != null && property.objectReferenceValue == null)
                            warnings.Add("Не заполнена ссылка " + field + " у PlayerInventory (" +
                                HierarchyPath(inventory.transform) + "); используется запасная модель из Resources.");
                    }
                    foreach (var field in new[] { "researchTableLodModels", "weaponForgeLodModels" })
                    {
                        var property = serialized.FindProperty(field);
                        if (property == null) continue;
                        var models = new GameObject[property.arraySize];
                        for (int i = 0; i < property.arraySize; i++)
                            models[i] = property.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                        if (!TryValidateLodModels(models, out string reason))
                            warnings.Add("LOD-массив " + field + " у PlayerInventory (" +
                                HierarchyPath(inventory.transform) + "): " + reason);
                    }
                }

                foreach (var tool in root.GetComponentsInChildren<ToolView>(true))
                {
                    if (!tool) continue;
                    var serialized = new SerializedObject(tool);
                    foreach (var field in new[] { "axeModel", "pickaxeModel" })
                    {
                        var property = serialized.FindProperty(field);
                        if (property != null && property.objectReferenceValue == null)
                            warnings.Add("Не заполнена ссылка " + field + " у ToolView (" +
                                HierarchyPath(tool.transform) + "); используется запасная модель из Resources.");
                    }
                }
            }
        }

        internal static bool TryValidateLodModels(GameObject[] models, out string reason)
        {
            reason = null;
            if (models == null)
            {
                reason = "массив отсутствует";
                return false;
            }
            if (models.Length != PlayerInventory.StationLodThresholds.Length)
            {
                reason = "ожидается " + PlayerInventory.StationLodThresholds.Length + " уровней LOD, найдено " +
                    models.Length;
                return false;
            }
            for (int i = 0; i < models.Length; i++)
                if (!models[i])
                {
                    reason = "пустая ссылка LOD" + i;
                    return false;
                }
            return true;
        }

        internal static void CheckLodReferenceContract()
        {
            var first = new GameObject("LOD ref a");
            var second = new GameObject("LOD ref b");
            var third = new GameObject("LOD ref c");
            try
            {
                if (TryValidateLodModels(null, out _) ||
                    TryValidateLodModels(Array.Empty<GameObject>(), out string emptyReason) ||
                    string.IsNullOrEmpty(emptyReason) ||
                    TryValidateLodModels(new GameObject[2], out string wrongSize) ||
                    string.IsNullOrEmpty(wrongSize) || !wrongSize.Contains("3") ||
                    TryValidateLodModels(new GameObject[3], out string nullEntry) ||
                    string.IsNullOrEmpty(nullEntry) || !nullEntry.Contains("LOD") ||
                    !TryValidateLodModels(new[] { first, second, third }, out _))
                    throw new InvalidOperationException("Проверка ссылок LOD-массивов Island 39");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
                UnityEngine.Object.DestroyImmediate(third);
            }
        }

        private static void Fail(string error)
        {
            Debug.LogError("Island 39 scene check: " + error);
            EditorUtility.DisplayDialog("Проверка сцены Island 39 не пройдена", error, "ОК");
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
