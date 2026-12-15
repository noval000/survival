using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    public sealed class IslandFoodVisuals : MonoBehaviour
    {
        private const int MaxInstancesPerBatch = 1023;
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

        internal void Initialize(Source[] resourceSources)
        {
            sources = resourceSources ?? Array.Empty<Source>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader)
            {
                Debug.LogError("Не найден шейдер для визуальных ресурсов острова");
                enabled = false;
                return;
            }

            sphereMesh = GetPrimitiveMesh(PrimitiveType.Sphere);
            cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            if (!sphereMesh || !cylinderMesh)
            {
                Debug.LogError("Не удалось получить стандартные меши ресурсов острова");
                enabled = false;
                return;
            }

            foliageMaterial = CreateMaterial(shader, new Color(.19f, .36f, .12f));
            berryMaterial = CreateMaterial(shader, new Color(.55f, .08f, .12f));
            waterMaterial = CreateMaterial(shader, new Color(.18f, .48f, .65f));
            if (!SystemInfo.supportsInstancing)
            {
                CreateFallbackVisuals();
                enabled = false;
                return;
            }
            RebuildBatches();
        }

        private void CreateFallbackVisuals()
        {
            foreach (var source in sources)
            {
                if (!source.node) continue;
                if (source.foliage != null)
                    foreach (var matrix in source.foliage) CreateFallbackPart(source.node.transform, PrimitiveType.Sphere, matrix, foliageMaterial);
                if (source.berries != null)
                    foreach (var matrix in source.berries) CreateFallbackPart(source.node.transform, PrimitiveType.Sphere, matrix, berryMaterial);
                if (source.hasSpring) CreateFallbackPart(source.node.transform, PrimitiveType.Cylinder, source.spring, waterMaterial);
            }
        }

        private static void CreateFallbackPart(Transform parent, PrimitiveType type, Matrix4x4 matrix, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, true);
            part.transform.position = matrix.MultiplyPoint3x4(Vector3.zero);
            part.transform.rotation = matrix.rotation;
            part.transform.localScale = matrix.lossyScale;
            var collider = part.GetComponent<Collider>();
            if (collider)
            {
                collider.enabled = false;
                Destroy(collider);
            }
            part.GetComponent<Renderer>().sharedMaterial = material;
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
            Object.Destroy(temporary);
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
            int foliageCount = 0, berryCount = 0, springCount = 0;
            foreach (var source in sources)
            {
                source.wasActive = source.node && source.node.isActiveAndEnabled;
                if (!source.wasActive) continue;
                if (source.foliage != null) foliageCount += source.foliage.Length;
                if (source.berries != null) berryCount += source.berries.Length;
                if (source.hasSpring) springCount++;
            }

            var foliage = new Matrix4x4[foliageCount];
            var berries = new Matrix4x4[berryCount];
            var springs = new Matrix4x4[springCount];
            int foliageIndex = 0, berryIndex = 0, springIndex = 0;
            foreach (var source in sources)
            {
                if (!source.wasActive) continue;
                if (source.foliage != null)
                {
                    Array.Copy(source.foliage, 0, foliage, foliageIndex, source.foliage.Length);
                    foliageIndex += source.foliage.Length;
                }
                if (source.berries != null)
                {
                    Array.Copy(source.berries, 0, berries, berryIndex, source.berries.Length);
                    berryIndex += source.berries.Length;
                }
                if (source.hasSpring) springs[springIndex++] = source.spring;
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
            if (foliageMaterial) Destroy(foliageMaterial);
            if (berryMaterial) Destroy(berryMaterial);
            if (waterMaterial) Destroy(waterMaterial);
        }

#if UNITY_EDITOR
        public static void CheckInstanceBatches()
        {
            if (CountBatches(0) != 0 || CountBatches(1) != 1 || CountBatches(1023) != 1 ||
                CountBatches(1024) != 2 || CountBatches(1800) != 2)
                throw new InvalidOperationException("Некорректное разбиение инстансов по лимиту Unity");

            var input = new Matrix4x4[1800];
            var batches = BuildBatches(input);
            if (batches.Length != 2 || batches[0].Length != 1023 || batches[1].Length != 777)
                throw new InvalidOperationException("Размер пакетов превышает лимит DrawMeshInstanced");
        }
#endif
    }
}
