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
        private ResourcePersistence resourcePersistence;
        private void Awake() { view = GetComponentInChildren<Camera>(); inventory = GetComponent<PlayerInventory>(); toolView = GetComponent<ToolView>(); if (!toolView) toolView = gameObject.AddComponent<ToolView>(); gameObject.AddComponent<HouseBuilder>(); if(!GetComponent<DropPersistence>())gameObject.AddComponent<DropPersistence>(); resourcePersistence=GetComponent<ResourcePersistence>(); if(!resourcePersistence)resourcePersistence=gameObject.AddComponent<ResourcePersistence>(); if(!GetComponent<IslandAtmosphere>())gameObject.AddComponent<IslandAtmosphere>(); if(!GetComponent<IslandGrass>())gameObject.AddComponent<IslandGrass>(); }
        private void Update()
        {
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused)return;
            target = FindTarget();
            if (swinging && Time.time >= impactAt) Impact();
            if (!Application.isMobilePlatform && ((Keyboard.current != null && Keyboard.current.eKey.isPressed) || (Mouse.current != null && Mouse.current.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked))) Gather();
        }
        private ResourceNode FindTarget()
        {
            if (!view) return null;
            var ray = new Ray(view.transform.position, view.transform.forward);
            var hits=Physics.RaycastAll(ray,4.5f,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            float limit=4.5f;
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if(node&&node.Remaining>0)return node;
                limit=hit.distance;
                break;
            }
            var candidates=Physics.SphereCastAll(ray,.25f,limit,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(candidates,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in candidates)
            {
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if(node&&node.Remaining>0)return node;
                if(!(hit.collider is TerrainCollider))break;
            }
            return null;
        }
        public void Gather()
        {
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused)return;
            if (!inventory.SaveReady || (resourcePersistence && !resourcePersistence.Ready)) return;
            if (GetComponent<HouseBuilder>().Active || inventory.IsOpen || swinging || Time.time < nextGather) return;
            pending = FindTarget(); attackItem = inventory.Equipped;
            swinging = true; impactAt = Time.time + .16f; nextGather = Time.time + .55f;
            toolView.Swing(.55f);
        }
        private void Impact()
        {
            swinging = false;
            if (inventory.IsOpen || inventory.Equipped != attackItem || GetComponent<HouseBuilder>().Active) return;
            var network=GetComponent<SandboxNetwork>();
            if(view&&network&&network.TryMelee(new Ray(view.transform.position,view.transform.forward),attackItem))
            {
                if(attackItem.HasValue&&PlayerInventory.IsTool(attackItem.Value))inventory.WearTool();
                return;
            }
            if (!pending)
            {
                if (inventory.TryDamageClaim(attackItem) || GetComponent<HouseBuilder>().TryDamageTarget(attackItem)) inventory.WearTool();
                return;
            }
            if (!pending.gameObject.activeInHierarchy || FindTarget() != pending) return;
            var node = pending;
            if (!node || node.Remaining <= 0) return;
            int capacity = inventory.FreeFor(node.Kind);
            if (capacity == 0) return;
            bool matching = (node.Kind == ResourceKind.Wood && inventory.Equipped == ResourceKind.StoneAxe) || ((node.Kind == ResourceKind.Stone || node.Kind == ResourceKind.IronOre) && inventory.Equipped == ResourceKind.StonePickaxe);
            bool food=node.Kind==ResourceKind.Berries||node.Kind==ResourceKind.DrinkingWater;
            int yield = food?1:matching ? 25 : node.Kind == ResourceKind.Stone ? (attackItem == ResourceKind.StoneAxe ? 5 : 2) : node.Kind == ResourceKind.IronOre ? (attackItem == ResourceKind.StoneAxe ? 3 : 1) : 10;
            int amount = node.Harvest(Mathf.Min(yield, capacity));
            inventory.Add(node.Kind, amount);
            if (!food && amount > 0 && attackItem.HasValue && PlayerInventory.IsTool(attackItem.Value)) inventory.WearTool();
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
