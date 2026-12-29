using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // Deterministic procedural humanoid used by remote avatars until a rigged
    // survivor mesh with animation clips (docs/3d-assets.md) is imported. The
    // proportions, the limb groups and the walk pose are a single source of truth
    // shared by the runtime and the R31 contract check, so the check never writes
    // assets or scenes and the two can never drift apart.
    public sealed class CharacterBody : MonoBehaviour
    {
        // Root is the body centre; feet sit at -0.9 and the head top at +0.9
        // (total height 1.8 m, matching the mobile hero budget in docs/3d-assets.md).
        internal const float TotalHeight = 1.8f;

        internal static readonly Vector3 HeadCenter = new Vector3(0f, 0.62f, 0f);
        internal static readonly Vector3 HeadSize = new Vector3(0.28f, 0.28f, 0.28f);
        internal static readonly Vector3 TorsoCenter = new Vector3(0f, 0.20f, 0f);
        internal static readonly Vector3 TorsoSize = new Vector3(0.44f, 0.42f, 0.26f);
        internal static readonly Vector3 PelvisCenter = new Vector3(0f, -0.08f, 0f);
        internal static readonly Vector3 PelvisSize = new Vector3(0.34f, 0.20f, 0.22f);

        internal static readonly Vector3 ShoulderLeft = new Vector3(-0.30f, 0.43f, 0f);
        internal static readonly Vector3 ShoulderRight = new Vector3(0.30f, 0.43f, 0f);
        internal static readonly Vector3 UpperArmSize = new Vector3(0.13f, 0.28f, 0.13f);
        internal static readonly Vector3 ForearmSize = new Vector3(0.11f, 0.26f, 0.11f);
        internal static readonly Vector3 HandSize = new Vector3(0.10f, 0.10f, 0.08f);
        internal static readonly Vector3 UpperArmOffset = new Vector3(0f, -0.14f, 0f);
        internal static readonly Vector3 ForearmOffset = new Vector3(0f, -0.40f, 0f);
        internal static readonly Vector3 HandOffset = new Vector3(0f, -0.59f, 0f);

        internal static readonly Vector3 HipLeft = new Vector3(-0.10f, -0.08f, 0f);
        internal static readonly Vector3 HipRight = new Vector3(0.10f, -0.08f, 0f);
        internal static readonly Vector3 ThighSize = new Vector3(0.19f, 0.36f, 0.19f);
        internal static readonly Vector3 ShinSize = new Vector3(0.15f, 0.38f, 0.15f);
        internal static readonly Vector3 FootSize = new Vector3(0.12f, 0.09f, 0.26f);
        internal static readonly Vector3 ThighOffset = new Vector3(0f, -0.18f, 0f);
        internal static readonly Vector3 ShinOffset = new Vector3(0f, -0.55f, 0f);
        internal static readonly Vector3 FootOffset = new Vector3(0f, -0.87f, 0.04f);

        // Walk pose amplitudes in radians. Runtime and check use these directly.
        internal const float ArmSwingAmplitude = 0.55f;
        internal const float LegSwingAmplitude = 0.45f;

        internal static float ArmSwing(float phase, float blend) =>
            Mathf.Sin(phase) * blend * ArmSwingAmplitude;

        internal static float LegSwing(float phase, float blend) =>
            Mathf.Sin(phase) * blend * LegSwingAmplitude;

        private Transform armL, armR, legL, legR;
        private readonly CarryMotion motion = new CarryMotion();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<GameObject> gear = new List<GameObject>();

        private Transform torso;
        internal void Build()
        {
            var asset=Resources.Load<GameObject>("Island39/Overrides/survivor");
            if (asset && (!asset.transform.Find("survivor_armL") || !asset.transform.Find("survivor_armR") ||
                !asset.transform.Find("survivor_legL/survivor_shinL") ||
                !asset.transform.Find("survivor_legR/survivor_shinR")))
            {
                Debug.LogWarning("Для модели игрока нужны суставы рук, ног и голеней. Загружена встроенная модель.");
                asset=null;
            }
            if (!asset) asset=FieldModels.Template("survivor");
            if (asset)
            {
                torso=Instantiate(asset,transform,false).transform;
                torso.localPosition=Vector3.down*.90f;
                foreach (var hitbox in torso.GetComponentsInChildren<Collider>(true)) hitbox.enabled=false;
                armL=torso.Find("survivor_armL"); armR=torso.Find("survivor_armR");
                legL=torso.Find("survivor_legL"); legR=torso.Find("survivor_legR");
                return;
            }
            var skin = MaterialFor(new Color(0.71f, 0.55f, 0.42f));
            var shirt = MaterialFor(new Color(0.30f, 0.44f, 0.55f));
            var pants = MaterialFor(new Color(0.32f, 0.34f, 0.30f));
            var boots = MaterialFor(new Color(0.25f, 0.20f, 0.16f));

            AddPrimitive(PelvisCenter, PelvisSize, PrimitiveType.Cube, pants, transform);
            AddPrimitive(TorsoCenter, TorsoSize, PrimitiveType.Cube, shirt, transform);
            AddPrimitive(HeadCenter, HeadSize, PrimitiveType.Sphere, skin, transform);

            armL = CreateArm("Левая рука", ShoulderLeft, shirt, skin);
            armR = CreateArm("Правая рука", ShoulderRight, shirt, skin);
            legL = CreateLeg("Левая нога", HipLeft, pants, boots);
            legR = CreateLeg("Правая нога", HipRight, pants, boots);
        }

        private Transform CreateArm(string name, Vector3 pivot, Material shirt, Material skin)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(transform, false);
            joint.localPosition = pivot;
            AddPrimitive(UpperArmOffset, UpperArmSize, PrimitiveType.Cube, shirt, joint);
            AddPrimitive(ForearmOffset, ForearmSize, PrimitiveType.Cube, skin, joint);
            AddPrimitive(HandOffset, HandSize, PrimitiveType.Cube, skin, joint);
            return joint;
        }

        private Transform CreateLeg(string name, Vector3 pivot, Material pants, Material boots)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(transform, false);
            joint.localPosition = pivot;
            AddPrimitive(ThighOffset, ThighSize, PrimitiveType.Cube, pants, joint);
            AddPrimitive(ShinOffset, ShinSize, PrimitiveType.Cube, pants, joint);
            AddPrimitive(FootOffset, FootSize, PrimitiveType.Cube, boots, joint);
            return joint;
        }

        internal void SetGear(GearKind?[] equipped)
        {
            ClearGear();
            if (equipped == null) return;
            foreach (var kind in equipped)
            {
                if (!kind.HasValue) continue;
                if (!torso) { gear.Add(GearVisual.Attach(transform,kind.Value)); continue; }
                var item=GearCatalog.Get(kind.Value);
                if (item.Slot==EquipSlot.Legs || item.Slot==EquipSlot.Feet)
                {
                    bool feet=item.Slot==EquipSlot.Feet;
                    gear.Add(FieldModels.Wear(item.Id,feet ? legL.Find("survivor_shinL") : legL,Vector3.zero));
                    gear.Add(FieldModels.Wear(item.Id,feet ? legR.Find("survivor_shinR") : legR,Vector3.zero));
                    continue;
                }
                var offset=item.Slot==EquipSlot.Head ? Vector3.up*1.711f :
                    item.Slot==EquipSlot.Body ? Vector3.up*1.151f : new Vector3(0,1.21f,-.243f);
                var model=FieldModels.Wear(item.Id,torso,offset);
                if (model && item.Slot==EquipSlot.Backpack) model.transform.localRotation=Quaternion.Euler(0,180,0);
                gear.Add(model);
            }
        }

        private void ClearGear()
        {
            foreach (var item in gear)
                if (item) { item.transform.SetParent(null,false); DestroyGameObject(item); }
            gear.Clear();
        }

        private static void AddPrimitive(Vector3 localPosition, Vector3 size, PrimitiveType type,
            Material material, Transform parent)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = size;
            DestroyComponent(part.GetComponent<Collider>());
            var renderer = part.GetComponent<Renderer>();
            if (renderer)
            {
                if (material) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void DestroyComponent(Component component)
        {
            if (!component) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(component);
            else UnityEngine.Object.DestroyImmediate(component);
        }

        private static void DestroyGameObject(GameObject target)
        {
            if (!target) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(target);
            else UnityEngine.Object.DestroyImmediate(target);
        }

        private Material MaterialFor(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) return null;
            var material = new Material(shader) { color = color };
            materials.Add(material);
            return material;
        }

        private void LateUpdate()
        {
            motion.Step(transform.position, Time.unscaledDeltaTime);
            ApplyPose(motion.Blend, motion.Phase);
        }

        internal void ApplyPose(float blend, float phase)
        {
            if (!armL || !armR || !legL || !legR) return;
            float arm = ArmSwing(phase, blend) * Mathf.Rad2Deg;
            float leg = LegSwing(phase, blend) * Mathf.Rad2Deg;
            armL.localRotation = Quaternion.Euler(arm, 0f, 0f);
            armR.localRotation = Quaternion.Euler(-arm, 0f, 0f);
            legL.localRotation = Quaternion.Euler(-leg, 0f, 0f);
            legR.localRotation = Quaternion.Euler(leg, 0f, 0f);
        }

        private void OnDestroy()
        {
            ClearGear();
            foreach (var material in materials)
                if (material)
                {
                    if (Application.isPlaying) Destroy(material);
                    else UnityEngine.Object.DestroyImmediate(material);
                }
            materials.Clear();
        }

