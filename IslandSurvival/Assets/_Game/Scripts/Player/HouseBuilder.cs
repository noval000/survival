using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class HouseBuilder : MonoBehaviour
    {
        private enum Piece { Foundation, Wall, Doorway, Door, Roof }
        private static readonly int[] Costs = { 50, 30, 35, 25, 40 };
        private static readonly string[] Names = { "Фундамент", "Стена", "Проём", "Дверь", "Крыша" };
        private sealed class Placed
        {
            public Piece Kind;
            public Vector3 Position;
            public int Rotation;
            public Transform Root;
            // Cached because raid damage visits every placed piece; querying all
            // child colliders there allocates a fresh array on each explosion.
            public Collider[] Colliders;
            public int Tier = 1;
            public int Health = 250;
            public float DecayFraction;
        }
        private static readonly int[] MaxHealth = { 50, 250, 500, 1000, 2000 };
        private static readonly string[] TierNames = { "Ветки", "Дерево", "Камень", "Металл", "Железобетон" };
        // R28 placement geometry: foundations snap on a 3 m grid, walls and
        // doorways sit on a foundation edge 1.5 m out and 0.4 m up, roofs float
        // 3.1 m above their foundation, and a new foundation may not come closer
        // than 2.95 m to an existing one. Shared by the runtime and the
        // deterministic contract check.
        internal const float FoundationSpacing = 3f;
        internal const float FoundationOverlapTolerance = 2.95f;
        internal const float WallEdgeOffset = 1.5f;
        internal const float WallEdgeHeight = .4f;
        internal const float RoofHeightOffset = 3.1f;
        private Material twig, stone, metal, concrete;
        private bool maintenance;
        private Rect MaintenanceRect => GameplayHudLayout.Current.Tab(HudTab.Maintenance);
        private bool CanEdit => buildingsReady && inventory && inventory.LocalWorldReady;
        private bool HammerSelected => inventory && inventory.Equipped == ResourceKind.BuildingHammer;
        internal bool UsesCompactVitals => CanEdit && (Active || HammerSelected);
        private ConstructionHudLayout BuildHud => new ConstructionHudLayout(GameplayHudLayout.Current);
        private int lastBuildTouchFrame = -1;
        private Placed demolitionTarget;
        private float demolitionUntil;
        private Placed HammerTarget()
        {
            if (!inventory || inventory.IsOpen || !view) return null;
            var hits = Physics.RaycastAll(view.transform.position, view.transform.forward, 4f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                foreach (var p in placed)
                    if (p.Root && hit.collider.transform.IsChildOf(p.Root)) return p;
                break;
            }
            return null;
        }
        private readonly Dictionary<int, Dictionary<Material,Mesh>> visualCache = new Dictionary<int, Dictionary<Material,Mesh>>();
        private Mesh cubeMesh;
        private void ApplyTier(Placed p)
        {
            // Tier visuals contain renderers only; colliders remain on the
            // original structural root, so a tier rebuild does not invalidate
            // the cached physics geometry.
            foreach(var renderer in p.Root.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer.transform.parent != p.Root) continue;
                renderer.enabled=false;
            }
            var previous=p.Root.Find("TierVisual");
            if(previous){previous.gameObject.SetActive(false);Destroy(previous.gameObject);}
            var visual=new GameObject("TierVisual").transform;
            visual.SetParent(p.Root,false);
            int key=(int)p.Kind*5+p.Tier;
            if(visualCache.TryGetValue(key,out var cached))
            {
                AttachVisual(visual,cached);
                return;
            }
            if(!cubeMesh)
            {
                var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh=sample.GetComponent<MeshFilter>().sharedMesh;
                sample.SetActive(false);Destroy(sample);
            }
            var groups=new Dictionary<Material,List<CombineInstance>>();
            Material surface=p.Tier==0?twig:p.Tier==1?timber:p.Tier==2?stone:p.Tier==3?metal:concrete;
            void Part(Vector3 pos,Vector3 size,Material mat,float angle=0)
            {
                if(!groups.TryGetValue(mat,out var parts))groups.Add(mat,parts=new List<CombineInstance>());
                parts.Add(new CombineInstance { mesh=cubeMesh, transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,0,angle),size) });
            }
            bool flat=p.Kind==Piece.Foundation||p.Kind==Piece.Roof;
            bool door=p.Kind==Piece.Door;
            bool opening=p.Kind==Piece.Doorway;
            float width=door?1.2f:3f,height=door?2.04f:2.7f;
            if(flat)
            {
                float y=p.Kind==Piece.Foundation?.32f:0;
                int n=p.Tier==0?16:p.Tier==1?10:p.Tier==2?6:p.Tier==3?8:3;
                for(int i=0;i<n;i++)Part(new Vector3(-1.5f+(i+.5f)*3/n,y,0),new Vector3(3f/n-.012f,.16f,3),surface);
                for(int i=-1;i<=1;i++)Part(new Vector3(0,y-.20f,i*1.3f),new Vector3(3,.24f,.18f),p.Tier<2?trim:surface);
                if(p.Kind==Piece.Foundation)for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)Part(new Vector3(x*1.3f,-.65f,z*1.3f),new Vector3(.22f,1.6f,.22f),surface);
            }
            else
            {
                int columns=p.Tier==0?18:p.Tier==1?10:p.Tier==2?6:p.Tier==3?12:3;
                int rows=p.Tier==2?9:p.Tier==4?3:1;
                // Keep the doorway clear across every material tier.
                void Section(float left,float right,float bottom,float top)
                {
                    int count = p.Tier==2 ? Mathf.Max(1,Mathf.RoundToInt((right-left)/.5f)) : columns;
                    int courses = p.Tier==2 ? Mathf.Max(1,Mathf.RoundToInt((top-bottom)/.30f)) : rows;
                    float w=(right-left)/count,h=(top-bottom)/courses;
                    for(int row=0;row<courses;row++)
                    {
                        bool stagger=p.Tier==2 && (row&1)==1;
                        for(int col=0;col<count+(stagger?1:0);col++)
                        {
                            float start=left+(col-(stagger?.5f:0f))*w;
                            float x0=Mathf.Max(start,left),x1=Mathf.Min(start+w,right);
                            float depth=p.Tier==0?.09f:p.Tier==2?.20f:p.Tier==4?.222f:.14f;
                            float relief=p.Tier<3 ? .012f*Mathf.Sin(5.2f*col+2.6f*row) : 0f;
                            Part(new Vector3((x0+x1)*.5f,bottom+(row+.5f)*h,0),
                                new Vector3(Mathf.Max(.015f,x1-x0-.009f),Mathf.Max(.015f,h-.009f),depth+relief),surface);
                        }
                    }
                }
                if(opening){Section(-1.5f,-.6f,0,height);Section(.6f,1.5f,0,height);Section(-.6f,.6f,2.1f,height);}
                else Section(-width/2,width/2,0,height);
                Material frame=p.Tier<2?trim:surface;
                for(int sign=-1;sign<=1;sign+=2)Part(new Vector3(sign*(width/2-.07f),height/2,0),new Vector3(.14f,height,.24f),frame);
                Part(new Vector3(0,height-.07f,0),new Vector3(width,.14f,.24f),frame);
                if(!opening)
                {
                    if(p.Tier==0||p.Tier==1){Part(new Vector3(0,height*.25f,.10f),new Vector3(width,.09f,.08f),frame);Part(new Vector3(0,height*.75f,.10f),new Vector3(width,.09f,.08f),frame);}
                    if(p.Tier==3)for(int i=0;i<5;i++)Part(new Vector3(0,height*(i+1)/6,.10f),new Vector3(width,.045f,.06f),frame);
                }
                if(door)
                {
                    // Hinge plates and latch move with the door, never with the doorway.
                    for(int side=-1;side<=1;side+=2)
                    {
                        for(int i=0;i<2;i++)
                        {
                            float y=i==0?.39f:1.60f;
                            Part(new Vector3(-.44f,y,side*.15f),new Vector3(.32f,.074f,.026f),metal);
                            Part(new Vector3(-.56f,y,side*.155f),new Vector3(.065f,.196f,.055f),metal);
                        }
                        Part(new Vector3(.44f,1.05f,side*.132f),new Vector3(.13f,.24f,.043f),metal);
                        Part(new Vector3(.44f,1.05f,side*.173f),new Vector3(.046f,.046f,.081f),metal);
                        Part(new Vector3(.37f,1.05f,side*.202f),new Vector3(.18f,.035f,.04f),metal);
                    }
                }
            }
            var meshes=new Dictionary<Material,Mesh>();
            foreach(var group in groups)
            {
                var mesh=new Mesh { name="Building "+key };
                mesh.CombineMeshes(group.Value.ToArray(),true,true);
                BuildingMaterials.Project(mesh, group.Value, cubeMesh,
                    group.Key==timber || group.Key==twig || group.Key==trim);
                mesh.RecalculateBounds();
                meshes.Add(group.Key,mesh);
            }
            visualCache.Add(key,meshes);
            AttachVisual(visual,meshes);
        }
        private static void AttachVisual(Transform root,Dictionary<Material,Mesh> meshes)
        {
            foreach(var pair in meshes)
            {
                var obj=new GameObject("Surface");
                obj.transform.SetParent(root,false);
                obj.AddComponent<MeshFilter>().sharedMesh=pair.Value;
                obj.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
        private void HammerAction(int action)
        {
            if (!CanEdit || !HammerSelected) return;
            var p = HammerTarget();
            if (p == null || !inventory.CanBuildAt(p.Position)) return;
            if (action == 0)
            {
                if (p.Tier >= 4) return;
                int cost = Costs[(int)p.Kind] * 2;
                if (p.Tier == 3) { if (!inventory.SpendConcreteMaterials(cost, cost)) return; }
                else if (!inventory.SpendBuildingMaterial(p.Tier == 0 ? ResourceKind.Wood : p.Tier == 1 ? ResourceKind.Stone : ResourceKind.Metal, cost)) return;
                p.Tier++;
                p.Health = MaxHealth[p.Tier];
                p.DecayFraction = 0;
                ApplyTier(p);
            }
            else if (action == 1)
            {
                int missing = MaxHealth[p.Tier] - p.Health;
                if (missing <= 0) return;
                int cost = Mathf.Max(1, Mathf.CeilToInt(Costs[(int)p.Kind] * missing / (float)MaxHealth[p.Tier]));
                if (p.Tier == 4) { if (!inventory.SpendConcreteMaterials(cost, cost)) return; }
                else if (!inventory.SpendBuildingMaterial(p.Tier == 3 ? ResourceKind.Metal : p.Tier == 2 ? ResourceKind.Stone : ResourceKind.Wood, cost)) return;
                p.Health = MaxHealth[p.Tier];
            }
            else
            {
                if (demolitionTarget != p || Time.unscaledTime > demolitionUntil)
                { demolitionTarget = p; demolitionUntil = Time.unscaledTime + 3f; return; }
                demolitionTarget = null;
                if (SandboxNetwork.RequestedMode == 1 && p.Kind == Piece.Door)
                    GetComponent<SandboxNetwork>()?.RecordHostDoorDemolition(p.Position, p.Rotation);
                if (SandboxNetwork.RequestedMode == 2 && p.Kind == Piece.Door)
                {
                    var network = GetComponent<SandboxNetwork>();
                    if (network) network.RequestDoorDemolition(
                        SandboxNetwork.BuildingKey((int)p.Kind, p.Rotation, p.Position));
                    return;
                }
                RemovePiece(p);
                CollapseUnsupported();
            }
            inventory.WearTool();
            SaveBuildings();
        }
        public bool TryGetClaimFoundation(Vector3 point, out Vector3 foundation)
        {
            foreach (var p in placed)
            {
                if (p.Kind != Piece.Foundation || !p.Root) continue;
                var d = point - p.Position;
                if (Mathf.Abs(d.x) <= 1.25f && Mathf.Abs(d.z) <= 1.25f && Mathf.Abs(d.y - .4f) <= .15f)
                { foundation = p.Position; return true; }
            }
            foundation = default;
            return false;
        }
        public bool ConnectedFoundations(Vector3 first, Vector3 second)
        {
            var queue = new Queue<Vector3>();
            var visited = new HashSet<Vector3>();
            queue.Enqueue(first); visited.Add(first);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (Vector3.Distance(current, second) < .15f) return true;
                foreach (var p in placed)
                {
                    if (p.Kind != Piece.Foundation || !p.Root || visited.Contains(p.Position)) continue;
                    var d = p.Position - current;
                    if (Mathf.Abs(d.y) < .15f && ((Mathf.Abs(Mathf.Abs(d.x)-FoundationSpacing)<.15f && Mathf.Abs(d.z)<.15f) || (Mathf.Abs(Mathf.Abs(d.z)-FoundationSpacing)<.15f && Mathf.Abs(d.x)<.15f)))
                    { visited.Add(p.Position); queue.Enqueue(p.Position); }
                }
            }
            return false;
        }
        // Daily upkeep is expressed in resource units, including fractional units.
        public bool IsInClaimTerritory(Vector3 corePosition, Vector3 point)
        {
            if (!TryGetClaimFoundation(corePosition, out var origin)) return false;
            foreach (var p in placed)
            {
                if (p.Kind != Piece.Foundation || !p.Root) continue;
                var d = point - p.Position;
                if (Mathf.Abs(d.x) > 4.5f || Mathf.Abs(d.z) > 4.5f || d.y < -2f || d.y > 8f) continue;
                if (ConnectedFoundations(origin, p.Position)) return true;
            }
            return false;
        }
        private List<Placed> ClaimMembers(Vector3 corePosition)
        {
            if (!TryGetClaimFoundation(corePosition, out var origin)) return new List<Placed>();
            var foundations = new List<Vector3>();
            foreach (var p in placed)
                if (p.Kind == Piece.Foundation && p.Root && ConnectedFoundations(origin, p.Position))
                    foundations.Add(p.Position);
            var members = new List<Placed>();
            foreach (var p in placed)
            {
                if (!p.Root) continue;
                foreach (var f in foundations)
                {
                    var d = p.Position - f;
                    bool belongs;
                    if (p.Kind == Piece.Foundation) belongs = d.sqrMagnitude < .0225f;
                    else if (p.Kind == Piece.Roof)
                        belongs = Mathf.Abs(d.y - RoofHeightOffset) < .15f && Mathf.Abs(d.x) < .15f && Mathf.Abs(d.z) < .15f;
                    else
                        belongs = Mathf.Abs(d.y - WallEdgeHeight) < .15f &&
                            ((Mathf.Abs(Mathf.Abs(d.x)-WallEdgeOffset)<.15f && Mathf.Abs(d.z)<.15f) ||
                             (Mathf.Abs(Mathf.Abs(d.z)-WallEdgeOffset)<.15f && Mathf.Abs(d.x)<.15f));
                    if (belongs) { members.Add(p); break; }
                }
            }
            return members;
        }
        public bool TryCalculateUpkeep(Vector3 corePosition, out int pieces, out float wood, out float stoneCost, out float metalCost)
        {
            pieces = 0; wood = 0; stoneCost = 0; metalCost = 0;
            var members = ClaimMembers(corePosition);
            if (members.Count == 0) return false;
            // Stable ordering prevents rates changing after a save/reload.
            members.Sort((a,b) => {
                int cmp = a.Position.x.CompareTo(b.Position.x);
                if (cmp == 0) cmp = a.Position.z.CompareTo(b.Position.z);
                if (cmp == 0) cmp = a.Position.y.CompareTo(b.Position.y);
                if (cmp == 0) cmp = a.Kind.CompareTo(b.Kind);
                return cmp == 0 ? a.Rotation.CompareTo(b.Rotation) : cmp;
            });
            foreach (var p in members)
            {
                pieces++;
                float cost = Costs[(int)p.Kind] * UpkeepTierFactor(p.Tier) * UpkeepRateForPieces(pieces);
                UpkeepMaterialForTier(p.Tier, cost, out float w, out float s, out float m);
                wood += w; stoneCost += s; metalCost += m;
            }
            return true;
        }

        // R28 maintenance contract: the progressive upkeep rate, the tier factor
        // (higher tiers cost double), the per-tier resource assignment and the
        // decay durations are shared by the runtime and the deterministic check.
        internal static float UpkeepRateForPieces(int pieces) =>
            pieces <= 20 ? .05f : pieces <= 50 ? .10f : pieces <= 100 ? .15f : pieces <= 200 ? .20f : .30f;
        internal static float UpkeepTierFactor(int tier) => tier == 0 ? 1f : 2f;
        internal static void UpkeepMaterialForTier(int tier, float cost, out float wood, out float stone, out float metal)
        {
            wood = 0; stone = 0; metal = 0;
            if (tier == 4) { stone = cost; metal = cost; }
            else if (tier == 3) metal = cost;
            else if (tier == 2) stone = cost;
            else wood = cost;
        }
        internal static float DecayDurationSeconds(int tier) =>
            tier == 0 ? 10800f : tier == 1 ? 86400f : tier == 2 ? 172800f : tier == 3 ? 259200f : 345600f;

        public void TickClaimDecay(Vector3 corePosition, bool woodMissing, bool stoneMissing, bool metalMissing, float seconds)
        {
            if (SandboxNetwork.RequestedMode != 0 || !CanEdit) return;
            bool destroyed = false;
            foreach (var p in ClaimMembers(corePosition))
            {
                if (p.Tier == 4 ? !(stoneMissing || metalMissing) : p.Tier == 3 ? !metalMissing : p.Tier == 2 ? !stoneMissing : !woodMissing) continue;
                float duration = DecayDurationSeconds(p.Tier);
                p.DecayFraction += MaxHealth[p.Tier] * seconds / duration;
                int damage = Mathf.FloorToInt(p.DecayFraction);
                if (damage <= 0) continue;
                p.DecayFraction -= damage;
                p.Health = Mathf.Max(0, p.Health - damage);
                if (p.Health == 0) { RemovePiece(p); destroyed = true; }
            }
            if (destroyed) CollapseUnsupported();
            // The caller persists this mutation together with the claim storage.
        }
        private void RemovePiece(Placed p)
        {
            placed.Remove(p);
            if (p.Root) inventory.ForgetLock(p.Root.gameObject);
            if (!p.Root) return;
            p.Root.gameObject.SetActive(false);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(p.Root.gameObject);
                return;
            }
#endif
            Destroy(p.Root.gameObject);
        }
        private bool Supported(Placed p)
        {
            if (p.Kind == Piece.Foundation) return true;
            foreach (var support in placed)
            {
                if (support == p || !support.Root) continue;
                if (p.Kind == Piece.Door)
                {
                    if (support.Kind == Piece.Doorway && Vector3.Distance(p.Position, support.Position) < .15f && p.Rotation == support.Rotation) return true;
                    continue;
                }
                if (support.Kind != Piece.Foundation) continue;
                var delta = p.Position - support.Position;
                if (p.Kind == Piece.Roof)
                {
                    if (Mathf.Abs(delta.y - RoofHeightOffset) < .15f && Mathf.Abs(delta.x) < .15f && Mathf.Abs(delta.z) < .15f) return true;
                }
                else if (Mathf.Abs(delta.y - WallEdgeHeight) < .15f &&
                    ((Mathf.Abs(Mathf.Abs(delta.x) - WallEdgeOffset) < .15f && Mathf.Abs(delta.z) < .15f) ||
                     (Mathf.Abs(Mathf.Abs(delta.z) - WallEdgeOffset) < .15f && Mathf.Abs(delta.x) < .15f))) return true;
            }
            return false;
        }
        private void CollapseUnsupported()
        {
            bool changed;
            do
            {
                changed = false;
                for (int i = placed.Count - 1; i >= 0; i--)
                    if (!Supported(placed[i])) { RemovePiece(placed[i]); changed = true; }
            } while (changed);
            inventory.RemoveUnsupportedClaims();
        }

        private static float ClosestColliderDistance(Collider[] colliders, Vector3 center)
        {
            float distance = float.PositiveInfinity;
            if (colliders == null) return distance;
            for (int i = 0; i < colliders.Length; i++)
            {
                var collider = colliders[i];
                if (collider && collider.enabled)
                    distance = Mathf.Min(distance, Vector3.Distance(center, collider.ClosestPoint(center)));
            }
            return distance;
        }

        private static Collider[] GetPieceColliders(Transform root) =>
            root ? root.GetComponentsInChildren<Collider>() : System.Array.Empty<Collider>();

        internal static float ClosestColliderDistanceForCheck(Collider[] colliders, Vector3 center) =>
            ClosestColliderDistance(colliders, center);
        internal static Collider[] PieceCollidersForCheck(Transform root) => GetPieceColliders(root);

        internal string StageClaimDecay(Vector3 corePosition, bool woodMissing, bool stoneMissing, bool metalMissing, float seconds)
        {
            if (SandboxNetwork.RequestedMode != 0 || !CanEdit || !Startup.CanWrite) return null;
            var before = NetworkBuildings();
            if (!IsValidBuildingSnapshot(before)) return null;
            var backup = before;
            TickClaimDecay(corePosition, woodMissing, stoneMissing, metalMissing, seconds);
            var after = NetworkBuildings();
            if (!IsValidBuildingSnapshot(after)) { RestoreClaimDecaySnapshot(backup); return null; }
            RestoreClaimDecaySnapshot(backup);
            return after;
        }
        internal bool RollbackClaimDecaySnapshot(string snapshot)
        {
            if (!IsValidBuildingSnapshot(snapshot)) return false;
            return RestoreClaimDecaySnapshot(snapshot) && TrySaveBuildings();
        }
        internal bool ApplyClaimDecaySnapshot(string snapshot)
        {
            if (!IsValidBuildingSnapshot(snapshot) || !ApplyNetworkBuildings(snapshot, false)) return false;
            return TrySaveBuildings();
        }
        internal bool RestoreClaimDecaySnapshot(string snapshot) =>
            IsValidBuildingSnapshot(snapshot) && ApplyNetworkBuildings(snapshot, false);
        // Ordinary tools cannot damage structural pieces. Raid damage is reserved for the future explosive system.
        public bool TryRaidCharge(bool heavy)
        {
            if(!buildingsReady||!view||GamePause.Paused||Active)return false;
            if(!heavy)
            {
                var origin=view.transform.position+view.transform.forward*.7f;
                RaidProjectile.Launch(this,origin,view.transform.forward*10f+Vector3.up*2f,false);
                return true;
            }
            var hits=Physics.RaycastAll(view.transform.position,view.transform.forward,4f,~0,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform))continue;
                foreach(var p in placed)
                    if(p.Root&&hit.collider.transform.IsChildOf(p.Root))
                    {
                        RaidProjectile.Launch(this,hit.point+hit.normal*.08f,Vector3.zero,true);
                        return true;
                    }
                return false;
            }
            return false;
        }
        public bool DetonateRaid(Vector3 center,bool heavy,bool damagePlayer = true)
        {
            if(!buildingsReady)return false;
            string before = NetworkBuildings();
            if (!IsValidBuildingSnapshot(before)) return false;
            float radius=heavy?3f:2f;
            int damage=heavy?650:180;
            bool destroyed=false;
            for (int i = placed.Count - 1; i >= 0; i--)
            {
                var p = placed[i];
                if(!p.Root)continue;
                if (p.Colliders == null) p.Colliders = GetPieceColliders(p.Root);
                float distance=ClosestColliderDistance(p.Colliders, center);
                if(distance>=radius)continue;
                p.Health=Mathf.Max(0,p.Health-Mathf.CeilToInt(damage*(1-distance/radius)));
                if(p.Health==0){RemovePiece(p);destroyed=true;}
            }
            if(destroyed)CollapseUnsupported();
            if (!TrySaveBuildings())
            {
                if (!ApplyNetworkBuildings(before, false))
                    Debug.LogError("Не удалось восстановить постройки после отказа сохранения взрыва");
                return false;
            }
            if (damagePlayer)
            {
                var vitals=GetComponent<SurvivalVitals>();
                float playerDistance=Vector3.Distance(center,transform.position+Vector3.up);
                if(vitals&&playerDistance<radius)vitals.Damage((heavy?100:65)*(1-playerDistance/radius),true);
            }
            return true;
        }
        public bool TryDamageTarget(ResourceKind? tool) => false;
        public bool SnapStationToWall(ref Vector3 position,ref Quaternion rotation,Bounds localBounds)
        {
            float best=.65f;
            Vector3 result=position;
            Quaternion facing=rotation;
            bool found=false;
            foreach(var p in placed)
            {
                if(!p.Root||p.Kind!=Piece.Wall)continue;
                var local=p.Root.InverseTransformPoint(position);
                if(local.y<-.15f||local.y>2.7f)continue;
                float side=local.z>=0?1f:-1f;
                var candidateRotation=p.Root.rotation*Quaternion.Euler(0,side>0?0:180,0);
                float half=localBounds.extents.z;
                float thickness=p.Tier==4?.12f:p.Tier==2?.10f:.12f;
                float desired=side*(thickness+half+.025f);
                if(Mathf.Abs(local.x)+localBounds.extents.x>1.5f)continue;
                float distance=Mathf.Abs(local.z-desired);
                if(distance>=best)continue;
                local.z=desired;
                result=p.Root.TransformPoint(local)-candidateRotation*new Vector3(localBounds.center.x,0,localBounds.center.z);
                facing=candidateRotation;best=distance;found=true;
            }
            if(found){position=result;rotation=facing;}
            return found;
        }
        private readonly List<Placed> placed = new List<Placed>();
        private PlayerInventory inventory;
        private Camera view;
        private Material timber, trim, ghost;
        private GameObject preview;
        private int selected, rotation;
        private bool valid, menu, choosingPiece;
        private string reason;
        private readonly Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
        private Vector3 position;
        public bool Active { get; private set; }
        private static readonly string[] PieceHints =
            { "На грунте", "На краю фундамента", "На краю фундамента", "В дверном проёме", "Над фундаментом" };
        public bool IsPickerOpen => Active && !MobileControls.TouchInput && (menu || (Keyboard.current != null && (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed)));
        private Rect ToggleRect => GameplayHudLayout.Current.Tab(HudTab.Build);
        private Rect PlaceRect => MobileControls.ToGuiSafeArea(MobileControls.Layout.Attack, Screen.height);
        private Rect RotateRect => MobileControls.ToGuiSafeArea(MobileControls.Layout.Rotate, Screen.height);
        private bool Placing => Active && !maintenance && !choosingPiece;
        private bool CanConfirm => Placing && valid && preview && preview.activeSelf;

        internal static Rect MobileBuildActionRect(Rect screenSafeArea, float screenHeight, bool place,
            bool mirrored = false, float scale = 1f)
        {
            var controls = new MobileControls.ControlLayout(screenSafeArea, mirrored, scale);
            return MobileControls.ToGuiSafeArea(place ? controls.Attack : controls.Rotate, screenHeight);
        }

