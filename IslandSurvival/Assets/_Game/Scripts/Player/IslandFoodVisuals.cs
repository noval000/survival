using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    public sealed class IslandFoodVisuals : MonoBehaviour
    {
        private const int MaxInstancesPerBatch = 1023;
        private const int MaxFallbackVisualObjects = 512;
        // Bound decorative matrix storage if a future island adds many more sources.
        // Gameplay nodes and their colliders are never capped.
        private const int MaxDecorativeInstancesPerCategory = 4096;
        internal sealed class Source
        {
            public ResourceNode node;
            public Matrix4x4[] foliage;
            public Matrix4x4[] berries;
            public Matrix4x4 spring;
            public bool hasSpring;
            public bool wasActive;
        }

        private Mesh sphereMesh;
        private Mesh cylinderMesh;
        private Material foliageMaterial;
        private Material berryMaterial;
        private Material waterMaterial;
        private Matrix4x4[][] foliageBatches;
        private Matrix4x4[][] berryBatches;
        private Matrix4x4[][] springBatches;
        private Source[] sources;
        private int batchRebuildCount;
        private GameObject[] fallbackVisuals = Array.Empty<GameObject>();
        private int fallbackVisualCount;
        private Material fallbackFoliageMaterial, fallbackBerryMaterial, fallbackWaterMaterial;

        internal void Initialize(Source[] resourceSources)
        {
            sources = resourceSources ?? Array.Empty<Source>();
            // Preserve visible and interactive sources on devices without instancing.
            // The fallback is capped; every gameplay node and collider is retained.
            if (!SystemInfo.supportsInstancing)
            {
                CreateFallbackVisuals(sources);
                enabled = false;
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader)
            {
                Debug.LogError("Не найден шейдер для визуальных ресурсов острова");
                CreateFallbackVisuals(sources);
                enabled = false;
                return;
            }

            sphereMesh = GetPrimitiveMesh(PrimitiveType.Sphere);
            cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            if (!sphereMesh || !cylinderMesh)
            {
                Debug.LogError("Не удалось получить стандартные меши ресурсов острова");
                CreateFallbackVisuals(sources);
                enabled = false;
                return;
            }

            foliageMaterial = CreateMaterial(shader, new Color(.19f, .36f, .12f));
            berryMaterial = CreateMaterial(shader, new Color(.55f, .08f, .12f));
            waterMaterial = CreateMaterial(shader, new Color(.18f, .48f, .65f));
            RebuildBatches();
        }

        private void CreateFallbackVisuals(Source[] resourceSources)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) return;

            fallbackFoliageMaterial = CreateFallbackMaterial(shader, new Color(.19f, .36f, .12f));
            fallbackBerryMaterial = CreateFallbackMaterial(shader, new Color(.55f, .08f, .12f));
            fallbackWaterMaterial = CreateFallbackMaterial(shader, new Color(.18f, .48f, .65f));
            fallbackVisualCount = CountFallbackVisuals(resourceSources, MaxFallbackVisualObjects);
            fallbackVisuals = new GameObject[fallbackVisualCount];
            int index = 0;
            foreach (var source in resourceSources)
            {
                if (source == null || !source.node) continue;
                AddFallbackInstances(source.foliage, PrimitiveType.Sphere, fallbackFoliageMaterial, source.node.transform, ref index);
                AddFallbackInstances(source.berries, PrimitiveType.Sphere, fallbackBerryMaterial, source.node.transform, ref index);
                if (source.hasSpring && index < fallbackVisuals.Length)
                    fallbackVisuals[index++] = CreateFallbackPrimitive(PrimitiveType.Cylinder,
                        source.node.transform.worldToLocalMatrix * source.spring, fallbackWaterMaterial, source.node.transform);
            }
        }

        private static Material CreateFallbackMaterial(Shader shader, Color color) => new Material(shader) { color = color };

        private static int CountFallbackVisuals(Source[] resourceSources, int maximum)
        {
            int count = 0;
            if (resourceSources == null || maximum <= 0) return 0;
            foreach (var source in resourceSources)
            {
                if (source == null || !source.node) continue;
                count = AddWithinLimit(count, source.foliage?.Length ?? 0, maximum);
                count = AddWithinLimit(count, source.berries?.Length ?? 0, maximum);
                if (source.hasSpring) count = AddWithinLimit(count, 1, maximum);
                if (count == maximum) break;
            }
            return count;
        }

        private static int AddWithinLimit(int current, int requested, int maximum) =>
            current >= maximum || requested <= 0 ? current : current + Mathf.Min(requested, maximum - current);

        private void AddFallbackInstances(Matrix4x4[] matrices, PrimitiveType type, Material material, Transform sourceRoot, ref int index)
        {
            if (matrices == null) return;
            for (int i = 0; i < matrices.Length && index < fallbackVisuals.Length; i++)
                fallbackVisuals[index++] = CreateFallbackPrimitive(type,
                    sourceRoot.worldToLocalMatrix * matrices[i], material, sourceRoot);
        }

        private static GameObject CreateFallbackPrimitive(PrimitiveType type, Matrix4x4 matrix, Material material, Transform sourceRoot)
        {
            var instance = GameObject.CreatePrimitive(type);
            instance.name = "Декор источника";
            instance.transform.SetParent(sourceRoot, false);
            instance.transform.localPosition = matrix.GetColumn(3);
            instance.transform.localRotation = matrix.rotation;
            instance.transform.localScale = matrix.lossyScale;
            var collider = instance.GetComponent<Collider>();
            if (collider) Destroy(collider);
            var renderer = instance.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = material;
            return instance;
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            return new Material(shader) { color = color, enableInstancing = true };
        }

        private static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var temporary = GameObject.CreatePrimitive(type);
            var filter = temporary.GetComponent<MeshFilter>();
            var mesh = filter ? filter.sharedMesh : null;
            UnityEngine.Object.Destroy(temporary);
            return mesh;
        }

        private static Matrix4x4[][] BuildBatches(Matrix4x4[] instances)
        {
            if (instances == null || instances.Length == 0) return Array.Empty<Matrix4x4[]>();
            int batchCount = (instances.Length + MaxInstancesPerBatch - 1) / MaxInstancesPerBatch;
            var batches = new Matrix4x4[batchCount][];
            for (int batch = 0; batch < batchCount; batch++)
            {
                int start = batch * MaxInstancesPerBatch;
                int count = Mathf.Min(MaxInstancesPerBatch, instances.Length - start);
                batches[batch] = new Matrix4x4[count];
                Array.Copy(instances, start, batches[batch], 0, count);
            }
            return batches;
        }

        private static int CountBatches(int instances)
        {
            return instances <= 0 ? 0 : (instances + MaxInstancesPerBatch - 1) / MaxInstancesPerBatch;
        }

        private static int AddWithinBudget(int current, int requested)
        {
            if (requested <= 0 || current >= MaxDecorativeInstancesPerCategory) return current;
            return current + Mathf.Min(requested, MaxDecorativeInstancesPerCategory - current);
        }

        private void LateUpdate()
        {
            if (!enabled) return;
            bool sourceStateChanged = false;
            foreach (var source in sources)
            {
                bool active = source.node && source.node.isActiveAndEnabled;
                if (active == source.wasActive) continue;
                source.wasActive = active;
                sourceStateChanged = true;
            }
            if (sourceStateChanged) RebuildBatches();
            DrawBatches(sphereMesh, foliageMaterial, foliageBatches);
            DrawBatches(sphereMesh, berryMaterial, berryBatches);
            DrawBatches(cylinderMesh, waterMaterial, springBatches);
        }

        private void RebuildBatches()
        {
            batchRebuildCount++;
            int foliageCount = 0, berryCount = 0, springCount = 0;
            foreach (var source in sources)
            {
                source.wasActive = source.node && source.node.isActiveAndEnabled;
                if (!source.wasActive) continue;
                if (source.foliage != null) foliageCount = AddWithinBudget(foliageCount, source.foliage.Length);
                if (source.berries != null) berryCount = AddWithinBudget(berryCount, source.berries.Length);
                if (source.hasSpring) springCount = AddWithinBudget(springCount, 1);
            }

            var foliage = new Matrix4x4[foliageCount];
            var berries = new Matrix4x4[berryCount];
            var springs = new Matrix4x4[springCount];
            int foliageIndex = 0, berryIndex = 0, springIndex = 0;
            foreach (var source in sources)
            {
                if (!source.wasActive) continue;
                if (source.foliage != null && foliageIndex < foliage.Length)
                {
                    int count = Mathf.Min(source.foliage.Length, foliage.Length - foliageIndex);
                    Array.Copy(source.foliage, 0, foliage, foliageIndex, count);
                    foliageIndex += count;
                }
                if (source.berries != null && berryIndex < berries.Length)
                {
                    int count = Mathf.Min(source.berries.Length, berries.Length - berryIndex);
                    Array.Copy(source.berries, 0, berries, berryIndex, count);
                    berryIndex += count;
                }
                if (source.hasSpring && springIndex < springs.Length) springs[springIndex++] = source.spring;
            }
            foliageBatches = BuildBatches(foliage);
            berryBatches = BuildBatches(berries);
            springBatches = BuildBatches(springs);
        }

        private static void DrawBatches(Mesh mesh, Material material, Matrix4x4[][] batches)
        {
            if (!mesh || !material || batches == null) return;
            foreach (var batch in batches)
                if (batch.Length > 0)
                    Graphics.DrawMeshInstanced(mesh, 0, material, batch, batch.Length, null,
                        ShadowCastingMode.Off, false);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < fallbackVisuals.Length; i++)
                if (fallbackVisuals[i]) Destroy(fallbackVisuals[i]);
            if (foliageMaterial) Destroy(foliageMaterial);
            if (berryMaterial) Destroy(berryMaterial);
            if (waterMaterial) Destroy(waterMaterial);
            if (fallbackFoliageMaterial) Destroy(fallbackFoliageMaterial);
            if (fallbackBerryMaterial) Destroy(fallbackBerryMaterial);
            if (fallbackWaterMaterial) Destroy(fallbackWaterMaterial);
        }

