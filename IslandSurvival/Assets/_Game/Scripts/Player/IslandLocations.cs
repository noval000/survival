using System;
using System.Collections.Generic;
using IslandSurvival.UI;
using UnityEngine;

namespace IslandSurvival.Player
{
    // R24 — diverse exploration sites. A location is a named, discoverable point
    // of interest placed deterministically across the generated island so every
    // playthrough offers the same places to explore: a coastal wreck, a forest
    // camp, a mountain lookout, dry ruins and a marsh shack. Each kind is tied
    // to the biome where it belongs (via IslandBiomeDistribution), carries a
    // Russian name/description and a declared loot list that the follow-up
    // "resource spawning" task (R25) consumes. FieldSite builds the visible landmark and loot.

    // Append-only: LocationKind is serialized as an integer in world snapshots.
    public enum LocationKind { CoastalWreck, ForestCamp, MountainLookout, DryRuins, MarshShack }

    public readonly struct LootEntry
    {
        public readonly ResourceKind Kind;
        public readonly int Count;

        public LootEntry(ResourceKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    public sealed class LocationDefinition
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly IslandBiomeDistribution.Weights Affinity;
        public readonly LootEntry[] Loot;

        public LocationDefinition(string id, string name, string description,
            IslandBiomeDistribution.Weights affinity, params LootEntry[] loot)
        {
            Id = id;
            Name = name;
            Description = description;
            Affinity = affinity;
            Loot = loot ?? new LootEntry[0];
        }
    }

    public static class LocationCatalog
    {
        public const int KindCount = 5;

        private static readonly LocationDefinition CoastalWreck = new LocationDefinition(
            "coastal_wreck", "Обломки лодки",
            "Выброшенная на берег лодка. Здесь можно найти дерево, металл и копьё.",
            new IslandBiomeDistribution.Weights { beach = 1f },
            new LootEntry(ResourceKind.Wood, 10),
            new LootEntry(ResourceKind.Metal, 2),
            new LootEntry(ResourceKind.WoodenSpear, 1));

        private static readonly LocationDefinition ForestCamp = new LocationDefinition(
            "forest_camp", "Охотничий лагерь",
            "Покинутая стоянка в лесу. Здесь можно найти дерево, ягоды и бинт.",
            new IslandBiomeDistribution.Weights { forest = 1f },
            new LootEntry(ResourceKind.Wood, 8),
            new LootEntry(ResourceKind.Berries, 4),
            new LootEntry(ResourceKind.Bandage, 1));

        private static readonly LocationDefinition MountainLookout = new LocationDefinition(
            "mountain_lookout", "Смотровая вышка",
            "Старая вышка на возвышенности. Здесь можно найти камень, железо и бинт.",
            new IslandBiomeDistribution.Weights { mountain = 1f },
            new LootEntry(ResourceKind.Stone, 6),
            new LootEntry(ResourceKind.IronOre, 2),
            new LootEntry(ResourceKind.Bandage, 1));

        private static readonly LocationDefinition DryRuins = new LocationDefinition(
            "dry_ruins", "Руины",
            "Развалины на сухой равнине. Здесь можно найти камень, металл и бинты.",
            new IslandBiomeDistribution.Weights { dry = 1f },
            new LootEntry(ResourceKind.Stone, 8),
            new LootEntry(ResourceKind.Metal, 3),
            new LootEntry(ResourceKind.Bandage, 2));

        private static readonly LocationDefinition MarshShack = new LocationDefinition(
            "marsh_shack", "Болотная хижина",
            "Полузатопленная хижина. Здесь можно найти воду, ягоды и бинт.",
            new IslandBiomeDistribution.Weights { marsh = 1f },
            new LootEntry(ResourceKind.DrinkingWater, 2),
            new LootEntry(ResourceKind.Berries, 4),
            new LootEntry(ResourceKind.Bandage, 1));

        public static LocationDefinition Get(LocationKind kind)
        {
            switch (kind)
            {
                case LocationKind.CoastalWreck: return CoastalWreck;
                case LocationKind.ForestCamp: return ForestCamp;
                case LocationKind.MountainLookout: return MountainLookout;
                case LocationKind.DryRuins: return DryRuins;
                case LocationKind.MarshShack: return MarshShack;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

#if UNITY_EDITOR
        internal static void CheckLocationCatalog()
        {
            if (KindCount != Enum.GetValues(typeof(LocationKind)).Length)
                throw new InvalidOperationException("Число видов локаций не совпадает с перечислением");

            foreach (LocationKind kind in Enum.GetValues(typeof(LocationKind)))
            {
                var first = Get(kind);
                var second = Get(kind);
                if (!ReferenceEquals(first, second) || string.IsNullOrEmpty(first.Id) ||
                    string.IsNullOrEmpty(first.Name) || string.IsNullOrEmpty(first.Description))
                    throw new InvalidOperationException("Некорректная или не кэшированная локация: " + kind);

                float sum = first.Affinity.forest + first.Affinity.beach + first.Affinity.mountain +
                    first.Affinity.dry + first.Affinity.marsh;
                if (float.IsNaN(sum) || float.IsInfinity(sum) || Mathf.Abs(sum - 1f) > .0001f ||
                    first.Affinity.forest < 0f || first.Affinity.beach < 0f || first.Affinity.mountain < 0f ||
                    first.Affinity.dry < 0f || first.Affinity.marsh < 0f)
                    throw new InvalidOperationException("Привязка локации к биомам не нормализована: " + kind);
                int dominant = 0;
                if (first.Affinity.forest > .999f) dominant++;
                if (first.Affinity.beach > .999f) dominant++;
                if (first.Affinity.mountain > .999f) dominant++;
                if (first.Affinity.dry > .999f) dominant++;
                if (first.Affinity.marsh > .999f) dominant++;
                if (dominant != 1)
                    throw new InvalidOperationException("Локация не привязана ровно к одному биому: " + kind);

                if (first.Loot == null || first.Loot.Length == 0)
                    throw new InvalidOperationException("Локация без содержимого: " + kind);
                var seen = new HashSet<ResourceKind>();
                foreach (var entry in first.Loot)
                {
                    if (!Enum.IsDefined(typeof(ResourceKind), entry.Kind) || entry.Count <= 0)
                        throw new InvalidOperationException("Некорректное содержимое локации: " + kind);
                    if (!seen.Add(entry.Kind))
                        throw new InvalidOperationException("Дублирующееся содержимое локации: " + kind);
                }
            }
        }
#endif
    }

    public readonly struct LocationSite
    {
        public readonly LocationKind Kind;
        public readonly float U;
        public readonly float V;

        public LocationSite(LocationKind kind, float u, float v)
        {
            Kind = kind;
            U = u;
            V = v;
        }
    }

    public sealed class WorldLocation : MonoBehaviour
    {
        [SerializeField] private LocationKind kind;
        public LocationKind Kind => kind;
        public string DisplayName => LocationCatalog.Get(kind).Name;
        public string Description => LocationCatalog.Get(kind).Description;
        public bool Discovered { get; private set; }

        public void Configure(LocationKind locationKind) => kind = locationKind;

        public void Discover() => Discovered = true;

        private void Start()
        {
            if (!GetComponent<FieldSite>()) gameObject.AddComponent<FieldSite>();
        }

        private void OnEnable() => IslandLocations.Register(this);
        private void OnDisable() => IslandLocations.Unregister(this);

        private void Update()
        {
            if (Discovered) return;
            var player = IslandLocations.Player;
            if (player && (player.position - transform.position).sqrMagnitude < IslandLocations.DiscoveryRadiusSq)
                Discover();
        }
    }

    public static class IslandLocations
    {
        // Deterministic contract shared by the runtime generator and the checks.
        // SeaLevel/MaxSlope must agree with the terrain painter thresholds.
        public const float SeaLevel = 22f;
        public const float MaxSlope = 30f;
        public const float MinSpawnDistance = .18f;
        public const float MinSiteSpacing = .10f;
        public const float DiscoveryRadius = 14f;
        public const float MinSuitability = .5f;
        public const int TargetCountPerKind = 2;
        public const int CandidateGrid = 44;
        public const int DefaultSeed = 42017;
        internal const int SeedOffset = 71013;
        private const float WorldSize = 2000f;
        internal static float DiscoveryRadiusSq => DiscoveryRadius * DiscoveryRadius;

        private static readonly List<WorldLocation> Registered = new List<WorldLocation>();
        private static Transform player;
        public static Transform Player => player;

        public static void BindPlayer(Transform value) => player = value;

        internal static void Register(WorldLocation location)
        {
            if (location && !Registered.Contains(location)) Registered.Add(location);
        }

        internal static void Unregister(WorldLocation location) => Registered.Remove(location);

        private sealed class Candidate
        {
            public readonly float U;
            public readonly float V;
            public readonly IslandBiomeDistribution.Weights Biome;
            public bool Used;

            public Candidate(float u, float v, IslandBiomeDistribution.Weights biome)
            {
                U = u;
                V = v;
                Biome = biome;
            }
        }

        public static void Generate()
        {
            var terrain = Terrain.activeTerrain;
            if (!terrain || UnityEngine.Object.FindFirstObjectByType<WorldLocation>()) return;
            var data = terrain.terrainData;
            var sites = PlanLocations(DefaultSeed,
                (u, v) => data.GetInterpolatedHeight(u, v),
                (u, v) => data.GetSteepness(u, v),
                IslandBiomeDistribution.Moisture);
            var root = new GameObject("Места исследования");
            var origin = terrain.transform.position;
            var size = data.size;
            foreach (var site in sites)
            {
                var position = origin + new Vector3(site.U * size.x, 0f, site.V * size.z);
                position.y = terrain.SampleHeight(position) + origin.y;
                var marker = new GameObject(LocationCatalog.Get(site.Kind).Name);
                marker.transform.SetParent(root.transform, false);
                marker.transform.position = position;
                marker.AddComponent<WorldLocation>().Configure(site.Kind);
                SpawnLoot(marker.transform, site.Kind, position);
            }
            // Two accessible trail stops. No extra ResourceNode IDs in existing resource snapshots.
            for (int side = 0; side < 2; side++)
            for (int step = 0; step < 32; step++)
            {
                float angle = (side == 0 ? 0f : Mathf.PI) + step*.54f;
                float distance = (side == 0 ? 52f : 118f) + step*2f;
                float u = .5f+Mathf.Cos(angle)*distance/size.x;
                float v = .5f+Mathf.Sin(angle)*distance/size.z;
                if (u<=0 || v<=0 || u>=1 || v>=1 || data.GetSteepness(u,v)>12f ||
                    data.GetInterpolatedHeight(u,v)<SeaLevel+1.5f) continue;
                var location = side==0 ? LocationKind.ForestCamp : LocationKind.DryRuins;
                var waypoint = new GameObject(LocationCatalog.Get(location).Name);
                waypoint.transform.SetParent(root.transform,false);
                waypoint.transform.position = origin+new Vector3(u*size.x,data.GetInterpolatedHeight(u,v),v*size.z);
                waypoint.AddComponent<WorldLocation>().Configure(location);
                break;
            }
        }

        // R25 (resource spawning half): each location also grants its declared
        // loot as a small deterministic ring of gather-able ResourceNodes, so the
        // R24 catalogue becomes real, collectable world content. The offsets are
        // pure (no scene) so the contract check can verify them without a scene.
        internal const float LootRadius = 1.4f;
        internal const float LootColliderCenter = .45f;
        internal const float LootColliderRadius = .5f;

        internal static Vector3 LootOffset(int index, int total)
        {
            float angle = index * 2f * Mathf.PI / Mathf.Max(1, total);
            return new Vector3(Mathf.Cos(angle) * LootRadius, 0f, Mathf.Sin(angle) * LootRadius);
        }

        private static void SpawnLoot(Transform parent, LocationKind kind, Vector3 position)
        {
            var loot = LocationCatalog.Get(kind).Loot;
            for (int i = 0; i < loot.Length; i++)
            {
                var entry = loot[i];
                var nodeObject = new GameObject(ItemCatalog.Get(entry.Kind).Name);
                nodeObject.transform.SetParent(parent, false);
                nodeObject.transform.position = position + LootOffset(i, loot.Length);
                nodeObject.AddComponent<ResourceNode>().Configure(entry.Kind, entry.Count);
                if (!Application.isBatchMode)
                    ItemVisuals.Attach(nodeObject.transform, entry.Kind,
                        new Bounds(Vector3.up*.39f,new Vector3(.74f,.76f,.74f)), true);
                var collider = nodeObject.AddComponent<SphereCollider>();
                collider.center = Vector3.up * LootColliderCenter;
                collider.radius = LootColliderRadius;
            }
        }

        public static WorldLocation Nearest(Vector3 position, float radius)
        {
            float radiusSq = radius * radius;
            WorldLocation best = null;
            float bestDistanceSq = radiusSq;
            for (int i = 0; i < Registered.Count; i++)
            {
                var location = Registered[i];
                if (!location) continue;
                float distanceSq = (location.transform.position - position).sqrMagnitude;
                if (distanceSq < bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    best = location;
                }
            }
            return best;
        }

        public static void DrawDiscoveredMarkers(Rect rect, Terrain terrain)
        {
            if (!terrain || Event.current.type != EventType.Repaint) return;
            var size = terrain.terrainData.size;
            if (size.x <= 0f || size.z <= 0f) return;
            for (int i = 0; i < Registered.Count; i++)
            {
                var location = Registered[i];
                if (!location || !location.Discovered) continue;
                var local = location.transform.position - terrain.transform.position;
                float x = rect.x + Mathf.Clamp01(local.x / size.x) * rect.width;
                float y = rect.y + (1f - Mathf.Clamp01(local.z / size.z)) * rect.height;
                int column = Mathf.Clamp(Mathf.FloorToInt(local.x / size.x * 10f), 0, 9);
                int row = Mathf.Clamp(Mathf.FloorToInt((1f - local.z / size.z) * 10f), 0, 9);
                GameplayHud.MapMarker(rect, new Vector2(x, y),
                    location.DisplayName + " • " + GameplayMapLayout.Square(column, row), Color.white);
            }
        }

        // Deterministic placement: sample a jittered grid of terrain coordinates,
        // keep the walkable land away from the spawn, then greedily assign each
        // kind the most suitable remaining candidate while honouring the global
        // minimum spacing. The result is a fixed, diverse and separated set of
        // sites for a given seed and terrain.
        public static List<LocationSite> PlanLocations(int seed, Func<float, float, float> heightAt,
            Func<float, float, float> slopeAt, Func<float, float, float> moistureAt)
        {
            var rng = new System.Random(seed + SeedOffset);
            var candidates = new List<Candidate>();
            for (int gy = 0; gy < CandidateGrid; gy++)
            for (int gx = 0; gx < CandidateGrid; gx++)
            {
                float u = Mathf.Clamp01((gx + .5f + (float)rng.NextDouble() - .5f) / CandidateGrid);
                float v = Mathf.Clamp01((gy + .5f + (float)rng.NextDouble() - .5f) / CandidateGrid);
                float height = heightAt(u, v);
                float slope = slopeAt(u, v);
                if (height <= SeaLevel || slope > MaxSlope) continue;
                if (Sqr(u - .5f) + Sqr(v - .5f) < MinSpawnDistance * MinSpawnDistance) continue;
                candidates.Add(new Candidate(u, v,
                    IslandBiomeDistribution.Calculate(height, slope, SeaLevel, moistureAt(u, v))));
            }

            var sites = new List<LocationSite>();
            foreach (LocationKind kind in Enum.GetValues(typeof(LocationKind)))
            {
                for (int t = 0; t < TargetCountPerKind; t++)
                {
                    int best = -1;
                    float bestSuitability = -1f;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].Used) continue;
                        if (TooClose(candidates[i], sites)) continue;
                        float suitability = Suitability(kind, candidates[i].Biome);
                        if (suitability >= MinSuitability && suitability > bestSuitability)
                        {
                            bestSuitability = suitability;
                            best = i;
                        }
                    }
                    if (best < 0) break;
                    candidates[best].Used = true;
                    sites.Add(new LocationSite(kind, candidates[best].U, candidates[best].V));
                }
            }
            return sites;
        }

        private static float Suitability(LocationKind kind, IslandBiomeDistribution.Weights biome)
        {
            var affinity = LocationCatalog.Get(kind).Affinity;
            return biome.forest * affinity.forest + biome.beach * affinity.beach +
                biome.mountain * affinity.mountain + biome.dry * affinity.dry +
                biome.marsh * affinity.marsh;
        }

        private static bool TooClose(Candidate candidate, List<LocationSite> sites)
        {
            for (int i = 0; i < sites.Count; i++)
                if (Sqr(candidate.U - sites[i].U) + Sqr(candidate.V - sites[i].V) <
                    MinSiteSpacing * MinSiteSpacing)
                    return true;
            return false;
        }

        private static float Sqr(float value) => value * value;

#if UNITY_EDITOR
        // Self-contained contract check (no scene, assets or saves): a synthetic
        // island with a beach rim, a wide mountain plateau and the shared
        // moisture field must yield every location kind at least once, well
        // separated, clear of the spawn, deterministic for a seed and different
        // for another seed. The real-island tie-in lives in
        // WorldSetupEditor.CheckLocationDiversity.
        internal static void CheckPlacementContract()
        {
            var same = PlanLocations(DefaultSeed, SyntheticHeight, SyntheticSlope, IslandBiomeDistribution.Moisture);
            var repeat = PlanLocations(DefaultSeed, SyntheticHeight, SyntheticSlope, IslandBiomeDistribution.Moisture);
            var other = PlanLocations(DefaultSeed + 1, SyntheticHeight, SyntheticSlope, IslandBiomeDistribution.Moisture);
            AssertPlacement(same, repeat, other, "синтетический остров", LocationCatalog.KindCount);
        }

        // R25 (resource spawning half): the declared loot must be spawnable —
        // every entry resolves in the item catalogue and yields a finite,
        // bounded, mutually distinct offset, so each location's contents stay
        // deterministic and collision-free. No scenes, assets or saves.
        internal static void CheckLootSpawnContract()
        {
            foreach (LocationKind kind in Enum.GetValues(typeof(LocationKind)))
            {
                var loot = LocationCatalog.Get(kind).Loot;
                if (loot == null || loot.Length == 0)
                    throw new InvalidOperationException("Локация без содержимого: " + kind);
                for (int i = 0; i < loot.Length; i++)
                {
                    if (loot[i].Count <= 0)
                        throw new InvalidOperationException("Некорректное содержимое локации: " + kind);
                    ItemCatalog.Get(loot[i].Kind); // must resolve to name the node
                    var offset = LootOffset(i, loot.Length);
                    if (!Finite(offset) || offset.magnitude > LootRadius + .001f)
                        throw new InvalidOperationException("Смещение выдачи вне радиуса локации: " + kind);
                }
                for (int i = 0; i < loot.Length; i++)
                for (int j = i + 1; j < loot.Length; j++)
                    if ((LootOffset(i, loot.Length) - LootOffset(j, loot.Length)).sqrMagnitude < .000001f)
                        throw new InvalidOperationException("Совпадающие места выдачи локации: " + kind);
            }
        }

        private static bool Finite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        internal static void AssertPlacement(List<LocationSite> sites, List<LocationSite> repeat,
            List<LocationSite> other, string label, int minimumDistinctKinds)
        {
            var seen = new bool[LocationCatalog.KindCount];
            foreach (var site in sites)
            {
                if ((int)site.Kind < 0 || (int)site.Kind >= seen.Length)
                    throw new InvalidOperationException("Неизвестный вид локации: " + site.Kind);
                seen[(int)site.Kind] = true;
                if (site.U < 0f || site.U > 1f || site.V < 0f || site.V > 1f ||
                    float.IsNaN(site.U) || float.IsNaN(site.V))
                    throw new InvalidOperationException("Локация вне координат острова: " + label);
                if (Sqr(site.U - .5f) + Sqr(site.V - .5f) < MinSpawnDistance * MinSpawnDistance)
                    throw new InvalidOperationException("Локация слишком близко к точке появления: " + label);
            }
            int distinct = 0;
            for (int i = 0; i < seen.Length; i++)
                if (seen[i])
                    distinct++;
            if (distinct < minimumDistinctKinds)
                throw new InvalidOperationException("Остров не даёт разнообразия локаций: " + label);

            for (int i = 0; i < sites.Count; i++)
            for (int j = i + 1; j < sites.Count; j++)
                if (Sqr(sites[i].U - sites[j].U) + Sqr(sites[i].V - sites[j].V) <
                    MinSiteSpacing * MinSiteSpacing)
                    throw new InvalidOperationException("Локации расположены слишком плотно: " + label);

            if (!SameSites(sites, repeat))
                throw new InvalidOperationException("Размещение локаций не детерминировано: " + label);
            if (SameSites(sites, other))
                throw new InvalidOperationException("Seed не меняет размещение локаций: " + label);
        }

        private static bool SameSites(List<LocationSite> a, List<LocationSite> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].Kind != b[i].Kind || Mathf.Abs(a[i].U - b[i].U) > .000001f ||
                    Mathf.Abs(a[i].V - b[i].V) > .000001f)
                    return false;
            return true;
        }

        private static float SyntheticHeight(float u, float v)
        {
            float r = Mathf.Sqrt(Sqr(u - .5f) + Sqr(v - .5f)) * 2f;
            float island = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, .96f, r));
            float d = Mathf.Sqrt(Sqr((u - .68f) / .22f) + Sqr((v - .72f) / .22f));
            float plateau = Mathf.SmoothStep(1f, .35f, d);
            return SeaLevel + island * (36f + 128f * plateau);
        }

        private static float SyntheticSlope(float u, float v)
        {
            const float du = .002f;
            float hxm = SyntheticHeight(Mathf.Max(0f, u - du), v);
            float hxp = SyntheticHeight(Mathf.Min(1f, u + du), v);
            float hzm = SyntheticHeight(u, Mathf.Max(0f, v - du));
            float hzp = SyntheticHeight(u, Mathf.Min(1f, v + du));
            float gradient = Mathf.Sqrt(Sqr(hxp - hxm) + Sqr(hzp - hzm)) / (2f * du * WorldSize);
            return Mathf.Atan(gradient) * Mathf.Rad2Deg;
        }
#endif
    }
}
