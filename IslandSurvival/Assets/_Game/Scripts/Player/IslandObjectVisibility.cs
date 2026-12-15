using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    // Keeps gameplay roots and colliders loaded; only distant renderers are disabled.
    public sealed class IslandObjectVisibility : MonoBehaviour
    {
        private sealed class VisualGroup
        {
            public GameObject root;
            public Renderer[] renderers;
            public LODGroup lod;
            public Bounds bounds;
        }
        private const float RefreshInterval = .25f;
        private const int ObjectsPerFrame = 128;
        private static int RangeForQuality(int quality) => quality == 0 ? 70 : quality == 2 ? 150 : 110;

        private readonly List<VisualGroup> groups = new List<VisualGroup>();
        private readonly List<bool> visibility = new List<bool>();
        private Transform target;
        private int cursor;
        private int appliedQuality = -1;
        private float nextRefresh;

        public void Register(GameObject root)
        {
            if (!root) return;
            for (int i = 0; i < groups.Count; i++)
                if (groups[i].root == root) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var lod = root.GetComponent<LODGroup>();
                groups.Add(new VisualGroup { root = root, renderers = renderers, lod = lod, bounds = lod ? lod.bounds : renderers[0].bounds });
                visibility.Add(true);
            }
        }

        private void LateUpdate()
        {
            if (groups.Count == 0 || Time.unscaledTime < nextRefresh) return;
            if (!target)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (!player) return;
                target = player.transform;
            }
            nextRefresh = Time.unscaledTime + RefreshInterval;
            int quality = PlayerPrefs.GetInt("game.graphics", 1);
            if (quality != appliedQuality)
            {
                appliedQuality = quality;
                cursor = 0;
            }
            float range = RangeForQuality(quality);
            Vector3 position = target.position;
            int count = Mathf.Min(ObjectsPerFrame, groups.Count);
            for (int i = 0; i < count; i++)
            {
                if (cursor >= groups.Count) cursor = 0;
                int index = cursor++;
                var group = groups[index];
                if (!group.root || !group.root.activeInHierarchy)
                {
                    RemoveAt(index);
                    cursor = index;
                    i--;
                    count = Mathf.Min(ObjectsPerFrame, groups.Count);
                    if (groups.Count == 0) return;
                    continue;
                }
                bool visible = (group.bounds.center - position).sqrMagnitude <= range * range;
                if (visibility[index] != visible)
                {
                    if (group.lod) group.lod.enabled = visible;
                    else SetGroup(group.renderers, visible);
                    visibility[index] = visible;
                }
            }
        }

        private void RemoveAt(int index)
        {
            int last = groups.Count - 1;
            groups[index] = groups[last];
            groups.RemoveAt(last);
            visibility[index] = visibility[last];
            visibility.RemoveAt(last);
            if (cursor > index) cursor--;
            if (cursor >= groups.Count) cursor = 0;
        }

        private static void SetGroup(Renderer[] renderers, bool visible)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] && renderers[i].enabled != visible) renderers[i].enabled = visible;
        }

        internal static int ObjectsUpdatedForCheck(int count) => Mathf.Min(ObjectsPerFrame, Mathf.Max(0, count));
        internal static int RangeForQualityCheck(int quality) => RangeForQuality(quality);
        internal int RegisteredCountForCheck => groups.Count;
        internal static int RestartCursorForQuality(int currentQuality, int applied, int cursor) =>
            currentQuality == applied ? cursor : 0;
        internal static int RemoveAtForCheck(List<int> values, int index)
        {
            if (values == null || index < 0 || index >= values.Count) return -1;
            int last = values.Count - 1;
            values[index] = values[last];
            values.RemoveAt(last);
            return values.Count;
        }

#if UNITY_EDITOR
        public static void CheckVisibilityBudget()
        {
            if (ObjectsUpdatedForCheck(0) != 0 || ObjectsUpdatedForCheck(1) != 1 ||
                ObjectsUpdatedForCheck(128) != 128 || ObjectsUpdatedForCheck(129) != 128 ||
                RangeForQuality(0) != 70 || RangeForQuality(1) != 110 || RangeForQuality(2) != 150)
                throw new System.InvalidOperationException("Некорректны лимиты потоковой видимости окружения");
            if (RestartCursorForQuality(1, 1, 128) != 128 ||
                RestartCursorForQuality(2, 1, 128) != 0)
                throw new System.InvalidOperationException("Смена качества должна перезапускать обход с начала");
            var sample = new List<int> { 10, 20, 30 };
            if (RemoveAtForCheck(sample, 1) != 2 || sample.Count != 2 ||
                sample[0] != 10 || sample[1] != 30 || RemoveAtForCheck(sample, 2) != -1)
                throw new System.InvalidOperationException("Некорректна очистка реестра видимости окружения");

            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var registry = new GameObject("Проверка уникальности видимости").AddComponent<IslandObjectVisibility>();
            try
            {
                registry.Register(root);
                registry.Register(root);
                if (registry.RegisteredCountForCheck != 1)
                    throw new System.InvalidOperationException("Повторная регистрация объекта создала повтор реестра");
                if (root.GetComponent<Collider>() == null || !root.GetComponent<Renderer>().enabled)
                    throw new System.InvalidOperationException("Регистрация видимости изменила игровые компоненты");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(registry.gameObject);
            }
        }
#endif
    }
}
