using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class ResourceGatherer : MonoBehaviour
    {
        private Camera view;
        private ResourceNode target;
        private float nextGather, impactAt;
        private ResourceNode pending;
        private ResourceKind? attackItem;
        private ToolView toolView;
        private bool swinging;
        private PlayerInventory inventory;
        private void Awake() { view = GetComponentInChildren<Camera>(); inventory = GetComponent<PlayerInventory>(); toolView = GetComponent<ToolView>(); if (!toolView) toolView = gameObject.AddComponent<ToolView>(); gameObject.AddComponent<HouseBuilder>(); }
        private void Update()
        {
            target = FindTarget();
            if (swinging && Time.time >= impactAt) Impact();
            if (!Application.isMobilePlatform && ((Keyboard.current != null && Keyboard.current.eKey.isPressed) || (Mouse.current != null && Mouse.current.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked))) Gather();
        }
        private ResourceNode FindTarget()
        {
            if (!view) return null;
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (Physics.Raycast(ray, out var hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var node = hit.collider.GetComponentInParent<ResourceNode>();
                if (node) return node;
                if (!(hit.collider is TerrainCollider)) return null;
            }
            if (Physics.SphereCast(ray, .22f, out hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<ResourceNode>();
            return null;
        }
        public void Gather()
        {
            if (GetComponent<HouseBuilder>().Active || inventory.IsOpen || swinging || Time.time < nextGather) return;
            pending = FindTarget(); attackItem = inventory.Equipped;
            swinging = true; impactAt = Time.time + .16f; nextGather = Time.time + .55f;
            toolView.Swing(.55f);
        }
        private void Impact()
        {
            swinging = false;
            if (inventory.IsOpen || inventory.Equipped != attackItem || GetComponent<HouseBuilder>().Active) return;
            if (!pending)
            {
                if (inventory.TryDamageClaim(attackItem) || GetComponent<HouseBuilder>().TryDamageTarget(attackItem)) inventory.WearTool();
                return;
            }
            if (!pending.gameObject.activeInHierarchy || Vector3.Distance(view.transform.position, pending.transform.position) > 6f) return;
            var node = pending;
            if (!node || node.Remaining <= 0) return;
            if (node.Kind == ResourceKind.IronOre && attackItem != ResourceKind.StonePickaxe) return;
            int capacity = inventory.FreeFor(node.Kind);
            if (capacity == 0) return;
            bool matching = (node.Kind == ResourceKind.Wood && inventory.Equipped == ResourceKind.StoneAxe) || ((node.Kind == ResourceKind.Stone || node.Kind == ResourceKind.IronOre) && inventory.Equipped == ResourceKind.StonePickaxe);
            int yield = matching ? 25 : node.Kind == ResourceKind.Stone && attackItem == ResourceKind.StoneAxe ? 15 : 10;
            int amount = node.Harvest(Mathf.Min(yield, capacity));
            inventory.Add(node.Kind, amount);
            if (amount > 0 && attackItem.HasValue && PlayerInventory.IsTool(attackItem.Value)) inventory.WearTool();
            target = FindTarget();
        }
        private void OnGUI()
        {
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
            if (target && target.Remaining > 0)
                GUI.Box(new Rect(Screen.width / 2f - 110, Screen.height / 2f + 30, 220, 40),
                    $"{ItemCatalog.Get(target.Kind).Name}: {target.Remaining} | Добывать");
        }
    }
}
