using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Camera de perseguicao do diorama (apresentacao, pass 3):
    /// enquadramento de brinquedo — perto e baixa parada (piloto grande
    /// na tela do celular), afastando/subindo com a velocidade para ler
    /// a pista a frente; mira antecipa a curva (look-ahead pelo volante
    /// e pela velocidade lateral da derrapagem); FOV com envelope de
    /// turbo (abre rapido, fecha devagar); rolagem minima suavizada;
    /// no menu/contagem (kart travado e parado) um arco lentissimo de
    /// vitrine emoldura a grade. Pass 4: curva de distancia/altura
    /// com termo quadratico (kart maior no meio, abre no topo),
    /// envelope do turbo com ease (chute mais macio, saida mais
    /// lenta) e vitrine com segundo harmonico + respiro vertical.
    /// So visual: nao toca em fisica nem em
    /// entrada. Relogio NAO escalado com teto, igual ao da fisica
    /// (ver RaceManager), entao pausa nao faz a camera "engatinhar".
    /// </summary>
    public class ChaseCamera : MonoBehaviour
    {
        public KartController Target;
        Vector3 _velocity;
        float _headingSmooth;
        Vector3 _lookSmooth;
        bool _lookInit;
        Camera _cam;
        float _fov = 55f;
        // Estados suavizados (so desenho): velocidade normalizada,
        // envelope do turbo, volante, rolagem e "vitrine" do menu.
        float _speedK;    // 0..1 pela velocidade p/ frente
        float _boostK;    // 0..1, sobe rapido e desce devagar
        float _steerSmooth;
        float _rollSmooth;
        float _idleK;     // 1 = menu/contagem parado (arco de vitrine)
        Vector3 _lastTargetPos;
        bool _lastTargetInit;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _fov = _cam.fieldOfView;
        }

        // Curva suave 0..1 (smoothstep): distancia/altura/FOV nao dao
        // tranco quando a velocidade cruza um limiar.
        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // Blend exponencial independente de framerate (30/60/120 fps
        // convergem igual); taxa maior = resposta mais rapida.
        static float Blend(float rate, float dt)
        {
            return 1f - Mathf.Exp(-dt * rate);
        }

        float RawSpeedK()
        {
            return Target != null
                ? Mathf.Clamp01(Mathf.Abs(Target.Speed) / 28f) : 0f;
        }

        // Direcao p/ onde a camera fica atras do kart: o rumo do kart
        // mais uma antecipacao leve no sentido da curva (a camera
        // comeca a girar antes, abrindo a vista da saida da curva) e,
        // parado no menu/contagem, o arco lento de vitrine.
        float HeadingTarget()
        {
            float anticipate = _steerSmooth * Ease(_speedK) * 4.5f;
            // Vitrine (pass 4): segundo harmonico bem mais lento e
            // fraco quebra o vai-e-volta mecanico do arco do menu.
            float tNow = Time.realtimeSinceStartup;
            float showcase = _idleK
                * (Mathf.Sin(tNow * 0.16f) * 5f
                    + Mathf.Sin(tNow * 0.043f + 1.7f) * 1.6f);
            return Target.Heading + anticipate + showcase;
        }

        Vector3 DesiredPosition()
        {
            float r = _headingSmooth * Mathf.Deg2Rad;
            Vector3 back = new Vector3(-Mathf.Sin(r), 0f, -Mathf.Cos(r));
            float e = Ease(_speedK);
            float boostE = Ease(_boostK);
            // Parado: 9.6 atras e 4.9 de altura (kart grande, diorama
            // emoldurado). Pass 4: o ganho com velocidade vira
            // linear+quadratico (1.15e+0.55e^2 dist, 0.55e+0.35e^2
            // altura) — no meio da faixa o kart fica maior na tela e
            // a abertura concentra no topo (total ~igual ao pass 3:
            // +1.70/+0.90). Turbo com ease: afasta 1.1 e desce 0.25
            // sem tranco na entrada. Vitrine: recua 1.3, sobe 0.7 e
            // respira devagar (dist +-0.25, altura +-0.18).
            float tNow = Time.realtimeSinceStartup;
            float dist = 9.6f + e * 1.15f + e * e * 0.55f
                + boostE * 1.1f
                + _idleK * (1.3f + Mathf.Sin(tNow * 0.09f + 0.8f) * 0.25f);
            float height = 4.9f + e * 0.55f + e * e * 0.35f
                - boostE * 0.25f
                + _idleK * (0.7f + Mathf.Sin(tNow * 0.11f) * 0.18f);
            Vector3 p = Target.transform.position + back * dist
                + Vector3.up * height;
            // Nunca mergulha no chao do diorama nem no kart, mesmo se
            // algum estado suavizado vier estranho de um respawn.
            float minY = Target.transform.position.y + 3.2f;
            if (p.y < minY) p.y = minY;
            return p;
        }

        Vector3 LookPoint()
        {
            float e = Ease(_speedK);
            Vector3 fwd = Target.Forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            // Mira a frente cresce com a velocidade e desloca para o
            // lado da curva: o kart sai do centro e a saida da curva
            // entra no quadro (leitura de diorama, sem enjoar).
            // Pass 4: mira lateral tambem ganha termo quadratico
            // (1.9e+0.5e^2, teto 2.4) e o avanco do turbo usa ease.
            Vector3 p = Target.transform.position
                + fwd * (5.2f + e * 2.3f + Ease(_boostK) * 0.8f)
                + right * (_steerSmooth * (e * 1.9f + e * e * 0.5f))
                + Vector3.up * 1.05f;
            // Derrapagem: a mira acompanha um pouco a velocidade real
            // (vetor), nao so a frente do kart, entao o deslize le na
            // tela em vez de a camera lutar contra ele. Teto de 2.2u.
            Vector3 vel = Target.Velocity;
            vel.y = 0f;
            Vector3 drift = vel * 0.10f;
            if (drift.sqrMagnitude > 2.2f * 2.2f)
                drift = drift.normalized * 2.2f;
            return p + drift * e;
        }

        float TargetFov()
        {
            // 55 base (GameBootstrap) + ate 3 pela velocidade + 4.5 no
            // turbo; freando forte em velocidade, fecha 1.2 (o mundo
            // "respira" de volta). Tudo dentro do envelope suavizado.
            float brake = Target != null && Target.ThrottleInput < -0.5f
                && Target.Speed > 10f ? 1.2f : 0f;
            // Pass 4: parcela do turbo com ease — o FOV abre macio
            // no comeco do envelope e so chega aos +4.5 no turbo
            // cheio, sem o "soco" dos primeiros frames.
            return 55f + Ease(_speedK) * 3f + Ease(_boostK) * 4.5f - brake;
        }

        public void Snap()
        {
            if (Target == null) return;
            // Alvo com posicao NaN: nao envenena a camera; o Tick do kart
            // recoloca ele na pista e o LateUpdate encaixa no frame seguinte.
            Vector3 tp = Target.transform.position;
            if (float.IsNaN(tp.x) || float.IsNaN(tp.z)
                || float.IsNaN(Target.Heading)) return;
            // Estados suavizados nascem no valor do alvo: encaixe sem
            // "swoop" depois (respawn/largada ja enquadrados).
            _speedK = RawSpeedK();
            _boostK = Target.IsBoosting ? 1f : 0f;
            _steerSmooth = Target.SteerInput;
            _idleK = Target.ControlsLocked && Mathf.Abs(Target.Speed) < 0.5f
                ? 1f : 0f;
            _headingSmooth = HeadingTarget();
            _velocity = Vector3.zero;
            transform.position = DesiredPosition();
            _lookSmooth = LookPoint();
            _lookInit = true;
            _lastTargetPos = tp;
            _lastTargetInit = true;
            _fov = TargetFov();
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null) _cam.fieldOfView = _fov;
            ApplyRotation(0f);
        }

        void ApplyRotation(float dt)
        {
            transform.LookAt(_lookSmooth);
            // Rolagem bem leve contra a curva, suavizada no volante e
            // na velocidade (max ~1.8 grau): brinquedo inclinando,
            // sem enjoar nem tremer em correcao rapida de direcao.
            float rollTarget = -_steerSmooth * Ease(_speedK) * 1.8f;
            _rollSmooth = dt > 0f
                ? Mathf.Lerp(_rollSmooth, rollTarget, Blend(6f, dt))
                : rollTarget;
            if (Mathf.Abs(_rollSmooth) > 0.001f)
                transform.Rotate(0f, 0f, _rollSmooth, Space.Self);
        }

        void LateUpdate()
        {
            if (Target == null) return;
            // Tempo NAO escalado com teto: a fisica anda em tempo nao
            // escalado (ver RaceManager), entao a camera acompanha no
            // mesmo relogio; o teto de 1/20 evita salto apos soluco.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            if (!(dt > 0f)) return;
            // NaN em qualquer estado da camera ou do alvo: encaixa de novo
            // (Snap ignora alvo NaN ate o kart ser recolocado na pista).
            Vector3 tp = Target.transform.position;
            if (float.IsNaN(tp.x) || float.IsNaN(tp.z)
                || float.IsNaN(Target.Heading)
                || float.IsNaN(transform.position.x)
                || float.IsNaN(transform.position.z)
                || float.IsNaN(_headingSmooth)
                || (_lookInit && (float.IsNaN(_lookSmooth.x)
                    || float.IsNaN(_lookSmooth.z))))
            {
                Snap();
                return;
            }
            // Teleporte/respawn: o kart reaparece longe num frame so.
            // Encaixa direto em vez de voar atravessando o cenario
            // (SmoothDamp longo cortava arvores/casas do diorama).
            if (_lastTargetInit
                && (tp - _lastTargetPos).sqrMagnitude > 18f * 18f)
            {
                Snap();
                return;
            }
            _lastTargetPos = tp;
            _lastTargetInit = true;

            // --- Estados suavizados (taxas assimetricas de proposito) ---
            // Velocidade: sobe em ~0.35s, desce em ~0.6s (a camera nao
            // "murcha" a cada toque no freio).
            float rawK = RawSpeedK();
            _speedK = Mathf.Lerp(_speedK, rawK,
                Blend(rawK > _speedK ? 3.2f : 1.8f, dt));
            // Turbo: envelope rapido na entrada (chute de FOV/distancia
            // junto do arranque) e saida lenta (sem tranco no fim).
            float boostTarget = Target.IsBoosting ? 1f : 0f;
            // Pass 4: saida do envelope mais lenta (2.4 -> 2.0): o
            // FOV/distancia assentam sem "murchar" no fim do turbo.
            _boostK = Mathf.Lerp(_boostK, boostTarget,
                Blend(boostTarget > _boostK ? 7f : 2.0f, dt));
            _steerSmooth = Mathf.Lerp(_steerSmooth,
                Mathf.Clamp(Target.SteerInput, -1f, 1f), Blend(7f, dt));
            // Vitrine so com kart travado e parado (menu/contagem);
            // entra devagar e sai rapido quando a corrida comeca.
            float idleTarget = Target.ControlsLocked
                && Mathf.Abs(Target.Speed) < 0.5f ? 1f : 0f;
            _idleK = Mathf.Lerp(_idleK, idleTarget,
                Blend(idleTarget > _idleK ? 0.8f : 3.5f, dt));

            // Rumo: mais solto parado (glide de diorama), mais firme em
            // velocidade (o kart nao foge do quadro na curva rapida).
            float headingRate = 3.4f + Ease(_speedK) * 2.0f;
            _headingSmooth = Mathf.LerpAngle(_headingSmooth,
                HeadingTarget(), Blend(headingRate, dt));
            Vector3 desired = DesiredPosition();
            Vector3 look = LookPoint();
            // Convergencia: alvo parado (pausa) e camera ja no lugar nao
            // pode ficar "engatinhando" para sempre por causa do relogio
            // nao escalado; encaixa exato e zera a velocidade da mola.
            // (Na vitrine do menu o alvo se move de proposito e este
            // ramo simplesmente nao dispara.)
            if (_lookInit && _idleK < 0.01f
                && Mathf.Abs(Mathf.DeltaAngle(_headingSmooth,
                    HeadingTarget())) < 0.01f
                && (transform.position - desired).sqrMagnitude < 0.000001f
                && (_lookSmooth - look).sqrMagnitude < 0.000001f)
            {
                _headingSmooth = HeadingTarget();
                _velocity = Vector3.zero;
                transform.position = DesiredPosition();
                _lookSmooth = look;
            }
            else
            {
                // Mola mais macia parado, mais firme rapido/turbo.
                // dt explicito: sem ele o SmoothDamp usa Time.deltaTime
                // (escalado) e a camera atrasava/adiantava vs. a fisica.
                float damp = Mathf.Lerp(0.17f, 0.10f, Ease(_speedK))
                    - _boostK * 0.015f;
                transform.position = Vector3.SmoothDamp(transform.position,
                    desired, ref _velocity, damp, Mathf.Infinity, dt);
                // Ponto de mira suavizado: tira o tremor nas correcoes,
                // mais responsivo em velocidade para a curva ler cedo.
                if (!_lookInit)
                {
                    _lookSmooth = look;
                    _lookInit = true;
                }
                else
                {
                    float lookRate = 8f + Ease(_speedK) * 6f;
                    _lookSmooth = Vector3.Lerp(_lookSmooth, look,
                        Blend(lookRate, dt));
                }
            }
            ApplyRotation(dt);

            // FOV pelo envelope: abre junto do turbo, fecha devagar.
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                float targetFov = TargetFov();
                // Pass 4: abertura acompanha o turbo mais de perto
                // (5 -> 6.5) e o fechamento relaxa (2.2 -> 1.9).
                _fov = Mathf.Lerp(_fov, targetFov,
                    Blend(targetFov > _fov ? 6.5f : 1.9f, dt));
                _cam.fieldOfView = _fov;
            }
        }
    }
}
