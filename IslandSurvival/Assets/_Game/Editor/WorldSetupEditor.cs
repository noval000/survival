using UnityEngine;
using IslandSurvival.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace IslandSurvival.Editor
{
    public static class WorldSetupEditor
    {
        private const string Root = "Assets/_Game/Generated";
        internal const int DefaultSeed = 42017;
        private const int Resolution = 513;
        private const float Size = 2000f;
        private const float Height = 180f;
        private const float Sea = 22f;

        [MenuItem("Island Survival/Generate World")]
        public static void Generate()
        {
            var window = UnityEditor.EditorWindow.GetWindow<WorldSeedWindow>(true, "Генерация острова");
            window.minSize = new Vector2(320, 110);
            window.Show();
        }

        internal static void Generate(int seed)
        {
            CheckStationLodAssets();
            IslandEnvironment.CheckAlphaMapMemoryBudget();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets/_Game", "Generated");
            string output = Root + "/Seed_" + seed;
            if (AssetDatabase.IsValidFolder(output))
            {
                if (!EditorUtility.DisplayDialog("Пересоздать остров",
                    "Папка Seed_" + seed + " содержит предыдущий результат генератора и будет пересоздана целиком.",
                    "Пересоздать", "Отмена")) return;
                if (!AssetDatabase.DeleteAsset(output))
                {
                    Debug.LogError("Не удалось удалить папку результата: " + output);
                    return;
                }
            }
            AssetDatabase.CreateFolder(Root, "Seed_" + seed);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data = new TerrainData { heightmapResolution = Resolution, size = new Vector3(Size, Height, Size) };
            GetNoiseOffset(seed, out float ox, out float oz);
            var heights = new float[Resolution, Resolution];
            for (int z = 0; z < Resolution; z++)
            for (int x = 0; x < Resolution; x++)
            {
                float u = x / (float)(Resolution - 1), v = z / (float)(Resolution - 1);
                heights[z, x] = HeightAt(ox, oz, u, v);
            }
            data.SetHeights(0, 0, heights);
            AssetDatabase.CreateAsset(data, output + "/Terrain.asset");
            var layer = new TerrainLayer { tileSize = new Vector2(15, 15) };
            var texture = new Texture2D(2, 2);
            texture.SetPixels(new[] { new Color(.24f,.36f,.16f), new Color(.26f,.38f,.18f), new Color(.26f,.38f,.18f), new Color(.24f,.36f,.16f) });
            texture.Apply();
            AssetDatabase.CreateAsset(texture, output + "/Grass.asset");
            layer.diffuseTexture = texture;
            AssetDatabase.CreateAsset(layer, output + "/GrassLayer.terrainlayer");
            data.terrainLayers = new[] { layer };
            var terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
            terrain.name = "Island";
            terrain.heightmapPixelError = 8;
            IslandEnvironment.Generate(terrain, Sea, seed, output);
            var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "Ocean";
            ocean.transform.position = new Vector3(Size / 2, Sea, Size / 2);
            ocean.transform.localScale = new Vector3(600, 1, 600);
            Object.DestroyImmediate(ocean.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var water = new Material(shader) { color = new Color(.035f,.25f,.37f) };
            water.SetFloat("_Smoothness", .85f);
            AssetDatabase.CreateAsset(water, output + "/Ocean.mat");
            ocean.GetComponent<Renderer>().sharedMaterial = water;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            RenderSettings.sun = sun;
            RenderSettings.ambientLight = new Color(.5f,.55f,.65f);
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(Size / 2, data.GetInterpolatedHeight(.5f,.5f) + 2, Size / 2);
            var player = new GameObject("Player");
            player.transform.position = spawn.transform.position;
            var motor = player.AddComponent<CharacterController>();
            motor.height = 1.8f;
            motor.radius = .35f;
            motor.center = new Vector3(0, .9f, 0);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0, 1.65f, 0);
            player.AddComponent<PlayerController>();
            player.AddComponent<MobileControls>();
            var inventory = player.AddComponent<PlayerInventory>();
            var serializedInventory = new SerializedObject(inventory);
            SetLodModels(serializedInventory, "researchTableLodModels", "research_table");
            SetLodModels(serializedInventory, "weaponForgeLodModels", "weapon_forge");
            serializedInventory.FindProperty("researchTableModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Models/Stations/research_table_lod0.glb");
            serializedInventory.FindProperty("weaponForgeModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Models/Stations/weapon_forge_lod0.glb");
            serializedInventory.ApplyModifiedPropertiesWithoutUndo();
            var toolView = player.AddComponent<ToolView>();
            var serializedTools = new SerializedObject(toolView);
            serializedTools.FindProperty("axeModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Models/Tools/stone_axe.glb");
            serializedTools.FindProperty("pickaxeModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Models/Tools/stone_pickaxe.glb");
            serializedTools.ApplyModifiedPropertiesWithoutUndo();
            player.AddComponent<ResourceGatherer>();
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            camera.farClipPlane = 4500;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.55f,.72f,.85f);
            AssetDatabase.SaveAssets();
            string path = output + "/Island.unity";
            EditorSceneManager.SaveScene(scene, path);
            Selection.activeGameObject = terrain.gameObject;
            Debug.Log("Island generated: " + path);
        }

        private static void GetNoiseOffset(int seed, out float ox, out float oz)
        {
            var random = new System.Random(seed);
            ox = random.Next(100, 10000);
            oz = random.Next(100, 10000);
        }

        private static float HeightAt(float ox, float oz, float u, float v)
        {
            float radius = new Vector2(u - .5f, v - .5f).magnitude * 2f;
            float mask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .98f, radius));
            float noise = Mathf.PerlinNoise(ox + u * 5f, oz + v * 5f) * .55f
                + Mathf.PerlinNoise(ox + u * 14f, oz + v * 14f) * .25f
                + Mathf.PerlinNoise(ox + u * 40f, oz + v * 40f) * .08f;
            return Mathf.Clamp01(.025f + mask * (.16f + noise * .7f));
        }

        internal static void CheckGenerationDeterminism()
        {
            float[] points = { 0f, .17f, .5f, .83f, 1f };
            GetNoiseOffset(42017, out float oxA, out float ozA);
            GetNoiseOffset(42018, out float oxB, out float ozB);
            bool differsBySeed = false;
            for (int z = 0; z < points.Length; z++)
            for (int x = 0; x < points.Length; x++)
            {
                float sameA = HeightAt(oxA, ozA, points[x], points[z]);
                float sameB = HeightAt(oxA, ozA, points[x], points[z]);
                float other = HeightAt(oxB, ozB, points[x], points[z]);
                if (float.IsNaN(sameA) || float.IsInfinity(sameA) || sameA < 0f || sameA > 1f ||
                    Mathf.Abs(sameA - sameB) > .000001f)
                    throw new System.InvalidOperationException("Генерация высот не детерминирована");
                differsBySeed |= Mathf.Abs(sameA - other) > .0001f;
                if ((x == 0 || x == points.Length - 1 || z == 0 || z == points.Length - 1) &&
                    sameA > .04f)
                    throw new System.InvalidOperationException("Край острова не опускается под уровень моря");
            }
            if (!differsBySeed)
                throw new System.InvalidOperationException("Seed не меняет форму острова");
        }

        // R21 (island half): the seed-driven heightfield must yield a diverse
        // island — enough land, a coastal band, highland and an inland that the
        // moisture field splits into forest/dry/marsh. This samples the same
        // HeightAt used by the generator and classifies every land sample with
        // IslandBiomeDistribution, tying the seed half of R21 to the biome half
        // without creating scenes, assets or saves.
        internal static void CheckIslandBiomeDiversity()
        {
            GetNoiseOffset(DefaultSeed, out float ox, out float oz);
            const int samples = 33;
            float[] coverage = new float[5]; // forest, beach, mountain, dry, marsh
            int land = 0;
            for (int z = 0; z < samples; z++)
            for (int x = 0; x < samples; x++)
            {
                float u = x / (float)(samples - 1);
                float v = z / (float)(samples - 1);
                float height = HeightAt(ox, oz, u, v) * Height;
                if (height < Sea) continue; // water
                land++;
                var biome = IslandBiomeDistribution.Calculate(height, SlopeDegreesAt(ox, oz, u, v), Sea,
                    IslandBiomeDistribution.Moisture(u, v));
                float sum = biome.forest + biome.beach + biome.mountain + biome.dry + biome.marsh;
                if (float.IsNaN(sum) || float.IsInfinity(sum) || Mathf.Abs(sum - 1f) > .0001f)
                    throw new System.InvalidOperationException("Веса биомов острова не нормализованы");
                coverage[0] += biome.forest;
                coverage[1] += biome.beach;
                coverage[2] += biome.mountain;
                coverage[3] += biome.dry;
                coverage[4] += biome.marsh;
            }
            if (land < 40)
                throw new System.InvalidOperationException("На острове слишком мало суши");
            int distinct = 0;
            for (int i = 0; i < coverage.Length; i++)
                if (coverage[i] / land > .005f)
                    distinct++;
            if (distinct < 4)
                throw new System.InvalidOperationException("Остров не даёт разнообразия биомов");
        }

        // R24 (real-island half): the seed-driven island must also host a
        // diverse, well-spaced set of exploration sites. This reuses the same
        // HeightAt/SlopeDegreesAt the generator uses and the shared
        // IslandLocations placement, tying the location half of R24 to the seed
        // half without creating scenes, assets or saves. The synthetic contract
        // (IslandLocations.CheckPlacementContract) already proves all five kinds;
        // here we require the same four-plus kinds the biome check guarantees,
        // plus spacing, spawn clearance and seed determinism.
        internal static void CheckLocationDiversity()
        {
            GetNoiseOffset(DefaultSeed, out float ox, out float oz);
            float HeightAtSite(float u, float v) => HeightAt(ox, oz, u, v) * WorldHeight;
            float SlopeAtSite(float u, float v) => SlopeDegreesAt(ox, oz, u, v);
            var same = IslandLocations.PlanLocations(DefaultSeed, HeightAtSite, SlopeAtSite, IslandBiomeDistribution.Moisture);
            var repeat = IslandLocations.PlanLocations(DefaultSeed, HeightAtSite, SlopeAtSite, IslandBiomeDistribution.Moisture);
            GetNoiseOffset(DefaultSeed + 1, out float ox2, out float oz2);
            float HeightAtOther(float u, float v) => HeightAt(ox2, oz2, u, v) * WorldHeight;
            float SlopeAtOther(float u, float v) => SlopeDegreesAt(ox2, oz2, u, v);
            var other = IslandLocations.PlanLocations(DefaultSeed + 1, HeightAtOther, SlopeAtOther, IslandBiomeDistribution.Moisture);
            IslandLocations.AssertPlacement(same, repeat, other, "остров 39", LocationCatalog.KindCount - 1);
        }

        private static float SlopeDegreesAt(float ox, float oz, float u, float v)
        {
            float du = 1f / (Resolution - 1f);
            float hxm = HeightAt(ox, oz, Mathf.Max(0f, u - du), v);
            float hxp = HeightAt(ox, oz, Mathf.Min(1f, u + du), v);
            float hzm = HeightAt(ox, oz, u, Mathf.Max(0f, v - du));
            float hzp = HeightAt(ox, oz, u, Mathf.Min(1f, v + du));
            float dhx = (hxp - hxm) * Height;
            float dhz = (hzp - hzm) * Height;
            float horizontal = 2f * du * Size;
            float gradient = Mathf.Sqrt(dhx * dhx + dhz * dhz) / horizontal;
            return Mathf.Atan(gradient) * Mathf.Rad2Deg;
        }

        private static void SetLodModels(SerializedObject target, string propertyName, string prefix)
        {
            var models = target.FindProperty(propertyName);
            models.arraySize = 3;
            for (int i = 0; i < models.arraySize; i++)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/_Game/Models/Stations/{prefix}_lod{i}.glb");
                if (!model || model.GetComponentInChildren<Renderer>(true) == null)
                    throw new System.InvalidOperationException($"Не найдена модель станции {prefix}, LOD{i}");
                models.GetArrayElementAtIndex(i).objectReferenceValue = model;
            }
        }

        internal static void CheckStationLodAssets()
        {
            foreach (string prefix in new[] { "research_table", "weapon_forge" })
                for (int i = 0; i < 3; i++)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"Assets/_Game/Models/Stations/{prefix}_lod{i}.glb");
                    if (!model || model.GetComponentInChildren<Renderer>(true) == null)
                        throw new System.InvalidOperationException($"Некорректная модель станции {prefix}, LOD{i}");
                }
        }
    }

    internal sealed class WorldSeedWindow : EditorWindow
    {
        private int seed = WorldSetupEditor.DefaultSeed;

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Одинаковый seed создаёт результат в той же папке.");
            seed = EditorGUILayout.IntField("Seed", seed);
            using (new EditorGUI.DisabledScope(seed < 0))
            {
                if (GUILayout.Button("Создать остров"))
                {
                    Close();
                    WorldSetupEditor.Generate(seed);
                }
            }
            if (seed < 0) EditorGUILayout.HelpBox("Seed должен быть неотрицательным.", MessageType.Warning);
        }
    }
}
