using UnityEngine;

namespace KartFamilia
{
    /// <summary>Kart low-poly + piloto simplificado, montados por codigo.</summary>
    public class KartVisual : MonoBehaviour
    {
        public Transform[] Wheels;
        public Transform[] FrontWheelPivots;
        public GameObject InvincibleRing;
        RacerDef _def;

        public static KartVisual Build(RacerDef def, Transform parent)
        {
            var root = new GameObject("Kart_" + def.Name);
            root.transform.SetParent(parent, false);
            var visual = root.AddComponent<KartVisual>();
            visual._def = def;
            visual.BuildKart();
            if (def.Kind == PilotKind.Cat) visual.BuildCat();
            else visual.BuildHuman();
            return visual;
        }

        void BuildKart()
        {
            Color body = _def.KartColor;
            Color dark = new Color(0.12f, 0.12f, 0.14f);
            Visuals.Box("Corpo", transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.35f, 0.42f, 2.3f), body);
            Visuals.Box("Bico", transform, new Vector3(0f, 0.34f, 1.25f), new Vector3(1.0f, 0.32f, 0.7f), body);
            Visuals.Box("Banco", transform, new Vector3(0f, 0.72f, -0.55f), new Vector3(1.0f, 0.75f, 0.35f), dark);
            Visuals.Box("Aerofolio", transform, new Vector3(0f, 0.95f, -1.25f), new Vector3(1.5f, 0.12f, 0.45f), body);
            Visuals.Box("SuporteAero", transform, new Vector3(0f, 0.65f, -1.2f), new Vector3(0.18f, 0.55f, 0.18f), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Sphere("Farol", transform, new Vector3(s * 0.38f, 0.42f, 1.58f),
                    new Vector3(0.28f, 0.28f, 0.14f), new Color(1f, 0.95f, 0.65f));
                Visuals.Cylinder("Escapamento", transform, new Vector3(s * 0.35f, 0.34f, -1.3f),
                    new Vector3(0.16f, 0.3f, 0.16f), new Color(0.65f, 0.67f, 0.70f), new Vector3(90f, 0f, 0f));
            }
            // Volante
            Visuals.Cylinder("Volante", transform, new Vector3(0f, 0.85f, 0.42f),
                new Vector3(0.55f, 0.07f, 0.55f), dark, new Vector3(65f, 0f, 0f));

            Wheels = new Transform[4];
            FrontWheelPivots = new Transform[2];
            var positions = new[]
            {
                new Vector3(-0.78f, 0.36f, 0.85f), new Vector3(0.78f, 0.36f, 0.85f),
                new Vector3(-0.82f, 0.42f, -0.85f), new Vector3(0.82f, 0.42f, -0.85f),
            };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("RodaPivot" + i);
                pivot.transform.SetParent(transform, false);
                pivot.transform.localPosition = positions[i];
                float r = i < 2 ? 0.36f : 0.44f;
                var wheel = Visuals.Cylinder("Roda", pivot.transform, Vector3.zero,
                    new Vector3(r * 2f, 0.18f, r * 2f), dark, new Vector3(0f, 0f, 90f));
                Visuals.Cylinder("Calota", wheel.transform, Vector3.zero,
                    new Vector3(0.55f, 1.05f, 0.55f), Color.white, Vector3.zero);
                Wheels[i] = wheel.transform;
                if (i < 2) FrontWheelPivots[i] = pivot.transform;
            }