#if UNITY_EDITOR
        internal static void CheckMobileBuildActionLayout()
        {
            ConstructionHudLayout.CheckLayout();
            foreach (Rect inset in new[] { new Rect(0, 0, 1136, 640), new Rect(96, 16, 2220, 1016), new Rect(0, 0, 1024, 768) })
            foreach (bool mirrored in new[] { false, true })
            foreach (float factor in new[] { .75f, 1f, 1.4f })
            {
                float height = inset.yMax + 27f;
                var layout = new MobileControls.ControlLayout(inset, mirrored, factor);
                Rect confirm = MobileBuildActionRect(inset, height, true, mirrored, factor);
                Rect turn = MobileBuildActionRect(inset, height, false, mirrored, factor);
                if (confirm != MobileControls.ToGuiSafeArea(layout.Attack, height) ||
                    turn != MobileControls.ToGuiSafeArea(layout.Rotate, height) || confirm.Overlaps(turn))
                    throw new System.InvalidOperationException("Галочка и поворот не совпадают с сенсорными зонами");
            }
            var expectedUpgradeMaterial = new[] { ResourceKind.Wood, ResourceKind.Stone, ResourceKind.Metal, ResourceKind.Metal };
            var expectedRepairMaterial = new[] { ResourceKind.Wood, ResourceKind.Wood, ResourceKind.Stone, ResourceKind.Metal, ResourceKind.Metal };
            for (int kind = 0; kind < Names.Length; kind++)
            for (int tier = 0; tier < MaxHealth.Length; tier++)
            {
                var piece = new Placed { Kind = (Piece)kind, Tier = tier, Health = MaxHealth[tier] / 2 };
                if (MaintenanceCost(piece, 1) != (Costs[kind] + 1) / 2 || MaintenanceMaterial(piece, 1) != expectedRepairMaterial[tier] ||
                    tier < 4 && (MaintenanceCost(piece, 0) != Costs[kind] * 2 || MaintenanceMaterial(piece, 0) != expectedUpgradeMaterial[tier]))
                    throw new System.InvalidOperationException("Стоимость обслуживания не соответствует действующей механике");
            }
        }

        // R28: deterministic contract of building, placement, upgrade and base
        // maintenance. The runtime applies these pure derivations every place/
        // upgrade/repair/upkeep tick; this verifies them without a scene, assets
        // or saves. Actual placement, tiering and decay still need Play Mode.
        internal static void CheckBuildingContract()
        {
            // Piece and tier catalogs stay complete, non-empty and monotonic.
            if (Costs.Length != 5 || Names.Length != 5 || MaxHealth.Length != 5 || TierNames.Length != 5)
                throw new System.InvalidOperationException("Некорректный каталог конструкций и уровней");
            for (int kind = 0; kind < 5; kind++)
                if (Costs[kind] <= 0 || string.IsNullOrWhiteSpace(Names[kind]))
                    throw new System.InvalidOperationException("Некорректная стоимость или название конструкции");
            for (int tier = 1; tier < 5; tier++)
                if (MaxHealth[tier] <= MaxHealth[tier - 1] || string.IsNullOrWhiteSpace(TierNames[tier]))
                    throw new System.InvalidOperationException("Прочность и названия уровней не возрастают");

            // Placement geometry stays on its authored grid: foundations snap
            // 3 m apart, walls/doorways sit on an edge 1.5 m out and 0.4 m up,
            // roofs float 3.1 m above, and foundations never overlap closer
            // than 2.95 m.
            if (Mathf.Abs(FoundationSpacing - 3f) > .0001f ||
                Mathf.Abs(FoundationOverlapTolerance - 2.95f) > .0001f ||
                Mathf.Abs(WallEdgeOffset - 1.5f) > .0001f ||
                Mathf.Abs(WallEdgeHeight - .4f) > .0001f ||
                Mathf.Abs(RoofHeightOffset - 3.1f) > .0001f)
                throw new System.InvalidOperationException("Геометрия размещения конструкций некорректна");

            // The upkeep rate grows with the piece count across all thresholds.
            if (UpkeepRateForPieces(0) != .05f || UpkeepRateForPieces(20) != .05f ||
                UpkeepRateForPieces(21) != .10f || UpkeepRateForPieces(50) != .10f ||
                UpkeepRateForPieces(51) != .15f || UpkeepRateForPieces(100) != .15f ||
                UpkeepRateForPieces(101) != .20f || UpkeepRateForPieces(200) != .20f ||
                UpkeepRateForPieces(201) != .30f)
                throw new System.InvalidOperationException("Прогрессивная ставка содержания некорректна");
            if (UpkeepTierFactor(0) != 1f || UpkeepTierFactor(1) != 2f || UpkeepTierFactor(4) != 2f)
                throw new System.InvalidOperationException("Множитель уровня содержания некорректен");

            // Each tier consumes its authored resource: wood (0/1), stone (2),
            // metal (3) and stone+metal for concrete (4).
            UpkeepMaterialForTier(0, 1f, out var w0, out var s0, out var m0);
            UpkeepMaterialForTier(2, 1f, out var w2, out var s2, out var m2);
            UpkeepMaterialForTier(3, 1f, out var w3, out var s3, out var m3);
            UpkeepMaterialForTier(4, 1f, out var w4, out var s4, out var m4);
            if (w0 != 1f || s0 != 0f || m0 != 0f || w2 != 0f || s2 != 1f || m2 != 0f ||
                w3 != 0f || s3 != 0f || m3 != 1f || w4 != 0f || s4 != 1f || m4 != 1f)
                throw new System.InvalidOperationException("Назначение ресурсов содержания некорректно");

            // Decay durations grow with the tier and mirror the authored values.
            if (DecayDurationSeconds(0) != 10800f || DecayDurationSeconds(1) != 86400f ||
                DecayDurationSeconds(2) != 172800f || DecayDurationSeconds(3) != 259200f ||
                DecayDurationSeconds(4) != 345600f)
                throw new System.InvalidOperationException("Сроки износа уровней некорректны");
        }
