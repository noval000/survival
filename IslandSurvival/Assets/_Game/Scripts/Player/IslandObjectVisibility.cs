using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    // Keeps gameplay roots and colliders loaded; only distant renderers are disabled.
    public sealed class IslandObjectVisibility : MonoBehaviour
    {
        private sealed class VisualGroup
        {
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
        private float nextRefresh;

        public void Register(GameObject root)
        {
            if (!root) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var lod = root.GetComponent<LODGroup>();
                groups.Add(new VisualGroup { renderers = renderers, lod = lod, bounds = lod ? lod.bounds : renderers[0].bounds });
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
            float range = RangeForQuality(quality);
            Vector3 position = target.position;
            int count = Mathf.Min(ObjectsPerFrame, groups.Count);
            for (int i = 0; i < count; i++)
            {
                if (cursor >= groups.Count) cursor = 0;
                int index = cursor++;
                var group = groups[index];
                bool visible = (group.bounds.center - position).sqrMagnitude <= range * range;
                if (visibility[index] != visible)
                {
                    if (group.lod) group.lod.enabled = visible;
                    else SetGroup(group.renderers, visible);
                    visibility[index] = visible;
                }
            }
        }

        private static void SetGroup(Renderer[] renderers, bool visible)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] && renderers[i].enabled != visible) renderers[i].enabled = visible;
        }

        internal static int ObjectsUpdatedForCheck(int count) => Mathf.Min(ObjectsPerFrame, Mathf.Max(0, count));
        internal static int RangeForQualityCheck(int quality) => RangeForQuality(quality);

#if UNITY_EDITOR
        public static void CheckVisibilityBudget()
        {
            if (ObjectsUpdatedForCheck(0) != 0 || ObjectsUpdatedForCheck(1) != 1 ||
                ObjectsUpdatedForCheck(128) != 128 || ObjectsUpdatedForCheck(129) != 128 ||
                RangeForQuality(0) != 70 || RangeForQuality(1) != 110 || RangeForQuality(2) != 150)
                throw new System.InvalidOperationException("Некорректны лимиты потоковой видимости окружения");
        }
#endif
    }
}
