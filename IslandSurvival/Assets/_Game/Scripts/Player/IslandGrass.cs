using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    public sealed class IslandGrass : MonoBehaviour
    {
        private const int Tile=12;
        private int Radius=>PlayerPrefs.GetInt("game.graphics",1)==0?1:PlayerPrefs.GetInt("game.graphics",1)==2?4:3;
        private int Samples=>PlayerPrefs.GetInt("game.graphics",1)==0?100:PlayerPrefs.GetInt("game.graphics",1)==2?340:260;
        private int lastQuality=-1;
        private readonly Dictionary<Vector2Int,Matrix4x4[]> patches=new Dictionary<Vector2Int,Matrix4x4[]>();
        private readonly List<Vector2Int> remove=new List<Vector2Int>();
        private Mesh mesh;
        private Material material;
        private Terrain terrain;
        private Vector2Int last=new Vector2Int(int.MinValue,int.MinValue);
        private void Start()
        {
            terrain=Terrain.activeTerrain;
            var shader=Shader.Find("IslandSurvival/Grass");
            if(!terrain||!shader||!SystemInfo.supportsInstancing){enabled=false;return;}
            material=new Material(shader){enableInstancing=true};
            mesh=new Mesh{name="Grass tuft"};
            var vertices=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<5;i++)
            {
                float angle=i*2.39996f;
                Vector3 side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 offset=side*.09f;
                int n=vertices.Count;
                vertices.Add(offset-side*.045f);vertices.Add(offset+side*.045f);
                vertices.Add(offset+side*.10f+Vector3.up*(.32f+i*.045f));
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            }
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            mesh.bounds=new Bounds(new Vector3(0,.3f,0),new Vector3(.8f,1.2f,.8f));
        }
        private void LateUpdate()
        {
            if(!mesh||!terrain)return;
            var center=new Vector2Int(Mathf.FloorToInt(transform.position.x/Tile),Mathf.FloorToInt(transform.position.z/Tile));
            int quality=PlayerPrefs.GetInt("game.graphics",1);
            if(quality!=lastQuality){patches.Clear();lastQuality=quality;last=new Vector2Int(int.MinValue,int.MinValue);}
            if(center!=last)
            {
                last=center;remove.Clear();
                foreach(var key in patches.Keys)if(Mathf.Abs(key.x-center.x)>Radius||Mathf.Abs(key.y-center.y)>Radius)remove.Add(key);
                foreach(var key in remove)patches.Remove(key);
                for(int z=-Radius;z<=Radius;z++)for(int x=-Radius;x<=Radius;x++)
                {
                    var key=center+new Vector2Int(x,z);
                    if(!patches.ContainsKey(key))patches.Add(key,Generate(key));
                }
            }
            foreach(var patch in patches.Values)if(patch.Length>0)
                Graphics.DrawMeshInstanced(mesh,0,material,patch,patch.Length,null,ShadowCastingMode.Off,false);
        }
        private Matrix4x4[] Generate(Vector2Int key)
        {
            var random=new System.Random(unchecked(key.x*73856093^key.y*19349663^42017));
            var list=new List<Matrix4x4>(Samples);
            var origin=terrain.transform.position;var size=terrain.terrainData.size;
            for(int i=0;i<Samples;i++)
            {
                float x=(key.x+(float)random.NextDouble())*Tile,z=(key.y+(float)random.NextDouble())*Tile;
                float u=(x-origin.x)/size.x,v=(z-origin.z)/size.z;
                if(u<0||u>1||v<0||v>1)continue;
                float y=terrain.SampleHeight(new Vector3(x,0,z))+origin.y;
                if(y<25||terrain.terrainData.GetSteepness(u,v)>30||Mathf.PerlinNoise(x*.08f,z*.08f)<.32f)continue;
                float scale=.65f+(float)random.NextDouble()*.8f;
                list.Add(Matrix4x4.TRS(new Vector3(x,y-.025f,z),Quaternion.Euler(0,(float)random.NextDouble()*360,0),new Vector3(scale,scale,scale)));
            }
            return list.ToArray();
        }
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
