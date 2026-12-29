using UnityEngine;

namespace IslandSurvival.Player
{
    // Shared, authored models used by world stacks and placeable items.
    internal static class ItemVisuals
    {
        internal static GameObject Model(ResourceKind kind)
        {
            string id = ItemCatalog.Get(kind).Id;
            var model = Resources.Load<GameObject>("Island39/Overrides/" + id);
            if (!model) model = Resources.Load<GameObject>("IslandItems/Models/" + id);
            return model ? model : FieldModels.Template(id);
        }

        internal static GameObject Attach(Transform parent, ResourceKind kind, Bounds target, bool keepProportions)
        {
            var asset = Model(kind);
            if (!asset) return null;
            var holder = new GameObject("Item visual");
            holder.transform.SetParent(parent, false);
            var model = Object.Instantiate(asset, holder.transform, false);
            if (!TryBounds(holder.transform, out var bounds))
            {
                Remove(holder);
                return null;
            }
            var scale = new Vector3(target.size.x / bounds.size.x, target.size.y / bounds.size.y,
                target.size.z / bounds.size.z);
            if (keepProportions) scale = Vector3.one * Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z));
            holder.transform.localScale = scale;
            holder.transform.localPosition = target.center - Vector3.Scale(bounds.center, scale);
            if (keepProportions)
            {
                var position = holder.transform.localPosition;
                position.y = target.min.y - bounds.min.y * scale.y;
                holder.transform.localPosition = position;
            }
            foreach (var collider in holder.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            return holder;
        }

        // Work in local coordinates so fit is independent of the parent's world pose and scale.
        internal static bool TryBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool first = true;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || !filter.GetComponent<MeshRenderer>()) continue;
                var meshBounds = filter.sharedMesh.bounds;
                var matrix = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var signs = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var point = matrix.MultiplyPoint3x4(meshBounds.center + Vector3.Scale(meshBounds.extents, signs));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            return !first && bounds.size.x > .0001f && bounds.size.y > .0001f && bounds.size.z > .0001f;
        }

        internal static void Remove(GameObject visual)
        {
            if (!visual) return;
            visual.SetActive(false);
            visual.transform.SetParent(null, false);
            if (Application.isPlaying) Object.Destroy(visual);
            else Object.DestroyImmediate(visual);
        }
    }
}
