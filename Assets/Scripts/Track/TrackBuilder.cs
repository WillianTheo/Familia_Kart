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
                new Color(0.90f, 0.80f, 0.58f), -1, 6);
            // Bordas vermelho/branco
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbRed, 0, 4);
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth + 1.1f, 0.015f, CurbWhite, 1, 4);
            // Asfalto azul-acinzentado macio
            BuildRibbon(track, root, 0f, TrackSpline.HalfWidth, 0.03f, Asphalt, -1, 6);
            // Linhas brancas das bordas do asfalto
            BuildRibbon(track, root, -(TrackSpline.HalfWidth - 0.45f), 0.22f, 0.045f, CurbWhite, -1, 6);
            BuildRibbon(track, root, TrackSpline.HalfWidth - 0.45f, 0.22f, 0.045f, CurbWhite, -1, 6);
            BuildCenterDashes(track, root);
            BuildStartLine(track, root);
            BuildStartArea(track, root);
            BuildTrackside(track, root);
            BuildDecor(track, root);
            BuildSky(root);
        }

        static void BuildGround(Transform root)
        {
            // Grama com xadrez de corte (dois verdes) e pontinhos de variacao
            var tex = new Texture2D(128, 128);
            var rng = new System.Random(7);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    bool check = ((x / 32) + (y / 32)) % 2 == 0;
                    Color c = check ? GrassA : GrassB;
                    float n = (float)rng.NextDouble();
                    if (n > 0.965f) c = new Color(0.48f, 0.82f, 0.36f);       // broto claro
                    else if (n < 0.02f) c = new Color(0.24f, 0.56f, 0.24f);    // sombra de grama
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            var mat = new Material(Shader.Find("Standard"));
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
            renderer.receiveShadow = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Fita ao longo da pista. centerOffset desloca o centro lateralmente;
        /// parity 0/1 alterna trechos (bordas), -1 desenha tudo.
        /// </summary>
        static void BuildRibbon(TrackSpline track, Transform root, float centerOffset,
            float halfWidth, float y, Color color, int parity, int segmentSamples)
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
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f));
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
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Glossiness", 0.28f);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.receiveShadow = true;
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
            renderer.receiveShadow = true;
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

        static void BuildStartLine(TrackSpline track, Transform root)
        {
            var tex = new Texture2D(64, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 64; xx++)
                    tex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            tex.Apply();
            tex.anisoLevel = 4;
            var mat = new Material(Shader.Find("Standard"));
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
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 basePos = p + right * s * postLat;
                // Plinto de pedra e anel dourado: poste de brinquedo bem acabado
                Visuals.Cylinder("PlintoPoste", root, basePos + Vector3.up * 0.32f,
                    new Vector3(1.7f, 0.32f, 1.7f), new Color(0.84f, 0.80f, 0.74f));
                Visuals.Cylinder("AnelPlinto", root, basePos + Vector3.up * 0.72f,
                    new Vector3(1.15f, 0.14f, 1.15f), new Color(0.98f, 0.78f, 0.20f));
                for (int seg = 0; seg < 5; seg++)
                    Visuals.Cylinder("Poste", root, basePos + Vector3.up * (0.8f + seg * 1.55f),
                        new Vector3(0.55f, 0.78f, 0.55f),
                        seg % 2 == 0 ? CurbRed : CurbWhite);
                Visuals.WithMaterial(Visuals.Sphere("BolaPoste", root, basePos + Vector3.up * 8.3f,
                    Vector3.one * 1.15f, new Color(0.98f, 0.78f, 0.20f)),
                    Visuals.Glossy(new Color(0.98f, 0.78f, 0.20f)));
            }
            var bannerTex = new Texture2D(128, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 128; xx++)
                    bannerTex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            bannerTex.Apply();
            bannerTex.anisoLevel = 4;
            var bannerMat = new Material(Shader.Find("Standard"));
            bannerMat.mainTexture = bannerTex;
            bannerMat.SetFloat("_Glossiness", 0.35f);
            var banner = Visuals.Box("Faixa", root, p + Vector3.up * 7.6f,
                new Vector3(postLat * 2f, 1.5f, 0.35f), Color.white);
            banner.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
            banner.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;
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
                Visuals.NoShadow(flag, true);
            }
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
            BuildTireStack(track, root, 20f, -(TrackSpline.HalfWidth + 3.6f));
            BuildTireStack(track, root, 20f, TrackSpline.HalfWidth + 3.6f);
            BuildTireStack(track, root, 40f, -(TrackSpline.HalfWidth + 3.6f));
            BuildTireStack(track, root, -38f, TrackSpline.HalfWidth + 3.6f);
        }

        static void BuildGridSlots(TrackSpline track, Transform root)
        {
            // Vagas pintadas exatamente onde a grade para (dist -8..-29,
            // lateral +-3.2, como no RaceManager): moldura creme + miolo
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 2; col++)
                {
                    float d = -8f - row * 7f;
                    float lat = col == 0 ? -3.2f : 3.2f;
                    var slot = TrackGroup(track, root, "VagaGrade", d, lat);
                    var frame = Visuals.Box("MolduraVaga", slot, Vector3.up * 0.045f,
                        new Vector3(2.7f, 0.04f, 3.9f), new Color(0.98f, 0.95f, 0.86f));
                    Visuals.NoShadow(frame);
                    var inner = Visuals.Box("MioloVaga", slot, Vector3.up * 0.06f,
                        new Vector3(2.25f, 0.04f, 3.45f), new Color(0.30f, 0.32f, 0.42f));
                    Visuals.NoShadow(inner);
                }
        }

        static void BuildGrandstand(TrackSpline track, Transform root)
        {
            // Arquibancada no miolo (lateral negativa), de frente para a
            // grade: e o que a camera ve atras dos karts na largada/menu.
            // Grupo: +Z ao longo da pista, +X em direcao a pista.
            var stand = TrackGroup(track, root, "Arquibancada", -10f, -16.5f);
            Color wood = new Color(0.72f, 0.50f, 0.30f);
            Color cream = new Color(0.99f, 0.95f, 0.86f);
            Visuals.Box("BaseArquibancada", stand, new Vector3(-1.8f, 0.35f, 0f),
                new Vector3(7.6f, 0.7f, 36f), new Color(0.84f, 0.80f, 0.74f));
            for (int tier = 0; tier < 3; tier++)
                Visuals.Box("DegrauArquibancada", stand,
                    new Vector3(0.9f - tier * 1.9f, 0.95f + tier * 1.05f, 0f),
                    new Vector3(2.0f, 0.5f, 34f), tier % 2 == 0 ? wood : cream);
            Visuals.Box("FundoArquibancada", stand, new Vector3(-4.6f, 2.6f, 0f),
                new Vector3(0.5f, 5.2f, 36f), new Color(0.95f, 0.88f, 0.78f));
            // Telhadinho listrado de feira sobre a torcida
            for (int i = 0; i < 6; i++)
            {
                var stripe = Visuals.Box("ListraTelhado", stand,
                    new Vector3(-1.7f, 6.15f, -15f + i * 6f),
                    new Vector3(8.6f, 0.28f, 6f),
                    i % 2 == 0 ? CurbRed : CurbWhite);
                stripe.transform.localRotation = Quaternion.Euler(0f, 0f, 9f);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2)
                    Visuals.Cylinder("PosteArquibancada", stand,
                        new Vector3(s < 0 ? -4.2f : 1.6f, 2.9f, e * 16.8f),
                        new Vector3(0.34f, 2.9f, 0.34f), wood);
            // Gradezinha da frente com bandeirolas
            Visuals.Box("GradeArquibancada", stand, new Vector3(2.1f, 1.35f, 0f),
                new Vector3(0.16f, 0.16f, 34f), cream);
            var flagColors = new[]
            {
                new Color(0.95f, 0.35f, 0.40f), new Color(0.98f, 0.78f, 0.20f),
                new Color(0.30f, 0.75f, 0.95f), new Color(0.45f, 0.85f, 0.40f),
                new Color(0.95f, 0.50f, 0.80f), new Color(0.75f, 0.45f, 0.95f),
            };
            for (int i = 0; i < 12; i++)
            {
                var flag = Visuals.Cone("BandeirolaArquibancada", stand,
                    new Vector3(2.1f, 0.85f, -15.4f + i * 2.8f),
                    0.42f, 0.95f, flagColors[i % flagColors.Length], 4);
                flag.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                flag.transform.localScale = new Vector3(0.25f, 1f, 1f);
                Visuals.NoShadow(flag, true);
            }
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
            for (int tier = 0; tier < 3; tier++)
                for (int i = 0; i < 14; i++)
                {
                    if (rng.NextDouble() < 0.12) continue; // lugarzinho vazio
                    float z = -15.6f + i * 2.4f + (float)rng.NextDouble() * 0.7f;
                    float s = 0.85f + (float)rng.NextDouble() * 0.35f;
                    var fan = Visuals.Capsule("Torcida", stand,
                        new Vector3(0.9f - tier * 1.9f, 1.75f + tier * 1.05f, z),
                        new Vector3(0.62f, 0.58f, 0.62f) * s,
                        crowdColors[rng.Next(crowdColors.Length)]);
                    Visuals.NoShadow(fan, true);
                }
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
                    Visuals.NoShadow(flag, true);
                }
            }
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

        static void BuildTireStack(TrackSpline track, Transform root, float d, float lat)
        {
            var stack = TrackGroup(track, root, "PilhaPneus", d, lat);
            var dark = new Color(0.18f, 0.18f, 0.22f);
            Visuals.Cylinder("Pneus", stack, Vector3.up * 0.78f,
                new Vector3(1.65f, 0.78f, 1.65f), dark);
            var stripe1 = Visuals.Cylinder("FaixaPneu", stack, Vector3.up * 0.55f,
                new Vector3(1.72f, 0.13f, 1.72f), CurbWhite);
            Visuals.NoShadow(stripe1);
            var stripe2 = Visuals.Cylinder("FaixaPneu", stack, Vector3.up * 1.18f,
                new Vector3(1.72f, 0.13f, 1.72f), CurbRed);
            Visuals.NoShadow(stripe2);
            var top = Visuals.Cylinder("TopoPneu", stack, Vector3.up * 1.60f,
                new Vector3(1.05f, 0.07f, 1.05f), new Color(0.30f, 0.30f, 0.36f));
            Visuals.NoShadow(top);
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
            var glow = Visuals.Emissive(new Color(1f, 0.85f, 0.50f), 0.95f);
            for (int i = 0; i < 8; i++)
            {
                float d = 42f + i * 84f;
                float side = i % 2 == 0 ? 1f : -1f;
                var lamp = TrackGroup(track, root, "Lampada", d,
                    side * (TrackSpline.HalfWidth + 3.4f));
                Visuals.Cylinder("BaseLampada", lamp, Vector3.up * 0.30f,
                    new Vector3(0.72f, 0.30f, 0.72f), poleColor);
                Visuals.Cylinder("PosteLampada", lamp, Vector3.up * 2.75f,
                    new Vector3(0.24f, 2.45f, 0.24f), poleColor);
                // Braco curvado para cima da pista (grupo +X = direita)
                var arm = Visuals.Box("BracoLampada", lamp,
                    new Vector3(-side * 0.95f, 5.05f, 0f),
                    new Vector3(2.0f, 0.16f, 0.16f), poleColor);
                Visuals.NoShadow(arm);
                var globe = Visuals.Sphere("GloboLampada", lamp,
                    new Vector3(-side * 1.85f, 4.78f, 0f),
                    Vector3.one * 0.72f, new Color(1f, 0.88f, 0.55f));
                globe.GetComponent<MeshRenderer>().sharedMaterial = glow;
                Visuals.NoShadow(globe, true);
                var cap = Visuals.Cone("ChapeuLampada", lamp,
                    new Vector3(-side * 1.85f, 5.32f, 0f), 0.62f, 0.55f, poleColor, 10);
                Visuals.NoShadow(cap);
            }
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
                BuildChevronSign(track, root, c.x - 16f, c.y);
            }
        }

        static void BuildChevronSign(TrackSpline track, Transform root, float d, float signedAngle)
        {
            // signedAngle < 0 = curva para a esquerda (ver OutsideSide)
            float outside = signedAngle < 0f ? 1f : -1f;
            var sign = TrackGroup(track, root, "PlacaCurva", d,
                outside * (TrackSpline.HalfWidth + 3.1f));
            // Placa de frente para quem vem dirigindo
            sign.rotation = Quaternion.LookRotation(-track.TangentAtDistance(d), Vector3.up);
            Visuals.Cylinder("PostePlaca", sign, Vector3.up * 0.95f,
                new Vector3(0.26f, 0.95f, 0.26f), new Color(0.55f, 0.36f, 0.20f));
            Visuals.Box("QuadroPlaca", sign, new Vector3(0f, 2.25f, 0f),
                new Vector3(3.6f, 1.8f, 0.18f), new Color(0.99f, 0.96f, 0.90f));
            Visuals.Box("MolduraPlaca", sign, new Vector3(0f, 3.22f, 0f),
                new Vector3(3.7f, 0.20f, 0.22f), CurbRed);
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
                    Visuals.NoShadow(arm);
                }
            }
        }

        static void BuildHedges(TrackSpline track, Transform root)
        {
            // Cercas vivas redondinhas em trechos escolhidos: reta da
            // largada (miolo) e duas retas do fundo do quintal
            BuildHedgeRun(track, root, -48f, 34f, -(TrackSpline.HalfWidth + 4.6f));
            BuildHedgeRun(track, root, 238f, 282f, TrackSpline.HalfWidth + 4.4f);
            BuildHedgeRun(track, root, 498f, 542f, -(TrackSpline.HalfWidth + 4.4f));
        }

        static void BuildHedgeRun(TrackSpline track, Transform root, float from, float to, float lat)
        {
            int index = 0;
            for (float d = from; d <= to; d += 5.6f, index++)
            {
                // Respiro na frente da arquibancada/podio da largada
                if (lat < 0f && d > -32f && d < 24f) continue;
                var hedge = TrackGroup(track, root, "CercaViva", d, lat);
                Color g = CanopyGreens[index % CanopyGreens.Length];
                Visuals.Capsule("CercaViva", hedge, Vector3.up * 0.68f,
                    new Vector3(1.25f, 2.7f, 1.25f), g, new Vector3(90f, 0f, 0f));
            }
        }

        static void BuildFlowerBeds(TrackSpline track, Transform root)
        {
            // Canteiros caprichados perto da pista: terra fofa + flores
            var flowerColors = new[]
            {
                new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
                new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
                new Color(0.98f, 0.55f, 0.30f),
            };
            float[] spots = { -56f, 30f, 64f, 152f, 208f, 288f, 362f, 456f, 522f, 592f };
            var rng = new System.Random(1234);
            for (int i = 0; i < spots.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var bed = TrackGroup(track, root, "Canteiro", spots[i],
                    side * (TrackSpline.HalfWidth + 3.8f));
                var soil = Visuals.Sphere("TerraCanteiro", bed, Vector3.up * 0.18f,
                    new Vector3(1.9f, 0.55f, 4.4f), new Color(0.45f, 0.32f, 0.20f));
                Visuals.NoShadow(soil);
                for (int f = 0; f < 5; f++)
                {
                    float z = -1.7f + f * 0.85f;
                    float x = (f % 2 == 0 ? -0.45f : 0.45f);
                    var flower = Visuals.Sphere("FlorCanteiro", bed,
                        new Vector3(x, 0.62f, z), new Vector3(0.46f, 0.36f, 0.46f),
                        flowerColors[rng.Next(flowerColors.Length)]);
                    Visuals.NoShadow(flower, true);
                }
            }
        }

        static void BuildHayBales(TrackSpline track, Transform root)
        {
            // Fardos de feno na saida das curvas fechadas, lado de fora
            float[] spots = { 158f, 198f, 326f, 452f, 492f, 606f };
            var straw = new Color(0.95f, 0.78f, 0.38f);
            var band = new Color(0.80f, 0.55f, 0.22f);
            foreach (float d in spots)
            {
                float side = OutsideSide(track, d);
                var bale = TrackGroup(track, root, "FardoFeno", d,
                    side * (TrackSpline.HalfWidth + 4.0f));
                Visuals.Cylinder("Fardo", bale, Vector3.up * 0.95f,
                    new Vector3(1.9f, 0.85f, 1.9f), straw, new Vector3(90f, 0f, 0f));
                var strap = Visuals.Cylinder("CintaFardo", bale, Vector3.up * 0.95f,
                    new Vector3(1.98f, 0.16f, 1.98f), band, new Vector3(90f, 0f, 0f));
                Visuals.NoShadow(strap);
            }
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
            water.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.25f, 0.65f, 0.95f));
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
            foreach (var padPos in pads)
            {
                var pad = Visuals.Cylinder("VitoriaRegia", pond.transform, padPos,
                    new Vector3(1.7f, 0.05f, 1.7f), new Color(0.25f, 0.68f, 0.35f));
                Visuals.NoShadow(pad, true);
            }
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
            // Juncos na margem
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f;
                var reed = Visuals.Cone("Junco", pond.transform,
                    new Vector3(Mathf.Cos(a) * 11.6f, 0.85f, Mathf.Sin(a) * 7.6f),
                    0.22f, 1.9f, new Color(0.30f, 0.70f, 0.34f), 6);
                Visuals.NoShadow(reed, true);
            }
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
                Visuals.Emissive(new Color(1f, 0.82f, 0.45f), 0.85f);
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
            for (int i = 0; i < 4; i++)
            {
                var bladePivot = new GameObject("PaMoinho");
                bladePivot.transform.SetParent(blades.transform, false);
                bladePivot.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                Visuals.Box("Pa", bladePivot.transform, new Vector3(0f, 3.1f, 0f),
                    new Vector3(1.15f, 5.4f, 0.14f), cream);
                Visuals.Box("PontaPa", bladePivot.transform, new Vector3(0f, 5.55f, 0f),
                    new Vector3(1.3f, 0.75f, 0.16f), CurbRed);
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
                Visuals.Cylinder("Tronco", tree.transform, new Vector3(0f, 1.35f * s, 0f),
                    new Vector3(0.62f * s, 1.35f * s, 0.62f * s), Trunk);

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
                        Visuals.Cone("CopaPinheiro", tree.transform,
                            new Vector3(0f, (3.1f + k * 1.55f) * s, 0f),
                            (2.35f - k * 0.55f) * s, 2.6f * s, pineGreens[k], 10);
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
                Visuals.Sphere("Copa", tree.transform, new Vector3(0.45f, 4.55f, 0.3f) * s,
                    new Vector3(3.5f, 3.25f, 3.5f) * s, palette[rng.Next(palette.Length)]);
                for (int k = 0; k < 3; k++)
                {
                    float a = k / 3f * Mathf.PI * 2f + (float)rng.NextDouble();
                    var offset = new Vector3(Mathf.Cos(a) * 1.35f, 3.35f, Mathf.Sin(a) * 1.35f) * s;
                    Visuals.Sphere("CopaLado", tree.transform, offset,
                        new Vector3(2.5f, 2.3f, 2.5f) * s, palette[rng.Next(palette.Length)]);
                }
            }
        }

        static void BuildBushesAndFlowers(TrackSpline track, Transform root, System.Random rng)
        {
            // Arbustos redondinhos perto da pista (com rejeicao de posicao
            // para nao nascerem no asfalto de outra curva)
            int bushes = 0;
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
                Visuals.Sphere("Arbusto", root, p + Vector3.up * 0.55f * s,
                    new Vector3(1.7f, 1.25f, 1.7f) * s, g);
                var top = Visuals.Sphere("ArbustoTopo", root, p + new Vector3(0.45f, 1.05f, 0.2f) * s,
                    new Vector3(1.15f, 0.9f, 1.15f) * s, CanopyGreens[rng.Next(CanopyGreens.Length)]);
                Visuals.NoShadow(top);
            }

            // Florzinhas coloridas e tufos de grama espalhados, concentrados
            // perto da pista onde a camera enxerga; sem sombra projetada
            var flowerColors = new[]
            {
                new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
                new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
                new Color(0.98f, 0.55f, 0.30f),
            };
            int flowers = 0;
            for (int attempt = 0; attempt < 340 && flowers < 95; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.6f + (float)rng.NextDouble() * 15f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.2f)) continue;
                flowers++;
                var flower = Visuals.Sphere("Flor", root, p + Vector3.up * 0.34f,
                    new Vector3(0.42f, 0.32f, 0.42f), flowerColors[rng.Next(flowerColors.Length)]);
                Visuals.NoShadow(flower, true);
                var center = Visuals.Sphere("MioloFlor", root, p + Vector3.up * 0.50f,
                    Vector3.one * 0.18f, new Color(0.99f, 0.85f, 0.30f));
                Visuals.NoShadow(center, true);
            }
            int tufts = 0;
            for (int attempt = 0; attempt < 280 && tufts < 72; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.4f + (float)rng.NextDouble() * 18f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.0f)) continue;
                tufts++;
                float s = 0.7f + (float)rng.NextDouble() * 0.8f;
                var tuft = Visuals.Cone("Tufo", root, p + Vector3.up * 0.35f * s,
                    0.42f * s, 0.75f * s, CanopyGreens[rng.Next(CanopyGreens.Length)], 6);
                Visuals.NoShadow(tuft, true);
            }
            // Pedrinhas espalhadas pelo quintal
            var rockColor = new Color(0.72f, 0.74f, 0.78f);
            int rocks = 0;
            for (int attempt = 0; attempt < 120 && rocks < 14; attempt++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 3.4f + (float)rng.NextDouble() * 20f);
                Vector3 p = track.PointAtDistance(d, lat);
                if (!IsClearOfTrack(track, p, 2.8f)) continue;
                rocks++;
                float s = 0.6f + (float)rng.NextDouble() * 0.9f;
                Visuals.Sphere("Pedra", root, p + Vector3.up * 0.30f * s,
                    new Vector3(1.5f, 0.85f, 1.2f) * s, rockColor);
            }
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
            // Base de pedra e paredes creme com cantos arredondados (esferas)
            Visuals.Box("Base", house.transform, new Vector3(0f, 0.35f, 0f),
                new Vector3(14.6f, 0.7f, 11.6f), new Color(0.78f, 0.74f, 0.70f));
            Visuals.Box("Paredes", house.transform, new Vector3(0f, 3.4f, 0f),
                new Vector3(14f, 6f, 11f), walls);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Visuals.Cylinder("Canto", house.transform,
                        new Vector3(sx * 6.9f, 3.4f, sz * 5.4f),
                        new Vector3(0.65f, 3f, 0.65f), trim);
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
            var windowGlow = Visuals.Emissive(new Color(1f, 0.82f, 0.45f), 0.85f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var frame = Visuals.Box("MolduraJanela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.55f),
                    new Vector3(2.7f, 2.7f, 0.22f), trim);
                Visuals.NoShadow(frame);
                var glass = Visuals.Box("Janela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.68f),
                    new Vector3(2.3f, 2.3f, 0.14f), new Color(1f, 0.85f, 0.5f));
                glass.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
                Visuals.NoShadow(glass, true);
                if (detailed)
                {
                    var crossV = Visuals.Box("CruzetaV", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                        new Vector3(0.18f, 2.3f, 0.08f), trim);
                    Visuals.NoShadow(crossV, true);
                    var crossH = Visuals.Box("CruzetaH", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                        new Vector3(2.3f, 0.18f, 0.08f), trim);
                    Visuals.NoShadow(crossH, true);
                }
                var planter = Visuals.Box("Floreira", house.transform, new Vector3(sd * 4.2f, 2.25f, 5.9f),
                    new Vector3(2.7f, 0.55f, 0.7f), wood);
                Visuals.NoShadow(planter);
                int flowerCount = detailed ? 3 : 1;
                for (int f = 0; f < flowerCount; f++)
                {
                    var winFlower = Visuals.Sphere("FlorJanela", house.transform,
                        new Vector3(sd * 4.2f + (f - (flowerCount - 1) * 0.5f) * 0.8f, 2.75f, 5.95f),
                        Vector3.one * 0.42f,
                        f % 2 == 0 ? new Color(0.98f, 0.45f, 0.60f) : new Color(0.99f, 0.85f, 0.30f));
                    Visuals.NoShadow(winFlower, true);
                }
            }
            // Janelinha redonda no sotao
            var attic = Visuals.Cylinder("JanelaSotao", house.transform, new Vector3(0f, 6.9f, 4.4f),
                new Vector3(1.5f, 0.18f, 1.5f), new Color(1f, 0.85f, 0.5f), new Vector3(90f, 0f, 0f));
            attic.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
            Visuals.NoShadow(attic, true);
            // Caminho de pedras e cerquinha branca na frente
            int stones = detailed ? 4 : 2;
            for (int i = 0; i < stones; i++)
            {
                var stone = Visuals.Cylinder("PedraCaminho", house.transform,
                    new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 0.12f, 8.2f + i * 1.9f),
                    new Vector3(1.7f, 0.12f, 1.4f), new Color(0.88f, 0.84f, 0.78f));
                Visuals.NoShadow(stone);
            }
            for (int i = -6; i <= 6; i++)
            {
                if (Mathf.Abs(i) <= 1) continue; // abertura do portaozinho
                var picket = Visuals.Box("Cerca", house.transform, new Vector3(i * 1.55f, 0.75f, 11.5f),
                    new Vector3(0.28f, 1.5f, 0.12f), trim);
                Visuals.NoShadow(picket);
                if (detailed)
                {
                    var tip = Visuals.Cone("PontaCerca", house.transform, new Vector3(i * 1.55f, 1.7f, 11.5f),
                        0.24f, 0.45f, trim, 4);
                    Visuals.NoShadow(tip, true);
                }
            }
            var railL = Visuals.Box("TraveCerca", house.transform, new Vector3(-6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim);
            Visuals.NoShadow(railL);
            var railR = Visuals.Box("TraveCerca", house.transform, new Vector3(6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim);
            Visuals.NoShadow(railR);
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
            for (int row = 0; row < 2; row++)
            {
                var soil = Visuals.Box("TerraHorta", house,
                    new Vector3(10.6f, 0.28f, -2.6f - row * 2.2f),
                    new Vector3(4.6f, 0.55f, 1.5f), new Color(0.45f, 0.32f, 0.20f));
                Visuals.NoShadow(soil);
                for (int i = 0; i < 4; i++)
                {
                    var crop = Visuals.Sphere("VerduraHorta", house,
                        new Vector3(8.9f + i * 1.15f, 0.85f, -2.6f - row * 2.2f),
                        Vector3.one * 0.62f, CanopyGreens[(i + row) % CanopyGreens.Length]);
                    Visuals.NoShadow(crop);
                }
            }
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
        }

        static void BuildCones(TrackSpline track, Transform root)
        {
            // Cones gordinhos laranja com faixa branca e base quadrada
            var orange = new Color(0.98f, 0.52f, 0.16f);
            for (int i = 0; i < 30; i++)
            {
                float d = track.Length * i / 30f;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = track.PointAtDistance(d, side * (TrackSpline.HalfWidth + 2.3f));
                var coneBase = Visuals.Box("BaseCone", root, p + Vector3.up * 0.09f,
                    new Vector3(1.05f, 0.18f, 1.05f), orange);
                Visuals.NoShadow(coneBase);
                Visuals.Cone("Cone", root, p + Vector3.up * 0.72f, 0.58f, 1.15f, orange, 12);
                var stripe = Visuals.Cylinder("FaixaCone", root, p + Vector3.up * 0.72f,
                    new Vector3(0.72f, 0.16f, 0.72f), CurbWhite);
                Visuals.NoShadow(stripe, true);
            }
        }

        static void BuildMountainsAndHills(Transform root, System.Random rng)
        {
            // Colinas verdes macias no horizonte proximo
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + 0.2f;
                float dist = 205f + (float)rng.NextDouble() * 45f;
                Vector3 p = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                float s = 0.8f + (float)rng.NextDouble() * 0.7f;
                var hill = Visuals.Sphere("Colina", root, p + Vector3.down * 6f * s,
                    new Vector3(95f, 34f, 95f) * s,
                    i % 2 == 0 ? new Color(0.34f, 0.66f, 0.36f) : new Color(0.40f, 0.72f, 0.38f));
                hill.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Montanhas em duas camadas pastel com neve macia
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 315f, 0f, Mathf.Sin(a) * 315f);
                var far = Visuals.Cone("MontanhaLonge", root, p + Vector3.up * 26f,
                    82f, 56f, new Color(0.55f, 0.68f, 0.88f), 8);
                far.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                var snow = Visuals.Cone("Neve", root, p + Vector3.up * 44f,
                    30f, 20f, new Color(0.99f, 0.99f, 1f), 8);
                snow.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.35f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 262f, 0f, Mathf.Sin(a) * 262f);
                var near = Visuals.Cone("Montanha", root, p + Vector3.up * 17f,
                    58f, 38f, new Color(0.42f, 0.62f, 0.72f), 8);
                near.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                var snow = Visuals.Cone("Neve", root, p + Vector3.up * 30f,
                    20f, 13f, new Color(0.99f, 0.99f, 1f), 8);
                snow.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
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
                foreach (var puff in puffs)
                {
                    var sphere = Visuals.Sphere("NuvemFofo", cloud.transform, puff * s,
                        new Vector3(13f, 6.5f, 9.5f) * s, Color.white);
                    var renderer = sphere.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = cloudMat;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadow = false;
                }
            }
            // Solzinho de maquete no ceu
            var sunBall = Visuals.Sphere("Solzinho", root, new Vector3(-190f, 150f, -260f),
                Vector3.one * 26f, new Color(1f, 0.88f, 0.45f));
            var sunRenderer = sunBall.GetComponent<MeshRenderer>();
            sunRenderer.sharedMaterial = Visuals.Emissive(new Color(1f, 0.85f, 0.40f), 1.1f);
            sunRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sunRenderer.receiveShadow = false;
        }

        static void BuildSky(Transform root)
        {
            // Sol quente de tarde, um pouco mais alto: sombras macias de
            // diorama sem acne na pista plana nem estouro do pastel
            var sun = new GameObject("Sol");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.80f);
            light.intensity = 1.32f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.56f;
            light.shadowBias = 0.03f;
            light.shadowNormalBias = 0.45f;
            light.shadowNearPlane = 2f;

            // Luz ambiente de hemisferio: ceu azul, horizonte esverdeado,
            // chao quente — o banho de luz macio do remake. Intensidade
            // contida para a cor ficar pastel saturada, nao lavada.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.76f, 0.97f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.78f, 0.60f);
            RenderSettings.ambientGroundColor = new Color(0.50f, 0.42f, 0.30f);
            RenderSettings.ambientIntensity = 1.02f;
            RenderSettings.reflectionIntensity = 0.50f;

            // Neblina azul-ceu leve e mais distante: profundidade de
            // maquete sem apagar montanhas e casinhas do fundo
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.68f, 0.84f, 0.97f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 165f;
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
