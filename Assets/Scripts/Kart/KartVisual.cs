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
        Transform _steeringPivot;
        Transform[] _tail;
        Vector3[] _tailBase;
        float _lean;
        float _pitch;
        float _lastSpeed;
        float _phase;
        float _clock; // relogio acumulado do dt: pausa congela a animacao
        Camera _cam;  // Camera.main cacheada (busca por tag nao e gratis)
        // Easter eggs da familia (so visual; dados vem do KartController pai)
        KartController _kart;
        Transform _pilotRoot;
        Transform[] _arms, _hands, _biceps;
        Vector3[] _armBase, _handBase;
        Quaternion[] _armBaseRot;
        Transform _bun, _bunTie;
        Transform[] _hairParts;
        Vector3[] _hairBaseScale;
        float _bunK;
        Transform _lunaFoot;
        GameObject _bubble;
        Transform _bubbleBody;
        TextMesh _bubbleText;
        float _bubbleTimer, _bubbleDuration, _bubbleCooldown;
        int _lastPosition;
        float _flexTimer;
        float _gabiK = 1f;
        Transform[] _headParts;
        Vector3[] _headBasePos;
        Quaternion[] _headBaseRot;
        float _headYaw;
        KartController[] _allKarts;
        // Fumacinha do escapamento: piscina de esferas transparentes em
        // espaco de mundo, puramente visual
        const int PuffCount = 6;
        GameObject[] _puffs;
        Material[] _puffMats;
        float[] _puffLife;
        Vector3[] _puffVel;
        int _puffNext;
        float _puffTimer;
        static Transform _puffRoot;

        public static KartVisual Build(RacerDef def, Transform parent)
        {
            var root = new GameObject("Kart_" + def.Name);
            root.transform.SetParent(parent, false);
            var visual = root.AddComponent<KartVisual>();
            visual._def = def;
            visual.BuildKart();
            var pilot = new GameObject("Piloto");
            pilot.transform.SetParent(root.transform, false);
            visual._pilotRoot = pilot.transform;
            if (def.Kind == PilotKind.Cat) visual.BuildCat();
            else visual.BuildHuman();
            visual.BuildEasterEgg();
            visual.ApplyShadowBudget();
            // O coque da Andrielly nasce com escala ~0 (cresce na ultima
            // volta), entao o orcamento de sombras o desligaria pelo
            // volume inicial e ele nunca projetaria sombra ja crescido.
            if (visual._bun != null)
            {
                var bunRenderer = visual._bun.GetComponent<MeshRenderer>();
                if (bunRenderer != null)
                    bunRenderer.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return visual;
        }

        void BuildKart()
        {
            Color body = _def.KartColor;
            Color dark = new Color(0.16f, 0.16f, 0.20f);
            Color cream = new Color(0.99f, 0.96f, 0.88f);
            var paint = Visuals.Glossy(body);
            _phase = (Mathf.Abs(_def.Name.GetHashCode()) % 628) / 100f;

            // Sombra bolha macia: assenta o kart de brinquedo no chao mesmo
            // longe da camera (onde a sombra real ja acabou)
            var blob = Visuals.Cylinder("SombraBolha", transform, new Vector3(0f, 0.035f, -0.05f),
                new Vector3(2.25f, 0.02f, 2.95f), Color.black);
            blob.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(0.08f, 0.10f, 0.16f, 0.34f));
            Visuals.NoShadow(blob, true);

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
                // Numero redondinho na lateral, bem kart de brinquedo
                var roundel = Visuals.Cylinder("NumeroLateral", transform,
                    new Vector3(s * 0.88f, 0.47f, 0.28f),
                    new Vector3(0.56f, 0.05f, 0.56f), cream, new Vector3(0f, 0f, 90f));
                Visuals.NoShadow(roundel, true);
            }
            // Lanterna traseira acesa: e o que o rival ve perseguindo
            var tailLight = Visuals.Box("Lanterna", transform, new Vector3(0f, 0.60f, -1.20f),
                new Vector3(1.08f, 0.19f, 0.09f), new Color(0.95f, 0.20f, 0.22f));
            tailLight.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(0.95f, 0.18f, 0.20f), 1.35f);
            Visuals.NoShadow(tailLight, true);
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
            // Aerofolio envernizado com pontas creme: de tras, o kart
            // escuro (Gabi, Gaia) ganha contorno contra o asfalto
            Visuals.WithMaterial(Visuals.Box("Aerofolio", transform, new Vector3(0f, 1.02f, -1.28f),
                new Vector3(1.62f, 0.13f, 0.5f), body), paint);
            var aeroStripe = Visuals.Box("FaixaAero", transform, new Vector3(0f, 1.02f, -1.545f),
                new Vector3(1.34f, 0.10f, 0.04f), cream);
            Visuals.NoShadow(aeroStripe, true);
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Sphere("PontaAero", transform,
                    new Vector3(s * 0.82f, 1.02f, -1.28f),
                    new Vector3(0.22f, 0.30f, 0.55f), cream);
                Visuals.Box("SuporteAero", transform, new Vector3(s * 0.42f, 0.72f, -1.24f),
                    new Vector3(0.16f, 0.55f, 0.16f), dark);
                // Farois acesos e escapamentos cromados
                var headlight = Visuals.Sphere("Farol", transform, new Vector3(s * 0.42f, 0.48f, 1.56f),
                    new Vector3(0.32f, 0.32f, 0.18f), new Color(1f, 0.95f, 0.65f));
                headlight.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.92f, 0.60f), 1.25f);
                Visuals.WithMaterial(Visuals.Cylinder("Escapamento", transform,
                    new Vector3(s * 0.36f, 0.36f, -1.34f),
                    new Vector3(0.20f, 0.34f, 0.20f), new Color(0.78f, 0.80f, 0.84f),
                    new Vector3(90f, 0f, 0f)), Visuals.Glossy(new Color(0.78f, 0.80f, 0.84f)));
                // Boquinha escura do escapamento
                var exhaustMouth = Visuals.Cylinder("BocaEscapamento", transform,
                    new Vector3(s * 0.36f, 0.36f, -1.69f),
                    new Vector3(0.14f, 0.03f, 0.14f), dark, new Vector3(90f, 0f, 0f));
                Visuals.NoShadow(exhaustMouth, true);
            }
            // Volante gordinho com miolo colorido e raios, num pivo que
            // gira junto com a direcao (so visual, ver Animate)
            var steeringGo = new GameObject("VolantePivo");
            steeringGo.transform.SetParent(transform, false);
            steeringGo.transform.localPosition = new Vector3(0f, 0.88f, 0.42f);
            steeringGo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            _steeringPivot = steeringGo.transform;
            Visuals.Cylinder("Volante", _steeringPivot, Vector3.zero,
                new Vector3(0.60f, 0.09f, 0.60f), dark);
            var spokeH = Visuals.Box("RaioVolante", _steeringPivot, new Vector3(0f, 0.05f, 0f),
                new Vector3(0.54f, 0.05f, 0.10f), dark);
            Visuals.NoShadow(spokeH, true);
            var spokeV = Visuals.Box("RaioVolante", _steeringPivot, new Vector3(0f, 0.05f, 0f),
                new Vector3(0.10f, 0.05f, 0.54f), dark);
            Visuals.NoShadow(spokeV, true);
            Visuals.Sphere("MioloVolante", _steeringPivot, new Vector3(0f, 0.07f, 0f),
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

            // Achatado no chao, como um anel de luz sob o kart: o disco
            // antigo a 0,75 m cortava o piloto no meio e escondia o kart.
            InvincibleRing = Visuals.Cylinder("MaoDoAmor", transform, new Vector3(0f, 0.06f, 0f),
                new Vector3(2.6f, 0.025f, 2.6f), new Color(1f, 0.55f, 0.75f));
            InvincibleRing.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(1f, 0.45f, 0.70f), 1.6f);
            Visuals.NoShadow(InvincibleRing, true);
            InvincibleRing.SetActive(false);
        }

        void BuildHuman()
        {
            Color skin = _def.SkinColor;
            Color hair = _def.HairColor;
            // Torso chibi arredondado
            Visuals.Sphere("Torso", _pilotRoot.transform, new Vector3(0f, 1.08f, -0.28f),
                new Vector3(0.86f, 0.92f, 0.72f), _def.ShirtColor);
            // Numero nas costas da camiseta: identidade vista de tras,
            // que e como a camera de perseguicao enxerga o piloto
            var backNumber = Visuals.Cylinder("NumeroCostas", _pilotRoot.transform,
                new Vector3(0f, 1.14f, -0.62f),
                new Vector3(0.44f, 0.05f, 0.44f), new Color(0.99f, 0.96f, 0.88f),
                new Vector3(90f, 0f, 0f));
            Visuals.NoShadow(backNumber, true);
            _arms = new Transform[2];
            _hands = new Transform[2];
            _armBase = new Vector3[2];
            _handBase = new Vector3[2];
            _armBaseRot = new Quaternion[2];
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s < 0 ? 0 : 1;
                _arms[idx] = Visuals.Capsule("Braco", _pilotRoot.transform,
                    new Vector3(s * 0.44f, 1.08f, 0.06f),
                    new Vector3(0.26f, 0.42f, 0.26f), _def.ShirtColor,
                    new Vector3(55f, 0f, s * 18f)).transform;
                _hands[idx] = Visuals.Sphere("Mao", _pilotRoot.transform,
                    new Vector3(s * 0.27f, 0.90f, 0.42f),
                    new Vector3(0.27f, 0.27f, 0.27f), skin).transform;
                _armBase[idx] = _arms[idx].localPosition;
                _handBase[idx] = _hands[idx].localPosition;
                _armBaseRot[idx] = _arms[idx].localRotation;
            }
            // Cabeca grande de diorama
            Visuals.Sphere("Cabeca", _pilotRoot.transform, new Vector3(0f, 1.86f, -0.22f),
                new Vector3(0.88f, 0.92f, 0.86f), skin);
            // Orelhinhas
            for (int s = -1; s <= 1; s += 2)
                Visuals.Sphere("Orelha", _pilotRoot.transform, new Vector3(s * 0.44f, 1.84f, -0.22f),
                    Vector3.one * 0.22f, skin);
            // Cabelo
            if (_def.Beanie)
            {
                Visuals.Sphere("Gorro", _pilotRoot.transform, new Vector3(0f, 2.06f, -0.24f),
                    new Vector3(0.96f, 0.72f, 0.96f), new Color(0.10f, 0.10f, 0.12f));
                Visuals.Cylinder("BarraGorro", _pilotRoot.transform, new Vector3(0f, 1.98f, -0.24f),
                    new Vector3(0.94f, 0.16f, 0.94f), new Color(0.16f, 0.16f, 0.20f));
                Visuals.Sphere("Cacheado", _pilotRoot.transform, new Vector3(0f, 1.80f, -0.55f),
                    new Vector3(0.88f, 0.62f, 0.50f), hair);
            }
            else
            {
                Visuals.Sphere("Cabelo", _pilotRoot.transform, new Vector3(0f, 2.04f, -0.32f),
                    new Vector3(0.94f, 0.78f, 0.92f), hair);
                if (_def.LongHair)
                {
                    _hairParts = new Transform[3];
                    _hairBaseScale = new Vector3[3];
                    _hairParts[0] = Visuals.Sphere("CabeloLongo", _pilotRoot.transform,
                        new Vector3(0f, 1.42f, -0.62f),
                        new Vector3(0.95f, 1.35f, 0.42f), hair).transform;
                    for (int s = -1; s <= 1; s += 2)
                        _hairParts[s < 0 ? 1 : 2] = Visuals.Capsule("MechaLateral",
                            _pilotRoot.transform, new Vector3(s * 0.42f, 1.55f, -0.38f),
                            new Vector3(0.30f, 0.55f, 0.30f), hair).transform;
                    for (int i = 0; i < 3; i++)
                        _hairBaseScale[i] = _hairParts[i].localScale;
                }
                if (_def.PurpleStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Capsule("MechaRoxa", _pilotRoot.transform, new Vector3(s * 0.36f, 1.62f, -0.48f),
                            new Vector3(0.20f, 0.52f, 0.20f), new Color(0.62f, 0.30f, 0.90f));
                if (_def.GreyStreaks)
                    for (int s = -1; s <= 1; s += 2)
                        Visuals.Box("MechaGrisalha", _pilotRoot.transform, new Vector3(s * 0.33f, 2.10f, -0.16f),
                            new Vector3(0.18f, 0.50f, 0.62f), new Color(0.80f, 0.80f, 0.82f));
            }
            // Barbas
            if (_def.BigBeard)
            {
                Visuals.Sphere("BarbaGrande", _pilotRoot.transform, new Vector3(0f, 1.54f, 0.04f),
                    new Vector3(0.86f, 0.98f, 0.62f), hair);
                Visuals.Sphere("Bigode", _pilotRoot.transform, new Vector3(0f, 1.76f, 0.20f),
                    new Vector3(0.55f, 0.24f, 0.28f), hair);
            }
            if (_def.ThinBeard)
                Visuals.Sphere("BarbaRalinha", _pilotRoot.transform, new Vector3(0f, 1.62f, 0.06f),
                    new Vector3(0.74f, 0.48f, 0.48f), hair);
            // Olhos grandes com brilho, narizinho e bochechas rosadas
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Sphere("Olho", _pilotRoot.transform, new Vector3(s * 0.18f, 1.92f, 0.16f),
                    new Vector3(0.14f, 0.18f, 0.10f), _def.EyeColor);
                Visuals.Sphere("BrilhoOlho", _pilotRoot.transform, new Vector3(s * 0.15f, 1.97f, 0.22f),
                    Vector3.one * 0.055f, Color.white);
                Visuals.Sphere("Bochecha", _pilotRoot.transform, new Vector3(s * 0.32f, 1.74f, 0.13f),
                    new Vector3(0.20f, 0.13f, 0.08f), new Color(0.98f, 0.62f, 0.62f));
                if (_def.Glasses)
                {
                    Visuals.Box("Lente", _pilotRoot.transform, new Vector3(s * 0.19f, 1.93f, 0.20f),
                        new Vector3(0.34f, 0.32f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
                    Visuals.Box("VidroLente", _pilotRoot.transform, new Vector3(s * 0.19f, 1.93f, 0.23f),
                        new Vector3(0.27f, 0.25f, 0.03f), new Color(0.75f, 0.90f, 0.98f));
                }
            }
            Visuals.Sphere("Nariz", _pilotRoot.transform, new Vector3(0f, 1.82f, 0.22f),
                Vector3.one * 0.11f, skin * 0.92f);
            if (_def.Glasses)
                Visuals.Box("PonteOculos", _pilotRoot.transform, new Vector3(0f, 1.97f, 0.20f),
                    new Vector3(0.16f, 0.06f, 0.05f), new Color(0.10f, 0.10f, 0.12f));
        }

        void BuildCat()
        {
            Color fur = _def.SkinColor;
            Color patch = _def.PatchColor;
            // Corpinho redondo de pelucia
            Visuals.Sphere("CorpoGato", _pilotRoot.transform, new Vector3(0f, 0.98f, -0.30f),
                new Vector3(0.95f, 1.02f, 1.0f), fur);
            // Mancha no peito (Luna branca, Mimita caramelo)
            if (_def.Name == "Luna" || _def.Name == "Mimita")
                Visuals.Sphere("Peito", _pilotRoot.transform, new Vector3(0f, 0.98f, 0.12f),
                    new Vector3(0.60f, 0.80f, 0.48f), patch);
            // Mancha nas costas, vista pela camera de perseguicao:
            // Mimita caramelo, Luna branca, Guri cinza um tom mais fundo
            if (_def.Name == "Mimita" || _def.Name == "Luna")
                Visuals.Sphere("ManchaCostas", _pilotRoot.transform, new Vector3(0f, 1.12f, -0.68f),
                    new Vector3(0.55f, 0.68f, 0.38f), patch);
            else if (_def.Name == "Guri")
                Visuals.Sphere("ManchaCostas", _pilotRoot.transform, new Vector3(0f, 1.12f, -0.68f),
                    new Vector3(0.55f, 0.68f, 0.38f), new Color(0.42f, 0.45f, 0.50f));
            for (int s = -1; s <= 1; s += 2)
            {
                Visuals.Capsule("Patinha", _pilotRoot.transform, new Vector3(s * 0.32f, 0.98f, 0.14f),
                    new Vector3(0.24f, 0.40f, 0.24f), fur, new Vector3(55f, 0f, s * 12f));
                Visuals.Sphere("Pata", _pilotRoot.transform, new Vector3(s * 0.26f, 0.90f, 0.42f),
                    new Vector3(0.28f, 0.23f, 0.28f), _def.Name == "Luna" ? patch : fur);
            }
            // Cabecao chibi
            Visuals.Sphere("CabecaGato", _pilotRoot.transform, new Vector3(0f, 1.82f, -0.18f),
                new Vector3(0.98f, 0.88f, 0.92f), fur);
            if (_def.Name == "Mimita")
            {
                Visuals.Sphere("ManchaCaramelo", _pilotRoot.transform, new Vector3(0.28f, 2.00f, 0.06f),
                    new Vector3(0.52f, 0.52f, 0.52f), patch);
                Visuals.Sphere("ManchaBranca", _pilotRoot.transform, new Vector3(-0.26f, 1.66f, 0.12f),
                    new Vector3(0.46f, 0.46f, 0.46f), Color.white);
            }
            if (_def.Name == "Luna")
                Visuals.Sphere("FocinhoBranco", _pilotRoot.transform, new Vector3(0f, 1.66f, 0.18f),
                    new Vector3(0.55f, 0.45f, 0.40f), patch);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Visuals.Cone("Orelha", _pilotRoot.transform, new Vector3(s * 0.33f, 2.32f, -0.22f),
                    0.24f, 0.52f, fur, 8);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, s * -12f);
                var inner = Visuals.Cone("OrelhaInterna", _pilotRoot.transform, new Vector3(s * 0.33f, 2.30f, -0.13f),
                    0.13f, 0.34f, new Color(0.98f, 0.68f, 0.76f), 8);
                inner.transform.localRotation = Quaternion.Euler(0f, 0f, s * -12f);
                // Olhos grandes amarelos com pupila e brilho
                Visuals.Sphere("OlhoGato", _pilotRoot.transform, new Vector3(s * 0.20f, 1.90f, 0.21f),
                    new Vector3(0.19f, 0.23f, 0.10f), _def.EyeColor);
                Visuals.Sphere("Pupila", _pilotRoot.transform, new Vector3(s * 0.20f, 1.90f, 0.27f),
                    new Vector3(0.06f, 0.15f, 0.05f), Color.black);
                Visuals.Sphere("BrilhoOlho", _pilotRoot.transform, new Vector3(s * 0.16f, 1.97f, 0.28f),
                    Vector3.one * 0.06f, Color.white);
                Visuals.Sphere("Bochecha", _pilotRoot.transform, new Vector3(s * 0.38f, 1.72f, 0.16f),
                    new Vector3(0.22f, 0.14f, 0.08f), new Color(0.98f, 0.68f, 0.72f));
                // Bigodinhos
                for (int w = 0; w < 2; w++)
                    Visuals.Box("BigodeGato", _pilotRoot.transform,
                        new Vector3(s * 0.42f, 1.70f - w * 0.09f, 0.24f),
                        new Vector3(0.42f, 0.025f, 0.025f), new Color(0.95f, 0.95f, 0.95f),
                        new Vector3(0f, s * -18f, s * (w == 0 ? 8f : -6f)));
            }
            Visuals.Sphere("Nariz", _pilotRoot.transform, new Vector3(0f, 1.72f, 0.27f),
                new Vector3(0.16f, 0.11f, 0.09f), new Color(0.95f, 0.55f, 0.65f));
            // Rabo curvado e fofinho, com pontinha (balanca no Animate)
            Vector3 tailBase = new Vector3(0.38f, 0.78f, -0.88f);
            _tail = new Transform[5];
            _tailBase = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Vector3 p = tailBase + new Vector3(0.28f * t, 0.62f * t, -0.42f * t);
                Color c = i == 4 && _def.Name == "Luna" ? patch : fur;
                _tail[i] = Visuals.Sphere("Rabo", _pilotRoot.transform, p,
                    Vector3.one * (0.27f - t * 0.05f), c).transform;
                _tailBase[i] = p;
            }
            if (_def.Name == "Gaia")
            {
                // Coleira amarela bem visivel de tras: e o contorno do
                // Gaia preto contra o asfalto e o banco escuro
                Visuals.Cylinder("Coleira", _pilotRoot.transform, new Vector3(0f, 1.46f, -0.20f),
                    new Vector3(0.88f, 0.15f, 0.88f), new Color(0.98f, 0.80f, 0.15f));
                Visuals.Sphere("Guizo", _pilotRoot.transform, new Vector3(0f, 1.38f, 0.18f),
                    Vector3.one * 0.18f, new Color(0.98f, 0.80f, 0.15f));
            }
        }

        public void Animate(float speed, float steer, float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            _clock += dt;
            float spin = speed * dt * 140f;
            if (Wheels != null)
                foreach (var w in Wheels) w.Rotate(0f, spin, 0f, Space.Self);
            if (FrontWheelPivots != null)
                foreach (var p in FrontWheelPivots)
                    p.localRotation = Quaternion.Euler(0f, steer * 28f, 0f);
            if (_steeringPivot != null)
                _steeringPivot.localRotation = Quaternion.Euler(65f, 0f, 0f)
                    * Quaternion.Euler(0f, -steer * 42f, 0f);

            // Corpo de brinquedo: inclina na curva, arfa na aceleracao e
            // vibra de leve com a velocidade. So o visual se mexe.
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 26f);
            float targetLean = -steer * 4.5f * speedFactor;
            float accel = dt > 0.0001f ? (speed - _lastSpeed) / dt : 0f;
            _lastSpeed = speed;
            float targetPitch = Mathf.Clamp(-accel * 0.14f, -2.6f, 2.6f);
            float blend = 1f - Mathf.Exp(-dt * 7f);
            _lean = Mathf.Lerp(_lean, targetLean, blend);
            _pitch = Mathf.Lerp(_pitch, targetPitch, blend);
            transform.localRotation = Quaternion.Euler(_pitch, 0f, _lean);
            float bob = Mathf.Sin(_clock * (7f + speedFactor * 9f) + _phase)
                * 0.016f * speedFactor;
            transform.localPosition = new Vector3(0f, bob, 0f);

            // Rabinho balancando, mais animado quanto mais rapido
            if (_tail != null)
                for (int i = 0; i < _tail.Length; i++)
                {
                    float t = i / 4f;
                    Vector3 p = _tailBase[i];
                    p.x += Mathf.Sin(_clock * (4.5f + speedFactor * 4f) + _phase + i * 0.7f)
                        * 0.055f * t;
                    _tail[i].localPosition = p;
                }

            UpdateEasterEggs(speed, dt);
            UpdatePuffs(speed, dt);
        }

        void EnsurePuffs()
        {
            if (_puffs != null) return;
            if (_puffRoot == null)
            {
                var rootGo = new GameObject("FumacaEscapamentos");
                _puffRoot = rootGo.transform;
            }
            _puffs = new GameObject[PuffCount];
            _puffMats = new Material[PuffCount];
            _puffLife = new float[PuffCount];
            _puffVel = new Vector3[PuffCount];
            for (int i = 0; i < PuffCount; i++)
            {
                var puff = Visuals.Sphere("Fumacinha", _puffRoot, Vector3.zero,
                    Vector3.one * 0.3f, Color.white);
                _puffMats[i] = Visuals.UniqueTransparent(new Color(0.96f, 0.97f, 1f, 0f));
                puff.GetComponent<MeshRenderer>().sharedMaterial = _puffMats[i];
                Visuals.NoShadow(puff, true);
                puff.SetActive(false);
                _puffs[i] = puff;
            }
        }

        void UpdatePuffs(float speed, float dt)
        {
            // Sopra fumacinha fofa quando esta andando; cada bolinha nasce
            // na boca do escapamento, fica para tras, cresce e some
            if (speed > 5f)
            {
                EnsurePuffs();
                _puffTimer -= dt;
                if (_puffTimer <= 0f)
                {
                    _puffTimer = 0.16f;
                    int i = _puffNext;
                    _puffNext = (_puffNext + 1) % PuffCount;
                    float side = i % 2 == 0 ? -0.36f : 0.36f;
                    Vector3 world = transform.TransformPoint(new Vector3(side, 0.36f, -1.78f));
                    _puffs[i].transform.position = world;
                    _puffs[i].transform.localScale = Vector3.one * 0.30f;
                    _puffVel[i] = -transform.forward * 1.6f + Vector3.up * 0.85f;
                    _puffLife[i] = 0.75f;
                    _puffs[i].SetActive(true);
                }
            }
            if (_puffs == null) return;
            for (int i = 0; i < PuffCount; i++)
            {
                if (_puffLife[i] <= 0f) continue;
                _puffLife[i] -= dt;
                if (_puffLife[i] <= 0f)
                {
                    _puffs[i].SetActive(false);
                    continue;
                }
                float t = 1f - _puffLife[i] / 0.75f;
                _puffs[i].transform.position += _puffVel[i] * dt;
                _puffs[i].transform.localScale = Vector3.one * (0.30f + t * 0.55f);
                _puffMats[i].color = new Color(0.96f, 0.97f, 1f, 0.34f * (1f - t));
            }
        }

        /// <summary>
        /// Easter eggs da familia definidos pelo Willian na versao do
        /// navegador. Tudo visual: le Lap/Position do KartController pai
        /// (sem tocar na logica da corrida). NotifyOvertake() existe como
        /// gancho opcional caso o coordenador queira disparar no instante
        /// exato da ultrapassagem; sem ele, a deteccao e pela mudanca de
        /// Position entre frames.
        /// </summary>
        public void NotifyOvertake()
        {
            if (_def == null) return;
            // Sem estender o timer a cada troca de posicao: lado a lado
            // trocando de ordem, o ovo termina e so depois pode repetir.
            if (_def.Name == "Willian" && _flexTimer <= 0f) _flexTimer = 1.6f;
            if (_def.Name == "Tom") ShowPhrase("bibiiii", 1.5f);
            if (_def.Name == "Luna")
            {
                // Miado so junto com o balao: no cooldown da fala anterior
                // nao sai som solto sem a frase correspondente.
                if (ShowPhrase("miu miiiiiiiiiu", 1.5f) && NearPlayer())
                    GameAudio.PlayMeow();
            }
        }

        // Frases de quem foi ultrapassado (definidas pelo Willian).
        // Mimita rosna ao ser ultrapassada: so o som, sem balao (rosnado
        // nao e fala e nenhuma frase foi definida para ela). O miado de
        // tunel "meeeeeeeeee" e da futura Rota do Sol: sem tunel nesta
        // pista, sem logica de tunel aqui.
        void NotifyOvertaken(float speed)
        {
            if (_def == null) return;
            // Mesma trava do NotifyOvertake: troca de posicao parado (grid,
            // menu, pos-chegada) nao dispara frase/rosnado.
            if (!(speed > 2f)) return;
            switch (_def.Name)
            {
                case "José": ShowPhrase("não não, sim sim", 1.6f); break;
                case "Ellyan": ShowPhrase("Wuiwi", 1.4f); break;
                case "Vaine": ShowPhrase("Iiiiiiff", 1.4f); break;
                case "Eduarda":
                    ShowPhrase("iiii, dá tapinha no animal", 1.8f); break;
                case "Guri":
                    // "Mao, mao mao" tambem quando o Guri e IA (o
                    // RaceManager ja toca quando ele e o jogador; o
                    // cooldown do GameAudio evita tocar duas vezes).
                    if (NearPlayer()) GameAudio.PlayGuriMaoMao();
                    break;
                case "Mimita":
                    // Rosnado ao ser ultrapassada (IA ou jogadora:
                    // NearPlayer e sempre verdade para quem joga).
                    // Longe do jogador, silencio: igual ao miado da Luna.
                    if (NearPlayer()) GameAudio.PlayMimitaGrowl();
                    break;
            }
        }

        /// <summary>
        /// Balaozinho de fala acima do kart. Retorna false se este piloto
        /// nao tem balao ou se ainda esta no cooldown da fala anterior
        /// (troca de posicao lado a lado nao vira spam de balao).
        /// </summary>
        public bool ShowPhrase(string text, float seconds)
        {
            if (_bubble == null || _bubbleText == null || text == null)
                return false;
            if (_bubbleTimer > 0f || _bubbleCooldown > 0f) return false;
            _bubbleText.text = text;
            // Balao e fonte encolhem/crescem com o tamanho da frase para
            // "iiii, dá tapinha no animal" caber sem virar um outdoor.
            float natural = text.Length * 0.185f;
            float bodyW = Mathf.Clamp(natural + 0.35f, 1.5f, 3.1f);
            if (_bubbleBody != null)
                _bubbleBody.localScale = new Vector3(bodyW, 0.70f, 0.16f);
            _bubbleText.characterSize = 0.042f * Mathf.Min(1f,
                (bodyW - 0.25f) / Mathf.Max(0.1f, natural));
            _bubbleDuration = Mathf.Max(0.1f, seconds);
            _bubbleTimer = _bubbleDuration;
            _bubbleCooldown = _bubbleDuration + 2.5f;
            return true;
        }

        // Sons de gato so perto do jogador: miado do outro lado da pista
        // em volume cheio pareceria bug, nao easter egg.
        bool NearPlayer()
        {
            if (_kart == null) _kart = GetComponentInParent<KartController>();
            if (_kart == null) return false;
            if (_kart.IsPlayer) return true;
            EnsureAllKarts();
            if (_allKarts == null) return false;
            foreach (var other in _allKarts)
            {
                if (other == null || !other.IsPlayer) continue;
                Vector3 d = other.transform.position - transform.position;
                d.y = 0f;
                return d.sqrMagnitude < 900f; // 30 m
            }
            return false;
        }

        void EnsureAllKarts()
        {
            if (_allKarts == null || _allKarts.Length == 0)
                _allKarts = Object.FindObjectsByType<KartController>(
                    FindObjectsSortMode.None);
        }

        void BuildBubble()
        {
            _bubble = new GameObject("BalaoFala");
            _bubble.transform.SetParent(transform, false);
            _bubble.transform.localPosition = new Vector3(0.62f, 2.82f, 0f);
            var body = Visuals.Sphere("Balao", _bubble.transform, Vector3.zero,
                new Vector3(1.50f, 0.70f, 0.16f), Color.white);
            Visuals.NoShadow(body, true);
            _bubbleBody = body.transform;
            var tail = Visuals.Cone("RabinhoBalao", _bubble.transform,
                new Vector3(-0.28f, -0.46f, 0f), 0.16f, 0.42f,
                Color.white, 8);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 155f);
            Visuals.NoShadow(tail, true);
            var textGo = new GameObject("TextoBalao");
            textGo.transform.SetParent(_bubble.transform, false);
            // O billboard copia a rotacao da camera, entao o +Z local do
            // balao aponta PARA LONGE da camera (para dentro da tela): o
            // texto vai em z negativo para ficar na frente do corpo do
            // balao, nao escondido atras dele.
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.12f);
            var text = textGo.AddComponent<TextMesh>();
            text.text = "";
            text.fontSize = 64;
            text.characterSize = 0.042f;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.10f, 0.16f, 0.22f);
            var textRenderer = textGo.GetComponent<MeshRenderer>();
            if (textRenderer != null)
            {
                textRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                textRenderer.receiveShadows = false;
            }
            // Fonte embutida com teste de profundidade: sem ela o balao
            // sai invisivel/quadradinhos no aparelho; com o material
            // original (ZTest Always) a frase vazava atraves do cenario.
            Visuals.ApplyBuiltinFontDepthTested(text);
            // Pre-aquece o atlas com todo o repertorio das frases (inclui
            // a com til/agudo de "nao", "da tapinha"...): glifo novo no
            // meio da corrida recria o atlas e pode piscar o texto.
            if (text.font != null)
                text.font.RequestCharactersInTexture(
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ"
                    + "0123456789áàâãéêíóôõúüçÁÀÂÃÉÊÍÓÔÕÚÜÇ!?,.'- ",
                    64, FontStyle.Bold);
            _bubbleText = text;
            _bubble.SetActive(false);
        }

        void BuildEasterEgg()
        {
            switch (_def.Name)
            {
                case "Willian":
                {
                    // Biceps escondidos ate a ultrapassagem
                    _biceps = new Transform[2];
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var b = Visuals.Sphere("Biceps", _pilotRoot,
                            new Vector3(s * 0.55f, 1.36f, 0.02f),
                            Vector3.one * 0.01f, _def.SkinColor);
                        Visuals.NoShadow(b, true);
                        _biceps[s < 0 ? 0 : 1] = b.transform;
                    }
                    BuildBubble(); // apelidos: Edudarda/djudjé/...
                    break;
                }
                case "Andrielly":
                {
                    // Coque bem grande, nasce na ultima volta
                    var bun = Visuals.Sphere("Coque", _pilotRoot,
                        new Vector3(0f, 2.46f, -0.40f),
                        Vector3.one * 0.01f, _def.HairColor);
                    _bun = bun.transform;
                    var tie = Visuals.Cylinder("LacoCoque", _pilotRoot,
                        new Vector3(0f, 2.28f, -0.36f),
                        Vector3.one * 0.01f, new Color(0.98f, 0.50f, 0.72f),
                        new Vector3(28f, 0f, 0f));
                    Visuals.NoShadow(tie, true);
                    _bunTie = tie.transform;
                    BuildBubble(); // apelidos: Vaina vainiando/gataozudo/Gaiota
                    break;
                }
                case "Mimita":
                {
                    // Dentinhos de baixo por cima dos de cima, bem fofinha
                    var mouth = Visuals.Box("Boquinha", _pilotRoot,
                        new Vector3(0f, 1.585f, 0.295f),
                        new Vector3(0.30f, 0.07f, 0.06f),
                        new Color(0.30f, 0.16f, 0.18f));
                    Visuals.NoShadow(mouth, true);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var tooth = Visuals.Box("DentinhoBaixo", _pilotRoot,
                            new Vector3(s * 0.09f, 1.615f, 0.335f),
                            new Vector3(0.09f, 0.17f, 0.05f), Color.white,
                            new Vector3(0f, 0f, s * -6f));
                        Visuals.NoShadow(tooth, true);
                    }
                    break;
                }
                case "Luna":
                {
                    // Pezinho direito para fora do kart, balancando
                    var foot = new GameObject("PezinhoFora");
                    foot.transform.SetParent(transform, false);
                    foot.transform.localPosition = new Vector3(0.68f, 0.62f, 0.05f);
                    _lunaFoot = foot.transform;
                    Visuals.Capsule("PernaFora", _lunaFoot,
                        new Vector3(0.24f, -0.02f, 0f),
                        new Vector3(0.26f, 0.42f, 0.26f), _def.SkinColor,
                        new Vector3(0f, 0f, 68f));
                    Visuals.Sphere("PataFora", _lunaFoot,
                        new Vector3(0.62f, -0.12f, 0f),
                        new Vector3(0.36f, 0.27f, 0.44f), _def.PatchColor);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var bean = Visuals.Sphere("Almofadinha", _lunaFoot,
                            new Vector3(0.78f, -0.10f, s * 0.11f),
                            Vector3.one * 0.10f, new Color(0.98f, 0.62f, 0.72f));
                        Visuals.NoShadow(bean, true);
                    }
                    BuildBubble(); // "miu miiiiiiiiiu" ao ultrapassar
                    break;
                }
                case "Tom":
                {
                    // Balaozinho "bibiiii" ao ultrapassar
                    BuildBubble();
                    break;
                }
                case "Gabi":   // apelidos: gataozudo/Gaiota
                case "José":   // "não não, sim sim" ao ser ultrapassado
                case "Vaine":  // "Iiiiiiff" ao ser ultrapassada
                case "Eduarda": // apelido + frase ao ser ultrapassada
                case "Ellyan": // apelidos + "Wuiwi" ao ser ultrapassado
                {
                    BuildBubble();
                    break;
                }
                case "Gaia":
                {
                    // Pecas da cabeca (acima de y=1.5) giram juntas para
                    // acompanhar o rival durante a ultrapassagem
                    var parts = new System.Collections.Generic.List<Transform>();
                    for (int i = 0; i < _pilotRoot.childCount; i++)
                    {
                        var child = _pilotRoot.GetChild(i);
                        if (child.localPosition.y > 1.5f) parts.Add(child);
                    }
                    _headParts = parts.ToArray();
                    _headBasePos = new Vector3[_headParts.Length];
                    _headBaseRot = new Quaternion[_headParts.Length];
                    for (int i = 0; i < _headParts.Length; i++)
                    {
                        _headBasePos[i] = _headParts[i].localPosition;
                        _headBaseRot[i] = _headParts[i].localRotation;
                    }
                    break;
                }
            }
        }

        // Pecinhas (olhos, bigodes, oculos...) nao projetam sombra: o
        // passe de sombras desenha ~40 pecas por kart e so corpo/cabeca/
        // kart importam na silhueta. Economia grande, perda invisivel.
        void ApplyShadowBudget()
        {
            var renderers = GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderers)
            {
                Vector3 size = r.bounds.size;
                if (size.x * size.y * size.z < 0.03f)
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void UpdateEasterEggs(float speed, float dt)
        {
            if (_kart == null) _kart = GetComponentInParent<KartController>();
            int lap = _kart != null ? _kart.Lap : 1;
            if (_kart != null)
            {
                // _lastPosition comeca 0 (posicoes sao 1..8): a primeira
                // leitura so registra, nunca dispara na largada/menu.
                if (_lastPosition != 0 && _kart.Position < _lastPosition
                    && speed > 2f)
                    NotifyOvertake();
                else if (_lastPosition != 0 && _kart.Position > _lastPosition)
                    NotifyOvertaken(speed);
                _lastPosition = _kart.Position;
            }

            // Willian flexiona os biceps ao ultrapassar
            if (_biceps != null && _arms != null)
            {
                if (_flexTimer > 0f) _flexTimer -= dt;
                float k = _flexTimer > 0f
                    ? Mathf.Sin(Mathf.PI * (1f - _flexTimer / 1.6f)) : 0f;
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? -1f : 1f;
                    _arms[i].localPosition = Vector3.Lerp(_armBase[i],
                        new Vector3(s * 0.60f, 1.34f, 0.02f), k);
                    _arms[i].localRotation = Quaternion.Slerp(_armBaseRot[i],
                        Quaternion.Euler(0f, 0f, s * -58f), k);
                    _hands[i].localPosition = Vector3.Lerp(_handBase[i],
                        new Vector3(s * 0.90f, 1.74f, 0.02f), k);
                    _biceps[i].localScale = new Vector3(0.44f, 0.54f, 0.44f)
                        * Mathf.Max(0.02f, k);
                }
            }

            // Andrielly prende o cabelo num coque bem grande na ultima volta
            if (_bun != null)
            {
                float target = lap >= RaceManager.TotalLaps ? 1f : 0f;
                _bunK = Mathf.MoveTowards(_bunK, target, dt * 1.5f);
                float e = EaseOutBack(_bunK);
                _bun.localScale = new Vector3(0.92f, 0.84f, 0.92f)
                    * Mathf.Max(0.01f, e);
                if (_bunTie != null)
                    _bunTie.localScale = new Vector3(0.58f, 0.20f, 0.58f)
                        * Mathf.Max(0.01f, e);
                // O cabelo longo "sobe" para o coque
                if (_hairParts != null)
                    for (int i = 0; i < _hairParts.Length; i++)
                    {
                        Vector3 bs = _hairBaseScale[i];
                        _hairParts[i].localScale = new Vector3(
                            bs.x * (1f - 0.25f * _bunK),
                            bs.y * (1f - 0.48f * _bunK), bs.z);
                    }
            }

            // Gabi cresce (bem exagerado) a cada volta; o kart nao muda
            if (_def != null && _def.Name == "Gabi" && _pilotRoot != null)
            {
                // +45% por volta (volta 2: 1,45x; volta 3: 1,90x)
                float target = 1f + 0.45f
                    * (Mathf.Min(lap, RaceManager.TotalLaps) - 1);
                _gabiK = Mathf.Lerp(_gabiK, target, 1f - Mathf.Exp(-dt * 1.3f));
                _pilotRoot.localScale = new Vector3(1f, _gabiK, 1f);
                // Ancora no banco (y=0.55): ele estica para cima, nao afunda
                _pilotRoot.localPosition = new Vector3(0f, 0.55f * (1f - _gabiK), 0f);
            }

            // Luna balanca o pezinho para fora do kart
            if (_lunaFoot != null)
            {
                float wiggle = Mathf.Sin(_clock * 6f + _phase);
                _lunaFoot.localRotation = Quaternion.Euler(0f, 0f, wiggle * 13f);
                _lunaFoot.localPosition = new Vector3(0.68f,
                    0.62f + Mathf.Sin(_clock * 6f + _phase + 1f) * 0.05f, 0.05f);
            }

            // Balao de fala (bibiiii, miu, frases e apelidos), virado
            // para a camera; timer/cooldown andam com o dt da fisica,
            // entao pausar congela o balao junto com a corrida.
            if (_bubble != null)
            {
                if (_bubbleTimer > 0f) _bubbleTimer -= dt;
                if (_bubbleCooldown > 0f) _bubbleCooldown -= dt;
                bool show = _bubbleTimer > 0f;
                if (_bubble.activeSelf != show) _bubble.SetActive(show);
                if (show)
                {
                    float elapsed = _bubbleDuration - _bubbleTimer;
                    float k = Mathf.Sin(Mathf.PI
                        * Mathf.Clamp01(elapsed / _bubbleDuration));
                    float s = 0.55f + 0.45f * EaseOutBack(
                        Mathf.Clamp01(elapsed / 0.28f));
                    _bubble.transform.localScale = Vector3.one * s * (0.9f + 0.1f * k);
                    if (_cam == null) _cam = Camera.main;
                    if (_cam != null)
                        _bubble.transform.rotation = _cam.transform.rotation;
                }
            }

            // Gaia vira a cabeca para continuar olhando o rival
            if (_headParts != null && _headParts.Length > 0)
            {
                float desired = 0f;
                KartController rival = NearestRival();
                if (rival != null)
                {
                    Vector3 to = rival.transform.position - transform.position;
                    to.y = 0f;
                    if (to.sqrMagnitude > 0.01f && to.sqrMagnitude < 225f)
                    {
                        Vector3 local = transform.InverseTransformDirection(to.normalized);
                        float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                        if (Mathf.Abs(yaw) < 112f)
                            desired = Mathf.Clamp(yaw, -76f, 76f);
                    }
                }
                _headYaw = Mathf.Lerp(_headYaw, desired, 1f - Mathf.Exp(-dt * 5f));
                if (Mathf.Abs(_headYaw) > 0.05f || desired != 0f)
                {
                    var rot = Quaternion.Euler(0f, _headYaw, 0f);
                    var center = new Vector3(0f, 1.82f, -0.18f);
                    for (int i = 0; i < _headParts.Length; i++)
                    {
                        _headParts[i].localPosition =
                            center + rot * (_headBasePos[i] - center);
                        _headParts[i].localRotation = rot * _headBaseRot[i];
                    }
                }
            }
        }

        KartController NearestRival()
        {
            EnsureAllKarts();
            KartController best = null;
            float bestSq = float.MaxValue;
            foreach (var other in _allKarts)
            {
                if (other == null || other == _kart) continue;
                float sq = (other.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = other; }
            }
            return best;
        }

        static float EaseOutBack(float k)
        {
            if (k <= 0f) return 0f;
            if (k >= 1f) return 1f;
            float u = k - 1f;
            return 1f + 2.70158f * u * u * u + 1.70158f * u * u;
        }

        void OnDestroy()
        {
            // O visual e recriado a cada corrida: nao deixar fumacinha orfa
            if (_puffs == null) return;
            for (int i = 0; i < _puffs.Length; i++)
            {
                if (_puffs[i] != null) Destroy(_puffs[i]);
                if (_puffMats[i] != null) Destroy(_puffMats[i]);
            }
            _puffs = null;
        }
    }
}
