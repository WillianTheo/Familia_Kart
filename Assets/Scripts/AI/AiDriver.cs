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

        // Ritmo de cruzeiro pos-chegada (m/s, alvo antes do arrasto do
        // KartController; o equilibrio fica ~1 m/s abaixo). Bem abaixo do
        // topo de corrida (~26-28), mas rapido o bastante para sair da
        // frente da linha de chegada.
        const float FinishedCruiseSpeed = 15.5f;

        /// <summary>
        /// IA que ja terminou: continua circulando pela propria linha em
        /// ritmo modesto em vez de parar na pista bloqueando quem ainda
        /// chega. Sem elastico e sem item (o ItemManager tambem ignora
        /// quem terminou: nao pega caixinha, nao e alvo, nao usa item).
        /// O KartController ignora Steer/Throttle de quem terminou
        /// (canDrive exige !Finished), entao o cruzeiro comanda Heading e
        /// Velocity direto; o Tick dele segue cuidando de arrasto,
        /// progresso e visual. Posicao/resultado nao mudam: quem terminou
        /// ordena pelo FinishTime congelado, nunca pelo progresso novo.
        /// </summary>
        public void TickFinished(float dt)
        {
            _kart.SteerInput = 0f;
            _kart.ThrottleInput = 0f;
            _kart.PaceFactor = FinishedCruiseSpeed / _kart.Def.TopSpeed;

            // Girando/dormindo: nao forca nada, o KartController desliza e
            // gira como numa corrida normal; o cruzeiro retoma ao acordar.
            if (_kart.IsSpinning || _kart.IsSleeping) return;

            float lookAhead = 12f + Mathf.Abs(_kart.Speed) * 0.65f;
            Vector3 target = _track.PointAtDistance(
                _kart.TotalProgress + lookAhead, _lateralBase);
            Vector3 toTarget = target - _kart.transform.position;
            toTarget.y = 0f;
            float desiredHeading = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            float angleDiff = Mathf.DeltaAngle(_kart.Heading, desiredHeading);

            // Vira no maximo o que o kart viraria dirigindo (mesma taxa do
            // KartController), para o cruzeiro nao parecer teleporte.
            float speedFactor = Mathf.Clamp01(Mathf.Abs(_kart.Speed) / 9f);
            float maxTurn = 105f * _kart.Def.Handling * speedFactor * dt;
            _kart.Heading += Mathf.Clamp(angleDiff, -maxTurn, maxTurn);
            _kart.Heading = Mathf.Repeat(_kart.Heading + 180f, 360f) - 180f;

            // Desalinhado (ex.: saindo de um giro): cruzeiro reduzido, mas
            // nunca zero, senao o kart pararia virado e nao recuperaria.
            float align = Mathf.Clamp01(1f - Mathf.Abs(angleDiff) / 90f);
            float cruise = FinishedCruiseSpeed * Mathf.Lerp(0.45f, 1f, align);
            // Aproxima a velocidade do cruzeiro com suavidade: freia o
            // embalo da chegada (inclusive turbo) sem tranco e reacelera
            // depois de batida/giro. O arrasto do KartController tira
            // ~3,2 m/s por segundo, entao o equilibrio fica um pouco
            // abaixo do alvo.
            _kart.Velocity = Vector3.Lerp(_kart.Velocity, _kart.Forward * cruise,
                1f - Mathf.Exp(-3.5f * dt));
        }

        public void Tick(float dt, DifficultyParams diff, float playerProgress, ItemManager items)
        {
            // Elastico: ajusta o ritmo pela distancia ao jogador.
            float gap = playerProgress - _kart.TotalProgress; // >0: IA atras
            float rubber = 1f;
            if (gap > 25f) rubber = Mathf.Lerp(1f, diff.RubberBehind, Mathf.Clamp01((gap - 25f) / 140f));
            else if (gap < -25f) rubber = Mathf.Lerp(1f, diff.RubberAhead, Mathf.Clamp01((-gap - 25f) / 140f));
            _kart.PaceFactor = diff.AiPace * rubber;

            // Alvo nao pode ficar longe demais: com 14+0.85v a IA cortava as
            // curvas pelo gramado (simulacao: ate 13s fora da pista por
            // corrida); 12+0.65v mantem a linha no asfalto.
            float lookAhead = 12f + Mathf.Abs(_kart.Speed) * 0.65f;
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
                if (_kart.IsSpinning || _kart.IsSleeping)
                {
                    _itemTimer = 0.5f; // espera se recuperar, sem gastar o item
                }
                else
                {
                    if (_rng.NextDouble() < diff.ItemAggression)
                        items.UseItem(_kart);
                    _itemTimer = 2.5f + (float)_rng.NextDouble() * 4f;
                }
            }
        }
    }
}
