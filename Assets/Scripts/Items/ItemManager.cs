using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    public enum ItemKind
    {
        None, AguinhaAzul, AguinhaPlanta, Sache, MaoDoAmor, Miado, Cochilo
    }

    public static class ItemNames
    {
        public static string Of(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.AguinhaAzul: return "Aguinha azul";
                case ItemKind.AguinhaPlanta: return "Aguinha de planta";
                case ItemKind.Sache: return "Sachê";
                case ItemKind.MaoDoAmor: return "Mão do amor";
                case ItemKind.Miado: return "Miado";
                case ItemKind.Cochilo: return "Cochilo";
                default: return "";
            }
        }
    }

    /// <summary>
    /// Caixinhas de sache, roleta por posicao e os seis itens customizados.
    /// A logica (probabilidades, alcances, tempos) e a de sempre; o visual
    /// e diorama de brinquedo: caixinha envernizada com halo e brilhos,
    /// poca de planta em camadas com bolhinhas, sache voador com rastro e
    /// anel + respingos na cor de cada item ao usar. Efeitos sao piscinas
    /// com teto fixo (aneis e bolinhas reutilizados, sem alocacao por
    /// frame no caminho quente).
    /// </summary>
    public class ItemManager : MonoBehaviour
    {
        class Box
        {
            public GameObject Go; public float Respawn; public float BaseY;
            public float Phase; public float Pop;
            public Transform Halo; public Transform Sparkles;
            public readonly List<Mesh> Meshes = new List<Mesh>();
        }
        class Puddle
        {
            public GameObject Go; public KartController Owner; public float Life;
            public float Phase; public Transform Bubbles;
            public readonly List<Mesh> Meshes = new List<Mesh>();
            // Quem ja escorregou nesta poca nao escorrega de novo ate sair
            // dela: sem isso, kart parado sobre a poca (dormiu/foi
            // empurrado para cima dela) rodava, ganhava 0,6s de graca,
            // nao saia do raio e rodava de novo, para sempre (simulacao:
            // 12 giros em 20s sem escapar).
            public readonly HashSet<KartController> Slipped = new HashSet<KartController>();
        }
        class Projectile
        {
            public GameObject Go; public KartController Owner; public KartController Target;
            public Vector3 Velocity; public float Life;
            public Transform Halo; public float TrailTimer; public float Phase;
            public readonly List<Mesh> Meshes = new List<Mesh>();
        }
        class RingFx
        {
            public GameObject Go; public Material Mat;
            public float Life; public float MaxLife;
            public float From; public float To; public float Alpha;
        }
        class BurstFx
        {
            public GameObject Go; public Material Mat;
            public Vector3 Vel; public float Life; public float MaxLife;
            public float Size; public float Gravity; public float Alpha;
        }

        readonly List<Box> _boxes = new List<Box>();
        readonly List<Puddle> _puddles = new List<Puddle>();
        readonly List<Projectile> _projectiles = new List<Projectile>();
        readonly List<RingFx> _rings = new List<RingFx>();
        readonly List<BurstFx> _bursts = new List<BurstFx>();
        const int RingCap = 8;
        const int BurstCap = 48;
        int _ringNext;
        int _burstNext;
        float _clock; // acumulado do dt: pausa congela o visual dos itens
        List<KartController> _karts;
        Transform _root;
        // Sem semente fixa: com semente, a sequencia da roleta era a mesma
        // em toda abertura do jogo.
        readonly System.Random _rng = new System.Random();

        // Funde pecinhas estaticas e guarda as malhas criadas para
        // destrui-las junto com o objeto (senao vazam a cada corrida).
        static void MergeTracked(Transform root, string name,
            List<GameObject> items, bool castShadow, List<Mesh> store)
        {
            Visuals.CombineStatic(root, name, items, castShadow, true);
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in filters)
            {
                if (filter == null || filter.sharedMesh == null) continue;
                if (filter.sharedMesh.name == name
                    && !store.Contains(filter.sharedMesh))
                    store.Add(filter.sharedMesh);
            }
        }

        static void DestroyTracked(GameObject go, List<Mesh> meshes)
        {
            if (go != null) Destroy(go);
            if (meshes == null) return;
            foreach (var mesh in meshes) if (mesh != null) Destroy(mesh);
            meshes.Clear();
        }

        public void Init(TrackSpline track, List<KartController> karts, Transform root)
        {
            // Idempotente: chamar de novo (nova corrida sem recriar o
            // manager) nao pode duplicar caixinhas nem deixar poca/
            // projetil da corrida anterior voando.
            DestroySpawned();
            _karts = karts;
            _root = root;
            if (track == null) return;
            float[] fractions = { 0.10f, 0.28f, 0.46f, 0.64f, 0.82f, 0.95f };
            foreach (float f in fractions)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 p = track.PointAtDistance(track.Length * f, i * 3.6f);
                    _boxes.Add(BuildBox(root, p));
                }
            }
        }

        Box BuildBox(Transform root, Vector3 p)
        {
            var go = new GameObject("CaixinhaSache");
            go.transform.SetParent(root, false);
            go.transform.position = p + Vector3.up * 0.85f;
            var box = new Box
            {
                Go = go,
                Respawn = 0f,
                BaseY = go.transform.position.y,
                Phase = Mathf.Abs(p.x * 1.7f + p.z * 2.3f) % 6.28f,
                Pop = 0.35f,
            };
            // Caixinha de sache envernizada: corpo arredondado, tampa,
            // fita cruzada, patinha em relevo na frente e no topo e
            // tachinhas nos cantos — tudo fundido por material
            Color orange = new Color(0.98f, 0.62f, 0.20f);
            Color pink = new Color(0.95f, 0.30f, 0.45f);
            var parts = new List<GameObject>();
            parts.Add(Visuals.WithMaterial(Visuals.Box("Caixa", go.transform,
                Vector3.zero, new Vector3(1.08f, 1.08f, 1.08f), orange),
                Visuals.Glossy(orange)));
            parts.Add(Visuals.WithMaterial(Visuals.Sphere("TampaCaixa",
                go.transform, new Vector3(0f, 0.50f, 0f),
                new Vector3(1.12f, 0.34f, 1.12f), orange),
                Visuals.Glossy(orange)));
            parts.Add(Visuals.Box("Fita", go.transform, Vector3.zero,
                new Vector3(1.15f, 0.30f, 1.15f), pink));
            parts.Add(Visuals.Box("FitaCruzada", go.transform, Vector3.zero,
                new Vector3(0.30f, 1.15f, 1.15f), pink));
            // Patinha da frente: almofada grande e tres dedinhos
            parts.Add(Visuals.Sphere("PatinhaFrente", go.transform,
                new Vector3(0f, -0.08f, 0.56f),
                new Vector3(0.50f, 0.42f, 0.16f), Color.white));
            for (int t = -1; t <= 1; t++)
                parts.Add(Visuals.Sphere("DedinhoPatinha", go.transform,
                    new Vector3(t * 0.26f, 0.26f, 0.56f),
                    new Vector3(0.20f, 0.26f, 0.14f), Color.white));
            parts.Add(Visuals.Sphere("PatinhaTopo", go.transform,
                new Vector3(0f, 0.66f, 0f),
                new Vector3(0.54f, 0.20f, 0.54f), Color.white));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    parts.Add(Visuals.Sphere("TachinhaCaixa", go.transform,
                        new Vector3(sx * 0.52f, 0.52f, sz * 0.52f),
                        Vector3.one * 0.16f, Color.white));
            MergeTracked(go.transform, "CaixinhaFundida", parts, true, box.Meshes);
            // Halo de luz sob a caixinha: marca o ponto de coleta no chao
            var halo = Visuals.Cylinder("HaloCaixinha", go.transform,
                new Vector3(0f, -0.78f, 0f),
                new Vector3(1.75f, 0.04f, 1.75f), orange);
            halo.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(1f, 0.66f, 0.25f, 0.38f));
            Visuals.NoShadow(halo, true);
            box.Halo = halo.transform;
            // Brilhinhos orbitando em volta, contra a rotacao da caixa
            var sparkleRoot = new GameObject("BrilhosCaixinha");
            sparkleRoot.transform.SetParent(go.transform, false);
            var sparkleParts = new List<GameObject>();
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f;
                var sparkle = Visuals.Sphere("Brilhinho", sparkleRoot.transform,
                    new Vector3(Mathf.Cos(a) * 0.85f,
                        (i % 2 == 0 ? 0.35f : -0.30f), Mathf.Sin(a) * 0.85f),
                    Vector3.one * 0.14f, new Color(1f, 0.88f, 0.55f));
                sparkle.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.82f, 0.45f), 1.8f);
                Visuals.NoShadow(sparkle, true);
                sparkleParts.Add(sparkle);
            }
            MergeTracked(sparkleRoot.transform, "BrilhosFundidos",
                sparkleParts, false, box.Meshes);
            box.Sparkles = sparkleRoot.transform;
            return box;
        }

        // Destroi tudo que este manager criou e esvazia as listas
        // (fake-null incluso: Go ja destruido por fora so sai da lista).
        void DestroySpawned()
        {
            foreach (var b in _boxes)
                if (b != null) DestroyTracked(b.Go, b.Meshes);
            foreach (var p in _puddles)
                if (p != null) DestroyTracked(p.Go, p.Meshes);
            foreach (var p in _projectiles)
                if (p != null) DestroyTracked(p.Go, p.Meshes);
            _boxes.Clear();
            _puddles.Clear();
            _projectiles.Clear();
            StopEffects();
        }

        void StopEffects()
        {
            foreach (var ring in _rings)
                if (ring != null && ring.Go != null)
                {
                    ring.Life = 0f;
                    ring.Go.SetActive(false);
                }
            foreach (var burst in _bursts)
                if (burst != null && burst.Go != null)
                {
                    burst.Life = 0f;
                    burst.Go.SetActive(false);
                }
        }

        void OnDestroy()
        {
            // Caixinhas/pocas/projeteis sao filhos do root, nao daqui:
            // sem isto, destruir o manager deixava tudo orfao na cena.
            DestroySpawned();
            foreach (var ring in _rings)
            {
                if (ring == null) continue;
                if (ring.Go != null) Destroy(ring.Go);
                if (ring.Mat != null) Destroy(ring.Mat);
            }
            foreach (var burst in _bursts)
            {
                if (burst == null) continue;
                if (burst.Go != null) Destroy(burst.Go);
                if (burst.Mat != null) Destroy(burst.Mat);
            }
            _rings.Clear();
            _bursts.Clear();
        }

        public void Reset()
        {
            for (int i = _boxes.Count - 1; i >= 0; i--)
            {
                var b = _boxes[i];
                if (b == null || b.Go == null) { _boxes.RemoveAt(i); continue; }
                b.Respawn = 0f;
                b.Pop = 0.35f;
                b.Go.SetActive(true);
                Vector3 p = b.Go.transform.position;
                b.Go.transform.position = new Vector3(p.x, b.BaseY, p.z);
                b.Go.transform.localScale = Vector3.one;
            }
            foreach (var p in _puddles)
                if (p != null) DestroyTracked(p.Go, p.Meshes);
            foreach (var p in _projectiles)
                if (p != null) DestroyTracked(p.Go, p.Meshes);
            _puddles.Clear();
            _projectiles.Clear();
            StopEffects();
            // Ninguem comeca a corrida com item/roleta da anterior.
            if (_karts != null)
                foreach (var kart in _karts)
                    if (kart != null)
                    {
                        kart.HeldItem = ItemKind.None;
                        kart.ItemRoulette = 0f;
                    }
        }

        ItemKind RollItem(int position)
        {
            // Fortes somam ~2% em 1o, ~32% em 4o, ~68% em 8o (mesma ideia da versao navegador).
            double strong = position <= 1 ? 0.02 : position == 2 ? 0.10 : position == 3 ? 0.20
                : position == 4 ? 0.32 : position == 5 ? 0.44 : position == 6 ? 0.55
                : position == 7 ? 0.63 : 0.68;
            double r = _rng.NextDouble();
            if (r < strong)
            {
                double s = _rng.NextDouble();
                return s < 0.37 ? ItemKind.MaoDoAmor : s < 0.67 ? ItemKind.Miado : ItemKind.Cochilo;
            }
            double w = _rng.NextDouble();
            if (position <= 2) return w < 0.65 ? ItemKind.AguinhaPlanta : w < 0.95 ? ItemKind.AguinhaAzul : ItemKind.Sache;
            return w < 0.38 ? ItemKind.Sache : w < 0.70 ? ItemKind.AguinhaAzul : ItemKind.AguinhaPlanta;
        }

        // --- Piscinas de efeitos (aneis e respingos) ---

        RingFx CreateRing()
        {
            var go = Visuals.Cylinder("AnelItem", _root, Vector3.zero,
                new Vector3(1f, 0.05f, 1f), Color.white);
            var mat = Visuals.UniqueTransparent(Color.white);
            mat.EnableKeyword("_EMISSION");
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Visuals.NoShadow(go, true);
            go.SetActive(false);
            return new RingFx { Go = go, Mat = mat };
        }

        RingFx NextRing()
        {
            if (_rings.Count < RingCap)
            {
                var created = CreateRing();
                _rings.Add(created);
                return created;
            }
            var ring = _rings[_ringNext];
            _ringNext = (_ringNext + 1) % RingCap;
            // Root recriado entre corridas mata os filhos da piscina:
            // recria no lugar em vez de efeito morto para sempre
            if (ring.Go == null)
            {
                var recreated = CreateRing();
                ring.Go = recreated.Go;
                if (ring.Mat != null) Destroy(ring.Mat);
                ring.Mat = recreated.Mat;
            }
            return ring;
        }

        void SpawnRing(Vector3 pos, Color color, float from, float to,
            float life, float alpha)
        {
            if (_root == null) return;
            var ring = NextRing();
            if (ring.Go == null) return;
            ring.Go.transform.position = pos;
            ring.Go.transform.localScale = new Vector3(from, 0.05f, from);
            ring.From = from;
            ring.To = to;
            ring.Life = life;
            ring.MaxLife = life;
            ring.Alpha = alpha;
            ring.Mat.color = new Color(color.r, color.g, color.b, alpha);
            ring.Mat.SetColor("_EmissionColor", color * 1.4f);
            ring.Go.SetActive(true);
        }

        BurstFx CreateBurst()
        {
            var go = Visuals.Sphere("RespingoItem", _root, Vector3.zero,
                Vector3.one * 0.25f, Color.white);
            var mat = Visuals.UniqueTransparent(Color.white);
            mat.EnableKeyword("_EMISSION");
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Visuals.NoShadow(go, true);
            go.SetActive(false);
            return new BurstFx { Go = go, Mat = mat };
        }

        BurstFx NextBurst()
        {
            if (_bursts.Count < BurstCap)
            {
                var created = CreateBurst();
                _bursts.Add(created);
                return created;
            }
            var burst = _bursts[_burstNext];
            _burstNext = (_burstNext + 1) % BurstCap;
            if (burst.Go == null)
            {
                var recreated = CreateBurst();
                burst.Go = recreated.Go;
                if (burst.Mat != null) Destroy(burst.Mat);
                burst.Mat = recreated.Mat;
            }
            return burst;
        }

        void SpawnBurstOne(Vector3 pos, Vector3 vel, Color color,
            float life, float size, float gravity, float alpha)
        {
            if (_root == null) return;
            var burst = NextBurst();
            if (burst.Go == null) return;
            burst.Go.transform.position = pos;
            burst.Go.transform.localScale = Vector3.one * size;
            burst.Vel = vel;
            burst.Life = life;
            burst.MaxLife = life;
            burst.Size = size;
            burst.Gravity = gravity;
            burst.Alpha = alpha;
            burst.Mat.color = new Color(color.r, color.g, color.b, alpha);
            burst.Mat.SetColor("_EmissionColor", color * 0.9f);
            burst.Go.SetActive(true);
        }

        // Respingo em leque: direcao principal + espalhamento deterministico
        // pela fase (sem Random por frame, sem alocacao)
        void SpawnBurst(Vector3 pos, Vector3 dir, Color color, int count,
            float speed, float up, float life, float size, float gravity,
            float alpha)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f + _clock * 3f;
                Vector3 spread = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))
                    * speed * 0.55f;
                Vector3 vel = dir * speed + spread
                    + Vector3.up * (up * (0.7f + (i % 3) * 0.25f));
                SpawnBurstOne(pos, vel, color,
                    life * (0.8f + (i % 4) * 0.12f), size, gravity, alpha);
            }
        }

        void UpdateEffects(float dt)
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                var ring = _rings[i];
                if (ring == null || ring.Go == null || ring.Life <= 0f) continue;
                ring.Life -= dt;
                if (ring.Life <= 0f) { ring.Go.SetActive(false); continue; }
                float t = 1f - ring.Life / ring.MaxLife;
                float ease = 1f - (1f - t) * (1f - t);
                float scale = ring.From + (ring.To - ring.From) * ease;
                ring.Go.transform.localScale = new Vector3(scale, 0.05f, scale);
                Color c = ring.Mat.color;
                c.a = ring.Alpha * (1f - t);
                ring.Mat.color = c;
            }
            for (int i = 0; i < _bursts.Count; i++)
            {
                var burst = _bursts[i];
                if (burst == null || burst.Go == null || burst.Life <= 0f) continue;
                burst.Life -= dt;
                if (burst.Life <= 0f) { burst.Go.SetActive(false); continue; }
                float t = 1f - burst.Life / burst.MaxLife;
                burst.Vel += Vector3.up * (burst.Gravity * dt);
                burst.Go.transform.position += burst.Vel * dt;
                burst.Go.transform.localScale =
                    Vector3.one * (burst.Size * (1f - t * 0.55f));
                Color c = burst.Mat.color;
                c.a = burst.Alpha * (1f - t);
                burst.Mat.color = c;
            }
        }

        public void Tick(float dt, bool racing)
        {
            // dt saneado: engasgo/background nao teleporta projetil nem
            // expira poca de uma vez; NaN/negativo vira frame parado.
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            else if (dt > 0.05f) dt = 0.05f;
            _clock += dt;
            UpdateEffects(dt);
            if (_karts == null) return;
            for (int bi = _boxes.Count - 1; bi >= 0; bi--)
            {
                var b = _boxes[bi];
                if (b == null || b.Go == null) { _boxes.RemoveAt(bi); continue; }
                if (b.Respawn > 0f)
                {
                    b.Respawn -= dt;
                    if (b.Respawn <= 0f)
                    {
                        b.Go.SetActive(true);
                        b.Pop = 0.35f; // nasce estourando de volta
                        SpawnRing(b.Go.transform.position
                            + Vector3.down * 0.7f,
                            new Color(1f, 0.72f, 0.40f),
                            0.6f, 2.0f, 0.40f, 0.45f);
                    }
                    continue;
                }
                b.Go.transform.Rotate(0f, 90f * dt, 0f);
                // Balanco de brinquedo: inclina de leve enquanto gira
                Vector3 euler = b.Go.transform.localEulerAngles;
                b.Go.transform.localRotation = Quaternion.Euler(
                    Mathf.Sin(_clock * 2.0f + b.Phase) * 7f, euler.y,
                    Mathf.Cos(_clock * 1.7f + b.Phase) * 7f);
                // Altura absoluta a partir da base: integrar o seno
                // (position += sin*dt) derivava a caixinha metros para
                // cima/baixo ao longo dos ciclos de respawn e das
                // corridas, porque o Reset nao restaurava o Y.
                Vector3 bp = b.Go.transform.position;
                b.Go.transform.position = new Vector3(bp.x,
                    b.BaseY + Mathf.Sin(_clock * 2.4f + b.Phase) * 0.12f, bp.z);
                float popK = 1f;
                if (b.Pop > 0f)
                {
                    b.Pop -= dt;
                    float t = 1f - Mathf.Max(0f, b.Pop) / 0.35f;
                    float u = t - 1f;
                    popK = Mathf.Max(0.01f,
                        1f + 2.70158f * u * u * u + 1.70158f * u * u);
                }
                float pulse = 1f + Mathf.Sin(_clock * 3.1f + b.Phase) * 0.035f;
                b.Go.transform.localScale = Vector3.one * (popK * pulse);
                if (b.Halo != null)
                {
                    float haloScale = 1f
                        + Mathf.Sin(_clock * 3.1f + b.Phase + 1.2f) * 0.10f;
                    b.Halo.localScale = new Vector3(1.75f * haloScale,
                        0.04f, 1.75f * haloScale);
                }
                if (b.Sparkles != null)
                    b.Sparkles.Rotate(0f, -150f * dt, 0f);
                if (!racing) continue;
                // Quem estiver mais perto leva a caixinha (antes o primeiro da
                // lista - sempre o jogador - ganhava todo empate no mesmo frame).
                KartController best = null;
                float bestDist = 1.7f;
                foreach (var kart in _karts)
                {
                    if (kart == null || kart.Finished || kart.HeldItem != ItemKind.None || kart.ItemRoulette > 0f) continue;
                    // Altura conta: passar por baixo/por cima da caixinha
                    // (outro nivel da pista) nao pega item.
                    if (Mathf.Abs(kart.transform.position.y - b.Go.transform.position.y) >= 2.5f) continue;
                    Vector3 d = kart.transform.position - b.Go.transform.position;
                    d.y = 0f;
                    if (d.magnitude < bestDist) { bestDist = d.magnitude; best = kart; }
                }
                if (best != null)
                {
                    best.HeldItem = RollItem(best.Position);
                    best.ItemRoulette = 0.9f;
                    GameAudio.PlayItemBoxPickup(best.IsPlayer);
                    if (best.IsPlayer) GameAudio.PlayRoulette(0.9f);
                    // Coleta estoura em anel duplo, respingos laranja e
                    // uma coluninha de brilhos rosa subindo (passada 4:
                    // so visual, piscina e tempos de jogo intactos)
                    SpawnRing(b.Go.transform.position + Vector3.down * 0.7f,
                        new Color(1f, 0.66f, 0.25f), 1.2f, 3.4f, 0.45f, 0.55f);
                    SpawnRing(b.Go.transform.position + Vector3.down * 0.55f,
                        new Color(1f, 0.55f, 0.70f), 0.7f, 2.2f, 0.60f, 0.50f);
                    SpawnBurst(b.Go.transform.position, Vector3.zero,
                        new Color(1f, 0.72f, 0.35f), 10, 2.2f, 2.6f,
                        0.55f, 0.24f, -7f, 0.85f);
                    SpawnBurst(b.Go.transform.position + Vector3.up * 0.3f,
                        Vector3.zero, new Color(1f, 0.72f, 0.85f),
                        6, 0.7f, 4.2f, 0.70f, 0.20f, -3f, 0.85f);
                    b.Respawn = 6f;
                    b.Go.SetActive(false);
                }
            }

            for (int i = _puddles.Count - 1; i >= 0; i--)
            {
                var p = _puddles[i];
                if (p == null || p.Go == null) { _puddles.RemoveAt(i); continue; }
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    DestroyTracked(p.Go, p.Meshes);
                    _puddles.RemoveAt(i);
                    continue;
                }
                // Poca viva: respira de leve, bolhinhas sobem e desce, e
                // no fim da vida encolhe e afunda em vez de sumir seca
                float endK = Mathf.Clamp01(p.Life / 1.5f);
                float puddleScale = (0.55f + 0.45f * endK)
                    * (1f + Mathf.Sin(_clock * 2.5f + p.Phase) * 0.03f);
                p.Go.transform.localScale =
                    new Vector3(puddleScale, 1f, puddleScale);
                if (p.Bubbles != null)
                    p.Bubbles.localPosition = new Vector3(0f,
                        0.05f + Mathf.Sin(_clock * 3.4f + p.Phase) * 0.045f, 0f);
                if (!racing) continue; // fora da corrida so expira, nao gira ninguem
                foreach (var kart in _karts)
                {
                    if (kart == null || kart == p.Owner || kart.Finished) continue;
                    if (Mathf.Abs(kart.transform.position.y - p.Go.transform.position.y) >= 2.5f)
                    { p.Slipped.Remove(kart); continue; }
                    Vector3 d = kart.transform.position - p.Go.transform.position;
                    d.y = 0f;
                    if (d.magnitude >= 1.6f) { p.Slipped.Remove(kart); continue; }
                    if (kart.IsInvincible || kart.IsSpinning || p.Slipped.Contains(kart)) continue;
                    if (kart.ApplySpin(1.2f))
                    {
                        p.Slipped.Add(kart);
                        GameAudio.PlayPlantaSlip(kart.IsPlayer);
                        SpawnBurst(p.Go.transform.position + Vector3.up * 0.25f,
                            Vector3.zero, new Color(0.55f, 0.95f, 0.60f),
                            10, 2.4f, 3.0f, 0.55f, 0.24f, -8f, 0.85f);
                        SpawnRing(p.Go.transform.position + Vector3.up * 0.08f,
                            new Color(0.45f, 0.92f, 0.55f),
                            1.0f, 3.0f, 0.45f, 0.50f);
                    }
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pr = _projectiles[i];
                if (pr == null || pr.Go == null) { _projectiles.RemoveAt(i); continue; }
                pr.Life -= dt;
                bool dead = pr.Life <= 0f;
                bool hit = false;
                if (pr.Target != null && !pr.Target.Finished)
                {
                    Vector3 to = pr.Target.transform.position + Vector3.up * 0.7f - pr.Go.transform.position;
                    Vector3 desired = to.normalized * 34f;
                    pr.Velocity = Vector3.Lerp(pr.Velocity, desired, 1f - Mathf.Exp(-3.2f * dt));
                    if (to.magnitude < 1.8f)
                    {
                        if (racing && pr.Target.ApplySpin(1.3f))
                            GameAudio.PlaySacheHit(pr.Target.IsPlayer);
                        dead = true;
                        hit = true;
                    }
                }
                pr.Go.transform.position += pr.Velocity * dt;
                // Sache rodopiando de verdade (gira e cambalhota), com o
                // halo pulsando e rastro de bolinhas laranja/creme
                pr.Go.transform.Rotate(260f * dt, 420f * dt, 140f * dt);
                if (pr.Halo != null)
                {
                    float haloScale = 1.45f
                        + Mathf.Sin(_clock * 11f + pr.Phase) * 0.18f;
                    pr.Halo.localScale = Vector3.one * haloScale;
                }
                pr.TrailTimer -= dt;
                if (pr.TrailTimer <= 0f && !dead)
                {
                    pr.TrailTimer = 0.028f;
                    bool creamTrail = ((int)(_clock * 36f + pr.Phase) % 2) == 0;
                    SpawnBurstOne(pr.Go.transform.position,
                        -pr.Velocity * 0.06f + Vector3.up * 0.4f,
                        creamTrail ? new Color(1f, 0.92f, 0.75f)
                            : new Color(1f, 0.66f, 0.28f),
                        0.45f, 0.30f, 0f, 0.50f);
                }
                if (dead)
                {
                    SpawnBurst(pr.Go.transform.position, Vector3.zero,
                        new Color(1f, 0.68f, 0.30f), hit ? 14 : 7,
                        2.6f, 2.8f, 0.60f, 0.26f, -7f, 0.90f);
                    if (hit)
                    {
                        SpawnRing(pr.Go.transform.position + Vector3.down * 0.5f,
                            new Color(1f, 0.66f, 0.25f), 1.0f, 3.2f, 0.45f, 0.55f);
                        SpawnRing(pr.Go.transform.position + Vector3.down * 0.35f,
                            new Color(1f, 0.88f, 0.55f), 0.6f, 2.0f, 0.60f, 0.50f);
                        SpawnBurst(pr.Go.transform.position + Vector3.up * 0.4f,
                            Vector3.zero, new Color(1f, 0.92f, 0.70f),
                            6, 1.4f, 3.4f, 0.65f, 0.20f, -5f, 0.85f);
                    }
                    DestroyTracked(pr.Go, pr.Meshes);
                    _projectiles.RemoveAt(i);
                }
            }
        }

        // Rival mais proximo a frente; maxGap limita o alcance em metros
        // de progresso (cochilo/sache nao acertam quem esta a meia pista).
        KartController RivalAhead(KartController kart, float maxGap = float.MaxValue)
        {
            if (kart == null || _karts == null) return null;
            KartController best = null;
            float bestGap = float.MaxValue;
            foreach (var other in _karts)
            {
                if (other == null || other == kart || other.Finished) continue;
                float gap = other.TotalProgress - kart.TotalProgress;
                if (float.IsNaN(gap)) continue;
                if (gap > 0f && gap <= maxGap && gap < bestGap) { bestGap = gap; best = other; }
            }
            return best;
        }

        Puddle BuildPuddle(KartController owner, Vector3 p)
        {
            var go = new GameObject("PocaPlanta");
            go.transform.SetParent(_root, false);
            go.transform.position = p + Vector3.up * 0.06f;
            var puddle = new Puddle
            {
                Go = go,
                Owner = owner,
                Life = 14f,
                Phase = Mathf.Abs(p.x * 1.3f + p.z * 1.9f) % 6.28f,
            };
            // Aguinha de planta em camadas: lamina translucida, miolo
            // envernizado clarinho, borda de gotinhas, folhinhas boiando
            // e bolhinhas — a poca le como agua de vasinho derramada
            Color green = new Color(0.35f, 0.80f, 0.45f);
            var outer = Visuals.Cylinder("PocaFora", go.transform,
                Vector3.zero, new Vector3(3.25f, 0.05f, 3.25f), green);
            outer.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(0.35f, 0.82f, 0.48f, 0.55f));
            Visuals.NoShadow(outer, true);
            var inner = Visuals.Cylinder("PocaDentro", go.transform,
                new Vector3(0f, 0.025f, 0f),
                new Vector3(2.45f, 0.06f, 2.45f),
                new Color(0.55f, 0.92f, 0.60f));
            inner.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Glossy(new Color(0.55f, 0.92f, 0.60f));
            Visuals.NoShadow(inner, true);
            var parts = new List<GameObject>();
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                float radius = 1.42f + (i % 2) * 0.14f;
                parts.Add(Visuals.Sphere("GotinhaBorda", go.transform,
                    new Vector3(Mathf.Cos(a) * radius, 0.05f,
                        Mathf.Sin(a) * radius),
                    new Vector3(0.36f, 0.16f, 0.36f), green));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + 0.7f;
                var leaf = Visuals.Sphere("Folhinha", go.transform,
                    new Vector3(Mathf.Cos(a) * 0.72f, 0.09f,
                        Mathf.Sin(a) * 0.72f),
                    new Vector3(0.55f, 0.10f, 0.30f),
                    new Color(0.18f, 0.55f, 0.28f));
                leaf.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                parts.Add(leaf);
            }
            foreach (var part in parts) Visuals.NoShadow(part, true);
            MergeTracked(go.transform, "PocaFundida", parts, false, puddle.Meshes);
            var bubbleRoot = new GameObject("BolhinhasPoca");
            bubbleRoot.transform.SetParent(go.transform, false);
            var bubbleParts = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f;
                float radius = 0.35f + (i % 3) * 0.34f;
                var bubble = Visuals.Sphere("Bolhinha", bubbleRoot.transform,
                    new Vector3(Mathf.Cos(a) * radius, 0.10f,
                        Mathf.Sin(a) * radius),
                    Vector3.one * (0.16f + (i % 3) * 0.05f),
                    new Color(0.85f, 1f, 0.88f));
                bubble.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(0.75f, 0.98f, 0.80f), 0.9f);
                Visuals.NoShadow(bubble, true);
                bubbleParts.Add(bubble);
            }
            MergeTracked(bubbleRoot.transform, "BolhasFundidas",
                bubbleParts, false, puddle.Meshes);
            puddle.Bubbles = bubbleRoot.transform;
            return puddle;
        }

        void BuildProjectileVisual(Projectile projectile)
        {
            var go = projectile.Go;
            // Sache de verdade: pacotinho laranja com selo serrilhado em
            // cima e embaixo, rotulo creme, patinha branca e halo quente
            Color orange = new Color(0.98f, 0.62f, 0.20f);
            Color pink = new Color(0.95f, 0.30f, 0.45f);
            Color cream = new Color(0.99f, 0.96f, 0.88f);
            var parts = new List<GameObject>();
            parts.Add(Visuals.WithMaterial(Visuals.Box("Sache", go.transform,
                Vector3.zero, new Vector3(0.85f, 1.05f, 0.28f), orange),
                Visuals.Glossy(orange)));
            parts.Add(Visuals.Box("SacheFita", go.transform,
                new Vector3(0f, 0.45f, 0f),
                new Vector3(0.90f, 0.22f, 0.32f), pink));
            parts.Add(Visuals.Box("SacheSeloBaixo", go.transform,
                new Vector3(0f, -0.50f, 0f),
                new Vector3(0.90f, 0.16f, 0.32f), pink));
            for (int i = -2; i <= 2; i++)
            {
                parts.Add(Visuals.Box("SerrilhaSache", go.transform,
                    new Vector3(i * 0.18f, 0.60f, 0f),
                    new Vector3(0.10f, 0.10f, 0.30f), pink));
                parts.Add(Visuals.Box("SerrilhaSache", go.transform,
                    new Vector3(i * 0.18f, -0.62f, 0f),
                    new Vector3(0.10f, 0.10f, 0.30f), pink));
            }
            parts.Add(Visuals.Box("RotuloSache", go.transform,
                new Vector3(0f, -0.05f, 0.155f),
                new Vector3(0.62f, 0.62f, 0.04f), cream));
            parts.Add(Visuals.Sphere("PatinhaSache", go.transform,
                new Vector3(0f, -0.14f, 0.20f),
                new Vector3(0.36f, 0.30f, 0.10f), orange));
            for (int t = -1; t <= 1; t++)
                parts.Add(Visuals.Sphere("DedinhoSache", go.transform,
                    new Vector3(t * 0.19f, 0.12f, 0.20f),
                    new Vector3(0.15f, 0.19f, 0.09f), orange));
            foreach (var part in parts) Visuals.NoShadow(part, true);
            MergeTracked(go.transform, "SacheFundido", parts, false,
                projectile.Meshes);
            var halo = Visuals.Sphere("HaloSache", go.transform, Vector3.zero,
                Vector3.one * 1.45f, orange);
            halo.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(1f, 0.68f, 0.30f, 0.20f));
            Visuals.NoShadow(halo, true);
            projectile.Halo = halo.transform;
        }

        public void UseItem(KartController kart)
        {
            // Girando/dormindo nao usa (guardava o item em vez de desperdicar
            // turbo/cochilo); kart que ja terminou tambem nao interfere.
            if (kart == null || kart.HeldItem == ItemKind.None || kart.ItemRoulette > 0f
                || kart.Finished || kart.IsSpinning || kart.IsSleeping) return;
            ItemKind kind = kart.HeldItem;
            // O item so e consumido quando o efeito acontece de verdade:
            // cochilo/miado sem ninguem afetado (alvo longe, todos
            // invenciveis) e sache sem alvo ficam guardados, sem som.
            switch (kind)
            {
                case ItemKind.AguinhaAzul:
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    kart.ApplyBoost(2.4f);
                    // Turbo de aguinha azul: anel azul e gotinhas para tras
                    SpawnRing(kart.transform.position + Vector3.up * 0.10f,
                        new Color(0.30f, 0.68f, 1f), 1.4f, 4.2f, 0.55f, 0.60f);
                    SpawnRing(kart.transform.position + Vector3.up * 0.22f,
                        new Color(0.70f, 0.90f, 1f), 0.9f, 2.8f, 0.70f, 0.50f);
                    SpawnBurst(kart.transform.position + Vector3.up * 0.55f,
                        -kart.Forward, new Color(0.45f, 0.78f, 1f),
                        14, 4.5f, 2.2f, 0.60f, 0.24f, -9f, 0.90f);
                    break;
                case ItemKind.AguinhaPlanta:
                {
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    Vector3 p = kart.transform.position - kart.Forward * 2.4f;
                    _puddles.Add(BuildPuddle(kart, p));
                    SpawnRing(p + Vector3.up * 0.10f,
                        new Color(0.40f, 0.90f, 0.52f), 1.2f, 3.6f, 0.50f, 0.55f);
                    SpawnBurst(p + Vector3.up * 0.30f, Vector3.zero,
                        new Color(0.55f, 0.95f, 0.60f), 12, 2.0f, 3.2f,
                        0.60f, 0.24f, -8f, 0.90f);
                    break;
                }
                case ItemKind.Sache:
                {
                    // Alcance de 70 m de progresso: liderando ou com o
                    // rival longe demais, guarda (o sache nao voaria a
                    // pista inteira atras de ninguem).
                    var target = RivalAhead(kart, 70f);
                    if (target == null) break;
                    var go = new GameObject("SacheVoador");
                    go.transform.SetParent(_root, false);
                    go.transform.position = kart.transform.position + kart.Forward * 2f + Vector3.up * 0.9f;
                    // Registra ANTES de montar o visual: se a montagem
                    // falhar, o catch destroi o objeto e devolve o item
                    // em vez de deixar um sache orfao e invisivel voando.
                    var projectile = new Projectile
                    {
                        Go = go, Owner = kart, Target = target,
                        Velocity = kart.Forward * 30f + Vector3.up * 2f, Life = 7f,
                        Phase = Mathf.Abs(go.transform.position.x) % 6.28f,
                    };
                    _projectiles.Add(projectile);
                    try
                    {
                        BuildProjectileVisual(projectile);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[ItemManager] sache nao montou: " + e.Message);
                        _projectiles.Remove(projectile);
                        DestroyTracked(go, projectile.Meshes);
                        break; // item continua guardado
                    }
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    SpawnBurst(go.transform.position, kart.Forward,
                        new Color(1f, 0.72f, 0.35f), 6, 2.0f, 1.2f,
                        0.45f, 0.24f, -4f, 0.85f);
                    break;
                }
                case ItemKind.MaoDoAmor:
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    kart.ApplyInvincible(7f);
                    kart.ApplyBoost(0.8f);
                    // Explosao rosa de carinho (a aura orbitando e do
                    // KartVisual, girada pelo KartController)
                    SpawnRing(kart.transform.position + Vector3.up * 0.10f,
                        new Color(1f, 0.52f, 0.74f), 1.4f, 5.0f, 0.70f, 0.65f);
                    SpawnBurst(kart.transform.position + Vector3.up * 0.80f,
                        Vector3.zero, new Color(1f, 0.62f, 0.80f),
                        16, 2.2f, 3.4f, 0.95f, 0.27f, -1.5f, 0.90f);
                    break;
                case ItemKind.Miado:
                {
                    bool affected = false;
                    if (_karts != null)
                        foreach (var other in _karts)
                            if (other != null && other != kart && !other.Finished
                                && other.ApplyShrink(6f))
                            {
                                affected = true;
                                if (other.IsPlayer) GameAudio.PlayShrink(true);
                            }
                    if (!affected) break; // ninguem encolheu: guarda o miado
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    // Onda sonora violeta saindo de quem miou para a pista
                    // inteira (o anel de setinhas em quem encolheu e do
                    // KartVisual)
                    SpawnRing(kart.transform.position + Vector3.up * 0.35f,
                        new Color(0.72f, 0.45f, 0.98f), 1.6f, 11f, 0.80f, 0.55f);
                    SpawnRing(kart.transform.position + Vector3.up * 0.35f,
                        new Color(0.85f, 0.65f, 1f), 1.0f, 7f, 0.65f, 0.50f);
                    SpawnBurst(kart.transform.position + Vector3.up * 1.4f,
                        Vector3.zero, new Color(0.80f, 0.60f, 1f),
                        16, 4.0f, 1.6f, 0.70f, 0.26f, -2f, 0.90f);
                    break;
                }
                case ItemKind.Cochilo:
                {
                    var target = RivalAhead(kart, 70f);
                    // Sem alvo no alcance ou alvo imune: guarda o cochilo.
                    if (target == null || !target.ApplySleep(2.2f)) break;
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    GameAudio.PlayCochiloHit(target.IsPlayer);
                    // Nuvenzinha indigo caindo sobre o alvo (o Zzz e a
                    // pose desabada sao do KartVisual dele)
                    SpawnRing(target.transform.position + Vector3.up * 0.10f,
                        new Color(0.45f, 0.52f, 0.95f), 1.2f, 3.4f, 0.60f, 0.55f);
                    SpawnBurst(target.transform.position + Vector3.up * 2.2f,
                        Vector3.zero, new Color(0.58f, 0.66f, 1f),
                        10, 1.2f, 0.4f, 1.0f, 0.28f, -0.8f, 0.85f);
                    break;
                }
            }
        }
    }
}
