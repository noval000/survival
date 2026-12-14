using UnityEngine;
namespace IslandSurvival.Player
{
    public static class IslandFoodSources
    {
        public static void Generate()
        {
            var terrain=Terrain.activeTerrain;
            if(!terrain)return;
            var random=new System.Random(42018);
            var origin=terrain.transform.position;
            var size=terrain.terrainData.size;
            var root=new GameObject("Island food sources");
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)shader=Shader.Find("Standard");
            if(!shader){Object.Destroy(root);return;}
            var leaves=new Material(shader){color=new Color(.19f,.36f,.12f)};
            var berries=new Material(shader){color=new Color(.55f,.08f,.12f)};
            var water=new Material(shader){color=new Color(.18f,.48f,.65f)};
            int bushes=0,springs=0;
            for(int i=0;i<5000&&(bushes<180||springs<40);i++)
            {
                float u=(float)random.NextDouble(),v=(float)random.NextDouble();
                var p=origin+new Vector3(u*size.x,0,v*size.z);
                p.y=terrain.SampleHeight(p)+origin.y;
                if(p.y<28||terrain.terrainData.GetSteepness(u,v)>18)continue;
                bool spring=springs<40&&(bushes>=180||i%5==0);
                if(!spring&&bushes>=180)continue;
                var node=new GameObject(spring?"Источник питьевой воды":"Ягодный куст");
                node.transform.SetParent(root.transform);node.transform.position=p;
                node.AddComponent<ResourceNode>().Configure(spring?ResourceKind.DrinkingWater:ResourceKind.Berries,spring?10:12);
                var collider=node.AddComponent<SphereCollider>();collider.center=Vector3.up*.45f;collider.radius=.65f;
                if(spring){Part(node.transform,PrimitiveType.Cylinder,new Vector3(0,.15f,0),new Vector3(1.2f,.15f,1.2f),water);springs++;}
                else
                {
                    for(int j=0;j<5;j++){float a=j*2.4f;Part(node.transform,PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*.3f,.45f,Mathf.Sin(a)*.3f),new Vector3(.7f,.8f,.7f),leaves);}
                    for(int j=0;j<8;j++){float a=j*2.4f;Part(node.transform,PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*.55f,.6f,Mathf.Sin(a)*.55f),Vector3.one*.12f,berries);}
                    bushes++;
                }
            }
        }
        private static void Part(Transform parent,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
            Object.Destroy(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
}
