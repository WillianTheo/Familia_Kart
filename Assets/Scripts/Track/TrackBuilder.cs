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
        static readonly Color[] CanopyGreens =
        {
            new Color(0.22f, 0.62f, 0.26f), new Color(0.30f, 0.72f, 0.30f),
            new Color(0.16f, 0.54f, 0.30f), new Color(0.42f, 0.78f, 0.32f),
        };

        public static void Build(TrackSpline track, Transform root)
        {
            BuildGround(root);
            // Saia de terra clara sob as bordas, como base de maquete
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 2.0f, 0.005f,
                new Color(0.90f, 0.80f, 0.58f), -1, 6, SpeckleTexture(31, 0.90f, 1.06f));
            // Bordas vermelho/branco
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbRed, 0, 4);
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbWhite, 1, 4);
            // Asfalto azul-acinzentado macio, com grao fino de verdade
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth, 0.03f, Asphalt, -1, 6,
                SpeckleTexture(17, 0.86f, 1.10f));
            // Linhas brancas das bordas do asfalto
            BuildRibbon(track, root, -(TrackSpline.HalfWidth - 0.45f), 0.22f, 0.045f, CurbWhite, -1, 6);
            BuildRibbon(track, root, TrackSpline.HalfWidth - 0.45f, 0.22f, 0.045f, CurbWhite, -1, 6);
            BuildCenterDashes(track, root);
            BuildStartLine(track, root);
            BuildStartArea(track, root);
            BuildTrackside(track, root);
            BuildApexMarkers(track, root);
            BuildDecor(track, root);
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
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            var mat = new Material(Visuals.StdShader);
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(46f, 46f);
            mat.SetFloat("_Glossiness", 0.08f);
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
        static Texture2D SpeckleTexture(int seed, float dark, float light)
        {
            var tex = new Texture2D(128, 128);
            var rng = new System.Random(seed);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float n = (float)rng.NextDouble();
                    float v = n > 0.94f ? light : n < 0.10f ? dark
                        : 0.97f + (float)rng.NextDouble() * 0.05f;
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            return tex;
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
            var go = new GameObject(parity >= 0 ? "Bordas" : "Pista");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Visuals.StdShader);
            mat.color = color;
            if (tex != null) mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", tex != null ? 0.18f : 0.28f);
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
            renderer.sharedMaterial = Visuals.Mat(new Color(0.98f, 0.94f, 0.80f));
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

        // Letras 3x5 de bloquinhos para a faixa de largada, nas duas
        // faces. Sem TextMesh/fonte: geometria pura, combinada depois.
        static void BuildBannerLetters(Transform root, Vector3 p, Vector3 tan, Vector3 right)
        {
            var glyphs = new Dictionary<char, string[]>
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
            const string text = "KART DA FAMILIA";
            const float px = 0.17f;          // tamanho do bloquinho
            const float pitch = px * 4f;     // letra 3 + 1 de respiro
            float totalW = pitch * text.Length - px;
            var ink = new Color(0.10f, 0.20f, 0.34f);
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

        static void BuildStartLine(TrackSpline track, Transform root)
        {
            var tex = new Texture2D(64, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 64; xx++)
                    tex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            tex.Apply();
            tex.anisoLevel = 4;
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
            var gold = new Color(0.98f, 0.78f, 0.20f);
            for (int s = -1; s <= 1; s += 2)
            {
                var strip = Visuals.Box("FileteLargada", root,
                    p + tan * (s * 2.05f) + Vector3.up * 0.055f,
                    new Vector3(TrackSpline.HalfWidth * 2f, 0.05f, 0.38f), gold);
                strip.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                Visuals.NoShadow(strip);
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
                portalCylinders.Add(Visuals.Cylinder("PlintoPoste", root, basePos + Vector3.up * 0.32f,
                    new Vector3(1.7f, 0.32f, 1.7f), new Color(0.84f, 0.80f, 0.74f)));
                portalCylinders.Add(Visuals.Cylinder("AnelPlinto", root, basePos + Vector3.up * 0.72f,
                    new Vector3(1.15f, 0.14f, 1.15f), new Color(0.98f, 0.78f, 0.20f)));
                for (int seg = 0; seg < 5; seg++)
                    portalCylinders.Add(Visuals.Cylinder("Poste", root, basePos + Vector3.up * (0.8f + seg * 1.55f),
                        new Vector3(0.55f, 0.78f, 0.55f),
                        seg % 2 == 0 ? CurbRed : CurbWhite));
                portalBalls.Add(Visuals.WithMaterial(Visuals.Sphere("BolaPoste", root, basePos + Vector3.up * 8.3f,
                    Vector3.one * 1.15f, new Color(0.98f, 0.78f, 0.20f)),
                    Visuals.Glossy(new Color(0.98f, 0.78f, 0.20f))));
            }
            Visuals.CombineStatic(root, "PostesPortal", portalCylinders, true, true);
            Visuals.CombineStatic(root, "BolasPortal", portalBalls, true, true);
            var bannerTex = new Texture2D(128, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 128; xx++)
                    bannerTex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            bannerTex.Apply();
            bannerTex.anisoLevel = 4;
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
            // tremulando para a frente da corrida
            for (int s = -1; s <= 1; s += 2)
            {
                var trim = Visuals.Box("MolduraFaixa", root,
                    p + Vector3.up * (7.6f + s * 0.82f),
                    new Vector3(postLat * 2f + 0.5f, 0.20f, 0.48f),
                    new Color(0.98f, 0.78f, 0.20f));
                trim.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                var sideFlag = Visuals.Box("BandeiraPoste", root,
                    p + right * s * postLat + tan * 1.25f + Vector3.up * 7.35f,
                    new Vector3(0.09f, 1.55f, 2.4f), Color.white);
                sideFlag.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                sideFlag.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;
                Visuals.NoShadow(sideFlag);
            }

            var flagColors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.98f, 0.78f, 0.20f),
                new Color(0.30f, 0.75f, 0.95f), new Color(0.45f, 0.85f, 0.40f),
                new Color(0.95f, 0.50f, 0.80f),
            };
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
                portalFlags.Add(flag);
            }
            Visuals.CombineStatic(root, "BandeirinhasPortal", portalFlags, false, true);
            // Cordao de luzinhas quentes sob a faixa: festa de quintal,
            // fundido num renderer so
            var bulbMat = Visuals.Emissive(new Color(1f, 0.80f, 0.42f), 1.25f);
            var bulbs = new List<GameObject>();
            for (int i = 0; i < 15; i++)
            {
                float t = i / 14f;
                float lat = Mathf.Lerp(-postLat + 0.4f, postLat - 0.4f, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.55f;
                var bulb = Visuals.Sphere("LuzinhaPortal", root,
                    p + right * lat + tan * 0.45f + Vector3.up * (6.62f - sag),
                    Vector3.one * 0.30f, Color.white);
                bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;
                bulbs.Add(bulb);
            }
            Visuals.CombineStatic(root, "LuzinhasPortal", bulbs, false, false);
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
                        new Vector3(2.7f, 0.04f, 3.9f), new Color(0.98f, 0.95f, 0.86f)));
                    slotBoxes.Add(Visuals.Box("MioloVaga", slot, Vector3.up * 0.06f,
                        new Vector3(2.25f, 0.04f, 3.45f), new Color(0.30f, 0.32f, 0.42f)));
                }
            Visuals.CombineStatic(root, "VagasGrade", slotBoxes, false, true);
        }

        static void BuildGrandstand(TrackSpline track, Transform root)
        {
            // Arquibancada no miolo (lateral negativa), de frente para a
            // grade: e o que a camera ve atras dos karts na largada/menu.
            // Grupo: +Z ao longo da pista, +X em direcao a pista.
            var stand = TrackGroup(track, root, "Arquibancada", -10f, -16.5f);
            Color wood = new Color(0.72f, 0.50f, 0.30f);
            Color cream = new Color(0.99f, 0.95f, 0.86f);
            var standBoxes = new List<GameObject>();
            var standPosts = new List<GameObject>();
            standBoxes.Add(Visuals.Box("BaseArquibancada", stand, new Vector3(-1.8f, 0.35f, 0f),
                new Vector3(7.6f, 0.7f, 36f), new Color(0.84f, 0.80f, 0.74f)));
            for (int tier = 0; tier < 3; tier++)
                standBoxes.Add(Visuals.Box("DegrauArquibancada", stand,
                    new Vector3(0.9f - tier * 1.9f, 0.95f + tier * 1.05f, 0f),
                    new Vector3(2.0f, 0.5f, 34f), tier % 2 == 0 ? wood : cream));
            standBoxes.Add(Visuals.Box("FundoArquibancada", stand, new Vector3(-4.6f, 2.6f, 0f),
                new Vector3(0.5f, 5.2f, 36f), new Color(0.95f, 0.88f, 0.78f)));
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
            // Gradezinha da frente com bandeirolas
            standBoxes.Add(Visuals.Box("GradeArquibancada", stand, new Vector3(2.1f, 1.35f, 0f),
                new Vector3(0.16f, 0.16f, 34f), cream));
            Visuals.CombineStatic(root, "EstruturaArquibancada", standBoxes, true, true);
            Visuals.CombineStatic(root, "PostesArquibancada", standPosts, true, true);
            // Bandeiras nos cantos do telhado: a arquibancada vira marco
            // da reta de largada vista de qualquer ponto da volta
            for (int e = -1; e <= 1; e += 2)
            {
                Visuals.Cylinder("MastroArquibancada", stand,
                    new Vector3(-4.2f, 7.6f, e * 16.8f),
                    new Vector3(0.18f, 1.7f, 0.18f), wood);
                var cornerFlag = Visuals.Cone("BandeiraArquibancada", stand,
                    new Vector3(-4.2f, 8.85f, e * 16.8f + 0.85f),
                    0.55f, 1.9f,
                    e < 0 ? new Color(0.95f, 0.35f, 0.40f) : new Color(0.30f, 0.75f, 0.95f), 4);
                cornerFlag.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cornerFlag.transform.localScale = new Vector3(0.22f, 1f, 1f);
                Visuals.NoShadow(cornerFlag, true);
            }
            var flagColors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.98f, 0.78f, 0.20f),
                new Color(0.30f, 0.75f, 0.95f), new Color(0.45f, 0.85f, 0.40f),
                new Color(0.95f, 0.50f, 0.80f), new Color(0.75f, 0.45f, 0.95f),
            };
            var standFlags = new List<GameObject>();
            for (int i = 0; i < 12; i++)
            {
                var flag = Visuals.Cone("BandeirolaArquibancada", stand,
                    new Vector3(2.1f, 0.85f, -15.4f + i * 2.8f),
                    0.42f, 0.95f, flagColors[i % flagColors.Length], 4);
                flag.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                flag.transform.localScale = new Vector3(0.25f, 1f, 1f);
                standFlags.Add(flag);
            }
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
        }

        static void BuildPodium(TrackSpline track, Transform root)
        {
            // Podio pos-linha no miolo, com trofeu dourado esperando
            var podium = TrackGroup(track, root, "Podio", 17f, -13.5f);
            Color cream = new Color(0.99f, 0.95f, 0.86f);
            Visuals.Box("Podio1", podium, new Vector3(0f, 0.55f, 0f),
                new Vector3(2.0f, 1.1f, 2.0f), cream);
            Visuals.Box("Podio2", podium, new Vector3(0f, 0.38f, -2.1f),
                new Vector3(2.0f, 0.76f, 2.0f), new Color(0.80f, 0.82f, 0.88f));
            Visuals.Box("Podio3", podium, new Vector3(0f, 0.26f, 2.1f),
                new Vector3(2.0f, 0.52f, 2.0f), new Color(0.92f, 0.66f, 0.42f));
            var gold = Visuals.Glossy(new Color(0.98f, 0.78f, 0.20f));
            Visuals.WithMaterial(Visuals.Cylinder("PeTrofeu", podium, new Vector3(0f, 1.28f, 0f),
                new Vector3(0.42f, 0.18f, 0.42f), new Color(0.98f, 0.78f, 0.20f)), gold);
            Visuals.WithMaterial(Visuals.Cylinder("TacaTrofeu", podium, new Vector3(0f, 1.78f, 0f),
                new Vector3(0.78f, 0.42f, 0.78f), new Color(0.98f, 0.78f, 0.20f)), gold);
            for (int s = -1; s <= 1; s += 2)
                Visuals.WithMaterial(Visuals.Sphere("AlcaTrofeu", podium,
                    new Vector3(0f, 1.82f, s * 0.52f), Vector3.one * 0.30f,
                    new Color(0.98f, 0.78f, 0.20f)), gold);
        }

        static void BuildBunting(TrackSpline track, Transform root)
        {
            // Cordas de bandeirolas dos postes do portal ate mastros a
            // frente, dos dois lados da reta: tunel de festa na largada
            var flagColors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.98f, 0.78f, 0.20f),
                new Color(0.30f, 0.75f, 0.95f), new Color(0.45f, 0.85f, 0.40f),
                new Color(0.95f, 0.50f, 0.80f),
            };
            float lat = TrackSpline.HalfWidth + 1.6f;
            var buntingFlags = new List<GameObject>();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 from = track.PointAtDistance(0f, s * lat) + Vector3.up * 7.9f;
                Vector3 poleBase = track.PointAtDistance(26f, s * lat);
                Visuals.Cylinder("MastroBandeirolas", root, poleBase + Vector3.up * 3.1f,
                    new Vector3(0.30f, 3.1f, 0.30f), new Color(0.55f, 0.36f, 0.20f));
                Visuals.Sphere("BolaMastro", root, poleBase + Vector3.up * 6.45f,
                    Vector3.one * 0.62f, new Color(0.98f, 0.78f, 0.20f));
                Vector3 to = poleBase + Vector3.up * 6.2f;
                Vector3 tan = track.TangentAtDistance(13f);
                for (int i = 1; i <= 9; i++)
                {
                    float t = i / 10f;
                    Vector3 p = Vector3.Lerp(from, to, t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * 1.15f;
                    var flag = Visuals.Cone("Bandeirola", root, p - Vector3.up * 0.45f,
                        0.40f, 0.90f, flagColors[i % flagColors.Length], 4);
                    flag.transform.rotation = Quaternion.LookRotation(tan, Vector3.up)
                        * Quaternion.Euler(180f, 0f, 0f);
                    flag.transform.localScale = new Vector3(1f, 1f, 0.25f);
                    buntingFlags.Add(flag);
                }
            }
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
            var colors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.30f, 0.75f, 0.95f),
                new Color(0.98f, 0.78f, 0.20f),
            };
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                var offset = new Vector3(Mathf.Cos(a) * 0.55f, 3.1f + i * 0.45f, Mathf.Sin(a) * 0.55f);
                var balloon = Visuals.Sphere("Balao", cluster.transform, offset,
                    new Vector3(0.95f, 1.15f, 0.95f), colors[i]);
                balloon.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Glossy(colors[i]);
                Visuals.NoShadow(balloon, true);
                var cord = Visuals.Cylinder("CordaBalao", cluster.transform,
                    offset + Vector3.down * 1.55f, new Vector3(0.035f, 1.05f, 0.035f),
                    new Color(0.40f, 0.34f, 0.28f));
                Visuals.NoShadow(cord, true);
            }
            Visuals.Cylinder("PesoBaloes", cluster.transform, Vector3.up * 0.28f,
                new Vector3(0.85f, 0.28f, 0.85f), new Color(0.84f, 0.80f, 0.74f));
        }

        static void BuildTireStack(TrackSpline track, Transform root, float d, float lat,
            List<GameObject> bodies, List<GameObject> trim)
        {
            var stack = TrackGroup(track, root, "PilhaPneus", d, lat);
            var dark = new Color(0.18f, 0.18f, 0.22f);
            bodies.Add(Visuals.Cylinder("Pneus", stack, Vector3.up * 0.78f,
                new Vector3(1.65f, 0.78f, 1.65f), dark));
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
            BuildLamps(track, root);
            BuildChevronSigns(track, root);
            BuildHedges(track, root);
            BuildFlowerBeds(track, root);
            BuildHayBales(track, root);
            BuildPond(root);
            BuildWindmill(root);
        }

        static void BuildLamps(TrackSpline track, Transform root)
        {
            // Lampadas de pracinha com globo aceso, alternando os lados
            var poleColor = new Color(0.16f, 0.38f, 0.36f);
            var glow = Visuals.Emissive(new Color(1f, 0.83f, 0.46f), 1.12f);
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
            posts.Add(Visuals.Cylinder("PostePlaca", sign, Vector3.up * 0.95f,
                new Vector3(0.26f, 0.95f, 0.26f), new Color(0.55f, 0.36f, 0.20f)));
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
                hedges.Add(Visuals.Capsule("CercaViva", hedge, Vector3.up * 0.68f,
                    new Vector3(1.25f, 2.7f, 1.25f), g, new Vector3(90f, 0f, 0f)));
            }
        }

        static void BuildFlowerBeds(TrackSpline track, Transform root)
        {
            // Canteiros caprichados perto da pista: terra fofa + flores
            var flowerColors = new[]
            {
                new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
                new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
                new Color(0.99f, 0.72f, 0.85f),
            };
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
                for (int f = 0; f < 5; f++)
                {
                    float z = -1.7f + f * 0.85f;
                    float x = (f % 2 == 0 ? -0.45f : 0.45f);
                    bedFlowers.Add(Visuals.Sphere("FlorCanteiro", bed,
                        new Vector3(x, 0.62f, z), new Vector3(0.46f, 0.36f, 0.46f),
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
            Visuals.NoShadow(rim);
            var water = Visuals.Cylinder("AguaLago", pond.transform, Vector3.up * 0.14f,
                new Vector3(22f, 0.08f, 14.5f), new Color(0.25f, 0.65f, 0.95f));
            var waterMat = new Material(Visuals.StdShader);
            waterMat.color = new Color(0.25f, 0.65f, 0.95f);
            waterMat.mainTexture = SpeckleTexture(41, 0.88f, 1.45f);
            waterMat.mainTextureScale = new Vector2(6f, 6f);
            waterMat.SetFloat("_Glossiness", 0.92f);
            waterMat.SetFloat("_Metallic", 0.05f);
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            Visuals.NoShadow(water);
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
            Visuals.CombineStatic(root, "VitoriasRegias", padList, false, true);
            var lotus = Visuals.Sphere("FlorLago", pond.transform,
                new Vector3(5.5f, 0.48f, -3f), new Vector3(0.5f, 0.42f, 0.5f),
                new Color(0.98f, 0.62f, 0.80f));
            Visuals.NoShadow(lotus, true);
            // Patinho de borracha morando no lago
            var duck = new GameObject("Patinho");
            duck.transform.SetParent(pond.transform, false);
            duck.transform.localPosition = new Vector3(3.2f, 0.30f, 0.8f);
            duck.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            var duckAnimator = duck.AddComponent<DioramaAnimator>();
            duckAnimator.BobAmplitude = 0.07f;
            duckAnimator.BobSpeed = 1.6f;
            var duckYellow = new Color(0.99f, 0.85f, 0.25f);
            Visuals.Sphere("CorpoPato", duck.transform, Vector3.zero,
                new Vector3(0.95f, 0.75f, 1.25f), duckYellow);
            Visuals.Sphere("CabecaPato", duck.transform, new Vector3(0f, 0.62f, 0.45f),
                Vector3.one * 0.62f, duckYellow);
            Visuals.Cone("BicoPato", duck.transform, new Vector3(0f, 0.55f, 0.92f),
                0.20f, 0.45f, new Color(0.98f, 0.55f, 0.16f), 8)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Patinho filhote seguindo a mae, balancando fora de fase
            var duckling = new GameObject("PatinhoFilhote");
            duckling.transform.SetParent(pond.transform, false);
            duckling.transform.localPosition = new Vector3(1.55f, 0.26f, -0.55f);
            duckling.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            var ducklingAnimator = duckling.AddComponent<DioramaAnimator>();
            ducklingAnimator.BobAmplitude = 0.06f;
            ducklingAnimator.BobSpeed = 2.1f;
            Visuals.Sphere("CorpoFilhote", duckling.transform, Vector3.zero,
                new Vector3(0.55f, 0.45f, 0.72f), duckYellow);
            Visuals.Sphere("CabecaFilhote", duckling.transform, new Vector3(0f, 0.38f, 0.28f),
                Vector3.one * 0.38f, duckYellow);
            Visuals.Cone("BicoFilhote", duckling.transform, new Vector3(0f, 0.34f, 0.56f),
                0.12f, 0.28f, new Color(0.98f, 0.55f, 0.16f), 8)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Trapichezinho de madeira na margem sul, para pescar de mentira
            var dockWood = new Color(0.66f, 0.46f, 0.28f);
            for (int i = 0; i < 3; i++)
                Visuals.Box("TabuaTrapiche", pond.transform,
                    new Vector3(-5.5f, 0.42f, 6.6f - i * 1.15f),
                    new Vector3(2.6f, 0.16f, 1.0f), dockWood);
            for (int s = -1; s <= 1; s += 2)
                Visuals.Cylinder("EstacaTrapiche", pond.transform,
                    new Vector3(-5.5f + s * 1.05f, 0.10f, 4.6f),
                    new Vector3(0.28f, 0.55f, 0.28f), dockWood);
            // Juncos na margem
            var reeds = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f;
                reeds.Add(Visuals.Cone("Junco", pond.transform,
                    new Vector3(Mathf.Cos(a) * 11.6f, 0.85f, Mathf.Sin(a) * 7.6f),
                    0.22f, 1.9f, new Color(0.30f, 0.70f, 0.34f), 6));
            }
            Visuals.CombineStatic(root, "JuncosLago", reeds, false, true);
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
            // Pedrinhas da margem
            var rockColor = new Color(0.72f, 0.74f, 0.78f);
            Visuals.Sphere("PedraLago", pond.transform, new Vector3(-11f, 0.35f, 4.5f),
                new Vector3(2.2f, 1.1f, 1.7f), rockColor);
            Visuals.Sphere("PedraLago", pond.transform, new Vector3(10.5f, 0.28f, -4.8f),
                new Vector3(1.7f, 0.9f, 1.4f), rockColor);
        }

        static void BuildWindmill(Transform root)
        {
            // Moinho de brinquedo no miolo: marco visivel de quase toda a
            // volta, com pas girando devagar (so visual)
            var mill = new GameObject("Moinho");
            mill.transform.SetParent(root, false);
            mill.transform.position = new Vector3(-26f, 0f, -36f);
            Color cream = new Color(0.99f, 0.94f, 0.82f);
            Visuals.Cylinder("TorreMoinho", mill.transform, Vector3.up * 5.2f,
                new Vector3(6.4f, 5.2f, 6.4f), cream);
            Visuals.Cylinder("FaixaMoinho", mill.transform, Vector3.up * 2.2f,
                new Vector3(6.7f, 0.45f, 6.7f), CurbRed);
            var roof = Visuals.Cone("TelhadoMoinho", mill.transform, Vector3.up * 12.1f,
                4.6f, 3.6f, new Color(0.90f, 0.36f, 0.26f), 12);
            roof.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.90f, 0.36f, 0.26f));
            Visuals.Box("PortaMoinho", mill.transform, new Vector3(0f, 1.7f, -3.25f),
                new Vector3(1.7f, 3.4f, 0.25f), new Color(0.55f, 0.36f, 0.20f));
            var window = Visuals.Box("JanelaMoinho", mill.transform, new Vector3(0f, 7.6f, -3.22f),
                new Vector3(1.3f, 1.3f, 0.18f), new Color(1f, 0.85f, 0.5f));
            window.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(1f, 0.80f, 0.42f), 1.08f);
            Visuals.NoShadow(window, true);
            // Pas viradas para a reta da largada (sul, -Z)
            var blades = new GameObject("PasMoinho");
            blades.transform.SetParent(mill.transform, false);
            blades.transform.localPosition = new Vector3(0f, 10.4f, -3.9f);
            blades.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var animator = blades.AddComponent<DioramaAnimator>();
            animator.SpinAxis = Vector3.forward;
            animator.SpinSpeed = 14f;
            Visuals.Sphere("MioloMoinho", blades.transform, Vector3.zero,
                Vector3.one * 0.95f, new Color(0.98f, 0.78f, 0.20f));
            var bladeBoxes = new List<GameObject>();
            for (int i = 0; i < 4; i++)
            {
                var bladePivot = new GameObject("PaMoinho");
                bladePivot.transform.SetParent(blades.transform, false);
                bladePivot.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                bladeBoxes.Add(Visuals.Box("Pa", bladePivot.transform, new Vector3(0f, 3.1f, 0f),
                    new Vector3(1.15f, 5.4f, 0.14f), cream));
                bladeBoxes.Add(Visuals.Box("PontaPa", bladePivot.transform, new Vector3(0f, 5.55f, 0f),
                    new Vector3(1.3f, 0.75f, 0.16f), CurbRed));
            }
            // Pas fundidas no pivo que gira: 8 caixas viram 2 malhas
            Visuals.CombineStatic(blades.transform, "PasMoinho", bladeBoxes, true, true);
            // Anel de tulipas e caminho de pedras na base: o moinho ganha
            // quintal proprio, nao so uma torre plantada na grama
            var tulipColors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.98f, 0.78f, 0.20f),
                new Color(0.95f, 0.50f, 0.80f), new Color(0.98f, 0.97f, 0.95f),
            };
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.2f;
                var tulip = Visuals.Cone("TulipaMoinho", mill.transform,
                    new Vector3(Mathf.Cos(a) * 4.6f, 0.55f, Mathf.Sin(a) * 4.6f),
                    0.34f, 1.1f, tulipColors[i % tulipColors.Length], 8);
                Visuals.NoShadow(tulip, true);
            }
            for (int i = 0; i < 3; i++)
            {
                var stone = Visuals.Cylinder("PedraMoinho", mill.transform,
                    new Vector3((i % 2 == 0 ? -0.45f : 0.45f), 0.10f, -4.6f - i * 1.7f),
                    new Vector3(1.6f, 0.10f, 1.3f), new Color(0.88f, 0.84f, 0.78f));
                Visuals.NoShadow(stone);
            }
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
                trunks.Add(Visuals.Cylinder("Tronco", tree.transform,
                    new Vector3(0f, 1.35f * s, 0f),
                    new Vector3(0.62f * s, 1.35f * s, 0.62f * s), Trunk));

                double roll = rng.NextDouble();
                if (roll < 0.22f)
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

                Color[] palette;
                if (roll < 0.34f)
                    palette = new[] { new Color(0.98f, 0.62f, 0.78f), new Color(0.99f, 0.74f, 0.86f), new Color(0.95f, 0.50f, 0.70f) };
                else if (roll < 0.41f)
                    palette = new[] { new Color(0.98f, 0.80f, 0.30f), new Color(0.99f, 0.88f, 0.45f), new Color(0.95f, 0.68f, 0.22f) };
                else
                    palette = CanopyGreens;

                // Cachos: esfera grande no topo deslocada (brilho) + tres ao redor
                canopyCast.Add(Visuals.Sphere("Copa", tree.transform, new Vector3(0.45f, 4.55f, 0.3f) * s,
                    new Vector3(3.5f, 3.25f, 3.5f) * s, palette[rng.Next(palette.Length)]));
                for (int k = 0; k < 3; k++)
                {
                    float a = k / 3f * Mathf.PI * 2f + (float)rng.NextDouble();
                    var offset = new Vector3(Mathf.Cos(a) * 1.35f, 3.35f, Mathf.Sin(a) * 1.35f) * s;
                    var sideCanopy = Visuals.Sphere("CopaLado", tree.transform, offset,
                        new Vector3(2.5f, 2.3f, 2.5f) * s, palette[rng.Next(palette.Length)]);
                    if (k == 0) canopyCast.Add(sideCanopy); else canopyNoCast.Add(sideCanopy);
                }
            }
            // Floresta inteira fundida por material: ~5 renderizadores
            // por arvore viram um punhado no total, sombra incluida
            Visuals.CombineStatic(root, "Troncos", trunks, false, true);
            Visuals.CombineStatic(root, "CopasPinheiros", pineCast, true, true);
            Visuals.CombineStatic(root, "CopasPinheirosTopo", pineNoCast, false, true);
            Visuals.CombineStatic(root, "CopasArvores", canopyCast, true, true);
            Visuals.CombineStatic(root, "CopasArvoresLado", canopyNoCast, false, true);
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
                bushBodies.Add(Visuals.Sphere("Arbusto", root, p + Vector3.up * 0.55f * s,
                    new Vector3(1.7f, 1.25f, 1.7f) * s, g));
                bushTops.Add(Visuals.Sphere("ArbustoTopo", root, p + new Vector3(0.45f, 1.05f, 0.2f) * s,
                    new Vector3(1.15f, 0.9f, 1.15f) * s, CanopyGreens[rng.Next(CanopyGreens.Length)]));
            }
            Visuals.CombineStatic(root, "Arbustos", bushBodies, true, true);
            Visuals.CombineStatic(root, "ArbustosTopo", bushTops, false, true);

            // Florzinhas coloridas e tufos de grama espalhados, concentrados
            // perto da pista onde a camera enxerga; sem sombra projetada
            var flowerColors = new[]
            {
                new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
                new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
                new Color(0.99f, 0.72f, 0.85f),
            };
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
                flowerList.Add(Visuals.Sphere("Flor", root, p + Vector3.up * 0.36f,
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
            var rockColor = new Color(0.72f, 0.74f, 0.78f);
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
            BuildHouse(root, new Vector3(-6f, 0f, -6f), 18f, 1.0f,
                new Color(0.99f, 0.93f, 0.80f), new Color(0.90f, 0.36f, 0.26f), true);
            BuildHouse(root, new Vector3(34f, 0f, 26f), -32f, 0.72f,
                new Color(0.98f, 0.88f, 0.86f), new Color(0.30f, 0.62f, 0.92f), false);
            BuildHouse(root, new Vector3(-40f, 0f, 34f), 55f, 0.66f,
                new Color(0.90f, 0.96f, 0.88f), new Color(0.35f, 0.72f, 0.45f), false);
            BuildHouse(root, new Vector3(18f, 0f, -52f), 140f, 0.78f,
                new Color(0.96f, 0.90f, 0.98f), new Color(0.62f, 0.42f, 0.90f), false);
            BuildHouse(root, new Vector3(-58f, 0f, -38f), 95f, 0.6f,
                new Color(0.99f, 0.95f, 0.84f), new Color(0.97f, 0.62f, 0.25f), false);
        }

        static void BuildHouse(Transform root, Vector3 pos, float yaw, float s,
            Color walls, Color roofColor, bool detailed)
        {
            var house = new GameObject("Casa");
            house.transform.SetParent(root, false);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            house.transform.localScale = Vector3.one * s;

            Color trim = new Color(0.99f, 0.98f, 0.95f);
            Color wood = new Color(0.55f, 0.36f, 0.20f);
            var houseCorners = new List<GameObject>();
            var houseTrimBoxes = new List<GameObject>();
            var houseCrossBoxes = new List<GameObject>();
            var houseStones = new List<GameObject>();
            var housePicketTips = new List<GameObject>();
            var houseWinFlowers = new List<GameObject>();
            // Base de pedra e paredes creme com cantos arredondados (esferas)
            Visuals.Box("Base", house.transform, new Vector3(0f, 0.35f, 0f),
                new Vector3(14.6f, 0.7f, 11.6f), new Color(0.78f, 0.74f, 0.70f));
            Visuals.Box("Paredes", house.transform, new Vector3(0f, 3.4f, 0f),
                new Vector3(14f, 6f, 11f), walls);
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
            roof.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Glossy(roofColor);
            Visuals.Sphere("TopoTelhado", house.transform, new Vector3(0f, 11.6f, 0f),
                Vector3.one * 0.85f, trim);
            // Chamine com fumacinha fofa
            Visuals.Box("Chamine", house.transform, new Vector3(4.2f, 9.3f, -2f),
                new Vector3(1.5f, 3.2f, 1.5f), new Color(0.82f, 0.55f, 0.48f));
            var smoke1 = Visuals.Sphere("Fumaca", house.transform, new Vector3(4.2f, 11.6f, -2f),
                new Vector3(1.5f, 1.1f, 1.5f), new Color(0.98f, 0.98f, 1f));
            Visuals.NoShadow(smoke1, true);
            var smoke2 = Visuals.Sphere("Fumaca2", house.transform, new Vector3(4.9f, 12.6f, -2f),
                new Vector3(1.9f, 1.3f, 1.9f), new Color(0.98f, 0.98f, 1f));
            Visuals.NoShadow(smoke2, true);
            var smokeAnimator = smoke2.AddComponent<DioramaAnimator>();
            smokeAnimator.BobAmplitude = 0.22f;
            smokeAnimator.BobSpeed = 0.55f;
            // Porta em arco com macaneta dourada e degrau
            Visuals.Box("Porta", house.transform, new Vector3(0f, 2f, 5.55f),
                new Vector3(2f, 4f, 0.25f), wood);
            Visuals.Sphere("ArcoPorta", house.transform, new Vector3(0f, 4f, 5.55f),
                new Vector3(2f, 1.1f, 0.25f), wood);
            Visuals.Sphere("Macaneta", house.transform, new Vector3(0.65f, 2f, 5.8f),
                Vector3.one * 0.28f, new Color(0.98f, 0.80f, 0.25f));
            Visuals.Box("Degrau", house.transform, new Vector3(0f, 0.25f, 6.4f),
                new Vector3(3.2f, 0.5f, 1.6f), new Color(0.85f, 0.80f, 0.74f));
            // Janelas acesas com moldura, cruzeta e floreira
            var windowGlow = Visuals.Emissive(new Color(1f, 0.80f, 0.42f), 1.08f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                houseTrimBoxes.Add(Visuals.Box("MolduraJanela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.55f),
                    new Vector3(2.7f, 2.7f, 0.22f), trim));
                var glass = Visuals.Box("Janela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.68f),
                    new Vector3(2.3f, 2.3f, 0.14f), new Color(1f, 0.85f, 0.5f));
                glass.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
                Visuals.NoShadow(glass, true);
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
            Visuals.NoShadow(attic, true);
            // Caminho de pedras e cerquinha branca na frente
            int stones = detailed ? 4 : 2;
            for (int i = 0; i < stones; i++)
                houseStones.Add(Visuals.Cylinder("PedraCaminho", house.transform,
                    new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 0.12f, 8.2f + i * 1.9f),
                    new Vector3(1.7f, 0.12f, 1.4f), new Color(0.88f, 0.84f, 0.78f)));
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
            // Acabamento da casinha fundido por material, na escala dela
            Visuals.CombineStatic(house.transform, "CantosCasa", houseCorners, true, true);
            Visuals.CombineStatic(house.transform, "AcabamentoCasa", houseTrimBoxes, false, true);
            Visuals.CombineStatic(house.transform, "CruzetasCasa", houseCrossBoxes, false, true);
            Visuals.CombineStatic(house.transform, "PedrasCasa", houseStones, false, true);
            Visuals.CombineStatic(house.transform, "PontasCercaCasa", housePicketTips, false, true);
            Visuals.CombineStatic(house.transform, "FloresJanelaCasa", houseWinFlowers, false, true);
            if (detailed) BuildFamilyYard(house.transform);
        }

        /// <summary>
        /// Quintal da casa da familia: varal com roupas coloridas, casinha
        /// de gato, horta, mesinha com guarda-sol, vasinhos de planta e o
        /// copinho azul de agua esperando na porta.
        /// </summary>
        static void BuildFamilyYard(Transform house)
        {
            Color wood = new Color(0.55f, 0.36f, 0.20f);
            // Varal no quintal lateral
            for (int s = -1; s <= 1; s += 2)
                Visuals.Cylinder("PosteVaral", house, new Vector3(-11.5f, 1.9f, s * 4.2f),
                    new Vector3(0.26f, 1.9f, 0.26f), wood);
            var line = Visuals.Box("CordaVaral", house, new Vector3(-11.5f, 3.75f, 0f),
                new Vector3(0.05f, 0.05f, 8.6f), new Color(0.40f, 0.34f, 0.28f));
            Visuals.NoShadow(line, true);
            var clothColors = new[]
            {
                new Color(0.30f, 0.75f, 0.95f), new Color(0.98f, 0.95f, 0.90f),
                new Color(0.95f, 0.45f, 0.60f), new Color(0.45f, 0.85f, 0.40f),
            };
            for (int i = 0; i < 4; i++)
                Visuals.Box("RoupaVaral", house,
                    new Vector3(-11.5f, 2.95f, -3.1f + i * 2.05f),
                    new Vector3(0.08f, 1.55f, 1.45f), clothColors[i]);
            // Casinha de gato com telhadinho e almofada
            Visuals.Box("CasinhaGato", house, new Vector3(10.8f, 0.95f, 3.6f),
                new Vector3(2.6f, 1.9f, 2.6f), new Color(0.98f, 0.80f, 0.55f));
            var catRoof = Visuals.Cone("TelhadoCasinha", house, new Vector3(10.8f, 2.55f, 3.6f),
                2.35f, 1.5f, new Color(0.90f, 0.36f, 0.26f), 4);
            catRoof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var catDoor = Visuals.Box("PortinhaGato", house, new Vector3(10.8f, 0.80f, 4.95f),
                new Vector3(1.1f, 1.5f, 0.12f), new Color(0.25f, 0.18f, 0.14f));
            Visuals.NoShadow(catDoor, true);
            Visuals.Sphere("AlmofadaGato", house, new Vector3(10.8f, 0.28f, 6.1f),
                new Vector3(1.7f, 0.45f, 1.3f), new Color(0.95f, 0.50f, 0.70f));
            // Hortinha com fileiras verdinhas
            var yardSoil = new List<GameObject>();
            var yardCrops = new List<GameObject>();
            for (int row = 0; row < 2; row++)
            {
                yardSoil.Add(Visuals.Box("TerraHorta", house,
                    new Vector3(10.6f, 0.28f, -2.6f - row * 2.2f),
                    new Vector3(4.6f, 0.55f, 1.5f), new Color(0.45f, 0.32f, 0.20f)));
                for (int i = 0; i < 4; i++)
                    yardCrops.Add(Visuals.Sphere("VerduraHorta", house,
                        new Vector3(8.9f + i * 1.15f, 0.85f, -2.6f - row * 2.2f),
                        Vector3.one * 0.62f, CanopyGreens[(i + row) % CanopyGreens.Length]));
            }
            Visuals.CombineStatic(house, "TerraHorta", yardSoil, false, true);
            Visuals.CombineStatic(house, "VerdurasHorta", yardCrops, false, true);
            // Mesinha de piquenique com guarda-sol listrado
            Visuals.Box("MesaQuintal", house, new Vector3(-10.8f, 1.05f, 8.6f),
                new Vector3(3.4f, 0.22f, 1.9f), wood);
            for (int s = -1; s <= 1; s += 2)
                Visuals.Box("BancoQuintal", house, new Vector3(-10.8f, 0.62f, 8.6f + s * 1.55f),
                    new Vector3(3.4f, 0.18f, 0.55f), wood);
            Visuals.Cylinder("PosteGuardaSol", house, new Vector3(-10.8f, 2.5f, 8.6f),
                new Vector3(0.16f, 2.5f, 0.16f), wood);
            Visuals.Cone("GuardaSol", house, new Vector3(-10.8f, 5.15f, 8.6f),
                3.1f, 1.35f, new Color(0.95f, 0.50f, 0.70f), 10);
            // Vasinhos de planta na porta (agua sabor planta) e o copo azul
            for (int i = 0; i < 3; i++)
            {
                Visuals.Cylinder("Vasinho", house, new Vector3(-2.6f + i * 0.05f, 0.42f, 6.9f - i * 1.25f),
                    new Vector3(0.85f, 0.42f, 0.85f), new Color(0.85f, 0.45f, 0.28f));
                var plant = Visuals.Sphere("Plantinha", house,
                    new Vector3(-2.6f + i * 0.05f, 1.15f, 6.9f - i * 1.25f),
                    Vector3.one * 0.85f, CanopyGreens[i % CanopyGreens.Length]);
                Visuals.NoShadow(plant);
            }
            Visuals.Cylinder("CopoAzul", house, new Vector3(2.4f, 0.38f, 6.8f),
                new Vector3(0.72f, 0.38f, 0.72f), new Color(0.20f, 0.55f, 0.95f));
            var cupWater = Visuals.Cylinder("AguaCopo", house, new Vector3(2.4f, 0.78f, 6.8f),
                new Vector3(0.60f, 0.05f, 0.60f), new Color(0.55f, 0.85f, 0.98f));
            Visuals.NoShadow(cupWater, true);
            // Gatinho cinza sentado na porta, do lado do copo azul,
            // esperando a familia chegar (cinza frio, como o Guri)
            var porchGrey = new Color(0.55f, 0.57f, 0.60f);
            Visuals.Sphere("GatoPortaCorpo", house, new Vector3(3.55f, 0.55f, 6.7f),
                new Vector3(0.95f, 1.05f, 0.90f), porchGrey);
            Visuals.Sphere("GatoPortaCabeca", house, new Vector3(3.55f, 1.35f, 6.85f),
                new Vector3(0.78f, 0.70f, 0.72f), porchGrey);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Visuals.Cone("GatoPortaOrelha", house,
                    new Vector3(3.55f + s * 0.26f, 1.82f, 6.80f), 0.18f, 0.40f, porchGrey, 8);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, s * -10f);
            }
            Visuals.Capsule("GatoPortaRabo", house, new Vector3(4.15f, 0.30f, 6.35f),
                new Vector3(0.22f, 0.55f, 0.22f), porchGrey, new Vector3(78f, 0f, -24f));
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
                coneBodies.Add(Visuals.Cone("Cone", root, p + Vector3.up * 0.72f, 0.58f, 1.15f, orange, 12));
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
                    i % 2 == 0 ? new Color(0.34f, 0.66f, 0.36f) : new Color(0.40f, 0.72f, 0.38f)));
            }
            Visuals.CombineStatic(root, "Colinas", hills, false, false);
            // Montanhas em duas camadas pastel com neve macia
            var mountains = new List<GameObject>();
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 315f, 0f, Mathf.Sin(a) * 315f);
                mountains.Add(Visuals.Cone("MontanhaLonge", root, p + Vector3.up * 26f,
                    82f, 56f, new Color(0.55f, 0.68f, 0.88f), 8));
                mountains.Add(Visuals.Cone("Neve", root, p + Vector3.up * 44f,
                    30f, 20f, new Color(0.99f, 0.99f, 1f), 8));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.35f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 262f, 0f, Mathf.Sin(a) * 262f);
                mountains.Add(Visuals.Cone("Montanha", root, p + Vector3.up * 17f,
                    58f, 38f, new Color(0.42f, 0.62f, 0.72f), 8));
                mountains.Add(Visuals.Cone("Neve", root, p + Vector3.up * 30f,
                    20f, 13f, new Color(0.99f, 0.99f, 1f), 8));
            }
            Visuals.CombineStatic(root, "Montanhas", mountains, false, false);
        }

        static void BuildClouds(Transform root, System.Random rng)
        {
            // Nuvens fofas de algodao: cachos de esferas achatadas, bem brancas
            var cloudMat = Visuals.Emissive(new Color(1f, 1f, 1f), 0.32f);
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
            // Solzinho de maquete no ceu
            var sunBall = Visuals.Sphere("Solzinho", root, new Vector3(-190f, 150f, -260f),
                Vector3.one * 26f, new Color(1f, 0.88f, 0.45f));
            var sunRenderer = sunBall.GetComponent<MeshRenderer>();
            sunRenderer.sharedMaterial = Visuals.Emissive(new Color(1f, 0.85f, 0.40f), 1.1f);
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
                new Color(0.95f, 0.35f, 0.40f), new Color(0.30f, 0.75f, 0.95f),
                new Color(0.98f, 0.78f, 0.20f), new Color(0.45f, 0.85f, 0.40f),
                new Color(0.95f, 0.50f, 0.80f), new Color(0.75f, 0.45f, 0.95f),
            };
            var placed = new List<float>();
            var apexTotems = new List<GameObject>();
            var apexBands = new List<GameObject>();
            var apexBalls = new List<GameObject>();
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
            }
            Visuals.CombineStatic(root, "TotensApex", apexTotems, true, true);
            Visuals.CombineStatic(root, "FaixasApex", apexBands, false, true);
            Visuals.CombineStatic(root, "BolasApex", apexBalls, false, true);
        }

        /// <summary>
        /// Sombras de nuvem falsas: elipses macias e transparentes
        /// derivando devagar sobre grama e pista. Vendem o ceu de
        /// diorama sem custar quase nada (8 renderers, sem sombra real).
        /// </summary>
        static void BuildCloudShadows(Transform root)
        {
            var rng = new System.Random(2024);
            var mat = Visuals.Transparent(new Color(0.10f, 0.22f, 0.30f, 0.11f));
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
                    ringSpheres.Add(Visuals.Sphere("ArvoreFundo", root, p + Vector3.up * 6.5f * s,
                        new Vector3(15f, 13f, 15f) * s, tone));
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
                skyMat.SetColor("_TopColor", new Color(0.28f, 0.56f, 0.94f));
                skyMat.SetColor("_HorizonColor", new Color(0.84f, 0.91f, 0.98f));
                skyMat.SetColor("_BottomColor", new Color(0.60f, 0.76f, 0.60f));
                Vector3 sunDir = Quaternion.Euler(50f, -35f, 0f) * Vector3.back;
                skyMat.SetVector("_SunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                var domeRenderer = dome.GetComponent<MeshRenderer>();
                domeRenderer.sharedMaterial = skyMat;
                domeRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                domeRenderer.receiveShadows = false;
            }
            // Sol quente de tarde, um pouco mais alto: sombras macias de
            // diorama sem acne na pista plana nem estouro do pastel
            var sun = new GameObject("Sol");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.89f, 0.70f);
            light.intensity = 1.38f;
            light.shadows = LightShadows.Soft;
            // Sombra um tiquinho mais presente: assenta kart e arvore
            // na grama sem endurecer o pastel
            light.shadowStrength = 0.66f;
            light.shadowBias = 0.03f;
            light.shadowNormalBias = 0.45f;
            light.shadowNearPlane = 2f;

            // Luz ambiente de hemisferio: ceu azul, horizonte esverdeado,
            // chao quente — o banho de luz macio do remake. Intensidade
            // contida para a cor ficar pastel saturada, nao lavada.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.74f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.78f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.40f, 0.29f);
            // Ambiente um pouco mais contido e sol um pouco mais forte:
            // modelagem de brinquedo em vez de banho lavado
            RenderSettings.ambientIntensity = 0.96f;
            RenderSettings.reflectionIntensity = 0.50f;

            // Neblina azul-ceu leve e mais distante: profundidade de
            // maquete sem apagar montanhas e casinhas do fundo. Cor
            // perto do fundo da camera para o horizonte nao ter costura
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.76f, 0.87f, 0.97f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 175f;
            RenderSettings.fogEndDistance = 540f;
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
