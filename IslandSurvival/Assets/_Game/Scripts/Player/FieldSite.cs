using System;
using System.Collections.Generic;
using UnityEngine;
using IslandSurvival.UI;

namespace IslandSurvival.Player
{
    // One record per landmark, saved atomically with the player's inventory.
    [Serializable]
    public sealed class FieldRecord
    {
        public string id;
        public long crate, scrap, returnAt;
        public bool backpack;
        public Vector3 fallen;
        public float injury;
        public bool discovered;

        internal static bool Valid(List<FieldRecord> list)
        {
            if (list==null) return true;
            if (list.Count>128) return false;
            var keys=new HashSet<string>();
            foreach (var r in list)
            {
                if (r==null || string.IsNullOrEmpty(r.id) || !keys.Add(r.id) ||
                    r.crate<0 || r.scrap<0 || r.returnAt<0 || r.injury<0 || r.injury>90 ||
                    float.IsNaN(r.injury) || float.IsNaN(r.fallen.sqrMagnitude) ||
                    float.IsInfinity(r.fallen.sqrMagnitude)) return false;
            }
            return true;
        }
    }

    public sealed class FieldSite : MonoBehaviour
    {
        private static readonly List<FieldSite> Sites = new List<FieldSite>();
        private WorldLocation marker;
        private PlayerInventory profile;
        private SurvivalVitals target;
        private FieldRecord state;
        private bool hostile;
        private string actorId;
        private GameObject actor;
        private readonly GameObject[] containers = new GameObject[3];
        private readonly Transform[] bones = new Transform[6];
        private Vector3 home, destination;
        private float nextWalk, nextAttack, escapeUntil, phase, nextTick;
        private long nextRefresh;
        private Terrain terrain;
        private SandboxNetwork network;
        private DropPersistence drops;
        private Vector3 remotePosition;
        private float nextPose, remoteYaw, remoteSeen, remoteSwing;
        private bool remote;
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private void OnEnable() => Sites.Add(this);
        private void OnDisable() => Sites.Remove(this);

        private void Start()
        {
            terrain = Terrain.activeTerrain;
            marker = GetComponent<WorldLocation>();
            if (!terrain || !marker) { enabled = false; return; }
            hostile = marker.Kind == LocationKind.MountainLookout || marker.Kind == LocationKind.DryRuins ||
                marker.Kind == LocationKind.CoastalWreck;
            actorId = hostile ? "raider" : "traveller";
            home = Ground(transform.position + Vector3.right*4.65f);
            remote = SandboxNetwork.RequestedMode==2;
            if (Application.isBatchMode) return;
            var p = Ground(transform.position + new Vector3(0,0,3.8f));
            var landmark = FieldModels.Spawn(LocationCatalog.Get(marker.Kind).Id, transform, p);
            if (landmark && SandboxNetwork.RequestedMode == 0)
            {
                // Keep the walkable tent centre open. Don't add client-only obstacles on network maps.
                switch (marker.Kind)
                {
                    case LocationKind.ForestCamp:
                        Obstacle(landmark, new Vector3(-1.32f,.48f,0), new Vector3(.66f,1.05f,3.36f));
                        Obstacle(landmark, new Vector3(1.32f,.48f,0), new Vector3(.66f,1.05f,3.36f));
                        break;
                    case LocationKind.MountainLookout:
                        for (int i = 0; i < 4; i++)
                            Obstacle(landmark,new Vector3(i%2==0?1.28f:-1.28f,2f,i<2?1.28f:-1.28f),new Vector3(.32f,5.1f,.32f));
                        break;
                    case LocationKind.DryRuins: Obstacle(landmark,Vector3.up*.83f,new Vector3(4.2f,2.1f,.49f)); break;
                    case LocationKind.CoastalWreck: Obstacle(landmark,Vector3.up*.31f,new Vector3(4.5f,.85f,1.6f)); break;
                    default: Obstacle(landmark,Vector3.up*1.35f,new Vector3(3.43f,3.24f,2.66f)); break;
                }
            }
        }

        private static void Obstacle(GameObject obj, Vector3 center, Vector3 size)
        {
            var c = obj.AddComponent<BoxCollider>();
            c.center = center; c.size = size;
        }

