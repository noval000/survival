using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class ResourceGatherer : MonoBehaviour
    {
        private Camera view;
        private ResourceNode target;
        private float nextGather;
        private PlayerInventory inventory;
        private void Awake() { view = GetComponentInChildren<Camera>(); inventory = GetComponent<PlayerInventory>(); }
        private void Update()
        {
            target = FindTarget();
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                Gather();
        }
        private ResourceNode FindTarget()
        {
            if (!view) return null;
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (!Physics.Raycast(ray, out var hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<ResourceNode>();
        }
        public void Gather()
        {
            if (inventory.IsOpen || Time.time < nextGather) return;
            var node = FindTarget();
            if (!node || node.Remaining <= 0) return;
            int capacity = inventory.FreeFor(node.Kind);
            if (capacity == 0) return;
            bool matching = (node.Kind == ResourceKind.Wood && inventory.Equipped == ResourceKind.StoneAxe) || (node.Kind == ResourceKind.Stone && inventory.Equipped == ResourceKind.StonePickaxe);
            int amount = node.Harvest(Mathf.Min(matching ? 25 : 10, capacity));
            inventory.Add(node.Kind, amount);
            nextGather = Time.time + (matching ? .35f : .5f);
            target = FindTarget();
        }
        private void OnGUI()
        {
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
            if (target && target.Remaining > 0)
                GUI.Box(new Rect(Screen.width / 2f - 110, Screen.height / 2f + 30, 220, 40),
                    $"{target.Kind}: {target.Remaining} | Gather");
        }
    }
}
