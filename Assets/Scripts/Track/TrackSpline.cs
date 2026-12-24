using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Circuito do Quintal: curva fechada Catmull-Rom amostrada.
    /// Fornece posicao/direcao por distancia, ponto mais proximo e progresso.
    /// </summary>
    public class TrackSpline
    {
        public const float HalfWidth = 7f;
        public Vector3[] Points;
        public Vector3[] Tangents;
        public float[] Cumulative;
        public float Length;
        public int Count { get { return Points.Length; } }

        // Pontos de controle do traçado (x,z), volta de ~700 m.
        static readonly Vector2[] Control =
        {
            new Vector2(0, -110), new Vector2(55, -108), new Vector2(95, -88),
            new Vector2(108, -48), new Vector2(88, -18), new Vector2(96, 22),
            new Vector2(72, 58), new Vector2(30, 66), new Vector2(8, 96),
            new Vector2(-34, 104), new Vector2(-70, 82), new Vector2(-66, 44),
            new Vector2(-92, 14), new Vector2(-104, -30), new Vector2(-84, -72),
            new Vector2(-44, -96),
        };

        public TrackSpline(int samplesPerSegment = 48)
        {
            // Minimo 1: zero/negativo gerava array vazio e divisao por zero.
            if (samplesPerSegment < 1) samplesPerSegment = 1;
            int n = Control.Length;
            int total = n * samplesPerSegment;
            Points = new Vector3[total];
            Tangents = new Vector3[total];
            Cumulative = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)samplesPerSegment;
                int seg = Mathf.FloorToInt(t) % n;
                float u = t - Mathf.Floor(t);
                Vector2 p0 = Control[(seg - 1 + n) % n];
                Vector2 p1 = Control[seg];
                Vector2 p2 = Control[(seg + 1) % n];
                Vector2 p3 = Control[(seg + 2) % n];
                Vector2 p = Catmull(p0, p1, p2, p3, u);
                Points[i] = new Vector3(p.x, 0f, p.y);
            }
            Length = 0f;
            for (int i = 0; i < total; i++)
            {
                int next = (i + 1) % total;
                Cumulative[i] = Length;
                Length += Vector3.Distance(Points[i], Points[next]);
                Vector3 tan = Points[next] - Points[(i - 1 + total) % total];
                tan.y = 0f;
                Tangents[i] = tan.normalized;
            }
        }

        static Vector2 Catmull(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * ((2f * p1) + (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        public Vector3 RightAt(int i)
        {
            Vector3 t = Tangents[((i % Count) + Count) % Count];
            return new Vector3(t.z, 0f, -t.x);
        }

        /// <summary>Posicao a uma distancia ao longo da pista, com deslocamento lateral.</summary>
        public Vector3 PointAtDistance(float distance, float lateral)
        {
            // NaN/infinito nao pode envenenar a busca binaria nem a posicao.
            if (float.IsNaN(distance) || float.IsInfinity(distance)) distance = 0f;
            if (float.IsNaN(lateral) || float.IsInfinity(lateral)) lateral = 0f;
            float d = Mathf.Repeat(distance, Length);
            int lo = 0, hi = Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Cumulative[mid] <= d) lo = mid; else hi = mid - 1;
            }
            int next = (lo + 1) % Count;
            float segLen = Mathf.Max(0.0001f, Vector3.Distance(Points[lo], Points[next]));
            float f = Mathf.Clamp01((d - Cumulative[lo]) / segLen);
            Vector3 p = Vector3.Lerp(Points[lo], Points[next], f);
            return p + RightAt(lo) * lateral;
        }

        // Indice da amostra cuja distancia acumulada e a maior <= distance
        // (busca binaria sobre Cumulative; as amostras nao sao uniformes em
        // comprimento de arco, entao fracao de Count nao serve).
        int IndexAtDistance(float distance)
        {
            if (float.IsNaN(distance) || float.IsInfinity(distance)) distance = 0f;
            float d = Mathf.Repeat(distance, Length);
            int lo = 0, hi = Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Cumulative[mid] <= d) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        public Vector3 TangentAtDistance(float distance)
        {
            return Tangents[IndexAtDistance(distance)];
        }

        /// <summary>Indice inicial de busca para uma distancia ao longo da pista.</summary>
        public int HintAtDistance(float distance)
        {
            return IndexAtDistance(distance);
        }

        /// <summary>
        /// Amostra mais proxima dentro de uma janela de +-maxStep amostras ao
        /// redor de um indice conhecido. A janela estreita e proposital: a
        /// ancora de progresso acompanha o kart de forma continua e nao pode
        /// teleportar para outro trecho da pista quando o kart corta pelo
        /// meio do circuito (atalho pelo gramado ganhando meia volta).
        /// maxStep &lt;= 0 faz busca global (so para posicionamento inicial).
        /// Retorna indice; lateral sai com sinal (positivo = direita).
        /// </summary>
        public int Nearest(Vector3 pos, int hint, int maxStep, out float lateral, out float distanceAlong)
        {
            int best = ((hint % Count) + Count) % Count;
            float bestSq = float.MaxValue;
            if (maxStep <= 0)
            {
                for (int i = 0; i < Count; i += 4)
                {
                    float sq = (Points[i] - pos).sqrMagnitude;
                    if (sq < bestSq) { bestSq = sq; best = i; }
                }
                int coarse = best;
                for (int k = -4; k <= 4; k++)
                {
                    int i = ((coarse + k) % Count + Count) % Count;
                    float sq = (Points[i] - pos).sqrMagnitude;
                    if (sq < bestSq) { bestSq = sq; best = i; }
                }
            }
            else
            {
                for (int k = -maxStep; k <= maxStep; k++)
                {
                    int i = ((hint + k) % Count + Count) % Count;
                    float sq = (Points[i] - pos).sqrMagnitude;
                    if (sq < bestSq) { bestSq = sq; best = i; }
                }
            }
            Vector3 toPos = pos - Points[best];
            lateral = Vector3.Dot(toPos, RightAt(best));
            distanceAlong = Cumulative[best] + Vector3.Dot(toPos, Tangents[best]);
            // Posicao NaN: devolve a ancora conhecida em vez de propagar
            // NaN para o progresso do kart (que nunca mais se recuperaria).
            if (float.IsNaN(lateral) || float.IsNaN(distanceAlong))
            {
                lateral = 0f;
                distanceAlong = Cumulative[best];
            }
            return best;
        }
    }
}
