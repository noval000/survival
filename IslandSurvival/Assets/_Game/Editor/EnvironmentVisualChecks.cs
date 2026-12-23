using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using IslandSurvival.Player;

namespace IslandSurvival.Editor
{
    internal static class EnvironmentVisualChecks
    {
        private const string TextureRoot = "Assets/_Game/Textures/Environment/";

        private static readonly string[] SurfaceNames = { "Forest", "Sand", "Rock", "DryGrass", "Marsh", "Snow" };
        private static readonly float[] TileSizes = { 4f, 3f, 5f, 4f, 4f, 5f };
        private static readonly float[] NormalScales = { .65f, .45f, .85f, .65f, .55f, .30f };
        private static readonly float[] Smoothness = { .12f, .18f, .25f, .12f, .30f, .22f };

        [MenuItem("Island Survival/Обновить материалы рельефа открытой сцены")]
        private static void ApplyTerrainMaterials()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var terrain = Terrain.activeTerrain;
            if (!terrain || !terrain.terrainData)
            {
                Debug.LogWarning("В открытой сцене нет активного рельефа.");
                return;
            }
            CheckTextures();
            int updated = 0;
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Материалы рельефа острова");
            foreach (var layer in terrain.terrainData.terrainLayers)
            {
                if (!layer) continue;
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(layer));
                int index = SurfaceIndex(name);
                if (index < 0) continue;
                Undo.RecordObject(layer, "Материалы рельефа острова");
                ApplySurface(layer, index);
                EditorUtility.SetDirty(layer);
                updated++;
            }
            Undo.CollapseUndoOperations(undo);
            if (updated > 0)
            {
                terrain.Flush();
                SceneView.RepaintAll();
            }
            Debug.Log(updated > 0
                ? $"Обновлено слоёв рельефа: {updated}. Сохраните изменения проекта. Рельеф и распределение слоёв сохранены."
                : "Подходящие слои GrassLayer, Sand, Rock, DryGrass, Marsh и Snow не найдены.");
        }

        private static int SurfaceIndex(string name)
        {
            if (name == "GrassLayer" || name == "Grass") return 0;
            return Array.IndexOf(SurfaceNames, name);
        }

        private static void ApplySurface(TerrainLayer layer, int index)
        {
            layer.diffuseTexture = TextureFor(index, "Color");
            layer.normalMapTexture = TextureFor(index, "Normal");
            layer.tileSize = Vector2.one * TileSizes[index];
            layer.normalScale = NormalScales[index];
            layer.smoothness = Smoothness[index];
            layer.metallic = 0;
        }

        private static Texture2D TextureFor(int index, string suffix) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(TextureRoot + SurfaceNames[index] + suffix + ".png");

        private static void CheckTextures()
        {
            for (int i = 0; i < SurfaceNames.Length; i++)
            foreach (string suffix in new[] { "Color", "Normal" })
            {
                var texture = TextureFor(i, suffix);
                if (!texture || texture.width != 256 || texture.height != 256 ||
                    !(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer) ||
                    importer.isReadable || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Repeat ||
                    importer.sRGBTexture != (suffix == "Color") ||
                    importer.textureType != (suffix == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default))
                    throw new InvalidOperationException($"Некорректная текстура рельефа: {SurfaceNames[i]}{suffix}");
            }
        }

        // R22 contract: the six tiled terrain surfaces and the environment
        // shaders (sky, ocean, grass) are present and valid. Shared by the
        // existing environment check and the R22 read-only audit command.
        internal static void CheckTerrainSurfaceAssets()
        {
            CheckTextures();
            foreach (string name in new[] { "IslandSky", "Ocean", "Grass" })
            {
                var shader = Shader.Find("IslandSurvival/" + name);
                if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException($"Ошибка шейдера окружения: {name}");
            }
        }

        [MenuItem("Island Survival/Проверить графику окружения")]
        private static void CheckEnvironment()
        {
            CheckTerrainSurfaceAssets();
            IslandGrass.CheckGrassStreaming();
            var terrain = new TerrainData { heightmapResolution = 33, alphamapResolution = 32 };
            var layer = new TerrainLayer();
            var secondLayer = new TerrainLayer();
            try
            {
                ApplySurface(layer,0);
                ApplySurface(secondLayer,1);
                terrain.terrainLayers = new[] { layer, secondLayer };
                var weights = new float[32,32,2];
                for (int z=0;z<32;z++)
                for (int x=0;x<32;x++)
                {
                    weights[z,x,0]=x/31f;
                    weights[z,x,1]=1f-weights[z,x,0];
                }
                terrain.SetAlphamaps(0,0,weights);
                var original = terrain.GetAlphamaps(0,0,32,32);
                for (int i=0;i<SurfaceNames.Length;i++)
                {
                    ApplySurface(layer,i);
                    if (terrain.terrainLayers[0] != layer || terrain.terrainLayers[1] != secondLayer ||
                        !layer.normalMapTexture || !layer.diffuseTexture)
                        throw new InvalidOperationException("Обновление материала изменило ссылки слоёв.");
                    var current = terrain.GetAlphamaps(0,0,32,32);
                    for (int z=0;z<32;z++)
                    for (int x=0;x<32;x++)
                    for (int channel=0;channel<2;channel++)
                        if (current[z,x,channel]!=original[z,x,channel])
                            throw new InvalidOperationException("Обновление материала изменило распределение рельефа.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(terrain);
                UnityEngine.Object.DestroyImmediate(layer);
                UnityEngine.Object.DestroyImmediate(secondLayer);
            }
            Debug.Log("Шейдеры, текстуры, геометрия травы и обновление слоёв окружения проверены.");
        }
    }
}
