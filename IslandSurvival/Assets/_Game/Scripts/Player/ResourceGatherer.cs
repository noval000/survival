using IslandSurvival.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class ResourceGatherer : MonoBehaviour
    {
        private Camera view;
        private ResourceNode target;
        private Vector3 targetPoint, targetNormal;
        private float harvestAt = float.NegativeInfinity;
        private IslandAudio audioFeedback;
        private const float SwingInterval = .55f;
        private float nextGather, impactAt;
        internal bool GatherReady => CanGather;
        internal float CooldownRemaining => Mathf.Clamp01((nextGather - Time.time) / SwingInterval);
        private ResourceNode pending;
        private ResourceKind? attackItem;
        private ToolView toolView;
        private bool swinging;
        private PlayerInventory inventory;
        private ResourcePersistence resourcePersistence;
        // FindTarget runs every frame. Reuse query buffers and grow them only when a
        // dense scene fills one, avoiding truncated hit sets without routine allocations.
        private const int InitialHitBufferSize = 32;
        private const int MaximumHitBufferSize = 256;
        private RaycastHit[] rayHits = new RaycastHit[InitialHitBufferSize];
        private RaycastHit[] sphereHits = new RaycastHit[InitialHitBufferSize];
        private void Awake()
        {
            if (SandboxNetwork.Dedicated) { enabled = false; return; }
            view = GetComponentInChildren<Camera>(); inventory = GetComponent<PlayerInventory>(); toolView = GetComponent<ToolView>(); if (!toolView) toolView = gameObject.AddComponent<ToolView>(); if (!GetComponent<HouseBuilder>()) gameObject.AddComponent<HouseBuilder>(); if(!GetComponent<DropPersistence>())gameObject.AddComponent<DropPersistence>(); resourcePersistence=GetComponent<ResourcePersistence>(); if(!resourcePersistence)resourcePersistence=gameObject.AddComponent<ResourcePersistence>(); if(!GetComponent<IslandAtmosphere>())gameObject.AddComponent<IslandAtmosphere>(); if(!GetComponent<IslandGrass>())gameObject.AddComponent<IslandGrass>(); IslandLocations.BindPlayer(transform); }
        private bool CanGather => inventory && inventory.LocalWorldReady &&
            resourcePersistence && resourcePersistence.Ready;

        private void Update()
        {
            if (!CanGather)
            {
                swinging = false;
                pending = target = null;
                harvestAt = float.NegativeInfinity;
                return;
            }
            if (GamePause.Paused || SurvivalVitals.Waiting)
            {
                swinging=false;
                pending=target=null;
                harvestAt = float.NegativeInfinity;
                return;
            }
            if (inventory.IsOpen || inventory.GameplayMapOpen) harvestAt = float.NegativeInfinity;
            target = FindTarget();
            if (swinging && Time.time >= impactAt) Impact();
            if (!Application.isMobilePlatform && ((Keyboard.current != null && Keyboard.current.eKey.isPressed) || (!MobileControls.MousePreview && Mouse.current != null && Mouse.current.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked))) Gather();
        }
        private ResourceNode FindTarget()
        {
            if (!view) return null;
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (!TryRaycast(ray, ref rayHits, 4.5f, ~0, out int hitCount)) return null;
            SortHits(rayHits, hitCount);
            float limit=4.5f;
            for (int i = 0; i < hitCount; i++)
            {
                var hit = rayHits[i];
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if (node && node.Remaining > 0)
                {
                    targetPoint = hit.point;
                    targetNormal = hit.normal;
                    return node;
                }
                limit=hit.distance;
                break;
            }
            if (!TrySphereCast(ray, .25f, ref sphereHits, limit, ~0, out int candidateCount)) return null;
            SortHits(sphereHits, candidateCount);
            for (int i = 0; i < candidateCount; i++)
            {
                var hit = sphereHits[i];
                if(hit.collider.transform.IsChildOf(transform))continue;
                var node=hit.collider.GetComponentInParent<ResourceNode>();
                if (node && node.Remaining > 0)
                {
                    targetPoint = hit.point;
                    targetNormal = hit.normal;
                    return node;
                }
                if(!(hit.collider is TerrainCollider))break;
            }
            return null;
        }
        private static bool TryRaycast(Ray ray, ref RaycastHit[] hits, float distance, int layerMask,
            out int hitCount)
        {
            while (true)
            {
                hitCount = Physics.RaycastNonAlloc(ray, hits, distance, layerMask,
                    QueryTriggerInteraction.Ignore);
                if (hitCount < hits.Length) return true;
                if (hits.Length >= MaximumHitBufferSize) return false;
                System.Array.Resize(ref hits, Mathf.Min(hits.Length * 2, MaximumHitBufferSize));
            }
        }
        private static bool TrySphereCast(Ray ray, float radius, ref RaycastHit[] hits, float distance,
            int layerMask, out int hitCount)
        {
            while (true)
            {
                hitCount = Physics.SphereCastNonAlloc(ray, radius, hits, distance, layerMask,
                    QueryTriggerInteraction.Ignore);
                if (hitCount < hits.Length) return true;
                if (hits.Length >= MaximumHitBufferSize) return false;
                System.Array.Resize(ref hits, Mathf.Min(hits.Length * 2, MaximumHitBufferSize));
            }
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
        internal static void CheckHitBufferGrowth()
        {
            const int colliderCount = InitialHitBufferSize + 8;
            var origin = new Vector3(12000f, 12000f, 12000f);
            var objects = new GameObject[colliderCount];
            var hits = new RaycastHit[InitialHitBufferSize];
            var sphereHits = new RaycastHit[InitialHitBufferSize];
            try
            {
                for (int i = 0; i < colliderCount; i++)
                {
                    objects[i] = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    objects[i].transform.position = origin + Vector3.forward * (1.5f + i * .08f);
                    objects[i].transform.localScale = Vector3.one * .04f;
                }
                Physics.SyncTransforms();
                bool complete = TryRaycast(new Ray(origin, Vector3.forward), ref hits, 5f, ~0,
                    out int count);
                SortHits(hits, count);
                if (!complete || count != colliderCount || hits.Length <= InitialHitBufferSize ||
                    hits[0].collider != objects[0].GetComponent<Collider>())
                    throw new System.InvalidOperationException("Запрос добычи не расширяет буфер при плотном расположении коллайдеров");
                for (int i = 1; i < count; i++)
                    if (hits[i - 1].distance > hits[i].distance)
                        throw new System.InvalidOperationException("Расширенный буфер добычи не отсортирован по расстоянию");

                bool sphereComplete = TrySphereCast(new Ray(origin, Vector3.forward), .25f,
                    ref sphereHits, 5f, ~0, out int sphereCount);
                SortHits(sphereHits, sphereCount);
                if (!sphereComplete || sphereCount != colliderCount ||
                    sphereHits.Length <= InitialHitBufferSize ||
                    sphereHits[0].collider != objects[0].GetComponent<Collider>())
                    throw new System.InvalidOperationException("Запрос добычи не расширяет буфер SphereCast при плотном расположении коллайдеров");
            }
            finally
            {
                for (int i = 0; i < objects.Length; i++)
                    if (objects[i]) Object.DestroyImmediate(objects[i]);
            }
        }
        internal static void CheckMaximumHitBufferBoundary()
        {
            var origin = new Vector3(14000f, 14000f, 14000f);
            var objects = new GameObject[MaximumHitBufferSize + 1];
            var hits = new RaycastHit[InitialHitBufferSize];
            try
            {
                for (int i = 0; i < objects.Length; i++)
                {
                    objects[i] = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    objects[i].transform.position = origin + Vector3.forward * (1.5f + i * .008f);
                    objects[i].transform.localScale = Vector3.one * .004f;
                }
                Physics.SyncTransforms();
                bool complete = TryRaycast(new Ray(origin, Vector3.forward), ref hits, 5f, ~0,
                    out int count);
                if (complete || count != MaximumHitBufferSize || hits.Length != MaximumHitBufferSize)
                    throw new System.InvalidOperationException("Переполненный максимальный буфер добычи не блокирует неоднозначный результат");

                var sphereHits = new RaycastHit[InitialHitBufferSize];
                bool sphereComplete = TrySphereCast(new Ray(origin, Vector3.forward), .25f,
                    ref sphereHits, 5f, ~0, out int sphereCount);
                if (sphereComplete || sphereCount != MaximumHitBufferSize ||
                    sphereHits.Length != MaximumHitBufferSize)
                    throw new System.InvalidOperationException("Переполненный максимальный буфер SphereCast не блокирует неоднозначный результат");
            }
            finally
            {
                for (int i = 0; i < objects.Length; i++)
                    if (objects[i]) Object.DestroyImmediate(objects[i]);
            }
        }
        internal static void CheckGatheringYields()
        {
            CheckYield(ResourceKind.Wood, null, 10);
            CheckYield(ResourceKind.Wood, ResourceKind.StoneAxe, 25);
            CheckYield(ResourceKind.Wood, ResourceKind.StonePickaxe, 10);
            CheckYield(ResourceKind.Stone, null, 2);
            CheckYield(ResourceKind.Stone, ResourceKind.StoneAxe, 5);
            CheckYield(ResourceKind.Stone, ResourceKind.StonePickaxe, 25);
            CheckYield(ResourceKind.IronOre, null, 1);
            CheckYield(ResourceKind.IronOre, ResourceKind.StoneAxe, 3);
            CheckYield(ResourceKind.IronOre, ResourceKind.StonePickaxe, 25);
            CheckYield(ResourceKind.Berries, null, 1);
            CheckYield(ResourceKind.DrinkingWater, ResourceKind.StoneAxe, 1);
            CheckYield(ResourceKind.WoodenStorage, null, 10);
        }
        private static void CheckYield(ResourceKind kind, ResourceKind? equipped, int expected)
        {
            if (YieldFor(kind, equipped) != expected)
                throw new System.InvalidOperationException("Некорректная добыча: " + kind + " / " + equipped);
        }
#endif
        // Natural-material yield per kind and equipped tool, shared by Impact
        // and the R23 contract check (food is always 1, a matched tool gives 25,
        // an axe gives a partial stone/iron yield and a pickaxe is required for
        // the full 25 on rock/ore).
        internal static int YieldFor(ResourceKind kind, ResourceKind? equipped)
        {
            bool food = kind == ResourceKind.Berries || kind == ResourceKind.DrinkingWater;
            bool matching = (kind == ResourceKind.Wood && equipped == ResourceKind.StoneAxe) ||
                ((kind == ResourceKind.Stone || kind == ResourceKind.IronOre) && equipped == ResourceKind.StonePickaxe);
            if (food) return 1;
            if (matching) return 25;
            if (kind == ResourceKind.Stone) return equipped == ResourceKind.StoneAxe ? 5 : 2;
            if (kind == ResourceKind.IronOre) return equipped == ResourceKind.StoneAxe ? 3 : 1;
            return 10;
        }
        public void Gather()
        {
            if (!CanGather) return;
            if(GamePause.Paused || SurvivalVitals.Waiting)return;
            if (GetComponent<HouseBuilder>().Active || inventory.StationPlacementActive || inventory.IsOpen || swinging || Time.time < nextGather) return;
            var vitals=GetComponent<SurvivalVitals>();
            if(!vitals||!vitals.TrySpendMeleeStamina())return;
            pending = FindTarget(); attackItem = inventory.Equipped;
            swinging = true; impactAt = Time.time + .16f; nextGather = Time.time + SwingInterval;
            toolView.Swing(SwingInterval);
            if (!audioFeedback) audioFeedback = GetComponent<IslandAudio>();
            if (audioFeedback) audioFeedback.PlaySwing();
        }
        private void Impact()
        {
            swinging = false;
            var node = pending;
            pending = null;
            if (!CanGather || inventory.IsOpen || inventory.StationPlacementActive || inventory.Equipped != attackItem || GetComponent<HouseBuilder>().Active) return;
            var network=GetComponent<SandboxNetwork>();
            if (view && FieldSite.Strike(new Ray(view.transform.position,view.transform.forward),attackItem))
            {
                if (attackItem.HasValue && PlayerInventory.IsTool(attackItem.Value)) inventory.WearTool();
                return;
            }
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
            Vector3 contact = targetPoint;
            Vector3 normal = targetNormal;
            int capacity = inventory.FreeFor(node.Kind);
            if (capacity == 0) return;
            bool food=node.Kind==ResourceKind.Berries||node.Kind==ResourceKind.DrinkingWater;
            int yield = YieldFor(node.Kind, attackItem);
            // Clamp to the remaining stock so small loot grants (R25) and nearly
            // depleted sources can still be fully harvested in one hit.
            int amount = Mathf.Min(yield, capacity, node.Remaining);
            if (SandboxNetwork.RequestedMode == 0)
            {
                if (!resourcePersistence.TryCommitLocalHarvest(node, amount, inventory)) return;
            }
            else
            {
                int harvested = node.Harvest(amount);
                if (harvested != amount || inventory.Add(node.Kind, harvested) != harvested) return;
            }
            if (!food && amount > 0 && attackItem.HasValue && PlayerInventory.IsTool(attackItem.Value)) inventory.WearTool();
            target = FindTarget();
            RaidEffects.Harvest(contact, normal, node.Kind);
            harvestAt = Time.unscaledTime;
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
            if (SurvivalVitals.Waiting) return;
            if (Event.current.type != EventType.Repaint || GamePause.Paused || !view || !CanGather ||
                inventory.IsOpen || inventory.GameplayMapOpen) return;
            var network = GetComponent<SandboxNetwork>();
            if (network && network.GameplayMapOpen) return;
            var builder = GetComponent<HouseBuilder>();
            if (builder && builder.IsPickerOpen) return;
            using var theme = IslandTheme.UseGuiSkin();
            var hud = GameplayHudLayout.Current;
            // Gather ray follows the camera's forward direction. Keep the reticle at
            // its actual projection centre, even when the safe area is asymmetric.
            Vector2 center = view.pixelRect.center;
            center.y = Screen.height - center.y;
            bool placing = (builder && builder.Active) || inventory.StationPlacementActive;
            bool resource = !placing && target && target.Remaining > 0;
            float gap = Mathf.Max(2f, hud.Unit * .006f);
            float length = Mathf.Max(3f, hud.Unit * .012f);
            float reticle = (gap + length) * 2.56f;
            float pulse = 1f - IslandMotion.Ease((Time.unscaledTime - harvestAt) / .24f);
            reticle *= 1f + .25f * pulse;
            HudArtwork.Reticle(new Rect(center.x - reticle * .5f, center.y - reticle * .5f, reticle, reticle), resource || pulse > 0f);
            if (placing) return;
            if (!resource)
            {
                var near = IslandLocations.Nearest(transform.position, IslandLocations.DiscoveryRadius);
                if (near)
                {
                    float locationWidth = Mathf.Min(hud.Safe.width * .32f, hud.Unit * .48f);
                    var locationHint = MobileControls.FitRectToArea(new Rect(center.x - locationWidth * .5f,
                        center.y + gap + length + hud.Gap, locationWidth, hud.Unit * .077f), hud.Safe);
                    HudArtwork.TargetHint(locationHint, near.DisplayName,
                        near.Discovered ? "Исследовано" : "Неизведанное место • Подойдите");
                }
                return;
            }
            float width = Mathf.Min(hud.Safe.width * .32f, hud.Unit * .48f);
            var hint = MobileControls.FitRectToArea(new Rect(center.x - width * .5f,
                center.y + gap + length + hud.Gap, width, hud.Unit * .077f), hud.Safe);
            HudArtwork.TargetHint(hint, ItemCatalog.Get(target.Kind).Name,
                "Осталось: " + target.Remaining + (inventory.UsesTouchHud ? " • Удар" : " • Добывать [E]"));
        }

    }
}