#if UNITY_EDITOR
        internal static void CheckCharacterBodyContract()
        {
            if (Mathf.Abs(TotalHeight - 1.8f) > .0001f)
                throw new InvalidOperationException("Рост персонажа не соответствует бюджету героя");
            if (HeadCenter.y <= TorsoCenter.y || TorsoCenter.y <= PelvisCenter.y)
                throw new InvalidOperationException("Части тела не упорядочены по вертикали");
            RequirePositive(HeadSize, "головы");
            RequirePositive(TorsoSize, "торса");
            RequirePositive(PelvisSize, "таза");
            RequirePositive(UpperArmSize, "плеча");
            RequirePositive(ForearmSize, "предплечья");
            RequirePositive(HandSize, "кисти");
            RequirePositive(ThighSize, "бедра");
            RequirePositive(ShinSize, "голени");
            RequirePositive(FootSize, "стопы");
            if (Mathf.Abs(ShoulderLeft.x + ShoulderRight.x) > .0001f ||
                Mathf.Abs(ShoulderLeft.y - ShoulderRight.y) > .0001f ||
                Mathf.Abs(ShoulderLeft.z - ShoulderRight.z) > .0001f ||
                Mathf.Abs(HipLeft.x + HipRight.x) > .0001f ||
                Mathf.Abs(HipLeft.y - HipRight.y) > .0001f ||
                Mathf.Abs(HipLeft.z - HipRight.z) > .0001f)
                throw new InvalidOperationException("Левая и правая конечности не симметричны");
            if (HandOffset.y > ForearmOffset.y || ForearmOffset.y > UpperArmOffset.y)
                throw new InvalidOperationException("Сегменты руки не упорядочены от плеча к кисти");
            if (FootOffset.y > ShinOffset.y || ShinOffset.y > ThighOffset.y)
                throw new InvalidOperationException("Сегменты ноги не упорядочены от бедра к стопе");

            // Walk pose: bounded, deterministic and zero at rest.
            for (int i = 0; i <= 400; i++)
            {
                float phase = i * .01f;
                for (int b = 0; b <= 10; b++)
                {
                    float blend = b * .1f;
                    if (Mathf.Abs(ArmSwing(phase, blend)) > ArmSwingAmplitude + .0001f ||
                        Mathf.Abs(LegSwing(phase, blend)) > LegSwingAmplitude + .0001f)
                        throw new InvalidOperationException("Фаза ходьбы выходит за амплитуду");
                }
            }
            if (ArmSwing(1.2f, 0f) != 0f || LegSwing(1.2f, 0f) != 0f ||
                ArmSwing(0f, 1f) != 0f || LegSwing(0f, 1f) != 0f)
                throw new InvalidOperationException("В покое конечности должны быть в исходной позе");
            if (Mathf.Abs(ArmSwing(Mathf.PI * .5f, 1f) - ArmSwingAmplitude) > .0001f ||
                Mathf.Abs(LegSwing(Mathf.PI * .5f, 1f) - LegSwingAmplitude) > .0001f)
                throw new InvalidOperationException("Фаза ходьбы не достигает полной амплитуды");

            // Build the body and validate its structure and gear overlay.
            var root = new GameObject("Проверка модели персонажа");
            try
            {
                var body = root.AddComponent<CharacterBody>();
                body.Build();
                if (!body.torso || root.transform.childCount != 1 || !body.legL || !body.legR || !body.armL || !body.armR)
                    throw new InvalidOperationException("Неверное число групп тела: " + root.transform.childCount);
                int renderers = root.GetComponentsInChildren<Renderer>(true).Length;
                if (renderers != 7)
                    throw new InvalidOperationException("Неверное число видимых частей тела: " + renderers);
                if (root.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("Тело участвует в физике");

                body.SetGear(new GearKind?[]
                {
                    GearKind.ClothCap, GearKind.ClothJacket, GearKind.ClothPants,
                    GearKind.ClothBoots, GearKind.HikingPack
                });
                if (body.gear.Count != 7 || body.gear.Exists(go => !go) || root.GetComponentsInChildren<Renderer>(true).Length < 14)
                    throw new InvalidOperationException("Экипировка не отображается на модели персонажа");
                body.SetGear(null);
                if (body.gear.Count != 0 || root.GetComponentsInChildren<Renderer>(true).Length != 7)
                    throw new InvalidOperationException("Снятие экипировки оставило модели");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void RequirePositive(Vector3 size, string label)
        {
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f ||
                float.IsNaN(size.x) || float.IsNaN(size.y) || float.IsNaN(size.z))
                throw new InvalidOperationException("Вырожденный размер " + label);
        }
#endif
    }
}
