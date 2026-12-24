using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Fisica arcade cinematica: velocidade vetorial separada da frente do kart
    /// (permite derrapagem), fora-de-pista suave e efeitos de itens.
    /// </summary>
    public class KartController : MonoBehaviour
    {
        public RacerDef Def;
        public KartVisual Visual;
        public bool IsPlayer;
        public int GridSlot; // desempate deterministico de posicao
        public bool WrongWay; // sentido errado sustentado (HUD)
        public int Position = 1;
        public int Lap = 1;
        public float TotalProgress;
        public float RaceTime;
        public bool Finished;
        public float FinishTime;
        public float FinishProgress; // progresso congelado na chegada (desempate)
        public ItemKind HeldItem = ItemKind.None;
        public float ItemRoulette; // >0 enquanto gira

        public Vector3 Velocity;
        public float Heading; // graus, 0 = +Z
        public float Speed { get { return Vector3.Dot(Velocity, Forward); } }
        public Vector3 Forward
        {
            get
            {
                float r = Heading * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
            }
        }

        public float SteerInput, ThrottleInput; // -1..1, 0..1 (freio/re negativo)
        public bool ControlsLocked = true;
        public float PaceFactor = 1f; // IA/dificuldade/elastico

        float _boostTime, _spinTime, _shrinkTime, _sleepTime, _invincibleTime;
        float _spinGraceTime; // imunidade curta apos rodar (sem trava em poca/contato)
        float _offTrackTime;  // tempo longe da pista antes de recolocar o kart
        float _wrongWayTime;
        float _driftCharge;
        bool _drifting;
        int _nearestHint;
        float _lastDistanceAlong;
        float _progressBase;
        TrackSpline _track;

        public bool IsInvincible { get { return _invincibleTime > 0f; } }
        public bool IsSpinning { get { return _spinTime > 0f; } }
        public bool IsSleeping { get { return _sleepTime > 0f; } }
        public bool IsShrunk { get { return _shrinkTime > 0f; } }
        public bool IsBoosting { get { return _boostTime > 0f; } }
        public bool IsDrifting { get { return _drifting; } }
        public bool IsOffroad { get; private set; }

        public void Init(RacerDef def, TrackSpline track, bool isPlayer)
        {
            Def = def;
            _track = track;
            IsPlayer = isPlayer;
            Visual = KartVisual.Build(def, transform);
        }

        public void PlaceOnGrid(float distanceAlong, float lateral)
        {
            Vector3 p = _track.PointAtDistance(distanceAlong, lateral);
            Vector3 tan = _track.TangentAtDistance(distanceAlong);
            transform.position = p;
            Heading = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg;
            Velocity = Vector3.zero;
            SteerInput = 0f;
            ThrottleInput = 0f;
            _progressBase = distanceAlong;
            _lastDistanceAlong = Mathf.Repeat(distanceAlong, _track.Length);
            float lat, da;
            _nearestHint = _track.Nearest(p, _track.HintAtDistance(distanceAlong), 16, out lat, out da);
            TotalProgress = distanceAlong;
            Lap = 1;
            RaceTime = 0f;
            Finished = false;
            FinishTime = 0f;
            FinishProgress = 0f;
            WrongWay = false;
            HeldItem = ItemKind.None;
            ItemRoulette = 0f;
            _boostTime = _spinTime = _shrinkTime = _sleepTime = _invincibleTime = 0f;
            _spinGraceTime = _offTrackTime = _wrongWayTime = 0f;
            _driftCharge = 0f;
            _drifting = false;
            transform.localScale = Vector3.one;
            if (Visual != null && Visual.InvincibleRing != null) Visual.InvincibleRing.SetActive(false);
        }

        public void ApplyBoost(float seconds) { _boostTime = Mathf.Max(_boostTime, seconds); }
        // Retornam true so se o efeito pegou: quem chama toca som so nesse
        // caso (antes o som de escorregar repetia todo frame durante a
        // janela de graca pos-giro, sem giro nenhum acontecer).
        public bool ApplySpin(float seconds)
        {
            if (IsInvincible || _spinGraceTime > 0f) return false;
            _spinTime = Mathf.Max(_spinTime, seconds);
            return true;
        }
        public bool ApplyShrink(float seconds)
        {
            if (IsInvincible) return false;
            _shrinkTime = Mathf.Max(_shrinkTime, seconds);
            return true;
        }
        public bool ApplySleep(float seconds)
        {
            if (IsInvincible) return false;
            _sleepTime = Mathf.Max(_sleepTime, seconds);
            return true;
        }
        public void ApplyInvincible(float seconds)
        {
            _invincibleTime = Mathf.Max(_invincibleTime, seconds);
            // Mao do amor tambem cura efeitos negativos em andamento.
            _shrinkTime = 0f;
            _spinTime = 0f;
            _sleepTime = 0f;
            if (Visual != null && Visual.InvincibleRing != null) Visual.InvincibleRing.SetActive(true);
        }

        // Recoloca o kart na pista no ponto do seu progresso atual (sem ganho
        // nem perda de progresso), parado e apontando para a frente.
        void RespawnToTrack()
        {
            transform.position = _track.PointAtDistance(TotalProgress, 0f);
            Vector3 tan = _track.TangentAtDistance(TotalProgress);
            Heading = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg;
            Velocity = Vector3.zero;
            _drifting = false;
            _driftCharge = 0f;
            _offTrackTime = 0f;
            _wrongWayTime = 0f;
            WrongWay = false;
            float lat, da;
            _nearestHint = _track.Nearest(transform.position,
                _track.HintAtDistance(TotalProgress), 16, out lat, out da);
            _lastDistanceAlong = da;
            _progressBase = TotalProgress;
        }

        public void Tick(float dt, bool racing)
        {
            if (_track == null || Def == null) return;
            // dt zerado/negativo/NaN (pausa, soluco): nada anda neste frame.
            // Sem isso, forceStep = dt/k dividia por k=0 e gerava NaN.
            if (!(dt > 0f)) return;
            // NaN nunca congela/some com o kart: zera e segue.
            if (float.IsNaN(Velocity.x) || float.IsNaN(Velocity.z)
                || float.IsInfinity(Velocity.x) || float.IsInfinity(Velocity.z))
                Velocity = Vector3.zero;
            if (float.IsNaN(Heading) || float.IsInfinity(Heading)) Heading = 0f;
            // Posicao NaN/infinita (ex.: colisao degenerada): recoloca na
            // pista no progresso atual em vez de sumir para sempre.
            Vector3 pos = transform.position;
            if (float.IsNaN(pos.x) || float.IsNaN(pos.z)
                || float.IsInfinity(pos.x) || float.IsInfinity(pos.z))
            {
                if (float.IsNaN(TotalProgress) || float.IsInfinity(TotalProgress))
                    TotalProgress = float.IsNaN(_progressBase)
                        || float.IsInfinity(_progressBase) ? 0f : _progressBase;
                RespawnToTrack();
            }
            if (racing && !Finished) RaceTime += dt;
            _boostTime -= dt;
            if (_spinTime > 0f)
            {
                _spinTime -= dt;
                // Ao sair do giro, uma janela curta de imunidade: sem ela, um
                // kart parado sobre a poca de planta (ou encostado num kart
                // invencivel) rodava de novo no frame seguinte, para sempre.
                if (_spinTime <= 0f) _spinGraceTime = 0.6f;
            }
            if (_spinGraceTime > 0f) _spinGraceTime -= dt;
            _shrinkTime -= dt;
            _sleepTime -= dt;
            if (_invincibleTime > 0f)
            {
                _invincibleTime -= dt;
                if (Visual != null && Visual.InvincibleRing != null)
                {
                    if (_invincibleTime <= 0f) Visual.InvincibleRing.SetActive(false);
                    else Visual.InvincibleRing.transform.Rotate(0f, 240f * dt, 0f);
                }
            }
            if (ItemRoulette > 0f) ItemRoulette -= dt;

            float targetScale = IsShrunk ? 0.62f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale,
                1f - Mathf.Exp(-6f * dt));

            // Ancora de progresso com janela proporcional ao deslocamento do
            // frame: acompanha o kart sem teleportar para outro trecho.
            float velMag = Velocity.magnitude;
            int anchorStep = Mathf.Max(2, Mathf.CeilToInt((0.35f + velMag * dt * 2.6f) / 0.7f));
            float lat, distAlong;
            _nearestHint = _track.Nearest(transform.position, _nearestHint, anchorStep, out lat, out distAlong);

            // Muito longe da pista por um tempo (perdido no gramado ou cortando
            // pelo meio do circuito): recoloca no ponto do progresso atual.
            if (racing && !Finished && Mathf.Abs(lat) > 42f)
            {
                _offTrackTime += dt;
                if (_offTrackTime > 1.5f)
                {
                    RespawnToTrack();
                    lat = 0f;
                    distAlong = _lastDistanceAlong;
                }
            }
            else _offTrackTime = 0f;

            bool offroad = Mathf.Abs(lat) > TrackSpline.HalfWidth;
            IsOffroad = offroad;

            float maxSpeed = Def.TopSpeed * PaceFactor;
            if (IsBoosting) maxSpeed *= 1.38f;
            if (IsShrunk) maxSpeed *= 0.68f;
            if (offroad && !IsBoosting) maxSpeed *= 0.76f;

            bool canDrive = racing && !ControlsLocked && !Finished;
            float steer = canDrive ? Mathf.Clamp(SteerInput, -1f, 1f) : 0f;
            float throttle = canDrive ? Mathf.Clamp(ThrottleInput, -1f, 1f) : 0f;
            if (IsSpinning || IsSleeping) { steer = 0f; throttle = 0f; }

            float speed = Speed;
            // Girar/dormir/perder o controle cancela a derrapagem sem mini-turbo
            // (antes o turbo disparava durante o giro e era desperdicado).
            if ((IsSpinning || IsSleeping || !canDrive) && _drifting)
            {
                _drifting = false;
                _driftCharge = 0f;
            }
            // Derrapagem: segurar a direcao forte em velocidade carrega mini-turbo.
            bool wantDrift = Mathf.Abs(steer) > 0.72f && speed > 15f && throttle > 0f;
            if (wantDrift)
            {
                _drifting = true;
                _driftCharge += dt;
            }
            else if (_drifting)
            {
                _drifting = false;
                // Som isolado: excecao no audio nao aborta a fisica do frame.
                if (_driftCharge > 0.85f)
                {
                    ApplyBoost(1.1f);
                    if (IsPlayer) { try { GameAudio.PlayMiniTurbo(); } catch { } }
                }
                else if (_driftCharge > 0.45f)
                {
                    ApplyBoost(0.6f);
                    if (IsPlayer) { try { GameAudio.PlayMiniTurbo(); } catch { } }
                }
                _driftCharge = 0f;
            }

            float turnRate = 105f * Def.Handling;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 9f);
            if (speed < -0.5f) steer = -steer;
            Heading += steer * turnRate * speedFactor * dt * (_drifting ? 1.35f : 1f);
            if (IsSpinning) Heading += 540f * dt;
            // Enrola em [-180,180): sem isso o Heading cresce sem limite
            // numa sessao longa e perde precisao de float.
            Heading = Mathf.Repeat(Heading + 180f, 360f) - 180f;

            // Aderencia: a velocidade persegue a frente do kart (menos na
            // derrapagem). O fator k do lerp tambem escala as forcas
            // longitudinais abaixo: sem dividir por k, a aceleracao
            // efetiva era accel*k (~8,5x menor que o atributo a 60fps:
            // 0-20 m/s em 12,4s) e variava com o fps (24s a 120fps,
            // 20s a 50fps), porque o "desired" ja nascia a um passo de
            // dt da velocidade atual e o lerp so andava k desse passo.
            // Dividindo, accel/freio/drag valem o numero escrito em
            // qualquer fps (simulacao: 0-20 em 1,47s de 24 a 120fps).
            float grip = _drifting ? 2.2f : 7.5f;
            float k = 1f - Mathf.Exp(-grip * dt);
            float forceStep = dt / k;
            Vector3 forward = Forward;
            Vector3 desired = forward * Mathf.Clamp(speed, -9f, maxSpeed);
            if (throttle > 0f)
            {
                float accel = Def.Acceleration * (IsBoosting ? 1.7f : 1f) * (offroad ? 0.75f : 1f);
                desired = forward * Mathf.Min(maxSpeed, speed + accel * throttle * forceStep);
            }
            else if (throttle < 0f)
            {
                // Magnitude importa: o freio leve da IA (-0.4) nao pode frear
                // igual ao freio total do jogador (-1).
                float brake = -throttle;
                if (speed > 1f) desired = forward * Mathf.Max(0f, speed - 26f * brake * forceStep);
                else desired = forward * Mathf.Max(-9f, speed - 10f * brake * forceStep);
            }
            else
            {
                float drag = IsSleeping ? 14f : (IsSpinning ? 18f : 3.2f);
                desired = forward * Mathf.MoveTowards(speed, 0f, drag * forceStep);
            }

            Velocity = Vector3.Lerp(Velocity, desired, k);
            Velocity.y = 0f;
            transform.position += Velocity * dt;
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, Heading, _drifting ? -steer * 7f : 0f);

            // Progresso desenrolado (voltas). O delta de um frame e limitado ao
            // deslocamento fisicamente possivel e congela longe da pista, para
            // cortar pelo gramado nao virar ganho de progresso.
            float delta = distAlong - _lastDistanceAlong;
            if (delta < -_track.Length * 0.5f) delta += _track.Length;
            if (delta > _track.Length * 0.5f) delta -= _track.Length;
            float maxDelta = 0.35f + velMag * dt * 2.6f;
            delta = Mathf.Clamp(delta, -maxDelta, maxDelta);
            if (Mathf.Abs(lat) <= 25f) _progressBase += delta;
            _lastDistanceAlong = distAlong;
            TotalProgress = _progressBase;
            Lap = Mathf.Max(1, Mathf.FloorToInt(TotalProgress / _track.Length) + 1);

            // Sentido errado: frente oposta a tangente local, em velocidade e
            // sustentado. Girando/dormindo/re nao conta (sem falso positivo
            // em curva fechada: la a frente acompanha a tangente).
            Vector3 tangent = _track.Tangents[_nearestHint];
            bool facingWrong = Vector3.Dot(Forward, tangent) < -0.5f;
            if (racing && !Finished && facingWrong && speed > 3f && !IsSpinning && !IsSleeping)
            {
                _wrongWayTime += dt;
                WrongWay = _wrongWayTime > 0.8f;
            }
            else
            {
                _wrongWayTime = 0f;
                WrongWay = false;
            }

            // Visual isolado pelo mesmo motivo: a fisica ja terminou, mas
            // uma excecao aqui nao pode vazar para quem chama o Tick.
            if (Visual != null)
            {
                try { Visual.Animate(speed, steer, dt); } catch { }
            }
        }

        public void CollideWith(KartController other)
        {
            if (other == null || Def == null || other.Def == null) return;
            Vector3 diff = transform.position - other.transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;
            float minDist = 1.75f;
            // dist NaN: o Tick recoloca o kart na pista; aqui nao empurra.
            if (float.IsNaN(dist) || dist >= minDist) return;
            Vector3 dir;
            if (dist < 0.001f)
            {
                // Sobreposicao exata (ex.: dois respawns no mesmo ponto):
                // diff/dist dividia por zero e a posicao virava NaN.
                // Separa ao longo da frente deste kart (Forward*minDist
                // de empurrao total, repartido pela massa abaixo).
                dir = Forward;
                dist = 0f;
            }
            else dir = diff / dist;
            Vector3 push = dir * (minDist - dist);
            float myShare = other.Def.Mass / (Def.Mass + other.Def.Mass);
            transform.position += push * myShare;
            other.transform.position -= push * (1f - myShare);
            Vector3 rel = Velocity - other.Velocity;
            float closing = Vector3.Dot(rel, dir);
            if (closing < 0f)
            {
                GameAudio.PlayCollision(Mathf.Clamp01(-closing / 18f), IsPlayer || other.IsPlayer);
                Vector3 impulse = dir * (-closing) * 0.55f;
                Velocity += impulse * myShare * 2f;
                other.Velocity -= impulse * (1f - myShare) * 2f;
            }
            if (IsInvincible && !other.IsInvincible && !other.IsSpinning)
            { if (other.ApplySpin(1.1f)) GameAudio.PlaySpinOut(other.IsPlayer); }
            if (other.IsInvincible && !IsInvincible && !IsSpinning)
            { if (ApplySpin(1.1f)) GameAudio.PlaySpinOut(IsPlayer); }
        }
    }
}