#endif
        private void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            view = GetComponentInChildren<Camera>();
            if (!SandboxNetwork.Dedicated)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                timber = new Material(shader) { color = new Color(.48f,.29f,.13f) };
                trim = new Material(shader) { color = new Color(.27f,.15f,.07f) };
                ghost = new Material(shader);
                twig = new Material(shader) { color = new Color(.65f,.47f,.25f) };
                stone = new Material(shader) { color = new Color(.48f,.49f,.50f) };
                metal = new Material(shader) { color = new Color(.28f,.34f,.39f) };
                concrete = new Material(shader) { color = new Color(.68f,.66f,.61f) };
                BuildingMaterials.Apply(twig,0);
                BuildingMaterials.Apply(timber,1);
                BuildingMaterials.Apply(trim,1);
                BuildingMaterials.Apply(stone,2);
                BuildingMaterials.Apply(metal,3);
                BuildingMaterials.Apply(concrete,4);
            }
            if (!inventory || inventory.RecoveryBlocked) return;
            if (SandboxNetwork.RequestedMode == 1) StartCoroutine(LoadHostBuildings(inventory, BuildingPath));
            else if (SandboxNetwork.RequestedMode == 2) buildingsReady = true;
            else if (SandboxNetwork.RequestedMode != 0 && IslandSurvival.UI.LocalSession.Active) StartCoroutine(LoadRemoteBuildings());
            else LoadBuildings();
        }
        private void Toggle()
        {
            Active = !Active;
            maintenance=false;
            choosingPiece = Active;
            valid = false;
            if (Active && !MobileControls.TouchInput) OpenPicker();
            else CloseMenu();
            if (!Active && preview) { Destroy(preview); preview = null; }
        }
        private void OpenPicker() { menu=true; if (!MobileControls.TouchInput) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; } }
        private void CloseMenu() { if (!menu) return; menu=false; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
        private void Select(int index)
        {
            choosingPiece = false;
            valid = false;
            CloseMenu();
            if (selected == index) return;
            selected = index;
            if (preview) { Destroy(preview); preview = null; }
        }
        public void Interact() { if (CanEdit && view && Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 4f)) { var door = hit.collider.GetComponentInParent<WoodDoor>(); if (door && inventory.CanOpenLock(door.gameObject)) { door.Toggle(); SaveBuildings(); } } }
        // Match the existing interaction ray exactly for the door caption.
        internal WoodDoor DoorTarget()
        {
            if (!CanEdit || Active || !view || !Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 4f)) return null;
            return hit.collider.GetComponentInParent<WoodDoor>();
        }

        public bool HandleTouch(Vector2 p)
        {
            if (!CanEdit || !inventory || inventory.IsOpen || inventory.GameplayMapOpen || GamePause.Paused) return false;
            var network = GetComponent<SandboxNetwork>();
            if (network && network.GameplayMapOpen) return false;
            p.y = Screen.height - p.y;
            var layout = BuildHud;
            bool hammerPanel = Active ? maintenance : HammerSelected;
            var target = hammerPanel && HammerSelected ? HammerTarget() : null;
            if (!Active && !HammerSelected && layout.Target.Contains(p) && HammerTarget() != null) return true;
            bool inPanel = Active && (maintenance ? layout.LeftPanel.Contains(p) : layout.Picker(choosingPiece).Contains(p)) ||
                !Active && target != null && layout.LeftPanel.Contains(p);
            bool buildTab = ToggleRect.Contains(p);
            bool maintenanceTab = Active && (maintenance || HammerSelected) && MaintenanceRect.Contains(p);
            bool confirm = Placing && PlaceRect.Contains(p);
            bool rotate = Placing && RotateRect.Contains(p);
            if (!buildTab && !maintenanceTab && !inPanel && !confirm && !rotate) return false;
            // Two fingers on the same frame must not confirm demolition or place twice.
            if (lastBuildTouchFrame == Time.frameCount) return true;
            lastBuildTouchFrame = Time.frameCount;
            if (buildTab) { Toggle(); return true; }
            if (maintenanceTab)
            {
                maintenance = !maintenance;
                choosingPiece = !maintenance;
                if (!MobileControls.TouchInput) OpenPicker();
                return true;
            }
            if (hammerPanel)
            {
                if (target == null) return true;
                for (int action = 0; action < 3; action++)
                    if (layout.Left(action + 2).Contains(p) && MaintenanceBlockReason(target, action, inventory.CanBuildAt(target.Position)).Length == 0)
                    { HammerAction(action); break; }
                return true;
            }
            if (choosingPiece)
            {
                for (int i = 0; i < Names.Length; i++)
                    if (layout.Right(i).Contains(p)) { Select(i); break; }
                return true;
            }
            if (layout.PieceSwitch.Contains(p))
            {
                choosingPiece = true;
                valid = false;
                if (!MobileControls.TouchInput) OpenPicker();
                return true;
            }
            // Consume invalid taps as well. Place rechecks terrain and inventory before spending.
            if (confirm && CanConfirm) Place();
            else if (rotate) rotation = (rotation + 1) % 4;
            return true;
        }
        private void Update()
        {
            if (SandboxNetwork.Dedicated || SurvivalVitals.Waiting) return;
            if (!CanEdit)
            {
                if (Active) Toggle();
                return;
            }
            if(GamePause.Paused)return;
            if (!inventory || !view) return;
            var k = Keyboard.current;
            if (!Active && !inventory.IsOpen && !MobileControls.TouchInput && Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked &&
                HandleTouch(Mouse.current.position.ReadValue())) return;
            if (k != null && !inventory.IsOpen && k.bKey.wasPressedThisFrame) Toggle();
            if (!Active || inventory.IsOpen)
            {
                if (!inventory.IsOpen && k != null && k.fKey.wasPressedThisFrame && !inventory.FieldKeyUsed) Interact();
                if (!inventory.IsOpen && !Active && HammerSelected && k != null) { if (k.uKey.wasPressedThisFrame) HammerAction(0); if (k.jKey.wasPressedThisFrame) HammerAction(1); if (k.kKey.wasPressedThisFrame) HammerAction(2); }
                if (preview) preview.SetActive(false);
                return;
            }
            if (k != null)
            {
                if (!MobileControls.TouchInput && k.gKey.wasPressedThisFrame) { if(menu && !choosingPiece) CloseMenu(); else { menu=true; Cursor.lockState=CursorLockMode.None; Cursor.visible=true; } }
                for(int i=0;i<keys.Length;i++) if(k[keys[i]].wasPressedThisFrame) Select(i);
                if (k.qKey.wasPressedThisFrame) Select((selected+4)%5);
                if (k.tKey.wasPressedThisFrame) Select((selected+1)%5);
                if (k.rKey.wasPressedThisFrame) rotation = (rotation+1)%4;
            }
            bool selecting=IsPickerOpen;
            if(!MobileControls.TouchInput)
            {
                Cursor.lockState=selecting?CursorLockMode.None:CursorLockMode.Locked;
                Cursor.visible=selecting;
            }
            if(maintenance)
            {
                if(preview)preview.SetActive(false);
                if(selecting && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame) HandleTouch(Mouse.current.position.ReadValue());
                if(k!=null){if(k.uKey.wasPressedThisFrame)HammerAction(0);if(k.jKey.wasPressedThisFrame)HammerAction(1);if(k.kKey.wasPressedThisFrame)HammerAction(2);}
                return;
            }
            if (choosingPiece)
            {
                if (preview) preview.SetActive(false);
                if (Mouse.current != null && !MobileControls.TouchInput && Mouse.current.leftButton.wasPressedThisFrame)
                    HandleTouch(Mouse.current.position.ReadValue());
                return;
            }
            Refresh();
            bool clicked= !MobileControls.TouchInput && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
            if(clicked && selecting && HandleTouch(Mouse.current.position.ReadValue())) return;
            if (lastBuildTouchFrame == Time.frameCount) return;
            if(k!=null && k.eKey.wasPressedThisFrame) Place();
            else if(clicked && !selecting) Place();
        }
        private void Refresh()
        {
            if (!preview) preview = Model((Piece)selected, true);
            preview.SetActive(true);
            valid = false;
            reason = "Наведитесь на землю";
            var ray = new Ray(view.transform.position, view.transform.forward);
            var kind = (Piece)selected;
            int angle = rotation;
            var hits = Physics.RaycastAll(ray, 25f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            Vector3 aim = ray.GetPoint(6f);
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform)) continue;
                if(kind==Piece.Foundation && !(hit.collider is TerrainCollider)) continue;
                aim=hit.point; break;
            }
            if(kind==Piece.Foundation)
            {
                var terrain=Terrain.activeTerrain;
                if(!terrain) { preview.SetActive(false); return; }
                position=aim;
                float nearest=2.1f;
                Placed snapped=null;
                foreach(var p in placed)
                {
                    if(p.Kind!=Piece.Foundation) continue;
                    for(int side=0;side<4;side++)
                    {
                        var candidate=p.Position+Quaternion.Euler(0,side*90,0)*Vector3.forward*FoundationSpacing;
                        float d=Vector2.Distance(new Vector2(candidate.x,candidate.z),new Vector2(aim.x,aim.z));
                        if(d<nearest) { nearest=d; position=candidate; snapped=p; }
                    }
                }
                var local=position-terrain.transform.position;
                valid=local.x>=1.5f && local.z>=1.5f && local.x<=terrain.terrainData.size.x-1.5f && local.z<=terrain.terrainData.size.z-1.5f;
                position.y=terrain.SampleHeight(position)+terrain.transform.position.y;
                float high=position.y, low=position.y;
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                {
                    float h=terrain.SampleHeight(position+new Vector3(x*1.45f,0,z*1.45f))+terrain.transform.position.y;
                    high=Mathf.Max(high,h); low=Mathf.Min(low,h);
                }
                position.y=snapped!=null?snapped.Position.y:high-.1f;
                if(snapped!=null) angle=snapped.Rotation;
                if(high>position.y+.23f) { valid=false; reason="Мешает грунт"; }
                if(position.y-low>1.5f) { valid=false; reason="Слишком крутой склон"; }
                foreach(var p in placed)
                    if(p.Kind==Piece.Foundation && Mathf.Abs(p.Position.x-position.x)<FoundationOverlapTolerance && Mathf.Abs(p.Position.z-position.z)<FoundationOverlapTolerance)
                    { valid=false; reason="Фундамент пересекается"; }
                foreach(var c in Physics.OverlapBox(position+Vector3.up*.5f,new Vector3(1.42f,.35f,1.42f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
                {
                    if(c is TerrainCollider) continue;
                    valid=false; reason="Место занято"; break;
                }
            }
            else
            {
                Placed best=null;
                float distance=5f;
                Vector3 bestPosition=aim;
                foreach(var p in placed)
                {
                    if(p.Kind!=(kind==Piece.Door?Piece.Doorway:Piece.Foundation)) continue;
                    int sides=(kind==Piece.Wall || kind==Piece.Doorway)?4:1;
                    for(int side=0;side<sides;side++)
                    {
                        var candidate=p.Position;
                        int candidateAngle=kind==Piece.Door?p.Rotation:rotation;
                        if(kind==Piece.Roof) candidate.y+=RoofHeightOffset;
                        else if(sides==4) { candidateAngle=(side+rotation)%4; candidate+=Quaternion.Euler(0,candidateAngle*90,0)*new Vector3(0,WallEdgeHeight,WallEdgeOffset); }
                        float d=Vector3.Distance(aim,candidate+(sides==4?Vector3.up:Vector3.zero));
                        if(d<distance) { distance=d; best=p; bestPosition=candidate; angle=candidateAngle; }
                    }
                }
                position=bestPosition;
                valid=best!=null;
                reason=kind==Piece.Door?"Наведитесь на проём":"Наведитесь на фундамент";
                foreach(var p in placed)
                {
                    if(Vector3.Distance(p.Position,position)>.15f) continue;
                    if(p.Kind==kind || ((kind==Piece.Wall || kind==Piece.Doorway) && (p.Kind==Piece.Wall || p.Kind==Piece.Doorway))) { valid=false; reason="Место занято"; }
                }
            }
            if(!SandboxNetwork.CreativeMode&&inventory.Count(ResourceKind.Wood)<Costs[selected]) { valid=false; reason="Недостаточно дерева"; }
            if(valid && !inventory.CanBuildAt(position)) { valid=false; reason="Нет права строительства"; }
            if(valid) reason="Можно строить";
            preview.transform.SetPositionAndRotation(position,Quaternion.Euler(0,angle*90,0));
            ghost.color=valid?new Color(.25f,.8f,.45f):new Color(.85f,.22f,.2f);
        }
        private void Place()
        {
            if (!CanEdit || !Active || maintenance || choosingPiece || inventory.IsOpen) return;
            Refresh();
            if (!valid || !preview.activeSelf || !inventory.SpendWood(Costs[selected])) return;
            var root=Model((Piece)selected,false);
            root.transform.SetPositionAndRotation(preview.transform.position,preview.transform.rotation);
            var piece = new Placed { Kind=(Piece)selected, Position=root.transform.position, Rotation=Mathf.RoundToInt(root.transform.eulerAngles.y/90)%4, Root=root.transform, Colliders=GetPieceColliders(root.transform), Tier=0, Health=50 };
            placed.Add(piece);
            if (piece.Kind == Piece.Door && SandboxNetwork.RequestedMode == 1)
                GetComponent<SandboxNetwork>()?.RecordHostDoorPlacement(piece.Position, piece.Rotation);
            ApplyTier(piece);
            valid=false;
            SaveBuildings();
        }
        private GameObject Model(Piece kind,bool isPreview)
        {
            var root=new GameObject((isPreview?"Preview ":"Wood ")+kind);
            void Beam(Vector3 p,Vector3 s,bool dark=false)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.transform.SetParent(root.transform,false);
                obj.transform.localPosition=p; obj.transform.localScale=s;
                obj.GetComponent<Renderer>().sharedMaterial=isPreview?ghost:dark?trim:timber;
                if(isPreview) obj.GetComponent<Collider>().enabled=false;
            }
            if(kind==Piece.Foundation || kind==Piece.Roof)
            {
                for(int i=0;i<10;i++) Beam(new Vector3(-1.35f+i*.3f,kind==Piece.Foundation?.32f:0,0),new Vector3(.29f,.16f,3));
                for(int i=-1;i<=1;i++) Beam(new Vector3(0,kind==Piece.Foundation?.12f:-.16f,i*1.3f),new Vector3(3,.24f,.18f),true);
                if(kind==Piece.Foundation) for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Beam(new Vector3(x*1.3f,-.65f,z*1.3f),new Vector3(.22f,1.6f,.22f),true);
            }
            else if(kind==Piece.Wall || kind==Piece.Doorway)
            {
                for(int i=0;i<10;i++)
                {
                    float x=-1.35f+i*.3f;
                    bool opening=kind==Piece.Doorway && Mathf.Abs(x)<.65f;
                    Beam(new Vector3(x,opening?2.4f:1.35f,0),new Vector3(.29f,opening?.6f:2.7f,.16f));
                }
                for(int i=-1;i<=1;i+=2) Beam(new Vector3(i*1.43f,1.35f,0),new Vector3(.14f,2.7f,.24f),true);
                Beam(new Vector3(0,2.63f,0),new Vector3(3,.14f,.24f),true);
            }
            else
            {
                for(int i=0;i<4;i++) Beam(new Vector3(-.45f+i*.3f,1.02f,0),new Vector3(.29f,2.04f,.12f));
                Beam(new Vector3(0,.35f,.08f),new Vector3(1.2f,.14f,.1f),true);
                Beam(new Vector3(0,1.7f,.08f),new Vector3(1.2f,.14f,.1f),true);
                Beam(new Vector3(.45f,1.05f,.13f),new Vector3(.08f,.08f,.1f),true);
                if(!isPreview) root.AddComponent<WoodDoor>();
            }
            return root;
        }
        private static int MaintenanceCost(Placed piece, int action) => action == 0
            ? Costs[(int)piece.Kind] * 2
            : Mathf.Max(1, Mathf.CeilToInt(Costs[(int)piece.Kind] * (MaxHealth[piece.Tier] - piece.Health) / (float)MaxHealth[piece.Tier]));

        private static ResourceKind MaintenanceMaterial(Placed piece, int action)
        {
            int tier = piece.Tier + (action == 0 ? 1 : 0);
            return tier >= 3 ? ResourceKind.Metal : tier == 2 ? ResourceKind.Stone : ResourceKind.Wood;
        }

        private bool HasMaintenanceMaterials(Placed piece, int action)
        {
            if (SandboxNetwork.CreativeMode) return true;
            int cost = MaintenanceCost(piece, action);
            bool concreteCost = piece.Tier + (action == 0 ? 1 : 0) == 4;
            return inventory.Count(MaintenanceMaterial(piece, action)) >= cost &&
                (!concreteCost || inventory.Count(ResourceKind.Stone) >= cost);
        }

        private string MaintenanceBlockReason(Placed piece, int action, bool allowed)
        {
            if (!allowed) return "Нет права строительства";
            if (action == 0 && piece.Tier >= 4) return "Максимальный уровень";
            if (action == 1 && piece.Health >= MaxHealth[piece.Tier]) return "Ремонт не требуется";
            if (action != 2 && !HasMaintenanceMaterials(piece, action)) return "Не хватает материалов";
            return "";
        }

        private string MaintenancePrice(Placed piece, int action)
        {
            if (SandboxNetwork.CreativeMode) return "Без расхода материалов";
            int cost = MaintenanceCost(piece, action);
            string Stock(ResourceKind resource) => (resource == ResourceKind.Metal ? "Металл" : ItemCatalog.Get(resource).Name) +
                " " + inventory.Count(resource) + "/" + cost;
            if (piece.Tier + (action == 0 ? 1 : 0) == 4) return Stock(ResourceKind.Stone) + " • " + Stock(ResourceKind.Metal);
            return Stock(MaintenanceMaterial(piece, action));
        }

        private ConstructionConditionMotion conditionMotion;
        private readonly GuiWindowMotion constructionLeft = new GuiWindowMotion();
        private readonly GuiWindowMotion constructionRight = new GuiWindowMotion();

        private void DrawCondition(Rect rect, Placed piece)
        {
            float fraction = (float)piece.Health / MaxHealth[piece.Tier];
            float shown = conditionMotion.Sample(piece, piece.Tier, fraction, Time.unscaledTime);
            ConstructionArtwork.Card(rect, Names[(int)piece.Kind] + " • " + TierNames[piece.Tier],
                "Прочность " + piece.Health + "/" + MaxHealth[piece.Tier], ConstructionArtwork.Material(piece.Tier),
                detailColor: fraction <= .35f ? ConstructionArtwork.Missing : ConstructionArtwork.Ready, meter: shown, meterWarning: fraction <= .35f);
        }

        private void DrawMaintenance(ConstructionHudLayout layout, Placed piece)
        {
            GameplayHud.Card(layout.LeftPanel, layout.LeftHeader, "Обслуживание", "repair", null, ArtSurface.BuildPanel);
            if (piece == null)
            {
                ConstructionArtwork.Card(layout.Left(0), "Обслуживание", HammerSelected ? "Наведитесь на постройку" : "Возьмите молоток в руки",
                    "tool_repair", ArtState.Disabled);
                return;
            }
            DrawCondition(layout.Left(0), piece);
            bool allowed = inventory.CanBuildAt(piece.Position);
            ConstructionArtwork.Card(layout.Left(1), allowed ? "Доступ к постройке" : "Нет права строительства",
                allowed ? "Молоток в руках" : "Обслуживание недоступно", allowed ? "tool_access" : "tool_blocked",
                allowed ? ArtState.Normal : ArtState.Disabled, allowed ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
            for (int action = 0; action < 3; action++)
            {
                string block = MaintenanceBlockReason(piece, action, allowed);
                bool confirm = action == 2 && demolitionTarget == piece && Time.unscaledTime <= demolitionUntil;
                string title = action == 0 ? (piece.Tier < 4 ? "До: " + TierNames[piece.Tier + 1] : "Улучшение") :
                    action == 1 ? "Ремонт" : confirm ? "Подтвердить снос" : "Демонтаж";
                if (!inventory.UsesTouchHud) title += action == 0 ? " [U]" : action == 1 ? " [J]" : " [K]";
                bool noCost = action == 0 && piece.Tier >= 4 || action == 1 && piece.Health >= MaxHealth[piece.Tier];
                string detail = action == 2 ? (confirm ? "Осталось " + Mathf.CeilToInt(demolitionUntil - Time.unscaledTime) + " с" : "Два нажатия • возможен обвал") :
                    noCost ? (action == 0 ? "Максимальный уровень" : "Ремонт не требуется") : MaintenancePrice(piece, action);
                if (!allowed) detail = block;
                Rect rect = layout.Left(action + 2);
                string icon = action == 0 && piece.Tier < 4 ? ConstructionArtwork.Material(piece.Tier + 1) :
                    action == 0 ? "tool_upgrade" : action == 1 ? "tool_repair" : "tool_demolish";
                ConstructionArtwork.Command(rect, title, detail, icon, ConstructionArtwork.State(rect, block.Length == 0, confirm),
                    noCost && allowed ? IslandTheme.MutedText : block.Length != 0 || action == 2 ? ConstructionArtwork.Missing : ConstructionArtwork.Ready,
                    confirm ? Mathf.Clamp01((demolitionUntil - Time.unscaledTime) / 3f) : (float?)null, meterWarning: true);
            }
        }

        private void OnGUI()
        {
            if (SurvivalVitals.Waiting) return;
            if (Event.current.type != EventType.Repaint) return;
            var network = GetComponent<SandboxNetwork>();
            if (GamePause.Paused || !CanEdit || inventory.IsOpen || inventory.GameplayMapOpen || network && network.GameplayMapOpen)
            {
                constructionLeft.Reset();
                constructionRight.Reset();
                conditionMotion = default;
                return;
            }
            using var theme = IslandTheme.UseGuiSkin();
            var layout = BuildHud;
            GameplayHud.Tab(ToggleRect, Active ? "Закрыть" : "Построить", Active, Active ? "close" : "build");
            if (Active && (maintenance || HammerSelected)) GameplayHud.Tab(MaintenanceRect, maintenance ? "К строительству" : "Улучшение / ремонт", maintenance, "repair");
            float now = Time.unscaledTime;
            if (!Active || maintenance)
            {
                if (Active) constructionRight.DrawExit(constructionRight.Sample(0, layout.Picker(choosingPiece), now), false, ArtSurface.BuildPanel);
                else constructionRight.Reset();
                var piece = HammerTarget();
                if (piece == null) conditionMotion = default;
                if (maintenance || HammerSelected && piece != null)
                {
                    using var fade = new IslandMotion.AlphaScope(constructionLeft.Sample(2, layout.LeftPanel, now));
                    DrawMaintenance(layout, HammerSelected ? piece : null);
                }
                else
                {
                    if (HammerSelected) constructionLeft.DrawExit(constructionLeft.Sample(0, layout.LeftPanel, now), false, ArtSurface.BuildPanel);
                    else constructionLeft.Reset();
                    if (piece != null) DrawCondition(layout.Target, piece);
                }
                return;
            }
            conditionMotion = default;
            constructionLeft.Reset();
            Rect picker = layout.Picker(choosingPiece);
            float rightAlpha = constructionRight.Sample(1, picker, now);
            bool free = SandboxNetwork.CreativeMode;
            int wood = inventory.Count(ResourceKind.Wood);
            using var rightFade = new IslandMotion.AlphaScope(rightAlpha);
            if (choosingPiece)
            {
                GameplayHud.Card(picker, layout.RightHeader, "Постройка", "build", free ? null : $"{wood} дер.", ArtSurface.BuildPanel);
                for (int i = 0; i < Names.Length; i++)
                {
                    Rect rect = layout.Right(i);
                    ConstructionArtwork.Choice(rect, Names[i], free ? 0 : Costs[i],
                        ConstructionArtwork.Piece(i), ConstructionArtwork.State(rect, true, i == selected),
                        free || wood >= Costs[i] ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
                }
                return;
            }
            // Keep the aim path open. Tap this one chip to change the piece.
            string hint = CanConfirm ? (free ? "Сменить деталь" : Costs[selected] + " дерева")
                : string.IsNullOrEmpty(reason) ? PieceHints[selected] : reason;
            ConstructionArtwork.Card(layout.PieceSwitch, Names[selected], hint,
                ConstructionArtwork.Piece(selected), ArtState.Normal,
                CanConfirm ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
            HudArtwork.Placement(PlaceRect, RotateRect, CanConfirm);
        }
        [System.Serializable]
        private sealed class BuildingRecord
        {
            public int kind, rotation;
            public int tier = 1, health = 250;
            public float decayFraction;
            public Vector3 position;
            public bool open;
            public PlayerInventory.LockData lockData;
        }
        [System.Serializable]
        private sealed class BuildingSave
        {
            public int version = 2;
            public List<BuildingRecord> pieces;
        }
        private bool buildingsReady;
        public bool Ready => buildingsReady;
        internal readonly HostWorldStartup Startup = new();
        private string hostBuildingPath;
        private string BuildingPath => hostBuildingPath ?? PersistencePaths.WorldSnapshotPath("buildings",
            gameObject.scene.name, SandboxNetwork.RequestedMode != 0,
            !SandboxNetwork.OfflineSandbox && IslandSurvival.UI.LocalSession.Active ? IslandSurvival.UI.LocalSession.PlayerId : null);
        private long remoteRevision;
        private bool remoteReady,remoteBusy;
        private float nextRemoteSave;
        private string lastRemotePayload;
        [System.Serializable] private sealed class BuildingSnapshot {public long revision;public BuildingSave payload;}
        private string RemoteEndpoint=>IslandSurvival.UI.LocalSession.Url+"/v2/saves/"+(SandboxNetwork.RequestedMode!=0?"sandbox-01":"test-island")+"/buildings";
        private IEnumerator LoadRemoteBuildings()
        {
            remoteBusy=true;
            using(var req=UnityWebRequest.Get(RemoteEndpoint))
            {
                IslandSurvival.UI.LocalSession.PreventRedirects(req);
                req.timeout=8;req.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success)
                {
                    try{
                        var snapshot=JsonUtility.FromJson<BuildingSnapshot>(req.downloadHandler.text);
                        if(snapshot==null||snapshot.revision<1||snapshot.payload==null||snapshot.payload.pieces==null)throw new System.IO.InvalidDataException("Invalid remote buildings");
                        string json=JsonUtility.ToJson(snapshot.payload);
                        System.IO.File.WriteAllText(BuildingPath+".remote.tmp",json);
                        if(System.IO.File.Exists(BuildingPath))System.IO.File.Replace(BuildingPath+".remote.tmp",BuildingPath,BuildingPath+".bak");else System.IO.File.Move(BuildingPath+".remote.tmp",BuildingPath);
                        remoteRevision=snapshot.revision;lastRemotePayload=json;remoteReady=true;
                    }catch(System.Exception e){Debug.LogError("Ошибка загрузки базы: "+e.Message);}
                }
                else if(req.responseCode==404)remoteReady=true;
                else Debug.LogWarning("Постройки: сервер недоступен, локальный режим");
            }
            LoadBuildings();remoteBusy=false;
        }
        private IEnumerator PushRemoteBuildings(string json)
        {
            remoteBusy=true;
            using(var req=new UnityWebRequest(RemoteEndpoint,"PUT"))
            {
                IslandSurvival.UI.LocalSession.PreventRedirects(req);
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new BuildingSnapshot { revision=remoteRevision, payload=JsonUtility.FromJson<BuildingSave>(json) })));
                req.downloadHandler=new DownloadHandlerBuffer();req.timeout=8;
                req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success){var result=JsonUtility.FromJson<BuildingSnapshot>(req.downloadHandler.text);if(result!=null&&result.revision>remoteRevision){remoteRevision=result.revision;lastRemotePayload=json;}}
                else if(req.responseCode==409){remoteReady=false;Debug.LogError("Конфликт сохранения построек");}
            }
            remoteBusy=false;
        }
        private void LateUpdate()
        {
            if(!buildingsReady||!remoteReady||remoteBusy||Time.unscaledTime<nextRemoteSave)return;
            nextRemoteSave=Time.unscaledTime+5;
            if (!TrySaveBuildings()) return;
            string json=System.IO.File.ReadAllText(BuildingPath);
            if(json!=lastRemotePayload)StartCoroutine(PushRemoteBuildings(json));
        }
        internal IEnumerator LoadHostBuildings(PlayerInventory profile, string path)
        {
            inventory = profile;
            hostBuildingPath = path;
            return Startup.Run(this, profile, LoadBuildings);
        }

        private void LoadBuildings()
        {
            try
            {
                RestoreBuildings(SandboxNetwork.RequestedMode == 1
                    ? SandboxNetwork.ReadHostFile(BuildingPath)
                    : System.IO.File.Exists(BuildingPath) ? System.IO.File.ReadAllText(BuildingPath) : null);
            }
            catch (System.Exception e) { Debug.LogError("Ошибка загрузки построек: " + e.Message); }
        }
        private void RestoreBuildings(string json)
        {
            if (json != null)
            {
                var data = new BuildingSave { version = 0 };
                JsonUtility.FromJsonOverwrite(json, data);
                if ((data.version != 1 && data.version != 2) || data.pieces == null)
                    throw new System.IO.InvalidDataException("Invalid buildings save");
                foreach (var record in data.pieces)
                    if (record == null || record.kind < 0 || record.kind >= Costs.Length ||
                        record.rotation < 0 || record.rotation > 3 ||
                        float.IsNaN(record.position.sqrMagnitude) || float.IsInfinity(record.position.sqrMagnitude))
                        throw new System.IO.InvalidDataException("Invalid building record");
                foreach (var record in data.pieces) CreateBuilding(record, data.version == 1);
            }
            buildingsReady = true;
        }

        private void CreateBuilding(BuildingRecord record, bool legacy)
        {
            GameObject root;
#if UNITY_EDITOR
            // The LAN editor check runs before Start initializes building materials.
            if (testFoundationParent && record.kind == (int)Piece.Foundation)
            {
                root = new GameObject("Фундамент");
                root.transform.SetParent(testFoundationParent, false);
                root.AddComponent<BoxCollider>();
            }
            else
#endif
                root = Model((Piece)record.kind, false);
            root.transform.SetPositionAndRotation(record.position, Quaternion.Euler(0, record.rotation * 90, 0));
            var door = root.GetComponent<WoodDoor>();
            if (door) { door.Initialize(record.open); inventory.RestoreLock(root, record.lockData); }
            int tier = legacy ? 1 : Mathf.Clamp(record.tier, 0, 4);
            var piece = new Placed
            {
                Kind = (Piece)record.kind, Position = record.position, Rotation = record.rotation,
                Root = root.transform, Colliders = GetPieceColliders(root.transform), Tier = tier,
                DecayFraction = float.IsFinite(record.decayFraction) ? Mathf.Clamp(record.decayFraction, 0, .999999f) : 0,
                Health = legacy ? 250 : Mathf.Clamp(record.health, 1, MaxHealth[tier])
            };
            placed.Add(piece);
#if UNITY_EDITOR
            if (testFoundationParent && piece.Kind == Piece.Foundation) return;
#endif
            ApplyTier(piece);
        }

