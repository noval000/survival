using UnityEngine;
using IslandSurvival.Player;

namespace IslandSurvival.UI
{
    internal static class ReliefMap
    {
        // Texture rows run south to north. The GUI and exploration records run north to south.
        internal static Texture2D Bake(Terrain terrain)
        {
            var data = terrain.terrainData;
            int samples = data.heightmapResolution;
            int n = SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3000 ? 512 : 1024;
            n = Mathf.Min(n, SystemInfo.maxTextureSize);
            float[,] heights = data.GetHeights(0,0,samples,samples);
            var pixels = new Color32[n*n];
            var size = data.size;
            float dx = .5f*(samples-1)*size.y/size.x;
            float dz = .5f*(samples-1)*size.y/size.z;
            float scale = (samples-1f)/(n-1f);
            var deep = new Color(.052f,.152f,.215f);
            var reef = new Color(.167f,.46f,.48f);
            var sand = new Color(.82f,.759f,.563f);
            var meadow = new Color(.366f,.52f,.33f);
            var pine = new Color(.158f,.332f,.267f);
            var granite = new Color(.53f,.511f,.445f);
            var summit = new Color(.906f,.922f,.867f);
            for (int y=0; y<n; y++)
            {
                float sy=y*scale;
                int j=Mathf.Min((int)sy,samples-2);
                for (int x=0; x<n; x++)
                {
                    float sx=x*scale;
                    int i=Mathf.Min((int)sx,samples-2);
                    float a=heights[j,i], b=heights[j,i+1], c=heights[j+1,i], d=heights[j+1,i+1];
                    float h=Mathf.Lerp(Mathf.Lerp(a,b,sx-i),Mathf.Lerp(c,d,sx-i),sy-j)*size.y;
                    float gx=(b-a+d-c)*dx, gz=(c-a+d-b)*dz;
                    float slope=gx*gx+gz*gz;
                    float light=(.67f + .56f*gx - .51f*gz)/Mathf.Sqrt(1f+slope);
                    float elevation=h-IslandLocations.SeaLevel;
                    Color color;
                    if (elevation<0f)
                    {
                        color=Color.Lerp(deep,reef,1f+elevation*.063f);
                        color=Color.Lerp(color,sand,.50f*Mathf.Clamp01(1f+elevation*.82f));
                    }
                    else
                    {
                        color=Color.Lerp(sand,meadow,(elevation-1.6f)*.18f);
                        color=Color.Lerp(color,pine,(elevation-7f)*.047f);
                        color=Color.Lerp(color,granite,Mathf.Max((elevation-38f)*.022f,slope*.98f));
                        color=Color.Lerp(color,summit,(elevation-93f)*.027f);
                        float interval=Mathf.Abs(Mathf.Repeat(elevation+6f,12f)-6f);
                        float contour=1f-.15f*Mathf.Clamp01(1-interval/Mathf.Clamp(slope*3f,.30f,1.35f));
                        color*=Mathf.Clamp(.36f+light,.46f,1.32f)*contour;
                    }
                    color.a=1;
                    pixels[y*n+x]=color;
                }
            }
            var texture = new Texture2D(n,n,TextureFormat.RGBA32,true)
            {
                name="Остров 39 • рельеф", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        private static Texture2D fog;
        private static readonly bool[] cache = new bool[100];
        private static readonly Color32[] mask = new Color32[128*128];

        internal static void Fog(Rect map, bool[] visible)
        {
            bool valid=visible!=null && visible.Length==100;
            bool changed=!fog;
            for (int i=0; i<100; i++)
            {
                bool value=valid && visible[i];
                if (cache[i]!=value) { changed=true; cache[i]=value; }
            }
            if (!fog) fog=new Texture2D(128,128,TextureFormat.RGBA32,false)
                { name="Границы разведки",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            if (changed)
            {
                for (int y=0; y<128; y++)
                for (int x=0; x<128; x++)
                {
                    float u=(x+.5f)*10/128f-.5f, v=(y+.5f)*10/128f-.5f;
                    float distance=1.6f;
                    for (int j=Mathf.Max(0,(int)v-1);j<=Mathf.Min(9,(int)v+1);j++)
                    for (int i=Mathf.Max(0,(int)u-1);i<=Mathf.Min(9,(int)u+1);i++)
                        if (cache[j*10+i]) distance=Mathf.Min(distance,(u-i)*(u-i)+(v-j)*(v-j));
                    byte alpha=(byte)(158*Mathf.SmoothStep(0f,1f,(distance-.20f)*1.24f));
                    mask[(127-y)*128+x]=new Color32(9,22,32,alpha);
                }
                fog.SetPixels32(mask);
                fog.Apply(false,false);
            }
            GUI.DrawTexture(map,fog);
        }
    }
}
