using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Camera de perseguicao do diorama: um pouco alta e afastada para
    /// emoldurar o kart com pista e cenario, suavizacao independente de
    /// framerate e um leve "chute" de FOV no turbo (so visual).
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

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _fov = _cam.fieldOfView;
        }

        public void Snap()
        {
            if (Target == null) return;
            // Alvo com posicao NaN: nao envenena a camera; o Tick do kart
            // recoloca ele na pista e o LateUpdate encaixa no frame seguinte.
            Vector3 tp = Target.transform.position;
            if (float.IsNaN(tp.x) || float.IsNaN(tp.z)
                || float.IsNaN(Target.Heading)) return;
            _headingSmooth = Target.Heading;
            _velocity = Vector3.zero;
            transform.position = DesiredPosition();
            _lookSmooth = LookPoint();
            _lookInit = true;
            transform.LookAt(_lookSmooth);
            // Rolagem bem leve contra a curva: sensacao de brinquedo
            // inclinando, sem enjoar (max ~1.6 grau)
            float speedK = Mathf.Clamp01(Mathf.Abs(Target.Speed) / 28f);
            float roll = -Target.SteerInput * speedK * 1.6f;
            transform.Rotate(0f, 0f, roll, Space.Self);
        }

        Vector3 DesiredPosition()
        {
            float r = _headingSmooth * Mathf.Deg2Rad;
            Vector3 back = new Vector3(-Mathf.Sin(r), 0f, -Mathf.Cos(r));
            // Camera um pouco mais alta e afastada: leitura de diorama,
            // com o kart emoldurado pela pista e pelo cenario fofo
            // Afasta e sobe um pouquinho com a velocidade: leitura de
            // diorama em baixa, pista a frente em alta (so visual)
            float speedK = Target != null
                ? Mathf.Clamp01(Mathf.Abs(Target.Speed) / 28f) : 0f;
            // Um tiquinho mais perto e mais baixa: piloto e kart leem
            // maior na tela do celular sem perder a pista a frente
            float dist = 10.0f + speedK * 1.1f
                + (Target != null && Target.IsBoosting ? 0.9f : 0f);
            return Target.transform.position + back * dist
                + Vector3.up * (5.15f + speedK * 0.5f);
        }

        Vector3 LookPoint()
        {
            return Target.transform.position + Target.Forward * 5.9f + Vector3.up * 1.08f;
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
            // Suavizacao exponencial: mesmo comportamento a 30/60/120 fps
            float headingBlend = 1f - Mathf.Exp(-dt * 4.2f);
            _headingSmooth = Mathf.LerpAngle(_headingSmooth, Target.Heading, headingBlend);
            Vector3 desired = DesiredPosition();
            Vector3 look = LookPoint();
            // Convergencia: alvo parado (pausa) e camera ja no lugar nao
            // pode ficar "engatinhando" para sempre por causa do relogio
            // nao escalado; encaixa exato e zera a velocidade da mola.
            if (_lookInit
                && Mathf.Abs(Mathf.DeltaAngle(_headingSmooth, Target.Heading)) < 0.01f
                && (transform.position - desired).sqrMagnitude < 0.000001f
                && (_lookSmooth - look).sqrMagnitude < 0.000001f)
            {
                _headingSmooth = Target.Heading;
                _velocity = Vector3.zero;
                transform.position = DesiredPosition();
                _lookSmooth = look;
            }
            else
            {
                // dt explicito: sem ele o SmoothDamp usa Time.deltaTime
                // (escalado) e a camera atrasava/adiantava vs. a fisica.
                transform.position = Vector3.SmoothDamp(transform.position,
                    desired, ref _velocity, 0.12f, Mathf.Infinity, dt);
                // Ponto de mira suavizado: tira o tremor nas correcoes
                if (!_lookInit)
                {
                    _lookSmooth = look;
                    _lookInit = true;
                }
                else
                {
                    float lookBlend = 1f - Mathf.Exp(-dt * 10f);
                    _lookSmooth = Vector3.Lerp(_lookSmooth, look, lookBlend);
                }
            }
            transform.LookAt(_lookSmooth);
            // Rolagem bem leve contra a curva: sensacao de brinquedo
            // inclinando, sem enjoar (max ~1.6 grau)
            float speedK = Mathf.Clamp01(Mathf.Abs(Target.Speed) / 28f);
            float roll = -Target.SteerInput * speedK * 1.6f;
            transform.Rotate(0f, 0f, roll, Space.Self);

            // FOV abre um pouquinho no turbo e volta suave: sensacao de
            // velocidade sem mexer em nada da jogabilidade
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                float targetFov = 55f
                    + Mathf.Clamp01(Mathf.Abs(Target.Speed) / 28f) * 2f
                    + (Target.IsBoosting ? 3f : 0f);
                _fov = Mathf.Lerp(_fov, targetFov, 1f - Mathf.Exp(-dt * 3f));
                _cam.fieldOfView = _fov;
            }
        }
    }
}
