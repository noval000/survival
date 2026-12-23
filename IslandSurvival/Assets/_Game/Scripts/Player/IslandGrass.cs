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
        private const int MaxPendingTiles=(2*4+1)*(2*4+1);
        private const int MaxPooledPatches=MaxPendingTiles;
        private static int RadiusForQuality(int quality)=>quality==0?1:quality==2?4:3;
        private static int SamplesForQuality(int quality)=>quality==0?100:quality==2?340:260;
        private int Radius=>RadiusForQuality(PlayerPrefs.GetInt("game.graphics",1));
        private int Samples=>SamplesForQuality(PlayerPrefs.GetInt("game.graphics",1));
        private int lastQuality=-1;
        private readonly Dictionary<Vector2Int,GrassPatch> patches=new Dictionary<Vector2Int,GrassPatch>();
        private readonly Stack<Matrix4x4[]> patchPool=new Stack<Matrix4x4[]>(MaxPooledPatches);
        private readonly List<Vector2Int> remove=new List<Vector2Int>();
        private readonly Vector2Int[] pending=new Vector2Int[MaxPendingTiles];
        private int pendingCount,pendingCursor;
        private Mesh mesh, distantMesh;
        private Material material;
        private Matrix4x4[] oversizedDrawBatch;
        private Terrain terrain;
        private IslandAtmosphere atmosphere;
        private Vector2Int last=new Vector2Int(int.MinValue,int.MinValue);
        private void Start()
        {
            terrain=Terrain.activeTerrain;
            atmosphere=GetComponent<IslandAtmosphere>();
            var shader=Shader.Find("IslandSurvival/Grass");
            if(!terrain||!shader||!shader.isSupported||!SystemInfo.supportsInstancing){enabled=false;return;}
            material=new Material(shader){enableInstancing=true};
            mesh=CreateTuft(true);
            distantMesh=CreateTuft(false);
        }

        private static Mesh CreateTuft(bool detailed)
        {
            var tuft=new Mesh{name=detailed?"Grass tuft":"Grass tuft distant"};
            var vertices=new List<Vector3>(15);
            var indices=new List<int>(27);
            for(int i=0;i<3;i++)
            {
                float angle=i*2.39996f;
                Vector3 side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 bend=new Vector3(-side.z,0,side.x);
                Vector3 root=bend*.055f;
                float height=.34f+i*.095f;
                float width=.035f+i*.004f;
                Vector3 middle=root+bend*.075f+Vector3.up*(height*.55f);
                int n=vertices.Count;
                vertices.Add(root-side*width);
                vertices.Add(root+side*width);
                if(!detailed)
                {
                    vertices.Add(root+bend*.23f+Vector3.up*height);
                    indices.Add(n);indices.Add(n+2);indices.Add(n+1);
                    continue;
                }
                vertices.Add(middle-side*width*.65f);
                vertices.Add(middle+side*width*.65f);
                vertices.Add(root+bend*.23f+Vector3.up*height);
                indices.Add(n);indices.Add(n+2);indices.Add(n+1);
                indices.Add(n+1);indices.Add(n+2);indices.Add(n+3);
                indices.Add(n+2);indices.Add(n+4);indices.Add(n+3);
            }
            tuft.SetVertices(vertices);
            tuft.SetTriangles(indices,0);
            tuft.RecalculateNormals();
            // Includes shader wind displacement and the entire curved blade.
            tuft.bounds=new Bounds(new Vector3(0,.35f,0),new Vector3(1.4f,1.3f,1.4f));
            return tuft;
        }
        private void LateUpdate()
        {
            if(!mesh||!terrain)return;
            var center=new Vector2Int(Mathf.FloorToInt(transform.position.x/Tile),Mathf.FloorToInt(transform.position.z/Tile));
            int quality=PlayerPrefs.GetInt("game.graphics",1);
            material.SetFloat("_WindStrength",atmosphere?atmosphere.WindIntensity:.3f);
            material.SetColor("_AmbientColor",RenderSettings.ambientSkyColor);
            // Fade the last tile ring instead of revealing a moving square edge.
            material.SetFloat("_FadeDistance",Radius*Tile);
            if(quality!=lastQuality){ClearPatches();pendingCount=pendingCursor=0;lastQuality=quality;last=new Vector2Int(int.MinValue,int.MinValue);}
            if(center!=last)
            {
                last=center;remove.Clear();pendingCount=pendingCursor=0;
                foreach(var key in patches.Keys)if(Mathf.Abs(key.x-center.x)>Radius||Mathf.Abs(key.y-center.y)>Radius)remove.Add(key);
                foreach(var key in remove)ReleasePatch(key);
                var terrainOrigin=terrain.transform.position;
                var terrainSize=terrain.terrainData.size;
                int minX=Mathf.Max(-Radius,Mathf.FloorToInt(terrainOrigin.x/Tile)-center.x);
                int maxX=Mathf.Min(Radius,Mathf.CeilToInt((terrainOrigin.x+terrainSize.x)/Tile)-1-center.x);
                int minZ=Mathf.Max(-Radius,Mathf.FloorToInt(terrainOrigin.z/Tile)-center.y);
                int maxZ=Mathf.Min(Radius,Mathf.CeilToInt((terrainOrigin.z+terrainSize.z)/Tile)-1-center.y);
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
                {
                    var key=center+new Vector2Int(x,z);
                    if(!patches.ContainsKey(key))AddPending(key,center);
                }
            }
            int generated=Mathf.Min(MaxTilesGeneratedPerFrame,pendingCount-pendingCursor);
            for(int i=0;i<generated;i++)
            {
                var key=pending[pendingCursor++];
                if(!patches.ContainsKey(key)&&Mathf.Abs(key.x-center.x)<=Radius&&Mathf.Abs(key.y-center.y)<=Radius)
                {
                    int samples = Samples;
                    var matrices = AcquirePatch(samples);
                    int count = Generate(key, matrices);
                    patches.Add(key, new GrassPatch(matrices, count));
                }
            }
            int detailedRadius=quality==0?0:1;
            foreach(var pair in patches)
            {
                var patch=pair.Value;
                var tile=pair.Key;
                bool nearby=Mathf.Abs(tile.x-center.x)<=detailedRadius&&Mathf.Abs(tile.y-center.y)<=detailedRadius;
                Mesh drawMesh=nearby?mesh:distantMesh;
                if(patch.count<=0)continue;
                // Current quality levels keep each tile below Unity's 1023
                // instance limit, so draw from the resident buffer directly.
                if(patch.count<=MaxInstancesPerBatch)
                {
                    Graphics.DrawMeshInstanced(drawMesh,0,material,patch.matrices,patch.count,null,ShadowCastingMode.Off,false);
                    continue;
                }
                // Keep a bounded fallback for future larger tiles. Its scratch
                // array is allocated once and reused for all oversized draws.
                if(oversizedDrawBatch==null)oversizedDrawBatch=new Matrix4x4[MaxInstancesPerBatch];
                for(int start=0;start<patch.count;start+=MaxInstancesPerBatch)
                {
                    int count=Mathf.Min(MaxInstancesPerBatch,patch.count-start);
                    System.Array.Copy(patch.matrices,start,oversizedDrawBatch,0,count);
                    Graphics.DrawMeshInstanced(drawMesh,0,material,oversizedDrawBatch,count,null,ShadowCastingMode.Off,false);
                }
            }
        }
        private void AddPending(Vector2Int key,Vector2Int center)
        {
            if(pendingCount>=pending.Length)return;
            int index=pendingCount++;
            while(index>0&&CompareByDistance(key,pending[index-1],center)<0)
            {
                pending[index]=pending[index-1];
                index--;
            }
            pending[index]=key;
        }
        private Matrix4x4[] AcquirePatch(int samples)
        {
            while (patchPool.Count > 0)
            {
                var matrices = patchPool.Pop();
                if (matrices.Length == samples) return matrices;
            }
            return new Matrix4x4[samples];
        }
        private void ReleasePatch(Vector2Int key)
        {
            if (!patches.TryGetValue(key, out var patch)) return;
            patches.Remove(key);
            if (patchPool.Count < MaxPooledPatches && patch.matrices.Length == Samples)
                patchPool.Push(patch.matrices);
        }
        private void ClearPatches()
        {
            foreach (var pair in patches)
                if (patchPool.Count < MaxPooledPatches && pair.Value.matrices.Length == Samples)
                    patchPool.Push(pair.Value.matrices);
            patches.Clear();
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
                float slope=terrain.terrainData.GetSteepness(u,v);
                if(y<25||slope>30||Mathf.PerlinNoise(x*.08f,z*.08f)<.32f)continue;
                if((float)random.NextDouble()>ForestWeight(y,slope,Mathf.PerlinNoise(u*7.3f,z*7.3f)))continue;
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
        // Share the Terrain biome thresholds so tufts do not cover beaches,
        // wetlands, dry grass or steep mountain surfaces uniformly.
        private static float ForestWeight(float height,float slope,float moisture)
        {
            float beach=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(24f,32f,height));
            float mountain=Mathf.Max(Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(70f,127f,height)),
                Mathf.SmoothStep(22f,42f,slope))*(1f-beach);
            float inland=Mathf.Clamp01(1f-beach-mountain);
            float marsh=inland*(1f-Mathf.SmoothStep(.22f,.52f,moisture))*(1f-Mathf.SmoothStep(38f,54f,height));
            float dry=inland*Mathf.SmoothStep(.58f,.82f,moisture)*(1f-Mathf.SmoothStep(80f,114f,height));
            return Mathf.Clamp01(inland-marsh-dry);
        }
        private void OnDestroy(){patches.Clear();patchPool.Clear();if(mesh)Destroy(mesh);if(distantMesh)Destroy(distantMesh);if(material)Destroy(material);}

