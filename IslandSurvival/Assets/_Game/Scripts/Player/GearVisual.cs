using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // Deterministic procedural shapes for the eight crafted gear items (four
    // armor pieces and four backpacks). Until authored gear meshes are imported,
    // these overlay the procedural CharacterBody so equipped gear is visible on a
    // character; peer sync of the equipped set itself is covered by R34.
    internal static class GearVisual
    {
        private static readonly Dictionary<GearKind, Material> SharedMaterials =
            new Dictionary<GearKind, Material>();
        internal readonly struct GearShape
        {
            public readonly EquipSlot Slot;
            public readonly Vector3 Size;
            public readonly Color Color;
            public GearShape(EquipSlot slot, Vector3 size, Color color)
            {
                Slot = slot;
                Size = size;
                Color = color;
            }
        }

        internal static GearShape Shape(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.ClothCap: return new GearShape(EquipSlot.Head, new Vector3(0.30f, 0.20f, 0.30f), new Color(0.22f, 0.34f, 0.24f));
                case GearKind.ClothJacket: return new GearShape(EquipSlot.Body, new Vector3(0.48f, 0.44f, 0.30f), new Color(0.22f, 0.34f, 0.24f));
                case GearKind.ClothPants: return new GearShape(EquipSlot.Legs, new Vector3(0.40f, 0.60f, 0.26f), new Color(0.24f, 0.30f, 0.22f));
                case GearKind.ClothBoots: return new GearShape(EquipSlot.Feet, new Vector3(0.30f, 0.12f, 0.28f), new Color(0.20f, 0.16f, 0.12f));
                case GearKind.SmallPack: return new GearShape(EquipSlot.Backpack, new Vector3(0.24f, 0.34f, 0.14f), new Color(0.36f, 0.28f, 0.16f));
                case GearKind.MediumPack: return new GearShape(EquipSlot.Backpack, new Vector3(0.28f, 0.40f, 0.16f), new Color(0.36f, 0.28f, 0.16f));
                case GearKind.LargePack: return new GearShape(EquipSlot.Backpack, new Vector3(0.32f, 0.46f, 0.18f), new Color(0.42f, 0.34f, 0.20f));
                case GearKind.HikingPack: return new GearShape(EquipSlot.Backpack, new Vector3(0.36f, 0.52f, 0.20f), new Color(0.42f, 0.34f, 0.20f));
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        // Placement on the root-centred body (feet -0.9 .. head +0.9). Shared with
        // CharacterBody's proportions so gear sits on the matching part.
        internal static Vector3 Offset(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Head: return new Vector3(0f, 0.62f, 0f);
                case EquipSlot.Body: return new Vector3(0f, 0.20f, 0f);
                case EquipSlot.Legs: return new Vector3(0f, -0.46f, 0f);
                case EquipSlot.Feet: return new Vector3(0f, -0.95f, 0f);
                case EquipSlot.Backpack: return new Vector3(0f, 0.30f, -0.20f);
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        internal static GameObject Attach(Transform body, GearKind kind)
        {
            var shape = Shape(kind);
            var material = MaterialFor(kind);

            var gear = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gear.name = GearCatalog.Get(kind).Name;
            gear.transform.SetParent(body, false);
            gear.transform.localPosition = Offset(shape.Slot);
            gear.transform.localScale = shape.Size;
            var collider = gear.GetComponent<Collider>();
            if (collider)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(collider);
                else UnityEngine.Object.DestroyImmediate(collider);
            }
            var renderer = gear.GetComponent<Renderer>();
            if (renderer)
            {
                if (material) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return gear;
        }

        // One shared material per gear kind; reused across attaches so repeated
        // equip/unequip never leaks per-instance material assets.
        internal static Material MaterialFor(GearKind kind)
        {
            if (SharedMaterials.TryGetValue(kind, out var existing) && existing) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) return null;
            var material = new Material(shader) { color = Shape(kind).Color };
            SharedMaterials[kind] = material;
            return material;
        }

#if UNITY_EDITOR
        internal static void CheckGearContract()
        {
            float previousBackpack = 0f;
            foreach (GearKind kind in Enum.GetValues(typeof(GearKind)))
            {
                var shape = Shape(kind);
                var definition = GearCatalog.Get(kind);
                if (shape.Slot != definition.Slot)
                    throw new InvalidOperationException("Форма снаряжения не совпадает со слотом: " + kind);
                if (shape.Size.x <= 0f || shape.Size.y <= 0f || shape.Size.z <= 0f ||
                    float.IsNaN(shape.Size.x) || float.IsNaN(shape.Size.y) || float.IsNaN(shape.Size.z))
                    throw new InvalidOperationException("Вырожденная форма снаряжения: " + kind);
                var offset = Offset(shape.Slot);
                if (float.IsNaN(offset.x) || float.IsNaN(offset.y) || float.IsNaN(offset.z))
                    throw new InvalidOperationException("Некорректное размещение снаряжения: " + kind);
                if (shape.Slot == EquipSlot.Backpack)
                {
                    if (shape.Size.y <= previousBackpack)
                        throw new InvalidOperationException("Размер рюкзаков должен расти с бонусом: " + kind);
                    previousBackpack = shape.Size.y;
                }
            }
            if (previousBackpack <= 0f)
                throw new InvalidOperationException("Отсутствуют рюкзаки в каталоге снаряжения");
        }
#endif
    }
}
