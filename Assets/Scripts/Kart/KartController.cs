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
        public int Position = 1;
        public int Lap = 1;
        public float TotalProgress;
        public float RaceTime;
        public bool Finished;
        public float FinishTime;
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
            _progressBase = distanceAlong;
            _lastDistanceAlong = Mathf.Repeat(distanceAlong, _track.Length);
            float lat, da;
            _nearestHint = _track.Nearest(p, 0, out lat, out da);
            TotalProgress = distanceAlong;
            Lap = 1;
            RaceTime = 0f;
            Finished = false;
            HeldItem = ItemKind.None;
            ItemRoulette = 0f;
            _boostTime = _spinTime = _shrinkTime = _sleepTime = _invincibleTime = 0f;
            _driftCharge = 0f;
            _drifting = false;
            transform.localScale = Vector3.one;
            if (Visual != null && Visual.InvincibleRing != null) Visual.InvincibleRing.SetActive(false);
        }

        public void ApplyBoost(float seconds) { _boostTime = Mathf.Max(_boostTime, seconds); }
        public void ApplySpin(float seconds)
        {
            if (IsInvincible) return;
            _spinTime = Mathf.Max(_spinTime, seconds);
        }
        public void ApplyShrink(float seconds)
        {
            if (IsInvincible) return;
            _shrinkTime = Mathf.Max(_shrinkTime, seconds);
        }
        public void ApplySleep(float seconds)
        {
            if (IsInvincible) return;
            _sleepTime = Mathf.Max(_sleepTime, seconds);
        }
        public void ApplyInvincible(float seconds)
        {
            _invincibleTime = Mathf.Max(_invincibleTime, seconds);
            if (Visual != null) Visual.InvincibleRing.SetActive(true);
        }

        public void Tick(float dt, bool racing)
        {
            if (racing && !Finished) RaceTime += dt;
            _boostTime -= dt;
            _spinTime -= dt;
            _shrinkTime -= dt;
            _sleepTime -= dt;
            if (_invincibleTime > 0f)
            {
                _invincibleTime -= dt;
                if (_invincibleTime <= 0f && Visual != null) Visual.InvincibleRing.SetActive(false);
                if (Visual != null) Visual.InvincibleRing.transform.Rotate(0f, 240f * dt, 0f);
            }
            if (ItemRoulette > 0f) ItemRoulette -= dt;

            float targetScale = IsShrunk ? 0.62f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, dt * 6f);

            float lat, distAlong;
            _nearestHint = _track.Nearest(transform.position, _nearestHint, out lat, out distAlong);
            bool offroad = Mathf.Abs(lat) > TrackSpline.HalfWidth;

            float maxSpeed = Def.TopSpeed * PaceFactor;
            if (IsBoosting) maxSpeed *= 1.38f;
            if (IsShrunk) maxSpeed *= 0.68f;
            if (offroad && !IsBoosting) maxSpeed *= 0.76f;

            bool canDrive = racing && !ControlsLocked && !Finished;
            float steer = canDrive ? Mathf.Clamp(SteerInput, -1f, 1f) : 0f;
            float throttle = canDrive ? Mathf.Clamp(ThrottleInput, -1f, 1f) : 0f;
            if (IsSpinning || IsSleeping) { steer = 0f; throttle = 0f; }

            float speed = Speed;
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
                if (_driftCharge > 0.85f) ApplyBoost(1.1f);
                else if (_driftCharge > 0.45f) ApplyBoost(0.6f);
                _driftCharge = 0f;
            }

            float turnRate = 105f * Def.Handling;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 9f);
            if (speed < -0.5f) steer = -steer;
            Heading += steer * turnRate * speedFactor * dt * (_drifting ? 1.35f : 1f);
            if (IsSpinning) Heading += 540f * dt;

            Vector3 forward = Forward;
            Vector3 desired = forward * Mathf.Clamp(speed, -9f, maxSpeed);
            if (throttle > 0f)
            {
                float accel = Def.Acceleration * (IsBoosting ? 1.7f : 1f) * (offroad ? 0.75f : 1f);
                desired = forward * Mathf.Min(maxSpeed, speed + accel * throttle * dt);
            }
            else if (throttle < 0f)
            {
                if (speed > 1f) desired = forward * Mathf.Max(0f, speed - 26f * dt);
                else desired = forward * Mathf.Max(-9f, speed - 10f * dt);
            }
            else
            {
                float drag = IsSleeping ? 14f : (IsSpinning ? 18f : 3.2f);
                desired = forward * Mathf.MoveTowards(speed, 0f, drag * dt);
            }

            // Aderencia: a velocidade persegue a frente do kart (menos na derrapagem).
            float grip = _drifting ? 2.2f : 7.5f;
            Velocity = Vector3.Lerp(Velocity, desired, 1f - Mathf.Exp(-grip * dt));
            Velocity.y = 0f;
            transform.position += Velocity * dt;
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, Heading, _drifting ? -steer * 7f : 0f);

            // Progresso desenrolado (voltas).
            float delta = distAlong - _lastDistanceAlong;
            if (delta < -_track.Length * 0.5f) delta += _track.Length;
            if (delta > _track.Length * 0.5f) delta -= _track.Length;
            _progressBase += delta;
            _lastDistanceAlong = distAlong;
            TotalProgress = _progressBase;
            Lap = Mathf.Max(1, Mathf.FloorToInt(TotalProgress / _track.Length) + 1);

            if (Visual != null) Visual.Animate(speed, steer, dt);
        }

        public void CollideWith(KartController other)
        {
            Vector3 diff = transform.position - other.transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;
            float minDist = 1.75f;
            if (dist < 0.001f || dist >= minDist) return;
            Vector3 push = diff / dist * (minDist - dist);
            float myShare = other.Def.Mass / (Def.Mass + other.Def.Mass);
            transform.position += push * myShare;
            other.transform.position -= push * (1f - myShare);
            Vector3 rel = Velocity - other.Velocity;
            float closing = Vector3.Dot(rel, diff / dist);
            if (closing < 0f)
            {
                Vector3 impulse = diff / dist * (-closing) * 0.55f;
                Velocity += impulse * myShare * 2f;
                other.Velocity -= impulse * (1f - myShare) * 2f;
            }
            if (IsInvincible && !other.IsInvincible) other.ApplySpin(1.1f);
            if (other.IsInvincible && !IsInvincible) ApplySpin(1.1f);
        }
    }
}
