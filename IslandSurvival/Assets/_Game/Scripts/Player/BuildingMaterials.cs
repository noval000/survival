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
                if(tier<=1)h=.45f*h+.55f*Noise(x*1f,y*.08f,48);
                if(tier==3)h=.75f+.12f*Mathf.Sin(x*Mathf.PI*16/size)+.13f*fine;
                float shade=.65f+.55f*h;
                Color color=tint*shade;
                if(tier==3)color=Color.Lerp(color,new Color(.35f,.17f,.08f),Mathf.Clamp01((coarse-.58f)*3));
                color.a=1;
                colors[y*size+x]=color;heights[y*size+x]=h;
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=heights[y*size+(x+1)%size]-heights[y*size+(x+size-1)%size];
                float dy=heights[((y+1)%size)*size+x]-heights[((y+size-1)%size)*size+x];
                Vector3 n=new Vector3(-dx*2,-dy*2,1).normalized;
                normals[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,n.x*.5f+.5f);
            }
            albedo.SetPixels(colors);albedo.Apply(true,true);
            normal.SetPixels(normals);normal.Apply(true,true);
            return new TextureSet { albedo=albedo, normal=normal };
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
