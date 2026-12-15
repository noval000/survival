using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public static class IslandFoodSources
    {
        private const int BushCount = 180;
        private const int SpringCount = 40;
        private const float SeaLevel = 22f;

        public static void Generate()
        {
            var terrain = Terrain.activeTerrain;
            if (!terrain || Object.FindFirstObjectByType<IslandFoodVisuals>()) return;
            if (!Shader.Find("Universal Render Pipeline/Lit") && !Shader.Find("Standard")) return;

            var random = new System.Random(42018);
            var origin = terrain.transform.position;
            var size = terrain.terrainData.size;
            var root = new GameObject("Island food sources");
            var sources = new List<IslandFoodVisuals.Source>(BushCount + SpringCount);
            int bushes = 0, springCount = 0;
            for (int i = 0; i < 5000 && (bushes < BushCount || springCount < SpringCount); i++)
            {
                float u = (float)random.NextDouble(), v = (float)random.NextDouble();
                var p = origin + new Vector3(u * size.x, 0, v * size.z);
                p.y = terrain.SampleHeight(p) + origin.y;
                float slope = terrain.terrainData.GetSteepness(u, v);
                if (p.y < 28 || slope > 18) continue;

                bool spring = springCount < SpringCount && (bushes >= BushCount || i % 5 == 0);
                var kind = spring ? ResourceKind.DrinkingWater : ResourceKind.Berries;
                var biome = IslandBiomeDistribution.Calculate(p.y - origin.y, slope, SeaLevel,
                    IslandBiomeDistribution.Moisture(u, v));
                if (random.NextDouble() > IslandBiomeDistribution.ResourceSuitability(kind, biome)) continue;
                if (spring)
                {
                    var node = CreateNode(root.transform, p, ResourceKind.DrinkingWater, 10, .65f);
                    sources.Add(new IslandFoodVisuals.Source
                    {
                        node = node,
                        hasSpring = true,
                        spring = Matrix4x4.TRS(p + Vector3.up * .15f, Quaternion.identity,
                            new Vector3(1.2f, .15f, 1.2f))
                    });
                    springCount++;
                    continue;
                }
                if (bushes >= BushCount) continue;

                var bush = CreateNode(root.transform, p, ResourceKind.Berries, 12, .65f);
                var source = new IslandFoodVisuals.Source { node = bush, foliage = new Matrix4x4[5], berries = new Matrix4x4[8] };
                for (int j = 0; j < 5; j++)
                {
                    float angle = j * 2.4f;
                    var position = p + new Vector3(Mathf.Cos(angle) * .3f, .45f, Mathf.Sin(angle) * .3f);
                    source.foliage[j] = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(.7f, .8f, .7f));
                }
                for (int j = 0; j < 8; j++)
                {
                    float angle = j * 2.4f;
                    var position = p + new Vector3(Mathf.Cos(angle) * .55f, .6f, Mathf.Sin(angle) * .55f);
                    source.berries[j] = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * .12f);
                }
                sources.Add(source);
                bushes++;
            }

            var visuals = root.AddComponent<IslandFoodVisuals>();
            visuals.Initialize(sources.ToArray());
        }

        private static ResourceNode CreateNode(Transform parent, Vector3 position, ResourceKind kind, int amount, float radius)
        {
            var node = new GameObject(kind == ResourceKind.DrinkingWater ? "Источник питьевой воды" : "Ягодный куст");
            node.transform.SetParent(parent, false);
            node.transform.position = position;
            node.AddComponent<ResourceNode>().Configure(kind, amount);
            var collider = node.AddComponent<SphereCollider>();
            collider.center = Vector3.up * .45f;
            collider.radius = radius;
            return node.GetComponent<ResourceNode>();
        }
    }
}
