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
        // FindTarget runs every frame. Reuse bounded query buffers instead of allocating
        // RaycastAll/SphereCastAll result arrays on mobile devices.
        private readonly RaycastHit[] rayHits = new RaycastHit[32];
        private readonly RaycastHit[] sphereHits = new RaycastHit[32];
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
            int hitCount = Physics.RaycastNonAlloc(ray, rayHits, 4.5f, ~0, QueryTriggerInteraction.Ignore);
            SortHits(rayHits, hitCount);
            float limit=4.5f;
            for (int i = 0; i < hitCount; i++)
            {
                var hit = rayHits[i];
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if(node&&node.Remaining>0)return node;
                limit=hit.distance;
                break;
            }
            int candidateCount = Physics.SphereCastNonAlloc(ray, .25f, sphereHits, limit, ~0,
                QueryTriggerInteraction.Ignore);
            SortHits(sphereHits, candidateCount);
            for (int i = 0; i < candidateCount; i++)
            {
                var hit = sphereHits[i];
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if(node&&node.Remaining>0)return node;
                if(!(hit.collider is TerrainCollider))break;
            }
            return null;
        }
        private static void SortHits(RaycastHit[] hits, int count)
        {
            // The buffers are small and bounded; insertion sort avoids comparer/delegate
            // allocations while preserving the nearest-hit ordering used by the old queries.
            for (int i = 1; i < count; i++)
            {
                RaycastHit value = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > value.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = value;
            }
        }
#if UNITY_EDITOR
        internal static void CheckHitOrdering()
        {
            var origin = new Vector3(10000f, 10000f, 10000f);
            var near = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var far = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                near.transform.position = origin + Vector3.forward * 2f;
                far.transform.position = origin + Vector3.forward * 4f;
                Physics.SyncTransforms();
                var hits = new RaycastHit[4];
                int count = Physics.RaycastNonAlloc(new Ray(origin, Vector3.forward), hits, 5f,
                    ~0, QueryTriggerInteraction.Ignore);
                SortHits(hits, count);
                if (count != 2 || hits[0].distance >= hits[1].distance ||
                    hits[0].collider != near.GetComponent<Collider>() ||
                    hits[1].collider != far.GetComponent<Collider>())
                    throw new System.InvalidOperationException("Добыча не сортирует попадания по расстоянию");
            }
            finally
            {
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(far);
            }
        }
#endif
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
