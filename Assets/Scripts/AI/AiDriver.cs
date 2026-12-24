using UnityEngine;

namespace KartFamilia
{
    /// <summary>IA que segue a linha da pista com deslocamento lateral proprio.</summary>
    public class AiDriver
    {
        readonly KartController _kart;
        readonly TrackSpline _track;
        readonly float _lateralBase;
        readonly float _phase;
        float _itemTimer;
        readonly System.Random _rng;

        public AiDriver(KartController kart, TrackSpline track, int seed)
        {
            _kart = kart;
            _track = track;
            _rng = new System.Random(seed * 7919 + 13);
            _lateralBase = (float)(_rng.NextDouble() * 6.0 - 3.0);
            _phase = (float)(_rng.NextDouble() * 6.28);
            _itemTimer = 2f + (float)_rng.NextDouble() * 4f;
        }

        public void Tick(float dt, DifficultyParams diff, float playerProgress, ItemManager items)
        {
            // Elastico: ajusta o ritmo pela distancia ao jogador.
            float gap = playerProgress - _kart.TotalProgress; // >0: IA atras
            float rubber = 1f;
            if (gap > 25f) rubber = Mathf.Lerp(1f, diff.RubberBehind, Mathf.Clamp01((gap - 25f) / 140f));
            else if (gap < -25f) rubber = Mathf.Lerp(1f, diff.RubberAhead, Mathf.Clamp01((-gap - 25f) / 140f));
            _kart.PaceFactor = diff.AiPace * rubber;

            float lookAhead = 14f + Mathf.Abs(_kart.Speed) * 0.85f;
            float lateral = _lateralBase + Mathf.Sin(Time.time * 0.35f + _phase) * 1.6f * diff.AiSkill;
            Vector3 target = _track.PointAtDistance(_kart.TotalProgress + lookAhead, lateral);
            Vector3 toTarget = target - _kart.transform.position;
            toTarget.y = 0f;
            float desiredHeading = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            float angleDiff = Mathf.DeltaAngle(_kart.Heading, desiredHeading);
            _kart.SteerInput = Mathf.Clamp(angleDiff / 32f, -1f, 1f);

            // Freia um pouco em curva fechada conforme a habilidade.
            float sharpness = Mathf.Abs(angleDiff);
            float brakeAt = Mathf.Lerp(38f, 58f, diff.AiSkill);
            _kart.ThrottleInput = sharpness > brakeAt && _kart.Speed > 17f ? -0.4f : 1f;

            // Uso de item.
            _itemTimer -= dt;
            if (_kart.HeldItem != ItemKind.None && _kart.ItemRoulette <= 0f && _itemTimer <= 0f)
            {
                if (_rng.NextDouble() < diff.ItemAggression)
                    items.UseItem(_kart);
                _itemTimer = 2.5f + (float)_rng.NextDouble() * 4f;
            }
        }
    }
}