        private Vector3 Ground(Vector3 p)
        {
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        private void OpenSite()
        {
            var player = IslandLocations.Player;
            if (!player || remote) return;
            profile = player.GetComponent<PlayerInventory>();
            target = player.GetComponent<SurvivalVitals>();
            var p = transform.position;
            string key=FormattableString.Invariant($"{(int)marker.Kind}/{p.x:F1}/{p.z:F1}");
            if (SandboxNetwork.RequestedMode==1)
            {
                network=player.GetComponent<SandboxNetwork>();
                drops=player.GetComponent<DropPersistence>();
                if (!network || !network.IsAdmittedHost || !drops || !drops.Ready) return;
                state=drops.RecordFor(key);
                Refresh(Now);
                return;
            }
            if (!profile || !profile.LocalWorldReady || !target) return;
            state = profile.RecordFor(key);
            if (state.discovered) marker.Discover();
            containers[0] = FieldModels.Spawn("supply_crate",transform,Ground(p + new Vector3(-2.2f,0,1.23f)));
            containers[1] = FieldModels.Spawn("scrap_heap",transform,Ground(p + new Vector3(2.33f,0,-.8f)));
            if (containers[0]) Obstacle(containers[0],Vector3.up*.32f,new Vector3(1,.66f,.73f));
            if (containers[1]) Obstacle(containers[1],Vector3.up*.36f,new Vector3(.91f,.72f,.55f));
            Refresh(Now);
        }

        private void Refresh(long now)
        {
            nextRefresh = now+1;
            if (containers[0]) containers[0].SetActive(state.crate <= now);
            if (containers[1]) containers[1].SetActive(state.scrap <= now);
            if (state.returnAt <= now)
            {
                state.backpack = false;
                if (!actor) MakeActor(home);
            }
            if (network) return;
            if (state.backpack && !containers[2])
                containers[2] = FieldModels.Spawn("field_pack",transform,state.fallen);
            if (containers[2]) containers[2].SetActive(state.backpack);
        }

        private void MakeActor(Vector3 spawn)
        {
            if (Application.isBatchMode)
            {
                actor=new GameObject(actorId);
                actor.transform.SetParent(transform,false);
                actor.transform.position=spawn;
            }
            else actor=FieldModels.Spawn(actorId,transform,spawn);
            if (!actor) { enabled=false; return; }
            var body=actor.AddComponent<CapsuleCollider>();
            body.center=new Vector3(0,.87f,0); body.height=1.74f; body.radius=.31f;
            int i=0;
            foreach (string side in new[] {"L","R"})
            {
                bones[i++]=actor.transform.Find(actorId+"_arm"+side);
                var leg=actor.transform.Find(actorId+"_leg"+side);
                bones[i++]=leg;
                bones[i++]=leg ? leg.Find(actorId+"_shin"+side) : null;
            }
            destination=spawn;
        }

        internal void Pose(Vector3 position, float angle, byte action)
        {
            if (!remote || !terrain) return;
            remoteSeen=Time.time;
            if (action==0)
            {
                if (actor) actor.SetActive(false);
                return;
            }
            if (!actor) MakeActor(position);
            if (!actor) return;
            if (!actor.activeSelf) { actor.transform.position=position; actor.SetActive(true); }
            remotePosition=position;
            remoteYaw=angle;
            if (action==2) remoteSwing=Time.time+.22f;
        }

        private void UpdateRemote()
        {
            if (!actor || !actor.activeSelf) return;
            if (Time.time-remoteSeen>2f) { actor.SetActive(false); return; }
            var tr=actor.transform;
            float distance=Vector3.Distance(tr.position,remotePosition);
            tr.position=Vector3.MoveTowards(tr.position,remotePosition,Time.deltaTime*3.1f);
            tr.rotation=Quaternion.RotateTowards(tr.rotation,Quaternion.Euler(0,remoteYaw,0),Time.deltaTime*380f);
            Animate(distance>.02f,Mathf.Min(2.85f,distance*12f),remoteSwing>Time.time);
        }

        private void Restock(long now)
        {
            // Network containers are authoritative world drops, so taking one follows the
            // existing receipt, capacity and return protocol even for two simultaneous guests.
            var p=transform.position;
            if (state.crate<=now)
            {
                state.crate=now+1200;
                var kind=hostile ? ResourceKind.Ferrule : ResourceKind.Webbing;
                if (!drops.DepositFieldLoot(0,Ground(p+new Vector3(-2.2f,0,1.23f))+Vector3.up*.34f,
                    kind,hostile?3:2,state.crate)) state.crate=0;
            }
            if (state.scrap<=now)
            {
                state.scrap=now+900;
                if (!drops.DepositFieldLoot(1,Ground(p+new Vector3(2.33f,0,-.8f))+Vector3.up*.42f,
                    ResourceKind.Scrap,4,state.scrap)) state.scrap=0;
            }
        }

        private void Update()
        {
            if (!terrain || (GamePause.Paused && SandboxNetwork.RequestedMode==0)) return;
            if (remote) { UpdateRemote(); return; }
            if (SandboxNetwork.RequestedMode==1 && state!=null && (!network || !network.IsAdmittedHost)) return;
            if (state==null) { OpenSite(); return; }
            if (Time.time<nextTick) return;
            ulong victim=0;
            Vector3 feet;
            if (network)
            {
                if (!network.FieldTarget(transform.position,out victim,out feet))
                { SleepActor(); return; }
            }
            else
            {
                if (!target || !profile || !profile.LocalWorldReady || target.Health<=0) return;
                if (marker.Discovered) state.discovered=true;
                feet=target.transform.position;
            }
            float range=(feet-transform.position).sqrMagnitude;
            if (range>75f*75f) { SleepActor(); return; }
            if (actor && !actor.activeSelf) actor.SetActive(true);
            long now=Now;
            if (now>=nextRefresh)
            {
                if (network) Restock(now);
                Refresh(now);
            }
            if (network && Time.time>=nextPose)
            {
                nextPose=Time.time+.14f;
                network.BroadcastField(transform.position, actor ? actor.transform : null,nextAttack-Time.time>1.17f);
            }
            if (!actor || range>48f*48f) return;
            var tr=actor.transform;
            var pos = tr.position;
            Vector3 delta = feet - pos;
            float dist = delta.magnitude;
            bool chase = hostile && dist < 14f && range < 23f*23f &&
                !Physics.Raycast(pos + Vector3.up*1.17f, delta.normalized, Mathf.Max(.01f,dist-.57f), ~0, QueryTriggerInteraction.Ignore);
            if (chase)
            {
                destination = feet;
                if (dist < 1.65f && Time.time >= nextAttack)
                {
                    if (network) network.FieldDamage(victim,9f);
                    else target.Damage(9f);
                    nextAttack = Time.time + 1.55f;
                }
            }
            else if (Time.time < escapeUntil) destination = home - delta.normalized*8f;
            else if (Time.time >= nextWalk)
            {
                float t = Time.time * .61f + home.x;
                destination = home + new Vector3(Mathf.Cos(t),0,Mathf.Sin(t))*4.3f;
                nextWalk = Time.time + 5.4f;
            }
            Vector3 direction = Vector3.ProjectOnPlane(destination - pos,Vector3.up);
            if (direction.sqrMagnitude > .001f)
                tr.rotation = Quaternion.RotateTowards(tr.rotation,Quaternion.LookRotation(direction),Time.deltaTime*320f);
            float speed = chase || Time.time < escapeUntil ? 2.85f : 1.04f;
            bool walking = direction.magnitude > (chase ? 1.26f : .23f);
            if (walking)
            {
                Vector3 p = Ground(pos + direction.normalized * (speed * Mathf.Min(.06f,Time.deltaTime)));
                if (p.y > terrain.transform.position.y + IslandLocations.SeaLevel && Mathf.Abs(p.y-pos.y)<.19f &&
                    !Physics.SphereCast(pos+Vector3.up*.78f,.24f,direction.normalized,out _, .24f, ~0, QueryTriggerInteraction.Ignore))
                    tr.position = p;
                else { walking = false; nextWalk = 0f; }
            }
            Animate(walking,speed,nextAttack-Time.time>1.17f);
        }

        private void SleepActor()
        {
            if (actor && actor.activeSelf) actor.SetActive(false);
            nextTick=Time.time+.55f;
        }

        private void Animate(bool walking,float speed,bool attacking)
        {
            phase += Time.deltaTime*speed*5.2f;
            for (int i = 0; i < 6; i+=3)
            {
                float gait = walking ? Mathf.Sin(phase)*(i==0 ? 1 : -1) : 0f;
                float swing = i==3 && attacking ? 65f : 0f;
                if (bones[i]) bones[i].localRotation = Quaternion.Euler(23f*gait - swing,0,0);
                if (bones[i+1]) bones[i+1].localRotation = Quaternion.Euler(-28f*gait,0,0);
                if (bones[i+2]) bones[i+2].localRotation = Quaternion.Euler(Mathf.Max(0,36f*gait),0,0);
            }
        }

        internal static bool Strike(Ray ray, ResourceKind? item)
        {
            if (!Physics.Raycast(ray,out var hit,3f,~0,QueryTriggerInteraction.Ignore)) return false;
            var site = hit.collider.GetComponentInParent<FieldSite>();
            if (!site || !site.actor || hit.collider.gameObject != site.actor) return false;
            float damage = SandboxNetwork.MeleeDamage(item.HasValue ? (int)item.Value : -1);
            if (damage <= 0) return false;
            if (site.remote)
            {
                var player=IslandLocations.Player;
                var client=player ? player.GetComponent<SandboxNetwork>() : null;
                return client && client.RequestFieldStrike(ray,item);
            }
            if (site.state==null || (site.network ? !site.network.IsAdmittedHost : !site.profile || !site.profile.LocalWorldReady))
                return false;
            var record = site.state;
            float health = site.hostile ? 90f : 65f;
            if (record.injury+damage < health)
            {
                record.injury += damage;
                if (!site.hostile) site.escapeUntil = Time.time+4f;
                return true;
            }
            var corpse = site.actor.transform.position;
            long previous = record.returnAt;
            float injury = record.injury;
            record.returnAt = Now+1200;
            record.backpack = !site.network;
            record.injury = 0;
            record.fallen = corpse;
            bool committed=site.network
                ? site.drops.DepositFieldLoot(2,corpse+Vector3.up*.32f,
                    site.hostile ? ResourceKind.Ferrule : ResourceKind.Webbing,2,record.returnAt)
                : site.profile.SaveField();
            if (!committed)
            {
                record.injury = injury; record.returnAt = previous; record.backpack = false;
                return false;
            }
            site.actor.SetActive(false);
            Destroy(site.actor);
            site.actor = null;
            if (site.network) site.network.BroadcastField(site.transform.position,null,false);
            if (site.containers[2]) site.containers[2].transform.position = corpse;
            site.Refresh(Now);
            return true;
        }

        internal static FieldSite Nearby(Transform eye, out int index)
        {
            float best = 3.4f*3.4f;
            index = -1;
            FieldSite result = null;
            foreach (var site in Sites)
            {
                if (!site || site.state == null) continue;
                for (int i = 0; i < 3; i++)
                {
                    var obj = site.containers[i];
                    if (!obj || !obj.activeInHierarchy) continue;
                    Vector3 delta = obj.transform.position + Vector3.up*.35f - eye.position;
                    float dist = delta.sqrMagnitude;
                    if (dist >= best || Vector3.Dot(delta.normalized,eye.forward)<-.12f) continue;
                    if (Physics.Raycast(eye.position, delta.normalized, out var hit, delta.magnitude, ~0,
                        QueryTriggerInteraction.Ignore) && hit.collider.gameObject != obj) continue;
                    result = site; best = dist; index = i;
                }
            }
            return result;
        }

        internal string Prompt(int i) => i == 2 ? "Забрать рюкзак" : i == 1 ? "Разобрать лом" : "Обыскать ящик";

        internal void Search(int i)
        {
            if (i<0 || i>=3 || !containers[i] || !containers[i].activeInHierarchy || !profile.LocalWorldReady) return;
            var parts = i==1 ? new LootEntry(ResourceKind.Scrap,4) : i==0 ?
                new LootEntry(ResourceKind.Ferrule,2) : new LootEntry(ResourceKind.Webbing,2);
            var supplies = i==1 ? new LootEntry(ResourceKind.Metal,6) : i==0 ?
                new LootEntry(ResourceKind.Webbing,2) : hostile ?
                new LootEntry(ResourceKind.Ferrule,1) : new LootEntry(ResourceKind.Bandage,2);
            long now = Now;
            long oldCrate = state.crate, oldScrap = state.scrap;
            bool oldBag = state.backpack;
            if (i==2) state.backpack = false;
            else if (i==1) state.scrap = now+900;
            else state.crate = now+1200;
            if (!profile.SaveField(parts,supplies))
            {
                state.crate = oldCrate; state.scrap = oldScrap; state.backpack = oldBag;
            }
            Refresh(now);
        }
    }
}
