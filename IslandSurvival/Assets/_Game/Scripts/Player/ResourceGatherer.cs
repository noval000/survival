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
        private readonly Collider[] nearbyHits=new Collider[64];
        private ResourceNode FindNearbyMineral()
        {
            var motor=GetComponent<CharacterController>();
            if(!motor)return null;
            var bounds=motor.bounds;
            float radius=Mathf.Max(bounds.extents.x,bounds.extents.z);
            Vector3 bottom=bounds.center-Vector3.up*Mathf.Max(0,bounds.extents.y-radius);
            Vector3 top=bounds.center+Vector3.up*Mathf.Max(0,bounds.extents.y-radius);
            int count=Physics.OverlapCapsuleNonAlloc(bottom,top,radius+.5f,nearbyHits,~0,QueryTriggerInteraction.Ignore);
            ResourceNode best=null;
            float bestDistance=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                var collider=nearbyHits[i];
                if(!collider||collider.transform.IsChildOf(transform))continue;
                var node=collider.GetComponentInParent<ResourceNode>();
                if(!node||node.Remaining<=0||(node.Kind!=ResourceKind.Stone&&node.Kind!=ResourceKind.IronOre))continue;
                Vector3 axis=new Vector3(bounds.center.x,Mathf.Clamp(collider.bounds.center.y,bottom.y,top.y),bounds.center.z);
                Vector3 point=collider.ClosestPoint(axis);
                float distance=Vector3.Distance(axis,point);
                if(distance>radius+.5f||distance>=bestDistance)continue;
                if(distance>.01f&&Physics.Linecast(axis,point,out var obstruction,~0,QueryTriggerInteraction.Ignore)&&
                    !obstruction.collider.transform.IsChildOf(transform)&&obstruction.collider.GetComponentInParent<ResourceNode>()!=node)continue;
                best=node;bestDistance=distance;
            }
            return best;
        }
        private ResourceNode FindTarget()
        {
            if (!view) return null;
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (Physics.Raycast(ray, out var hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var node = hit.collider.GetComponentInParent<ResourceNode>();
                if (node && node.Remaining>0) return node;
            }
            if (Physics.SphereCast(ray, .22f, out hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if(node&&node.Remaining>0)return node;
            }
            return FindNearbyMineral();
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
            if (!pending.gameObject.activeInHierarchy || (FindTarget() != pending && FindNearbyMineral() != pending)) return;
            var node = pending;
            if (!node || node.Remaining <= 0) return;
            int capacity = inventory.FreeFor(node.Kind);
            if (capacity == 0) return;
            bool matching = (node.Kind == ResourceKind.Wood && inventory.Equipped == ResourceKind.StoneAxe) || ((node.Kind == ResourceKind.Stone || node.Kind == ResourceKind.IronOre) && inventory.Equipped == ResourceKind.StonePickaxe);
            int yield = matching ? 25 : node.Kind == ResourceKind.Stone ? (attackItem == ResourceKind.StoneAxe ? 5 : 2) : node.Kind == ResourceKind.IronOre ? (attackItem == ResourceKind.StoneAxe ? 3 : 1) : 10;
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
