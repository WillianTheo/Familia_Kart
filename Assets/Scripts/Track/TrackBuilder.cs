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
                new Color(0.92f, 0.84f, 0.64f), -1, 6);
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
            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(46f, 46f);
            mat.SetFloat("_Glossiness", 0.12f);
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
            // Tracejado central creme, bem de maquete
            var dashColor = new Color(0.98f, 0.94f, 0.80f);
            for (float d = 4f; d < track.Length; d += 9f)
            {
                Vector3 p = track.PointAtDistance(d, 0f);
                Vector3 tan = track.TangentAtDistance(d);
                var dash = Visuals.Box("Tracejado", root, p + Vector3.up * 0.05f,
                    new Vector3(0.38f, 0.04f, 3.2f), dashColor);
                dash.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                dash.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void BuildStartLine(TrackSpline track, Transform root)
        {
            var tex = new Texture2D(64, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 64; xx++)
                    tex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            tex.Apply();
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

            // Portal de largada: postes listrados com bolas no topo,
            // faixa quadriculada e bandeirinhas coloridas penduradas
            Vector3 right = new Vector3(tan.z, 0f, -tan.x);
            float postLat = TrackSpline.HalfWidth + 1.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 basePos = p + right * s * postLat;
                for (int seg = 0; seg < 5; seg++)
                    Visuals.Cylinder("Poste", root, basePos + Vector3.up * (0.8f + seg * 1.55f),
                        new Vector3(0.55f, 0.78f, 0.55f),
                        seg % 2 == 0 ? CurbRed : CurbWhite);
                Visuals.Sphere("BolaPoste", root, basePos + Vector3.up * 8.3f,
                    Vector3.one * 1.15f, new Color(0.98f, 0.78f, 0.20f));
            }
            var bannerTex = new Texture2D(128, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 128; xx++)
                    bannerTex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0
                        ? new Color(0.16f, 0.16f, 0.20f) : CurbWhite);
            bannerTex.Apply();
            var bannerMat = new Material(Shader.Find("Standard"));
            bannerMat.mainTexture = bannerTex;
            bannerMat.SetFloat("_Glossiness", 0.35f);
            var banner = Visuals.Box("Faixa", root, p + Vector3.up * 7.6f,
                new Vector3(postLat * 2f, 1.5f, 0.35f), Color.white);
            banner.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
            banner.GetComponent<MeshRenderer>().sharedMaterial = bannerMat;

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
            // em verdes em camadas; algumas floridas (rosa/amarela) de destaque.
            for (int i = 0; i < 70; i++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 6f + (float)rng.NextDouble() * 44f);
                Vector3 p = track.PointAtDistance(d, lat);
                float s = 0.85f + (float)rng.NextDouble() * 0.95f;
                var tree = new GameObject("Arvore");
                tree.transform.SetParent(root, false);
                tree.transform.position = p;
                tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                Visuals.Cylinder("Tronco", tree.transform, new Vector3(0f, 1.35f * s, 0f),
                    new Vector3(0.62f * s, 1.35f * s, 0.62f * s), Trunk);
                Visuals.Sphere("Raiz", tree.transform, new Vector3(0f, 0.22f * s, 0f),
                    new Vector3(1.15f * s, 0.5f * s, 1.15f * s), Trunk);

                double roll = rng.NextDouble();
                Color[] palette;
                if (roll < 0.10f)
                    palette = new[] { new Color(0.98f, 0.62f, 0.78f), new Color(0.99f, 0.74f, 0.86f), new Color(0.95f, 0.50f, 0.70f) };
                else if (roll < 0.16f)
                    palette = new[] { new Color(0.98f, 0.80f, 0.30f), new Color(0.99f, 0.88f, 0.45f), new Color(0.95f, 0.68f, 0.22f) };
                else
                    palette = CanopyGreens;

                // Cachos: uma esfera grande no topo, tres ao redor, uma de brilho
                Visuals.Sphere("Copa", tree.transform, new Vector3(0f, 4.35f * s, 0f),
                    new Vector3(3.6f, 3.3f, 3.6f) * s, palette[rng.Next(palette.Length)]);
                for (int k = 0; k < 3; k++)
                {
                    float a = k / 3f * Mathf.PI * 2f + (float)rng.NextDouble();
                    var offset = new Vector3(Mathf.Cos(a) * 1.35f, 3.35f, Mathf.Sin(a) * 1.35f) * s;
                    Visuals.Sphere("CopaLado", tree.transform, offset,
                        new Vector3(2.5f, 2.3f, 2.5f) * s, palette[rng.Next(palette.Length)]);
                }
                Visuals.Sphere("CopaBrilho", tree.transform, new Vector3(0.7f, 5.15f, 0.5f) * s,
                    new Vector3(1.9f, 1.6f, 1.9f) * s, palette[rng.Next(palette.Length)]);
            }
        }

        static void BuildBushesAndFlowers(TrackSpline track, Transform root, System.Random rng)
        {
            // Arbustos redondinhos perto da pista
            for (int i = 0; i < 80; i++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 3.2f + (float)rng.NextDouble() * 16f);
                Vector3 p = track.PointAtDistance(d, lat);
                float s = 0.7f + (float)rng.NextDouble() * 0.9f;
                Color g = CanopyGreens[rng.Next(CanopyGreens.Length)];
                Visuals.Sphere("Arbusto", root, p + Vector3.up * 0.55f * s,
                    new Vector3(1.7f, 1.25f, 1.7f) * s, g);
                Visuals.Sphere("ArbustoTopo", root, p + new Vector3(0.45f, 1.05f, 0.2f) * s,
                    new Vector3(1.15f, 0.9f, 1.15f) * s, CanopyGreens[rng.Next(CanopyGreens.Length)]);
            }

            // Florzinhas coloridas e tufos de grama espalhados
            var flowerColors = new[]
            {
                new Color(0.98f, 0.45f, 0.60f), new Color(0.99f, 0.85f, 0.30f),
                new Color(0.98f, 0.97f, 0.95f), new Color(0.70f, 0.55f, 0.98f),
                new Color(0.98f, 0.55f, 0.30f),
            };
            for (int i = 0; i < 150; i++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.6f + (float)rng.NextDouble() * 22f);
                Vector3 p = track.PointAtDistance(d, lat);
                Visuals.Sphere("Flor", root, p + Vector3.up * 0.32f,
                    new Vector3(0.34f, 0.26f, 0.34f), flowerColors[rng.Next(flowerColors.Length)]);
                Visuals.Sphere("MioloFlor", root, p + Vector3.up * 0.44f,
                    Vector3.one * 0.15f, new Color(0.99f, 0.85f, 0.30f));
            }
            for (int i = 0; i < 110; i++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 2.4f + (float)rng.NextDouble() * 26f);
                Vector3 p = track.PointAtDistance(d, lat);
                float s = 0.7f + (float)rng.NextDouble() * 0.8f;
                Visuals.Cone("Tufo", root, p + Vector3.up * 0.35f * s,
                    0.42f * s, 0.75f * s, CanopyGreens[rng.Next(CanopyGreens.Length)], 6);
            }
        }

        static void BuildHouses(Transform root)
        {
            // Casa da familia no miolo + casinhas pastel de vila de diorama
            BuildHouse(root, new Vector3(-6f, 0f, -6f), 18f, 1.0f,
                new Color(0.99f, 0.93f, 0.80f), new Color(0.90f, 0.36f, 0.26f));
            BuildHouse(root, new Vector3(34f, 0f, 26f), -32f, 0.72f,
                new Color(0.98f, 0.88f, 0.86f), new Color(0.30f, 0.62f, 0.92f));
            BuildHouse(root, new Vector3(-40f, 0f, 34f), 55f, 0.66f,
                new Color(0.90f, 0.96f, 0.88f), new Color(0.35f, 0.72f, 0.45f));
            BuildHouse(root, new Vector3(18f, 0f, -52f), 140f, 0.78f,
                new Color(0.96f, 0.90f, 0.98f), new Color(0.62f, 0.42f, 0.90f));
            BuildHouse(root, new Vector3(-58f, 0f, -38f), 95f, 0.6f,
                new Color(0.99f, 0.95f, 0.84f), new Color(0.97f, 0.62f, 0.25f));
        }

        static void BuildHouse(Transform root, Vector3 pos, float yaw, float s, Color walls, Color roofColor)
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
            roof.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            roof.transform.localScale = new Vector3(1f, 1f, 0.82f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = Visuals.Glossy(roofColor);
            Visuals.Sphere("TopoTelhado", house.transform, new Vector3(0f, 11.6f, 0f),
                Vector3.one * 0.85f, trim);
            // Chamine com fumacinha fofa
            Visuals.Box("Chamine", house.transform, new Vector3(4.2f, 9.3f, -2f),
                new Vector3(1.5f, 3.2f, 1.5f), new Color(0.82f, 0.55f, 0.48f));
            Visuals.Sphere("Fumaca", house.transform, new Vector3(4.2f, 11.6f, -2f),
                new Vector3(1.5f, 1.1f, 1.5f), new Color(0.98f, 0.98f, 1f));
            Visuals.Sphere("Fumaca2", house.transform, new Vector3(4.9f, 12.6f, -2f),
                new Vector3(1.9f, 1.3f, 1.9f), new Color(0.98f, 0.98f, 1f));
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
                Visuals.Box("MolduraJanela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.55f),
                    new Vector3(2.7f, 2.7f, 0.22f), trim);
                var glass = Visuals.Box("Janela", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.68f),
                    new Vector3(2.3f, 2.3f, 0.14f), new Color(1f, 0.85f, 0.5f));
                glass.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
                Visuals.Box("CruzetaV", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                    new Vector3(0.18f, 2.3f, 0.08f), trim);
                Visuals.Box("CruzetaH", house.transform, new Vector3(sd * 4.2f, 3.8f, 5.78f),
                    new Vector3(2.3f, 0.18f, 0.08f), trim);
                Visuals.Box("Floreira", house.transform, new Vector3(sd * 4.2f, 2.25f, 5.9f),
                    new Vector3(2.7f, 0.55f, 0.7f), wood);
                for (int f = -1; f <= 1; f++)
                    Visuals.Sphere("FlorJanela", house.transform,
                        new Vector3(sd * 4.2f + f * 0.8f, 2.75f, 5.95f),
                        Vector3.one * 0.42f,
                        f == 0 ? new Color(0.98f, 0.45f, 0.60f) : new Color(0.99f, 0.85f, 0.30f));
            }
            // Janelinha redonda no sotao
            var attic = Visuals.Cylinder("JanelaSotao", house.transform, new Vector3(0f, 6.9f, 4.4f),
                new Vector3(1.5f, 0.18f, 1.5f), new Color(1f, 0.85f, 0.5f), new Vector3(90f, 0f, 0f));
            attic.GetComponent<MeshRenderer>().sharedMaterial = windowGlow;
            // Caminho de pedras e cerquinha branca na frente
            for (int i = 0; i < 4; i++)
                Visuals.Cylinder("PedraCaminho", house.transform,
                    new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 0.12f, 8.2f + i * 1.9f),
                    new Vector3(1.7f, 0.12f, 1.4f), new Color(0.88f, 0.84f, 0.78f));
            for (int i = -6; i <= 6; i++)
            {
                if (Mathf.Abs(i) <= 1) continue; // abertura do portaozinho
                Visuals.Box("Cerca", house.transform, new Vector3(i * 1.55f, 0.75f, 11.5f),
                    new Vector3(0.28f, 1.5f, 0.12f), trim);
                Visuals.Cone("PontaCerca", house.transform, new Vector3(i * 1.55f, 1.7f, 11.5f),
                    0.24f, 0.45f, trim, 4);
            }
            Visuals.Box("TraveCerca", house.transform, new Vector3(-6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim);
            Visuals.Box("TraveCerca", house.transform, new Vector3(6.2f, 1f, 11.5f),
                new Vector3(7.6f, 0.22f, 0.1f), trim);
        }

        static void BuildCones(TrackSpline track, Transform root)
        {
            // Cones gordinhos laranja com faixa branca e base quadrada
            var orange = new Color(0.98f, 0.52f, 0.16f);
            for (int i = 0; i < 40; i++)
            {
                float d = track.Length * i / 40f;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = track.PointAtDistance(d, side * (TrackSpline.HalfWidth + 2.3f));
                Visuals.Box("BaseCone", root, p + Vector3.up * 0.09f,
                    new Vector3(1.05f, 0.18f, 1.05f), orange);
                Visuals.Cone("Cone", root, p + Vector3.up * 0.72f, 0.58f, 1.15f, orange, 12);
                Visuals.Cylinder("FaixaCone", root, p + Vector3.up * 0.72f,
                    new Vector3(0.72f, 0.16f, 0.72f), CurbWhite);
                Visuals.Sphere("PontaCone", root, p + Vector3.up * 1.32f,
                    Vector3.one * 0.24f, orange);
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
            for (int i = 0; i < 13; i++)
            {
                float x = (float)(rng.NextDouble() * 520.0 - 260.0);
                float z = (float)(rng.NextDouble() * 520.0 - 260.0);
                float s = 0.8f + (float)rng.NextDouble() * 0.9f;
                var cloud = new GameObject("Nuvem");
                cloud.transform.SetParent(root, false);
                cloud.transform.position = new Vector3(x, 58f + (float)rng.NextDouble() * 24f, z);
                var puffs = new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(7.5f, 1.2f, 0.5f),
                    new Vector3(-7f, 0.8f, -0.5f), new Vector3(2.5f, 2.6f, 0f),
                    new Vector3(-3f, 2.2f, 1f),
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
            // Sol quente de tarde com sombras suaves e longas de diorama
            var sun = new GameObject("Sol");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(47f, -38f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.78f);
            light.intensity = 1.38f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.62f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.6f;

            // Luz ambiente de hemisferio: ceu azul, horizonte esverdeado,
            // chao quente — o banho de luz macio do remake
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.80f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.52f, 0.44f, 0.32f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = 0.55f;

            // Neblina azul-ceu leve para profundidade de maquete
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.70f, 0.85f, 0.98f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 130f;
            RenderSettings.fogEndDistance = 470f;
        }
    }
}