#if UNITY_EDITOR
        public static void CheckInstanceBatches()
        {
            if (CountBatches(0) != 0 || CountBatches(1) != 1 || CountBatches(1023) != 1 ||
                CountBatches(1024) != 2 || CountBatches(1800) != 2 ||
                AddWithinBudget(0, 0) != 0 || AddWithinBudget(0, 1800) != 1800 ||
                AddWithinBudget(4000, 200) != 4096 || AddWithinBudget(4096, 1) != 4096 ||
                AddWithinBudget(4096, -1) != 4096)
                throw new InvalidOperationException("Некорректное разбиение инстансов по лимиту Unity");
            if (FallbackVisualCountForCheck(0) != 0 || FallbackVisualCountForCheck(512) != 512 ||
                FallbackVisualCountForCheck(513) != 512 || FallbackVisualCountForCheck(10000) != 512)
                throw new InvalidOperationException("Некорректен лимит fallback-визуалов источников еды");

            var input = new Matrix4x4[1800];
            var batches = BuildBatches(input);
            if (batches.Length != 2 || batches[0].Length != 1023 || batches[1].Length != 777)
                throw new InvalidOperationException("Размер пакетов превышает лимит DrawMeshInstanced");

            var root = new GameObject("Проверка игровых узлов без instancing");
            try
            {
                var nodeObject = new GameObject("Игровой источник");
                nodeObject.transform.SetParent(root.transform, false);
                var node = nodeObject.AddComponent<ResourceNode>();
                node.Configure(ResourceKind.Berries, 12);
                var collider = nodeObject.AddComponent<SphereCollider>();
                var visuals = root.AddComponent<IslandFoodVisuals>();
                visuals.Initialize(new[] { new Source { node = node, foliage = new Matrix4x4[5], berries = new Matrix4x4[8] } });
                if (!node.enabled || !collider.enabled || visuals.sources == null || visuals.sources.Length != 1)
                    throw new InvalidOperationException("Отключение визуального backend затронуло игровой источник");

                // A stable source set should reuse its built batches; rebuilding allocates
                // three flattened arrays plus per-batch arrays and is only needed on change.
                if (visuals.enabled)
                {
                    int built = visuals.batchRebuildCount;
                    visuals.LateUpdate();
                    visuals.LateUpdate();
                    if (visuals.batchRebuildCount != built)
                        throw new InvalidOperationException("Batch-буферы перестроены без изменения состояния источников");

                    node.enabled = false;
                    visuals.LateUpdate();
                    if (visuals.batchRebuildCount != built + 1 || visuals.foliageBatches[0].Length != 0 ||
                        visuals.berryBatches[0].Length != 0)
                        throw new InvalidOperationException("Изменение источника не обновило batch-буферы ровно один раз");
                    visuals.LateUpdate();
                    if (visuals.batchRebuildCount != built + 1)
                        throw new InvalidOperationException("Истощённый источник повторно перестраивает batch-буферы");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        internal static int FallbackVisualCountForCheck(int requested) => AddWithinLimit(0, requested, MaxFallbackVisualObjects);
#endif
    }
}
