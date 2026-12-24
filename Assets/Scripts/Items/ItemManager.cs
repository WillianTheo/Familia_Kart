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

    /// <summary>Caixinhas de sache, roleta por posicao e os seis itens customizados.</summary>
    public class ItemManager : MonoBehaviour
    {
        class Box { public GameObject Go; public float Respawn; public float BaseY; }
        class Puddle
        {
            public GameObject Go; public KartController Owner; public float Life;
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
        }

        readonly List<Box> _boxes = new List<Box>();
        readonly List<Puddle> _puddles = new List<Puddle>();
        readonly List<Projectile> _projectiles = new List<Projectile>();
        List<KartController> _karts;
        Transform _root;
        // Sem semente fixa: com semente, a sequencia da roleta era a mesma
        // em toda abertura do jogo.
        readonly System.Random _rng = new System.Random();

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
                    var go = new GameObject("CaixinhaSache");
                    go.transform.SetParent(root, false);
                    go.transform.position = p + Vector3.up * 0.85f;
                    // Caixinha de sache envernizada, com fita e patinha em relevo
                    Visuals.WithMaterial(Visuals.Box("Caixa", go.transform, Vector3.zero,
                        new Vector3(1.1f, 1.1f, 1.1f), new Color(0.98f, 0.62f, 0.20f)),
                        Visuals.Glossy(new Color(0.98f, 0.62f, 0.20f)));
                    Visuals.Box("Fita", go.transform, Vector3.zero, new Vector3(1.16f, 0.30f, 1.16f),
                        new Color(0.95f, 0.30f, 0.45f));
                    Visuals.Box("FitaCruzada", go.transform, Vector3.zero, new Vector3(0.30f, 1.16f, 1.16f),
                        new Color(0.95f, 0.30f, 0.45f));
                    Visuals.Sphere("Patinha", go.transform, new Vector3(0f, 0.62f, 0f),
                        new Vector3(0.55f, 0.22f, 0.55f), Color.white);
                    Visuals.Sphere("PatinhaFrente", go.transform, new Vector3(0f, 0f, 0.58f),
                        new Vector3(0.50f, 0.42f, 0.16f), Color.white);
                    _boxes.Add(new Box { Go = go, Respawn = 0f, BaseY = go.transform.position.y });
                }
            }
        }

        // Destroi tudo que este manager criou e esvazia as listas
        // (fake-null incluso: Go ja destruido por fora so sai da lista).
        void DestroySpawned()
        {
            foreach (var b in _boxes) if (b != null && b.Go != null) Destroy(b.Go);
            foreach (var p in _puddles) if (p != null && p.Go != null) Destroy(p.Go);
            foreach (var p in _projectiles) if (p != null && p.Go != null) Destroy(p.Go);
            _boxes.Clear();
            _puddles.Clear();
            _projectiles.Clear();
        }

        void OnDestroy()
        {
            // Caixinhas/pocas/projeteis sao filhos do root, nao daqui:
            // sem isto, destruir o manager deixava tudo orfao na cena.
            DestroySpawned();
        }

        public void Reset()
        {
            for (int i = _boxes.Count - 1; i >= 0; i--)
            {
                var b = _boxes[i];
                if (b == null || b.Go == null) { _boxes.RemoveAt(i); continue; }
                b.Respawn = 0f;
                b.Go.SetActive(true);
                Vector3 p = b.Go.transform.position;
                b.Go.transform.position = new Vector3(p.x, b.BaseY, p.z);
            }
            foreach (var p in _puddles) if (p != null && p.Go != null) Destroy(p.Go);
            foreach (var p in _projectiles) if (p != null && p.Go != null) Destroy(p.Go);
            _puddles.Clear();
            _projectiles.Clear();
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

        public void Tick(float dt, bool racing)
        {
            // dt saneado: engasgo/background nao teleporta projetil nem
            // expira poca de uma vez; NaN/negativo vira frame parado.
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            else if (dt > 0.05f) dt = 0.05f;
            if (_karts == null) return;
            for (int bi = _boxes.Count - 1; bi >= 0; bi--)
            {
                var b = _boxes[bi];
                if (b == null || b.Go == null) { _boxes.RemoveAt(bi); continue; }
                if (b.Respawn > 0f)
                {
                    b.Respawn -= dt;
                    if (b.Respawn <= 0f) b.Go.SetActive(true);
                    continue;
                }
                b.Go.transform.Rotate(0f, 90f * dt, 0f);
                // Altura absoluta a partir da base: integrar o seno
                // (position += sin*dt) derivava a caixinha metros para
                // cima/baixo ao longo dos ciclos de respawn e das
                // corridas, porque o Reset nao restaurava o Y.
                Vector3 bp = b.Go.transform.position;
                b.Go.transform.position = new Vector3(bp.x,
                    b.BaseY + Mathf.Sin(Time.time * 2.4f + bp.x) * 0.12f, bp.z);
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
                    b.Respawn = 6f;
                    b.Go.SetActive(false);
                }
            }

            for (int i = _puddles.Count - 1; i >= 0; i--)
            {
                var p = _puddles[i];
                if (p == null || p.Go == null) { _puddles.RemoveAt(i); continue; }
                p.Life -= dt;
                if (p.Life <= 0f) { Destroy(p.Go); _puddles.RemoveAt(i); continue; }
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
                    }
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pr = _projectiles[i];
                if (pr == null || pr.Go == null) { _projectiles.RemoveAt(i); continue; }
                pr.Life -= dt;
                bool dead = pr.Life <= 0f;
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
                    }
                }
                pr.Go.transform.position += pr.Velocity * dt;
                pr.Go.transform.Rotate(0f, 420f * dt, 0f);
                if (dead) { Destroy(pr.Go); _projectiles.RemoveAt(i); }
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
                    break;
                case ItemKind.AguinhaPlanta:
                {
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    Vector3 p = kart.transform.position - kart.Forward * 2.4f;
                    var go = Visuals.Cylinder("PocaPlanta", _root, p + Vector3.up * 0.06f,
                        new Vector3(3.0f, 0.08f, 3.0f), new Color(0.35f, 0.80f, 0.45f));
                    _puddles.Add(new Puddle { Go = go, Owner = kart, Life = 14f });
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
                        Velocity = kart.Forward * 30f + Vector3.up * 2f, Life = 7f
                    };
                    _projectiles.Add(projectile);
                    try
                    {
                        Visuals.Box("Sache", go.transform, Vector3.zero, new Vector3(0.85f, 1.05f, 0.28f),
                            new Color(0.98f, 0.62f, 0.20f));
                        Visuals.Box("SacheFita", go.transform, new Vector3(0f, 0.45f, 0f),
                            new Vector3(0.9f, 0.22f, 0.32f), new Color(0.95f, 0.30f, 0.45f));
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[ItemManager] sache nao montou: " + e.Message);
                        _projectiles.Remove(projectile);
                        Destroy(go);
                        break; // item continua guardado
                    }
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    break;
                }
                case ItemKind.MaoDoAmor:
                    kart.HeldItem = ItemKind.None;
                    GameAudio.PlayItemUse(kind, kart.IsPlayer);
                    kart.ApplyInvincible(7f);
                    kart.ApplyBoost(0.8f);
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
                    break;
                }
            }
        }
    }
}
