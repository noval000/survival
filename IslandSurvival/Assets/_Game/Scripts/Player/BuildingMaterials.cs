using UnityEngine;
using System.Collections.Generic;

namespace IslandSurvival.Player
{
    internal static class BuildingMaterials
    {
        private struct TextureKey
        {
            public readonly int tier;
            public readonly Color tint;
            public TextureKey(int tier, Color tint) { this.tier = tier; this.tint = tint; }
            public bool Equals(TextureKey other) => tier == other.tier && tint.Equals(other.tint);
            public override bool Equals(object obj) => obj is TextureKey other && Equals(other);
            public override int GetHashCode() => (tier * 397) ^ tint.GetHashCode();
        }
        private sealed class TextureSet { public Texture2D albedo; public Texture2D normal; }
        // A bounded set of tier/tint combinations is shared across HouseBuilder instances
        // and scene reloads instead of allocating two 256x256 textures per player.
        private static readonly Dictionary<TextureKey, TextureSet> textureCache = new Dictionary<TextureKey, TextureSet>();

        public static void Apply(Material material,int tier)
        {
            if (!material) return;
            var key = new TextureKey(tier, material.color);
            if (!textureCache.TryGetValue(key, out var textures))
            {
                textures = CreateTextures(material.color, tier);
                textureCache.Add(key, textures);
            }
            material.color=Color.white;
            material.SetTexture("_BaseMap",textures.albedo);
            material.SetTexture("_BumpMap",textures.normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic",tier==3?.65f:0);
            material.SetFloat("_Smoothness",tier==3?.38f:.16f);
        }

        private static TextureSet CreateTextures(Color tint,int tier)
        {
            const int size=256;
            var albedo=new Texture2D(size,size,TextureFormat.RGBA32,true);
            var normal=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
            albedo.name="Building surface "+tier;
            normal.name="Building normal "+tier;
            albedo.filterMode=normal.filterMode=FilterMode.Trilinear;
            albedo.anisoLevel=normal.anisoLevel=4;
            var colors=new Color[size*size];
            var normals=new Color[size*size];
            var heights=new float[size*size];
            float Noise(float x,float y,float scale)
            {
                float u=x/size,v=y/size;
                return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(u*scale+13,v*scale+7),Mathf.PerlinNoise((u-1)*scale+13,v*scale+7),u),
                    Mathf.Lerp(Mathf.PerlinNoise(u*scale+13,(v-1)*scale+7),Mathf.PerlinNoise((u-1)*scale+13,(v-1)*scale+7),u),v);
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float coarse=Noise(x,y,8),fine=Noise(x,y,64);
                float h=.6f*coarse+.4f*fine;
                if(tier<=1)
                {
                    float across=x/(float)size, along=y/(float)size;
                    float warp=(coarse-.5f)*.16f+.026f*Mathf.Sin(along*6.283185f);
                    float rings=Mathf.Sin(6.283185f*(across*24f+warp*5f+fine*.21f));
                    float knotX=(across-.41f)*11f, knotY=(along-.55f)*6f;
                    float radius=Mathf.Sqrt(knotX*knotX+knotY*knotY);
                    float knot=Mathf.Clamp01(1f-radius);
                    h=.69f*h+.15f+.095f*rings + knot*(.16f*Mathf.Sin(32f*radius)-.21f);
                }
                if(tier==3)h=.75f+.12f*Mathf.Sin(x*Mathf.PI*16/size)+.13f*fine;
                float shade=.42f+.99f*h;
                Color color=tint*shade;
                if(tier<=1)
                {
                    float age=Mathf.Clamp01(.1f+(coarse-.44f)*1.6f);
                    color=Color.Lerp(color,new Color(.57f,.51f,.418f)*shade,age*.57f);
                }
                if(tier==3)color=Color.Lerp(color,new Color(.35f,.17f,.08f),Mathf.Clamp01((coarse-.58f)*3));
                color.a=1;
                colors[y*size+x]=color;heights[y*size+x]=h;
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=heights[y*size+(x+1)%size]-heights[y*size+(x+size-1)%size];
                float dy=heights[((y+1)%size)*size+x]-heights[((y+size-1)%size)*size+x];
                Vector3 n=new Vector3(-dx*2,-dy*2,1).normalized;
                normals[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1f);
            }
            albedo.SetPixels(colors);albedo.Apply(true,true);
            normal.SetPixels(normals);normal.Apply(true,true);
            return new TextureSet { albedo=albedo, normal=normal };
        }

        // Project each beam in metres. Scaled cube UVs stretch the same knot
        // across every plank. Offset the pattern once per cached beam instead.
        internal static void Project(Mesh target, List<CombineInstance> parts, Mesh cube, bool wood)
        {
            int stride = cube.vertexCount;
            if (stride * parts.Count != target.vertexCount) return;
            var vertices = cube.vertices;
            var normals = cube.normals;
            var uv = new Vector2[target.vertexCount];
            for (int i=0;i<parts.Count;i++)
            {
                var m = parts[i].transform;
                var extent = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
                var offset = new Vector2(Mathf.Repeat(i*.618034f,1f),Mathf.Repeat(i*.414214f,1f));
                for (int v=0;v<stride;v++)
                {
                    var n=normals[v];
                    int a=Mathf.Abs(n.x)>.5f ? 2 : 0;
                    int b=Mathf.Abs(n.y)>.5f ? 2 : 1;
                    if (wood && extent[a]>extent[b]) { int swap=a; a=b; b=swap; }
                    var p=Vector3.Scale(vertices[v],extent);
                    uv[i*stride+v]=offset+new Vector2(p[a]/(wood ? .72f : 1.65f),
                        p[b]/(wood ? 2.95f : 1.65f));
                }
            }
            target.uv=uv;
            target.RecalculateTangents();
        }

#if UNITY_EDITOR
        internal static int CacheEntryCountForCheck => textureCache.Count;
        internal static bool SameTextureKeyForCheck(int firstTier, Color firstTint, int secondTier, Color secondTint) =>
            new TextureKey(firstTier, firstTint).Equals(new TextureKey(secondTier, secondTint));
        internal static void CheckTextureCacheKeys()
        {
            var tint = new Color(.48f,.29f,.13f);
            if (!SameTextureKeyForCheck(1,tint,1,tint) || SameTextureKeyForCheck(1,tint,2,tint) ||
                SameTextureKeyForCheck(1,tint,1,new Color(.27f,.15f,.07f)))
                throw new System.InvalidOperationException("Некорректный ключ кэша текстур построек");
        }
#endif
    }
}
