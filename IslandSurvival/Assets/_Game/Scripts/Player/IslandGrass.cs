using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    public sealed class IslandGrass : MonoBehaviour
    {
        private sealed class GrassPatch
        {
            public readonly Matrix4x4[] matrices;
            public readonly int count;
            public GrassPatch(Matrix4x4[] matrices, int count) { this.matrices = matrices; this.count = count; }
        }
        private const int Tile=12;
        private const int MaxInstancesPerBatch=1023;
        private const int MaxTilesGeneratedPerFrame=2;
        private static int RadiusForQuality(int quality)=>quality==0?1:quality==2?4:3;
        private static int SamplesForQuality(int quality)=>quality==0?100:quality==2?340:260;
        private int Radius=>RadiusForQuality(PlayerPrefs.GetInt("game.graphics",1));
        private int Samples=>SamplesForQuality(PlayerPrefs.GetInt("game.graphics",1));
        private int lastQuality=-1;
        private readonly Dictionary<Vector2Int,GrassPatch> patches=new Dictionary<Vector2Int,GrassPatch>();
        private readonly List<Vector2Int> remove=new List<Vector2Int>();
        private readonly List<Vector2Int> pending=new List<Vector2Int>();
        private readonly List<Vector2Int> candidates=new List<Vector2Int>();
        private Mesh mesh;
        private Material material;
        private Terrain terrain;
        private readonly Matrix4x4[] drawBatch=new Matrix4x4[MaxInstancesPerBatch];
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
            if(quality!=lastQuality){patches.Clear();pending.Clear();lastQuality=quality;last=new Vector2Int(int.MinValue,int.MinValue);}
            if(center!=last)
            {
                last=center;remove.Clear();pending.Clear();candidates.Clear();
                foreach(var key in patches.Keys)if(Mathf.Abs(key.x-center.x)>Radius||Mathf.Abs(key.y-center.y)>Radius)remove.Add(key);
                foreach(var key in remove)patches.Remove(key);
                var terrainOrigin=terrain.transform.position;
                var terrainSize=terrain.terrainData.size;
                int minX=Mathf.Max(-Radius,Mathf.FloorToInt(terrainOrigin.x/Tile)-center.x);
                int maxX=Mathf.Min(Radius,Mathf.CeilToInt((terrainOrigin.x+terrainSize.x)/Tile)-1-center.x);
                int minZ=Mathf.Max(-Radius,Mathf.FloorToInt(terrainOrigin.z/Tile)-center.y);
                int maxZ=Mathf.Min(Radius,Mathf.CeilToInt((terrainOrigin.z+terrainSize.z)/Tile)-1-center.y);
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
                {
                    var key=center+new Vector2Int(x,z);
                    if(!patches.ContainsKey(key))candidates.Add(key);
                }
                candidates.Sort((a,b)=>CompareByDistance(a,b,center));
                pending.AddRange(candidates);
                candidates.Clear();
            }
            int generated=Mathf.Min(MaxTilesGeneratedPerFrame,pending.Count);
            for(int i=0;i<generated;i++)
            {
                var key=pending[0];pending.RemoveAt(0);
                if(!patches.ContainsKey(key)&&Mathf.Abs(key.x-center.x)<=Radius&&Mathf.Abs(key.y-center.y)<=Radius)
                {
                    var matrices = new Matrix4x4[Samples];
                    int count = Generate(key, matrices);
                    patches.Add(key, new GrassPatch(matrices, count));
                }
            }
            foreach(var patch in patches.Values)
                for(int start=0;start<patch.count;start+=MaxInstancesPerBatch)
                {
                    int count=Mathf.Min(MaxInstancesPerBatch,patch.count-start);
                    System.Array.Copy(patch.matrices,start,drawBatch,0,count);
                    Graphics.DrawMeshInstanced(mesh,0,material,drawBatch,count,null,ShadowCastingMode.Off,false);
                }
        }
        private int Generate(Vector2Int key, Matrix4x4[] output)
        {
            if (output == null || output.Length == 0) return 0;
            var random=new System.Random(unchecked(key.x*73856093^key.y*19349663^42017));
            int count=0;
            var origin=terrain.transform.position;var size=terrain.terrainData.size;
            for(int i=0;i<Mathf.Min(Samples,output.Length);i++)
            {
                float x=(key.x+(float)random.NextDouble())*Tile,z=(key.y+(float)random.NextDouble())*Tile;
                float u=(x-origin.x)/size.x,v=(z-origin.z)/size.z;
                if(u<0||u>1||v<0||v>1)continue;
                float y=terrain.SampleHeight(new Vector3(x,0,z))+origin.y;
                if(y<25||terrain.terrainData.GetSteepness(u,v)>30||Mathf.PerlinNoise(x*.08f,z*.08f)<.32f)continue;
                float scale=.65f+(float)random.NextDouble()*.8f;
                output[count++]=Matrix4x4.TRS(new Vector3(x,y-.025f,z),Quaternion.Euler(0,(float)random.NextDouble()*360,0),new Vector3(scale,scale,scale));
            }
            return count;
        }
        private static int CompareByDistance(Vector2Int a,Vector2Int b,Vector2Int center)
        {
            int distanceA=Mathf.Max(Mathf.Abs(a.x-center.x),Mathf.Abs(a.y-center.y));
            int distanceB=Mathf.Max(Mathf.Abs(b.x-center.x),Mathf.Abs(b.y-center.y));
            if(distanceA!=distanceB)return distanceA.CompareTo(distanceB);
            int row=a.y.CompareTo(b.y);
            return row!=0?row:a.x.CompareTo(b.x);
        }
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}

