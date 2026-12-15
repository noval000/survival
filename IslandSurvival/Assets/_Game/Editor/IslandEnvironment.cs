using UnityEngine;
using UnityEditor;
using IslandSurvival.Player;

namespace IslandSurvival.Editor
{
    internal static class IslandEnvironment
    {
        private const int AlphaMapResolution = 512;
        private const int AlphaMapTileSize = 64;
        private const int AlphaMapLayers = 6;

        public static void Generate(Terrain terrain, float sea, int seed, string root)
        {
            CheckEnvironmentLodAssets();
            var data = terrain.terrainData;
            var grass = data.terrainLayers[0];
            var sand = Layer("Sand", new Color(.68f,.58f,.39f), root);
            var rock = Layer("Rock", new Color(.39f,.40f,.38f), root);
            var dryGrass = Layer("DryGrass", new Color(.48f,.43f,.27f), root);
            var marsh = Layer("Marsh", new Color(.25f,.31f,.22f), root);
            var snow = Layer("Snow", new Color(.86f,.90f,.91f), root);
            data.terrainLayers = new[] { grass, sand, rock, dryGrass, marsh, snow };
            data.alphamapResolution = AlphaMapResolution;
            for (int tileZ = 0; tileZ < AlphaMapResolution; tileZ += AlphaMapTileSize)
            for (int tileX = 0; tileX < AlphaMapResolution; tileX += AlphaMapTileSize)
            {
                int tileWidth = Mathf.Min(AlphaMapTileSize, AlphaMapResolution - tileX);
                int tileHeight = Mathf.Min(AlphaMapTileSize, AlphaMapResolution - tileZ);
                var weights = new float[tileHeight, tileWidth, AlphaMapLayers];
                for (int z = 0; z < tileHeight; z++)
                for (int x = 0; x < tileWidth; x++)
                {
                    int mapX = tileX + x;
                    int mapZ = tileZ + z;
                    float u=mapX/(float)(AlphaMapResolution-1), v=mapZ/(float)(AlphaMapResolution-1);
                    float h=data.GetInterpolatedHeight(u,v);
                    float slope=data.GetSteepness(u,v);
                    var biome = IslandBiomeDistribution.Calculate(h, slope, sea,
                        IslandBiomeDistribution.Moisture(u, v));
                    float snowWeight = biome.mountain * IslandBiomeDistribution.SnowCover(h, slope, sea);
                    weights[z,x,0] = biome.forest;
                    weights[z,x,1] = biome.beach;
                    weights[z,x,2] = biome.mountain - snowWeight;
                    weights[z,x,3] = biome.dry;
                    weights[z,x,4] = biome.marsh;
                    weights[z,x,5] = snowWeight;
                }
                data.SetAlphamaps(tileX, tileZ, weights);
            }
            var rng=new System.Random(seed+17);
            var parent=new GameObject("Environment").transform;
            var visibility = parent.gameObject.AddComponent<IslandObjectVisibility>();
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            var pine = CreatePinePrefab(root);
            var bark=Material("Bark",new Color(.25f,.15f,.08f),shader,root);
            var leaves=Material("Leaves",new Color(.12f,.29f,.12f),shader,root);
            var stoneMat=Material("Stone",new Color(.42f,.43f,.41f),shader,root);
            var ironMat=Material("IronOre",new Color(.43f,.24f,.15f),shader,root);
            var importedRock = CreateRockPrefab(root);
            var rockMeshes=new Mesh[6];
            for(int i=0;i<rockMeshes.Length;i++) rockMeshes[i]=RockModels.Create(seed+i,root);
            for(int i=0;i<2400;i++)
            {
                float u=(float)rng.NextDouble(),v=(float)rng.NextDouble();
                float h=data.GetInterpolatedHeight(u,v);
                if(h<sea+12 || data.GetSteepness(u,v)>24) continue;
                var p=new Vector3(u*data.size.x,h,v*data.size.z)+terrain.transform.position;
                if(Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f))<.025f) continue;
                bool tree=i<1400;
                float slope = data.GetSteepness(u, v);
                var biome = IslandBiomeDistribution.Calculate(h, slope, sea, IslandBiomeDistribution.Moisture(u, v));
                ResourceKind targetKind = tree ? ResourceKind.Wood : ResourceKind.Stone;
                if (rng.NextDouble() > IslandBiomeDistribution.ResourceSuitability(targetKind, biome)) continue;
                if(tree && Mathf.PerlinNoise(u*12+seed%100,v*12)<.48f) continue;
                if(tree)
                {
                    float s=.8f+(float)rng.NextDouble()*.7f;
                    if (pine != null)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(pine);
                        instance.transform.SetParent(parent, false);
                        instance.transform.position = p;
                        instance.transform.rotation = Quaternion.Euler(0, rng.Next(360), 0);
                        instance.transform.localScale = Vector3.one * s;
                        instance.AddComponent<ResourceNode>().Configure(ResourceKind.Wood, 100);
                        visibility.Register(instance);
                        continue;
                    }
                    var trunk=Primitive(PrimitiveType.Cylinder,"Tree trunk",p+Vector3.up*2*s,new Vector3(.45f,2,.45f)*s,bark,parent);
                    var crown = Primitive(PrimitiveType.Sphere,"Tree crown",p+Vector3.up*4.5f*s,new Vector3(3,4,3)*s,leaves,trunk.transform.parent,false);
                    crown.transform.SetParent(trunk.transform, true);
                    trunk.AddComponent<ResourceNode>().Configure(ResourceKind.Wood, 100);
                    visibility.Register(trunk);
                }
                else
                {
                    float s=.5f+(float)rng.NextDouble()*1.8f;
                    bool iron = biome.mountain > .45f && h > sea+25 && Mathf.PerlinNoise(u*19+seed%71,v*19)>.60f;
                    if (importedRock && !iron)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(importedRock);
                        instance.transform.SetParent(parent,false);
                        instance.transform.position=p;
                        instance.transform.rotation=Quaternion.Euler(0,rng.Next(360),0);
                        instance.transform.localScale=Vector3.one*s;
                        instance.AddComponent<ResourceNode>().Configure(ResourceKind.Stone,60);
                        visibility.Register(instance);
                        continue;
                    }
                    var obj=new GameObject(iron ? "Iron deposit" : "Stone deposit");
                    obj.transform.SetParent(parent,false);
                    obj.transform.position=p+Vector3.up*s*.25f;
                    obj.transform.localScale=new Vector3(s,s*.8f,s*1.2f);
                    var mesh=rockMeshes[rng.Next(rockMeshes.Length)];
                    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                    obj.AddComponent<MeshRenderer>().sharedMaterial=iron ? ironMat : stoneMat;
                    obj.AddComponent<MeshCollider>().sharedMesh=mesh;
                    obj.isStatic=true;
                    obj.transform.rotation=Quaternion.Euler(0,rng.Next(360),0);
                    obj.AddComponent<ResourceNode>().Configure(iron ? ResourceKind.IronOre : ResourceKind.Stone, iron ? 100 : 60);
                    visibility.Register(obj);
                }
            }
            EditorUtility.SetDirty(data);
        }

        internal static void CheckBiomeWeights()
        {
            CheckBiome(new IslandBiomeDistribution.Weights { beach = 1f }, 20f, 0f, .5f, "берег");
            CheckBiome(new IslandBiomeDistribution.Weights { mountain = 1f }, 150f, 45f, .5f, "горы");
            CheckBiome(new IslandBiomeDistribution.Weights { marsh = 1f }, 33f, 1f, .05f, "болото");
            CheckBiome(new IslandBiomeDistribution.Weights { dry = 1f }, 45f, 1f, .98f, "сухая равнина");
            var transition = IslandBiomeDistribution.Calculate(48f, 3f, 22f, .5f);
            if (Mathf.Abs(transition.forest + transition.beach + transition.mountain + transition.dry + transition.marsh - 1f) > .0001f ||
                transition.forest <= 0f || transition.beach < 0f || transition.mountain < 0f || transition.dry < 0f || transition.marsh < 0f)
                throw new System.InvalidOperationException("Переход биомов не нормализован");
            if (IslandBiomeDistribution.ResourceSuitability(ResourceKind.Wood, new IslandBiomeDistribution.Weights { beach = 1f }) != 0f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.IronOre, new IslandBiomeDistribution.Weights { forest = 1f }) != 0f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.Berries, new IslandBiomeDistribution.Weights { forest = 1f }) <= 0f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.DrinkingWater, new IslandBiomeDistribution.Weights { marsh = 1f }) != 1f)
                throw new System.InvalidOperationException("Ресурсы размещаются вне подходящих биомов");
            if (IslandBiomeDistribution.ResourceSuitability(ResourceKind.Stone, new IslandBiomeDistribution.Weights { mountain = 1f }) != 1f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.Berries, new IslandBiomeDistribution.Weights { marsh = 1f }) != 0f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.Wood, new IslandBiomeDistribution.Weights { dry = 1f }) <= 0f ||
                IslandBiomeDistribution.ResourceSuitability(ResourceKind.DrinkingWater, new IslandBiomeDistribution.Weights { forest = 1f }) <= 0f)
                throw new System.InvalidOperationException("Распределение ресурсов по биомам не соответствует правилам");
            CheckSnowCover();
        }

        private static void CheckSnowCover()
        {
            const float sea = 22f;
            float low = IslandBiomeDistribution.SnowCover(sea + 80f, 5f, sea);
            float transition = IslandBiomeDistribution.SnowCover(sea + 125f, 5f, sea);
            float high = IslandBiomeDistribution.SnowCover(sea + 160f, 5f, sea);
            float steep = IslandBiomeDistribution.SnowCover(sea + 160f, 65f, sea);
            float invalid = IslandBiomeDistribution.SnowCover(float.NaN, 5f, sea);
            if (low != 0f || Mathf.Abs(transition - .5f) > .001f || high < .99f ||
                steep <= 0f || steep >= high || invalid != 0f)
                throw new System.InvalidOperationException("Некорректный диапазон снежного покрытия вершин");

            var mountain = IslandBiomeDistribution.Calculate(sea + 160f, 5f, sea, .5f);
            float snowWeight = mountain.mountain * high;
            float rockWeight = mountain.mountain - snowWeight;
            float total = mountain.forest + mountain.beach + rockWeight + mountain.dry + mountain.marsh + snowWeight;
            if (snowWeight <= 0f || rockWeight < 0f || Mathf.Abs(total - 1f) > .0001f)
                throw new System.InvalidOperationException("Снег должен заменять только горный вес, сохраняя сумму слоёв");
        }

        private static void CheckBiome(IslandBiomeDistribution.Weights expected, float height, float slope, float moisture, string label)
        {
            var actual = IslandBiomeDistribution.Calculate(height, slope, 22f, moisture);
            if (!ValidWeight(actual.forest, expected.forest) || !ValidWeight(actual.beach, expected.beach) ||
                !ValidWeight(actual.mountain, expected.mountain) || !ValidWeight(actual.dry, expected.dry) ||
                !ValidWeight(actual.marsh, expected.marsh))
                throw new System.InvalidOperationException("Некорректный вес биома: " + label);
        }

        private static bool ValidWeight(float actual, float expected) => !float.IsNaN(actual) && !float.IsInfinity(actual) &&
            actual >= 0f && Mathf.Abs(actual - expected) <= .001f;

        internal static int AlphaMapTileCountForCheck(int resolution, int tileSize)
        {
            if (resolution <= 0 || tileSize <= 0) return 0;
            int tilesPerSide = (resolution + tileSize - 1) / tileSize;
            return tilesPerSide * tilesPerSide;
        }

        internal static long AlphaMapTemporaryBytesForCheck(int tileSize, int layers)
        {
            if (tileSize <= 0 || layers <= 0) return 0;
            return (long)tileSize * tileSize * layers * sizeof(float);
        }

        internal static void CheckAlphaMapMemoryBudget()
        {
            long fullArrayBytes = (long)AlphaMapResolution * AlphaMapResolution * AlphaMapLayers * sizeof(float);
            long tiledArrayBytes = AlphaMapTemporaryBytesForCheck(AlphaMapTileSize, AlphaMapLayers);
            if (AlphaMapTileCountForCheck(AlphaMapResolution, AlphaMapTileSize) != 64 ||
                tiledArrayBytes != 98304 || tiledArrayBytes * 64 != fullArrayBytes ||
                AlphaMapTileCountForCheck(513, 64) != 81 || AlphaMapTileCountForCheck(0, 64) != 0)
                throw new System.InvalidOperationException("Некорректен бюджет памяти alphamap окружения");
        }

        internal static void CheckEnvironmentLodAssets()
        {
            CheckLodAssets("Assets/_Game/Models/Vegetation/Pine/", "pine_mobile", "сосны");
            CheckLodAssets("Assets/_Game/Models/Resources/", "stone_rock", "камня");
        }

        private static void CheckLodAssets(string folder, string prefix, string label)
        {
            for (int i = 0; i < 3; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}{prefix}_lod{i}.glb");
                if (!asset || asset.GetComponentInChildren<Renderer>(true) == null)
                    throw new System.InvalidOperationException($"Не найдена модель LOD{i} {label}: {prefix}");
            }
        }

        internal static void CheckLodGroup(LODGroup group, string label)
        {
            if (!group) throw new System.InvalidOperationException($"Не создана LOD-группа: {label}");
            var lods = group.GetLODs();
            float[] expected = label == "сосна"
                ? new[] { .12f, .035f, .008f }
                : new[] { .15f, .045f, .006f };
            if (lods.Length != expected.Length)
                throw new System.InvalidOperationException($"Неверное число уровней LOD: {label}");
            for (int i = 0; i < lods.Length; i++)
                if (Mathf.Abs(lods[i].screenRelativeTransitionHeight - expected[i]) > .0001f ||
                    lods[i].renderers == null || lods[i].renderers.Length == 0)
                    throw new System.InvalidOperationException($"Некорректен уровень LOD{i}: {label}");
        }

        internal static void CheckEnvironmentLodSetup()
        {
            CheckEnvironmentLodAssets();
            const string checkFolder = "Assets/_Game/Generated/Check";
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Generated"))
                AssetDatabase.CreateFolder("Assets/_Game", "Generated");
            if (!AssetDatabase.IsValidFolder(checkFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Generated", "Check");
            GameObject rock = null;
            GameObject pine = null;
            try
            {
                rock = CreateRockPrefab(checkFolder);
                pine = CreatePinePrefab(checkFolder);
                if (!rock || !pine)
                    throw new System.InvalidOperationException("Не удалось собрать LOD-группы окружения");
                CheckLodGroup(rock.GetComponent<LODGroup>(), "камень");
                CheckLodGroup(pine.GetComponent<LODGroup>(), "сосна");
            }
            finally
            {
                if (rock) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(rock));
                if (pine) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(pine));
            }
        }

        private static GameObject CreateRockPrefab(string root)
        {
            var rock = new GameObject("Stone deposit");
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(rock.transform,false);
                var lods = new LOD[3];
                float[] thresholds = { .15f, .045f, .006f };
                for (int i=0;i<3;i++)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"Assets/_Game/Models/Resources/stone_rock_lod{i}.glb");
                    if (!asset) return null;
                    var model = Object.Instantiate(asset,visual,false);
                    model.name = $"LOD{i}";
                    foreach (var collider in model.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(collider);
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) return null;
                    lods[i] = new LOD(thresholds[i],renderers);
                }
                var bounds = lods[0].renderers[0].bounds;
                foreach (var renderer in lods[0].renderers) bounds.Encapsulate(renderer.bounds);
                float extent = Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
                if (extent < .001f) return null;
                float scale = 1.5f / extent;
                visual.localScale = Vector3.one * scale;
                visual.localPosition = -new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
                var group = rock.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                CheckLodGroup(group, "камень");
                var colliderBox = rock.AddComponent<BoxCollider>();
                colliderBox.size = bounds.size*scale;
                colliderBox.center = Vector3.up*bounds.size.y*scale*.5f;
                return PrefabUtility.SaveAsPrefabAsset(rock,
                    AssetDatabase.GenerateUniqueAssetPath(root+"/StoneDeposit.prefab"));
            }
            finally { Object.DestroyImmediate(rock); }
        }

        private static GameObject CreatePinePrefab(string root)
        {
            const string folder = "Assets/_Game/Models/Vegetation/Pine/";
            var models = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                models[i] = AssetDatabase.LoadAssetAtPath<GameObject>(folder + $"pine_mobile_lod{i}.glb");
                if (!models[i])
                {
                    Debug.LogWarning("Pine LOD assets missing; using prototype trees.");
                    return null;
                }
            }
            var tree = new GameObject("Pine_01");
            try
            {
                var lods = new LOD[3];
                float[] thresholds = { .12f, .035f, .008f };
                for (int i = 0; i < 3; i++)
                {
                    var model = Object.Instantiate(models[i], tree.transform, false);
                    model.name = $"LOD{i}";
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) return null;
                    foreach (var collider in model.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(collider);
                    lods[i] = new LOD(thresholds[i], renderers);
                }
                var bounds = lods[0].renderers[0].bounds;
                foreach (var renderer in lods[0].renderers) bounds.Encapsulate(renderer.bounds);
                if (bounds.size.y < .001f) return null;
                var visual = new GameObject("Visual").transform;
                visual.SetParent(tree.transform, false);
                for (int i = 0; i < 3; i++)
                    tree.transform.Find($"LOD{i}").SetParent(visual, false);
                float scale = 7f / bounds.size.y;
                visual.localScale = Vector3.one * scale;
                visual.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
                var group = tree.AddComponent<LODGroup>();
                group.SetLODs(lods);
                CheckLodGroup(group, "сосна");
                group.RecalculateBounds();
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.radius = .23f;
                trunk.height = 3f;
                trunk.center = Vector3.up * 1.5f;
                return PrefabUtility.SaveAsPrefabAsset(tree,
                    AssetDatabase.GenerateUniqueAssetPath(root + "/Pine_01.prefab"));
            }
            finally { Object.DestroyImmediate(tree); }
        }

        private static GameObject Primitive(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material mat,Transform parent,bool collider=true)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.name=name;
            obj.transform.SetParent(parent);
            obj.transform.position=position;
            obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            obj.isStatic=true;
            if(!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static Material Material(string name,Color color,Shader shader,string root)
        {
            var mat=new Material(shader){color=color,enableInstancing=true};
            AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".mat"));
            return mat;
        }

        private static TerrainLayer Layer(string name,Color color,string root)
        {
            var tex=new Texture2D(32,32);
            for(int y=0;y<32;y++)
            for(int x=0;x<32;x++)
                tex.SetPixel(x,y,color*(.85f+.25f*Mathf.PerlinNoise(x*.7f,y*.7f)));
            tex.Apply();
            AssetDatabase.CreateAsset(tex,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".asset"));
            var layer=new TerrainLayer{diffuseTexture=tex,tileSize=new Vector2(5,5)};
            AssetDatabase.CreateAsset(layer,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".terrainlayer"));
            return layer;
        }
    }
}
