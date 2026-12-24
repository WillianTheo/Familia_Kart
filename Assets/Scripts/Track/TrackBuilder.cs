using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Monta o cenario 3D do Circuito do Quintal por codigo.
    /// Direcao de arte: diorama de brinquedo estilo Link's Awakening (remake) —
    /// paleta pastel saturada, arvores fofas em cachos de esferas, casinhas com
    /// telhado colorido e janelas acesas, flores, nuvens macias, montanhas em
    /// camadas, sol quente com sombras suaves e neblina azul-clara.
    /// </summary>
    public static class TrackBuilder
    {
        // Paleta do diorama
        static readonly Color GrassA = new Color(0.36f, 0.72f, 0.30f);
        static readonly Color GrassB = new Color(0.30f, 0.65f, 0.27f);
        static readonly Color Asphalt = new Color(0.34f, 0.36f, 0.45f);
        static readonly Color CurbRed = new Color(0.92f, 0.30f, 0.26f);
        static readonly Color CurbWhite = new Color(0.98f, 0.97f, 0.94f);
        static readonly Color Trunk = new Color(0.50f, 0.34f, 0.20f);
        // Familia de cores compartilhada (auditoria de paleta pass3):
        // um dourado, um creme, duas madeiras e uma pedra para o
        // cenario inteiro — antes cada cantinho tinha o seu tom
        // quase-igual e o olho lia sujeira onde era so variacao.
        static readonly Color Gold = new Color(0.98f, 0.78f, 0.20f);
        static readonly Color Cream = new Color(0.99f, 0.95f, 0.86f);
        static readonly Color Wood = new Color(0.58f, 0.40f, 0.24f);
        static readonly Color WoodLight = new Color(0.72f, 0.52f, 0.32f);
        static readonly Color Stone = new Color(0.84f, 0.80f, 0.74f);
        static readonly Color RoofRed = new Color(0.88f, 0.38f, 0.26f);
        static readonly Color Terracotta = new Color(0.85f, 0.45f, 0.28f);
        // Auditoria de paleta pass4: tons que se repetiam soltos pelo
        // arquivo (cada um com um desviozinho) viram constante unica —
        // alem de coerencia, cor igual = mesmo material em cache =
        // menos grupos na fusao do CombineStatic.
        static readonly Color Ink = new Color(0.16f, 0.16f, 0.20f);      // quadriculado/pneu/letras
        static readonly Color Cord = new Color(0.30f, 0.24f, 0.20f);     // fios e cordoes
        static readonly Color Rock = new Color(0.72f, 0.74f, 0.78f);     // pedrinhas
        static readonly Color WarmGlow = new Color(1f, 0.80f, 0.42f);    // luz quente (janela/luzinha)
        static readonly Color[] FlowerColors =
        {
            new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
            new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
            new Color(0.99f, 0.72f, 0.85f),
        };
        // Cores de festa repetidas em bandeirolas/baloes/apex: um
        // conjunto so, para a festa da largada combinar com a da
        // arquibancada e com os totens das curvas.
        static readonly Color[] PartyColors =
        {
            new Color(0.95f, 0.35f, 0.40f), Gold,
            new Color(0.30f, 0.75f, 0.95f), new Color(0.45f, 0.85f, 0.40f),
            new Color(0.95f, 0.50f, 0.80f),
        };
        static readonly Color[] CanopyGreens =
        {
            new Color(0.22f, 0.62f, 0.26f), new Color(0.30f, 0.72f, 0.30f),
            new Color(0.16f, 0.54f, 0.30f), new Color(0.42f, 0.78f, 0.32f),
        };

        // Vidro quente unico de todas as janelas (casas + moinho +
        // vilarejo do horizonte): um material fora do cache, pulsando
        // bem de leve, para a vila inteira respirar junta sem custar
        // um material por casa. Criado na primeira janela.
        static Material _windowGlow;
        static Material WindowGlowMat()
        {
            if (_windowGlow == null)
            {
                _windowGlow = Visuals.UniqueEmissive(WarmGlow, 0.55f);
                MaterialAnimator.RegisterEmissivePulse(_windowGlow, WarmGlow,
                    0.55f, 0.07f, 0.6f, 4.1f);
            }
            return _windowGlow;
        }

        public static void Build(TrackSpline track, Transform root)
        {
            BuildGround(root);
            // Saia de terra clara sob as bordas, como base de maquete
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 2.0f, 0.005f,
                new Color(0.90f, 0.80f, 0.58f), -1, 6, SpeckleTexture(31, 0.90f, 1.06f));
            // Bordas vermelho/branco
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbRed, 0, 4,
                SpeckleTexture(23, 0.93f, 1.05f));
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbWhite, 1, 4,
                SpeckleTexture(29, 0.95f, 1.03f));
            // Asfalto azul-acinzentado macio, com grao fino de verdade
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth, 0.03f, Asphalt, -1, 6,
                SpeckleTexture(17, 0.86f, 1.10f));
            // Linhas brancas das bordas do asfalto
            BuildRibbon(track, root, -(TrackSpline.HalfWidth - 0.45f), 0.22f, 0.045f, CurbWhite, -1, 6,
                SpeckleTexture(29, 0.95f, 1.03f));
            BuildRibbon(track, root, TrackSpline.HalfWidth - 0.45f, 0.22f, 0.045f, CurbWhite, -1, 6,
                SpeckleTexture(29, 0.95f, 1.03f));
            BuildCenterDashes(track, root);
            BuildRumbleStrips(track, root);
            BuildStartLine(track, root);
            BuildStartArea(track, root);
            BuildTrackside(track, root);
            BuildApexMarkers(track, root);
            BuildDecor(track, root);
            BuildVillageSilhouette(root);
            BuildCloudShadows(root);
            BuildSky(root);
            ApplyShadowBudget(root);
        }

        static void BuildGround(Transform root)
        {
            // Grama com xadrez de corte (dois verdes) e pontinhos de variacao
            var tex = new Texture2D(256, 256);
            var rng = new System.Random(7);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    bool check = ((x / 64) + (y / 64)) % 2 == 0;
                    Color c = check ? GrassA : GrassB;
                    float n = (float)rng.NextDouble();
                    if (n > 0.975f) c = new Color(0.52f, 0.86f, 0.38f);       // broto claro
                    else if (n < 0.03f) c = new Color(0.22f, 0.53f, 0.23f);   // sombra de grama
                    else if (n > 0.9985f) c = new Color(0.99f, 0.92f, 0.55f); // florzinha
                    // Fio de grama: risquinho vertical de 3px, tom vizinho
                    if ((x * 31 + y * 17) % 89 == 0)
                        c = Color.Lerp(c, new Color(0.18f, 0.50f, 0.22f), 0.55f);
                    // Ruido fractal em duas escalas: manchas de capim
                    // mais seco/verde quebram o xadrez perfeito de
                    // maquete sem perder o desenho do corte.
                    float fbm = Visuals.Fbm(x / 256f, y / 256f, 3, 4, 7);
                    float dry = Visuals.Fbm(x / 256f, y / 256f, 2, 3, 19);
                    c = Color.Lerp(c, new Color(0.55f, 0.78f, 0.32f),
                        Mathf.Clamp01((dry - 0.58f) * 1.6f) * 0.35f);
                    float shade = 0.92f + fbm * 0.16f;
                    tex.SetPixel(x, y, new Color(c.r * shade, c.g * shade,
                        c.b * shade));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            var mat = new Material(Visuals.StdShader);
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(46f, 46f);
            mat.SetFloat("_Glossiness", 0.08f);
            // Relevo macio de capim + rugosidade variada: a grama
            // fosca pega micro-sombra do sol em vez de chapa verde.
            Visuals.ApplySurfaceMaps(mat,
                Visuals.NoiseNormalTexture("GramaNormal", 256, 7, 24, 4, 6f),
                0.45f, 0f, 0.08f, 0.60f, "Grama");
            mat.SetTextureScale("_BumpMap", new Vector2(46f, 46f));
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Grama";
            Object.Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(root, false);
            ground.transform.localScale = new Vector3(64f, 1f, 64f);
            var renderer = ground.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Fita ao longo da pista. centerOffset desloca o centro lateralmente;
        /// parity 0/1 alterna trechos (bordas), -1 desenha tudo.
        /// </summary>
        // Textura de grao procedural (quase branca: a cor vem do material).
        // Quebra a superficie chapada de plastico sem custo de renderer.
        static readonly System.Collections.Generic.Dictionary<string, Texture2D>
            SpeckleCache = new System.Collections.Generic.Dictionary<string, Texture2D>();

        static Texture2D SpeckleTexture(int seed, float dark, float light)
        {
            // Ruido fractal multi-oitava (manchas grandes + grao fino)
            // com pedrinhas claras raras: asfalto/terra de maquete com
            // variacao de verdade, nao chuvisco uniforme. Periodico:
            // repete ao longo da pista sem costura nem padrao obvio.
            string key = seed + "|" + dark + "|" + light;
            Texture2D cached;
            if (SpeckleCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            var tex = new Texture2D(256, 256);
            tex.name = "Grao" + seed;
            var rng = new System.Random(seed);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float n = Visuals.Fbm(x / 256f, y / 256f, 4, 5, seed);
                    float v = Mathf.Lerp(dark, light, n);
                    double r = rng.NextDouble();
                    if (r > 0.985) v = light * 1.06f;      // pedrinha clara
                    else if (r < 0.012) v = dark * 0.94f;  // grao escuro
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            SpeckleCache[key] = tex;
            return tex;
        }

        // Normal companheiro do grao: mesma semente/fractal, entao o
        // relevo casa com as manchas do albedo (asfalto e terra).
        static Texture2D SpeckleNormal(int seed)
        {
            return Visuals.NoiseNormalTexture("GraoNormal" + seed, 256,
                seed, 4, 5, 9f);
        }

        static void BuildRibbon(TrackSpline track, Transform root, float centerOffset,
            float halfWidth, float y, Color color, int parity, int segmentSamples,
            Texture2D tex = null)
        {
            int n = track.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (parity >= 0 && (i / segmentSamples) % 2 != parity) continue;
                int next = (i + 1) % n;
                Vector3 r0 = track.RightAt(i);
                Vector3 r1 = track.RightAt(next);
                Vector3 c0 = track.Points[i] + r0 * centerOffset;
                Vector3 c1 = track.Points[next] + r1 * centerOffset;
                int a = verts.Count;
                verts.Add(c0 - r0 * halfWidth + Vector3.up * y);
                verts.Add(c0 + r0 * halfWidth + Vector3.up * y);
                verts.Add(c1 - r1 * halfWidth + Vector3.up * y);
                verts.Add(c1 + r1 * halfWidth + Vector3.up * y);
                // V anda com a distancia na pista: o grao nao estica
                float segLen = track.Length / Mathf.Max(1, n);
                float v0 = i * segLen / 7f;
                float v1 = (i + 1) * segLen / 7f;
                uvs.Add(new Vector2(0f, v0)); uvs.Add(new Vector2(1f, v0));
                uvs.Add(new Vector2(0f, v1)); uvs.Add(new Vector2(1f, v1));
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var go = new GameObject(parity >= 0 ? "Bordas" : "Pista");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Visuals.StdShader);
            mat.color = color;
            if (tex != null)
            {
                mat.mainTexture = tex;
                // Asfalto/terra/borda pintada: relevo do grao +
                // rugosidade variada (fosco onde desgastou, fio de
                // brilho onde o pneu poliu). Semente lida do nome da
                // textura de grao para o normal casar com o albedo.
                int seed = 17;
                if (tex.name.StartsWith("Grao"))
                    int.TryParse(tex.name.Substring(4), out seed);
                float gloss = seed == 17 ? 0.16f : seed == 31 ? 0.10f : 0.30f;
                Visuals.ApplySurfaceMaps(mat, SpeckleNormal(seed), 0.55f,
                    0f, gloss, 0.65f, "Pista" + seed);
            }
            else mat.SetFloat("_Glossiness", 0.28f);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void BuildCenterDashes(TrackSpline track, Transform root)
        {
            // Tracejado central creme, bem de maquete — todos os tracos numa
            // malha so (1 renderer em vez de ~77 caixinhas)
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (float d = 4f; d < track.Length; d += 9f)
            {
                Vector3 p = track.PointAtDistance(d, 0f) + Vector3.up * 0.05f;
                Vector3 tan = track.TangentAtDistance(d);
                Vector3 right = new Vector3(tan.z, 0f, -tan.x);
                int a = verts.Count;
                verts.Add(p - right * 0.19f - tan * 1.6f);
                verts.Add(p + right * 0.19f - tan * 1.6f);
                verts.Add(p - right * 0.19f + tan * 1.6f);
                verts.Add(p + right * 0.19f + tan * 1.6f);
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            var go = new GameObject("TracejadoCentral");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Visuals.Mat(Cream);
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Verdadeiro se o ponto esta longe de qualquer trecho da pista
        /// (evita arvore/flor nascendo no asfalto de outra curva) e fora
        /// do laguinho e do moinho do miolo.
        /// </summary>
        static bool IsClearOfTrack(TrackSpline track, Vector3 p, float margin)
        {
            float limit = TrackSpline.HalfWidth + margin;
            float limitSq = limit * limit;
            for (int i = 0; i < track.Count; i += 4)
            {
                Vector3 q = track.Points[i];
                float dx = q.x - p.x;
                float dz = q.z - p.z;
                if (dx * dx + dz * dz < limitSq) return false;
            }
            // Laguinho (12,-76) e moinho (-26,-36): nao plantar dentro
            float px = (p.x - 12f) / 15f;
            float pz = (p.z + 76f) / 11f;
            if (px * px + pz * pz < 1f) return false;
            float mx = p.x + 26f;
            float mz = p.z + 36f;
            if (mx * mx + mz * mz < 64f) return false;
            return true;
        }

        /// <summary>Lado de fora da curva em d: +1 direita, -1 esquerda.</summary>
        static float OutsideSide(TrackSpline track, float d)
        {
            Vector3 t0 = track.TangentAtDistance(d - 15f);
            Vector3 t1 = track.TangentAtDistance(d + 15f);
            return Vector3.Cross(t0, t1).y < 0f ? 1f : -1f;
        }

        /// <summary>Grupo orientado pela pista: +Z ao longo, +X para a direita.</summary>
        static Transform TrackGroup(TrackSpline track, Transform root, string name, float d, float lat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = track.PointAtDistance(d, lat);
            go.transform.rotation = Quaternion.LookRotation(track.TangentAtDistance(d), Vector3.up);
            return go.transform;
        }

        /// <summary>
        /// Cordaozinho entre dois pontos (luzinhas do portal,
        /// bandeirolas): caixinha fina orientada de a ate b, entra
        /// na lista de combinacao de quem chamou. Sem ele as
        /// luzinhas/bandeiras flutuavam no ar.
        /// </summary>
        static void CordBetween(Transform parent, Vector3 a, Vector3 b,
            float thickness, Color color, List<GameObject> into)
        {
            Vector3 mid = (a + b) * 0.5f;
            float len = Vector3.Distance(a, b);
            if (len < 0.01f) return;
            var cord = Visuals.Box("Cordao", parent, mid,
                new Vector3(thickness, thickness, len), color);
            cord.transform.rotation = Quaternion.LookRotation(b - a, Vector3.up);
            Visuals.NoShadow(cord, true);
            into.Add(cord);
        }

        // Letras 3x5 de bloquinhos para a faixa de largada, nas duas
        // faces. Sem TextMesh/fonte: geometria pura, combinada depois.
        // Alfabeto de bloquinhos 3x5 compartilhado (faixa de largada,
        // letreiro da arquibancada). So as letras que os letreiros usam.
        static Dictionary<char, string[]> PixelGlyphs()
        {
            return new Dictionary<char, string[]>
            {
                { 'K', new[] { "#.#", "#.#", "##.", "#.#", "#.#" } },
                { 'A', new[] { ".#.", "#.#", "###", "#.#", "#.#" } },
                { 'R', new[] { "##.", "#.#", "##.", "#.#", "#.#" } },
                { 'T', new[] { "###", ".#.", ".#.", ".#.", ".#." } },
                { 'D', new[] { "##.", "#.#", "#.#", "#.#", "##." } },
                { 'F', new[] { "###", "#..", "##.", "#..", "#.." } },
                { 'M', new[] { "#.#", "###", "#.#", "#.#", "#.#" } },
                { 'I', new[] { "###", ".#.", ".#.", ".#.", "###" } },
                { 'L', new[] { "#..", "#..", "#..", "#..", "###" } },
                { ' ', new[] { "...", "...", "...", "...", "..." } },
            };
        }

        /// <summary>
        /// Letreiro de bloquinhos numa face so, em coordenadas locais do
        /// pai: center e o meio do texto, right e para onde o texto
        /// cresce (do ponto de vista de quem le), normal aponta para o
        /// leitor. Bloquinhos entram na lista de fusao de quem chamou.
        /// </summary>
        static void BuildPixelText(Transform parent, Vector3 center,
            Vector3 right, Vector3 normal, string text, float px,
            Color ink, List<GameObject> into)
        {
            var glyphs = PixelGlyphs();
            float pitch = px * 4f;
            float totalW = pitch * text.Length - px;
            for (int ci = 0; ci < text.Length; ci++)
            {
                string[] glyph;
                if (!glyphs.TryGetValue(text[ci], out glyph)) continue;
                float x0 = -totalW * 0.5f + ci * pitch;
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        if (glyph[row][col] != '#') continue;
                        Vector3 pos = center
                            + right * (x0 + col * px)
                            + Vector3.up * ((2 - row) * px);
                        var block = Visuals.Box("LetraLetreiro", parent, pos,
                            new Vector3(px * 0.92f, px * 0.92f, 0.08f), ink);
                        block.transform.localRotation =
                            Quaternion.LookRotation(normal, Vector3.up);
                        Visuals.NoShadow(block, true);
                        into.Add(block);
                    }
            }
        }

        static void BuildBannerLetters(Transform root, Vector3 p, Vector3 tan, Vector3 right)
        {
            var glyphs = PixelGlyphs();
            const string text = "KART DA FAMILIA";
            const float px = 0.17f;          // tamanho do bloquinho
            const float pitch = px * 4f;     // letra 3 + 1 de respiro
            float totalW = pitch * text.Length - px;
            var ink = new Color(0.12f, 0.22f, 0.38f); // azul-marinho da faixa
            var blocks = new List<GameObject>();
            for (int face = -1; face <= 1; face += 2)
            {
                // Quem olha a face ve as letras da esquerda para a
                // direita: face de tras (face=-1) cresce ao longo de
                // +right; a da frente, ao longo de -right.
                float dir = -face;
                for (int ci = 0; ci < text.Length; ci++)
                {
                    string[] glyph;
                    if (!glyphs.TryGetValue(text[ci], out glyph)) continue;
                    float x0 = -totalW * 0.5f + ci * pitch;
                    for (int row = 0; row < 5; row++)
                        for (int col = 0; col < 3; col++)
                        {
                            if (glyph[row][col] != '#') continue;
                            Vector3 pos = p
                                + Vector3.up * (7.6f + (2 - row) * px)
                                + right * (dir * (x0 + col * px))
                                + tan * (face * 0.23f);
                            var block = Visuals.Box("LetraFaixa", root, pos,
                                new Vector3(px * 0.92f, px * 0.92f, 0.08f), ink);
                            block.transform.rotation =
                                Quaternion.LookRotation(tan, Vector3.up);
                            Visuals.NoShadow(block, true);
                            blocks.Add(block);
                        }
                    // Acento do I de FAMILIA (penultima letra util):
                    // bloquinho inclinado nao da; um pontinho acima basta.
                    if (ci == 12)
                    {
                        Vector3 pos = p + Vector3.up * (7.6f + 3.1f * px)
                            + right * (dir * (x0 + px))
                            + tan * (face * 0.23f);
                        var accent = Visuals.Box("AcentoFaixa", root, pos,
                            new Vector3(px * 0.92f, px * 0.6f, 0.08f), ink);
                        accent.transform.rotation =
                            Quaternion.LookRotation(tan, Vector3.up);
                        Visuals.NoShadow(accent, true);
                        blocks.Add(accent);
                    }
                }
            }
            Visuals.CombineStatic(root, "NomeFaixa", blocks, false, false);
        }

        /// <summary>
        /// Dentes de zebra (rumble strip) no lado de fora das curvas de
        /// verdade: caixinhas vermelho/branco alternadas logo apos a
        /// borda, onde o piloto le "aqui a curva aperta". Curvatura
        /// medida pela mudanca de direcao da spline; reta nao ganha
        /// dente. Tudo fundido: 2 renderizadores para a volta inteira.
        /// </summary>
        static void BuildRumbleStrips(TrackSpline track, Transform root)
        {
            var teeth = new List<GameObject>();
            int toothIndex = 0;
            for (float d = 0f; d < track.Length; d += 3.4f)
            {
                Vector3 t0 = track.TangentAtDistance(d - 13f);
                Vector3 t1 = track.TangentAtDistance(d + 13f);
                float angle = Vector3.Angle(t0, t1);
                if (angle < 26f) continue;
                float outside = OutsideSide(track, d);
                Vector3 pos = track.PointAtDistance(d,
                    outside * (TrackSpline.HalfWidth + 1.45f));
                // Nao invadir a reta da largada nem nascer sobre outra curva
                if (!IsClearOfTrack(track, pos, 1.0f)) continue;
                var tooth = Visuals.Box("DenteZebra", root,
                    pos + Vector3.up * 0.055f,
                    new Vector3(0.85f, 0.09f, 2.5f),
                    toothIndex % 2 == 0 ? CurbRed : CurbWhite);
                tooth.transform.rotation = Quaternion.LookRotation(
                    track.TangentAtDistance(d), Vector3.up);
                Visuals.NoShadow(tooth);
                teeth.Add(tooth);
                toothIndex++;
            }
            Visuals.CombineStatic(root, "DentesZebra", teeth, false, true);
        }

        static void BuildStartLine(TrackSpline track, Transform root)
        {
            // Quadriculado fino (16x4 casas de ~0,9m): de perto le como
            // pintura de pista de brinquedo, nao tabuleiro gigante. Um
            // graozinho de desgaste por casa quebra o chapado.
            var tex = new Texture2D(128, 32);
            var checkerRng = new System.Random(5);
            for (int yy = 0; yy < 32; yy++)
                for (int xx = 0; xx < 128; xx++)
                {
                    bool dark = ((xx / 8) + (yy / 8)) % 2 == 0;
                    Color c = dark ? Ink : CurbWhite;
                    float wear = 0.96f + (float)checkerRng.NextDouble() * 0.06f;
                    tex.SetPixel(xx, yy, c * wear);
                }
            tex.Apply();
            tex.anisoLevel = 8;
            var mat = new Material(Visuals.StdShader);
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.3f);
            Vector3 p = track.PointAtDistance(0f, 0f);
            Vector3 tan = track.TangentAtDistance(0f);
            var line = GameObject.CreatePrimitive(PrimitiveType.Plane);
            line.name = "Largada";
            Object.Destroy(line.GetComponent<Collider>());
            line.transform.SetParent(root, false);
            line.transform.position = p + Vector3.up * 0.055f;
            line.transform.rotation = Quaternion.LookRotation(tan, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            line.transform.localScale = new Vector3(TrackSpline.HalfWidth * 0.2f, 1f, 0.35f);
            line.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Visuals.NoShadow(line);

            // Filetes dourados emoldurando o quadriculado: leitura instantanea
            // da linha mesmo vindo rapido na reta final
            // Filetes + moldura da faixa: mesmo dourado, uma malha so
            var goldTrim = new List<GameObject>();
            for (int s = -1; s <= 1; s += 2)
            {
                var strip = Visuals.Box("FileteLargada", root,
                    p + tan * (s * 2.05f) + Vector3.up * 0.055f,
                    new Vector3(TrackSpline.HalfWidth * 2f, 0.05f, 0.38f), Gold);
                strip.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                goldTrim.Add(strip);
            }

            // Portal de largada: postes listrados com bolas no topo,
            // faixa quadriculada e bandeirinhas coloridas penduradas
            Vector3 right = new Vector3(tan.z, 0f, -tan.x);
            float postLat = TrackSpline.HalfWidth + 1.6f;
            var portalCylinders = new List<GameObject>();
            var portalBalls = new List<GameObject>();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 basePos = p + right * s * postLat;
                // Plinto de pedra e anel dourado: poste de brinquedo bem acabado
                var plinth = Visuals.Cylinder("PlintoPoste", root, basePos + Vector3.up * 0.32f,
                    new Vector3(1.7f, 0.32f, 1.7f), Stone);
                plinth.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.StoneMat(Stone);
                portalCylinders.Add(plinth);
                portalCylinders.Add(Visuals.Cylinder("AnelPlinto", root, basePos + Vector3.up * 0.72f,
                    new Vector3(1.15f, 0.14f, 1.15f), Gold));
                for (int seg = 0; seg < 5; seg++)
                    portalCylinders.Add(Visuals.Cylinder("Poste", root, basePos + Vector3.up * (0.8f + seg * 1.55f),
                        new Vector3(0.55f, 0.78f, 0.55f),
                        seg % 2 == 0 ? CurbRed : CurbWhite));
                portalBalls.Add(Visuals.WithMaterial(Visuals.Sphere("BolaPoste", root, basePos + Vector3.up * 8.3f,
                    Vector3.one * 1.15f, Gold),
                    Visuals.Glossy(Gold)));
                // Floreira de terracota abraçando o pe do poste:
                // o portal nasce do jardim, nao do asfalto
                portalCylinders.Add(Visuals.Cylinder("FloreiraPortal", root,
                    basePos + right * s * 1.55f + Vector3.up * 0.34f,
                    new Vector3(1.25f, 0.34f, 1.25f), Terracotta));
                portalBalls.Add(Visuals.Sphere("FlorPortal", root,
                    basePos + right * s * 1.55f + Vector3.up * 0.86f,
                    new Vector3(1.05f, 0.62f, 1.05f),
                    s < 0 ? new Color(0.98f, 0.45f, 0.60f)
                          : new Color(0.99f, 0.85f, 0.30f)));
            }
            Visuals.CombineStatic(root, "PostesPortal", portalCylinders, true, true);
            Visuals.CombineStatic(root, "BolasPortal", portalBalls, true, true);
            // Faixa com quadriculado na mesma escala fina da linha
            var bannerTex = new Texture2D(256, 32);
            for (int yy = 0; yy < 32; yy++)
                for (int xx = 0; xx < 256; xx++)
                    bannerTex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? Ink : CurbWhite);
            bannerTex.Apply();
            bannerTex.anisoLevel = 8;
            var bannerMat = new Material(Visuals.StdShader);
            bannerMat.mainTexture = bannerTex;
            bannerMat.SetFloat("_Glossiness", 0.35f);
            var banner = Visuals.Box("Faixa", root, p + Vector3.up * 7.6f,
                new Vector3(postLat * 2f, 1.5f, 0.35f), Color.white);
            banner.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
            banner.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;
            // Nome da faixa em letras de bloquinhos 3x5 (builds #3/#4:
            // o TextMesh saia com os glifos empilhados no aparelho,
            // mesmo com a fonte embutida atribuida — fonte/atlas de
            // TextMesh criado por script nao e confiavel no player).
            // Bloquinho nao depende de fonte nenhuma, combina com o
            // visual de brinquedo e entra no CombineStatic.
            BuildBannerLetters(root, p, tan, right);
            // Moldura dourada da faixa + bandeiras quadriculadas nos postes,
            // tremulando para a frente da corrida. Faixa e bandeiras tem o
            // mesmo material: fundem numa malha so (3 renderers viram 1).
            var bannerParts = new List<GameObject> { banner };
            for (int s = -1; s <= 1; s += 2)
            {
                var trim = Visuals.Box("MolduraFaixa", root,
                    p + Vector3.up * (7.6f + s * 0.82f),
                    new Vector3(postLat * 2f + 0.5f, 0.20f, 0.48f), Gold);
                trim.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                goldTrim.Add(trim);
                var sideFlag = Visuals.Box("BandeiraPoste", root,
                    p + right * s * postLat + tan * 1.25f + Vector3.up * 7.35f,
                    new Vector3(0.09f, 1.55f, 2.4f), Color.white);
                sideFlag.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                sideFlag.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;
                bannerParts.Add(sideFlag);
            }
            Visuals.CombineStatic(root, "FaixaLargada", bannerParts, false, true);

            var flagColors = PartyColors;
            var portalFlags = new List<GameObject>();
            for (int i = 0; i < 13; i++)
            {
                float t = i / 12f;
                float lat = Mathf.Lerp(-postLat, postLat, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.9f;
                var flag = Visuals.Cone("Bandeirinha", root,
                    p + right * lat + Vector3.up * (6.55f - sag),
                    0.42f, 0.95f, flagColors[i % flagColors.Length], 4);
                flag.transform.rotation = Quaternion.LookRotation(tan, Vector3.up)
                    * Quaternion.Euler(180f, 0f, 0f);
                flag.transform.localScale = new Vector3(1f, 1f, 0.25f);
                flag.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Translucent(flagColors[i % flagColors.Length]);
                portalFlags.Add(flag);
            }
            Visuals.CombineStatic(root, "BandeirinhasPortal", portalFlags, false, true);
            // Cordao de luzinhas quentes sob a faixa: festa de quintal.
            // De dia o brilho e gentil (0.75): aceso, nao neon.
            // O fio entre as lampadinhas entra na mesma combinacao
            // (grupo proprio pelo material escuro do cordao).
            // Material proprio (fora do cache) pulsando de leve: festa de
            // quintal com luzinha viva, sem pulsar junto janela/item que
            // por acaso tenha a mesma cor. Um material, 15 lampadinhas.
            var bulbMat = Visuals.UniqueEmissive(WarmGlow, 0.75f);
            MaterialAnimator.RegisterEmissivePulse(bulbMat, WarmGlow,
                0.75f, 0.16f, 2.3f, 0.8f);
            var bulbs = new List<GameObject>();
            Vector3 prevBulb = Vector3.zero;
            for (int i = 0; i < 15; i++)
            {
                float t = i / 14f;
                float lat = Mathf.Lerp(-postLat + 0.4f, postLat - 0.4f, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.55f;
                Vector3 bulbPos = p + right * lat + tan * 0.45f
                    + Vector3.up * (6.62f - sag);
                var bulb = Visuals.Sphere("LuzinhaPortal", root, bulbPos,
                    Vector3.one * 0.30f, Color.white);
                bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;
                bulbs.Add(bulb);
                if (i > 0)
                    CordBetween(root, prevBulb + Vector3.up * 0.16f,
                        bulbPos + Vector3.up * 0.16f, 0.035f,
                        Cord, bulbs);
                prevBulb = bulbPos;
            }
            Visuals.CombineStatic(root, "LuzinhasPortal", bulbs, false, false);
            Visuals.CombineStatic(root, "DouradosPortal", goldTrim, false, true);
        }

        /// <summary>
        /// Area da largada como momento heroi: vagas pintadas da grade,
        /// arquibancada com torcida colorida no miolo, podio com trofeu,
        /// baloes, bandeirolas ao longo da reta e pilhas de pneus.
        /// Tudo fora da pista (lateral alem da saia de terra).
        /// </summary>
        static void BuildStartArea(TrackSpline track, Transform root)
        {
            BuildGridSlots(track, root);
            BuildGrandstand(track, root);
            BuildPodium(track, root);
            BuildBunting(track, root);
            BuildBalloonCluster(root, track.PointAtDistance(2f, -(TrackSpline.HalfWidth + 3.4f)));
            BuildBalloonCluster(root, track.PointAtDistance(2f, TrackSpline.HalfWidth + 3.4f));
            BuildBalloonCluster(root, track.PointAtDistance(-30f, -(TrackSpline.HalfWidth + 4.2f)));
            // Pilhas de pneus emoldurando a reta de largada
            var tireBodies = new List<GameObject>();
            var tireTrim = new List<GameObject>();
            BuildTireStack(track, root, 20f, -(TrackSpline.HalfWidth + 3.6f), tireBodies, tireTrim);
            BuildTireStack(track, root, 20f, TrackSpline.HalfWidth + 3.6f, tireBodies, tireTrim);
            BuildTireStack(track, root, 40f, -(TrackSpline.HalfWidth + 3.6f), tireBodies, tireTrim);
            BuildTireStack(track, root, -38f, TrackSpline.HalfWidth + 3.6f, tireBodies, tireTrim);
            Visuals.CombineStatic(root, "PilhasPneus", tireBodies, true, true);
            Visuals.CombineStatic(root, "FaixasPneus", tireTrim, false, true);
        }

        static void BuildGridSlots(TrackSpline track, Transform root)
        {
            // Vagas pintadas exatamente onde a grade para (dist -8..-29,
            // lateral +-3.2, como no RaceManager): moldura creme + miolo
            var slotBoxes = new List<GameObject>();
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 2; col++)
                {
                    float d = -8f - row * 7f;
                    float lat = col == 0 ? -3.2f : 3.2f;
                    var slot = TrackGroup(track, root, "VagaGrade", d, lat);
                    slotBoxes.Add(Visuals.Box("MolduraVaga", slot, Vector3.up * 0.045f,
                        new Vector3(2.7f, 0.04f, 3.9f), Cream));
                    // Miolo um passo mais fundo que o asfalto, mesmo azul
                    slotBoxes.Add(Visuals.Box("MioloVaga", slot, Vector3.up * 0.06f,
                        new Vector3(2.25f, 0.04f, 3.45f), new Color(0.27f, 0.29f, 0.39f)));
                }
            Visuals.CombineStatic(root, "VagasGrade", slotBoxes, false, true);
        }

        static void BuildGrandstand(TrackSpline track, Transform root)
        {
            // Arquibancada no miolo (lateral negativa), de frente para a
            // grade: e o que a camera ve atras dos karts na largada/menu.
            // Grupo: +Z ao longo da pista, +X em direcao a pista.
            var stand = TrackGroup(track, root, "Arquibancada", -10f, -16.5f);
            Color wood = WoodLight;
            Color cream = Cream;
            var standBoxes = new List<GameObject>();
            var standPosts = new List<GameObject>();
            var standBase = Visuals.Box("BaseArquibancada", stand, new Vector3(-1.8f, 0.35f, 0f),
                new Vector3(7.6f, 0.7f, 36f), Stone);
            standBase.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StoneMat(Stone, 8f);
            standBoxes.Add(standBase);
            for (int tier = 0; tier < 3; tier++)
            {
                var tierBox = Visuals.Box("DegrauArquibancada", stand,
                    new Vector3(0.9f - tier * 1.9f, 0.95f + tier * 1.05f, 0f),
                    new Vector3(2.0f, 0.5f, 34f), tier % 2 == 0 ? wood : cream);
                if (tier % 2 == 0)
                    tierBox.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.WoodMat(wood, 10f);
                standBoxes.Add(tierBox);
            }
            standBoxes.Add(Visuals.RoundedBox("FundoArquibancada", stand, new Vector3(-4.6f, 2.6f, 0f),
                new Vector3(0.5f, 5.2f, 36f), new Color(0.96f, 0.90f, 0.80f)));
            // Telhadinho listrado de feira sobre a torcida
            for (int i = 0; i < 6; i++)
            {
                var stripe = Visuals.Box("ListraTelhado", stand,
                    new Vector3(-1.7f, 6.15f, -15f + i * 6f),
                    new Vector3(8.6f, 0.28f, 6f),
                    i % 2 == 0 ? CurbRed : CurbWhite);
                stripe.transform.localRotation = Quaternion.Euler(0f, 0f, 9f);
                standBoxes.Add(stripe);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2)
                    standPosts.Add(Visuals.Cylinder("PosteArquibancada", stand,
                        new Vector3(s < 0 ? -4.2f : 1.6f, 2.9f, e * 16.8f),
                        new Vector3(0.34f, 2.9f, 0.34f), wood));
            // Babadinho festone do toldo: meia-esferinhas alternadas
            // na borda da frente, como barraca de feira de maquete
            for (int i = 0; i < 17; i++)
                standBoxes.Add(Visuals.Sphere("BabadoToldo", stand,
                    new Vector3(2.55f, 6.42f, -16f + i * 2f),
                    new Vector3(0.85f, 0.85f, 1.9f),
                    i % 2 == 0 ? CurbRed : CurbWhite));
            // Gradezinha da frente com bandeirolas
            standBoxes.Add(Visuals.Box("GradeArquibancada", stand, new Vector3(2.1f, 1.35f, 0f),
                new Vector3(0.16f, 0.16f, 34f), cream));
            Visuals.CombineStatic(root, "EstruturaArquibancada", standBoxes, true, true);
            // Bandeiras nos cantos do telhado: a arquibancada vira marco
            // da reta de largada vista de qualquer ponto da volta
            var standFlags = new List<GameObject>();
            for (int e = -1; e <= 1; e += 2)
            {
                // Mastros entram na combinacao dos postes (mesma madeira)
                standPosts.Add(Visuals.Cylinder("MastroArquibancada", stand,
                    new Vector3(-4.2f, 7.6f, e * 16.8f),
                    new Vector3(0.18f, 1.7f, 0.18f), wood));
                var cornerFlag = Visuals.Cone("BandeiraArquibancada", stand,
                    new Vector3(-4.2f, 8.85f, e * 16.8f + 0.85f),
                    0.55f, 1.9f,
                    e < 0 ? PartyColors[0] : PartyColors[2], 4);
                cornerFlag.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cornerFlag.transform.localScale = new Vector3(0.22f, 1f, 1f);
                standFlags.Add(cornerFlag);
            }
            var flagColors = new[]
            {
                PartyColors[0], PartyColors[1], PartyColors[2],
                PartyColors[3], PartyColors[4], new Color(0.75f, 0.45f, 0.95f),
            };
            for (int i = 0; i < 12; i++)
            {
                var flag = Visuals.Cone("BandeirolaArquibancada", stand,
                    new Vector3(2.1f, 0.85f, -15.4f + i * 2.8f),
                    0.42f, 0.95f, flagColors[i % flagColors.Length], 4);
                flag.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                flag.transform.localScale = new Vector3(0.25f, 1f, 1f);
                flag.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Translucent(flagColors[i % flagColors.Length]);
                standFlags.Add(flag);
            }
            Visuals.CombineStatic(root, "PostesArquibancada", standPosts, true, true);
            Visuals.CombineStatic(root, "BandeirolasArquibancada", standFlags, false, true);
            // Torcida: bolinhas coloridas nas cores dos karts da familia,
            // sentadas nos tres degraus (capsula = corpinho + cabeca num so)
            var crowdColors = new[]
            {
                new Color(0.15f, 0.45f, 0.95f), new Color(0.95f, 0.35f, 0.65f),
                new Color(0.45f, 0.85f, 0.30f), new Color(0.98f, 0.80f, 0.15f),
                new Color(0.75f, 0.30f, 0.85f), new Color(0.90f, 0.50f, 0.15f),
                new Color(0.55f, 0.80f, 0.95f), new Color(0.85f, 0.40f, 0.75f),
                new Color(0.98f, 0.95f, 0.88f), new Color(0.55f, 0.57f, 0.60f),
            };
            var rng = new System.Random(99);
            var fans = new List<GameObject>();
            for (int tier = 0; tier < 3; tier++)
                for (int i = 0; i < 14; i++)
                {
                    if (rng.NextDouble() < 0.12) continue; // lugarzinho vazio
                    float z = -15.6f + i * 2.4f + (float)rng.NextDouble() * 0.7f;
                    float s = 0.85f + (float)rng.NextDouble() * 0.35f;
                    fans.Add(Visuals.Capsule("Torcida", stand,
                        new Vector3(0.9f - tier * 1.9f, 1.75f + tier * 1.05f, z),
                        new Vector3(0.62f, 0.58f, 0.62f) * s,
                        crowdColors[rng.Next(crowdColors.Length)]));
                }
            Visuals.CombineStatic(root, "Torcida", fans, false, true);
            // Letreiro de estadio sobre o telhado, de frente para a pista:
            // placa chanfrada creme com FAMILIA em bloquinhos, nos mesmos
            // moldes da faixa de largada. Fundido: placa+postes+letras.
            var signParts = new List<GameObject>();
            for (int e = -1; e <= 1; e += 2)
                signParts.Add(Visuals.Cylinder("PosteLetreiro", stand,
                    new Vector3(-3.4f, 7.3f, e * 4.6f),
                    new Vector3(0.30f, 1.5f, 0.30f), wood));
            signParts.Add(Visuals.RoundedBox("PlacaLetreiro", stand,
                new Vector3(-3.4f, 8.55f, 0f),
                new Vector3(0.35f, 2.1f, 12.4f), Cream));
            signParts.Add(Visuals.Box("FileteLetreiro", stand,
                new Vector3(-3.18f, 9.42f, 0f),
                new Vector3(0.14f, 0.22f, 12.4f), CurbRed));
            signParts.Add(Visuals.Box("FileteLetreiro", stand,
                new Vector3(-3.18f, 7.68f, 0f),
                new Vector3(0.14f, 0.22f, 12.4f), CurbRed));
            // Quem le esta na pista (+X do grupo) olhando para -X: o
            // texto cresce para +Z do grupo (direita do leitor).
            BuildPixelText(stand, new Vector3(-3.16f, 8.55f, 0f),
                Vector3.forward, Vector3.right, "FAMILIA", 0.34f,
                new Color(0.12f, 0.22f, 0.38f), signParts);
            Visuals.CombineStatic(root, "LetreiroArquibancada", signParts,
                false, true);
        }

        static void BuildPodium(TrackSpline track, Transform root)
        {
            // Podio pos-linha no miolo, com trofeu dourado esperando
            var podium = TrackGroup(track, root, "Podio", 17f, -13.5f);
            var podiumParts = new List<GameObject>();
            // Tapetinho vermelho de chegada na frente do podio
            podiumParts.Add(Visuals.Box("TapetePodio", podium, new Vector3(2.6f, 0.06f, 0f),
                new Vector3(3.4f, 0.10f, 7.4f), new Color(0.85f, 0.24f, 0.28f)));
            // Degraus chanfrados: podio de brinquedo, nao caixote
            podiumParts.Add(Visuals.RoundedBox("Podio1", podium, new Vector3(0f, 0.55f, 0f),
                new Vector3(2.0f, 1.1f, 2.0f), Cream));
            podiumParts.Add(Visuals.RoundedBox("Podio2", podium, new Vector3(0f, 0.38f, -2.1f),
                new Vector3(2.0f, 0.76f, 2.0f), new Color(0.80f, 0.82f, 0.88f)));
            podiumParts.Add(Visuals.RoundedBox("Podio3", podium, new Vector3(0f, 0.26f, 2.1f),
                new Vector3(2.0f, 0.52f, 2.0f), new Color(0.92f, 0.66f, 0.42f)));
            // Medalhas na frente de cada degrau (ouro/prata/bronze)
            var medalColors = new[] { Gold, new Color(0.85f, 0.87f, 0.92f),
                new Color(0.85f, 0.55f, 0.30f) };
            var medalPos = new[]
            {
                new Vector3(1.04f, 0.55f, 0f), new Vector3(1.04f, 0.38f, -2.1f),
                new Vector3(1.04f, 0.26f, 2.1f),
            };
            for (int i = 0; i < 3; i++)
            {
                var medal = Visuals.Cylinder("MedalhaPodio", podium, medalPos[i],
                    new Vector3(0.52f, 0.07f, 0.52f), medalColors[i],
                    new Vector3(0f, 0f, 90f));
                medal.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Glossy(medalColors[i]);
                podiumParts.Add(medal);
            }
            var gold = Visuals.Glossy(Gold);
            podiumParts.Add(Visuals.WithMaterial(Visuals.Cylinder("PeTrofeu", podium, new Vector3(0f, 1.28f, 0f),
                new Vector3(0.42f, 0.18f, 0.42f), Gold), gold));
            podiumParts.Add(Visuals.WithMaterial(Visuals.Cylinder("TacaTrofeu", podium, new Vector3(0f, 1.78f, 0f),
                new Vector3(0.78f, 0.42f, 0.78f), Gold), gold));
            for (int s = -1; s <= 1; s += 2)
                podiumParts.Add(Visuals.WithMaterial(Visuals.Sphere("AlcaTrofeu", podium,
                    new Vector3(0f, 1.82f, s * 0.52f), Vector3.one * 0.30f,
                    Gold), gold));
            // Podio inteiro fundido por material: 11 pecas, ~7 malhas
            Visuals.CombineStatic(root, "Podio", podiumParts, true, true);
        }

        static void BuildBunting(TrackSpline track, Transform root)
        {
            // Cordas de bandeirolas dos postes do portal ate mastros a
            // frente, dos dois lados da reta: tunel de festa na largada
            var flagColors = PartyColors;
            float lat = TrackSpline.HalfWidth + 1.6f;
            var buntingFlags = new List<GameObject>();
            var buntingPoles = new List<GameObject>();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 from = track.PointAtDistance(0f, s * lat) + Vector3.up * 7.9f;
                Vector3 poleBase = track.PointAtDistance(26f, s * lat);
                buntingPoles.Add(Visuals.Cylinder("MastroBandeirolas", root, poleBase + Vector3.up * 3.1f,
                    new Vector3(0.30f, 3.1f, 0.30f), Wood));
                buntingPoles.Add(Visuals.Sphere("BolaMastro", root, poleBase + Vector3.up * 6.45f,
                    Vector3.one * 0.62f, Gold));
                Vector3 to = poleBase + Vector3.up * 6.2f;
                Vector3 tan = track.TangentAtDistance(13f);
                Vector3 prev = from;
                for (int i = 1; i <= 9; i++)
                {
                    float t = i / 10f;
                    Vector3 p = Vector3.Lerp(from, to, t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * 1.15f;
                    // Fio da bandeirola: segmentos seguindo a catenaria
                    CordBetween(root, prev, p, 0.035f,
                        Cord, buntingFlags);
                    prev = p;
                    var flag = Visuals.Cone("Bandeirola", root, p - Vector3.up * 0.45f,
                        0.40f, 0.90f, flagColors[i % flagColors.Length], 4);
                    flag.transform.rotation = Quaternion.LookRotation(tan, Vector3.up)
                        * Quaternion.Euler(180f, 0f, 0f);
                    flag.transform.localScale = new Vector3(1f, 1f, 0.25f);
                    flag.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.Translucent(flagColors[i % flagColors.Length]);
                    buntingFlags.Add(flag);
                }
                CordBetween(root, prev, to, 0.035f,
                    Cord, buntingFlags);
            }
            Visuals.CombineStatic(root, "MastrosBandeirolas", buntingPoles, true, true);
            Visuals.CombineStatic(root, "BandeirolasLargada", buntingFlags, false, true);
        }

        static void BuildBalloonCluster(Transform root, Vector3 basePos)
        {
            // Cachos de baloes envernizados balancando de leve (so visual)
            var cluster = new GameObject("Baloes");
            cluster.transform.SetParent(root, false);
            cluster.transform.position = basePos;
            var animator = cluster.AddComponent<DioramaAnimator>();
            animator.BobAmplitude = 0.16f;
            animator.BobSpeed = 1.15f;
            var colors = new[] { PartyColors[0], PartyColors[2], PartyColors[1] };
            var clusterParts = new List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                var offset = new Vector3(Mathf.Cos(a) * 0.55f, 3.1f + i * 0.45f, Mathf.Sin(a) * 0.55f);
                var balloon = Visuals.Sphere("Balao", cluster.transform, offset,
                    new Vector3(0.95f, 1.15f, 0.95f), colors[i]);
                balloon.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Glossy(colors[i]);
                clusterParts.Add(balloon);
                // Nozinho do balao + corda ate o peso, fundidos no
                // cacho que balanca (3 cordas + 3 nozinhos = 1 malha
                // por material, nao 6 renderizadores)
                var knot = Visuals.Cone("NoBalao", cluster.transform,
                    offset + Vector3.down * 0.66f, 0.14f, 0.28f, colors[i], 8);
                knot.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Glossy(colors[i]);
                knot.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                clusterParts.Add(knot);
                clusterParts.Add(Visuals.Cylinder("CordaBalao", cluster.transform,
                    offset + Vector3.down * 1.55f, new Vector3(0.035f, 1.05f, 0.035f),
                    new Color(0.40f, 0.34f, 0.28f)));
            }
            var weight = Visuals.Cylinder("PesoBaloes", cluster.transform, Vector3.up * 0.28f,
                new Vector3(0.85f, 0.28f, 0.85f), Stone);
            weight.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StoneMat(Stone);
            Visuals.CombineStatic(cluster.transform, "CordasBaloes",
                clusterParts, false, false);
        }

        static void BuildTireStack(TrackSpline track, Transform root, float d, float lat,
            List<GameObject> bodies, List<GameObject> trim)
        {
            var stack = TrackGroup(track, root, "PilhaPneus", d, lat);
            var dark = Ink;
            var tireBody = Visuals.Cylinder("Pneus", stack, Vector3.up * 0.78f,
                new Vector3(1.65f, 0.78f, 1.65f), dark);
            tireBody.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Rubber(dark);
            bodies.Add(tireBody);
            trim.Add(Visuals.Cylinder("FaixaPneu", stack, Vector3.up * 0.55f,
                new Vector3(1.72f, 0.13f, 1.72f), CurbWhite));
            trim.Add(Visuals.Cylinder("FaixaPneu", stack, Vector3.up * 1.18f,
                new Vector3(1.72f, 0.13f, 1.72f), CurbRed));
            trim.Add(Visuals.Cylinder("TopoPneu", stack, Vector3.up * 1.60f,
                new Vector3(1.05f, 0.07f, 1.05f), new Color(0.30f, 0.30f, 0.36f)));
        }

        /// <summary>
        /// Detalhe de beira de pista que vende o diorama da camera de
        /// perseguicao: lampadas, placas de curva, cercas vivas, canteiros,
        /// fardos de feno, pedras, laguinho e moinho no miolo.
        /// </summary>
        static void BuildTrackside(TrackSpline track, Transform root)
        {
            BuildBenchesAndPlanters(track, root);
            BuildRanchFences(track, root);
            BuildLamps(track, root);
            BuildChevronSigns(track, root);
            BuildHedges(track, root);
            BuildFlowerBeds(track, root);
            BuildHayBales(track, root);
            BuildPond(root);
            BuildWindmill(root);
        }

        /// <summary>
        /// Bancos de pracinha e floreiras chanfradas em pontos de vista
        /// da volta (reta da largada, saidas de curva): mobiliario de
        /// quintal onde a camera passa perto. Tudo numa fusao so por
        /// material (madeira/terracota/verde/flor).
        /// </summary>
        static void BuildBenchesAndPlanters(TrackSpline track, Transform root)
        {
            var parts = new List<GameObject>();
            float[] benchSpots = { -64f, 58f, 176f, 386f, 512f, 640f };
            for (int i = 0; i < benchSpots.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float lat = side * (TrackSpline.HalfWidth + 4.9f);
                Vector3 pos = track.PointAtDistance(benchSpots[i], lat);
                if (!IsClearOfTrack(track, pos, 3.2f)) continue;
                // Banco de frente para a pista: grupo +X = direita da
                // pista, entao o encosto fica no lado de fora.
                var bench = TrackGroup(track, root, "Banco", benchSpots[i], lat);
                if (side < 0f)
                    bench.rotation = Quaternion.LookRotation(
                        track.TangentAtDistance(benchSpots[i]), Vector3.up)
                        * Quaternion.Euler(0f, 180f, 0f);
                var seat = Visuals.RoundedBox("AssentoBanco", bench,
                    Vector3.up * 0.62f, new Vector3(0.95f, 0.18f, 3.2f), WoodLight);
                seat.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.WoodMat(WoodLight, 2f);
                parts.Add(seat);
                var back = Visuals.RoundedBox("EncostoBanco", bench,
                    new Vector3(0.48f, 1.18f, 0f),
                    new Vector3(0.16f, 0.85f, 3.2f), WoodLight);
                back.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.WoodMat(WoodLight, 2f);
                parts.Add(back);
                for (int e = -1; e <= 1; e += 2)
                    parts.Add(Visuals.Box("PeBanco", bench,
                        new Vector3(0f, 0.28f, e * 1.35f),
                        new Vector3(0.80f, 0.56f, 0.16f), Wood));
                // Floreira chanfrada ao lado do banco, com moita e flores
                var planter = Visuals.RoundedBox("FloreiraBanco", bench,
                    new Vector3(0f, 0.42f, 2.6f),
                    new Vector3(1.15f, 0.84f, 1.5f), Terracotta);
                parts.Add(planter);
                // Verde e flores em 2 tons so: cada cor a mais vira um
                // grupo a mais na fusao, e banco nao precisa de arco-iris
                Color g = CanopyGreens[1];
                var mound = Visuals.Sphere("MoitaFloreira", bench,
                    new Vector3(0f, 1.02f, 2.6f),
                    new Vector3(1.05f, 0.62f, 1.35f), g);
                mound.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(g);
                parts.Add(mound);
                for (int f = 0; f < 3; f++)
                    parts.Add(Visuals.Sphere("FlorFloreira", bench,
                        new Vector3((f - 1) * 0.34f, 1.32f, 2.6f + (f % 2) * 0.4f - 0.2f),
                        Vector3.one * 0.34f,
                        FlowerColors[(i + f) % 2]));
            }
            Visuals.CombineStatic(root, "BancosFloreiras", parts, true, true);
        }

        /// <summary>
        /// Cercas de fazendinha (postes chanfrados + duas traves) em
        /// trechos escolhidos, alternando com as cercas vivas: o quintal
        /// ganha limite desenhado sem virar muro. Poste que cairia sobre
        /// outra curva e pulado, e a trave so liga postes vizinhos.
        /// </summary>
        static void BuildRanchFences(TrackSpline track, Transform root)
        {
            var parts = new List<GameObject>();
            var runs = new[]
            {
                new Vector3(78f, 138f, TrackSpline.HalfWidth + 5.2f),
                new Vector3(302f, 362f, -(TrackSpline.HalfWidth + 5.2f)),
                new Vector3(548f, 608f, TrackSpline.HalfWidth + 5.2f),
            };
            foreach (var run in runs)
            {
                Vector3 prevPost = Vector3.zero;
                bool hasPrev = false;
                for (float d = run.x; d <= run.y; d += 6f)
                {
                    Vector3 pos = track.PointAtDistance(d, run.z);
                    if (!IsClearOfTrack(track, pos, 3.4f))
                    {
                        hasPrev = false;
                        continue;
                    }
                    var post = Visuals.RoundedBox("PosteCerca", root,
                        pos + Vector3.up * 0.65f,
                        new Vector3(0.30f, 1.3f, 0.30f), Wood);
                    post.transform.rotation = Quaternion.LookRotation(
                        track.TangentAtDistance(d), Vector3.up);
                    post.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.WoodMat(Wood);
                    parts.Add(post);
                    parts.Add(Visuals.Sphere("BolaPosteCerca", root,
                        pos + Vector3.up * 1.42f, Vector3.one * 0.34f, WoodLight));
                    if (hasPrev)
                        for (int rail = 0; rail < 2; rail++)
                        {
                            float y = rail == 0 ? 0.55f : 1.02f;
                            Vector3 a = prevPost + Vector3.up * y;
                            Vector3 b = pos + Vector3.up * y;
                            var railBox = Visuals.Box("TraveCercaFazenda", root,
                                (a + b) * 0.5f,
                                new Vector3(0.13f, 0.20f, Vector3.Distance(a, b)),
                                WoodLight);
                            railBox.transform.rotation =
                                Quaternion.LookRotation(b - a, Vector3.up);
                            parts.Add(railBox);
                        }
                    prevPost = pos;
                    hasPrev = true;
                }
            }
            Visuals.CombineStatic(root, "CercasFazenda", parts, true, true);
        }

        static void BuildLamps(TrackSpline track, Transform root)
        {
            // Lampadas de pracinha com globo aceso, alternando os lados
            var poleColor = new Color(0.16f, 0.38f, 0.36f);
            // Globo aceso de dia: 0.65 le como vidro quente, nao farol.
            // Material proprio com respiro lento, fora de fase com as
            // luzinhas do portal (cada sistema tem o seu ritmo).
            var glowColor = new Color(1f, 0.83f, 0.46f);
            var glow = Visuals.UniqueEmissive(glowColor, 0.65f);
            MaterialAnimator.RegisterEmissivePulse(glow, glowColor,
                0.65f, 0.09f, 1.1f, 2.6f);
            var lampPosts = new List<GameObject>();
            var lampArms = new List<GameObject>();
            var lampGlobes = new List<GameObject>();
            var lampCaps = new List<GameObject>();
            for (int i = 0; i < 8; i++)
            {
                float d = 42f + i * 84f;
                float side = i % 2 == 0 ? 1f : -1f;
                var lamp = TrackGroup(track, root, "Lampada", d,
                    side * (TrackSpline.HalfWidth + 3.4f));
                lampPosts.Add(Visuals.Cylinder("BaseLampada", lamp, Vector3.up * 0.30f,
                    new Vector3(0.72f, 0.30f, 0.72f), poleColor));
                lampPosts.Add(Visuals.Cylinder("PosteLampada", lamp, Vector3.up * 2.75f,
                    new Vector3(0.24f, 2.45f, 0.24f), poleColor));
                // Braco curvado para cima da pista (grupo +X = direita)
                lampArms.Add(Visuals.Box("BracoLampada", lamp,
                    new Vector3(-side * 0.95f, 5.05f, 0f),
                    new Vector3(2.0f, 0.16f, 0.16f), poleColor));
                var globe = Visuals.Sphere("GloboLampada", lamp,
                    new Vector3(-side * 1.85f, 4.78f, 0f),
                    Vector3.one * 0.72f, new Color(1f, 0.88f, 0.55f));
                globe.GetComponent<MeshRenderer>().sharedMaterial = glow;
                lampGlobes.Add(globe);
                lampCaps.Add(Visuals.Cone("ChapeuLampada", lamp,
                    new Vector3(-side * 1.85f, 5.32f, 0f), 0.62f, 0.55f, poleColor, 10));
                // Bandeirolinha de festa no poste, cor alternada:
                // a volta inteira parece dia de corrida no quintal
                var pennant = Visuals.Cone("BandeirolaLampada", lamp,
                    new Vector3(0f, 4.15f, 0.62f), 0.34f, 1.15f,
                    PartyColors[i % PartyColors.Length], 4);
                pennant.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                pennant.transform.localScale = new Vector3(0.22f, 1f, 1f);
                lampArms.Add(pennant);
            }
            Visuals.CombineStatic(root, "PostesLampadas", lampPosts, true, true);
            Visuals.CombineStatic(root, "BracosLampadas", lampArms, false, true);
            Visuals.CombineStatic(root, "GlobosLampadas", lampGlobes, false, false);
            Visuals.CombineStatic(root, "ChapeusLampadas", lampCaps, false, true);
        }

        static void BuildChevronSigns(TrackSpline track, Transform root)
        {
            // Placas de seta nas curvas mais fechadas, detectadas pela
            // mudanca de direcao da spline (fora da curva, antes dela)
            var candidates = new List<Vector2>(); // (distancia, graus com sinal)
            for (float d = 0f; d < track.Length; d += 5f)
            {
                Vector3 t0 = track.TangentAtDistance(d - 18f);
                Vector3 t1 = track.TangentAtDistance(d + 18f);
                float angle = Vector3.Angle(t0, t1);
                float sign = Vector3.Cross(t0, t1).y < 0f ? -1f : 1f;
                candidates.Add(new Vector2(d, angle * sign));
            }
            candidates.Sort((a, b) => Mathf.Abs(b.y).CompareTo(Mathf.Abs(a.y)));
            var placed = new List<float>();
            var signPosts = new List<GameObject>();
            var signBoards = new List<GameObject>();
            var signArrows = new List<GameObject>();
            foreach (var c in candidates)
            {
                if (placed.Count >= 6) break;
                if (Mathf.Abs(c.y) < 40f) break;
                bool tooClose = false;
                foreach (float p in placed)
                {
                    float gap = Mathf.Abs(Mathf.DeltaAngle(
                        c.x / track.Length * 360f, p / track.Length * 360f)) / 360f * track.Length;
                    if (gap < 60f) { tooClose = true; break; }
                }
                if (tooClose) continue;
                placed.Add(c.x);
                BuildChevronSign(track, root, c.x - 16f, c.y, signPosts, signBoards, signArrows);
            }
            Visuals.CombineStatic(root, "PostesPlacas", signPosts, true, true);
            Visuals.CombineStatic(root, "QuadrosPlacas", signBoards, true, true);
            Visuals.CombineStatic(root, "SetasPlacas", signArrows, false, true);
        }

        static void BuildChevronSign(TrackSpline track, Transform root, float d, float signedAngle,
            List<GameObject> posts, List<GameObject> boards, List<GameObject> arrows)
        {
            // signedAngle < 0 = curva para a esquerda (ver OutsideSide)
            float outside = signedAngle < 0f ? 1f : -1f;
            var sign = TrackGroup(track, root, "PlacaCurva", d,
                outside * (TrackSpline.HalfWidth + 3.1f));
            // Placa de frente para quem vem dirigindo
            sign.rotation = Quaternion.LookRotation(-track.TangentAtDistance(d), Vector3.up);
            var signPost = Visuals.Cylinder("PostePlaca", sign, Vector3.up * 0.95f,
                new Vector3(0.26f, 0.95f, 0.26f), Wood);
            signPost.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.WoodMat(Wood);
            posts.Add(signPost);
            boards.Add(Visuals.Box("QuadroPlaca", sign, new Vector3(0f, 2.25f, 0f),
                new Vector3(3.6f, 1.8f, 0.18f), new Color(0.99f, 0.96f, 0.90f)));
            boards.Add(Visuals.Box("MolduraPlaca", sign, new Vector3(0f, 3.22f, 0f),
                new Vector3(3.7f, 0.20f, 0.22f), CurbRed));
            // Setas duplas apontando para o lado da curva, do ponto de
            // vista do piloto (a placa esta virada para ele)
            float point = signedAngle < 0f ? 1f : -1f;
            for (int k = 0; k < 2; k++)
            {
                float cx = point * (-0.85f + k * 1.35f);
                for (int armSide = -1; armSide <= 1; armSide += 2)
                {
                    var arm = Visuals.Box("SetaPlaca", sign,
                        new Vector3(cx, 2.25f + armSide * 0.40f, 0.14f),
                        new Vector3(1.25f, 0.34f, 0.08f), CurbRed);
                    arm.transform.localRotation = Quaternion.Euler(0f, 0f, point * armSide * -42f);
                    arrows.Add(arm);
                }
            }
            // Refletorzinhos dourados nos cantos da placa
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                    arrows.Add(Visuals.Sphere("RefletorPlaca", sign,
                        new Vector3(cx * 1.62f, 2.25f + cy * 0.72f, 0.16f),
                        Vector3.one * 0.20f, Gold));
        }

        static void BuildHedges(TrackSpline track, Transform root)
        {
            // Cercas vivas redondinhas em trechos escolhidos: reta da
            // largada (miolo) e duas retas do fundo do quintal
            var hedges = new List<GameObject>();
            BuildHedgeRun(track, root, -48f, 34f, -(TrackSpline.HalfWidth + 4.6f), hedges);
            BuildHedgeRun(track, root, 238f, 282f, TrackSpline.HalfWidth + 4.4f, hedges);
            BuildHedgeRun(track, root, 498f, 542f, -(TrackSpline.HalfWidth + 4.4f), hedges);
            Visuals.CombineStatic(root, "CercasVivas", hedges, true, true);
        }

        static void BuildHedgeRun(TrackSpline track, Transform root, float from, float to, float lat,
            List<GameObject> hedges)
        {
            int index = 0;
            for (float d = from; d <= to; d += 5.6f, index++)
            {
                // Respiro na frente da arquibancada/podio da largada
                if (lat < 0f && d > -32f && d < 24f) continue;
                var hedge = TrackGroup(track, root, "CercaViva", d, lat);
                Color g = CanopyGreens[index % CanopyGreens.Length];
                // Variedade de poda: a cada quarta cerca, bloco quadrado
                // chanfrado em vez de capsula redonda (mesmo material,
                // mesmo grupo de fusao, silhueta nova de graca)
                GameObject hedgeBody;
                if (index % 4 == 2)
                    hedgeBody = Visuals.RoundedBox("CercaVivaQuadrada", hedge,
                        Vector3.up * 0.68f, new Vector3(1.45f, 1.36f, 5.1f), g);
                else
                    hedgeBody = Visuals.Capsule("CercaViva", hedge, Vector3.up * 0.68f,
                        new Vector3(1.25f, 2.7f, 1.25f), g, new Vector3(90f, 0f, 0f));
                hedgeBody.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(g);
                hedges.Add(hedgeBody);
                // Bolinha de topiaria a cada terceira cerca viva
                if (index % 3 == 1)
                {
                    var topiary = Visuals.Sphere("Topiaria", hedge,
                        Vector3.up * 1.85f, Vector3.one * 1.05f, g);
                    topiary.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(g);
                    hedges.Add(topiary);
                }
            }
        }

        static void BuildFlowerBeds(TrackSpline track, Transform root)
        {
            // Canteiros caprichados perto da pista: terra fofa + flores
            var flowerColors = FlowerColors;
            float[] spots = { -56f, 30f, 64f, 152f, 208f, 288f, 362f, 456f, 522f, 592f };
            var rng = new System.Random(1234);
            var bedSoil = new List<GameObject>();
            var bedFlowers = new List<GameObject>();
            for (int i = 0; i < spots.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var bed = TrackGroup(track, root, "Canteiro", spots[i],
                    side * (TrackSpline.HalfWidth + 3.8f));
                bedSoil.Add(Visuals.Sphere("TerraCanteiro", bed, Vector3.up * 0.18f,
                    new Vector3(1.9f, 0.55f, 4.4f), new Color(0.45f, 0.32f, 0.20f)));
                // Montinho de folhas sob as flores + pedrinhas na borda
                var leafMound = Visuals.Sphere("FolhasCanteiro", bed, Vector3.up * 0.38f,
                    new Vector3(1.65f, 0.55f, 4.05f), CanopyGreens[i % CanopyGreens.Length]);
                leafMound.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(CanopyGreens[i % CanopyGreens.Length]);
                bedFlowers.Add(leafMound);
                for (int st = 0; st < 6; st++)
                    bedSoil.Add(Visuals.Sphere("PedrinhaCanteiro", bed,
                        new Vector3(st % 2 == 0 ? -1.02f : 1.02f, 0.16f,
                            -2.0f + (st / 2) * 2.0f),
                        new Vector3(0.42f, 0.30f, 0.42f), Stone));
                for (int f = 0; f < 5; f++)
                {
                    float z = -1.7f + f * 0.85f;
                    float x = (f % 2 == 0 ? -0.45f : 0.45f);
                    bedFlowers.Add(Visuals.Sphere("FlorCanteiro", bed,
                        new Vector3(x, 0.72f, z), new Vector3(0.46f, 0.36f, 0.46f),
                        flowerColors[rng.Next(flowerColors.Length)]));
                }
            }
            Visuals.CombineStatic(root, "TerraCanteiros", bedSoil, false, true);
            Visuals.CombineStatic(root, "FloresCanteiros", bedFlowers, false, true);
        }

        static void BuildHayBales(TrackSpline track, Transform root)
        {
            // Fardos de feno na saida das curvas fechadas, lado de fora
            float[] spots = { 158f, 198f, 326f, 452f, 492f, 606f };
            var straw = new Color(0.95f, 0.78f, 0.38f);
            var band = new Color(0.80f, 0.55f, 0.22f);
            var bales = new List<GameObject>();
            var straps = new List<GameObject>();
            foreach (float d in spots)
            {
                float side = OutsideSide(track, d);
                var bale = TrackGroup(track, root, "FardoFeno", d,
                    side * (TrackSpline.HalfWidth + 4.0f));
                bales.Add(Visuals.Cylinder("Fardo", bale, Vector3.up * 0.95f,
                    new Vector3(1.9f, 0.85f, 1.9f), straw, new Vector3(90f, 0f, 0f)));
                straps.Add(Visuals.Cylinder("CintaFardo", bale, Vector3.up * 0.95f,
                    new Vector3(1.98f, 0.16f, 1.98f), band, new Vector3(90f, 0f, 0f)));
                // Tampa enrolada do fardo virada para a pista
                straps.Add(Visuals.Cylinder("TampaFardo", bale,
                    new Vector3(0f, 0.95f, -0.88f),
                    new Vector3(1.55f, 0.10f, 1.55f),
                    new Color(0.98f, 0.85f, 0.48f), new Vector3(90f, 0f, 0f)));
            }
            Visuals.CombineStatic(root, "FardosFeno", bales, true, true);
            Visuals.CombineStatic(root, "CintasFeno", straps, false, true);
        }

        static void BuildPond(Transform root)
        {
            // Laguinho no miolo perto da reta da largada, com patinho,
            // vitorias-regias e juncos — quintal de verdade
            var pond = new GameObject("Laguinho");
            pond.transform.SetParent(root, false);
            pond.transform.position = new Vector3(12f, 0f, -76f);
            pond.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            var rim = Visuals.Cylinder("AreiaLago", pond.transform, Vector3.up * 0.07f,
                new Vector3(25f, 0.07f, 17f), new Color(0.93f, 0.85f, 0.64f));
            rim.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Textured(
                new Color(0.93f, 0.85f, 0.64f), SpeckleTexture(31, 0.90f, 1.06f),
                0.10f, 8f, 8f, SpeckleNormal(31), 0.40f, 0.60f);
            Visuals.NoShadow(rim);
            var water = Visuals.Cylinder("AguaLago", pond.transform, Vector3.up * 0.14f,
                new Vector3(22f, 0.08f, 14.5f), new Color(0.22f, 0.60f, 0.92f));
            var waterMat = new Material(Visuals.StdShader);
            // Azul um tiquinho mais fundo que o ceu: a agua le como
            // agua (e o patinho amarelo pula dela), nao como ceu caido
            waterMat.color = new Color(0.22f, 0.60f, 0.92f);
            waterMat.mainTexture = SpeckleTexture(41, 0.88f, 1.45f);
            waterMat.mainTextureScale = new Vector2(6f, 6f);
            waterMat.SetFloat("_Glossiness", 0.92f);
            waterMat.SetFloat("_Metallic", 0.05f);
            // Ondulacao em normal map (rola noutra direcao no
            // MaterialAnimator) + rugosidade variada: a faisca do sol
            // quebra em cintilacao em vez de espelho chapado.
            Visuals.ApplySurfaceMaps(waterMat,
                Visuals.NoiseNormalTexture("AguaNormal", 256, 41, 6, 4, 10f),
                0.65f, 0.05f, 0.92f, 0.25f, "AguaLago");
            waterMat.SetTextureScale("_BumpMap", new Vector2(6f, 6f));
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            Visuals.NoShadow(water);
            // Agua viva: o grao rola devagar na diagonal e o gloss
            // respira, entao o sol faisca andando pela superficie.
            // Um material animado, zero renderer novo.
            // Gloss do animador e multiplicador do mapa (base 1.0)
            MaterialAnimator.RegisterWater(waterMat,
                new Vector2(0.011f, 0.007f), 1.0f, 0.06f, 0.9f);
            var shine = Visuals.Cylinder("BrilhoLago", pond.transform,
                new Vector3(-2.5f, 0.20f, 1.5f),
                new Vector3(13f, 0.04f, 8f), new Color(0.55f, 0.85f, 0.98f));
            shine.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.55f, 0.85f, 0.98f));
            Visuals.NoShadow(shine, true);
            var animator = shine.AddComponent<DioramaAnimator>();
            animator.PulseAmount = 0.035f;
            animator.BobSpeed = 0.7f;
            // Vitorias-regias com florzinha
            var pads = new[]
            {
                new Vector3(5.5f, 0.24f, -3f), new Vector3(-6f, 0.24f, -2f),
                new Vector3(2f, 0.24f, 4.2f), new Vector3(-3.5f, 0.24f, 3f),
            };
            var padList = new List<GameObject>();
            foreach (var padPos in pads)
                padList.Add(Visuals.Cylinder("VitoriaRegia", pond.transform, padPos,
                    new Vector3(1.7f, 0.05f, 1.7f), new Color(0.25f, 0.68f, 0.35f)));
            var lotus = Visuals.Sphere("FlorLago", pond.transform,
                new Vector3(5.5f, 0.48f, -3f), new Vector3(0.5f, 0.42f, 0.5f),
                new Color(0.98f, 0.62f, 0.80f));
            padList.Add(lotus);
            Visuals.CombineStatic(root, "VitoriasRegias", padList, false, true);
            // Patinho de borracha morando no lago
            var duck = new GameObject("Patinho");
            duck.transform.SetParent(pond.transform, false);
            duck.transform.localPosition = new Vector3(3.2f, 0.30f, 0.8f);
            duck.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            var duckAnimator = duck.AddComponent<DioramaAnimator>();
            duckAnimator.BobAmplitude = 0.07f;
            duckAnimator.BobSpeed = 1.6f;
            var duckYellow = new Color(0.99f, 0.85f, 0.25f);
            var duckParts = new List<GameObject>();
            duckParts.Add(Visuals.Sphere("CorpoPato", duck.transform, Vector3.zero,
                new Vector3(0.95f, 0.75f, 1.25f), duckYellow));
            duckParts.Add(Visuals.Sphere("CabecaPato", duck.transform, new Vector3(0f, 0.62f, 0.45f),
                Vector3.one * 0.62f, duckYellow));
            var beak = Visuals.Cone("BicoPato", duck.transform, new Vector3(0f, 0.55f, 0.92f),
                0.20f, 0.45f, new Color(0.98f, 0.55f, 0.16f), 8);
            beak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            duckParts.Add(beak);
            for (int sd = -1; sd <= 1; sd += 2)
                duckParts.Add(Visuals.Sphere("OlhoPato", duck.transform,
                    new Vector3(sd * 0.24f, 0.74f, 0.72f), Vector3.one * 0.11f,
                    new Color(0.12f, 0.12f, 0.16f)));
            // Rabinho empinado de pato de borracha
            var duckTail = Visuals.Cone("RaboPato", duck.transform,
                new Vector3(0f, 0.38f, -0.62f), 0.26f, 0.55f, duckYellow, 8);
            duckTail.transform.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            duckParts.Add(duckTail);
            Visuals.CombineStatic(duck.transform, "Patinho", duckParts, true, true);
            // Patinho filhote seguindo a mae, balancando fora de fase
            var duckling = new GameObject("PatinhoFilhote");
            duckling.transform.SetParent(pond.transform, false);
            duckling.transform.localPosition = new Vector3(1.55f, 0.26f, -0.55f);
            duckling.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            var ducklingAnimator = duckling.AddComponent<DioramaAnimator>();
            ducklingAnimator.BobAmplitude = 0.06f;
            ducklingAnimator.BobSpeed = 2.1f;
            var ducklingParts = new List<GameObject>();
            ducklingParts.Add(Visuals.Sphere("CorpoFilhote", duckling.transform, Vector3.zero,
                new Vector3(0.55f, 0.45f, 0.72f), duckYellow));
            ducklingParts.Add(Visuals.Sphere("CabecaFilhote", duckling.transform, new Vector3(0f, 0.38f, 0.28f),
                Vector3.one * 0.38f, duckYellow));
            var ducklingBeak = Visuals.Cone("BicoFilhote", duckling.transform, new Vector3(0f, 0.34f, 0.56f),
                0.12f, 0.28f, new Color(0.98f, 0.55f, 0.16f), 8);
            ducklingBeak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ducklingParts.Add(ducklingBeak);
            Visuals.CombineStatic(duckling.transform, "PatinhoFilhote",
                ducklingParts, true, true);
            // Trapichezinho de madeira na margem sul, para pescar de mentira
            var dockParts = new List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                var plank = Visuals.Box("TabuaTrapiche", pond.transform,
                    new Vector3(-5.5f, 0.42f, 6.6f - i * 1.15f),
                    new Vector3(2.6f, 0.16f, 1.0f), WoodLight);
                plank.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.WoodMat(WoodLight);
                dockParts.Add(plank);
            }
            for (int s = -1; s <= 1; s += 2)
                dockParts.Add(Visuals.Cylinder("EstacaTrapiche", pond.transform,
                    new Vector3(-5.5f + s * 1.05f, 0.10f, 4.6f),
                    new Vector3(0.28f, 0.55f, 0.28f), Wood));
            // Varinha de pescar encostada + baldinho azul no trapiche
            var rod = Visuals.Cylinder("VarinhaPesca", pond.transform,
                new Vector3(-4.6f, 1.35f, 4.9f),
                new Vector3(0.07f, 1.9f, 0.07f), Wood);
            rod.transform.localRotation = Quaternion.Euler(38f, 0f, -18f);
            dockParts.Add(rod);
            var bucket = Visuals.Cylinder("BaldinhoLago", pond.transform,
                new Vector3(-6.5f, 0.72f, 6.4f),
                new Vector3(0.62f, 0.34f, 0.62f), new Color(0.20f, 0.55f, 0.95f));
            bucket.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.20f, 0.55f, 0.95f));
            dockParts.Add(bucket);
            Visuals.CombineStatic(root, "TrapicheLago", dockParts, true, true);
            // Juncos e taboas (cabecinha marrom) na margem
            var reeds = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f;
                Vector3 reedPos = new Vector3(
                    Mathf.Cos(a) * 11.6f, 0.85f, Mathf.Sin(a) * 7.6f);
                reeds.Add(Visuals.Cone("Junco", pond.transform, reedPos,
                    0.22f, 1.9f, new Color(0.30f, 0.70f, 0.34f), 6));
                if (i % 2 == 0)
                    reeds.Add(Visuals.Capsule("Taboa", pond.transform,
                        reedPos + new Vector3(0.35f, 0.75f, 0.2f),
                        new Vector3(0.30f, 0.55f, 0.30f),
                        new Color(0.45f, 0.28f, 0.16f)));
            }
            Visuals.CombineStatic(root, "JuncosLago", reeds, false, true);
            // Sapinho sentado numa vitoria-regia, olhando a corrida
            var frogParts = new List<GameObject>();
            var frogGreen = new Color(0.35f, 0.78f, 0.32f);
            frogParts.Add(Visuals.Sphere("CorpoSapo", pond.transform,
                new Vector3(2f, 0.52f, 4.2f), new Vector3(0.72f, 0.55f, 0.72f),
                frogGreen));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                frogParts.Add(Visuals.Sphere("OlhoSapo", pond.transform,
                    new Vector3(2f + sd * 0.20f, 0.86f, 4.48f),
                    Vector3.one * 0.22f, frogGreen));
                frogParts.Add(Visuals.Sphere("PupilaSapo", pond.transform,
                    new Vector3(2f + sd * 0.20f, 0.90f, 4.60f),
                    Vector3.one * 0.11f, new Color(0.12f, 0.12f, 0.16f)));
            }
            frogParts.Add(Visuals.Sphere("BarrigaSapo", pond.transform,
                new Vector3(2f, 0.44f, 4.52f), new Vector3(0.48f, 0.42f, 0.30f),
                new Color(0.92f, 0.97f, 0.78f)));
            Visuals.CombineStatic(root, "SapinhoLago", frogParts, false, true);
            // Reflexo falso: silhuetas escuras das arvores na agua e
            // filetes de brilho do sol, bem maquete pintada
            var reflectionMat = Visuals.Transparent(new Color(0.10f, 0.38f, 0.30f, 0.20f));
            var reflections = new[]
            {
                new Vector3(-7f, 0.22f, -4.2f), new Vector3(6.5f, 0.22f, 3.8f),
                new Vector3(0.5f, 0.22f, -5.2f),
            };
            var reflectionList = new List<GameObject>();
            foreach (var reflPos in reflections)
            {
                var refl = Visuals.Sphere("ReflexoLago", pond.transform, reflPos,
                    new Vector3(5.2f, 0.10f, 2.4f), Color.black);
                refl.GetComponent<MeshRenderer>().sharedMaterial = reflectionMat;
                reflectionList.Add(refl);
            }
            Visuals.CombineStatic(root, "ReflexosLago", reflectionList, false, false);
            var glintMat = Visuals.Transparent(new Color(1f, 0.97f, 0.85f, 0.38f));
            var glintList = new List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                var glint = Visuals.Sphere("BrilhoSolLago", pond.transform,
                    new Vector3(-4.5f + i * 3.4f, 0.23f, 1.8f - i * 1.5f),
                    new Vector3(2.6f, 0.08f, 0.55f), Color.white);
                glint.GetComponent<MeshRenderer>().sharedMaterial = glintMat;
                glintList.Add(glint);
            }
            Visuals.CombineStatic(root, "BrilhosLago", glintList, false, false);
            // Ondinha ao redor do patinho, pulsando devagar
            var ripple = Visuals.Cylinder("OndinhaPato", pond.transform,
                new Vector3(3.2f, 0.21f, 0.8f),
                new Vector3(2.5f, 0.03f, 2.5f), Color.white);
            ripple.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(0.95f, 0.99f, 1f, 0.20f));
            Visuals.NoShadow(ripple, true);
            var rippleAnimator = ripple.AddComponent<DioramaAnimator>();
            rippleAnimator.PulseAmount = 0.16f;
            rippleAnimator.BobSpeed = 1.5f;
            // Pedrinhas da margem (fundidas) + libelula pairando
            var rockColor = Rock;
            var pondRocks = new List<GameObject>();
            pondRocks.Add(Visuals.Sphere("PedraLago", pond.transform, new Vector3(-11f, 0.35f, 4.5f),
                new Vector3(2.2f, 1.1f, 1.7f), rockColor));
            pondRocks.Add(Visuals.Sphere("PedraLago", pond.transform, new Vector3(10.5f, 0.28f, -4.8f),
                new Vector3(1.7f, 0.9f, 1.4f), rockColor));
            Visuals.CombineStatic(root, "PedrasLago", pondRocks, true, true);
            var dragonfly = new GameObject("Libelula");
            dragonfly.transform.SetParent(pond.transform, false);
            dragonfly.transform.localPosition = new Vector3(-2f, 1.9f, -1f);
            dragonfly.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            var dragonAnimator = dragonfly.AddComponent<DioramaAnimator>();
            dragonAnimator.BobAmplitude = 0.22f;
            dragonAnimator.BobSpeed = 2.6f;
            var dragonParts = new List<GameObject>();
            dragonParts.Add(Visuals.Capsule("CorpoLibelula", dragonfly.transform,
                Vector3.zero, new Vector3(0.16f, 0.55f, 0.16f),
                new Color(0.25f, 0.65f, 0.85f), new Vector3(90f, 0f, 0f)));
            var wingMat = Visuals.Transparent(new Color(0.85f, 0.95f, 1f, 0.45f));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var wing = Visuals.Sphere("AsaLibelula", dragonfly.transform,
                    new Vector3(sd * 0.55f, 0.10f, 0.05f),
                    new Vector3(1.05f, 0.06f, 0.34f), Color.white);
                wing.GetComponent<MeshRenderer>().sharedMaterial = wingMat;
                dragonParts.Add(wing);
            }
            // Corpo + asas fundidos no pivo que paira (3 renderers viram 2)
            Visuals.CombineStatic(dragonfly.transform, "Libelula",
                dragonParts, false, false);
        }

        static void BuildWindmill(Transform root)
        {
            // Moinho de brinquedo no miolo: marco visivel de quase toda a
            // volta, com pas girando devagar (so visual)
            var mill = new GameObject("Moinho");
            mill.transform.SetParent(root, false);
            mill.transform.position = new Vector3(-26f, 0f, -36f);
            Color cream = Cream;
            var millParts = new List<GameObject>();
            var tower = Visuals.Cylinder("TorreMoinho", mill.transform, Vector3.up * 5.2f,
                new Vector3(6.4f, 5.2f, 6.4f), cream);
            tower.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StuccoMat(cream, 6f);
            millParts.Add(tower);
            // Base de pedra e faixa vermelha: a torre assenta no quintal
            var millBase = Visuals.Cylinder("BaseMoinho", mill.transform, Vector3.up * 0.45f,
                new Vector3(7.1f, 0.45f, 7.1f), Stone);
            millBase.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StoneMat(Stone, 6f);
            millParts.Add(millBase);
            millParts.Add(Visuals.Cylinder("FaixaMoinho", mill.transform, Vector3.up * 2.2f,
                new Vector3(6.7f, 0.45f, 6.7f), CurbRed));
            var roof = Visuals.Cone("TelhadoMoinho", mill.transform, Vector3.up * 12.1f,
                4.6f, 3.6f, RoofRed, 12);
            roof.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.RoofMat(RoofRed);
            millParts.Add(roof);
            // Bolinha dourada no topo, irma das do portal de largada
            millParts.Add(Visuals.WithMaterial(Visuals.Sphere("TopoMoinho",
                mill.transform, Vector3.up * 14.15f, Vector3.one * 0.70f, Gold),
                Visuals.Glossy(Gold)));
            var millDoor = Visuals.Box("PortaMoinho", mill.transform, new Vector3(0f, 1.7f, -3.25f),
                new Vector3(1.7f, 3.4f, 0.25f), Wood);
            millDoor.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.WoodMat(Wood);
            millParts.Add(millDoor);
            millParts.Add(Visuals.Sphere("MacanetaMoinho", mill.transform,
                new Vector3(0.55f, 1.7f, -3.45f), Vector3.one * 0.26f, Gold));
            // Lanterninha ao lado da porta, brilho gentil de dia
            var lantern = Visuals.Sphere("LanternaMoinho", mill.transform,
                new Vector3(1.45f, 3.1f, -3.35f), Vector3.one * 0.42f,
                new Color(1f, 0.85f, 0.5f));
            lantern.GetComponent<MeshRenderer>().sharedMaterial =
                WindowGlowMat();
            millParts.Add(lantern);
            var window = Visuals.Box("JanelaMoinho", mill.transform, new Vector3(0f, 7.6f, -3.22f),
                new Vector3(1.3f, 1.3f, 0.18f), new Color(1f, 0.85f, 0.5f));
            window.GetComponent<MeshRenderer>().sharedMaterial =
                WindowGlowMat();
            millParts.Add(window);
            // Floreirinha sob a janela
            millParts.Add(Visuals.Box("FloreiraMoinho", mill.transform,
                new Vector3(0f, 6.72f, -3.35f), new Vector3(1.7f, 0.4f, 0.55f), Wood));
            millParts.Add(Visuals.Sphere("FlorMoinho", mill.transform,
                new Vector3(-0.45f, 7.05f, -3.4f), Vector3.one * 0.42f,
                new Color(0.98f, 0.45f, 0.60f)));
            millParts.Add(Visuals.Sphere("FlorMoinho", mill.transform,
                new Vector3(0.45f, 7.05f, -3.4f), Vector3.one * 0.42f,
                new Color(0.99f, 0.85f, 0.30f)));
            // Saquinhos de farinha esperando na porta
            millParts.Add(Visuals.Sphere("SacoFarinha", mill.transform,
                new Vector3(-2.1f, 0.55f, -3.3f), new Vector3(1.1f, 1.1f, 0.95f),
                new Color(0.96f, 0.90f, 0.78f)));
            millParts.Add(Visuals.Sphere("SacoFarinha", mill.transform,
                new Vector3(-3.0f, 0.45f, -2.9f), new Vector3(0.9f, 0.9f, 0.8f),
                new Color(0.93f, 0.86f, 0.72f)));
            // Pas viradas para a reta da largada (sul, -Z)
            var blades = new GameObject("PasMoinho");
            blades.transform.SetParent(mill.transform, false);
            blades.transform.localPosition = new Vector3(0f, 10.4f, -3.9f);
            blades.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var animator = blades.AddComponent<DioramaAnimator>();
            animator.SpinAxis = Vector3.forward;
            animator.SpinSpeed = 14f;
            var hub = Visuals.Sphere("MioloMoinho", blades.transform, Vector3.zero,
                Vector3.one * 0.95f, Gold);
            hub.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Glossy(Gold);
            var bladeBoxes = new List<GameObject> { hub };
            for (int i = 0; i < 4; i++)
            {
                var bladePivot = new GameObject("PaMoinho");
                bladePivot.transform.SetParent(blades.transform, false);
                bladePivot.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                bladeBoxes.Add(Visuals.Box("Pa", bladePivot.transform, new Vector3(0f, 3.1f, 0f),
                    new Vector3(1.15f, 5.4f, 0.14f), cream));
                bladeBoxes.Add(Visuals.Box("PontaPa", bladePivot.transform, new Vector3(0f, 5.55f, 0f),
                    new Vector3(1.3f, 0.75f, 0.16f), CurbRed));
                // Ripinhas da pa: trelica de moinho de brinquedo
                for (int rung = 0; rung < 3; rung++)
                    bladeBoxes.Add(Visuals.Box("RipaPa", bladePivot.transform,
                        new Vector3(0f, 1.7f + rung * 1.55f, -0.12f),
                        new Vector3(1.30f, 0.22f, 0.10f), WoodLight));
            }
            // Pas fundidas no pivo que gira: 8 caixas viram 2 malhas
            Visuals.CombineStatic(blades.transform, "PasMoinho", bladeBoxes, true, true);
            // Anel de tulipas e caminho de pedras na base: o moinho ganha
            // quintal proprio, nao so uma torre plantada na grama
            var tulipColors = new[]
            {
                PartyColors[0], PartyColors[1], PartyColors[4],
                new Color(0.98f, 0.97f, 0.95f),
            };
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.2f;
                millParts.Add(Visuals.Cone("TulipaMoinho", mill.transform,
                    new Vector3(Mathf.Cos(a) * 4.6f, 0.55f, Mathf.Sin(a) * 4.6f),
                    0.34f, 1.1f, tulipColors[i % tulipColors.Length], 8));
            }
            for (int i = 0; i < 3; i++)
                millParts.Add(Visuals.Cylinder("PedraMoinho", mill.transform,
                    new Vector3((i % 2 == 0 ? -0.45f : 0.45f), 0.10f, -4.6f - i * 1.7f),
                    new Vector3(1.6f, 0.10f, 1.3f), new Color(0.88f, 0.84f, 0.78f)));
            // Moinho inteiro (menos pas que giram) fundido por material
            Visuals.CombineStatic(root, "Moinho", millParts, true, true);
        }

        static void BuildDecor(TrackSpline track, Transform root)
        {
            var rng = new System.Random(42);
            BuildTrees(track, root, rng);
            BuildBushesAndFlowers(track, root, rng);
            BuildHouses(root);
            BuildCones(track, root);
            BuildMountainsAndHills(root, rng);
            BuildTreeRing(root, rng);
            BuildClouds(root, rng);
        }

        static void BuildTrees(TrackSpline track, Transform root, System.Random rng)
        {
            // Arvores fofas: tronco curto e grosso, copa em cacho de esferas
            // em verdes em camadas; algumas floridas (rosa/amarela) e pinheiros
            // de cones empilhados para variar a silhueta do quintal.
            // Posicao sorteada com rejeicao: nada nasce em cima de outra curva,
            // do laguinho ou do moinho.
            int planted = 0;
            var trunks = new List<GameObject>();
            var pineCast = new List<GameObject>();
            var pineNoCast = new List<GameObject>();
            var canopyCast = new List<GameObject>();
            var canopyNoCast = new List<GameObject>();
            var fruitList = new List<GameObject>();
            for (int attempt = 0; attempt < 320 && planted < 70; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 6f + (float)rng.NextDouble() * 44f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 5.5f)) continue;
                planted++;
                float s = 0.85f + (float)rng.NextDouble() * 0.95f;
                var tree = new GameObject("Arvore");
                tree.transform.SetParent(root, false);
                tree.transform.position = p;
                tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                var trunk = Visuals.Cylinder("Tronco", tree.transform,
                    new Vector3(0f, 1.35f * s, 0f),
                    new Vector3(0.62f * s, 1.35f * s, 0.62f * s), Trunk);
                trunk.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.WoodMat(Trunk);
                trunks.Add(trunk);

                double roll = rng.NextDouble();
                if (roll < 0.20f)
                {
                    // Pinheiro de maquete: tres cones verdes empilhados
                    var pineGreens = new[]
                    {
                        new Color(0.14f, 0.48f, 0.28f), new Color(0.18f, 0.56f, 0.30f),
                        new Color(0.24f, 0.64f, 0.32f),
                    };
                    for (int k = 0; k < 3; k++)
                    {
                        var pine = Visuals.Cone("CopaPinheiro", tree.transform,
                            new Vector3(0f, (3.1f + k * 1.55f) * s, 0f),
                            (2.35f - k * 0.55f) * s, 2.6f * s, pineGreens[k], 10);
                        if (k == 0) pineCast.Add(pine); else pineNoCast.Add(pine);
                    }
                    continue;
                }

                // Especies novas com as mesmas listas/materiais das
                // copas redondas: silhueta nova, zero renderer novo.
                if (roll < 0.30f)
                {
                    // Choupo alto e estreito: tres bolas empilhadas
                    for (int k = 0; k < 3; k++)
                    {
                        Color g = CanopyGreens[(planted + k) % CanopyGreens.Length];
                        var poplar = Visuals.Sphere("CopaChoupo", tree.transform,
                            new Vector3(0f, (4.0f + k * 1.9f) * s, 0f),
                            new Vector3(2.0f - k * 0.35f, 3.1f, 2.0f - k * 0.35f) * s, g);
                        poplar.GetComponent<MeshRenderer>().sharedMaterial =
                            Visuals.CanopyMat(g);
                        if (k == 0) canopyCast.Add(poplar);
                        else canopyNoCast.Add(poplar);
                    }
                    continue;
                }
                if (roll < 0.37f)
                {
                    // Guarda-sol de quintal: disco largo e achatado com
                    // bolinha no topo, sombra de piquenique desenhada
                    Color g = CanopyGreens[planted % CanopyGreens.Length];
                    var umbrella = Visuals.Sphere("CopaGuardaSol", tree.transform,
                        new Vector3(0f, 5.1f * s, 0f),
                        new Vector3(5.6f, 1.5f, 5.6f) * s, g);
                    umbrella.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(g);
                    canopyCast.Add(umbrella);
                    Color gTop = CanopyGreens[(planted + 1) % CanopyGreens.Length];
                    var umbrellaTop = Visuals.Sphere("CopaGuardaSolTopo", tree.transform,
                        new Vector3(0.4f, 5.9f, 0.2f) * s,
                        new Vector3(2.6f, 1.3f, 2.6f) * s, gTop);
                    umbrellaTop.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(gTop);
                    canopyNoCast.Add(umbrellaTop);
                    continue;
                }

                Color[] palette;
                if (roll < 0.47f)
                    palette = new[] { new Color(0.98f, 0.62f, 0.78f), new Color(0.99f, 0.74f, 0.86f), new Color(0.95f, 0.50f, 0.70f) };
                else if (roll < 0.53f)
                    palette = new[] { new Color(0.98f, 0.80f, 0.30f), new Color(0.99f, 0.88f, 0.45f), new Color(0.95f, 0.68f, 0.22f) };
                else
                    palette = CanopyGreens;

                // Cachos: esfera grande no topo deslocada (brilho) + tres ao redor.
                // Copa com textura de folhinhas: o cacho le como
                // folhagem de brinquedo, nao bola de plastico lisa.
                Color topColor = palette[rng.Next(palette.Length)];
                var topCanopy = Visuals.Sphere("Copa", tree.transform, new Vector3(0.45f, 4.55f, 0.3f) * s,
                    new Vector3(3.5f, 3.25f, 3.5f) * s, topColor);
                topCanopy.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(topColor);
                canopyCast.Add(topCanopy);
                for (int k = 0; k < 3; k++)
                {
                    float a = k / 3f * Mathf.PI * 2f + (float)rng.NextDouble();
                    var offset = new Vector3(Mathf.Cos(a) * 1.35f, 3.35f, Mathf.Sin(a) * 1.35f) * s;
                    Color sideColor = palette[rng.Next(palette.Length)];
                    var sideCanopy = Visuals.Sphere("CopaLado", tree.transform, offset,
                        new Vector3(2.5f, 2.3f, 2.5f) * s, sideColor);
                    sideCanopy.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(sideColor);
                    if (k == 0) canopyCast.Add(sideCanopy); else canopyNoCast.Add(sideCanopy);
                }
                // Algumas arvores verdes sao frutiferas do quintal:
                // frutinhas vermelhas/laranja penduradas na copa
                if (palette == CanopyGreens && rng.NextDouble() < 0.30)
                {
                    Color fruit = rng.NextDouble() < 0.5
                        ? new Color(0.92f, 0.28f, 0.24f)
                        : new Color(0.98f, 0.58f, 0.18f);
                    for (int f = 0; f < 6; f++)
                    {
                        float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                        float fy = 3.6f + (float)rng.NextDouble() * 1.7f;
                        fruitList.Add(Visuals.Sphere("Frutinha", tree.transform,
                            new Vector3(Mathf.Cos(a) * 1.68f, fy, Mathf.Sin(a) * 1.68f) * s,
                            Vector3.one * 0.34f * s, fruit));
                    }
                }
            }
            // Floresta inteira fundida por material: ~5 renderizadores
            // por arvore viram um punhado no total, sombra incluida
            Visuals.CombineStatic(root, "Troncos", trunks, false, true);
            Visuals.CombineStatic(root, "CopasPinheiros", pineCast, true, true);
            Visuals.CombineStatic(root, "CopasPinheirosTopo", pineNoCast, false, true);
            Visuals.CombineStatic(root, "CopasArvores", canopyCast, true, true);
            Visuals.CombineStatic(root, "CopasArvoresLado", canopyNoCast, false, true);
            Visuals.CombineStatic(root, "Frutinhas", fruitList, false, true);
        }

        static void BuildBushesAndFlowers(TrackSpline track, Transform root, System.Random rng)
        {
            // Arbustos redondinhos perto da pista (com rejeicao de posicao
            // para nao nascerem no asfalto de outra curva)
            int bushes = 0;
            var bushBodies = new List<GameObject>();
            var bushTops = new List<GameObject>();
            for (int attempt = 0; attempt < 300 && bushes < 68; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 3.2f + (float)rng.NextDouble() * 16f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.6f)) continue;
                bushes++;
                float s = 0.7f + (float)rng.NextDouble() * 0.9f;
                Color g = CanopyGreens[rng.Next(CanopyGreens.Length)];
                var bushBody = Visuals.Sphere("Arbusto", root, p + Vector3.up * 0.55f * s,
                    new Vector3(1.7f, 1.25f, 1.7f) * s, g);
                bushBody.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(g);
                bushBodies.Add(bushBody);
                Color gTop = CanopyGreens[rng.Next(CanopyGreens.Length)];
                var bushTop = Visuals.Sphere("ArbustoTopo", root, p + new Vector3(0.45f, 1.05f, 0.2f) * s,
                    new Vector3(1.15f, 0.9f, 1.15f) * s, gTop);
                bushTop.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(gTop);
                bushTops.Add(bushTop);
            }
            Visuals.CombineStatic(root, "Arbustos", bushBodies, true, true);
            Visuals.CombineStatic(root, "ArbustosTopo", bushTops, false, true);

            // Florzinhas coloridas e tufos de grama espalhados, concentrados
            // perto da pista onde a camera enxerga; sem sombra projetada
            var flowerColors = FlowerColors;
            int flowers = 0;
            var flowerList = new List<GameObject>();
            for (int attempt = 0; attempt < 340 && flowers < 95; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.6f + (float)rng.NextDouble() * 15f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.2f)) continue;
                flowers++;
                // Cabinho verde: a flor nasce da grama, nao flutua
                flowerList.Add(Visuals.Cylinder("CabinhoFlor", root,
                    p + Vector3.up * 0.18f, new Vector3(0.09f, 0.18f, 0.09f),
                    new Color(0.24f, 0.58f, 0.26f)));
                flowerList.Add(Visuals.Sphere("Flor", root, p + Vector3.up * 0.42f,
                    new Vector3(0.52f, 0.40f, 0.52f), flowerColors[rng.Next(flowerColors.Length)]));
            }
            Visuals.CombineStatic(root, "Flores", flowerList, false, true);
            int tufts = 0;
            var tuftList = new List<GameObject>();
            for (int attempt = 0; attempt < 280 && tufts < 72; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.4f + (float)rng.NextDouble() * 18f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.0f)) continue;
                tufts++;
                float s = 0.7f + (float)rng.NextDouble() * 0.8f;
                tuftList.Add(Visuals.Cone("Tufo", root, p + Vector3.up * 0.35f * s,
                    0.42f * s, 0.75f * s, CanopyGreens[rng.Next(CanopyGreens.Length)], 6));
            }
            Visuals.CombineStatic(root, "Tufos", tuftList, false, true);
            // Pedrinhas espalhadas pelo quintal
            var rockColor = Rock;
            int rocks = 0;
            var rockList = new List<GameObject>();
            for (int attempt = 0; attempt < 120 && rocks < 14; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 3.4f + (float)rng.NextDouble() * 20f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.8f)) continue;
                rocks++;
                float s = 0.6f + (float)rng.NextDouble() * 0.9f;
                rockList.Add(Visuals.Sphere("Pedra", root, p + Vector3.up * 0.30f * s,
                    new Vector3(1.5f, 0.85f, 1.2f) * s, rockColor));
            }
            Visuals.CombineStatic(root, "Pedras", rockList, true, true);
        }

        static void BuildHouses(Transform root)
        {
            // Casa da familia no miolo (detalhe completo + quintal com
            // historia) + casinhas pastel de vila de diorama (versao leve:
            // de longe, o que le e telhado colorido e janela acesa)
            // Telhados pastel um tom mais macios que o pass2: azul e
            // roxo saturados demais brigavam com o ceu; agora sao
            // cores de vila de brinquedo sob o mesmo sol dourado.
            _houseCorners = new List<GameObject>();
            _houseTrim = new List<GameObject>();
            _houseCross = new List<GameObject>();
            _houseStones = new List<GameObject>();
            _housePicketTips = new List<GameObject>();
            _houseWinFlowers = new List<GameObject>();
            _houseParts = new List<GameObject>();
            _houseSmoke = new List<GameObject>();
            BuildHouse(root, new Vector3(-6f, 0f, -6f), 18f, 1.0f,
                new Color(0.99f, 0.93f, 0.80f), RoofRed, true);
            BuildHouse(root, new Vector3(34f, 0f, 26f), -32f, 0.72f,
                new Color(0.98f, 0.88f, 0.86f), new Color(0.38f, 0.64f, 0.90f), false);
            BuildHouse(root, new Vector3(-40f, 0f, 34f), 55f, 0.66f,
                new Color(0.90f, 0.96f, 0.88f), new Color(0.38f, 0.70f, 0.48f), false);
            BuildHouse(root, new Vector3(18f, 0f, -52f), 140f, 0.78f,
                new Color(0.96f, 0.90f, 0.98f), new Color(0.66f, 0.50f, 0.88f), false);
            BuildHouse(root, new Vector3(-58f, 0f, -38f), 95f, 0.6f,
                new Color(0.99f, 0.95f, 0.84f), new Color(0.95f, 0.60f, 0.28f), false);
            // Fusao global das casinhas: antes cada casa fundia as suas
            // pecas sozinha (~14 renderizadores por casa); juntando as
            // cinco, material igual vira malha unica (cantos, acabamento,
            // vidro, pedras...) e o total cai pela metade. A matriz de
            // cada peca (posicao/rotacao/escala da casa) e assada na
            // fusao, entao nada muda de lugar.
            Visuals.CombineStatic(root, "CantosCasas", _houseCorners, true, true);
            Visuals.CombineStatic(root, "AcabamentoCasas", _houseTrim, false, true);
            Visuals.CombineStatic(root, "CruzetasCasas", _houseCross, false, true);
            Visuals.CombineStatic(root, "PedrasCasas", _houseStones, false, true);
            Visuals.CombineStatic(root, "PontasCercaCasas", _housePicketTips, false, true);
            Visuals.CombineStatic(root, "FloresJanelaCasas", _houseWinFlowers, false, true);
            Visuals.CombineStatic(root, "CorpoCasas", _houseParts, true, true);
            Visuals.CombineStatic(root, "FumacaCasas", _houseSmoke, false, false);
            _houseCorners = null; _houseTrim = null; _houseCross = null;
            _houseStones = null; _housePicketTips = null;
            _houseWinFlowers = null; _houseParts = null; _houseSmoke = null;
        }

        // Listas de fusao das casinhas, vivas so durante BuildHouses
        static List<GameObject> _houseCorners, _houseTrim, _houseCross,
            _houseStones, _housePicketTips, _houseWinFlowers, _houseParts,
            _houseSmoke;

        static void BuildHouse(Transform root, Vector3 pos, float yaw, float s,
            Color walls, Color roofColor, bool detailed)
        {
            var house = new GameObject("Casa");
            house.transform.SetParent(root, false);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            house.transform.localScale = Vector3.one * s;

            Color trim = CurbWhite;
            Color wood = Wood;
            // Pecas vao para as listas globais de BuildHouses (fusao
            // unica das cinco casinhas); nomes locais mantidos.
            var houseCorners = _houseCorners;
            var houseTrimBoxes = _houseTrim;
            var houseCrossBoxes = _houseCross;
            var houseStones = _houseStones;
            var housePicketTips = _housePicketTips;
            var houseWinFlowers = _houseWinFlowers;
            var houseParts = _houseParts;
            // Base de pedra empilhada e paredes rebocadas com grao
            var houseBase = Visuals.Box("Base", house.transform, new Vector3(0f, 0.35f, 0f),
                new Vector3(14.6f, 0.7f, 11.6f), new Color(0.78f, 0.74f, 0.70f));
            houseBase.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StoneMat(new Color(0.78f, 0.74f, 0.70f), 5f);
            houseParts.Add(houseBase);
            var houseWalls = Visuals.Box("Paredes", house.transform, new Vector3(0f, 3.4f, 0f),
                new Vector3(14f, 6f, 11f), walls);
            houseWalls.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StuccoMat(walls);
            houseParts.Add(houseWalls);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    houseCorners.Add(Visuals.Cylinder("Canto", house.transform,
                        new Vector3(sx * 6.9f, 3.4f, sz * 5.4f),
                        new Vector3(0.65f, 3f, 0.65f), trim));
            // Telhado piramidal envernizado com beiral e bolinha no topo
            var roof = Visuals.Cone("Telhado", house.transform, new Vector3(0f, 8.9f, 0f),
                11.2f, 5.2f, roofColor, 4);
            roof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            roof.transform.localScale = new Vector3(1f, 1f, 0.82f);
            // Telhas de verdade (textura procedural no cone com UV)
            roof.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.RoofMat(roofColor);
            houseParts.Add(roof);
            houseParts.Add(Visuals.Sphere("TopoTelhado", house.transform, new Vector3(0f, 11.6f, 0f),
                Vector3.one * 0.85f, trim));
            // Chamine de tijolinho com fumacinha fofa
            var chimney = Visuals.Box("Chamine", house.transform, new Vector3(4.2f, 9.3f, -2f),
                new Vector3(1.5f, 3.2f, 1.5f), new Color(0.82f, 0.55f, 0.48f));
            chimney.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.StoneMat(new Color(0.82f, 0.55f, 0.48f), 1f);
            houseParts.Add(chimney);
            var smoke1 = Visuals.Sphere("Fumaca", house.transform, new Vector3(4.2f, 11.6f, -2f),
                new Vector3(1.5f, 1.1f, 1.5f), new Color(0.98f, 0.98f, 1f));
            // Fumacinha parada funde com a das outras casas (5 viram 1);
            // a de cima continua balancando sozinha em cada chamine
            _houseSmoke.Add(smoke1);
            var smoke2 = Visuals.Sphere("Fumaca2", house.transform, new Vector3(4.9f, 12.6f, -2f),
                new Vector3(1.9f, 1.3f, 1.9f), new Color(0.98f, 0.98f, 1f));
            Visuals.NoShadow(smoke2, true);
            var smokeAnimator = smoke2.AddComponent<DioramaAnimator>();
            smokeAnimator.BobAmplitude = 0.22f;
            smokeAnimator.BobSpeed = 0.55f;
            // Porta em arco pintada na cor do telhado (cada casinha
            // tem a sua), macaneta dourada, degrau e tapetinho
            var door = Visuals.Box("Porta", house.transform, new Vector3(0f, 2f, 5.55f),
                new Vector3(2f, 4f, 0.25f), roofColor);
            door.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.WoodMat(roofColor);
            houseParts.Add(door);
            houseParts.Add(Visuals.Sphere("ArcoPorta", house.transform, new Vector3(0f, 4f, 5.55f),
                new Vector3(2f, 1.1f, 0.25f), roofColor));
            houseParts.Add(Visuals.Sphere("Macaneta", house.transform, new Vector3(0.65f, 2f, 5.8f),
                Vector3.one * 0.28f, Gold));
            houseParts.Add(Visuals.RoundedBox("Degrau", house.transform, new Vector3(0f, 0.25f, 6.4f),
                new Vector3(3.2f, 0.5f, 1.6f), Stone));
            if (detailed)
                houseParts.Add(Visuals.Box("TapetePorta", house.transform,
                    new Vector3(0f, 0.56f, 6.4f), new Vector3(2.2f, 0.08f, 1.1f),
                    new Color(0.30f, 0.62f, 0.58f)));
            // Janelas com brilho gentil de dia (0.55, nao neon):
            // vidro quente atras da cruzeta, como casa habitada
            var windowGlow = WindowGlowMat();
            for (int sd = -1; sd <= 1; sd += 2)
            {
                houseTrimBoxes.Add(Visuals.Box("MolduraJanela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.55f),
                    new Vector3(2.7f, 2.7f, 0.22f), trim));
                var glass = Visuals.Box("Janela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.68f),
                    new Vector3(2.3f, 2.3f, 0.14f), new Color(1f, 0.85f, 0.5f));
                glass.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
                houseParts.Add(glass);
                // Venezianas na cor do telhado abraçando a janela
                for (int sh = -1; sh <= 1; sh += 2)
                    houseParts.Add(Visuals.Box("Veneziana", house.transform,
                        new Vector3(sd * 4.2f + sh * 1.72f, 3.8f, 5.60f),
                        new Vector3(0.72f, 2.5f, 0.14f), roofColor));
                if (detailed)
                {
                    houseCrossBoxes.Add(Visuals.Box("CruzetaV", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                        new Vector3(0.18f, 2.3f, 0.08f), trim));
                    houseCrossBoxes.Add(Visuals.Box("CruzetaH", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                        new Vector3(2.3f, 0.18f, 0.08f), trim));
                }
                houseTrimBoxes.Add(Visuals.Box("Floreira", house.transform, new Vector3(sd * 4.2f, 2.25f, 5.9f),
                    new Vector3(2.7f, 0.55f, 0.7f), wood));
                int flowerCount = detailed ? 3 : 1;
                for (int f = 0; f < flowerCount; f++)
                    houseWinFlowers.Add(Visuals.Sphere("FlorJanela", house.transform,
                        new Vector3(sd * 4.2f + (f - (flowerCount - 1) * 0.5f) * 0.8f, 2.75f, 5.95f),
                        Vector3.one * 0.42f,
                        f % 2 == 0 ? new Color(0.98f, 0.45f, 0.60f) : new Color(0.99f, 0.85f, 0.30f)));
            }
            // Janelinha redonda no sotao
            var attic = Visuals.Cylinder("JanelaSotao", house.transform, new Vector3(0f, 6.9f, 4.4f),
                new Vector3(1.5f, 0.18f, 1.5f), new Color(1f, 0.85f, 0.5f), new Vector3(90f, 0f, 0f));
            attic.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
            houseParts.Add(attic);
            if (detailed)
            {
                // Janelinha lateral da casa da familia (lado do varal)
                houseTrimBoxes.Add(Visuals.Box("MolduraJanelaLado", house.transform,
                    new Vector3(-7.05f, 3.8f, 0f), new Vector3(0.22f, 2.4f, 2.4f), trim));
                var sideGlass = Visuals.Box("JanelaLado", house.transform,
                    new Vector3(-7.18f, 3.8f, 0f), new Vector3(0.14f, 2.0f, 2.0f),
                    new Color(1f, 0.85f, 0.5f));
                sideGlass.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
                houseParts.Add(sideGlass);
                // Caixinha de correio no portao, bandeirinha levantada
                houseParts.Add(Visuals.Cylinder("PosteCorreio", house.transform,
                    new Vector3(2.6f, 0.85f, 11.5f), new Vector3(0.20f, 0.85f, 0.20f), wood));
                houseParts.Add(Visuals.Box("CaixaCorreio", house.transform,
                    new Vector3(2.6f, 1.95f, 11.5f), new Vector3(0.85f, 0.65f, 1.25f),
                    new Color(0.30f, 0.62f, 0.58f)));
                houseParts.Add(Visuals.Box("BandeiraCorreio", house.transform,
                    new Vector3(3.08f, 2.35f, 11.15f), new Vector3(0.10f, 0.62f, 0.34f),
                    CurbRed));
            }
            // Caminho de pedras e cerquinha branca na frente
            int stones = detailed ? 4 : 2;
            for (int i = 0; i < stones; i++)
                houseStones.Add(Visuals.Cylinder("PedraCaminho", house.transform,
                    new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 0.12f, 8.2f + i * 1.9f),
                    new Vector3(1.7f, 0.12f, 1.4f), Stone));
            for (int i = -6; i <= 6; i += 2)
            {
                if (Mathf.Abs(i) <= 1) continue; // abertura do portaozinho
                houseTrimBoxes.Add(Visuals.Box("Cerca", house.transform, new Vector3(i * 1.55f, 0.75f, 11.5f),
                    new Vector3(0.28f, 1.5f, 0.12f), trim));
                if (detailed)
                    housePicketTips.Add(Visuals.Cone("PontaCerca", house.transform, new Vector3(i * 1.55f, 1.7f, 11.5f),
                        0.24f, 0.45f, trim, 4));
            }
            houseTrimBoxes.Add(Visuals.Box("TraveCerca", house.transform, new Vector3(-6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim));
            houseTrimBoxes.Add(Visuals.Box("TraveCerca", house.transform, new Vector3(6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim));
            // A fusao acontece uma vez so em BuildHouses, juntando as
            // cinco casinhas (ver listas globais acima).
            if (detailed) BuildFamilyYard(house.transform);
        }

        /// <summary>
        /// Quintal da casa da familia: varal com roupas coloridas, casinha
        /// de gato, horta, mesinha com guarda-sol, vasinhos de planta e o
        /// copinho azul de agua esperando na porta.
        /// </summary>
        static void BuildFamilyYard(Transform house)
        {
            Color wood = Wood;
            // Quintal inteiro fundido por material no fim: os detalhes
            // novos (pegadas, sachês, girassóis) custam malha, nao
            // renderizadores.
            var yardParts = new List<GameObject>();
            // Varal no quintal lateral
            for (int s = -1; s <= 1; s += 2)
                yardParts.Add(Visuals.Cylinder("PosteVaral", house, new Vector3(-11.5f, 1.9f, s * 4.2f),
                    new Vector3(0.26f, 1.9f, 0.26f), wood));
            yardParts.Add(Visuals.Box("CordaVaral", house, new Vector3(-11.5f, 3.75f, 0f),
                new Vector3(0.05f, 0.05f, 8.6f), new Color(0.40f, 0.34f, 0.28f)));
            var clothColors = new[]
            {
                new Color(0.30f, 0.75f, 0.95f), new Color(0.98f, 0.95f, 0.90f),
                new Color(0.95f, 0.45f, 0.60f), new Color(0.45f, 0.85f, 0.40f),
            };
            for (int i = 0; i < 4; i++)
            {
                yardParts.Add(Visuals.Box("RoupaVaral", house,
                    new Vector3(-11.5f, 2.95f, -3.1f + i * 2.05f),
                    new Vector3(0.08f, 1.55f, 1.45f), clothColors[i]));
                // Prendedores amarelos segurando cada peca
                for (int pin = -1; pin <= 1; pin += 2)
                    yardParts.Add(Visuals.Box("Prendedor", house,
                        new Vector3(-11.5f, 3.78f, -3.1f + i * 2.05f + pin * 0.55f),
                        new Vector3(0.16f, 0.34f, 0.16f), Gold));
            }
            // Parzinho de meias no fim do varal
            for (int sock = 0; sock < 2; sock++)
                yardParts.Add(Visuals.Box("MeiaVaral", house,
                    new Vector3(-11.5f, 3.35f, 4.55f + sock * 0.55f),
                    new Vector3(0.08f, 0.85f, 0.42f),
                    sock == 0 ? PartyColors[4] : PartyColors[2]));
            // Casinha de gato com telhadinho e almofada
            yardParts.Add(Visuals.Box("CasinhaGato", house, new Vector3(10.8f, 0.95f, 3.6f),
                new Vector3(2.6f, 1.9f, 2.6f), new Color(0.98f, 0.80f, 0.55f)));
            var catRoof = Visuals.Cone("TelhadoCasinha", house, new Vector3(10.8f, 2.55f, 3.6f),
                2.35f, 1.5f, RoofRed, 4);
            catRoof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            catRoof.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.RoofMat(RoofRed);
            yardParts.Add(catRoof);
            yardParts.Add(Visuals.Box("PortinhaGato", house, new Vector3(10.8f, 0.80f, 4.95f),
                new Vector3(1.1f, 1.5f, 0.12f), new Color(0.25f, 0.18f, 0.14f)));
            // Patinha rosa pintada sobre a portinha: e a casa dele
            var pawPink = new Color(0.95f, 0.55f, 0.68f);
            yardParts.Add(Visuals.Sphere("PatinhaCasinha", house,
                new Vector3(10.8f, 1.95f, 4.94f), new Vector3(0.52f, 0.42f, 0.12f),
                pawPink));
            for (int toe = -1; toe <= 1; toe++)
                yardParts.Add(Visuals.Sphere("DedinhoCasinha", house,
                    new Vector3(10.8f + toe * 0.34f, 2.28f, 4.94f),
                    new Vector3(0.20f, 0.26f, 0.12f), pawPink));
            yardParts.Add(Visuals.Sphere("AlmofadaGato", house, new Vector3(10.8f, 0.28f, 6.1f),
                new Vector3(1.7f, 0.45f, 1.3f), new Color(0.95f, 0.50f, 0.70f)));
            // Arranhador com bolinha pendurada ao lado da casinha
            yardParts.Add(Visuals.Cylinder("Arranhador", house,
                new Vector3(12.9f, 0.95f, 5.6f), new Vector3(0.55f, 0.95f, 0.55f),
                new Color(0.88f, 0.76f, 0.55f)));
            yardParts.Add(Visuals.Cylinder("BaseArranhador", house,
                new Vector3(12.9f, 0.14f, 5.6f), new Vector3(1.15f, 0.14f, 1.15f),
                wood));
            yardParts.Add(Visuals.Sphere("BolinhaArranhador", house,
                new Vector3(12.35f, 1.55f, 5.6f), Vector3.one * 0.42f,
                PartyColors[0]));
            // Hortinha com fileiras verdinhas
            var yardSoil = new List<GameObject>();
            var yardCrops = new List<GameObject>();
            for (int row = 0; row < 2; row++)
            {
                yardSoil.Add(Visuals.Box("TerraHorta", house,
                    new Vector3(10.6f, 0.28f, -2.6f - row * 2.2f),
                    new Vector3(4.6f, 0.55f, 1.5f), new Color(0.45f, 0.32f, 0.20f)));
                for (int i = 0; i < 4; i++)
                {
                    Color crop = CanopyGreens[(i + row) % CanopyGreens.Length];
                    var cropBall = Visuals.Sphere("VerduraHorta", house,
                        new Vector3(8.9f + i * 1.15f, 0.85f, -2.6f - row * 2.2f),
                        Vector3.one * 0.62f, crop);
                    cropBall.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(crop);
                    yardCrops.Add(cropBall);
                    // Tomatinhos vermelhos na fileira da frente
                    if (row == 0)
                        yardCrops.Add(Visuals.Sphere("Tomatinhos", house,
                            new Vector3(8.9f + i * 1.15f, 1.22f, -2.35f),
                            Vector3.one * 0.30f, new Color(0.92f, 0.28f, 0.24f)));
                }
            }
            Visuals.CombineStatic(house, "TerraHorta", yardSoil, false, true);
            Visuals.CombineStatic(house, "VerdurasHorta", yardCrops, false, true);
            // Regador verdinho esperando junto da horta
            yardParts.Add(Visuals.Cylinder("Regador", house,
                new Vector3(8.2f, 0.55f, -5.6f), new Vector3(0.95f, 0.55f, 0.95f),
                new Color(0.30f, 0.68f, 0.55f)));
            var spout = Visuals.Cylinder("BicoRegador", house,
                new Vector3(7.45f, 0.75f, -5.6f), new Vector3(0.16f, 0.75f, 0.16f),
                new Color(0.30f, 0.68f, 0.55f));
            spout.transform.localRotation = Quaternion.Euler(0f, 0f, 55f);
            yardParts.Add(spout);
            // Girassois guardando a cerca da frente
            for (int sf = 0; sf < 3; sf++)
            {
                float sx = -8.6f + sf * 1.7f;
                yardParts.Add(Visuals.Cylinder("CauleGirassol", house,
                    new Vector3(sx, 1.55f, 10.6f), new Vector3(0.14f, 1.55f, 0.14f),
                    new Color(0.24f, 0.58f, 0.26f)));
                yardParts.Add(Visuals.Cylinder("CentroGirassol", house,
                    new Vector3(sx, 3.35f, 10.75f), new Vector3(0.85f, 0.16f, 0.85f),
                    new Color(0.45f, 0.30f, 0.16f), new Vector3(90f, 0f, 0f)));
                for (int petal = 0; petal < 8; petal++)
                {
                    float pa = petal / 8f * Mathf.PI * 2f;
                    yardParts.Add(Visuals.Sphere("PetalaGirassol", house,
                        new Vector3(sx + Mathf.Cos(pa) * 0.72f,
                            3.35f + Mathf.Sin(pa) * 0.72f, 10.68f),
                        new Vector3(0.42f, 0.42f, 0.14f),
                        new Color(0.99f, 0.80f, 0.22f)));
                }
            }
            // Mesinha de piquenique com guarda-sol, toalha xadrez no
            // gramado, saches do fiscal de compras e copinho azul
            var picnicTable = Visuals.Box("MesaQuintal", house, new Vector3(-10.8f, 1.05f, 8.6f),
                new Vector3(3.4f, 0.22f, 1.9f), wood);
            picnicTable.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.WoodMat(wood, 2f);
            yardParts.Add(picnicTable);
            for (int s = -1; s <= 1; s += 2)
                yardParts.Add(Visuals.Box("BancoQuintal", house, new Vector3(-10.8f, 0.62f, 8.6f + s * 1.55f),
                    new Vector3(3.4f, 0.18f, 0.55f), wood));
            yardParts.Add(Visuals.Cylinder("PosteGuardaSol", house, new Vector3(-10.8f, 2.5f, 8.6f),
                new Vector3(0.16f, 2.5f, 0.16f), wood));
            yardParts.Add(Visuals.Cone("GuardaSol", house, new Vector3(-10.8f, 5.15f, 8.6f),
                3.1f, 1.35f, new Color(0.95f, 0.50f, 0.70f), 10));
            var blanket = Visuals.Box("ToalhaPiquenique", house,
                new Vector3(-10.8f, 0.07f, 13.6f), new Vector3(4.6f, 0.12f, 3.6f),
                Color.white);
            blanket.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Textured(Color.white, Visuals.GinghamTexture(),
                    0.30f, 3f, 2.4f);
            yardParts.Add(blanket);
            // Sachezinhos na mesa: quarta e fim de semana tem sache
            for (int pk = 0; pk < 3; pk++)
            {
                var sachet = Visuals.Box("SacheMesa", house,
                    new Vector3(-11.7f + pk * 0.85f, 1.30f, 8.25f),
                    new Vector3(0.62f, 0.30f, 0.16f),
                    pk == 1 ? new Color(0.85f, 0.87f, 0.92f)
                            : new Color(0.95f, 0.50f, 0.65f));
                sachet.transform.localRotation =
                    Quaternion.Euler(-18f, pk * 24f - 20f, 0f);
                yardParts.Add(sachet);
            }
            yardParts.Add(Visuals.Cylinder("CopinhoMesa", house,
                new Vector3(-9.7f, 1.38f, 9.0f), new Vector3(0.42f, 0.24f, 0.42f),
                new Color(0.20f, 0.55f, 0.95f)));
            // Vasinhos de planta na porta (agua sabor planta): terra
            // molhadinha brilhando no topo de cada vaso, para o
            // fiscal de compras aprovar, e o copo azul ao lado
            for (int i = 0; i < 3; i++)
            {
                yardParts.Add(Visuals.Cylinder("Vasinho", house, new Vector3(-2.6f + i * 0.05f, 0.42f, 6.9f - i * 1.25f),
                    new Vector3(0.85f, 0.42f, 0.85f), Terracotta));
                yardParts.Add(Visuals.Cylinder("BordaVasinho", house,
                    new Vector3(-2.6f + i * 0.05f, 0.86f, 6.9f - i * 1.25f),
                    new Vector3(0.95f, 0.12f, 0.95f), Terracotta));
                var potWater = Visuals.Cylinder("AguaVasinho", house,
                    new Vector3(-2.6f + i * 0.05f, 0.94f, 6.9f - i * 1.25f),
                    new Vector3(0.72f, 0.05f, 0.72f), new Color(0.55f, 0.85f, 0.98f));
                potWater.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Glossy(new Color(0.55f, 0.85f, 0.98f));
                yardParts.Add(potWater);
                Color plantGreen = CanopyGreens[i % CanopyGreens.Length];
                var plant = Visuals.Sphere("Plantinha", house,
                    new Vector3(-2.6f + i * 0.05f, 1.35f, 6.9f - i * 1.25f),
                    Vector3.one * 0.80f, plantGreen);
                plant.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.CanopyMat(plantGreen);
                yardParts.Add(plant);
            }
            // Copo azul (agua sabor azul) sobre pires, agua brilhando
            yardParts.Add(Visuals.Cylinder("PiresCopo", house,
                new Vector3(2.4f, 0.10f, 6.8f), new Vector3(1.05f, 0.10f, 1.05f),
                new Color(0.99f, 0.98f, 0.95f)));
            var blueCup = Visuals.Cylinder("CopoAzul", house, new Vector3(2.4f, 0.52f, 6.8f),
                new Vector3(0.76f, 0.42f, 0.76f), new Color(0.20f, 0.55f, 0.95f));
            blueCup.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.20f, 0.55f, 0.95f));
            yardParts.Add(blueCup);
            var cupWater = Visuals.Cylinder("AguaCopo", house, new Vector3(2.4f, 0.96f, 6.8f),
                new Vector3(0.62f, 0.05f, 0.62f), new Color(0.55f, 0.85f, 0.98f));
            cupWater.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.55f, 0.85f, 0.98f));
            yardParts.Add(cupWater);
            // Gatinho cinza sentado na porta, do lado do copo azul,
            // esperando a familia chegar (cinza frio, como o Guri)
            var porchGrey = new Color(0.55f, 0.57f, 0.60f);
            yardParts.Add(Visuals.Sphere("GatoPortaCorpo", house, new Vector3(3.55f, 0.55f, 6.7f),
                new Vector3(0.95f, 1.05f, 0.90f), porchGrey));
            yardParts.Add(Visuals.Sphere("GatoPortaCabeca", house, new Vector3(3.55f, 1.35f, 6.85f),
                new Vector3(0.78f, 0.70f, 0.72f), porchGrey));
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Visuals.Cone("GatoPortaOrelha", house,
                    new Vector3(3.55f + s * 0.26f, 1.82f, 6.80f), 0.18f, 0.40f, porchGrey, 8);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, s * -10f);
                yardParts.Add(ear);
                // Olhinho e orelha rosinha por dentro: o olhar dele
                yardParts.Add(Visuals.Sphere("GatoPortaOlho", house,
                    new Vector3(3.55f + s * 0.19f, 1.42f, 7.18f),
                    Vector3.one * 0.11f, new Color(0.14f, 0.16f, 0.14f)));
            }
            yardParts.Add(Visuals.Sphere("GatoPortaNariz", house,
                new Vector3(3.55f, 1.28f, 7.22f), new Vector3(0.16f, 0.11f, 0.10f),
                new Color(0.95f, 0.55f, 0.68f)));
            // Coleirinha vermelha com medalhinha dourada
            yardParts.Add(Visuals.Cylinder("GatoPortaColeira", house,
                new Vector3(3.55f, 1.02f, 6.82f), new Vector3(0.72f, 0.14f, 0.72f),
                CurbRed));
            yardParts.Add(Visuals.Sphere("GatoPortaMedalha", house,
                new Vector3(3.55f, 0.88f, 7.16f), Vector3.one * 0.18f, Gold));
            // Patinhas da frente juntinhas, esperando na porta
            for (int s = -1; s <= 1; s += 2)
                yardParts.Add(Visuals.Sphere("GatoPortaPata", house,
                    new Vector3(3.55f + s * 0.24f, 0.16f, 7.12f),
                    new Vector3(0.34f, 0.28f, 0.48f), porchGrey));
            yardParts.Add(Visuals.Capsule("GatoPortaRabo", house, new Vector3(4.15f, 0.30f, 6.35f),
                new Vector3(0.22f, 0.55f, 0.22f), porchGrey, new Vector3(78f, 0f, -24f)));
            // Trilha de pegadinhas do portao ate a porta, ao lado do
            // caminho de pedras: alguem chega em casa todo dia
            for (int step = 0; step < 6; step++)
            {
                float pz = 10.9f - step * 0.78f;
                float px = 1.55f + (step % 2 == 0 ? -0.28f : 0.28f)
                    + step * 0.16f;
                yardParts.Add(Visuals.Sphere("Pegadinha", house,
                    new Vector3(px, 0.06f, pz), new Vector3(0.34f, 0.10f, 0.42f),
                    new Color(0.42f, 0.44f, 0.47f)));
                for (int toe = -1; toe <= 1; toe++)
                    yardParts.Add(Visuals.Sphere("DedinhoPegada", house,
                        new Vector3(px + toe * 0.20f, 0.06f, pz - 0.34f),
                        new Vector3(0.15f, 0.09f, 0.18f),
                        new Color(0.42f, 0.44f, 0.47f)));
            }
            Visuals.CombineStatic(house, "QuintalFamilia", yardParts, true, true);
        }

        static void BuildCones(TrackSpline track, Transform root)
        {
            // Cones gordinhos laranja com faixa branca e base quadrada
            var orange = new Color(0.98f, 0.52f, 0.16f);
            var coneBases = new List<GameObject>();
            var coneBodies = new List<GameObject>();
            var coneStripes = new List<GameObject>();
            for (int i = 0; i < 30; i++)
            {
                float d = track.Length * i / 30f;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = track.PointAtDistance(d, side * (TrackSpline.HalfWidth + 2.3f));
                coneBases.Add(Visuals.Box("BaseCone", root, p + Vector3.up * 0.09f,
                    new Vector3(1.05f, 0.18f, 1.05f), orange));
                var coneBody = Visuals.Cone("Cone", root, p + Vector3.up * 0.72f, 0.58f, 1.15f, orange, 12);
                coneBody.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Glossy(orange);
                coneBodies.Add(coneBody);
                coneStripes.Add(Visuals.Cylinder("FaixaCone", root, p + Vector3.up * 0.72f,
                    new Vector3(0.72f, 0.16f, 0.72f), CurbWhite));
            }
            Visuals.CombineStatic(root, "BasesCones", coneBases, false, true);
            Visuals.CombineStatic(root, "Cones", coneBodies, true, true);
            Visuals.CombineStatic(root, "FaixasCones", coneStripes, false, true);
        }

        static void BuildMountainsAndHills(Transform root, System.Random rng)
        {
            // Colinas verdes macias no horizonte proximo
            var hills = new List<GameObject>();
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + 0.2f;
                float dist = 205f + (float)rng.NextDouble() * 45f;
                Vector3 p = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                float s = 0.8f + (float)rng.NextDouble() * 0.7f;
                hills.Add(Visuals.Sphere("Colina", root, p + Vector3.down * 6f * s,
                    new Vector3(95f, 34f, 95f) * s,
                    i % 2 == 0 ? new Color(0.36f, 0.67f, 0.38f) : new Color(0.42f, 0.72f, 0.40f)));
            }
            Visuals.CombineStatic(root, "Colinas", hills, false, false);
            // Montanhas em duas camadas pastel com neve macia
            var mountains = new List<GameObject>();
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 315f, 0f, Mathf.Sin(a) * 315f);
                // Camada longe mais azul-violeta e lavada: perspectiva
                // aerea de maquete pintada, antes mesmo da neblina
                mountains.Add(Visuals.Cone("MontanhaLonge", root, p + Vector3.up * 26f,
                    82f, 56f, new Color(0.58f, 0.70f, 0.90f), 8));
                mountains.Add(Visuals.Cone("Neve", root, p + Vector3.up * 44f,
                    30f, 20f, new Color(0.99f, 0.99f, 1f), 8));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.35f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 262f, 0f, Mathf.Sin(a) * 262f);
                mountains.Add(Visuals.Cone("Montanha", root, p + Vector3.up * 17f,
                    58f, 38f, new Color(0.45f, 0.64f, 0.74f), 8));
                mountains.Add(Visuals.Cone("Neve", root, p + Vector3.up * 30f,
                    20f, 13f, new Color(0.99f, 0.99f, 1f), 8));
            }
            Visuals.CombineStatic(root, "Montanhas", mountains, false, false);
        }

        static void BuildClouds(Transform root, System.Random rng)
        {
            // Nuvens fofas de algodao: emissivo baixo (0.16) para o
            // sol modelar o topo e o ambiente quente tingir a barriga
            // — nuvem chapada branca lia como buraco no ceu
            var cloudMat = Visuals.Emissive(new Color(1f, 0.99f, 0.97f), 0.16f);
            for (int i = 0; i < 11; i++)
            {
                float x = (float)(rng.NextDouble() * 520.0 - 260.0);
                float z = (float)(rng.NextDouble() * 520.0 - 260.0);
                float s = 0.8f + (float)rng.NextDouble() * 0.9f;
                var cloud = new GameObject("Nuvem");
                cloud.transform.SetParent(root, false);
                cloud.transform.position = new Vector3(x, 58f + (float)rng.NextDouble() * 24f, z);
                // Deriva bem devagar: o ceu do diorama respira
                var drift = cloud.AddComponent<DioramaAnimator>();
                drift.DriftSpeed = 0.55f + (float)rng.NextDouble() * 0.5f;
                var puffs = new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(7.5f, 1.2f, 0.5f),
                    new Vector3(-7f, 0.8f, -0.5f), new Vector3(2.5f, 2.6f, 0f),
                };
                var puffList = new List<GameObject>();
                foreach (var puff in puffs)
                {
                    var sphere = Visuals.Sphere("NuvemFofo", cloud.transform, puff * s,
                        new Vector3(13f, 6.5f, 9.5f) * s, Color.white);
                    sphere.GetComponent<MeshRenderer>().sharedMaterial = cloudMat;
                    puffList.Add(sphere);
                }
                // Fofos fundidos na nuvem que deriva: 4 renderers viram 1
                Visuals.CombineStatic(cloud.transform, "Nuvem", puffList, false, false);
            }
            // Solzinho de maquete NA MESMA direcao da luz direcional
            // e do disco do shader (antes ele morava do lado oposto
            // do ceu: dois sois, sombras vindo do nada). Direcao =
            // Euler(46,-38) * back, a ~330m, dentro da cupula (620)
            // e do far plane (700), na frente das montanhas.
            Vector3 sunDirBall = Quaternion.Euler(46f, -38f, 0f) * Vector3.back;
            var sunBall = Visuals.Sphere("Solzinho", root, sunDirBall * 330f,
                Vector3.one * 30f, new Color(1f, 0.88f, 0.45f));
            var sunRenderer = sunBall.GetComponent<MeshRenderer>();
            sunRenderer.sharedMaterial = Visuals.Emissive(new Color(1f, 0.85f, 0.40f), 1.0f);
            sunRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sunRenderer.receiveShadows = false;
        }

        /// <summary>
        /// Marcadores de apex por dentro das curvas mais fechadas: totem
        /// listrado com bandeirinha, para o piloto ler o ponto da curva
        /// (as placas de seta ja marcam o lado de fora, antes dela).
        /// </summary>
        static void BuildApexMarkers(TrackSpline track, Transform root)
        {
            var candidates = new List<Vector2>();
            for (float d = 0f; d < track.Length; d += 5f)
            {
                Vector3 t0 = track.TangentAtDistance(d - 18f);
                Vector3 t1 = track.TangentAtDistance(d + 18f);
                float angle = Vector3.Angle(t0, t1);
                float sign = Vector3.Cross(t0, t1).y < 0f ? -1f : 1f;
                candidates.Add(new Vector2(d, angle * sign));
            }
            candidates.Sort((a, b) => Mathf.Abs(b.y).CompareTo(Mathf.Abs(a.y)));
            var flagColors = new[]
            {
                PartyColors[0], PartyColors[2], PartyColors[1],
                PartyColors[3], PartyColors[4], new Color(0.75f, 0.45f, 0.95f),
            };
            var placed = new List<float>();
            var apexTotems = new List<GameObject>();
            var apexBands = new List<GameObject>();
            var apexBalls = new List<GameObject>();
            var apexTireBodies = new List<GameObject>();
            var apexTireTrim = new List<GameObject>();
            foreach (var c in candidates)
            {
                if (placed.Count >= 6) break;
                if (Mathf.Abs(c.y) < 40f) break;
                bool tooClose = false;
                foreach (float p in placed)
                {
                    float gap = Mathf.Abs(Mathf.DeltaAngle(
                        c.x / track.Length * 360f, p / track.Length * 360f))
                        / 360f * track.Length;
                    if (gap < 60f) { tooClose = true; break; }
                }
                if (tooClose) continue;
                float inside = c.y < 0f ? -1f : 1f;
                Vector3 pos = track.PointAtDistance(c.x,
                    inside * (TrackSpline.HalfWidth + 1.9f));
                if (!IsClearOfTrack(track, pos, 1.1f)) continue;
                placed.Add(c.x);
                var apex = TrackGroup(track, root, "Apex", c.x,
                    inside * (TrackSpline.HalfWidth + 1.9f));
                apexTotems.Add(Visuals.Cylinder("TotemApex", apex, Vector3.up * 0.55f,
                    new Vector3(0.85f, 0.55f, 0.85f), CurbRed));
                apexBands.Add(Visuals.Cylinder("FaixaApex", apex, Vector3.up * 0.85f,
                    new Vector3(0.92f, 0.18f, 0.92f), CurbWhite));
                var ball = Visuals.Sphere("BolaApex", apex, Vector3.up * 1.42f,
                    Vector3.one * 0.62f, flagColors[placed.Count % flagColors.Length]);
                ball.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Glossy(flagColors[placed.Count % flagColors.Length]);
                apexBalls.Add(ball);
                // Pilhas de pneus guardando o lado de fora do apex, em
                // par: a curva ganha "muro" de corrida de verdade onde
                // o kart escorrega, nao so o totem de dentro.
                float outside = -inside;
                foreach (float offset in new[] { -7f, 7f })
                {
                    float td = c.x + offset;
                    Vector3 tpos = track.PointAtDistance(td,
                        outside * (TrackSpline.HalfWidth + 3.5f));
                    if (!IsClearOfTrack(track, tpos, 2.4f)) continue;
                    BuildTireStack(track, root, td,
                        outside * (TrackSpline.HalfWidth + 3.5f),
                        apexTireBodies, apexTireTrim);
                }
            }
            Visuals.CombineStatic(root, "PneusApex", apexTireBodies, true, true);
            Visuals.CombineStatic(root, "FaixasPneusApex", apexTireTrim, false, true);
            Visuals.CombineStatic(root, "TotensApex", apexTotems, true, true);
            Visuals.CombineStatic(root, "FaixasApex", apexBands, false, true);
            Visuals.CombineStatic(root, "BolasApex", apexBalls, false, true);
        }

        /// <summary>
        /// Sombras de nuvem falsas: elipses macias e transparentes
        /// derivando devagar sobre grama e pista. Vendem o ceu de
        /// diorama sem custar quase nada (8 renderers, sem sombra real).
        /// </summary>
        /// <summary>
        /// Vilarejo-silhueta no horizonte, entre o anel de arvores e as
        /// colinas: casinhas lavadas de perspectiva aerea com janelinha
        /// acesa (mesmo material pulsante das casas), telhado piramidal
        /// e uma torrezinha de igreja. Camada de fundo que faz o quintal
        /// parecer parte de um lugar, nao maquete boiando. Fundido por
        /// material: ~6 renderizadores, sem sombra.
        /// </summary>
        static void BuildVillageSilhouette(Transform root)
        {
            var rng = new System.Random(777);
            var bodies = new List<GameObject>();
            var roofs = new List<GameObject>();
            var windows = new List<GameObject>();
            var wallTones = new[]
            {
                new Color(0.88f, 0.86f, 0.80f), new Color(0.84f, 0.86f, 0.86f),
                new Color(0.90f, 0.84f, 0.78f),
            };
            var roofTones = new[]
            {
                new Color(0.72f, 0.46f, 0.40f), new Color(0.50f, 0.60f, 0.74f),
            };
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + 0.31f
                    + (float)rng.NextDouble() * 0.14f;
                float dist = 198f + (float)rng.NextDouble() * 22f;
                var pos = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                float s = 0.85f + (float)rng.NextDouble() * 0.55f;
                var house = new GameObject("CasinhaHorizonte");
                house.transform.SetParent(root, false);
                house.transform.position = pos;
                // Frente virada para o quintal (janelas olhando a corrida)
                house.transform.rotation = Quaternion.LookRotation(
                    -pos.normalized, Vector3.up);
                Color wall = wallTones[i % wallTones.Length];
                bodies.Add(Visuals.Box("CorpoVilarejo", house.transform,
                    new Vector3(0f, 6f * s, 0f),
                    new Vector3(17f, 12f, 14f) * s, wall));
                var roof = Visuals.Cone("TelhadoVilarejo", house.transform,
                    new Vector3(0f, 15.5f * s, 0f), 13.5f * s, 7.5f * s,
                    roofTones[i % roofTones.Length], 4);
                roof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                roof.transform.localScale = new Vector3(1f, 1f, 0.85f);
                roofs.Add(roof);
                for (int w = 0; w < 3; w++)
                {
                    var win = Visuals.Box("JanelaVilarejo", house.transform,
                        new Vector3((w - 1) * 4.6f * s, (5.5f + (w % 2) * 3.6f) * s,
                            7.05f * s),
                        new Vector3(2.0f, 2.4f, 0.2f) * s, WarmGlow);
                    win.GetComponent<MeshRenderer>().sharedMaterial =
                        WindowGlowMat();
                    windows.Add(win);
                }
                // Uma em cada quatro ganha torrezinha com relogio dourado
                if (i % 4 == 1)
                {
                    bodies.Add(Visuals.Box("TorreVilarejo", house.transform,
                        new Vector3(8.5f * s, 10f * s, 0f),
                        new Vector3(5f, 20f, 5f) * s, wall));
                    var towerTop = Visuals.Cone("PontaTorreVilarejo", house.transform,
                        new Vector3(8.5f * s, 23.5f * s, 0f), 4.2f * s, 7f * s,
                        roofTones[(i + 1) % roofTones.Length], 4);
                    towerTop.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                    roofs.Add(towerTop);
                    var clock = Visuals.Cylinder("RelogioVilarejo", house.transform,
                        new Vector3(8.5f * s, 16.5f * s, 2.6f * s),
                        new Vector3(2.6f, 0.25f, 2.6f) * s, Gold,
                        new Vector3(90f, 0f, 0f));
                    windows.Add(clock);
                }
            }
            Visuals.CombineStatic(root, "VilarejoCorpos", bodies, false, false);
            Visuals.CombineStatic(root, "VilarejoTelhados", roofs, false, false);
            Visuals.CombineStatic(root, "VilarejoJanelas", windows, false, false);
        }

        static void BuildCloudShadows(Transform root)
        {
            var rng = new System.Random(2024);
            var mat = Visuals.Transparent(new Color(0.10f, 0.22f, 0.30f, 0.17f));
            // Disco macio: a borda da sombra dissolve em vez de recortar
            // um adesivo eliptico no gramado (alfa do material x radial)
            mat.mainTexture = Visuals.SoftDiscTexture();
            for (int i = 0; i < 8; i++)
            {
                float x = (float)(rng.NextDouble() * 360.0 - 180.0);
                float z = (float)(rng.NextDouble() * 360.0 - 180.0);
                float sx = 34f + (float)rng.NextDouble() * 30f;
                var blob = Visuals.Cylinder("SombraNuvem", root,
                    new Vector3(x, 0.07f, z),
                    new Vector3(sx, 0.02f, sx * 0.62f), Color.black);
                blob.GetComponent<MeshRenderer>().sharedMaterial = mat;
                Visuals.NoShadow(blob, true);
                var drift = blob.AddComponent<DioramaAnimator>();
                drift.DriftSpeed = 0.7f + (float)rng.NextDouble() * 0.5f;
            }
        }

        /// <summary>
        /// Anel de arvores-silhueta entre o quintal e as colinas:
        /// camada intermediaria de fundo (azul-esverdeada, como
        /// maquete pintada) para o horizonte nao pular direto da
        /// grama para a montanha. 20 renderers, sem sombra.
        /// </summary>
        static void BuildTreeRing(Transform root, System.Random rng)
        {
            var tones = new[]
            {
                new Color(0.24f, 0.52f, 0.38f), new Color(0.30f, 0.58f, 0.40f),
                new Color(0.20f, 0.48f, 0.42f),
            };
            var ringCones = new List<GameObject>();
            var ringSpheres = new List<GameObject>();
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f + 0.13f;
                float dist = 172f + (float)rng.NextDouble() * 26f;
                Vector3 p = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                float s = 0.85f + (float)rng.NextDouble() * 0.7f;
                Color tone = tones[i % tones.Length];
                if (i % 3 == 0)
                    ringCones.Add(Visuals.Cone("ArvoreFundo", root, p + Vector3.up * 7.5f * s,
                        6.5f * s, 16f * s, tone, 8));
                else
                {
                    var ringBall = Visuals.Sphere("ArvoreFundo", root, p + Vector3.up * 6.5f * s,
                        new Vector3(15f, 13f, 15f) * s, tone);
                    ringBall.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.CanopyMat(tone);
                    ringSpheres.Add(ringBall);
                }
            }
            Visuals.CombineStatic(root, "ArvoresFundoPinheiros", ringCones, false, false);
            Visuals.CombineStatic(root, "ArvoresFundoCopas", ringSpheres, false, false);
        }

        /// <summary>
        /// Orcamento de sombras do cenario: pecinhas com volume pequeno
        /// (postes finos, cercas, enfeites) param de projetar sombra.
        /// O passe de sombras e o custo escondido no Android; a silhueta
        /// que importa (arvores, casas, cercas vivas, karts) continua.
        /// </summary>
        static void ApplyShadowBudget(Transform root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderers)
            {
                Vector3 size = r.bounds.size;
                if (size.x * size.y * size.z < 0.45f)
                    r.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void BuildSky(Transform root)
        {
            // Cupula de ceu em degrade (shader em Resources: sempre entra
            // no build, sem risco de stripping). Se nao carregar, fica a
            // cor solida da camera — nunca tela preta/magenta.
            var skyShader = Resources.Load<Shader>("SkyGradient");
            if (skyShader != null)
            {
                var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dome.name = "CeuDegrade";
                Object.Destroy(dome.GetComponent<Collider>());
                dome.transform.SetParent(root, false);
                dome.transform.localScale = Vector3.one * 1240f;
                var skyMat = new Material(skyShader);
                // Zenite fundo, meio saturado, horizonte creme quente:
                // o ceu de tarde de quintal do diorama. Horizonte =
                // cor de fundo da camera; neblina um passo mais azul.
                skyMat.SetColor("_TopColor", new Color(0.22f, 0.50f, 0.92f));
                skyMat.SetColor("_MidColor", new Color(0.45f, 0.70f, 0.97f));
                skyMat.SetColor("_HorizonColor", new Color(0.86f, 0.90f, 0.96f));
                skyMat.SetColor("_BottomColor", new Color(0.58f, 0.74f, 0.58f));
                skyMat.SetColor("_SunColor", new Color(1f, 0.82f, 0.48f));
                skyMat.SetColor("_WarmColor", new Color(1f, 0.78f, 0.52f));
                Vector3 sunDir = Quaternion.Euler(46f, -38f, 0f) * Vector3.back;
                skyMat.SetVector("_SunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                var domeRenderer = dome.GetComponent<MeshRenderer>();
                domeRenderer.sharedMaterial = skyMat;
                domeRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                domeRenderer.receiveShadows = false;
            }
            // Sol de tarde dourada: 46 graus de elevacao (baixo o
            // bastante para a sombra desenhar o diorama, alto o
            // bastante para nao esticar sombra ate a outra curva) e
            // azimute -38, que joga as sombras atravessadas na reta
            // da largada, onde a camera do menu/largada olha.
            // Cor quente contida (0.90/0.74): dourado sem tingir o
            // verde da grama de amarelo nem lavar o pastel.
            var sun = new GameObject("Sol");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.90f, 0.74f);
            light.intensity = 1.32f;
            light.shadows = LightShadows.Soft;
            // Sombra macia e um tiquinho mais leve: o ambiente de
            // hemisferio preenche, a sombra so assenta o brinquedo
            light.shadowStrength = 0.62f;
            light.shadowBias = 0.03f;
            // Normal bias um pouco menor que o pass2: menos
            // "flutuacao" da sombra do kart/arvore, ainda sem acne
            // nas fitas planas da pista
            light.shadowNormalBias = 0.40f;
            light.shadowNearPlane = 2f;

            // Luz ambiente de hemisferio: ceu azul, horizonte esverdeado,
            // chao quente — o banho de luz macio do remake. Intensidade
            // contida para a cor ficar pastel saturada, nao lavada.
            // Hemisferio coerente com o ceu novo: topo azul do
            // zenite/meio, equador verde-azulado do quintal, chao
            // quente de terra/grama rebatendo de baixo. Intensidade
            // contida (0.92) para a modelagem vir do sol e a cor
            // ficar pastel saturada, nao lavada.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.70f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.76f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.38f, 0.27f);
            RenderSettings.ambientIntensity = 0.92f;
            RenderSettings.reflectionIntensity = 0.45f;

            // Neblina azul-ceu comecando depois do anel de arvores
            // (172-198m): quintal nitido, colinas com um veu,
            // montanhas (262-315m) em perspectiva aerea sem sumir.
            // Cor entre o horizonte creme e o meio do ceu, para a
            // montanha dissolver no ceu sem costura.
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.80f, 0.88f, 0.96f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 190f;
            RenderSettings.fogEndDistance = 560f;
        }
    }

    /// <summary>
    /// Animacaozinha puramente visual do diorama: girar (pas do moinho),
    /// balancar (baloes, fumaca, patinho), derivar (nuvens) e pulsar
    /// (brilho do lago). Nenhum gancho de jogabilidade.
    /// </summary>
    public class DioramaAnimator : MonoBehaviour
    {
        public Vector3 SpinAxis = Vector3.zero;
        public float SpinSpeed;      // graus por segundo
        public float BobAmplitude;   // metros
        public float BobSpeed;       // radianos por segundo
        public float DriftSpeed;     // metros por segundo em +X, com volta
        public float PulseAmount;    // fracao da escala

        Vector3 _basePos;
        Vector3 _baseScale;
        float _phase;

        void Start()
        {
            _basePos = transform.localPosition;
            _baseScale = transform.localScale;
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.283f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (SpinSpeed != 0f && SpinAxis != Vector3.zero)
                transform.Rotate(SpinAxis, SpinSpeed * dt, Space.Self);
            if (BobAmplitude != 0f)
            {
                Vector3 p = transform.localPosition;
                p.y = _basePos.y + Mathf.Sin(Time.time * BobSpeed + _phase) * BobAmplitude;
                transform.localPosition = p;
            }
            if (DriftSpeed != 0f)
            {
                Vector3 p = transform.localPosition;
                p.x += DriftSpeed * dt;
                if (p.x > 300f) p.x = -300f;
                transform.localPosition = p;
            }
            if (PulseAmount != 0f)
            {
                float k = 1f + Mathf.Sin(Time.time * BobSpeed + _phase) * PulseAmount;
                transform.localScale = new Vector3(_baseScale.x * k, _baseScale.y, _baseScale.z * k);
            }
        }
    }
}