            InvincibleRing = Visuals.Cylinder("MaoDoAmor", transform, new Vector3(0f, 0.75f, 0f),
                new Vector3(2.6f, 0.08f, 2.6f), new Color(1f, 0.55f, 0.75f));
            InvincibleRing.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(1f, 0.45f, 0.70f), 1.6f);
            InvincibleRing.SetActive(false);
        }

        void BuildHuman()
        {
            Color skin = _def.SkinColor;
            Color hair = _def.HairColor;
            Visuals.Cylinder("Torso", transform, new Vector3(0f, 1.05f, -0.25f),
                new Vector3(0.78f, 0.55f, 0.62f), _def.ShirtColor);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Cylinder("Braco", transform, new Vector3(s * 0.42f, 1.05f, 0.08f),
                    new Vector3(0.22f, 0.42f, 0.22f), _def.ShirtColor, new Vector3(55f, 0f, s * 18f));
                Visuals.Sphere("Mao", transform, new Vector3(s * 0.26f, 0.88f, 0.42f),
                    new Vector3(0.24f, 0.24f, 0.24f), skin);
            }
            Visuals.Sphere("Cabeca", transform, new Vector3(0f, 1.78f, -0.22f),
                new Vector3(0.72f, 0.78f, 0.72f), skin);
            // Cabelo
            if (_def.Beanie)
            {
                Visuals.Sphere("Gorro", transform, new Vector3(0f, 1.95f, -0.24f),
                    new Vector3(0.80f, 0.62f, 0.80f), new Color(0.10f, 0.10f, 0.12f));
                Visuals.Sphere("Cacheado", transform, new Vector3(0f, 1.72f, -0.50f),
                    new Vector3(0.74f, 0.55f, 0.45f), hair);
            }
            else
            {
                Visuals.Sphere("Cabelo", transform, new Vector3(0f, 1.94f, -0.30f),
                    new Vector3(0.78f, 0.66f, 0.78f), hair);
                if (_def.LongHair)
                    Visuals.Box("CabeloLongo", transform, new Vector3(0f, 1.30f, -0.58f),
                        new Vector3(0.80f, 1.15f, 0.30f), hair);
                if (_def.PurpleStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Box("MechaRoxa", transform, new Vector3(s * 0.30f, 1.55f, -0.45f),
                            new Vector3(0.16f, 0.95f, 0.16f), new Color(0.62f, 0.30f, 0.90f));
                if (_def.GreyStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Box("MechaGrisalha", transform, new Vector3(s * 0.28f, 1.98f, -0.18f),
                            new Vector3(0.15f, 0.45f, 0.55f), new Color(0.80f, 0.80f, 0.82f));
            }
            // Barbas
            if (_def.BigBeard)
                Visuals.Sphere("BarbaGrande", transform, new Vector3(0f, 1.48f, 0.02f),
                    new Vector3(0.72f, 0.85f, 0.55f), hair);
            if (_def.ThinBeard)
                Visuals.Sphere("BarbaRalinha", transform, new Vector3(0f, 1.55f, 0.04f),
                    new Vector3(0.62f, 0.42f, 0.42f), hair);
            // Olhos e oculos
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Sphere("Olho", transform, new Vector3(s * 0.15f, 1.82f, 0.12f),
                    new Vector3(0.11f, 0.13f, 0.08f), _def.EyeColor);
                if (_def.Glasses)
                {
                    Visuals.Box("Lente", transform, new Vector3(s * 0.16f, 1.83f, 0.15f),
                        new Vector3(0.28f, 0.26f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
                }
            }
            if (_def.Glasses)
                Visuals.Box("PonteOculos", transform, new Vector3(0f, 1.86f, 0.15f),
                    new Vector3(0.14f, 0.05f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
        }

        void BuildCat()
        {
            Color fur = _def.SkinColor;
            Color patch = _def.PatchColor;
            Visuals.Sphere("CorpoGato", transform, new Vector3(0f, 0.95f, -0.30f),
                new Vector3(0.85f, 0.95f, 0.95f), fur);
            // Mancha no peito (Luna branca, Mimita caramelo)
            if (_def.Name == "Luna" || _def.Name == "Mimita")
                Visuals.Sphere("Peito", transform, new Vector3(0f, 0.95f, 0.10f),
                    new Vector3(0.55f, 0.75f, 0.45f), patch);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Cylinder("Patinha", transform, new Vector3(s * 0.30f, 0.95f, 0.15f),
                    new Vector3(0.20f, 0.38f, 0.20f), fur, new Vector3(55f, 0f, s * 12f));
                Visuals.Sphere("Pata", transform, new Vector3(s * 0.24f, 0.88f, 0.42f),
                    new Vector3(0.24f, 0.20f, 0.24f), _def.Name == "Luna" ? patch : fur);
            }
            Visuals.Sphere("CabecaGato", transform, new Vector3(0f, 1.72f, -0.18f),
                new Vector3(0.82f, 0.75f, 0.78f), fur);
            if (_def.Name == "Mimita")
            {
                Visuals.Sphere("ManchaCaramelo", transform, new Vector3(0.24f, 1.88f, 0.05f),
                    new Vector3(0.45f, 0.45f, 0.45f), patch);
                Visuals.Sphere("ManchaBranca", transform, new Vector3(-0.22f, 1.58f, 0.10f),
                    new Vector3(0.40f, 0.40f, 0.40f), Color.white);
            }
            if (_def.Name == "Luna")
                Visuals.Sphere("FocinhoBranco", transform, new Vector3(0f, 1.58f, 0.16f),
                    new Vector3(0.48f, 0.40f, 0.36f), patch);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Visuals.Cone("Orelha", transform, new Vector3(s * 0.28f, 2.18f, -0.22f),
                    0.20f, 0.45f, fur, 6);
                ear.transform.rotation = Quaternion.Euler(0f, 0f, s * -12f);
                Visuals.Sphere("OlhoGato", transform, new Vector3(s * 0.17f, 1.78f, 0.17f),
                    new Vector3(0.15f, 0.18f, 0.08f), _def.EyeColor);
                Visuals.Sphere("Pupila", transform, new Vector3(s * 0.17f, 1.78f, 0.22f),
                    new Vector3(0.05f, 0.12f, 0.04f), Color.black);
            }
            Visuals.Sphere("Nariz", transform, new Vector3(0f, 1.62f, 0.22f),
                new Vector3(0.14f, 0.09f, 0.08f), new Color(0.95f, 0.55f, 0.65f));
            // Rabo curvado
            Vector3 tailBase = new Vector3(0.35f, 0.75f, -0.85f);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f;
                Vector3 p = tailBase + new Vector3(0.25f * t, 0.55f * t, -0.45f * t);
                Visuals.Sphere("Rabo", transform, p, Vector3.one * 0.24f, fur);
            }
            if (_def.Name == "Gaia")
                Visuals.Cylinder("Coleira", transform, new Vector3(0f, 1.38f, -0.20f),
                    new Vector3(0.72f, 0.10f, 0.72f), new Color(0.98f, 0.80f, 0.15f));
        }

        public void Animate(float speed, float steer, float dt)
        {
            float spin = speed * dt * 140f;
            if (Wheels != null)
                foreach (var w in Wheels) w.Rotate(0f, spin, 0f, Space.Self);
            if (FrontWheelPivots != null)
                foreach (var p in FrontWheelPivots)
                    p.localRotation = Quaternion.Euler(0f, steer * 28f, 0f);
        }
    }
}
