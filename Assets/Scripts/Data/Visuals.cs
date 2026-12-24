using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Materiais coloridos em cache e primitivas montadas por codigo.
    /// Direcao de arte: diorama de brinquedo estilo Link's Awakening (remake) —
    /// cores pastel saturadas, superficies macias com brilho de plastico,
    /// formas arredondadas e fofas.
    /// </summary>
    public static class Visuals
    {
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> GlossyCache = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Material> EmissiveCache = new Dictionary<string, Material>();
        static readonly Dictionary<Color, Material> TransparentCache = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Mesh> ConeCache = new Dictionary<string, Mesh>();
        static Shader _shader;

        static Shader Std
        {
            get
            {
                if (_shader == null) _shader = Shader.Find("Standard");
                return _shader;
            }
        }

        /// <summary>Material padrao do diorama: fosco macio, leve brilho de vinil.</summary>
        public static Material Mat(Color color)
        {
            Material m;
            if (Cache.TryGetValue(color, out m)) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.32f);
            Cache[color] = m;
            return m;
        }

        /// <summary>Pintura de brinquedo envernizada (carroceria do kart, telhados).</summary>
        public static Material Glossy(Color color)
        {
            Material m;
            if (GlossyCache.TryGetValue(color, out m)) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0.05f);
            m.SetFloat("_Glossiness", 0.85f);
            GlossyCache[color] = m;
            return m;
        }

        /// <summary>Material emissivo em cache (janelas, farois, lampadas).</summary>
        public static Material Emissive(Color color, float intensity)
        {
            string key = color.r + "|" + color.g + "|" + color.b + "|" + intensity;
            Material m;
            if (EmissiveCache.TryGetValue(key, out m)) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Glossiness", 0.4f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            EmissiveCache[key] = m;
            return m;
        }

        /// <summary>
        /// Material transparente padrao (sombra bolha do kart). A cor carrega
        /// o alfa. Receita conservadora do shader Standard embutido.
        /// </summary>
        public static Material Transparent(Color color)
        {
            Material m;
            if (TransparentCache.TryGetValue(color, out m)) return m;
            m = MakeTransparent(color);
            TransparentCache[color] = m;
            return m;
        }

        /// <summary>Transparente sem cache, para alfa animado por objeto (fumaca).</summary>
        public static Material UniqueTransparent(Color color)
        {
            return MakeTransparent(color);
        }

        static Material MakeTransparent(Color color)
        {
            var m = new Material(Std);
            m.color = color;
            m.SetFloat("_Mode", 3f); // Transparent
            m.SetFloat("_Glossiness", 0.1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            return m;
        }

        /// <summary>
        /// Desliga a projecao de sombra (e opcionalmente o recebimento) de
        /// pecinhas/fundo: grande economia no passe de sombras do Android
        /// sem perda visivel da camera de perseguicao.
        /// </summary>
        public static GameObject NoShadow(GameObject go, bool alsoReceive = false)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (alsoReceive) renderer.receiveShadow = false;
            }
            return go;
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
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadow = true;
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

        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Capsule, name, parent, pos, scale, color, euler);
        }

        /// <summary>Troca o material de um objeto criado pelas primitivas acima.</summary>
        public static GameObject WithMaterial(GameObject go, Material material)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Cone low-poly gerado por codigo (orelhas, montanhas, telhados).</summary>
        public static GameObject Cone(string name, Transform parent, Vector3 pos, float radius, float height, Color color, int segments = 10)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            string coneKey = segments + "|" + radius + "|" + height;
            Mesh cached;
            if (ConeCache.TryGetValue(coneKey, out cached))
            {
                go.AddComponent<MeshFilter>().sharedMesh = cached;
                var cachedRenderer = go.AddComponent<MeshRenderer>();
                cachedRenderer.sharedMaterial = Mat(color);
                cachedRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cachedRenderer.receiveShadow = true;
                return go;
            }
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
            ConeCache[coneKey] = mesh;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadow = true;
            return go;
        }
    }
}
