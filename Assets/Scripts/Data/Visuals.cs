using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>Materiais coloridos em cache e primitivas montadas por codigo.</summary>
    public static class Visuals
    {
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        static Shader _shader;

        public static Material Mat(Color color)
        {
            Material m;
            if (Cache.TryGetValue(color, out m)) return m;
            if (_shader == null) _shader = Shader.Find("Standard");
            m = new Material(_shader);
            m.color = color;
            m.SetFloat("_Glossiness", 0.25f);
            Cache[color] = m;
            return m;
        }

        public static Material Emissive(Color color, float intensity)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = color;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Color color, Vector3 localEuler = default(Vector3))
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Cube, name, parent, pos, scale, color, euler);
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            return Prim(PrimitiveType.Sphere, name, parent, pos, scale, color);
        }

        public static GameObject Cylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Cylinder, name, parent, pos, scale, color, euler);
        }

        /// <summary>Cone low-poly gerado por codigo (orelhas, montanhas, telhados).</summary>
        public static GameObject Cone(string name, Transform parent, Vector3 pos, float radius, float height, Color color, int segments = 10)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            verts.Add(new Vector3(0f, height * 0.5f, 0f)); // topo 0
            verts.Add(new Vector3(0f, -height * 0.5f, 0f)); // centro base 1
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -height * 0.5f, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < segments; i++)
            {
                int cur = 2 + i;
                int next = 2 + (i + 1) % segments;
                tris.Add(0); tris.Add(next); tris.Add(cur);
                tris.Add(1); tris.Add(cur); tris.Add(next);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
            return go;
        }
    }
}
