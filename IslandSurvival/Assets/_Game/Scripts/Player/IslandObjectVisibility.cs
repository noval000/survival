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
            public bool[] authoredRendererState;
            public bool authoredLodState;
        }
        private const float RefreshInterval = .25f;
        private const int ObjectsPerFrame = 128;
        // A corrupt or unexpectedly dense scene must not grow the registry forever.
        // Resource gameplay roots remain active; roots beyond this visual budget keep
        // their authored renderer state and are simply not distance-managed.
        private const int MaxRegisteredGroups = 8192;
        private static int RangeForQuality(int quality) => quality == 0 ? 70 : quality == 2 ? 150 : 110;
        private int Quality => NormalizeQuality(PlayerPrefs.GetInt("game.graphics", 1));
        private static int NormalizeQuality(int quality) => Mathf.Clamp(quality, 0, 2);

        private readonly List<VisualGroup> groups = new List<VisualGroup>();
        private readonly List<bool> visibility = new List<bool>();
        private Transform target;
        private int cursor;
        private int appliedQuality = -1;
        private float nextRefresh;
        private int rejectedRegistrations;
        private int cleanupCursor;
        private const int CleanupObjectsPerFrame = 128;

        public void Register(GameObject root)
        {
            if (!root) return;
            for (int i = 0; i < groups.Count; i++)
                if (groups[i].root == root) return;
            if (groups.Count >= MaxRegisteredGroups)
            {
                rejectedRegistrations++;
                return;
            }
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var lod = root.GetComponent<LODGroup>();
                var authoredRendererState = new bool[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                    authoredRendererState[i] = renderers[i] && renderers[i].enabled;
                groups.Add(new VisualGroup
                {
                    root = root,
                    renderers = renderers,
                    lod = lod,
                    bounds = lod ? lod.bounds : renderers[0].bounds,
                    authoredRendererState = authoredRendererState,
                    authoredLodState = !lod || lod.enabled
                });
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
            CleanupInactiveGroups();
            int quality = Quality;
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
                bool visible = IsBoundsWithinRange(group.bounds, position, range);
                if (visibility[index] != visible)
                {
                    if (group.lod) group.lod.enabled = visible;
                    else SetGroup(group.renderers, group.authoredRendererState, visible);
                    visibility[index] = visible;
                }
            }
        }

        // Generated resources remain in the scene when depleted, but roots that
        // are explicitly disabled should not retain renderer arrays indefinitely.
        private void CleanupInactiveGroups()
        {
            int inspected = Mathf.Min(CleanupObjectsPerFrame, groups.Count);
            for (int i = 0; i < inspected && groups.Count > 0; i++)
            {
                if (cleanupCursor >= groups.Count) cleanupCursor = 0;
                int index = cleanupCursor++;
                var group = groups[index];
                if (!group.root || !group.root.activeInHierarchy)
                {
                    RemoveAt(index);
                    cleanupCursor = index;
                    i--;
                    inspected = Mathf.Min(CleanupObjectsPerFrame, groups.Count);
                }
            }
        }

        private void RemoveAt(int index)
        {
            int previousCount = groups.Count;
            int last = groups.Count - 1;
            // Renderer.enabled and LODGroup.enabled persist while their GameObject
            // is inactive. Restore before dropping our snapshot so reactivation
            // cannot preserve a distance-hidden state.
            RestoreAuthoredState(groups[index]);
            groups[index] = groups[last];
            groups.RemoveAt(last);
            visibility[index] = visibility[last];
            visibility.RemoveAt(last);
            if (cursor > index) cursor--;
            if (cursor >= groups.Count) cursor = 0;
            if (cleanupCursor > index) cleanupCursor--;
            if (cleanupCursor >= previousCount - 1) cleanupCursor = 0;
        }

        private static void SetGroup(Renderer[] renderers, bool[] authoredState, bool visible)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i]) continue;
                bool enabled = visible && authoredState[i];
                if (renderers[i].enabled != enabled) renderers[i].enabled = enabled;
            }
        }

        private static void RestoreAuthoredState(VisualGroup group)
        {
            if (group == null) return;
            if (group.lod)
                group.lod.enabled = group.authoredLodState;
            else
                SetGroup(group.renderers, group.authoredRendererState, true);
        }

        private static bool IsBoundsWithinRange(Bounds bounds, Vector3 position, float range)
        {
            if (float.IsNaN(range) || float.IsInfinity(range) || range < 0f ||
                !Finite(position.x) || !Finite(position.y) || !Finite(position.z)) return false;
            Vector3 closest = bounds.ClosestPoint(position);
            return (closest - position).sqrMagnitude <= range * range;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static int ObjectsUpdatedForCheck(int count) => Mathf.Min(ObjectsPerFrame, Mathf.Max(0, count));
        internal static int RangeForQualityCheck(int quality) => RangeForQuality(quality);
        internal static int NormalizeQualityForCheck(int quality) => NormalizeQuality(quality);
        internal static int SafeCursorForCheck(int cursor, int count) => count <= 0 ? 0 : Mathf.Clamp(cursor, 0, count - 1);
        internal int RegisteredCountForCheck => groups.Count;
        internal int RejectedRegistrationsForCheck => rejectedRegistrations;
        internal int CleanupCursorForCheck => cleanupCursor;
        internal static int CleanupObjectsForCheck(int count) => Mathf.Min(CleanupObjectsPerFrame, Mathf.Max(0, count));
        internal void CleanupInactiveGroupsForCheck() => CleanupInactiveGroups();
        internal static int RegistrationCapacityForCheck => MaxRegisteredGroups;
        internal static bool BoundsWithinRangeForCheck(Bounds bounds, Vector3 position, float range) =>
            IsBoundsWithinRange(bounds, position, range);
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
            if (CleanupObjectsForCheck(0) != 0 || CleanupObjectsForCheck(128) != 128 ||
                CleanupObjectsForCheck(129) != 128)
                throw new System.InvalidOperationException("Очистка потоковой видимости должна иметь ограниченный бюджет");
            if (RestartCursorForQuality(1, 1, 128) != 128 ||
                RestartCursorForQuality(2, 1, 128) != 0)
                throw new System.InvalidOperationException("Смена качества должна перезапускать обход с начала");
            if (NormalizeQualityForCheck(-1) != 0 || NormalizeQualityForCheck(3) != 2 ||
                SafeCursorForCheck(20, 0) != 0 || SafeCursorForCheck(20, 4) != 3 || SafeCursorForCheck(-2, 4) != 0)
                throw new System.InvalidOperationException("Некорректное качество или курсор потоковой видимости");
            var sampleBounds = new Bounds(Vector3.zero, new Vector3(20f, 4f, 4f));
            if (!BoundsWithinRangeForCheck(sampleBounds, new Vector3(15f, 0f, 0f), 5f) ||
                BoundsWithinRangeForCheck(sampleBounds, new Vector3(15.01f, 0f, 0f), 5f) ||
                !BoundsWithinRangeForCheck(sampleBounds, Vector3.zero, 0f) ||
                BoundsWithinRangeForCheck(sampleBounds, Vector3.zero, float.NaN) ||
                BoundsWithinRangeForCheck(sampleBounds, new Vector3(float.PositiveInfinity, 0f, 0f), 5f))
                throw new System.InvalidOperationException("Видимость объекта должна учитывать ближайшую точку его границ и отклонять некорректный диапазон");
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
                root.GetComponent<Renderer>().enabled = false;
                root.SetActive(false);
                registry.CleanupInactiveGroupsForCheck();
                if (registry.RegisteredCountForCheck != 0 || root.GetComponent<Renderer>().enabled)
                    throw new System.InvalidOperationException("Очистка должна восстановить исходно отключённый Renderer до освобождения ссылок");
                root.SetActive(true);
                registry.Register(root);
                if (root.GetComponent<Renderer>().enabled)
                    throw new System.InvalidOperationException("Повторная регистрация должна сохранять исходно отключённый Renderer");
                root.GetComponent<Renderer>().enabled = true;
                root.transform.position = new Vector3(10000f, 0f, 0f);
                registry.target = registry.transform;
                registry.appliedQuality = 1;
                registry.nextRefresh = 0f;
                registry.LateUpdate();
                if (root.GetComponent<Renderer>().enabled)
                    throw new System.InvalidOperationException("Дистанционное скрытие должно отключать Renderer");
                root.SetActive(false);
                registry.CleanupInactiveGroupsForCheck();
                if (!root.GetComponent<Renderer>().enabled)
                    throw new System.InvalidOperationException("Очистка должна восстановить скрытый Renderer даже на неактивном корне");
                root.SetActive(true);

                var authoredLodRoot = new GameObject("Проверка authored LOD");
                var authoredLod = authoredLodRoot.AddComponent<LODGroup>();
                authoredLod.enabled = false;
                var authoredMesh = new GameObject("Renderer LOD");
                authoredMesh.transform.SetParent(authoredLodRoot.transform, false);
                authoredMesh.AddComponent<MeshRenderer>();
                registry.Register(authoredLodRoot);
                authoredLodRoot.transform.position = new Vector3(10000f, 0f, 0f);
                registry.nextRefresh = 0f;
                registry.LateUpdate();
                if (authoredLod.enabled)
                    throw new System.InvalidOperationException("Дистанционное скрытие должно отключать LODGroup");
                authoredLodRoot.SetActive(false);
                if (authoredLod.enabled)
                    throw new System.InvalidOperationException("Удаление не должно менять LODGroup неактивного корня");
                registry.CleanupInactiveGroupsForCheck();
                if (authoredLod.enabled)
                    throw new System.InvalidOperationException("Очистка должна восстановить исходно отключённый LODGroup до освобождения ссылок");
                authoredLodRoot.SetActive(true);
                registry.Register(authoredLodRoot);
                if (authoredLod.enabled)
                    throw new System.InvalidOperationException("Повторная регистрация должна сохранять исходно отключённый LODGroup");
                registry.CleanupInactiveGroupsForCheck();
                var inactive = new List<GameObject>();
                for (int i = 0; i < 3; i++)
                {
                    var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    item.transform.SetParent(registry.transform, false);
                    registry.Register(item);
                    inactive.Add(item);
                }
                for (int i = 0; i < inactive.Count; i++) inactive[i].SetActive(false);
                registry.cleanupCursor = 3;
                registry.CleanupInactiveGroupsForCheck();
                if (registry.RegisteredCountForCheck != 0 || registry.cleanupCursor != 0)
                    throw new System.InvalidOperationException("Очистка должна корректно сбрасывать курсор после удаления последней группы");
                if (RegistrationCapacityForCheck < 128 || ObjectsUpdatedForCheck(RegistrationCapacityForCheck) != 128)
                    throw new System.InvalidOperationException("Лимит реестра должен оставаться выше пакета обхода и ограничивать рост памяти");
                for (int i = 1; i < RegistrationCapacityForCheck; i++)
                {
                    var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    item.name = "Проверка бюджета видимости " + i;
                    item.transform.SetParent(registry.transform, false);
                    registry.Register(item);
                }
                int registeredBeforeOverflow = registry.RegisteredCountForCheck;
                var overflow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    registry.Register(overflow);
                    registry.Register(overflow);
                    if (registeredBeforeOverflow != RegistrationCapacityForCheck ||
                        registry.RegisteredCountForCheck != RegistrationCapacityForCheck ||
                        registry.RejectedRegistrationsForCheck != 2 || overflow.GetComponent<Collider>() == null ||
                        !overflow.GetComponent<Renderer>().enabled)
                        throw new System.InvalidOperationException("Переполнение реестра должно ограничиваться без отключения игрового корня");
                }
                finally { Object.DestroyImmediate(overflow); }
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
