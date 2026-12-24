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
        static Mesh _sphereMesh;
        static Shader _shader;
        static Material _fontDepthTested; // clone cacheado p/ baloes de fala

        /// <summary>
        /// Shader base de todos os materiais. CUIDADO (bug da tela preta no
        /// Android, build #2): sem nenhum material asset no projeto, o Unity
        /// REMOVE o shader Standard do build (shader stripping) e
        /// Shader.Find("Standard") volta null; new Material(null) lanca
        /// excecao e derrubava o Awake antes da camera existir.
        /// Defesas, nesta ordem:
        /// 1) Assets/Resources/StandardKeepAlive.mat referencia o Standard,
        ///    forcando a inclusao dele no build (Resources sempre entra);
        /// 2) se mesmo assim vier null, usa o shader desse material;
        /// 3) ultimo recurso: Sprites/Default (sempre incluido), sem luz
        ///    mas com cor — feio, porem nunca tela preta.
        /// </summary>
        public static Shader StdShader
        {
            get
            {
                if (_shader != null) return _shader;
                _shader = Shader.Find("Standard");
                if (_shader == null)
                {
                    var keepAlive = Resources.Load<Material>("StandardKeepAlive");
                    if (keepAlive != null) _shader = keepAlive.shader;
                }
                if (_shader == null) _shader = Shader.Find("Sprites/Default");
                if (_shader == null) _shader = Shader.Find("Hidden/Internal-Colored");
                // Piso absoluto: o shader de erro interno sempre existe no
                // player. new Material(null) lanca excecao; material rosa
                // feio e melhor que boot quebrado.
                if (_shader == null) _shader = Shader.Find("Hidden/InternalErrorShader");
                return _shader;
            }
        }

        static Shader Std { get { return StdShader; } }

        /// <summary>
        /// TextMesh criado por script pode nascer sem fonte/material
        /// validos no aparelho: sem a fonte embutida atribuida, os
        /// glifos saem empilhados uns sobre os outros (foi o que
        /// aconteceu com o "KART DA FAMILIA" da faixa de largada na
        /// build #3). Atribui a fonte embutida do Unity e o material
        /// dela (o atlas dos glifos mora no material).
        /// "LegacyRuntime.ttf" e o nome no Unity 6; "Arial.ttf" era o
        /// nome antigo, tentado so se o novo nao vier.
        /// </summary>
        public static void ApplyBuiltinFont(TextMesh tm)
        {
            if (tm == null) return;
            var builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (builtinFont == null) return;
            tm.font = builtinFont;
            var renderer = tm.GetComponent<MeshRenderer>();
            if (builtinFont.material != null && renderer != null)
                renderer.sharedMaterial = builtinFont.material;
        }

        /// <summary>
        /// Igual ao ApplyBuiltinFont, mas com teste de profundidade
        /// (ZTest LEqual) num clone cacheado do material da fonte. O
        /// material original usa ZTest Always (texto "x-ray": aparece
        /// atraves de parede/kart); para o balao de fala isso vazava a
        /// frase por tras do cenario. O clone e um so para todos os
        /// baloes (sem vazar material por kart) e a textura do atlas e
        /// refrescada a cada chamada, pois a fonte dinamica pode
        /// recriar o atlas quando entram glifos novos.
        /// </summary>
        public static void ApplyBuiltinFontDepthTested(TextMesh tm)
        {
            if (tm == null) return;
            var builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (builtinFont == null || builtinFont.material == null)
            {
                ApplyBuiltinFont(tm);
                return;
            }
            tm.font = builtinFont;
            if (_fontDepthTested == null)
            {
                _fontDepthTested = new Material(builtinFont.material);
                _fontDepthTested.name = "FonteBalaoDepthTest";
                // GUI/Text Shader le o ZTest de unity_GUIZTestMode; outros
                // shaders de texto expoem _ZTest. Setar os dois e inofensivo
                // onde a propriedade nao existe.
                _fontDepthTested.SetInt("unity_GUIZTestMode",
                    (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                _fontDepthTested.SetInt("_ZTest",
                    (int)UnityEngine.Rendering.CompareFunction.LessEqual);
            }
            _fontDepthTested.mainTexture = builtinFont.material.mainTexture;
            var renderer = tm.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = _fontDepthTested;
        }

        /// <summary>Material padrao do diorama: fosco macio, leve brilho de vinil.</summary>
        public static Material Mat(Color color)
        {
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (Cache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            // Brilho contido: pastel saturado sem veu especular do sol
            m.SetFloat("_Glossiness", 0.27f);
            m.enableInstancing = true;
            Cache[color] = m;
            return m;
        }

        /// <summary>Pintura de brinquedo envernizada (carroceria do kart, telhados).</summary>
        public static Material Glossy(Color color)
        {
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (GlossyCache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0.05f);
            m.SetFloat("_Glossiness", 0.80f);
            m.enableInstancing = true;
            GlossyCache[color] = m;
            return m;
        }

        /// <summary>Material emissivo em cache (janelas, farois, lampadas).</summary>
        public static Material Emissive(Color color, float intensity)
        {
            string key = color.r + "|" + color.g + "|" + color.b + "|" + intensity;
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (EmissiveCache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Glossiness", 0.4f);
            m.enableInstancing = true;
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
            // m == null tambem pega fake-null (material destruido): recria.
            if (TransparentCache.TryGetValue(color, out m) && m != null) return m;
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
                if (alsoReceive) renderer.receiveShadows = false;
            }
            return go;
        }

        class CombineGroup
        {
            public Material Material;
            public int Layout;
            public int VertexCount;
            public readonly List<CombineInstance> Instances =
                new List<CombineInstance>();
            public readonly List<GameObject> Items = new List<GameObject>();
        }

        // Canais de vertice presentes (UV/normais/cores). CombineMeshes
        // exige o mesmo layout em todas as instancias do grupo; cone sem
        // UV misturado com esfera/caixa no mesmo material nao funde.
        static int LayoutOf(Mesh mesh, Dictionary<Mesh, int> cache)
        {
            int layout;
            if (cache.TryGetValue(mesh, out layout)) return layout;
            layout = 0;
            if (mesh.uv != null && mesh.uv.Length > 0) layout |= 1;
            if (mesh.normals != null && mesh.normals.Length > 0) layout |= 2;
            if (mesh.colors != null && mesh.colors.Length > 0) layout |= 4;
            cache[mesh] = layout;
            return layout;
        }

        /// <summary>
        /// Funde pecinhas estaticas numa malha so por material (arvores,
        /// flores, cones, torcida...): centenas de renderizadores viram
        /// um punhado, sem mudar um pixel do cenario. So para objetos que
        /// nunca se mexem em relacao a root (se root se move, como as pas
        /// do moinho e as nuvens, os itens acompanham root). Itens que
        /// nao podem fundir sem perda (material nulo ou multiplo, filhos,
        /// escala espelhada, renderer desligado/oculto) ficam intactos,
        /// e se a fusao de um grupo falhar (malha nao legivel na CPU,
        /// layout incompativel) os originais daquele grupo sobrevivem:
        /// fundir nunca pode apagar geometria. Retorna quantos
        /// renderizadores sobraram.
        /// </summary>
        public static int CombineStatic(Transform root, string name,
            List<GameObject> items, bool castShadow, bool receiveShadow)
        {
            if (root == null || items == null || items.Count == 0) return 0;
            var groups = new List<CombineGroup>();
            var seen = new HashSet<GameObject>();
            var layoutCache = new Dictionary<Mesh, int>();
            foreach (var item in items)
            {
                if (item == null || !seen.Add(item)) continue;
                if (item.transform == root || item.transform.childCount > 0)
                    continue; // destruir o original levaria os filhos junto
                if (!item.activeInHierarchy) continue;
                var filter = item.GetComponent<MeshFilter>();
                var renderer = item.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null || !renderer.enabled
                    || filter.sharedMesh == null
                    || filter.sharedMesh.vertexCount == 0)
                    continue;
                // Material nulo quebraria o agrupamento; multiplo perderia
                // as submalhas alem da primeira. Nos dois casos, nao funde.
                if (renderer.sharedMaterial == null
                    || renderer.sharedMaterials == null
                    || renderer.sharedMaterials.Length != 1)
                    continue;
                // Escala espelhada inverte a orientacao dos triangulos ao
                // assar a matriz; melhor deixar o objeto como esta.
                Vector3 lossy = item.transform.lossyScale;
                if (lossy.x < 0f || lossy.y < 0f || lossy.z < 0f) continue;
                int layout = LayoutOf(filter.sharedMesh, layoutCache);
                CombineGroup group = null;
                foreach (var candidate in groups)
                    if (candidate.Material == renderer.sharedMaterial
                        && candidate.Layout == layout)
                    {
                        group = candidate;
                        break;
                    }
                if (group == null)
                {
                    group = new CombineGroup
                    {
                        Material = renderer.sharedMaterial,
                        Layout = layout,
                    };
                    groups.Add(group);
                }
                var instance = new CombineInstance();
                instance.mesh = filter.sharedMesh;
                instance.subMeshIndex = 0;
                instance.transform =
                    root.worldToLocalMatrix * item.transform.localToWorldMatrix;
                group.Instances.Add(instance);
                group.Items.Add(item);
                group.VertexCount += filter.sharedMesh.vertexCount;
            }
            int created = 0;
            var combined = new List<GameObject>();
            foreach (var group in groups)
            {
                var mesh = new Mesh();
                mesh.name = name;
                // Indice de 32 bits so quando a malha fundida pede
                if (group.VertexCount > 65000)
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(group.Instances.ToArray(), true, true);
                // CombineMeshes ignora em silencio instancia cuja malha
                // nao e legivel na CPU: se nao entraram todos os vertices,
                // descarta a fusao e mantem os originais desenhando.
                if (mesh.vertexCount != group.VertexCount)
                {
                    Object.Destroy(mesh);
                    continue;
                }
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.layer = group.Items[0].layer;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = group.Material;
                renderer.sortingOrder =
                    group.Items[0].GetComponent<MeshRenderer>().sortingOrder;
                renderer.shadowCastingMode = castShadow
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = receiveShadow;
                combined.AddRange(group.Items);
                created++;
            }
            foreach (var item in combined)
            {
                item.SetActive(false);
                Object.Destroy(item);
            }
            return created;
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
            renderer.receiveShadows = true;
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Cube, name, parent, pos, scale, color, euler);
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = SphereMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        // Esfera de diametro 1 com 16x11 segmentos (~320 tris contra ~768
        // da primitiva), normais suaves: o brinquedo continua redondinho.
        static Mesh SphereMesh()
        {
            if (_sphereMesh != null) return _sphereMesh;
            const int lon = 16, lat = 11;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int j = 0; j <= lat; j++)
            {
                float v = j / (float)lat;
                float phi = v * Mathf.PI; // 0 no topo
                for (int i = 0; i <= lon; i++)
                {
                    float u = i / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    var n = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(n * 0.5f);
                    normals.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i;
                    int b = a + lon + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _sphereMesh = mesh;
            return mesh;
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
            radius = Mathf.Max(0.1f, Mathf.Round(radius * 5f) / 5f);
            height = Mathf.Max(0.2f, Mathf.Round(height * 5f) / 5f);
            string coneKey = segments + "|" + radius + "|" + height;
            Mesh cached;
            if (ConeCache.TryGetValue(coneKey, out cached) && cached != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = cached;
                var cachedRenderer = go.AddComponent<MeshRenderer>();
                cachedRenderer.sharedMaterial = Mat(color);
                cachedRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cachedRenderer.receiveShadows = true;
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
            renderer.receiveShadows = true;
            return go;
        }
    }
}