#if UNITY_EDITOR
        private Transform testFoundationParent;
        private bool testRejectBuildingSave;

        internal void CheckRaidDamageSave(PlayerInventory profile, string path)
        {
            if (placed.Count != 0) throw new System.InvalidOperationException("Для проверки взрыва нужен пустой мир");
            inventory = profile;
            hostBuildingPath = path;
            buildingsReady = true;
            bool hadFile = System.IO.File.Exists(path);
            string oldFile = hadFile ? System.IO.File.ReadAllText(path) : null;
            string backupPath = path + ".bak";
            bool hadBackup = System.IO.File.Exists(backupPath);
            string oldBackup = hadBackup ? System.IO.File.ReadAllText(backupPath) : null;
            var root = new GameObject("Проверка взрывного урона постройки");
            int previousMode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                testFoundationParent = root.transform;
                root.transform.position = new Vector3(20f, 0f, 0f);
                var foundation = new GameObject("Проверяемый фундамент").transform;
                foundation.SetParent(root.transform, false);
                var placedPiece = new Placed { Kind = Piece.Foundation, Root = foundation,
                    Position = foundation.position, Health = 50 };
                placed.Add(placedPiece);
                string before = NetworkBuildings();
                testRejectBuildingSave = true;
                if (DetonateRaid(placedPiece.Position, false, false) || placedPiece.Health != 50 ||
                    NetworkBuildings() != before)
                    throw new System.InvalidOperationException("При отказе записи взрыв изменил сохранённую постройку");
                testRejectBuildingSave = false;
                if (!DetonateRaid(placedPiece.Position, false, false) || placed.Count != 0)
                    throw new System.InvalidOperationException("Успешная запись взрыва не удалила разрушенный фундамент");
                if (!System.IO.File.Exists(path) || !IsValidBuildingSnapshot(System.IO.File.ReadAllText(path)) ||
                    JsonUtility.FromJson<BuildingSave>(System.IO.File.ReadAllText(path)).pieces.Count != 0)
                    throw new System.InvalidOperationException("Результат взрыва не сохранён в файл построек");
            }
            finally
            {
                testRejectBuildingSave = false;
                placed.Clear();
                testFoundationParent = null;
                inventory = null;
                buildingsReady = false;
                SandboxNetwork.RequestedMode = previousMode;
                DestroyImmediate(root);
                if (hadFile) System.IO.File.WriteAllText(path, oldFile);
                else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                if (hadBackup) System.IO.File.WriteAllText(backupPath, oldBackup);
                else if (System.IO.File.Exists(backupPath)) System.IO.File.Delete(backupPath);
            }
        }

        internal void CheckDoorDemolition(PlayerInventory profile, System.Action check)
        {
            string original = NetworkBuildings();
            if (!IsValidBuildingSnapshot(original))
                throw new System.InvalidOperationException("Некорректный исходный мир для проверки демонтажа двери");
            inventory = profile;
            buildingsReady = true;
            var root = new GameObject("Проверка сетевого демонтажа двери");
            int previousMode = SandboxNetwork.RequestedMode;
            SandboxNetwork.RequestedMode = 1;
            try
            {
                root.transform.position = Vector3.zero;
                root.AddComponent<WoodDoor>();
                var placedDoor = new Placed { Kind = Piece.Door, Root = root.transform, Position = Vector3.zero };
                placed.Add(placedDoor);
                check();
            }
            finally
            {
                if (!ApplyNetworkBuildings(original, false))
                    Debug.LogError("LAN: не удалось восстановить мир после проверки демонтажа двери");
                SandboxNetwork.RequestedMode = previousMode;
                testRejectBuildingSave = false;
                DestroyImmediate(root);
            }
        }

        internal bool CheckTryDemolishDoor(string key, string identity, Vector3 actorPosition,
            bool rejectSave, out string snapshot)
        {
            testRejectBuildingSave = rejectSave;
            try { return TryDemolishDoor(key, identity, actorPosition, out snapshot); }
            finally { testRejectBuildingSave = false; }
        }

        internal void CheckDoorSave(PlayerInventory profile, string path, System.Action<GameObject, bool> check)
        {
            inventory = profile;
            hostBuildingPath = path;
            buildingsReady = true;
            var door = new GameObject("Проверка сохранения двери");
            try
            {
                door.AddComponent<WoodDoor>();
                check(door, false);
                placed.Add(new Placed { Kind = Piece.Door, Root = door.transform });
                check(door, true);
                string json = System.IO.File.ReadAllText(path);
                if (!ReadBuildingSnapshot(json, out var saved) || saved.pieces.Count != 1 ||
                    saved.pieces[0].kind != (int)Piece.Door || saved.pieces[0].lockData?.tier != 1 ||
                    !saved.pieces[0].lockData.locked || saved.pieces[0].lockData.owner != profile.GetLock(door).owner ||
                    System.IO.File.ReadAllText(path + ".bak") != json)
                    throw new System.InvalidOperationException("Замок двери не сохранён в обеих копиях построек");
            }
            finally
            {
                profile.ForgetLock(door);
                placed.Clear();
                DestroyImmediate(door);
            }
        }

        internal void WithTestFoundations(int count, System.Action check)
        {
            if (placed.Count != 0) throw new System.InvalidOperationException("Для проверки нужен пустой мир");
            var previous = inventory;
            var root = new GameObject("Проверка удаления построек LAN");
            root.SetActive(false);
            try
            {
                inventory = root.AddComponent<PlayerInventory>();
                testFoundationParent = root.transform;
                for (int i = 0; i < count; i++)
                    CreateBuilding(new BuildingRecord { kind = (int)Piece.Foundation,
                        position = Vector3.right * (3 * i) }, false);
                check();
            }
            finally
            {
                testFoundationParent = null;
                foreach (var piece in placed)
                    if (piece.Root && !piece.Root.IsChildOf(root.transform)) DestroyImmediate(piece.Root.gameObject);
                placed.Clear();
                inventory = previous;
                DestroyImmediate(root);
            }
        }

        internal void WithConflictingBuildings(System.Action check)
        {
            var previous = inventory;
            var root = new GameObject("Проверка совпадения ключей построек");
            root.SetActive(false);
            var first = new Placed { Root = root.transform };
            var second = new Placed { Root = new GameObject("Вторая постройка").transform,
                Position = Vector3.right * .001f, Health = 140 };
            second.Root.SetParent(root.transform, false);
            try
            {
                inventory = root.AddComponent<PlayerInventory>();
                placed.Add(first);
                placed.Add(second);
                check();
            }
            finally
            {
                placed.Remove(first);
                placed.Remove(second);
                inventory = previous;
                DestroyImmediate(root);
            }
        }

        internal void CheckBuildingLoad()
        {
            foreach (string json in new[] { "{}", "{\"version\":2,\"pieces\":[{\"kind\":0},{\"kind\":99}]}" })
            {
                try { RestoreBuildings(json); }
                catch (System.IO.InvalidDataException) { }
                if (Ready || placed.Count != 0 || NetworkBuildings() != null)
                    throw new System.InvalidOperationException("Приняты повреждённые постройки");
                SandboxNetwork.CheckAdmission(gameObject, "постройки");
            }
            var record = new BuildingRecord { decayFraction = .5f };
            var snapshot = new BuildingSave { pieces = new List<BuildingRecord> { record } };
            if (!ReadBuildingSnapshot(JsonUtility.ToJson(snapshot), out var parsed) ||
                parsed.pieces.Count != 1 || parsed.pieces[0].decayFraction != .5f)
                throw new System.InvalidOperationException("Ошибка чтения износа постройки LAN");
            foreach (var invalid in new[] { record, new BuildingRecord { tier = 5 },
                new BuildingRecord { health = 251 }, new BuildingRecord { decayFraction = 1 },
                new BuildingRecord { rotation = 4 }, new BuildingRecord { open = true } })
            {
                if (invalid != record) invalid.position = Vector3.right;
                snapshot.pieces.Add(invalid);
                if (ReadBuildingSnapshot(JsonUtility.ToJson(snapshot), out _))
                    throw new System.InvalidOperationException("Принята неверная запись постройки LAN");
                snapshot.pieces.RemoveAt(1);
            }
            RestoreBuildings("{\"version\":1,\"pieces\":[]}");
        }