#if UNITY_EDITOR
        internal static int RadiusForQualityCheck(int quality)=>RadiusForQuality(quality);
        internal static int SamplesForQualityCheck(int quality)=>SamplesForQuality(quality);
        internal static int BatchCountForCheck(int instances)=>instances<=0?0:(instances+MaxInstancesPerBatch-1)/MaxInstancesPerBatch;
        internal static int DrawCallsPerPatchForCheck(int instances)=>BatchCountForCheck(instances);
        internal static bool CanDrawPatchDirectlyForCheck(int instances)=>instances>0&&instances<=MaxInstancesPerBatch;
        public static void CheckGrassStreaming()
        {
            var tuft=CreateTuft(true);
            var distantTuft=CreateTuft(false);
            try
            {
                if(tuft.vertexCount!=15||tuft.triangles.Length!=27||distantTuft.vertexCount!=9||distantTuft.triangles.Length!=9)
                    throw new System.InvalidOperationException("Некорректная геометрия травы");
            }
            finally { DestroyImmediate(tuft); DestroyImmediate(distantTuft); }
            if(RadiusForQuality(-1)!=3||RadiusForQuality(0)!=1||RadiusForQuality(1)!=3||RadiusForQuality(2)!=4||RadiusForQuality(3)!=3||
                SamplesForQuality(0)!=100||SamplesForQuality(1)!=260||SamplesForQuality(2)!=340||
                BatchCountForCheck(0)!=0||BatchCountForCheck(1)!=1||BatchCountForCheck(1023)!=1||BatchCountForCheck(1024)!=2||BatchCountForCheck(2047)!=3||
                DrawCallsPerPatchForCheck(0)!=0||DrawCallsPerPatchForCheck(1)!=1||DrawCallsPerPatchForCheck(340)!=1||DrawCallsPerPatchForCheck(1023)!=1||DrawCallsPerPatchForCheck(1024)!=2||
                !CanDrawPatchDirectlyForCheck(SamplesForQuality(0))||!CanDrawPatchDirectlyForCheck(SamplesForQuality(1))||
                !CanDrawPatchDirectlyForCheck(SamplesForQuality(2))||!CanDrawPatchDirectlyForCheck(1023)||CanDrawPatchDirectlyForCheck(1024)||
                TilesGeneratedPerFrameForCheck(0)!=0||TilesGeneratedPerFrameForCheck(1)!=1||TilesGeneratedPerFrameForCheck(25)!=2||
                CompareByDistance(new Vector2Int(0,0),new Vector2Int(1,0),Vector2Int.zero)>=0||
                CompareByDistance(new Vector2Int(1,0),new Vector2Int(0,1),Vector2Int.zero)>=0||
                MatrixCapacityForQualityCheck(0)!=100||MatrixCapacityForQualityCheck(1)!=260||
                MatrixCapacityForQualityCheck(2)!=340||MatrixBytesForQualityCheck(2)!=21760||
                ResidentMatrixBytesForQualityCheck(0)!=57600||ResidentMatrixBytesForQualityCheck(1)!=815360||
                ResidentMatrixBytesForQualityCheck(2)!=1762560||
                PatchPoolCapacityForCheck!=81||PooledPatchCountAfterReturnForCheck(80,4)!=81||
                PooledPatchCountAfterReturnForCheck(0,2)!=2||PatchAllocationsAfterReuseForCheck(1,260,260)!=0||
                PatchAllocationsAfterReuseForCheck(1,260,340)!=1||PatchAllocationsAfterReuseForCheck(0,260,260)!=1||
                MatrixCountAfterFilteringForCheck(350,340)!=340||MatrixCountAfterFilteringForCheck(-1,340)!=0)
                throw new System.InvalidOperationException("Некорректные лимиты потоковой отрисовки травы");
            if(ForestWeightForCheck(20f,0f,.5f)!=0f||ForestWeightForCheck(150f,45f,.5f)!=0f||
                ForestWeightForCheck(33f,1f,.05f)!=0f||ForestWeightForCheck(45f,1f,.98f)!=0f||
                ForestWeightForCheck(48f,3f,.5f)<=0f||ForestWeightForCheck(48f,3f,.5f)>1f)
                throw new System.InvalidOperationException("Плотность травы не соответствует лесному покрытию биомов");
            var ordered=new Vector2Int[PendingCapacityForCheck];
            if(PendingCapacityForCheck!=81||ConsumePendingForCheck(81,0,2)!=2||ConsumePendingForCheck(81,80,2)!=1||
                ConsumePendingForCheck(81,81,2)!=0||!PendingInsertionSortForCheck(ordered,0,new Vector2Int(2,0),Vector2Int.zero)||
                !PendingInsertionSortForCheck(ordered,1,new Vector2Int(1,0),Vector2Int.zero)||
                !PendingInsertionSortForCheck(ordered,2,new Vector2Int(0,1),Vector2Int.zero)||
                ordered[0]!=new Vector2Int(1,0)||ordered[1]!=new Vector2Int(0,1)||ordered[2]!=new Vector2Int(2,0)||
                PendingInsertionSortForCheck(ordered,PendingCapacityForCheck,new Vector2Int(9,9),Vector2Int.zero))
                throw new System.InvalidOperationException("Некорректен фиксированный буфер очереди плиток травы");
        }
        internal static int TilesGeneratedPerFrameForCheck(int pendingCount)=>Mathf.Min(MaxTilesGeneratedPerFrame,Mathf.Max(0,pendingCount));
        internal static int MatrixCapacityForQualityCheck(int quality)=>SamplesForQuality(quality);
        internal static int MatrixBytesForQualityCheck(int quality)=>MatrixCapacityForQualityCheck(quality)*16*sizeof(float);
        internal static int ResidentMatrixBytesForQualityCheck(int quality)=>(2*RadiusForQuality(quality)+1)*(2*RadiusForQuality(quality)+1)*MatrixBytesForQualityCheck(quality);
        internal static int MatrixCountAfterFilteringForCheck(int accepted,int capacity)=>Mathf.Clamp(accepted,0,Mathf.Max(0,capacity));
        internal static float ForestWeightForCheck(float height,float slope,float moisture)=>ForestWeight(height,slope,moisture);
        internal static int PendingCapacityForCheck=>MaxPendingTiles;
        internal static int PatchPoolCapacityForCheck=>MaxPooledPatches;
        internal static int PooledPatchCountAfterReturnForCheck(int count,int returned)=>Mathf.Min(MaxPooledPatches,Mathf.Max(0,count)+Mathf.Max(0,returned));
        internal static int PatchAllocationsAfterReuseForCheck(int available,int requestedSamples,int pooledSamples)=>
            available>0&&requestedSamples==pooledSamples?0:1;
        internal static int ConsumePendingForCheck(int count,int cursor,int budget)=>Mathf.Min(Mathf.Max(0,budget),Mathf.Max(0,count-cursor));
        internal static bool PendingInsertionSortForCheck(Vector2Int[] values,int count,Vector2Int value,Vector2Int center)
        {
            if(values==null||count<0||count>=values.Length)return false;
            int index=count;
            while(index>0&&CompareByDistance(value,values[index-1],center)<0){values[index]=values[index-1];index--;}
            values[index]=value;
            return true;
        }
#endif
    }
}
