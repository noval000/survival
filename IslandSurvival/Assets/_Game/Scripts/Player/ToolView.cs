using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    public sealed class ToolView : MonoBehaviour
    {
        [SerializeField] private GameObject axeModel;
        [SerializeField] private GameObject pickaxeModel;
        private PlayerInventory inventory;
        private SandboxNetwork network;
        private HouseBuilder builder;
        private SurvivalVitals vitals;
        private Transform pivot, cameraTransform;
        private GameObject fist;
        private Material skin;
        private HeldItemVisual itemView;
        private readonly CarryMotion motion = new CarryMotion();
        private float start = -10f, duration = .55f, equipAt = -10f;
        private ResourceKind? previousItem, swingItem;
        private Vector3 previousCameraAngles;
        private Vector2 lookSway;
        private bool visible;

        private void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            network = GetComponent<SandboxNetwork>();
            builder = GetComponent<HouseBuilder>();
            vitals = GetComponent<SurvivalVitals>();
            var camera = GetComponentInChildren<Camera>();
            if (!camera) return;
            cameraTransform = camera.transform;
            pivot = new GameObject("Held item").transform;
            pivot.SetParent(cameraTransform, false);
            itemView = new HeldItemVisual(pivot, true);

            // Retain the original empty-hand representation until a real hand
            // mesh with suitable grip poses is available.
            fist = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fist.name = "Fist";
            var collider = fist.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            fist.transform.SetParent(pivot, false);
            fist.transform.localScale = new Vector3(.15f, .13f, .19f);
            skin = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.65f, .43f, .30f) };
            var renderer = fist.GetComponent<Renderer>();
            renderer.sharedMaterial = skin;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            pivot.gameObject.SetActive(false);
        }

        public void Swing(float seconds)
        {
            start = Time.time;
            duration = Mathf.Max(.001f, seconds);
            swingItem = inventory ? inventory.Equipped : null;
        }

        // Continuous wind-up, contact and recovery. ResourceGatherer applies
        // the existing hit at 0.16s in the 0.55s swing; only the view samples it.
        internal static Vector2 SwingPose(float elapsed, float seconds)
        {
            float contact = Mathf.Min(.16f, seconds * .85f);
            float windup = contact * .55f;
            if (elapsed <= 0f || elapsed >= seconds) return Vector2.zero;
            if (elapsed < windup)
                return new Vector2(Mathf.SmoothStep(0f, 1f, elapsed / windup), 0f);
            if (elapsed < contact)
            {
                float progress = Mathf.SmoothStep(0f, 1f, (elapsed - windup) / (contact - windup));
                return new Vector2(1f - progress, progress);
            }
            return new Vector2(0f, 1f - Mathf.SmoothStep(0f, 1f, (elapsed - contact) / (seconds - contact)));
        }

        private void LateUpdate()
        {
            if (!pivot || !inventory) return;
            var item = inventory.Equipped;
            bool show = inventory.LocalWorldReady && !inventory.IsOpen && !GamePause.Paused &&
                !inventory.GameplayMapOpen && (!network || !network.GameplayMapOpen) &&
                (!builder || (!builder.IsPickerOpen && (!builder.Active || item == ResourceKind.BuildingHammer))) &&
                (!vitals || vitals.Health > 0f);
            if (!show)
            {
                ResetMotion();
                return;
            }

            if (!visible || item != previousItem)
            {
                // A slot switch or a reopened view cannot resume an old attack.
                if (item != swingItem) start = -10f;
                previousItem = item;
                equipAt = Time.time;
                var fallback = item == ResourceKind.StoneAxe ? axeModel :
                    item == ResourceKind.StonePickaxe ? pickaxeModel : null;
                itemView.Select(item, fallback);
                fist.SetActive(!item.HasValue || HeldItemVisual.TryGrip(item.Value, out _, out _));
                bool handle = item == ResourceKind.StoneAxe || item == ResourceKind.StonePickaxe ||
                    item == ResourceKind.BuildingHammer || item == ResourceKind.WoodenSpear;
                // Keep the existing grip visual behind small objects so it
                // does not cover the identifiable item mesh.
                fist.transform.localPosition = itemView.Model && !handle
                    ? new Vector3(.025f, -.07f, .055f) : Vector3.zero;
                fist.transform.localScale = itemView.Model
                    ? new Vector3(.10f, .11f, .13f) : new Vector3(.15f, .13f, .19f);
            }
            if (!visible)
            {
                previousCameraAngles = cameraTransform.eulerAngles;
                visible = true;
                pivot.gameObject.SetActive(true);
            }

            float dt = Time.deltaTime;
            motion.Step(transform.position, dt);
            var angles = cameraTransform.eulerAngles;
            var delta = new Vector2(Mathf.DeltaAngle(previousCameraAngles.y, angles.y),
                Mathf.DeltaAngle(previousCameraAngles.x, angles.x));
            previousCameraAngles = angles;
            var targetSway = dt > 0f && dt <= .2f
                ? Vector2.ClampMagnitude(delta * .35f / Mathf.Max(dt * 60f, .25f), 7f)
                : Vector2.zero;
            lookSway = Vector2.Lerp(lookSway, targetSway, 1f - Mathf.Exp(-dt * 14f));

            Vector2 swing = SwingPose(Time.time - start, duration);
            float equip = 1f - Mathf.SmoothStep(0f, 1f, (Time.time - equipAt) / .28f);
            float bobX = Mathf.Sin(motion.Phase) * .017f * motion.Blend;
            float bobY = Mathf.Cos(motion.Phase * 2f) * .018f * motion.Blend;
            float idle = Mathf.Sin(Time.time * 1.8f) * .004f;
            bool spear = item == ResourceKind.WoodenSpear && itemView.Model;
            bool chopping = item == ResourceKind.StoneAxe || item == ResourceKind.StonePickaxe ||
                item == ResourceKind.BuildingHammer;

            var position = new Vector3(.29f + bobX, -.30f + bobY + idle - .22f * equip, spear ? .94f : .65f);
            var rotation = new Vector3(spear ? 68f : 12f, -10f, -12f);
            if (chopping)
            {
                position += new Vector3(-.06f * swing.y, .04f * swing.x, .13f * swing.y - .07f * swing.x);
                rotation += new Vector3(-35f * swing.x + 82f * swing.y, -22f * swing.y, 0f);
            }
            else
            {
                // Spear thrust and the existing unarmed strike travel forward
                // instead of rotating through the axe's overhead arc.
                position += new Vector3(-.07f * swing.y, 0f, .24f * swing.y - .12f * swing.x);
                rotation += new Vector3(-8f * swing.x + 6f * swing.y, -10f * swing.y, 0);
            }
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(rotation + new Vector3(lookSway.y + 22f * equip,
                -lookSway.x, Mathf.Sin(motion.Phase) * motion.Blend * 2f));
        }

        private void ResetMotion()
        {
            if (pivot) pivot.gameObject.SetActive(false);
            visible = false;
            start = -10f;
            motion.Reset();
            lookSway = Vector2.zero;
        }

        private void OnDisable() => ResetMotion();

        private void OnDestroy()
        {
            if (pivot) Destroy(pivot.gameObject);
            if (skin) Destroy(skin);
        }
    }
}
