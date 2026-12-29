using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    // Render-only copy. Changing TerrainLayers on the original generated asset would dirty it in Play Mode.
    public sealed class CoastGround : MonoBehaviour
    {
        private Terrain island;
        private TerrainData source, runtime;
        private TerrainCollider surface;
        private float originalError;
        private readonly List<Object> owned = new List<Object>();
        private static readonly Color32[] Tints = {
            new Color32(92,109,57,255), new Color32(201,176,132,255), new Color32(124,118,107,255),
            new Color32(154,127,73,255), new Color32(77,81,48,255), new Color32(218,226,228,255)
        };
        private static readonly float[] Meters = { 4.1f, 4.8f, 6.7f, 3.8f, 4.6f, 6.9f };
        private static readonly float[] Relief = { .62f, .29f, .92f, .54f, .68f, .26f };
        private const int N = 256;

        private void Start()
        {
            island=Terrain.activeTerrain;
            if (!island || !island.terrainData || Application.isBatchMode) return;
            var packed=Resources.Load<TextAsset>("CoastGround");
            if (!packed) return;
            var values=packed.bytes;
            if (values.Length!=Tints.Length*N*N) return;
            source=island.terrainData;
            var layers=source.terrainLayers;
            if (layers.Length!=1 && layers.Length!=Tints.Length) return;
            bool changed=false;
            for (int i=0;i<layers.Length;i++)
            {
                var old=layers[i];
                if (!old || old.diffuseTexture && old.diffuseTexture.width>=N) continue;
                var layer=Instantiate(old);
                owned.Add(layer);
                layer.name=old.name;
                layer.tileSize=Vector2.one*Meters[i];
                layer.metallic=0;
                layer.smoothness=i==4 ? .19f : .07f;
                layer.diffuseTexture=Paint(i,values,false);
                layer.normalMapTexture=Paint(i,values,true);
                layer.normalScale=Relief[i];
                layers[i]=layer;
                changed=true;
            }
            if (!changed) return;
            runtime=Instantiate(source);
            runtime.terrainLayers=layers;
            surface=island.GetComponent<TerrainCollider>();
            originalError=island.heightmapPixelError;
            island.terrainData=runtime;
            if (surface && surface.terrainData==source) surface.terrainData=runtime;
            island.heightmapPixelError=PlayerPrefs.GetInt("game.graphics",1)>0 ? 3f : 6f;
            island.Flush();
        }

        private Texture2D Paint(int k,byte[] field,bool normal)
        {
            var texture=new Texture2D(N,N,TextureFormat.RGBA32,true,normal)
            {
                name="Остров 39 • грунт "+k, filterMode=FilterMode.Trilinear,
                anisoLevel=4, wrapMode=TextureWrapMode.Repeat
            };
            owned.Add(texture);
            var pixels=new Color32[N*N];
            int offset=k*N*N;
            for (int j=0;j<N*N;j++)
            {
                int p=offset+j;
                if (normal)
                {
                    int u=j%N, v=j/N;
                    float a=field[offset+v*N+(u+255)%N]-field[offset+v*N+(u+1)%N];
                    float b=field[offset+((v+255)%N)*N+u]-field[offset+((v+1)%N)*N+u];
                    var n=new Vector3(a,b,142f).normalized;
                    pixels[j]=new Color32((byte)(127.5f+n.x*127f),(byte)(127.5f+n.y*127f),(byte)(127.5f+n.z*127f),255);
                }
                else
                {
                    Color tint=Tints[k];
                    tint*=.55f+field[p]*(.87f/255);
                    // Terrain Lit reads albedo alpha as smoothness in the absence of a mask map.
                    tint.a=k==4 ? .21f : k==1 ? .085f : .036f;
                    pixels[j]=tint;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        private void OnDestroy()
        {
            if (runtime && source)
            {
                if (surface && surface.terrainData==runtime) surface.terrainData=source;
                if (island && island.terrainData==runtime) { island.terrainData=source; island.heightmapPixelError=originalError; }
                Destroy(runtime);
            }
            foreach (var obj in owned) if (obj) Destroy(obj);
        }
    }
}
