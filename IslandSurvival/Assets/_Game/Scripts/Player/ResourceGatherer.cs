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
        private void Awake() { view = GetComponentInChildren<Camera>(); inventory = GetComponent<PlayerInventory>(); toolView = GetComponent<ToolView>(); if (!toolView) toolView = gameObject.AddComponent<ToolView>(); if (!GetComponent<HouseBuilder>()) gameObject.AddComponent<HouseBuilder>(); if(!GetComponent<DropPersistence>())gameObject.AddComponent<DropPersistence>(); resourcePersistence=GetComponent<ResourcePersistence>(); if(!resourcePersistence)resourcePersistence=gameObject.AddComponent<ResourcePersistence>(); if(!GetComponent<IslandAtmosphere>())gameObject.AddComponent<IslandAtmosphere>(); if(!GetComponent<IslandGrass>())gameObject.AddComponent<IslandGrass>(); }
        private bool CanGather => inventory && inventory.LocalWorldReady &&
            resourcePersistence && resourcePersistence.Ready;

        private void Update()
        {
            if (!CanGather)
            {
                swinging = false;
                pending = target = null;
                return;
            }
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
            if (!CanGather) return;
            if(GamePause.Paused)return;
            if (GetComponent<HouseBuilder>().Active || inventory.IsOpen || swinging || Time.time < nextGather) return;
            var vitals=GetComponent<SurvivalVitals>();
            if(!vitals||!vitals.TrySpendMeleeStamina())return;
            pending = FindTarget(); attackItem = inventory.Equipped;
            swinging = true; impactAt = Time.time + .16f; nextGather = Time.time + .55f;
            toolView.Swing(.55f);
        }
        private void Impact()
        {
            swinging = false;
            var node = pending;
            pending = null;
            if (!CanGather || inventory.IsOpen || inventory.Equipped != attackItem || GetComponent<HouseBuilder>().Active) return;
            var network=GetComponent<SandboxNetwork>();
            if(view&&network&&network.TryMelee(new Ray(view.transform.position,view.transform.forward),attackItem))
            {
                if(attackItem.HasValue&&PlayerInventory.IsTool(attackItem.Value))inventory.WearTool();
                return;
            }
            if (!node)
            {
                if (inventory.TryDamageClaim(attackItem) || GetComponent<HouseBuilder>().TryDamageTarget(attackItem)) inventory.WearTool();
                return;
            }
            if (!node.gameObject.activeInHierarchy || node.Remaining <= 0 || FindTarget() != node) return;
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
#if UNITY_EDITOR
        internal void CheckBlockedImpact(PlayerInventory profile, ResourcePersistence resources, ResourceNode node)
        {
            inventory = profile;
            resourcePersistence = resources;
            int before = inventory.Count(node.Kind);
            int remaining = node.Remaining;
            pending = node;
            swinging = true;
            Impact();
            Gather();
            if (CanGather || swinging || pending || node.Remaining != remaining || inventory.Count(node.Kind) != before)
                throw new System.InvalidOperationException("Добыча без допуска острова");
        }
#endif
        private void OnGUI()
        {
            var safe=MobileControls.ToGuiSafeArea(Screen.safeArea.width>0f?Screen.safeArea:new Rect(0f,0f,Screen.width,Screen.height),Screen.height);
            if (!Application.isMobilePlatform)
                GUI.Label(MobileControls.FitRectToArea(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20),safe), "+");
            if (target && target.Remaining > 0)
                GUI.Box(MobileControls.FitRectToArea(new Rect(Screen.width / 2f - 110, Screen.height / 2f + 30, 220, 40),safe),
                    $"{ItemCatalog.Get(target.Kind).Name}: {target.Remaining} | Добывать");
        }
    }
}
