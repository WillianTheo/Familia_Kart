using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Kart de brinquedo + piloto chibi, montados por codigo.
    /// Direcao de arte: diorama estilo Link's Awakening (remake) — carroceria
    /// envernizada e arredondada, rodas gordinhas, cabecas grandes, olhos com
    /// brilho e bochechas rosadas. Os tracos de identidade de cada piloto
    /// (barbas, oculos, mechas, gorro, pelagens) ficam como definidos.
    /// </summary>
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
            Color dark = new Color(0.16f, 0.16f, 0.20f);
            Color cream = new Color(0.99f, 0.96f, 0.88f);
            var paint = Visuals.Glossy(body);

            // Carroceria arredondada: base, bico fofo e laterais em capsula
            Visuals.WithMaterial(Visuals.Box("Corpo", transform, new Vector3(0f, 0.40f, -0.05f),
                new Vector3(1.38f, 0.44f, 2.25f), body), paint);
            Visuals.WithMaterial(Visuals.Sphere("Bico", transform, new Vector3(0f, 0.40f, 1.12f),
                new Vector3(1.28f, 0.62f, 1.05f), body), paint);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.WithMaterial(Visuals.Capsule("Lateral", transform,
                    new Vector3(s * 0.68f, 0.44f, -0.15f),
                    new Vector3(0.42f, 0.85f, 0.42f), body, new Vector3(90f, 0f, 0f)), paint);
                // Para-lamas sobre as rodas traseiras
                Visuals.WithMaterial(Visuals.Sphere("Paralama", transform,
                    new Vector3(s * 0.82f, 0.78f, -0.85f),
                    new Vector3(0.52f, 0.42f, 1.15f), body), paint);
            }
            // Faixa creme no bico e numero redondinho na frente
            Visuals.Box("FaixaBico", transform, new Vector3(0f, 0.66f, 1.28f),
                new Vector3(0.42f, 0.10f, 0.85f), cream);
            Visuals.Cylinder("BolinhaFrente", transform, new Vector3(0f, 0.52f, 1.62f),
                new Vector3(0.52f, 0.10f, 0.52f), cream, new Vector3(90f, 0f, 0f));
            // Banco acolchoado na cor do kart escurecida + encosto arredondado
            Color seat = body * 0.55f;
            seat.a = 1f;
            Visuals.Sphere("Banco", transform, new Vector3(0f, 0.62f, -0.52f),
                new Vector3(1.05f, 0.55f, 0.85f), seat);
            Visuals.Sphere("Encosto", transform, new Vector3(0f, 0.98f, -0.78f),
                new Vector3(1.05f, 0.95f, 0.42f), seat);
            // Aerofolio envernizado com pontas arredondadas
            Visuals.WithMaterial(Visuals.Box("Aerofolio", transform, new Vector3(0f, 1.02f, -1.28f),
                new Vector3(1.62f, 0.13f, 0.5f), body), paint);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.WithMaterial(Visuals.Sphere("PontaAero", transform,
                    new Vector3(s * 0.82f, 1.02f, -1.28f),
                    new Vector3(0.22f, 0.30f, 0.55f), body), paint);
                Visuals.Box("SuporteAero", transform, new Vector3(s * 0.42f, 0.72f, -1.24f),
                    new Vector3(0.16f, 0.55f, 0.16f), dark);
                // Farois acesos e escapamentos cromados
                var headlight = Visuals.Sphere("Farol", transform, new Vector3(s * 0.42f, 0.48f, 1.56f),
                    new Vector3(0.32f, 0.32f, 0.18f), new Color(1f, 0.95f, 0.65f));
                headlight.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.92f, 0.60f), 0.9f);
                Visuals.WithMaterial(Visuals.Cylinder("Escapamento", transform,
                    new Vector3(s * 0.36f, 0.36f, -1.34f),
                    new Vector3(0.20f, 0.34f, 0.20f), new Color(0.78f, 0.80f, 0.84f),
                    new Vector3(90f, 0f, 0f)), Visuals.Glossy(new Color(0.78f, 0.80f, 0.84f)));
            }
            // Volante gordinho com miolo colorido
            Visuals.Cylinder("Volante", transform, new Vector3(0f, 0.88f, 0.42f),
                new Vector3(0.60f, 0.09f, 0.60f), dark, new Vector3(65f, 0f, 0f));
            Visuals.Sphere("MioloVolante", transform, new Vector3(0f, 0.90f, 0.44f),
                Vector3.one * 0.22f, body);

            Wheels = new Transform[4];
            FrontWheelPivots = new Transform[2];
            var positions = new[]
            {
                new Vector3(-0.80f, 0.38f, 0.85f), new Vector3(0.80f, 0.38f, 0.85f),
                new Vector3(-0.84f, 0.45f, -0.85f), new Vector3(0.84f, 0.45f, -0.85f),
            };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("RodaPivot" + i);
                pivot.transform.SetParent(transform, false);
                pivot.transform.localPosition = positions[i];
                float r = i < 2 ? 0.38f : 0.47f;
                var wheel = Visuals.Cylinder("Roda", pivot.transform, Vector3.zero,
                    new Vector3(r * 2f, 0.30f, r * 2f), dark, new Vector3(0f, 0f, 90f));
                // Faixa branca e calota na cor do kart, bem brinquedo
                Visuals.Cylinder("FaixaRoda", wheel.transform, Vector3.zero,
                    new Vector3(0.78f, 1.02f, 0.78f), cream, Vector3.zero);
                Visuals.WithMaterial(Visuals.Cylinder("Calota", wheel.transform, Vector3.zero,
                    new Vector3(0.52f, 1.06f, 0.52f), body, Vector3.zero), paint);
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
            // Torso chibi arredondado
            Visuals.Sphere("Torso", transform, new Vector3(0f, 1.08f, -0.28f),
                new Vector3(0.86f, 0.92f, 0.72f), _def.ShirtColor);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Capsule("Braco", transform, new Vector3(s * 0.44f, 1.08f, 0.06f),
                    new Vector3(0.26f, 0.42f, 0.26f), _def.ShirtColor, new Vector3(55f, 0f, s * 18f));
                Visuals.Sphere("Mao", transform, new Vector3(s * 0.27f, 0.90f, 0.42f),
                    new Vector3(0.27f, 0.27f, 0.27f), skin);
            }
            // Cabeca grande de diorama
            Visuals.Sphere("Cabeca", transform, new Vector3(0f, 1.86f, -0.22f),
                new Vector3(0.88f, 0.92f, 0.86f), skin);
            // Orelhinhas
            for (int s = -1; s <= 1; s += 2)
                Visuals.Sphere("Orelha", transform, new Vector3(s * 0.44f, 1.84f, -0.22f),
                    Vector3.one * 0.22f, skin);
            // Cabelo
            if (_def.Beanie)
            {
                Visuals.Sphere("Gorro", transform, new Vector3(0f, 2.06f, -0.24f),
                    new Vector3(0.96f, 0.72f, 0.96f), new Color(0.10f, 0.10f, 0.12f));
                Visuals.Cylinder("BarraGorro", transform, new Vector3(0f, 1.98f, -0.24f),
                    new Vector3(0.94f, 0.16f, 0.94f), new Color(0.16f, 0.16f, 0.20f));
                Visuals.Sphere("Cacheado", transform, new Vector3(0f, 1.80f, -0.55f),
                    new Vector3(0.88f, 0.62f, 0.50f), hair);
            }
            else
            {
                Visuals.Sphere("Cabelo", transform, new Vector3(0f, 2.04f, -0.32f),
                    new Vector3(0.94f, 0.78f, 0.92f), hair);
                if (_def.LongHair)
                {
                    Visuals.Sphere("CabeloLongo", transform, new Vector3(0f, 1.42f, -0.62f),
                        new Vector3(0.95f, 1.35f, 0.42f), hair);
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Capsule("MechaLateral", transform,
                            new Vector3(s * 0.42f, 1.55f, -0.38f),
                            new Vector3(0.30f, 0.55f, 0.30f), hair);
                }
                if (_def.PurpleStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Capsule("MechaRoxa", transform, new Vector3(s * 0.36f, 1.62f, -0.48f),
                            new Vector3(0.20f, 0.52f, 0.20f), new Color(0.62f, 0.30f, 0.90f));
                if (_def.GreyStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Box("MechaGrisalha", transform, new Vector3(s * 0.33f, 2.10f, -0.16f),
                            new Vector3(0.18f, 0.50f, 0.62f), new Color(0.80f, 0.80f, 0.82f));
            }
            // Barbas
            if (_def.BigBeard)
            {
                Visuals.Sphere("BarbaGrande", transform, new Vector3(0f, 1.54f, 0.04f),
                    new Vector3(0.86f, 0.98f, 0.62f), hair);
                Visuals.Sphere("Bigode", transform, new Vector3(0f, 1.76f, 0.20f),
                    new Vector3(0.55f, 0.24f, 0.28f), hair);
            }
            if (_def.ThinBeard)
                Visuals.Sphere("BarbaRalinha", transform, new Vector3(0f, 1.62f, 0.06f),
                    new Vector3(0.74f, 0.48f, 0.48f), hair);
            // Olhos grandes com brilho, narizinho e bochechas rosadas
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Sphere("Olho", transform, new Vector3(s * 0.18f, 1.92f, 0.16f),
                    new Vector3(0.14f, 0.18f, 0.10f), _def.EyeColor);
                Visuals.Sphere("BrilhoOlho", transform, new Vector3(s * 0.15f, 1.97f, 0.22f),
                    Vector3.one * 0.055f, Color.white);
                Visuals.Sphere("Bochecha", transform, new Vector3(s * 0.32f, 1.74f, 0.13f),
                    new Vector3(0.20f, 0.13f, 0.08f), new Color(0.98f, 0.62f, 0.62f));
                if (_def.Glasses)
                {
                    Visuals.Box("Lente", transform, new Vector3(s * 0.19f, 1.93f, 0.20f),
                        new Vector3(0.34f, 0.32f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
                    Visuals.Box("VidroLente", transform, new Vector3(s * 0.19f, 1.93f, 0.23f),
                        new Vector3(0.27f, 0.25f, 0.03f), new Color(0.75f, 0.90f, 0.98f));
                }
            }
            Visuals.Sphere("Nariz", transform, new Vector3(0f, 1.82f, 0.22f),
                Vector3.one * 0.11f, skin * 0.92f);
            if (_def.Glasses)
                Visuals.Box("PonteOculos", transform, new Vector3(0f, 1.97f, 0.20f),
                    new Vector3(0.16f, 0.06f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
        }

        void BuildCat()
        {
            Color fur = _def.SkinColor;
            Color patch = _def.PatchColor;
            // Corpinho redondo de pelucia
            Visuals.Sphere("CorpoGato", transform, new Vector3(0f, 0.98f, -0.30f),
                new Vector3(0.95f, 1.02f, 1.0f), fur);
            // Mancha no peito (Luna branca, Mimita caramelo)
            if (_def.Name == "Luna" || _def.Name == "Mimita")
                Visuals.Sphere("Peito", transform, new Vector3(0f, 0.98f, 0.12f),
                    new Vector3(0.60f, 0.80f, 0.48f), patch);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Capsule("Patinha", transform, new Vector3(s * 0.32f, 0.98f, 0.14f),
                    new Vector3(0.24f, 0.40f, 0.24f), fur, new Vector3(55f, 0f, s * 12f));
                Visuals.Sphere("Pata", transform, new Vector3(s * 0.26f, 0.90f, 0.42f),
                    new Vector3(0.28f, 0.23f, 0.28f), _def.Name == "Luna" ? patch : fur);
            }
            // Cabecao chibi
            Visuals.Sphere("CabecaGato", transform, new Vector3(0f, 1.82f, -0.18f),
                new Vector3(0.98f, 0.88f, 0.92f), fur);
            if (_def.Name == "Mimita")
            {
                Visuals.Sphere("ManchaCaramelo", transform, new Vector3(0.28f, 2.00f, 0.06f),
                    new Vector3(0.52f, 0.52f, 0.52f), patch);
                Visuals.Sphere("ManchaBranca", transform, new Vector3(-0.26f, 1.66f, 0.12f),
                    new Vector3(0.46f, 0.46f, 0.46f), Color.white);
            }
            if (_def.Name == "Luna")
                Visuals.Sphere("FocinhoBranco", transform, new Vector3(0f, 1.66f, 0.18f),
                    new Vector3(0.55f, 0.45f, 0.40f), patch);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Visuals.Cone("Orelha", transform, new Vector3(s * 0.33f, 2.32f, -0.22f),
                    0.24f, 0.52f, fur, 8);
                ear.transform.rotation = Quaternion.Euler(0f, 0f, s * -12f);
                var inner = Visuals.Cone("OrelhaInterna", transform, new Vector3(s * 0.33f, 2.30f, -0.13f),
                    0.13f, 0.34f, new Color(0.98f, 0.68f, 0.76f), 8);
                inner.transform.rotation = Quaternion.Euler(0f, 0f, s * -12f);
                // Olhos grandes amarelos com pupila e brilho
                Visuals.Sphere("OlhoGato", transform, new Vector3(s * 0.20f, 1.90f, 0.21f),
                    new Vector3(0.19f, 0.23f, 0.10f), _def.EyeColor);
                Visuals.Sphere("Pupila", transform, new Vector3(s * 0.20f, 1.90f, 0.27f),
                    new Vector3(0.06f, 0.15f, 0.05f), Color.black);
                Visuals.Sphere("BrilhoOlho", transform, new Vector3(s * 0.16f, 1.97f, 0.28f),
                    Vector3.one * 0.06f, Color.white);
                Visuals.Sphere("Bochecha", transform, new Vector3(s * 0.38f, 1.72f, 0.16f),
                    new Vector3(0.22f, 0.14f, 0.08f), new Color(0.98f, 0.68f, 0.72f));
                // Bigodinhos
                for (int w = 0; w < 2; w++)
                    Visuals.Box("BigodeGato", transform,
                        new Vector3(s * 0.42f, 1.70f - w * 0.09f, 0.24f),
                        new Vector3(0.42f, 0.025f, 0.025f), new Color(0.95f, 0.95f, 0.95f),
                        new Vector3(0f, s * -18f, s * (w == 0 ? 8f : -6f)));
            }
            Visuals.Sphere("Nariz", transform, new Vector3(0f, 1.72f, 0.27f),
                new Vector3(0.16f, 0.11f, 0.09f), new Color(0.95f, 0.55f, 0.65f));
            // Rabo curvado e fofinho, com pontinha
            Vector3 tailBase = new Vector3(0.38f, 0.78f, -0.88f);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Vector3 p = tailBase + new Vector3(0.28f * t, 0.62f * t, -0.42f * t);
                Color c = i == 4 && _def.Name == "Luna" ? patch : fur;
                Visuals.Sphere("Rabo", transform, p, Vector3.one * (0.27f - t * 0.05f), c);
            }
            if (_def.Name == "Gaia")
            {
                Visuals.Cylinder("Coleira", transform, new Vector3(0f, 1.46f, -0.20f),
                    new Vector3(0.80f, 0.11f, 0.80f), new Color(0.98f, 0.80f, 0.15f));
                Visuals.Sphere("Guizo", transform, new Vector3(0f, 1.38f, 0.18f),
                    Vector3.one * 0.18f, new Color(0.98f, 0.80f, 0.15f));
            }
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
