using UnityEngine;
namespace IslandSurvival.Player
{
    public sealed class RaidProjectile : MonoBehaviour
    {
        private HouseBuilder builder;
        private bool heavy;
        private float deadline;
        private Material material;
        public static void Launch(HouseBuilder owner,Vector3 position,Vector3 velocity,bool heavy)
        {
            var go=GameObject.CreatePrimitive(heavy?PrimitiveType.Cube:PrimitiveType.Sphere);
            go.name=heavy?"Игровой заряд":"Игровая граната";
            go.transform.position=position;
            go.transform.localScale=heavy?new Vector3(.25f,.16f,.12f):Vector3.one*.16f;
            var projectile=go.AddComponent<RaidProjectile>();
            projectile.builder=owner;projectile.heavy=heavy;projectile.deadline=Time.time+(heavy?5f:3f);
            var renderer = go.GetComponent<Renderer>();
            if (ItemVisuals.Attach(go.transform, heavy ? ResourceKind.RaidCharge : ResourceKind.RaidGrenade,
                new Bounds(Vector3.zero, Vector3.one), false)) renderer.enabled = false;
            else
            {
                projectile.material = renderer.material;
                projectile.material.color = new Color(.32f,.38f,.19f);
            }
            var collider=go.GetComponent<Collider>();
            if(heavy)collider.enabled=false;
            else
            {
                foreach(var own in owner.GetComponentsInChildren<Collider>())Physics.IgnoreCollision(collider,own);
                var body=go.AddComponent<Rigidbody>();body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.linearVelocity=velocity;
            }
        }
        private void Update()
        {
            if(Time.time<deadline)return;
            if(builder)
            {
                var network=builder.GetComponent<SandboxNetwork>();
                if(network && SandboxNetwork.RequestedMode != 0)
                {
                    // In a LAN session only the host applies damage and broadcasts the
                    // accepted explosion. A guest waits for that authoritative event.
                    if(network.IsAdmittedHost)
                    {
                        if (builder.DetonateRaid(transform.position,heavy))
                        {
                            network.SendRaidEffect(transform.position,heavy);
                            RaidEffects.Play(transform.position,heavy);
                        }
                    }
                    else if(network.InitialSyncReady)
                    {
                        network.SendRaidEffect(transform.position,heavy);
                    }
                }
                else
                {
                    if (builder.DetonateRaid(transform.position,heavy))
                        RaidEffects.Play(transform.position,heavy);
                }
            }
            Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
