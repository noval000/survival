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
            projectile.material=go.GetComponent<Renderer>().material;
            projectile.material.color=new Color(.32f,.38f,.19f);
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
            if(builder)builder.DetonateRaid(transform.position,heavy);
            var flash=new GameObject("Вспышка");
            flash.transform.position=transform.position;
            var light=flash.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.55f,.15f);light.intensity=8;light.range=7;
            Destroy(flash,.18f);
            Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
