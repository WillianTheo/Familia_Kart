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
        static readonly Dictionary<string, Material> TexturedCache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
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
            // Brilho contido: pastel saturado sem veu especular do sol.
            // 0.24 le como vinil fosco de brinquedo; acima disso o sol
            // quente lava a cor das copas/paredes viradas para ele.
            m.SetFloat("_Glossiness", 0.24f);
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
            // Verniz sobre plastico pintado nao e metal: metallic > 0
            // escurece o difuso e tinge o reflexo, sujando o pastel.
            // O brilho vem so do glossiness (0.78: reflexo do sol
            // definido, mas sem virar espelho no celular).
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.78f);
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
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.35f);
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
            m.SetFloat("_Metallic", 0f);
            // Leve sheen: ondinhas/brilhos do lago pegam um fio de sol
            m.SetFloat("_Glossiness", 0.15f);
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
        /// Material com textura procedural quase-branca (a cor vem do
        /// material): telha, madeira, pedra, reboco e folha ganham
        /// relevo de maquete sem nenhum asset novo. Cacheado por
        /// textura+cor+escala+brilho; texturas tem no maximo 128px.
        /// </summary>
        public static Material Textured(Color color, Texture2D tex,
            float glossiness, float scaleX = 1f, float scaleY = 1f)
        {
            if (tex == null) return Mat(color);
            string key = tex.name + "|" + color.r + "|" + color.g + "|" + color.b
                + "|" + glossiness + "|" + scaleX + "|" + scaleY;
            Material m;
            if (TexturedCache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(scaleX, scaleY);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", glossiness);
            m.enableInstancing = true;
            TexturedCache[key] = m;
            return m;
        }

        /// <summary>Telhado envernizado com fileiras de telhas.</summary>
        public static Material RoofMat(Color color)
        {
            // UV do cone da a volta inteira (u 0..1): 8 repeticoes =
            // telhas legiveis sem virar ruido de longe.
            return Textured(color, RoofTexture(), 0.72f, 8f, 3f);
        }

        /// <summary>Madeira pintada com tabuas e veio sutil.</summary>
        public static Material WoodMat(Color color, float repeatX = 1f)
        {
            return Textured(color, WoodTexture(), 0.30f, repeatX, 1f);
        }

        /// <summary>Pedra de maquete: blocos arredondados com junta.</summary>
        public static Material StoneMat(Color color, float repeatX = 2f)
        {
            return Textured(color, StoneTexture(), 0.18f, repeatX, 1f);
        }

        /// <summary>Parede rebocada pastel, so um grao de tinta.</summary>
        public static Material StuccoMat(Color color, float repeatX = 3f)
        {
            return Textured(color, StuccoTexture(), 0.22f, repeatX, 1.5f);
        }

        /// <summary>Copa de arvore/arbusto com pontinhos de folha.</summary>
        public static Material CanopyMat(Color color)
        {
            return Textured(color, LeafTexture(), 0.20f, 2f, 2f);
        }

        // Hash deterministico 0..1 por celula: variacao estavel entre
        // builds (nada de Random sem semente mudando o cenario).
        static float CellHash(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 974634211;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 1023) / 1023f;
        }

        static Texture2D MakeTexture(string name, int size,
            System.Func<int, int, float> shade)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = new Texture2D(size, size);
            tex.name = name;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float v = Mathf.Clamp(shade(x, y), 0.55f, 1.12f);
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache[name] = tex;
            return tex;
        }

        static Texture2D RoofTexture()
        {
            // Fileiras de telha: sombra na borda inferior de cada
            // fileira, junta vertical desencontrada e leve variacao
            // por telha. Contraste contido para nao brigar com o sol.
            return MakeTexture("Telhas", 128, (x, y) =>
            {
                int row = y / 16;
                int inRow = y % 16;
                int col = (x + (row % 2) * 8) / 16;
                float v = 0.94f + CellHash(col, row, 11) * 0.10f;
                if (inRow < 2) v *= 0.78f;            // sombra da fileira
                else if (inRow < 4) v *= 1.05f;       // brilho do beiral
                if ((x + (row % 2) * 8) % 16 == 0) v *= 0.86f; // junta
                return v;
            });
        }

        static Texture2D WoodTexture()
        {
            // Tabuas horizontais com veio senoidal e um nozinho raro.
            return MakeTexture("Madeira", 128, (x, y) =>
            {
                int plank = y / 32;
                float v = 0.95f + CellHash(plank, 3, 23) * 0.07f;
                float grain = Mathf.Sin((y + Mathf.Sin(x * 0.11f) * 2.2f) * 1.35f);
                v *= 0.985f + grain * 0.025f;
                if (y % 32 < 2) v *= 0.80f;           // junta da tabua
                if (CellHash(x / 16, y / 16, 37) > 0.965f
                    && (x % 16) > 5 && (x % 16) < 11
                    && (y % 16) > 5 && (y % 16) < 11) v *= 0.88f; // no
                return v;
            });
        }

        static Texture2D StoneTexture()
        {
            // Blocos desencontrados com junta escura e topo claro:
            // le como pedra empilhada de maquete mesmo de longe.
            return MakeTexture("Pedra", 128, (x, y) =>
            {
                int row = y / 32;
                int col = (x + (row % 2) * 32) / 64;
                float v = 0.93f + CellHash(col, row, 41) * 0.11f;
                int lx = (x + (row % 2) * 32) % 64;
                int ly = y % 32;
                if (lx < 3 || ly < 3) v *= 0.76f;     // junta
                else if (ly > 27) v *= 1.05f;         // luz no topo
                v *= 0.99f + CellHash(x, y, 43) * 0.03f;
                return v;
            });
        }

        static Texture2D StuccoTexture()
        {
            // Grao finissimo de tinta/reboco: quebra o plastico
            // chapado da parede sem sujar o pastel.
            return MakeTexture("Reboco", 128, (x, y) =>
            {
                float blotch = CellHash(x / 24, y / 24, 53);
                float grain = CellHash(x, y, 59);
                return 0.965f + blotch * 0.045f + grain * 0.025f;
            });
        }

        static Texture2D LeafTexture()
        {
            // Cachinhos de folha: celulas de 8px com tom proprio e
            // pontinho claro de sol em algumas. Na esfera da copa
            // vira textura de folhagem de brinquedo, nao ruido.
            return MakeTexture("Folhas", 128, (x, y) =>
            {
                float cell = CellHash(x / 8, y / 8, 67);
                float v = 0.88f + cell * 0.20f;
                if (CellHash(x / 4, y / 4, 71) > 0.90f) v *= 1.07f;
                if (CellHash(x, y, 73) > 0.985f) v *= 0.82f;
                return v;
            });
        }

        /// <summary>
        /// Toalha xadrez de piquenique (vermelho/branco de verdade,
        /// nao multiplicador): 64px, repetida pela escala do material.
        /// </summary>
        public static Texture2D GinghamTexture()
        {
            Texture2D tex;
            if (TextureCache.TryGetValue("ToalhaXadrez", out tex) && tex != null)
                return tex;
            tex = new Texture2D(64, 64);
            tex.name = "ToalhaXadrez";
            var red = new Color(0.92f, 0.32f, 0.30f);
            var cream = new Color(0.99f, 0.96f, 0.90f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool vx = (x / 16) % 2 == 0;
                    bool hy = (y / 16) % 2 == 0;
                    Color c = vx && hy ? red
                        : vx || hy ? Color.Lerp(red, cream, 0.55f) : cream;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache["ToalhaXadrez"] = tex;
            return tex;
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
            // Vertices duplicados por segmento: UV continuo ao redor
            // (u da a volta, v sobe) para a textura de telha assentar
            // no telhado conico sem costura esticada, e normais suaves
            // calculadas a mao (RecalculateNormals com vertice
            // duplicado achataria cada faceta; orelha/montanha/telhado
            // de brinquedo pedem curva macia).
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float slope = radius / Mathf.Max(0.01f, height);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                float am = (a0 + a1) * 0.5f;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, -height * 0.5f, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, -height * 0.5f, Mathf.Sin(a1) * radius);
                var n0 = new Vector3(Mathf.Cos(a0), slope, Mathf.Sin(a0)).normalized;
                var n1 = new Vector3(Mathf.Cos(a1), slope, Mathf.Sin(a1)).normalized;
                var nm = new Vector3(Mathf.Cos(am), slope + 0.35f, Mathf.Sin(am)).normalized;
                int b = verts.Count;
                verts.Add(new Vector3(0f, height * 0.5f, 0f)); normals.Add(nm);
                uvs.Add(new Vector2((i + 0.5f) / segments, 1f));
                verts.Add(p1); normals.Add(n1); uvs.Add(new Vector2((i + 1f) / segments, 0f));
                verts.Add(p0); normals.Add(n0); uvs.Add(new Vector2(i / (float)segments, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                // Tampa da base com normais proprias (para baixo)
                verts.Add(new Vector3(0f, -height * 0.5f, 0f)); normals.Add(Vector3.down);
                uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(p0); normals.Add(Vector3.down); uvs.Add(new Vector2(i / (float)segments, 0f));
                verts.Add(p1); normals.Add(Vector3.down); uvs.Add(new Vector2((i + 1f) / segments, 0f));
                tris.Add(b + 3); tris.Add(b + 4); tris.Add(b + 5);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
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
