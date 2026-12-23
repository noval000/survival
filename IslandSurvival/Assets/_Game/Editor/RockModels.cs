using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace IslandSurvival.Editor
{
    internal static class RockModels
    {
        public static Mesh Create(int seed, string root)
        {
            var mesh = BuildMesh(seed);
            AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(root + "/Rock_" + seed + ".asset"));
            return mesh;
        }

        // Pure procedural rock geometry, shared by the generator and the R23
        // contract check so the check never writes assets or scenes.
        internal static Mesh BuildMesh(int seed)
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
            return mesh;
        }

        internal static void CheckRockGeometry()
        {
            var mesh = BuildMesh(42017);
            var repeat = BuildMesh(42017);
            try
            {
                if (mesh == null || mesh.vertexCount <= 0 || mesh.triangles.Length == 0 || mesh.triangles.Length % 3 != 0)
                    throw new System.InvalidOperationException("Процедурный камень не создаёт корректную геометрию");
                var bounds = mesh.bounds;
                if (bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f ||
                    float.IsNaN(bounds.size.x) || float.IsNaN(bounds.size.y) || float.IsNaN(bounds.size.z))
                    throw new System.InvalidOperationException("Процедурный камень имеет вырожденные границы");
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i++)
                    if (indices[i] < 0 || indices[i] >= mesh.vertexCount)
                        throw new System.InvalidOperationException("Индекс вершины процедурного камня вне диапазона");
                var normals = mesh.normals;
                if (normals == null || normals.Length != mesh.vertexCount)
                    throw new System.InvalidOperationException("Процедурный камень не пересчитал нормали");
                for (int i = 0; i < normals.Length; i++)
                    if (float.IsNaN(normals[i].x) || float.IsNaN(normals[i].y) || float.IsNaN(normals[i].z) ||
                        normals[i].sqrMagnitude < .25f)
                        throw new System.InvalidOperationException("Нормали процедурного камня некорректны");
                if (repeat == null || repeat.vertexCount != mesh.vertexCount || repeat.triangles.Length != mesh.triangles.Length)
                    throw new System.InvalidOperationException("Процедурный камень не детерминирован");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(repeat);
            }
        }
    }
}
