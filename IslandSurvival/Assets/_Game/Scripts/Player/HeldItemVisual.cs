using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // One instance of the selected authored model. The same grip and proportions
    // are used in both camera space and the remote player's carry pose.
    internal sealed class HeldItemVisual
    {
        private readonly Transform parent;
        private readonly bool firstPerson;
        private bool selected;
        private ResourceKind? kind;
        internal GameObject Model { get; private set; }

        internal HeldItemVisual(Transform parent, bool firstPerson)
        {
            this.parent = parent;
            this.firstPerson = firstPerson;
        }

        internal static bool TryGrip(ResourceKind kind, out float length, out float grip)
        {
            grip = .5f;
            switch (kind)
            {
                case ResourceKind.StoneAxe:
                    length = .58f; grip = .18f; break;
                case ResourceKind.StonePickaxe:
                    length = .68f; grip = .18f; break;
                case ResourceKind.BuildingHammer:
                    length = .40f; grip = .18f; break;
                case ResourceKind.Cleaver:
                    length = .52f; grip = .16f; break;
                case ResourceKind.Cudgel:
                    length = .72f; grip = .14f; break;
                case ResourceKind.Scrap:
                case ResourceKind.Webbing:
                case ResourceKind.Ferrule:
                    length = .16f; break;
                case ResourceKind.Harpoon:
                case ResourceKind.WoodenSpear:
                    length = 1.55f; grip = .47f; break;
                case ResourceKind.Lockpick:
                    length = .14f; break;
                case ResourceKind.DrinkingWater:
                    length = .24f; break;
                case ResourceKind.Bandage:
                case ResourceKind.RaidGrenade:
                    length = .14f; break;
                case ResourceKind.RaidCharge:
                    length = .24f; break;
                case ResourceKind.Wood:
                    length = .32f; break;
                case ResourceKind.Stone:
                case ResourceKind.IronOre:
                case ResourceKind.Metal:
                case ResourceKind.Charcoal:
                    length = .21f; break;
                case ResourceKind.Berries:
                case ResourceKind.CookedBerries:
                    length = .13f; break;
                // Furnished objects and the laid-out sleeping bag already have
                // world placement visuals. There is no folded/carry mesh for them.
                default:
                    length = 0f;
                    return false;
            }
            return true;
        }

        internal void Select(ResourceKind? item, GameObject fallback = null)
        {
            if (selected && kind == item) return;
            selected = true;
            kind = item;
            ItemVisuals.Remove(Model);
            Model = null;
            if (!item.HasValue || !TryGrip(item.Value, out float length, out float grip)) return;

            Model = Create(ItemVisuals.Model(item.Value), length, grip);
            if (!Model && fallback) Model = Create(fallback, length, grip);
        }

        private GameObject Create(GameObject asset, float length, float grip)
        {
            if (!asset) return null;
            var holder = new GameObject("Held model");
            holder.transform.SetParent(parent, false);
            Object.Instantiate(asset, holder.transform, false);
            if (!ItemVisuals.TryBounds(holder.transform, out var bounds))
            {
                ItemVisuals.Remove(holder);
                return null;
            }

            // Put the grip at the pivot, preserving the original proportions.
            float scale = length / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var anchor = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, grip), bounds.center.z);
            holder.transform.localScale = Vector3.one * scale;
            holder.transform.localPosition = -anchor * scale;

            foreach (var collider in holder.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            if (firstPerson)
                foreach (var renderer in holder.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            return holder;
        }
    }

    // Measured horizontal displacement is visual input only. Ignore teleports,
    // interrupted frames and vertical movement so they cannot trigger a walk cycle.
    internal sealed class CarryMotion
    {
        private Vector3 previous;
        private bool ready;
        internal float Blend { get; private set; }
        internal float Phase { get; private set; }

        internal void Reset()
        {
            ready = false;
            Blend = Phase = 0f;
        }

        internal void Step(Vector3 position, float dt)
        {
            Vector3 delta = position - previous;
            previous = position;
            bool valid = ready && dt > 0f && dt <= .2f && delta.sqrMagnitude < 4f;
            ready = true;
            if (!valid)
            {
                Blend = Phase = 0f;
                return;
            }
            delta.y = 0;
            float speed = Mathf.Min(delta.magnitude / dt, 7f);
            Blend = Mathf.Lerp(Blend, Mathf.Clamp01(speed / 4.5f), 1f - Mathf.Exp(-dt * 10f));
            Phase = Mathf.Repeat(Phase + dt * Mathf.Lerp(5f, 15f, speed / 7f), Mathf.PI * 2f);
        }
    }
}