#if UNITY_EDITOR
        internal static int RadiusForQualityCheck(int quality)=>RadiusForQuality(quality);
        internal static int SamplesForQualityCheck(int quality)=>SamplesForQuality(quality);
        internal static int BatchCountForCheck(int instances)=>instances<=0?0:(instances+MaxInstancesPerBatch-1)/MaxInstancesPerBatch;
        public static void CheckGrassStreaming()
        {
            if(RadiusForQuality(-1)!=3||RadiusForQuality(0)!=1||RadiusForQuality(1)!=3||RadiusForQuality(2)!=4||RadiusForQuality(3)!=3||
                SamplesForQuality(0)!=100||SamplesForQuality(1)!=260||SamplesForQuality(2)!=340||
                BatchCountForCheck(0)!=0||BatchCountForCheck(1)!=1||BatchCountForCheck(1023)!=1||BatchCountForCheck(1024)!=2||BatchCountForCheck(2047)!=3||
                TilesGeneratedPerFrameForCheck(0)!=0||TilesGeneratedPerFrameForCheck(1)!=1||TilesGeneratedPerFrameForCheck(25)!=2||
                CompareByDistance(new Vector2Int(0,0),new Vector2Int(1,0),Vector2Int.zero)>=0||
                CompareByDistance(new Vector2Int(1,0),new Vector2Int(0,1),Vector2Int.zero)>=0||
                MatrixCapacityForQualityCheck(0)!=100||MatrixCapacityForQualityCheck(1)!=260||
                MatrixCapacityForQualityCheck(2)!=340||MatrixBytesForQualityCheck(2)!=21760||
                ResidentMatrixBytesForQualityCheck(0)!=57600||ResidentMatrixBytesForQualityCheck(1)!=815360||
                ResidentMatrixBytesForQualityCheck(2)!=1762560||
                MatrixCountAfterFilteringForCheck(350,340)!=340||MatrixCountAfterFilteringForCheck(-1,340)!=0)
                throw new System.InvalidOperationException("Некорректные лимиты потоковой отрисовки травы");
        }
        internal static int TilesGeneratedPerFrameForCheck(int pendingCount)=>Mathf.Min(MaxTilesGeneratedPerFrame,Mathf.Max(0,pendingCount));
        internal static int MatrixCapacityForQualityCheck(int quality)=>SamplesForQuality(quality);
        internal static int MatrixBytesForQualityCheck(int quality)=>MatrixCapacityForQualityCheck(quality)*16*sizeof(float);
        internal static int ResidentMatrixBytesForQualityCheck(int quality)=>(2*RadiusForQuality(quality)+1)*(2*RadiusForQuality(quality)+1)*MatrixBytesForQualityCheck(quality);
        internal static int MatrixCountAfterFilteringForCheck(int accepted,int capacity)=>Mathf.Clamp(accepted,0,Mathf.Max(0,capacity));
#endif
    }
}
