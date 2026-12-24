using UnityEngine;

namespace KartFamilia
{
    public class ChaseCamera : MonoBehaviour
    {
        public KartController Target;
        Vector3 _velocity;
        float _headingSmooth;

        public void Snap()
        {
            if (Target == null) return;
            _headingSmooth = Target.Heading;
            transform.position = DesiredPosition();
            LookAtTarget();
        }

        Vector3 DesiredPosition()
        {
            float r = _headingSmooth * Mathf.Deg2Rad;
            Vector3 back = new Vector3(-Mathf.Sin(r), 0f, -Mathf.Cos(r));
            // Camera um pouco mais alta e afastada: leitura de diorama,
            // com o kart emoldurado pela pista e pelo cenario fofo
            float dist = Target != null && Target.IsBoosting ? 12.2f : 10.8f;
            return Target.transform.position + back * dist + Vector3.up * 5.6f;
        }

        void LookAtTarget()
        {
            Vector3 look = Target.transform.position + Target.Forward * 6.2f + Vector3.up * 1.15f;
            transform.LookAt(look);
        }

        void LateUpdate()
        {
            if (Target == null) return;
            _headingSmooth = Mathf.LerpAngle(_headingSmooth, Target.Heading, Time.deltaTime * 4.5f);
            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref _velocity, 0.12f);
            LookAtTarget();
        }
    }
}
