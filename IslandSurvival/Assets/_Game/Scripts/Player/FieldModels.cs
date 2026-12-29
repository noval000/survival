using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace IslandSurvival.Player
{
    // One small pack, shared meshes. No per-drop mesh construction, material instances or runtime downloads.
    internal static class FieldModels
    {
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Vector3> Pivots = new Dictionary<string, Vector3>();
        private static readonly Dictionary<string, GameObject> Templates = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        private static Material material;
        private static Transform library;

        private static void Load()
        {
            if (library) return;
            Templates.Clear(); Meshes.Clear(); Icons.Clear(); Pivots.Clear();
            var root = new GameObject("Island 39 • модельный фонд");
            root.SetActive(false);
            if (Application.isPlaying) Object.DontDestroyOnLoad(root);
            else root.hideFlags = HideFlags.HideAndDontSave;
            library = root.transform;
            var packed = Resources.Load<TextAsset>("FieldModels");
            var shader = Resources.Load<Shader>("FieldSurface");
            if (!packed || !shader) { Debug.LogError("Не загружены FieldModels или FieldSurface"); return; }
            material = new Material(shader) { enableInstancing = true };
            using var stream = new MemoryStream(packed.bytes, false);
            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var b = new BinaryReader(gzip);
            if (b.ReadInt32() != 3901) throw new InvalidDataException("FieldModels");
            int count = b.ReadUInt16();
            for (int i = 0; i < count; ++i)
            {
                string key = b.ReadString();
                Pivots[key] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                int n = b.ReadUInt16(), faces = b.ReadUInt16();
                var vertices = new Vector3[n];
                var colors = new Color32[n];
                var indices = new int[faces * 3];
                for (int j = 0; j < n; ++j)
                    vertices[j] = .001f * new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16());
                for (int j = 0; j < n; ++j)
                    colors[j] = new Color32(b.ReadByte(), b.ReadByte(), b.ReadByte(), 255);
                for (int j = 0; j < indices.Length; ++j) indices[j] = b.ReadUInt16();
                var mesh = new Mesh { name = key, vertices = vertices, colors32 = colors, triangles = indices };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Meshes.Add(key, mesh);
                if (b.ReadBoolean())
                {
                    var icon = new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp };
                    icon.SetPixelData(b.ReadBytes(128 * 128 * 4), 0);
                    icon.Apply(true, true);
                    Icons.Add(key, icon);
                }
            }
        }

        internal static Texture2D Icon(string id)
        {
            Load();
            return Icons.TryGetValue(id, out var icon) ? icon : null;
        }

        private static GameObject MeshPart(string id, Transform parent)
        {
            var part = new GameObject(id);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = Pivots[id];
            part.AddComponent<MeshFilter>().sharedMesh = Meshes[id];
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        internal static GameObject Template(string id)
        {
            Load();
            if (Templates.TryGetValue(id, out var cached) && cached) return cached;
            if (!Meshes.ContainsKey(id)) return null;
            var root = MeshPart(id, library);
            if (id == "raider" || id == "traveller" || id == "survivor")
                foreach (string side in new[] { "L", "R" })
                {
                    MeshPart(id + "_arm" + side, root.transform);
                    var leg = MeshPart(id + "_leg" + side, root.transform);
                    MeshPart(id + "_shin" + side, leg.transform);
                }
            Templates[id] = root;
            return root;
        }

        internal static GameObject Wear(string id, Transform joint, Vector3 offset)
        {
            var asset=Resources.Load<GameObject>("Island39/Overrides/"+id);
            if (!asset) asset=Template(id);
            if (!asset) return null;
            var instance=Object.Instantiate(asset,joint,false);
            instance.transform.localPosition=offset;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
            return instance;
        }

        // Optional artist replacements use metres, lower centre pivot and +Z forward.
        internal static GameObject Spawn(string id, Transform parent, Vector3 point)
        {
            var asset = Resources.Load<GameObject>("Island39/Overrides/" + id);
            if (!asset) asset = Template(id);
            if (!asset) return null;
            var go = Object.Instantiate(asset, point, Quaternion.identity, parent);
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            return go;
        }
    }
}
