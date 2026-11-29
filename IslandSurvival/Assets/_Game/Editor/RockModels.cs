using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace IslandSurvival.Editor
{
    internal static class RockModels
    {
        public static Mesh Create(int seed, string root)
        {
            var rng=new System.Random(seed);
            const int sides=9, rings=5;
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            for(int y=0;y<rings;y++)
            {
                float t=(y+1f)/(rings+1f);
                float radius=Mathf.Sin(t*Mathf.PI)*.5f;
                for(int x=0;x<sides;x++)
                {
                    float a=(x+(y%2)*.5f)*Mathf.PI*2/sides;
                    float r=radius*(.78f+(float)rng.NextDouble()*.44f);
                    vertices.Add(new Vector3(Mathf.Cos(a)*r,t-.5f+((float)rng.NextDouble()-.5f)*.1f,Mathf.Sin(a)*r));
                }
            }
            int bottom=vertices.Count; vertices.Add(Vector3.down*.5f);
            int top=vertices.Count; vertices.Add(Vector3.up*.5f);
            for(int x=0;x<sides;x++)
            {
                int n=(x+1)%sides;
                triangles.AddRange(new[]{bottom,x,n});
                for(int y=0;y<rings-1;y++)
                {
                    int a=y*sides+x,b=y*sides+n,c=a+sides,d=b+sides;
                    triangles.AddRange(new[]{a,c,b,b,c,d});
                }
                triangles.AddRange(new[]{top,(rings-1)*sides+n,(rings-1)*sides+x});
            }
            var flat=new Vector3[triangles.Count];
            var indices=new int[flat.Length];
            for(int i=0;i<flat.Length;i++) { flat[i]=vertices[triangles[i]]; indices[i]=i; }
            var mesh=new Mesh { name="Rock_"+seed, vertices=flat, triangles=indices };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(root+"/Rock_"+seed+".asset"));
            return mesh;
        }
    }
}
