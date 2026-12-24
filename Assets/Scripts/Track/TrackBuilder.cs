using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>Monta o cenario 3D do Circuito do Quintal por codigo.</summary>
    public static class TrackBuilder
    {
        public static void Build(TrackSpline track, Transform root)
        {
            BuildGround(root);
            BuildRibbon(track, root, TrackSpline.HalfWidth + 1.1f, 0.01f, new Color(0.85f, 0.25f, 0.22f), true);
            BuildRibbon(track, root, TrackSpline.HalfWidth, 0.03f, new Color(0.23f, 0.23f, 0.26f), false);
            BuildStartLine(track, root);
            BuildDecor(track, root);
            BuildSky(root);
        }

        static void BuildGround(Transform root)
        {
            var tex = new Texture2D(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool stripe = (x / 16) % 2 == 0;
                    tex.SetPixel(x, y, stripe ? new Color(0.30f, 0.62f, 0.28f) : new Color(0.26f, 0.56f, 0.24f));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(60f, 60f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Grama";
            Object.Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(root, false);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void BuildRibbon(TrackSpline track, Transform root, float halfWidth, float y, Color color, bool checkered)
        {
            if (checkered)
            {
                // Bordas quadriculadas: duas malhas (vermelha e branca) alternando trechos.
                BuildRibbonPass(track, root, halfWidth, y, color, 0);
                BuildRibbonPass(track, root, halfWidth, y, Color.white, 1);
                return;
            }
            BuildRibbonPass(track, root, halfWidth, y, color, -1);
        }

        static void BuildRibbonPass(TrackSpline track, Transform root, float halfWidth, float y, Color color, int parity)
        {
            int n = track.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (parity >= 0 && (i / 6) % 2 != parity) continue;
                int next = (i + 1) % n;
                Vector3 r0 = track.RightAt(i);
                Vector3 r1 = track.RightAt(next);
                int a = verts.Count;
                verts.Add(track.Points[i] - r0 * halfWidth + Vector3.up * y);
                verts.Add(track.Points[i] + r0 * halfWidth + Vector3.up * y);
                verts.Add(track.Points[next] - r1 * halfWidth + Vector3.up * y);
                verts.Add(track.Points[next] + r1 * halfWidth + Vector3.up * y);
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
            var go = new GameObject(parity >= 0 ? "Bordas" : "Asfalto");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Glossiness", 0.15f);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.receiveShadow = true;
        }

        static void BuildStartLine(TrackSpline track, Transform root)
        {
            var tex = new Texture2D(64, 16);
            for (int yy = 0; yy < 16; yy++)
                for (int xx = 0; xx < 64; xx++)
                    tex.SetPixel(xx, yy, ((xx / 8) + (yy / 8)) % 2 == 0 ? Color.black : Color.white);
            tex.Apply();
            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = tex;
            Vector3 p = track.PointAtDistance(0f, 0f);
            Vector3 tan = track.TangentAtDistance(0f);
            var line = GameObject.CreatePrimitive(PrimitiveType.Plane);
            line.name = "Largada";
            Object.Destroy(line.GetComponent<Collider>());
            line.transform.SetParent(root, false);
            line.transform.position = p + Vector3.up * 0.05f;
            line.transform.rotation = Quaternion.LookRotation(tan, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            line.transform.localScale = new Vector3(TrackSpline.HalfWidth * 0.2f, 1f, 0.35f);
            line.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Portal de largada
            Vector3 right = new Vector3(tan.z, 0f, -tan.x);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Cylinder("Poste", root, p + right * s * (TrackSpline.HalfWidth + 1.5f) + Vector3.up * 3.5f,
                    new Vector3(0.5f, 3.5f, 0.5f), new Color(0.9f, 0.9f, 0.92f));
            }
            var banner = Visuals.Box("Faixa", root, p + Vector3.up * 7.2f,
                new Vector3((TrackSpline.HalfWidth + 1.5f) * 2f, 1.4f, 0.3f), new Color(0.15f, 0.45f, 0.95f));
            banner.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
        }

        static void BuildDecor(TrackSpline track, Transform root)
        {
            var rng = new System.Random(42);
            // Arvores espalhadas fora da pista
            for (int i = 0; i < 90; i++)
            {
                float d = (float)rng.NextDouble() * track.Length;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (TrackSpline.HalfWidth + 6f + (float)rng.NextDouble() * 42f);
                Vector3 p = track.PointAtDistance(d, lat);
                float s = 0.8f + (float)rng.NextDouble() * 0.9f;
                var tree = new GameObject("Arvore");
                tree.transform.SetParent(root, false);
                tree.transform.position = p;
                Visuals.Cylinder("Tronco", tree.transform, new Vector3(0f, 1.6f * s, 0f),
                    new Vector3(0.45f * s, 1.6f * s, 0.45f * s), new Color(0.42f, 0.28f, 0.16f));
                var greens = new[] { new Color(0.16f, 0.48f, 0.20f), new Color(0.20f, 0.56f, 0.24f), new Color(0.13f, 0.42f, 0.26f) };
                Color g = greens[rng.Next(greens.Length)];
                Visuals.Sphere("Copa", tree.transform, new Vector3(0f, 4.2f * s, 0f),
                    new Vector3(3.4f * s, 3.8f * s, 3.4f * s), g);
                Visuals.Sphere("Copa2", tree.transform, new Vector3(1.1f * s, 3.2f * s, 0.4f * s),
                    new Vector3(2.4f * s, 2.6f * s, 2.4f * s), g);
            }

            // Casa da familia no miolo
            var house = new GameObject("Casa");
            house.transform.SetParent(root, false);
            house.transform.position = new Vector3(-6f, 0f, -6f);
            house.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            Visuals.Box("Paredes", house.transform, new Vector3(0f, 3f, 0f), new Vector3(14f, 6f, 11f), new Color(0.96f, 0.90f, 0.78f));
            var roof = Visuals.Cone("Telhado", house.transform, new Vector3(0f, 8.4f, 0f), 10.5f, 5f, new Color(0.72f, 0.28f, 0.18f), 4);
            roof.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            roof.transform.localScale = new Vector3(1f, 1f, 0.82f);
            Visuals.Box("Porta", house.transform, new Vector3(0f, 1.8f, 5.6f), new Vector3(1.8f, 3.6f, 0.2f), new Color(0.45f, 0.28f, 0.15f));
            for (int s = -1; s <= 1; s += 2)
                Visuals.Box("Janela", house.transform, new Vector3(s * 4f, 3.4f, 5.6f), new Vector3(2.2f, 2.2f, 0.2f), new Color(0.55f, 0.80f, 0.95f));

            // Cones nas curvas
            for (int i = 0; i < 40; i++)
            {
                float d = track.Length * i / 40f;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = track.PointAtDistance(d, side * (TrackSpline.HalfWidth + 2.2f));
                Visuals.Cone("Cone", root, p + Vector3.up * 0.55f, 0.55f, 1.1f, new Color(0.95f, 0.45f, 0.10f), 10);
            }

            // Montanhas ao fundo
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 300f, 0f, Mathf.Sin(a) * 300f);
                Visuals.Cone("Montanha", root, p + Vector3.up * 22f, 70f, 46f, new Color(0.45f, 0.58f, 0.72f), 7);
                Visuals.Cone("Neve", root, p + Vector3.up * 38f, 24f, 16f, Color.white, 7);
            }

            // Nuvens
            for (int i = 0; i < 14; i++)
            {
                float x = (float)(rng.NextDouble() * 480.0 - 240.0);
                float z = (float)(rng.NextDouble() * 480.0 - 240.0);
                var cloud = new GameObject("Nuvem");
                cloud.transform.SetParent(root, false);
                cloud.transform.position = new Vector3(x, 55f + (float)rng.NextDouble() * 22f, z);
                Visuals.Sphere("NuvemA", cloud.transform, Vector3.zero, new Vector3(16f, 5f, 9f), Color.white);
                Visuals.Sphere("NuvemB", cloud.transform, new Vector3(7f, 1.5f, 0f), new Vector3(11f, 4.5f, 8f), Color.white);
            }
        }

        static void BuildSky(Transform root)
        {
            var sun = new GameObject("Sol");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.65f, 0.80f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.78f, 0.95f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 180f;
            RenderSettings.fogEndDistance = 520f;
        }
    }
}
