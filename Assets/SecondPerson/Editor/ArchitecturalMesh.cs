using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace SecondPerson.EditorTools
{
    // Persisted metric, bevelled architecture meshes. Object transforms remain unit scale,
    // so signs, handles, collision and contact anchors are never stretched with a wall.
    internal static class ArchitecturalMesh
    {
        internal static Mesh Get(Vector3 size)
        {
            string key = size.x.ToString("0.0000", CultureInfo.InvariantCulture) + "_" + size.y.ToString("0.0000", CultureInfo.InvariantCulture) + "_" + size.z.ToString("0.0000", CultureInfo.InvariantCulture);
            string path = LaboratoryBuilder.Base + "Generated/Meshes/" + key + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) return mesh;
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            Vector3 half = size * .5f;
            float radius = Mathf.Min(.012f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .15f);
            Vector3 inner = half - Vector3.one * radius;
            Vector3[] facing = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] uAxes = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
            Vector3[] vAxes = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            float[] factors = { 0, .3f, 1, -1, -.3f, 0 };
            for (int side = 0; side < 6; side++)
            {
                Vector3 normal = facing[side], u = uAxes[side], v = vAxes[side];
                float h = Vector3.Dot(Abs(normal), half), hu = Vector3.Dot(Abs(u), half), hv = Vector3.Dot(Abs(v), half);
                int start = vertices.Count;
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < 6; x++)
                    {
                        float sx = x < 3 ? -hu + radius * factors[x] : hu + radius * factors[x];
                        float sy = y < 3 ? -hv + radius * factors[y] : hv + radius * factors[y];
                        Vector3 cube = normal * h + u * sx + v * sy;
                        Vector3 closest = new Vector3(Mathf.Clamp(cube.x,-inner.x,inner.x),Mathf.Clamp(cube.y,-inner.y,inner.y),Mathf.Clamp(cube.z,-inner.z,inner.z));
                        Vector3 n = (cube - closest).normalized;
                        vertices.Add(closest + n * radius); normals.Add(n); uv.Add(new Vector2(sx + hu, sy + hv));
                    }
                bool forward = Vector3.Dot(Vector3.Cross(u, v), normal) > 0;
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        int a = start + y*6+x, b=a+1, c=a+6, d=c+1;
                        if (forward) triangles.AddRange(new[] { a,b,d,a,d,c });
                        else triangles.AddRange(new[] { a,d,b,a,c,d });
                    }
            }
            mesh = new Mesh(); mesh.name = "Bevelled " + key;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh,path); return mesh;
        }
        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z)); }
    }
}
