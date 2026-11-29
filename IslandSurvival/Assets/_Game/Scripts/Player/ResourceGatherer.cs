using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class ResourceGatherer : MonoBehaviour
    {
        private Camera view;
        private ResourceNode target;
        private float nextGather;
        public int Wood { get; private set; }
        public int Stone { get; private set; }
        private void Awake() => view = GetComponentInChildren<Camera>();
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
            if (Time.time < nextGather) return;
            var node = FindTarget();
            if (!node || node.Remaining <= 0) return;
            int amount = node.Harvest(10);
            if (node.Kind == ResourceKind.Wood) Wood += amount;
            else Stone += amount;
            nextGather = Time.time + .5f;
            target = FindTarget();
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(16, 16, 220, 48), $"Wood: {Wood}   Stone: {Stone}");
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
            if (target && target.Remaining > 0)
                GUI.Box(new Rect(Screen.width / 2f - 110, Screen.height / 2f + 30, 220, 40),
                    $"{target.Kind}: {target.Remaining} | Gather");
        }
    }
}