#endif
        private BuildingSave CaptureBuildings()
        {
                var data = new BuildingSave { pieces = new List<BuildingRecord>() };
                foreach (var p in placed)
                {
                    if (!p.Root) continue;
                    var door = p.Root.GetComponent<WoodDoor>();
                    data.pieces.Add(new BuildingRecord { kind = (int)p.Kind, position = p.Position,
                        rotation = p.Rotation, tier = p.Tier, health = p.Health, decayFraction = p.DecayFraction, open = door && door.IsOpen, lockData = inventory.GetLock(p.Root.gameObject) });
                }

            return data;
        }
        public string NetworkBuildings() => buildingsReady ? JsonUtility.ToJson(CaptureBuildings()) : null;
        public bool ApplyNetworkBuildings(string json, bool persistHost = true)
        {
            if (!buildingsReady || !ReadBuildingSnapshot(json, out var data)) return false;
            if (data.pieces.Count > 0 && !inventory) return false;
            foreach (var piece in placed.ToArray()) RemovePiece(piece);
            foreach (var record in data.pieces) CreateBuilding(record, false);
            if (persistHost && SandboxNetwork.RequestedMode == 1) SaveBuildings();
            return true;
        }

        internal bool TryDemolishDoor(string key, string identity, Vector3 actorPosition, out string snapshot)
        {
            snapshot = NetworkBuildings();
            if (SandboxNetwork.RequestedMode != 1 || !buildingsReady || !inventory ||
                string.IsNullOrWhiteSpace(identity) || !float.IsFinite(actorPosition.sqrMagnitude) ||
                !IsValidBuildingSnapshot(snapshot)) return false;

            Placed target = null;
            foreach (var piece in placed)
                if (piece.Kind == Piece.Door && piece.Root &&
                    SandboxNetwork.BuildingKey((int)piece.Kind, piece.Rotation, piece.Position) == key)
                { target = piece; break; }
            if (target == null || (actorPosition - target.Position).sqrMagnitude > 16f ||
                !inventory.CanBuildAt(target.Position, identity)) return false;

            RemovePiece(target);
            CollapseUnsupported();
            var updated = NetworkBuildings();
            if (IsValidBuildingSnapshot(updated) && TrySaveBuildings())
            {
                snapshot = updated;
                return true;
            }

            // Restore the exact previous world if the durable write failed.
            if (!ApplyNetworkBuildings(snapshot, false))
                Debug.LogError("LAN: не удалось откатить дверь после отказа сохранения построек");
            return false;
        }

        internal const int MaxNetworkBuildings = 2000;
        internal static bool IsValidBuildingSnapshot(string json) => ReadBuildingSnapshot(json, out _);

        private static bool ReadBuildingSnapshot(string json, out BuildingSave data)
        {
            data = new BuildingSave { version = 0 };
            if (!SandboxNetwork.FitsWorldMessage(json)) return false;
            try { JsonUtility.FromJsonOverwrite(json, data); }
            catch (System.ArgumentException) { return false; }
            if (data.version != 2 || data.pieces == null || data.pieces.Count > MaxNetworkBuildings) return false;

            var keys = new HashSet<string>();
            foreach (var record in data.pieces)
            {
                if (record == null || record.kind < 0 || record.kind >= Costs.Length ||
                    record.rotation < 0 || record.rotation > 3 ||
                    !float.IsFinite(record.position.sqrMagnitude) ||
                    record.tier < 0 || record.tier >= MaxHealth.Length ||
                    record.health < 1 || record.health > MaxHealth[record.tier] ||
                    !float.IsFinite(record.decayFraction) || record.decayFraction < 0 || record.decayFraction >= 1 ||
                    (record.open && record.kind != (int)Piece.Door) ||
                    !keys.Add(SandboxNetwork.BuildingKey(record.kind, record.rotation, record.position))) return false;
                var entry = record.lockData;
                if (entry != null && !string.IsNullOrEmpty(entry.owner) &&
                    (record.kind != (int)Piece.Door || string.IsNullOrWhiteSpace(entry.owner) ||
                     entry.tier < 1 || entry.tier > 3)) return false;
            }

            return true;
        }
        internal bool TryCaptureDoor(GameObject root, out string file, out string world)
        {
            file = world = null;
            if (!root || !CanEdit || !Startup.CanWrite || SandboxNetwork.RequestedMode == 2 ||
                !placed.Exists(piece => piece.Kind == Piece.Door && piece.Root == root.transform)) return false;
            file = System.IO.Path.GetFileName(BuildingPath);
            world = NetworkBuildings();
            return SandboxNetwork.RequestedMode == 0 || IsValidBuildingSnapshot(world);
        }

        public void SaveBuildings() => TrySaveBuildings();

        private bool TrySaveBuildings()
        {
            if (!buildingsReady || !Startup.CanWrite || !inventory || !inventory.FlushHostPickup()) return false;
#if UNITY_EDITOR
            if (testRejectBuildingSave) return false;
#endif
            try
            {
                var data = CaptureBuildings();
                string temp = BuildingPath + ".tmp";
                System.IO.File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (System.IO.File.Exists(BuildingPath))
                    System.IO.File.Replace(temp, BuildingPath, BuildingPath + ".bak");
                else System.IO.File.Move(temp, BuildingPath);
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("Ошибка сохранения построек: " + e.Message); return false; }
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveBuildings(); }
        private void OnApplicationQuit() => SaveBuildings();
        private void OnDestroy()
        {
            if(preview) Destroy(preview);
            Destroy(ghost);
            foreach (var material in new[] {twig,timber,trim,stone,metal,concrete})
                if (material) Destroy(material);
            foreach(var group in visualCache.Values)foreach(var mesh in group.Values)Destroy(mesh);
        }
    }

    public sealed class WoodDoor : MonoBehaviour
    {
        private Quaternion closed;
        private Vector3 closedPosition;
        private bool open;
        private bool initialized;
        public bool IsOpen => open;
        private void Start() { if (!initialized) Initialize(false); }
        public void Initialize(bool opened) { closed=transform.rotation; closedPosition=transform.position; initialized=true; open=opened; angle=opened?90:0; ApplyAngle(); }
        private float angle;
        public void Toggle() { if(!initialized)Initialize(false); open=!open; }
        private void Update()
        {
            float target=open?90:0;
            if(Mathf.Approximately(angle,target))return;
            angle=Mathf.MoveTowards(angle,target,Time.deltaTime*300f);
            ApplyAngle();
        }
        private void ApplyAngle()
        {
            var hinge=closedPosition+closed*Vector3.left*.6f;
            transform.rotation=closed*Quaternion.Euler(0,angle,0);
            transform.position=hinge+transform.rotation*Vector3.right*.6f;
        }
    }
}
