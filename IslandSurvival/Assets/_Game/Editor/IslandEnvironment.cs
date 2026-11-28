using UnityEngine;
using UnityEditor;

namespace IslandSurvival.Editor
{
    internal static class IslandEnvironment
    {
        public static void Generate(Terrain terrain, float sea, int seed, string root)
        {
            var data = terrain.terrainData;
            var grass = data.terrainLayers[0];
            var sand = Layer("Sand", new Color(.68f,.58f,.39f), root);
            var rock = Layer("Rock", new Color(.39f,.40f,.38f), root);
            data.terrainLayers = new[] { grass, sand, rock };
            data.alphamapResolution = 512;
            var weights = new float[512,512,3];
            for (int z=0; z<512; z++)
            for (int x=0; x<512; x++)
            {
                float u=x/511f, v=z/511f;
                float h=data.GetInterpolatedHeight(u,v);
                float slope=data.GetSteepness(u,v);
                float beach=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(sea+2,sea+10,h));
                float stone=Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,38,slope))*(1-beach);
                weights[z,x,0]=1-beach-stone;
                weights[z,x,1]=beach;
                weights[z,x,2]=stone;
            }
            data.SetAlphamaps(0,0,weights);
            var rng=new System.Random(seed+17);
            var parent=new GameObject("Environment").transform;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            var bark=Material("Bark",new Color(.25f,.15f,.08f),shader,root);
            var leaves=Material("Leaves",new Color(.12f,.29f,.12f),shader,root);
            var stoneMat=Material("Stone",new Color(.42f,.43f,.41f),shader,root);
            for(int i=0;i<1800;i++)
            {
                float u=(float)rng.NextDouble(),v=(float)rng.NextDouble();
                float h=data.GetInterpolatedHeight(u,v);
                if(h<sea+12 || data.GetSteepness(u,v)>24) continue;
                var p=new Vector3(u*data.size.x,h,v*data.size.z)+terrain.transform.position;
                if(Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f))<.025f) continue;
                bool tree=i<1400;
                if(tree && Mathf.PerlinNoise(u*12+seed%100,v*12)<.48f) continue;
                if(tree)
                {
                    float s=.8f+(float)rng.NextDouble()*.7f;
                    var trunk=Primitive(PrimitiveType.Cylinder,"Tree trunk",p+Vector3.up*2*s,new Vector3(.45f,2,.45f)*s,bark,parent);
                    Primitive(PrimitiveType.Sphere,"Tree crown",p+Vector3.up*4.5f*s,new Vector3(3,4,3)*s,leaves,trunk.transform.parent,false);
                }
                else
                {
                    float s=.5f+(float)rng.NextDouble()*1.8f;
                    var obj=Primitive(PrimitiveType.Sphere,"Rock",p+Vector3.up*s*.2f,new Vector3(s,s*.7f,s*1.2f),stoneMat,parent);
                    obj.transform.rotation=Quaternion.Euler(0,rng.Next(360),0);
                }
            }
            EditorUtility.SetDirty(data);
        }

        private static GameObject Primitive(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material mat,Transform parent,bool collider=true)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.name=name;
            obj.transform.SetParent(parent);
            obj.transform.position=position;
            obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            obj.isStatic=true;
            if(!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static Material Material(string name,Color color,Shader shader,string root)
        {
            var mat=new Material(shader){color=color,enableInstancing=true};
            AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".mat"));
            return mat;
        }

        private static TerrainLayer Layer(string name,Color color,string root)
        {
            var tex=new Texture2D(32,32);
            for(int y=0;y<32;y++)
            for(int x=0;x<32;x++)
                tex.SetPixel(x,y,color*(.85f+.25f*Mathf.PerlinNoise(x*.7f,y*.7f)));
            tex.Apply();
            AssetDatabase.CreateAsset(tex,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".asset"));
            var layer=new TerrainLayer{diffuseTexture=tex,tileSize=new Vector2(5,5)};
            AssetDatabase.CreateAsset(layer,AssetDatabase.GenerateUniqueAssetPath(root+"/"+name+".terrainlayer"));
            return layer;
        }
    }
}
