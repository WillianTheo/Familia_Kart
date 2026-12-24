using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Kart de brinquedo + piloto chibi, montados por codigo.
    /// Direcao de arte: diorama estilo Link's Awakening (remake) — carroceria
    /// envernizada e arredondada, rodas gordinhas com faixa branca, cabecas
    /// grandes, olhos com brilho que piscam e bochechas rosadas. Os tracos de
    /// identidade de cada piloto (barbas, oculos, mechas, gorro, pelagens)
    /// ficam exatamente como definidos pelo Willian.
    ///
    /// Orcamento de renderizadores: tudo que e estatico em relacao ao kart
    /// (ou ao piloto) e fundido por material via Visuals.CombineStatic no
    /// fim da montagem; so pecas animadas (rodas, volante, bracos, olhos,
    /// orelhas, rabo, balao, efeitos) continuam objetos proprios. Assim o
    /// detalhe subiu sem a contagem explodir: montados ~63-78 por kart
    /// (antes ~65-81) e desenhando numa corrida normal ~50-64 (antes
    /// ~64-80), porque os efeitos de estado nascem desligados.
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
        float _yaw;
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
        Vector3[] _hairBasePos;
        float _bunK;
        Transform _lunaFoot;
        GameObject _bubble;
        Transform _bubbleBody;
        TextMesh _bubbleText;
        float _bubbleTimer, _bubbleDuration, _bubbleCooldown;
        int _lastPosition;
        float _flexTimer;
        float _flexK;
        float _gabiK = 1f;
        Transform[] _headParts;
        Vector3[] _headBasePos;
        Quaternion[] _headBaseRot;
        float _headYaw;
        KartController[] _allKarts;
        // Pecas animadas novas: olhos que piscam, orelhas de gato, pose
        Transform[] _eyes;
        Vector3[] _eyeBaseScale;
        Transform[] _ears;
        Quaternion[] _earBaseRot;
        float[] _earSide;
        Vector3 _pilotAnchorPos = Vector3.zero;
        Vector3 _pilotAnchorScale = Vector3.one;
        float _steerSmooth;
        float _driftK;
        float _itemPoseTimer;
        ItemKind _prevHeld = ItemKind.None;
        // Efeitos de estado (desligados fora do estado; sem alocacao)
        Transform[] _flames;
        GameObject _stars;
        GameObject _zzz;
        GameObject _shrinkRing;
        GameObject _heldIcon;
        MeshRenderer _heldPacket;
        MeshRenderer _heldTopper;
        ItemKind _heldShown = ItemKind.None;
        bool _wasBoost, _wasShrunk, _wasSleep, _wasSpin;
        Vector3 _prevVel;
        bool _hasPrevVel;
        float _impactCooldown;
        float _driftSmokeTimer;
        float _offroadTimer;
        int _driftPuffFlip;
        // Passada 4: derrapagem longa sobe de nivel (tempo medido aqui
        // a partir do IsDrifting ja exposto; nenhuma logica nova)
        float _driftTime;
        // Molas leves (pompom do Gabi, coque da Andrielly): sem alocacao
        Transform _pompom;
        Vector3 _pompomBase;
        Vector3 _bunBasePos;
        float _pompomOff, _pompomVel, _bunOff, _bunVel;
        float _earFold;
        // Efeitos novos desligados fora do estado: onda do turbo (mundo),
        // seta de posicao, alerta de sentido errado e confete da chegada
        GameObject _boostRing;
        Material _boostRingMat;
        float _boostRingTimer;
        GameObject _posArrow;
        Material _posArrowMat;
        float _posArrowTimer;
        bool _posArrowUp;
        GameObject _wrongWaySign;
        Material _wrongWayMat;
        bool _wasFinished;
        float _celebrateK;
        const int ConfettiCount = 18;
        GameObject[] _confetti;
        Vector3[] _confettiVel;
        float[] _confettiLife;
        float[] _confettiSpin;
        // Fundicao de pecas estaticas por material (ver resumo da classe)
        readonly List<GameObject> _kartCast = new List<GameObject>();
        readonly List<GameObject> _kartTrim = new List<GameObject>();
        readonly List<GameObject> _pilotCast = new List<GameObject>();
        readonly List<GameObject> _pilotTrim = new List<GameObject>();
        // Fumacinha/poeira/faiscas: piscina de esferas transparentes em
        // espaco de mundo, puramente visual, teto fixo por kart
        const int PuffCount = 12;
        GameObject[] _puffs;
        Material[] _puffMats;
        float[] _puffLife;
        float[] _puffMaxLife;
        float[] _puffSize;
        float[] _puffAlpha;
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
            visual.BuildStateEffects();
            visual.MergeStaticParts();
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

        // Registros para a fundicao: KC/KT = kart (projeta / nao projeta
        // sombra), PC/PT = piloto. A cabeca da Gaia fica de fora: ela gira
        // atras do rival (pecas acima de y=1,5 no piloto).
        GameObject KC(GameObject go) { _kartCast.Add(go); return go; }
        GameObject KT(GameObject go) { _kartTrim.Add(go); return go; }
        GameObject PC(GameObject go)
        {
            if (!IsGaiaHeadPart(go)) _pilotCast.Add(go);
            return go;
        }
        GameObject PT(GameObject go)
        {
            if (!IsGaiaHeadPart(go)) _pilotTrim.Add(go);
            return go;
        }
        bool IsGaiaHeadPart(GameObject go)
        {
            return _def != null && _def.Name == "Gaia" && _pilotRoot != null
                && go.transform.parent == _pilotRoot
                && go.transform.localPosition.y > 1.5f;
        }

        void MergeStaticParts()
        {
            Visuals.CombineStatic(transform, "KartFundido", _kartCast, true, true);
            Visuals.CombineStatic(transform, "KartDetalhe", _kartTrim, false, true);
            Visuals.CombineStatic(_pilotRoot, "PilotoFundido", _pilotCast, true, true);
            Visuals.CombineStatic(_pilotRoot, "PilotoDetalhe", _pilotTrim, false, true);
            _kartCast.Clear();
            _kartTrim.Clear();
            _pilotCast.Clear();
            _pilotTrim.Clear();
        }

        // Letrinhas de bloquinho 3x5 (sem fonte: TextMesh de script ja
        // saiu com glifos empilhados no aparelho; bloquinho e confiavel,
        // combina com o brinquedo e funde num renderizador so).
        static string[] Glyph(char c)
        {
            switch (c)
            {
                case 'A': return new[] { ".#.", "#.#", "###", "#.#", "#.#" };
                case 'B': return new[] { "##.", "#.#", "##.", "#.#", "##." };
                case 'C': return new[] { ".##", "#..", "#..", "#..", ".##" };
                case 'D': return new[] { "##.", "#.#", "#.#", "#.#", "##." };
                case 'E': return new[] { "###", "#..", "##.", "#..", "###" };
                case 'É': return new[] { ".#.", "###", "#..", "##.", "###" };
                case 'G': return new[] { ".##", "#..", "#.#", "#.#", ".#." };
                case 'H': return new[] { "#.#", "#.#", "###", "#.#", "#.#" };
                case 'I': return new[] { "###", ".#.", ".#.", ".#.", "###" };
                case 'J': return new[] { "..#", "..#", "..#", "#.#", ".#." };
                case 'L': return new[] { "#..", "#..", "#..", "#..", "###" };
                case 'M': return new[] { "#.#", "###", "###", "#.#", "#.#" };
                case 'N': return new[] { "#.#", "###", "###", "#.#", "#.#" };
                case 'O': return new[] { ".#.", "#.#", "#.#", "#.#", ".#." };
                case 'P': return new[] { "##.", "#.#", "##.", "#..", "#.." };
                case 'R': return new[] { "##.", "#.#", "##.", "#.#", "#.#" };
                case 'S': return new[] { ".##", "#..", ".#.", "..#", "##." };
                case 'T': return new[] { "###", ".#.", ".#.", ".#.", ".#." };
                case 'U': return new[] { "#.#", "#.#", "#.#", "#.#", "###" };
                case 'V': return new[] { "#.#", "#.#", "#.#", "#.#", ".#." };
                case 'W': return new[] { "#.#", "#.#", "###", "###", "#.#" };
                case 'Y': return new[] { "#.#", "#.#", ".#.", ".#.", ".#." };
                case 'Z': return new[] { "###", "..#", ".#.", "#..", "###" };
                default: return new[] { "...", "...", "...", "...", "..." };
            }
        }

        // Desenha o texto em bloquinhos centrados em center; right/up sao
        // os eixos de leitura no espaco do pai. sideFacing troca a
        // espessura para o eixo X (placas laterais do kart).
        void AddPixelText(List<GameObject> collect, Transform parent, string text,
            Vector3 center, Vector3 right, Vector3 up, float unit,
            Color color, Material material, bool sideFacing)
        {
            if (string.IsNullOrEmpty(text)) return;
            float totalUnits = text.Length * 4f - 1f;
            for (int i = 0; i < text.Length; i++)
            {
                string[] rows = Glyph(text[i]);
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        if (rows[row][col] != '#') continue;
                        float u = i * 4f + col - (totalUnits - 1f) * 0.5f;
                        float v = 2f - row;
                        Vector3 pos = center + right * (u * unit) + up * (v * unit);
                        Vector3 scale = sideFacing
                            ? new Vector3(0.035f, unit * 0.92f, unit * 0.92f)
                            : new Vector3(unit * 0.92f, unit * 0.92f, 0.035f);
                        var block = Visuals.Box("Letrinha", parent, pos, scale, color);
                        if (material != null) Visuals.WithMaterial(block, material);
                        Visuals.NoShadow(block, true);
                        if (collect != null) collect.Add(block);
                    }
            }
        }

        void AddPixelPattern(List<GameObject> collect, Transform parent, string[] rows,
            Vector3 center, Vector3 right, Vector3 up, float unit,
            Color color, Material material, bool sideFacing)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            for (int row = 0; row < h; row++)
                for (int col = 0; col < w; col++)
                {
                    if (rows[row][col] != '#') continue;
                    float u = col - (w - 1) * 0.5f;
                    float v = (h - 1) * 0.5f - row;
                    Vector3 pos = center + right * (u * unit) + up * (v * unit);
                    Vector3 scale = sideFacing
                        ? new Vector3(0.04f, unit * 0.92f, unit * 0.92f)
                        : new Vector3(unit * 0.92f, unit * 0.92f, 0.04f);
                    var block = Visuals.Box("Coracaozinho", parent, pos, scale, color);
                    if (material != null) Visuals.WithMaterial(block, material);
                    Visuals.NoShadow(block, true);
                    if (collect != null) collect.Add(block);
                }
        }

        static Color LerpColor(Color a, Color b, float t)
        {
            return new Color(
                a.r + (b.r - a.r) * t,
                a.g + (b.g - a.g) * t,
                a.b + (b.b - a.b) * t, 1f);
        }

        // --- Materiais procedurais da passada 4 (texturas quase-brancas
        // compartilhadas, criadas uma vez; a cor vem do material, como
        // nas texturas do Visuals). Nenhum shader novo: tudo Standard
        // via Visuals.Textured, com o keep-alive de sempre.
        static Texture2D _flakeTex, _weaveTex, _strandTex, _furTex;

        static float CellHash(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 974634211;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 1023) / 1023f;
        }

        static Texture2D MakeShadeTexture(string name,
            System.Func<int, int, float> shade)
        {
            var tex = new Texture2D(64, 64);
            tex.name = name;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float v = Mathf.Clamp(shade(x, y), 0.80f, 1.14f);
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            return tex;
        }

        // Floco metalico sutil da pintura: pontinhos claros raros sobre
        // base quase branca (o verniz continua mandando no brilho)
        static Material FlakePaint(Color color, float gloss)
        {
            if (_flakeTex == null)
                _flakeTex = MakeShadeTexture("FlocoPintura", (x, y) =>
                {
                    float v = 0.985f + CellHash(x / 8, y / 8, 7) * 0.02f;
                    if (CellHash(x, y, 13) > 0.93f) v = 1.12f;
                    else if (CellHash(x, y, 17) > 0.96f) v = 0.94f;
                    return v;
                });
            return Visuals.Textured(color, _flakeTex, gloss, 3f, 3f, null, 0f, 0.20f);
        }

        // Tecido: trama xadrez fininha, fosca (camiseta, gorro, calca)
        static Material FabricMat(Color color)
        {
            if (_weaveTex == null)
                _weaveTex = MakeShadeTexture("TramaTecido", (x, y) =>
                    ((x / 4 + y / 4) % 2 == 0) ? 1.0f : 0.93f);
            return Visuals.Textured(color, _weaveTex, 0.16f, 4f, 4f,
                Visuals.NormalTexture("TramaNormal", 64, (x, y) =>
                    ((x / 4 + y / 4) % 2 == 0) ? 1f : 0.55f, 1.2f),
                0.35f, 0.50f);
        }

        // Cabelo: fios verticais ondulados + brilho intermediario
        // (entre o fosco do plastico e o verniz da carroceria)
        static Material HairMat(Color color)
        {
            if (_strandTex == null)
                _strandTex = MakeShadeTexture("FiosCabelo", (x, y) =>
                {
                    float wave = Mathf.Sin((x + Mathf.Sin(y * 0.22f) * 2f)
                        * 1.9f);
                    return 0.96f + wave * 0.045f
                        + CellHash(x / 4, y / 8, 29) * 0.03f;
                });
            return Visuals.Textured(color, _strandTex, 0.46f, 3f, 1f, null, 0f, 0.35f);
        }

        // Pelagem: risquinhos curtos desencontrados, bem fosca. A cor
        // continua exatamente a da pelagem (Guri cinza frio, Gaia preto)
        static Material FurMat(Color color)
        {
            if (_furTex == null)
                _furTex = MakeShadeTexture("Pelagem", (x, y) =>
                {
                    int row = y / 6;
                    int lx = (x + row * 5) % 12;
                    float v = 0.97f + CellHash(x / 6, row, 31) * 0.04f;
                    if (lx == 0) v *= 0.93f;
                    return v;
                });
            return Visuals.Textured(color, _furTex, 0.18f, 3f, 2f, null, 0f, 0.45f);
        }

        static GameObject WithMat(GameObject go, Material material)
        {
            return Visuals.WithMaterial(go, material);
        }

        void BuildKart()
        {
            Color body = _def.KartColor;
            Color dark = new Color(0.16f, 0.16f, 0.20f);
            Color cream = new Color(0.99f, 0.96f, 0.88f);
            // Pintura dois-tons com floco: capo claro, corpo na cor e
            // saia/aerofolio um tom fundo; gloss alto no claro (verniz
            // pegando sol) e menor no fundo (profundidade sem espelho)
            var paint = FlakePaint(body, 0.80f);
            var paintLight = FlakePaint(LerpColor(body, Color.white, 0.22f), 0.88f);
            var paintDeep = FlakePaint(LerpColor(body, Color.black, 0.24f), 0.62f);
            // Cor de identidade secundaria: a da camiseta quando difere da
            // carroceria; senao creme (ou azul-marinho nos karts claros,
            // onde o creme sumiria: Luna e Gaia).
            Color accent = _def.ShirtColor;
            float colorDist = Mathf.Abs(accent.r - body.r)
                + Mathf.Abs(accent.g - body.g) + Mathf.Abs(accent.b - body.b);
            if (colorDist < 0.18f)
            {
                float lum = 0.299f * body.r + 0.587f * body.g + 0.114f * body.b;
                accent = lum > 0.70f ? new Color(0.14f, 0.20f, 0.38f) : cream;
            }
            _phase = (Mathf.Abs(_def.Name.GetHashCode()) % 628) / 100f;

            // Sombra bolha macia em duas camadas: assenta o kart de
            // brinquedo no chao mesmo longe da camera (onde a sombra real
            // ja acabou), com o miolo mais fundo sob a carroceria
            var blobOuter = KT(Visuals.Cylinder("SombraBolha", transform,
                new Vector3(0f, 0.030f, -0.05f),
                new Vector3(2.55f, 0.02f, 3.25f), Color.black));
            blobOuter.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(0.08f, 0.10f, 0.16f, 0.24f));
            Visuals.NoShadow(blobOuter, true);
            var blobInner = KT(Visuals.Cylinder("SombraBolhaMiolo", transform,
                new Vector3(0f, 0.040f, -0.05f),
                new Vector3(2.05f, 0.02f, 2.70f), Color.black));
            blobInner.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(0.08f, 0.10f, 0.16f, 0.24f));
            Visuals.NoShadow(blobInner, true);

            // Assoalho escuro: o kart ganha "peso" de brinquedo e o vao
            // entre as rodas nao mostra o chao atravessando a carroceria
            KC(Visuals.Box("Assoalho", transform, new Vector3(0f, 0.17f, -0.02f),
                new Vector3(1.32f, 0.18f, 2.50f), dark));
            // Carroceria arredondada: base, bico fofo, capo um tom mais
            // claro (verniz pegando luz) e laterais em capsula
            KC(Visuals.WithMaterial(Visuals.Box("Corpo", transform,
                new Vector3(0f, 0.40f, -0.05f),
                new Vector3(1.38f, 0.44f, 2.25f), body), paint));
            KC(Visuals.WithMaterial(Visuals.Sphere("Bico", transform,
                new Vector3(0f, 0.40f, 1.12f),
                new Vector3(1.28f, 0.62f, 1.05f), body), paint));
            KC(Visuals.WithMaterial(Visuals.Sphere("Capo", transform,
                new Vector3(0f, 0.60f, 0.92f),
                new Vector3(1.04f, 0.36f, 1.18f), body), paintLight));
            // Brilho de verniz fingido: mancha translucida sobre o capo
            var sheen = KT(Visuals.Sphere("BrilhoVerniz", transform,
                new Vector3(-0.24f, 0.76f, 1.02f),
                new Vector3(0.52f, 0.10f, 0.82f), Color.white));
            sheen.transform.localRotation = Quaternion.Euler(14f, 0f, -8f);
            sheen.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(1f, 1f, 1f, 0.20f));
            Visuals.NoShadow(sheen, true);
            // Saia dois-tons: faixa funda em volta da base com filete
            // creme por cima (o kart ganha a segunda cor sem renderizador
            // de sombra novo: o corpo ja projeta a silhueta)
            KT(Visuals.WithMaterial(Visuals.Box("SaiaDoisTons", transform,
                new Vector3(0f, 0.27f, -0.05f),
                new Vector3(1.46f, 0.24f, 2.32f), body), paintDeep));
            KT(Visuals.WithMaterial(Visuals.Sphere("SaiaBico", transform,
                new Vector3(0f, 0.27f, 1.10f),
                new Vector3(1.34f, 0.42f, 1.02f), body), paintDeep));
            for (int s = -1; s <= 1; s += 2)
                KT(Visuals.Box("FileteSaia", transform,
                    new Vector3(s * 0.735f, 0.40f, -0.05f),
                    new Vector3(0.04f, 0.055f, 2.20f), cream));
            // Segundo brilho de verniz, no para-lama traseiro direito
            var sheenRear = KT(Visuals.Sphere("BrilhoVernizTras", transform,
                new Vector3(0.80f, 0.96f, -0.95f),
                new Vector3(0.30f, 0.09f, 0.62f), Color.white));
            sheenRear.transform.localRotation = Quaternion.Euler(-10f, 0f, 10f);
            sheenRear.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Transparent(new Color(1f, 1f, 1f, 0.20f));
            Visuals.NoShadow(sheenRear, true);
            // Para-choque dianteiro creme e spoilerzinho escuro
            KT(Visuals.Capsule("ParachoqueFrente", transform,
                new Vector3(0f, 0.29f, 1.56f),
                new Vector3(0.34f, 0.60f, 0.34f), cream, new Vector3(0f, 0f, 90f)));
            KC(Visuals.Box("SpoilerFrente", transform, new Vector3(0f, 0.13f, 1.34f),
                new Vector3(1.16f, 0.12f, 0.52f), dark, new Vector3(8f, 0f, 0f)));
            KT(Visuals.Capsule("ParachoqueTras", transform,
                new Vector3(0f, 0.24f, -1.22f),
                new Vector3(0.30f, 0.56f, 0.30f), cream, new Vector3(0f, 0f, 90f)));

            for (int s = -1; s <= 1; s += 2)
            {
                KC(Visuals.WithMaterial(Visuals.Capsule("Lateral", transform,
                    new Vector3(s * 0.68f, 0.44f, -0.15f),
                    new Vector3(0.42f, 0.85f, 0.42f), body,
                    new Vector3(90f, 0f, 0f)), paint));
                // Faixa lateral na cor de identidade, baixa na carroceria
                KT(Visuals.WithMaterial(Visuals.Capsule("FaixaLateral", transform,
                    new Vector3(s * 0.87f, 0.32f, -0.08f),
                    new Vector3(0.15f, 0.54f, 0.15f), accent,
                    new Vector3(90f, 0f, 0f)), Visuals.Glossy(accent)));
                // Para-lamas dianteiros e traseiros com filete creme
                KC(Visuals.WithMaterial(Visuals.Sphere("ParalamaFrente", transform,
                    new Vector3(s * 0.80f, 0.71f, 0.85f),
                    new Vector3(0.50f, 0.34f, 1.04f), body), paint));
                KT(Visuals.Sphere("FileteParalamaFrente", transform,
                    new Vector3(s * 0.82f, 0.84f, 0.85f),
                    new Vector3(0.38f, 0.14f, 0.92f), cream));
                KC(Visuals.WithMaterial(Visuals.Sphere("Paralama", transform,
                    new Vector3(s * 0.82f, 0.78f, -0.85f),
                    new Vector3(0.52f, 0.42f, 1.15f), body), paint));
                KT(Visuals.Sphere("FileteParalama", transform,
                    new Vector3(s * 0.84f, 0.95f, -0.85f),
                    new Vector3(0.40f, 0.15f, 0.96f), cream));
                // Numero redondinho na lateral com a inicial do piloto,
                // bem kart de brinquedo (leitura de lado na ultrapassagem)
                var roundel = KT(Visuals.Cylinder("NumeroLateral", transform,
                    new Vector3(s * 0.88f, 0.52f, 0.30f),
                    new Vector3(0.56f, 0.05f, 0.56f), cream, new Vector3(0f, 0f, 90f)));
                Visuals.NoShadow(roundel, true);
                AddPixelText(_kartTrim, transform, _def.Name.Substring(0, 1),
                    new Vector3(s * 0.925f, 0.52f, 0.30f),
                    new Vector3(0f, 0f, s < 0 ? -1f : 1f), Vector3.up,
                    0.082f, dark, null, true);
                // Espelhinho retrovisor: haste escura, casco na cor do
                // kart e vidrinho virado para o piloto (le de tras)
                KT(Visuals.Capsule("HasteEspelho", transform,
                    new Vector3(s * 0.70f, 0.94f, 0.36f),
                    new Vector3(0.08f, 0.20f, 0.08f), dark,
                    new Vector3(0f, 0f, s * -38f)));
                KC(Visuals.WithMaterial(Visuals.Sphere("Espelho", transform,
                    new Vector3(s * 0.87f, 1.09f, 0.36f),
                    new Vector3(0.32f, 0.24f, 0.13f), body), paint));
                var mirrorGlass = KT(Visuals.Cylinder("VidroEspelho", transform,
                    new Vector3(s * 0.87f, 1.09f, 0.285f),
                    new Vector3(0.25f, 0.04f, 0.25f),
                    new Color(0.72f, 0.88f, 0.97f), new Vector3(90f, 0f, 0f)));
                Visuals.NoShadow(mirrorGlass, true);
            }

            // Faixa creme descendo o bico em tres trechos que acompanham
            // a curva do capo, e a bolinha da frente com a inicial
            KT(Visuals.Box("FaixaBico", transform, new Vector3(0f, 0.79f, 0.68f),
                new Vector3(0.40f, 0.07f, 0.56f), cream, new Vector3(-6f, 0f, 0f)));
            KT(Visuals.Box("FaixaBico", transform, new Vector3(0f, 0.75f, 1.16f),
                new Vector3(0.40f, 0.07f, 0.50f), cream, new Vector3(20f, 0f, 0f)));
            KT(Visuals.Box("FaixaBico", transform, new Vector3(0f, 0.62f, 1.50f),
                new Vector3(0.40f, 0.07f, 0.40f), cream, new Vector3(46f, 0f, 0f)));
            var noseBadge = KT(Visuals.Cylinder("BolinhaFrente", transform,
                new Vector3(0f, 0.50f, 1.64f),
                new Vector3(0.52f, 0.10f, 0.52f), cream, new Vector3(90f, 0f, 0f)));
            Visuals.NoShadow(noseBadge, true);
            AddPixelText(_kartTrim, transform, _def.Name.Substring(0, 1),
                new Vector3(0f, 0.50f, 1.715f),
                new Vector3(-1f, 0f, 0f), Vector3.up, 0.070f, dark, null, false);

            // Cockpit: aro creme, borda na cor do banco escurecida, banco
            // acolchoado com encosto, apoio de cabeca e filete creme atras
            // (contorno do piloto visto pela camera de perseguicao)
            Color seat = body * 0.55f;
            seat.a = 1f;
            KT(Visuals.Cylinder("AroCockpitCreme", transform,
                new Vector3(0f, 0.58f, -0.35f),
                new Vector3(1.40f, 0.09f, 1.66f), cream));
            KC(Visuals.Cylinder("AroCockpit", transform,
                new Vector3(0f, 0.65f, -0.35f),
                new Vector3(1.30f, 0.15f, 1.56f), seat));
            KC(Visuals.Sphere("Banco", transform, new Vector3(0f, 0.62f, -0.52f),
                new Vector3(1.05f, 0.55f, 0.85f), seat));
            KT(Visuals.Sphere("FileteEncosto", transform, new Vector3(0f, 1.00f, -0.97f),
                new Vector3(1.14f, 1.02f, 0.18f), cream));
            KC(Visuals.Sphere("Encosto", transform, new Vector3(0f, 0.98f, -0.78f),
                new Vector3(1.05f, 0.95f, 0.42f), seat));
            KC(Visuals.Sphere("ApoioCabeca", transform, new Vector3(0f, 1.30f, -0.84f),
                new Vector3(0.70f, 0.52f, 0.32f), seat));
            // Cinto de corrida: duas alcas escuras saindo do encosto com
            // fivela na cor de identidade e faixa no apoio de cabeca.
            // Materiais ja usados no kart: fundem sem custo novo.
            for (int s = -1; s <= 1; s += 2)
            {
                KT(Visuals.Box("AlcaCinto", transform,
                    new Vector3(s * 0.40f, 1.02f, -0.52f),
                    new Vector3(0.17f, 0.66f, 0.06f), dark,
                    new Vector3(-8f, 0f, s * 9f)));
                KT(Visuals.Box("AlcaCintoBaixa", transform,
                    new Vector3(s * 0.42f, 0.68f, -0.30f),
                    new Vector3(0.15f, 0.08f, 0.52f), dark,
                    new Vector3(0f, s * -14f, 0f)));
            }
            KT(Visuals.WithMaterial(Visuals.Box("FivelaCinto", transform,
                new Vector3(0f, 0.66f, -0.08f),
                new Vector3(0.22f, 0.16f, 0.07f), accent),
                Visuals.Glossy(accent)));
            KT(Visuals.WithMaterial(Visuals.Box("FaixaApoioCabeca", transform,
                new Vector3(0f, 1.34f, -0.66f),
                new Vector3(0.72f, 0.13f, 0.06f), accent),
                Visuals.Glossy(accent)));

            // Painel com mostradores acesos e coluna do volante: o piloto
            // deixa de segurar um volante flutuando no ar
            KC(Visuals.Sphere("Painel", transform, new Vector3(0f, 0.78f, 0.62f),
                new Vector3(1.16f, 0.40f, 0.46f), dark));
            for (int s = -1; s <= 1; s += 2)
            {
                var gauge = KT(Visuals.Cylinder("Mostrador", transform,
                    new Vector3(s * 0.29f, 0.87f, 0.405f),
                    new Vector3(0.21f, 0.04f, 0.21f),
                    new Color(0.45f, 0.90f, 0.95f), new Vector3(90f, 0f, 0f)));
                gauge.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(0.40f, 0.85f, 0.92f), 1.1f);
                Visuals.NoShadow(gauge, true);
            }
            var gaugeCenter = KT(Visuals.Cylinder("MostradorCentro", transform,
                new Vector3(0f, 0.90f, 0.40f),
                new Vector3(0.15f, 0.04f, 0.15f), cream, new Vector3(90f, 0f, 0f)));
            Visuals.NoShadow(gaugeCenter, true);
            KC(Visuals.Capsule("ColunaVolante", transform,
                new Vector3(0f, 0.80f, 0.50f),
                new Vector3(0.13f, 0.28f, 0.13f), dark, new Vector3(62f, 0f, 0f)));
            BuildDashDecor(accent, cream, dark);

            // Aerofolio envernizado com pontas creme e abas laterais: de
            // tras, o kart escuro (Gabi, Gaia) ganha contorno no asfalto
            KC(Visuals.WithMaterial(Visuals.Box("Aerofolio", transform,
                new Vector3(0f, 1.02f, -1.28f),
                new Vector3(1.62f, 0.13f, 0.5f), body), paintDeep));
            var aeroStripe = KT(Visuals.Box("FaixaAero", transform,
                new Vector3(0f, 1.02f, -1.545f),
                new Vector3(1.34f, 0.10f, 0.04f), cream));
            Visuals.NoShadow(aeroStripe, true);
            for (int s = -1; s <= 1; s += 2)
            {
                KT(Visuals.WithMaterial(Visuals.Box("AbaAero", transform,
                    new Vector3(s * 0.82f, 1.02f, -1.28f),
                    new Vector3(0.09f, 0.44f, 0.62f), accent),
                    Visuals.Glossy(accent)));
                KT(Visuals.Sphere("PontaAero", transform,
                    new Vector3(s * 0.82f, 1.02f, -1.28f),
                    new Vector3(0.20f, 0.28f, 0.52f), cream));
                // Emblema do piloto em bloquinhos creme na aba do
                // aerofolio (mesma convencao de leitura da lateral)
                AddPixelPattern(_kartTrim, transform, EmblemPattern(_def.Name),
                    new Vector3(s * 0.935f, 1.02f, -1.28f),
                    new Vector3(0f, 0f, s < 0 ? -1f : 1f), Vector3.up,
                    0.042f, cream, null, true);
                KC(Visuals.Box("SuporteAero", transform,
                    new Vector3(s * 0.70f, 0.72f, -1.24f),
                    new Vector3(0.15f, 0.55f, 0.15f), dark));
            }

            // Plaquinha traseira com o nome do piloto em bloquinhos: e a
            // leitura principal de quem vem perseguindo
            KT(Visuals.Box("PlaquinhaNome", transform, new Vector3(0f, 0.80f, -1.26f),
                new Vector3(1.30f, 0.36f, 0.07f), cream));
            string plateName = _def.Name.ToUpperInvariant();
            float plateUnit = Mathf.Min(0.042f,
                1.16f / Mathf.Max(1f, plateName.Length * 4f - 1f));
            AddPixelText(_kartTrim, transform, plateName,
                new Vector3(0f, 0.80f, -1.315f),
                Vector3.right, Vector3.up, plateUnit, dark, null, false);

            // Lanterna traseira acesa (barra + dois olhos redondos) e
            // filete creme: e o que o rival ve perseguindo
            var tailLight = KT(Visuals.Box("Lanterna", transform,
                new Vector3(0f, 0.50f, -1.20f),
                new Vector3(1.08f, 0.16f, 0.09f), new Color(0.95f, 0.20f, 0.22f)));
            tailLight.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(0.97f, 0.22f, 0.24f), 1.55f);
            Visuals.NoShadow(tailLight, true);
            KT(Visuals.Box("FileteLanterna", transform, new Vector3(0f, 0.39f, -1.20f),
                new Vector3(1.16f, 0.07f, 0.07f), cream));
            for (int s = -1; s <= 1; s += 2)
            {
                var tailEye = KT(Visuals.Sphere("OlhoLanterna", transform,
                    new Vector3(s * 0.42f, 0.50f, -1.25f),
                    new Vector3(0.27f, 0.23f, 0.12f), new Color(1f, 0.30f, 0.28f)));
                tailEye.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(0.97f, 0.22f, 0.24f), 1.55f);
                Visuals.NoShadow(tailEye, true);
                // Farois acesos com aro cromado e setinha ambar
                var rim = KT(Visuals.Cylinder("AroFarol", transform,
                    new Vector3(s * 0.42f, 0.54f, 1.56f),
                    new Vector3(0.41f, 0.10f, 0.41f),
                    new Color(0.79f, 0.81f, 0.85f), new Vector3(90f, 0f, 0f)));
                rim.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Chrome(new Color(0.79f, 0.81f, 0.85f));
                Visuals.NoShadow(rim, true);
                var headlight = KT(Visuals.Sphere("Farol", transform,
                    new Vector3(s * 0.42f, 0.54f, 1.62f),
                    new Vector3(0.31f, 0.31f, 0.17f), new Color(1f, 0.95f, 0.65f)));
                headlight.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.92f, 0.60f), 1.25f);
                Visuals.NoShadow(headlight, true);
                var indicator = KT(Visuals.Sphere("Setinha", transform,
                    new Vector3(s * 0.68f, 0.45f, 1.44f),
                    Vector3.one * 0.17f, new Color(1f, 0.62f, 0.18f)));
                indicator.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.58f, 0.15f), 1.2f);
                Visuals.NoShadow(indicator, true);
                // Escapamentos cromados com boquinha escura
                var exhaust = KT(Visuals.Cylinder("Escapamento", transform,
                    new Vector3(s * 0.36f, 0.36f, -1.34f),
                    new Vector3(0.20f, 0.34f, 0.20f),
                    new Color(0.79f, 0.81f, 0.85f), new Vector3(90f, 0f, 0f)));
                exhaust.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Chrome(new Color(0.79f, 0.81f, 0.85f));
                var exhaustMouth = KT(Visuals.Cylinder("BocaEscapamento", transform,
                    new Vector3(s * 0.36f, 0.36f, -1.69f),
                    new Vector3(0.14f, 0.03f, 0.14f), dark, new Vector3(90f, 0f, 0f)));
                Visuals.NoShadow(exhaustMouth, true);
            }

            // Volante de aro de verdade (bolinhas fundidas) com raios e
            // miolo colorido, num pivo que gira com a direcao
            var steeringGo = new GameObject("VolantePivo");
            steeringGo.transform.SetParent(transform, false);
            steeringGo.transform.localPosition = new Vector3(0f, 0.88f, 0.42f);
            steeringGo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            _steeringPivot = steeringGo.transform;
            var steeringParts = new List<GameObject>();
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var rimBall = Visuals.Sphere("AroVolante", _steeringPivot,
                    new Vector3(Mathf.Cos(a) * 0.27f, 0f, Mathf.Sin(a) * 0.27f),
                    Vector3.one * 0.135f, dark);
                Visuals.NoShadow(rimBall, true);
                steeringParts.Add(rimBall);
            }
            var spokeH = Visuals.Box("RaioVolante", _steeringPivot,
                new Vector3(0f, 0.02f, 0f),
                new Vector3(0.52f, 0.05f, 0.10f), dark);
            Visuals.NoShadow(spokeH, true);
            steeringParts.Add(spokeH);
            var spokeV = Visuals.Box("RaioVolante", _steeringPivot,
                new Vector3(0f, 0.02f, 0f),
                new Vector3(0.10f, 0.05f, 0.52f), dark);
            Visuals.NoShadow(spokeV, true);
            steeringParts.Add(spokeV);
            var hub = Visuals.WithMaterial(Visuals.Sphere("MioloVolante",
                _steeringPivot, new Vector3(0f, 0.05f, 0f),
                Vector3.one * 0.23f, body), paint);
            steeringParts.Add(hub);
            Visuals.CombineStatic(_steeringPivot, "VolanteFundido",
                steeringParts, false, true);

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
                float side = positions[i].x < 0f ? -1f : 1f;
                var wheel = Visuals.Cylinder("Roda", pivot.transform, Vector3.zero,
                    new Vector3(r * 2f, 0.30f, r * 2f), dark, new Vector3(0f, 0f, 90f));
                // Borracha fosca com sulco em normal map (anti-plastico:
                // pneu nao brilha como a carroceria)
                wheel.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Rubber(dark);
                // Faixa branca, calota na cor do kart, tampinha central e
                // um pontinho creme fora do centro: sem o pontinho a roda
                // girava invisivel (tudo era simetrico em volta do eixo).
                // O eixo local da roda e o Y; o lado de fora e -Y na roda
                // direita e +Y na esquerda (rotacao Z de 90 graus).
                var trim = new List<GameObject>();
                trim.Add(Visuals.Cylinder("FaixaRoda", wheel.transform, Vector3.zero,
                    new Vector3(0.78f, 1.02f, 0.78f), cream, Vector3.zero));
                trim.Add(Visuals.WithMaterial(Visuals.Cylinder("Calota",
                    wheel.transform, Vector3.zero,
                    new Vector3(0.52f, 1.06f, 0.52f), body, Vector3.zero), paint));
                float outY = side < 0f ? 0.54f : -0.54f;
                trim.Add(Visuals.Sphere("TampinhaRoda", wheel.transform,
                    new Vector3(0f, outY, 0f),
                    new Vector3(0.20f, 0.20f, 0.20f), cream));
                trim.Add(Visuals.Sphere("PontinhoRoda", wheel.transform,
                    new Vector3(0.22f, outY, 0f),
                    new Vector3(0.16f, 0.20f, 0.16f), cream));
                // Sulcos do pneu: bloquinhos creme alternados em volta da
                // banda (espaco local da roda: eixo Y, raio 0,5 em XZ).
                // Creme funde com a faixa branca: zero renderizador novo,
                // e o giro da roda le ainda melhor de lado.
                for (int t = 0; t < 12; t++)
                {
                    float a = t / 12f * Mathf.PI * 2f;
                    var tread = Visuals.Box("SulcoPneu", wheel.transform,
                        new Vector3(Mathf.Cos(a) * 0.50f,
                            (t % 2 == 0 ? -0.16f : 0.16f),
                            Mathf.Sin(a) * 0.50f),
                        new Vector3(0.20f, 0.58f, 0.09f), cream,
                        new Vector3(0f, 90f - a * Mathf.Rad2Deg, 0f));
                    trim.Add(tread);
                }
                foreach (var part in trim) Visuals.NoShadow(part, true);
                Visuals.CombineStatic(wheel.transform, "RodaDetalhe", trim, false, true);
                Wheels[i] = wheel.transform;
                if (i < 2) FrontWheelPivots[i] = pivot.transform;
            }

            // Mao do amor: anel de luz achatado sob o kart (o disco antigo
            // a 0,75 m cortava o piloto no meio) com coracaozinhos e
            // brilhos orbitando — o KartController gira este objeto em Y,
            // entao a orbita aparece sem custo por frame aqui.
            var aura = new GameObject("MaoDoAmor");
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            InvincibleRing = aura;
            var ringDisc = Visuals.Cylinder("AnelAmor", aura.transform,
                Vector3.zero, new Vector3(2.65f, 0.025f, 2.65f),
                new Color(1f, 0.55f, 0.75f));
            ringDisc.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(1f, 0.45f, 0.70f), 1.6f);
            Visuals.NoShadow(ringDisc, true);
            var auraParts = new List<GameObject>();
            var heartMat = Visuals.Emissive(new Color(1f, 0.50f, 0.72f), 1.5f);
            string[] heart = { ".#.#.", "#####", "#####", ".###.", "..#.." };
            // Coracoes nos pontos cardeais, virados para fora
            AddPixelPattern(auraParts, aura.transform, heart,
                new Vector3(0f, 0.62f, 1.18f), Vector3.right, Vector3.up,
                0.055f, new Color(1f, 0.55f, 0.75f), heartMat, false);
            AddPixelPattern(auraParts, aura.transform, heart,
                new Vector3(0f, 0.62f, -1.18f), Vector3.left, Vector3.up,
                0.055f, new Color(1f, 0.55f, 0.75f), heartMat, false);
            AddPixelPattern(auraParts, aura.transform, heart,
                new Vector3(1.18f, 0.62f, 0f), new Vector3(0f, 0f, 1f), Vector3.up,
                0.055f, new Color(1f, 0.55f, 0.75f), heartMat, true);
            AddPixelPattern(auraParts, aura.transform, heart,
                new Vector3(-1.18f, 0.62f, 0f), new Vector3(0f, 0f, -1f), Vector3.up,
                0.055f, new Color(1f, 0.55f, 0.75f), heartMat, true);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) / 4f * Mathf.PI * 2f;
                var sparkle = Visuals.Sphere("BrilhoAmor", aura.transform,
                    new Vector3(Mathf.Cos(a) * 1.18f, 0.95f, Mathf.Sin(a) * 1.18f),
                    Vector3.one * 0.13f, new Color(1f, 0.85f, 0.92f));
                sparkle.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.80f, 0.90f), 1.8f);
                Visuals.NoShadow(sparkle, true);
                auraParts.Add(sparkle);
            }
            Visuals.CombineStatic(aura.transform, "AuraFundida", auraParts, false, false);
            InvincibleRing.SetActive(false);
        }

        // Emblema de bloquinhos de cada piloto (aba do aerofolio)
        static string[] EmblemPattern(string name)
        {
            switch (name)
            {
                case "Andrielly":
                    return new[] { ".#.#.", "#####", "#####", ".###.", "..#.." };
                case "Gabi":
                    return new[] { ".###.", "#####", "#####" };
                case "Tom":
                    return new[] { "..#..", ".###.", "#####", ".###.", "..#.." };
                case "José":
                case "Vaine":
                    return new[] { "##.##", "#.#.#", "##.##" };
                case "Eduarda":
                    return new[] { ".##.#", "#..#.", "#..#.", ".##.." };
                case "Ellyan":
                    return new[] { "..##.", ".##..", "#####", "..##.", ".##.." };
                case "Luna":
                    return new[] { "..#..", ".###.", "#####", "..#.." };
                case "Mimita":
                    return new[] { "#.#.#", "#.#.#", "#####" };
                case "Gaia":
                    return new[] { ".###.", "#####", "#####", ".#.#." };
                default: // Willian e Guri: patinha
                    return new[] { "#.#.#", "#####", ".###." };
            }
        }

        // Decoracao do painel por piloto, tudo fundido no detalhe do
        // kart: copinho azul do Guri (agua sabor azul), vasinho da Luna
        // (agua sabor planta), dentinhos da Mimita na lateral, guizo da
        // Gaia no bico e plaquinha de identidade para todo mundo.
        void BuildDashDecor(Color accent, Color cream, Color dark)
        {
            // Plaquinha creme com miolo na cor de identidade (esquerda)
            var plaque = KT(Visuals.Cylinder("PlaquinhaPainel", transform,
                new Vector3(-0.40f, 0.94f, 0.60f),
                new Vector3(0.27f, 0.045f, 0.27f), cream));
            Visuals.NoShadow(plaque, true);
            KT(Visuals.WithMaterial(Visuals.Sphere("MioloPlaquinha", transform,
                new Vector3(-0.40f, 0.97f, 0.60f),
                new Vector3(0.15f, 0.06f, 0.15f), accent),
                Visuals.Glossy(accent)));
            switch (_def.Name)
            {
                case "Guri":
                {
                    // Copinho azul com aguinha dentro e alcinha
                    Color cupBlue = new Color(0.15f, 0.45f, 0.95f);
                    KT(Visuals.WithMaterial(Visuals.Cylinder("CopinhoAzul",
                        transform, new Vector3(0.40f, 1.04f, 0.60f),
                        new Vector3(0.21f, 0.24f, 0.21f), cupBlue),
                        Visuals.Glossy(cupBlue)));
                    KT(Visuals.Cylinder("BordaCopinho", transform,
                        new Vector3(0.40f, 1.16f, 0.60f),
                        new Vector3(0.24f, 0.05f, 0.24f), cream));
                    var water = KT(Visuals.Cylinder("AguinhaAzulPainel",
                        transform, new Vector3(0.40f, 1.185f, 0.60f),
                        new Vector3(0.18f, 0.03f, 0.18f),
                        new Color(0.45f, 0.78f, 1f)));
                    water.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.Emissive(new Color(0.35f, 0.70f, 1f), 0.8f);
                    Visuals.NoShadow(water, true);
                    KT(Visuals.WithMaterial(Visuals.Capsule("AlcinhaCopinho",
                        transform, new Vector3(0.53f, 1.04f, 0.60f),
                        new Vector3(0.06f, 0.15f, 0.06f), cupBlue,
                        new Vector3(0f, 0f, -18f)), Visuals.Glossy(cupBlue)));
                    break;
                }
                case "Luna":
                {
                    // Vasinho de planta com folhinhas (agua sabor planta)
                    Color terra = new Color(0.80f, 0.42f, 0.25f);
                    Color leaf = new Color(0.25f, 0.70f, 0.35f);
                    KT(Visuals.Cylinder("VasinhoPainel", transform,
                        new Vector3(0.40f, 1.03f, 0.60f),
                        new Vector3(0.24f, 0.22f, 0.24f), terra));
                    KT(Visuals.Cylinder("BordaVasinho", transform,
                        new Vector3(0.40f, 1.14f, 0.60f),
                        new Vector3(0.28f, 0.06f, 0.28f), terra));
                    KT(Visuals.Cylinder("TerrinhaVasinho", transform,
                        new Vector3(0.40f, 1.17f, 0.60f),
                        new Vector3(0.22f, 0.03f, 0.22f), dark));
                    KT(Visuals.Capsule("CabinhoPlanta", transform,
                        new Vector3(0.40f, 1.25f, 0.60f),
                        new Vector3(0.05f, 0.14f, 0.05f), leaf));
                    for (int i = -1; i <= 1; i++)
                    {
                        var leafBall = KT(Visuals.Sphere("FolhinhaPainel",
                            transform,
                            new Vector3(0.40f + i * 0.11f,
                                1.35f + (i == 0 ? 0.05f : 0f), 0.60f),
                            new Vector3(0.17f, 0.13f, 0.17f), leaf));
                        Visuals.NoShadow(leafBall, true);
                    }
                    break;
                }
                case "Mimita":
                {
                    // Dentinhos de baixo decalque nas duas laterais,
                    // atras do numero redondinho (creme funde de graca)
                    string[] teeth = { "#.#.#", "#.#.#", "#####" };
                    for (int s = -1; s <= 1; s += 2)
                        AddPixelPattern(_kartTrim, transform, teeth,
                            new Vector3(s * 0.905f, 0.50f, -0.42f),
                            new Vector3(0f, 0f, s < 0 ? -1f : 1f), Vector3.up,
                            0.060f, cream, null, true);
                    break;
                }
                case "Gaia":
                {
                    // Guizo dourado no bico, com tirinha, fendinha e brilho
                    Color gold = new Color(0.98f, 0.80f, 0.15f);
                    KT(Visuals.Box("TirinhaGuizoBico", transform,
                        new Vector3(0f, 0.68f, 1.46f),
                        new Vector3(0.16f, 0.22f, 0.08f), dark,
                        new Vector3(24f, 0f, 0f)));
                    KT(Visuals.WithMaterial(Visuals.Sphere("GuizoBico",
                        transform, new Vector3(0f, 0.78f, 1.52f),
                        Vector3.one * 0.30f, gold), Visuals.Chrome(gold)));
                    KT(Visuals.Box("FendinhaGuizoBico", transform,
                        new Vector3(0f, 0.72f, 1.66f),
                        new Vector3(0.16f, 0.035f, 0.05f), dark));
                    var bellShine = KT(Visuals.Sphere("BrilhoGuizoBico",
                        transform, new Vector3(-0.08f, 0.87f, 1.63f),
                        Vector3.one * 0.08f, cream));
                    Visuals.NoShadow(bellShine, true);
                    break;
                }
            }
        }

        void BuildHuman()
        {
            Color skin = _def.SkinColor;
            Color hair = _def.HairColor;
            Color shirt = _def.ShirtColor;
            Color cream = new Color(0.99f, 0.96f, 0.88f);
            bool isJose = _def.Name == "José";
            bool isVaine = _def.Name == "Vaine";
            bool isAndri = _def.Name == "Andrielly";
            bool isEduarda = _def.Name == "Eduarda";
            bool isTom = _def.Name == "Tom";
            // A Tom e a crianca da familia: piloto um tiquinho menor
            if (isTom) _pilotAnchorScale = Vector3.one * 0.95f;

            // Torso chibi arredondado, barriguinha um tom mais claro,
            // faixa creme de corrida e numero nas costas (identidade
            // vista de tras, como a camera de perseguicao enxerga)
            PC(WithMat(Visuals.Sphere("Torso", _pilotRoot.transform,
                new Vector3(0f, 1.08f, -0.28f),
                new Vector3(0.86f, 0.92f, 0.72f), shirt), FabricMat(shirt)));
            PC(Visuals.Sphere("Barriguinha", _pilotRoot.transform,
                new Vector3(0f, 0.99f, -0.04f),
                new Vector3(0.70f, 0.64f, 0.52f),
                LerpColor(shirt, Color.white, 0.28f)));
            PT(Visuals.Sphere("FaixaCamiseta", _pilotRoot.transform,
                new Vector3(0f, 1.00f, -0.28f),
                new Vector3(0.90f, 0.20f, 0.76f), cream));
            var backNumber = PT(Visuals.Cylinder("NumeroCostas", _pilotRoot.transform,
                new Vector3(0f, 1.30f, -0.60f),
                new Vector3(0.44f, 0.05f, 0.44f), cream, new Vector3(90f, 0f, 0f)));
            Visuals.NoShadow(backNumber, true);
            AddPixelText(_pilotTrim, _pilotRoot.transform,
                _def.Name.Substring(0, 1),
                new Vector3(0f, 1.30f, -0.645f),
                Vector3.right, Vector3.up, 0.062f,
                new Color(0.16f, 0.16f, 0.20f), null, false);
            // Gola e pescocinho
            PC(Visuals.Cylinder("Gola", _pilotRoot.transform,
                new Vector3(0f, 1.47f, -0.26f),
                new Vector3(0.54f, 0.16f, 0.54f), LerpColor(shirt, Color.black, 0.25f)));
            PC(Visuals.Cylinder("Pescoco", _pilotRoot.transform,
                new Vector3(0f, 1.54f, -0.24f),
                new Vector3(0.34f, 0.30f, 0.34f), skin));
            // Ombros, perninhas sentadas e sapatinhos nos pedais: a pose
            // de sentado le de lado e de tras, nao so o torso flutuando
            Color pants = LerpColor(shirt, new Color(0.16f, 0.20f, 0.34f), 0.55f);
            for (int s = -1; s <= 1; s += 2)
            {
                PC(WithMat(Visuals.Sphere("Ombro", _pilotRoot.transform,
                    new Vector3(s * 0.42f, 1.33f, -0.24f),
                    Vector3.one * 0.42f, shirt), FabricMat(shirt)));
                PC(WithMat(Visuals.Capsule("Coxa", _pilotRoot.transform,
                    new Vector3(s * 0.26f, 0.73f, 0.00f),
                    new Vector3(0.30f, 0.40f, 0.30f), pants,
                    new Vector3(80f, 0f, s * 6f)), FabricMat(pants)));
                PT(Visuals.Sphere("Sapatinho", _pilotRoot.transform,
                    new Vector3(s * 0.27f, 0.62f, 0.42f),
                    new Vector3(0.30f, 0.22f, 0.48f), cream));
                PT(Visuals.Box("SolaSapatinho", _pilotRoot.transform,
                    new Vector3(s * 0.27f, 0.53f, 0.44f),
                    new Vector3(0.32f, 0.08f, 0.52f),
                    new Color(0.20f, 0.16f, 0.14f)));
            }
            _arms = new Transform[2];
            _hands = new Transform[2];
            _armBase = new Vector3[2];
            _handBase = new Vector3[2];
            _armBaseRot = new Quaternion[2];
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s < 0 ? 0 : 1;
                _arms[idx] = WithMat(Visuals.Capsule("Braco", _pilotRoot.transform,
                    new Vector3(s * 0.44f, 1.08f, 0.06f),
                    new Vector3(0.26f, 0.42f, 0.26f), shirt,
                    new Vector3(55f, 0f, s * 18f)), FabricMat(shirt)).transform;
                // Punho da manga acompanhando o braco (filho da capsula)
                var cuff = Visuals.Sphere("PunhoManga", _arms[idx],
                    new Vector3(0f, 0.72f, 0f),
                    new Vector3(1.18f, 0.55f, 1.18f),
                    LerpColor(shirt, Color.white, 0.35f));
                Visuals.NoShadow(cuff, true);
                _hands[idx] = Visuals.Sphere("Mao", _pilotRoot.transform,
                    new Vector3(s * 0.27f, 0.90f, 0.42f),
                    new Vector3(0.27f, 0.27f, 0.27f), skin).transform;
                _armBase[idx] = _arms[idx].localPosition;
                _handBase[idx] = _hands[idx].localPosition;
                _armBaseRot[idx] = _arms[idx].localRotation;
            }
            // Cabeca grande de diorama com queixinho e orelhinhas
            PC(Visuals.Sphere("Cabeca", _pilotRoot.transform,
                new Vector3(0f, 1.86f, -0.22f),
                new Vector3(0.88f, 0.92f, 0.86f), skin));
            PC(Visuals.Sphere("Queixo", _pilotRoot.transform,
                new Vector3(0f, 1.63f, -0.10f),
                new Vector3(0.66f, 0.54f, 0.64f), skin));
            for (int s = -1; s <= 1; s += 2)
            {
                PC(Visuals.Sphere("Orelha", _pilotRoot.transform,
                    new Vector3(s * 0.44f, 1.84f, -0.22f),
                    Vector3.one * 0.22f, skin));
                PT(Visuals.Sphere("OrelhaInterna", _pilotRoot.transform,
                    new Vector3(s * 0.53f, 1.84f, -0.20f),
                    new Vector3(0.09f, 0.14f, 0.14f),
                    new Color(0.98f, 0.64f, 0.63f)));
            }
            // Cabelo
            if (_def.Beanie)
            {
                // Gabi: gorro preto com barra canelada, pompom e os
                // cacheados escapando em volta da cabeca inteira
                Color beanie = new Color(0.10f, 0.10f, 0.12f);
                PC(WithMat(Visuals.Sphere("Gorro", _pilotRoot.transform,
                    new Vector3(0f, 2.08f, -0.24f),
                    new Vector3(0.97f, 0.74f, 0.97f), beanie),
                    FabricMat(beanie)));
                PC(Visuals.Cylinder("BarraGorro", _pilotRoot.transform,
                    new Vector3(0f, 1.99f, -0.24f),
                    new Vector3(0.95f, 0.17f, 0.95f),
                    new Color(0.17f, 0.17f, 0.21f)));
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    PT(Visuals.Box("CaneladoGorro", _pilotRoot.transform,
                        new Vector3(Mathf.Cos(a) * 0.475f, 1.99f,
                            -0.24f + Mathf.Sin(a) * 0.475f),
                        new Vector3(0.07f, 0.18f, 0.07f), beanie,
                        new Vector3(0f, -a * Mathf.Rad2Deg, 0f)));
                }
                // Pompom fora da fusao: ele quica numa molinha propria
                // (aceleracao/curva), um renderizador pequeno sem sombra
                var pompom = WithMat(Visuals.Sphere("PompomGorro",
                    _pilotRoot.transform, new Vector3(0f, 2.46f, -0.24f),
                    Vector3.one * 0.34f, new Color(0.24f, 0.24f, 0.28f)),
                    FabricMat(new Color(0.24f, 0.24f, 0.28f)));
                Visuals.NoShadow(pompom, true);
                _pompom = pompom.transform;
                _pompomBase = _pompom.localPosition;
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f + 0.3f;
                    float front = Mathf.Sin(a); // +Z e a frente do rosto
                    PC(WithMat(Visuals.Sphere("Cacheado", _pilotRoot.transform,
                        new Vector3(Mathf.Cos(a) * 0.43f,
                            front > 0.5f ? 1.98f : 1.80f,
                            -0.24f + front * 0.43f),
                        Vector3.one * 0.30f, hair), HairMat(hair)));
                }
                PC(WithMat(Visuals.Sphere("CacheadoNuca", _pilotRoot.transform,
                    new Vector3(0f, 1.72f, -0.60f),
                    new Vector3(0.80f, 0.52f, 0.42f), hair), HairMat(hair)));
            }
            else
            {
                PC(WithMat(Visuals.Sphere("Cabelo", _pilotRoot.transform,
                    new Vector3(0f, 2.04f, -0.32f),
                    new Vector3(0.94f, 0.78f, 0.92f), hair), HairMat(hair)));
                // Franjinha em ondinhas sobre a testa
                for (int i = -1; i <= 1; i++)
                    PC(WithMat(Visuals.Sphere("Franja", _pilotRoot.transform,
                        new Vector3(i * 0.27f, 2.15f, 0.08f),
                        new Vector3(0.36f, 0.30f, 0.32f), hair),
                        HairMat(hair)));
                if (_def.BigBeard || _def.ThinBeard || isJose)
                    for (int s = -1; s <= 1; s += 2)
                        PC(Visuals.Box("Costeleta", _pilotRoot.transform,
                            new Vector3(s * 0.42f, 1.88f, -0.04f),
                            new Vector3(0.16f, 0.44f, 0.30f), hair));
                if (_def.LongHair)
                {
                    // So a Andrielly anima o cabelo (sobe para o coque na
                    // ultima volta); das outras o cabelo longo funde.
                    var animated = new List<Transform>();
                    var backHair = WithMat(Visuals.Sphere("CabeloLongo",
                        _pilotRoot.transform, new Vector3(0f, 1.42f, -0.62f),
                        new Vector3(0.95f, 1.35f, 0.42f), hair), HairMat(hair));
                    if (isAndri) animated.Add(backHair.transform); else PC(backHair);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var strand = WithMat(Visuals.Capsule("MechaLateral",
                            _pilotRoot.transform, new Vector3(s * 0.42f, 1.55f, -0.38f),
                            new Vector3(0.30f, 0.55f, 0.30f), hair),
                            HairMat(hair));
                        if (isAndri) animated.Add(strand.transform); else PC(strand);
                    }
                    // Brilho do cabelo e pontinhas onduladas embaixo
                    var shine = Visuals.Sphere("BrilhoCabelo", _pilotRoot.transform,
                        new Vector3(0f, 1.66f, -0.80f),
                        new Vector3(0.68f, 0.88f, 0.20f),
                        LerpColor(hair, Color.white, 0.30f));
                    if (isAndri) animated.Add(shine.transform); else PT(shine);
                    for (int i = -1; i <= 1; i++)
                    {
                        var tip = WithMat(Visuals.Sphere("PontaCabelo",
                            _pilotRoot.transform,
                            new Vector3(i * 0.30f, 0.92f, -0.60f),
                            Vector3.one * 0.37f, hair), HairMat(hair));
                        if (isAndri) animated.Add(tip.transform); else PC(tip);
                    }
                    if (isEduarda)
                        // Eduarda: cachinhos nas laterais e nas pontas
                        for (int s = -1; s <= 1; s += 2)
                        {
                            PC(WithMat(Visuals.Sphere("Cachinho",
                                _pilotRoot.transform,
                                new Vector3(s * 0.49f, 1.42f, -0.40f),
                                Vector3.one * 0.34f, hair), HairMat(hair)));
                            PC(WithMat(Visuals.Sphere("Cachinho",
                                _pilotRoot.transform,
                                new Vector3(s * 0.47f, 1.14f, -0.48f),
                                Vector3.one * 0.32f, hair), HairMat(hair)));
                        }
                    if (animated.Count > 0)
                    {
                        // O cabelo que sobe para o coque vira um pivo so,
                        // com as pecas fundidas por material dentro dele:
                        // encolher/levantar o pivo faz o mesmo efeito sem
                        // sete renderizadores soltos
                        var hairPivot = new GameObject("CabeloCoquePivo");
                        hairPivot.transform.SetParent(_pilotRoot.transform, false);
                        hairPivot.transform.localPosition =
                            new Vector3(0f, 1.42f, -0.62f);
                        var hairParts = new List<GameObject>();
                        foreach (var part in animated)
                        {
                            part.SetParent(hairPivot.transform, false);
                            part.localPosition -= hairPivot.transform.localPosition;
                            hairParts.Add(part.gameObject);
                        }
                        Visuals.CombineStatic(hairPivot.transform,
                            "CabeloFundido", hairParts, true, true);
                        _hairParts = new[] { hairPivot.transform };
                        _hairBaseScale = new[] { Vector3.one };
                        _hairBasePos = new[] { hairPivot.transform.localPosition };
                    }
                }
                if (_def.PurpleStreaks)
                {
                    // Vaine: mechas roxas nas laterais, na franja e nas
                    // costas (e o que se ve dela perseguindo o kart)
                    Color purple = new Color(0.62f, 0.30f, 0.90f);
                    for (int s = -1; s <= 1; s += 2)
                        PT(WithMat(Visuals.Capsule("MechaRoxa", _pilotRoot.transform,
                            new Vector3(s * 0.44f, 1.62f, -0.34f),
                            new Vector3(0.19f, 0.52f, 0.19f), purple),
                            HairMat(purple)));
                    for (int i = -1; i <= 1; i++)
                        PT(WithMat(Visuals.Capsule("MechaRoxaCostas", _pilotRoot.transform,
                            new Vector3(i * 0.30f, 1.50f, -0.80f),
                            new Vector3(0.17f, 0.56f, 0.17f), purple),
                            HairMat(purple)));
                    PT(Visuals.Capsule("MechaRoxaFranja", _pilotRoot.transform,
                        new Vector3(0.24f, 2.08f, 0.14f),
                        new Vector3(0.14f, 0.28f, 0.14f), purple,
                        new Vector3(0f, 0f, -16f)));
                }
                if (_def.GreyStreaks)
                {
                    // Jose: cabelo preto com mechas grisalhas bem visiveis
                    // no topo e nas temporas, rosto limpo (sem barba)
                    Color grey = new Color(0.82f, 0.82f, 0.85f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        PT(Visuals.Box("MechaGrisalha", _pilotRoot.transform,
                            new Vector3(s * 0.32f, 2.14f, -0.14f),
                            new Vector3(0.18f, 0.46f, 0.64f), grey,
                            new Vector3(0f, 0f, s * 10f)));
                        PT(Visuals.Sphere("TemporaGrisalha", _pilotRoot.transform,
                            new Vector3(s * 0.41f, 1.99f, -0.02f),
                            new Vector3(0.23f, 0.36f, 0.40f), grey));
                    }
                }
            }
            // Barbas
            if (_def.BigBeard)
            {
                // Willian: barba grande e cheia, com bochechas, pontinha
                // no queixo e bigode em duas metades (nariz livre)
                PC(WithMat(Visuals.Sphere("BarbaGrande", _pilotRoot.transform,
                    new Vector3(0f, 1.47f, 0.00f),
                    new Vector3(0.88f, 0.92f, 0.58f), hair), HairMat(hair)));
                for (int s = -1; s <= 1; s += 2)
                {
                    PC(Visuals.Sphere("BochechaBarba", _pilotRoot.transform,
                        new Vector3(s * 0.34f, 1.68f, -0.02f),
                        new Vector3(0.42f, 0.64f, 0.50f), hair));
                    PC(Visuals.Sphere("TufoBarba", _pilotRoot.transform,
                        new Vector3(s * 0.22f, 1.14f, 0.06f),
                        Vector3.one * 0.40f, hair));
                    var moustache = PC(Visuals.Sphere("Bigode", _pilotRoot.transform,
                        new Vector3(s * 0.15f, 1.73f, 0.22f),
                        new Vector3(0.36f, 0.18f, 0.22f), hair));
                    moustache.transform.localRotation =
                        Quaternion.Euler(0f, 0f, s * -14f);
                }
                PC(WithMat(Visuals.Sphere("PontaBarba", _pilotRoot.transform,
                    new Vector3(0f, 1.08f, 0.08f),
                    new Vector3(0.54f, 0.56f, 0.44f), hair), HairMat(hair)));
            }
            if (_def.ThinBeard)
            {
                // Ellyan: barba ralinha no queixo, bigodinho fino, boca livre
                PC(WithMat(Visuals.Sphere("BarbaRalinha", _pilotRoot.transform,
                    new Vector3(0f, 1.57f, 0.02f),
                    new Vector3(0.72f, 0.42f, 0.50f), hair), HairMat(hair)));
                PC(Visuals.Sphere("QueixoBarba", _pilotRoot.transform,
                    new Vector3(0f, 1.48f, 0.13f),
                    new Vector3(0.42f, 0.34f, 0.34f), hair));
                PT(Visuals.Box("Bigodinho", _pilotRoot.transform,
                    new Vector3(0f, 1.76f, 0.21f),
                    new Vector3(0.32f, 0.06f, 0.08f), hair));
            }
            // Sobrancelhas (grisalhas no Jose e na Vaine)
            Color browColor = (isJose || isVaine)
                ? new Color(0.72f, 0.72f, 0.75f) : hair;
            for (int s = -1; s <= 1; s += 2)
                PC(Visuals.Box("Sobrancelha", _pilotRoot.transform,
                    new Vector3(s * 0.18f, 2.05f, 0.19f),
                    new Vector3(0.23f, 0.05f, 0.05f), browColor,
                    new Vector3(0f, 0f, s * -7f)));
            // Olhos grandes com brilho que piscam (brilho filho do olho:
            // achata junto na piscada), bochechas rosadas e oculos de
            // verdade — aro em barrinhas e vidro transparente, com o
            // olho visivel atras (antes era um bloco azul opaco)
            _eyes = new Transform[2];
            _eyeBaseScale = new Vector3[2];
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s < 0 ? 0 : 1;
                var eye = Visuals.Sphere("Olho", _pilotRoot.transform,
                    new Vector3(s * 0.18f, 1.92f, 0.16f),
                    new Vector3(0.14f, 0.19f, 0.10f), _def.EyeColor);
                _eyes[idx] = eye.transform;
                _eyeBaseScale[idx] = eye.transform.localScale;
                var shine = Visuals.Sphere("BrilhoOlho", eye.transform,
                    new Vector3(-s * 0.22f, 0.28f, 0.62f),
                    new Vector3(0.40f, 0.30f, 0.55f), Color.white);
                Visuals.NoShadow(shine, true);
                PT(Visuals.Sphere("Bochecha", _pilotRoot.transform,
                    new Vector3(s * 0.32f, 1.74f, 0.13f),
                    new Vector3(0.21f, 0.14f, 0.08f),
                    new Color(0.98f, 0.64f, 0.63f)));
                if (_def.Glasses)
                {
                    Color frame = new Color(0.16f, 0.16f, 0.20f);
                    PT(Visuals.Box("AroOculos", _pilotRoot.transform,
                        new Vector3(s * 0.19f, 2.09f, 0.22f),
                        new Vector3(0.37f, 0.055f, 0.05f), frame));
                    PT(Visuals.Box("AroOculos", _pilotRoot.transform,
                        new Vector3(s * 0.19f, 1.77f, 0.22f),
                        new Vector3(0.37f, 0.055f, 0.05f), frame));
                    PT(Visuals.Box("AroOculos", _pilotRoot.transform,
                        new Vector3(s * 0.19f - 0.16f, 1.93f, 0.22f),
                        new Vector3(0.055f, 0.37f, 0.05f), frame));
                    PT(Visuals.Box("AroOculos", _pilotRoot.transform,
                        new Vector3(s * 0.19f + 0.16f, 1.93f, 0.22f),
                        new Vector3(0.055f, 0.37f, 0.05f), frame));
                    var glass = PT(Visuals.Box("VidroLente", _pilotRoot.transform,
                        new Vector3(s * 0.19f, 1.93f, 0.215f),
                        new Vector3(0.30f, 0.29f, 0.02f),
                        new Color(0.75f, 0.90f, 0.98f)));
                    glass.GetComponent<MeshRenderer>().sharedMaterial =
                        Visuals.Transparent(new Color(0.70f, 0.88f, 0.97f, 0.32f));
                    Visuals.NoShadow(glass, true);
                    PT(Visuals.Box("HasteOculos", _pilotRoot.transform,
                        new Vector3(s * 0.43f, 2.04f, -0.04f),
                        new Vector3(0.05f, 0.05f, 0.56f), frame));
                }
            }
            PC(Visuals.Sphere("Nariz", _pilotRoot.transform,
                new Vector3(0f, 1.83f, 0.23f),
                Vector3.one * 0.12f, LerpColor(skin, new Color(0.85f, 0.45f, 0.40f), 0.25f)));
            if (_def.Glasses)
                PT(Visuals.Box("PonteOculos", _pilotRoot.transform,
                    new Vector3(0f, 2.02f, 0.22f),
                    new Vector3(0.15f, 0.055f, 0.05f),
                    new Color(0.16f, 0.16f, 0.20f)));
            // Sorrisinho (o do Willian fica sob o bigode, nem desenha)
            if (!_def.BigBeard)
            {
                Color mouth = new Color(0.55f, 0.28f, 0.30f);
                PT(Visuals.Box("Boquinha", _pilotRoot.transform,
                    new Vector3(0f, 1.69f, 0.21f),
                    new Vector3(0.16f, 0.035f, 0.03f), mouth));
                for (int s = -1; s <= 1; s += 2)
                    PT(Visuals.Box("CantoBoquinha", _pilotRoot.transform,
                        new Vector3(s * 0.11f, 1.71f, 0.20f),
                        new Vector3(0.09f, 0.035f, 0.03f), mouth,
                        new Vector3(0f, 0f, s * 28f)));
            }
        }

        void BuildCat()
        {
            Color fur = _def.SkinColor;
            Color patch = _def.PatchColor;
            bool isMimita = _def.Name == "Mimita";
            bool isLuna = _def.Name == "Luna";
            bool isGaia = _def.Name == "Gaia";
            // Tons derivados sempre na mesma familia da pelagem: o Guri
            // fica no cinza frio de verdade (azul >= vermelho), nunca
            // amarronzado; o Gaia ganha cinza-escuro para o focinho ler
            Color furDark = LerpColor(fur, Color.black, 0.28f);
            Color furLight = LerpColor(fur, Color.white, isGaia ? 0.16f : 0.34f);
            Color muzzle = isMimita || isLuna ? patch : furLight;
            Color stripe = isMimita ? patch : furDark;

            // Corpinho redondo de pelucia
            PC(WithMat(Visuals.Sphere("CorpoGato", _pilotRoot.transform,
                new Vector3(0f, 0.98f, -0.30f),
                new Vector3(0.95f, 1.02f, 1.0f), fur), FurMat(fur)));
            // Mancha no peito (Luna branca, Mimita caramelo) ou barriguinha
            // um tom mais clara (Guri e Gaia)
            if (isLuna || isMimita)
                PC(Visuals.Sphere("Peito", _pilotRoot.transform,
                    new Vector3(0f, 0.98f, 0.12f),
                    new Vector3(0.60f, 0.80f, 0.48f), patch));
            else
                PC(Visuals.Sphere("Barriguinha", _pilotRoot.transform,
                    new Vector3(0f, 0.92f, 0.10f),
                    new Vector3(0.62f, 0.76f, 0.50f), furLight));
            // Mancha nas costas, vista pela camera de perseguicao:
            // Mimita caramelo, Luna branca, Guri cinza um tom mais fundo,
            // Gaia cinza-escuro sutil (contorno do preto no banco escuro)
            if (isMimita || isLuna)
                PC(Visuals.Sphere("ManchaCostas", _pilotRoot.transform,
                    new Vector3(0f, 1.12f, -0.68f),
                    new Vector3(0.55f, 0.68f, 0.38f), patch));
            else
                PC(Visuals.Sphere("ManchaCostas", _pilotRoot.transform,
                    new Vector3(0f, 1.12f, -0.68f),
                    new Vector3(0.55f, 0.68f, 0.38f), furDark));
            // Listras de tigrado nas costas (tres faixas sobre a mancha,
            // na cor de listra de cada gato: Guri cinza frio mais fundo,
            // Mimita caramelo sobre o preto, Luna cinza, Gaia cinza bem
            // escuro e sutil) e nas patinhas traseiras. Mesmo material
            // das listrinhas da testa: fundem sem renderizador novo.
            for (int i = 0; i < 3; i++)
            {
                float bandY = 1.28f - i * 0.17f;
                float bandZ = i == 1 ? -0.865f : -0.825f;
                var band = PT(Visuals.Box("ListraCostas", _pilotRoot.transform,
                    new Vector3(0f, bandY, bandZ),
                    new Vector3(0.52f - i * 0.05f, 0.075f, 0.06f), stripe,
                    new Vector3(-14f + i * 12f, 0f, 0f)));
                Visuals.NoShadow(band, true);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++)
                {
                    var legBand = PT(Visuals.Box("ListraPatinha",
                        _pilotRoot.transform,
                        new Vector3(s * 0.48f, 0.79f - i * 0.03f,
                            0.02f + i * 0.18f),
                        new Vector3(0.34f, 0.05f, 0.09f), stripe,
                        new Vector3(10f, 0f, 0f)));
                    Visuals.NoShadow(legBand, true);
                }
            // Patinhas traseiras sentadas com almofadinhas rosadas
            for (int s = -1; s <= 1; s += 2)
            {
                Color footColor = isLuna ? patch
                    : isMimita && s > 0 ? patch
                    : isMimita ? Color.white : fur;
                PC(Visuals.Sphere("PataTraseira", _pilotRoot.transform,
                    new Vector3(s * 0.48f, 0.68f, 0.18f),
                    new Vector3(0.36f, 0.27f, 0.54f), footColor));
                for (int b = -1; b <= 1; b += 2)
                    PT(Visuals.Sphere("Almofadinha", _pilotRoot.transform,
                        new Vector3(s * 0.48f + b * 0.09f, 0.66f, 0.44f),
                        Vector3.one * 0.10f, new Color(0.97f, 0.63f, 0.70f)));
            }
            // Patinhas da frente no volante (animam junto: curva, item)
            _arms = new Transform[2];
            _hands = new Transform[2];
            _armBase = new Vector3[2];
            _handBase = new Vector3[2];
            _armBaseRot = new Quaternion[2];
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s < 0 ? 0 : 1;
                _arms[idx] = Visuals.Capsule("Patinha", _pilotRoot.transform,
                    new Vector3(s * 0.32f, 0.98f, 0.14f),
                    new Vector3(0.24f, 0.40f, 0.24f), fur,
                    new Vector3(55f, 0f, s * 12f)).transform;
                _hands[idx] = Visuals.Sphere("Pata", _pilotRoot.transform,
                    new Vector3(s * 0.26f, 0.90f, 0.42f),
                    new Vector3(0.28f, 0.23f, 0.28f),
                    isLuna ? patch : fur).transform;
                _armBase[idx] = _arms[idx].localPosition;
                _handBase[idx] = _hands[idx].localPosition;
                _armBaseRot[idx] = _arms[idx].localRotation;
            }
            // Cabecao chibi com focinho de duas bochechas e queixinho
            PC(WithMat(Visuals.Sphere("CabecaGato", _pilotRoot.transform,
                new Vector3(0f, 1.82f, -0.18f),
                new Vector3(0.98f, 0.88f, 0.92f), fur), FurMat(fur)));
            if (isMimita)
            {
                // Tricolor com preto predominante: mancha caramelo num
                // lado da cabeca, mancha branca no outro
                PC(Visuals.Sphere("ManchaCaramelo", _pilotRoot.transform,
                    new Vector3(0.28f, 2.00f, 0.06f),
                    new Vector3(0.52f, 0.52f, 0.52f), patch));
                PC(Visuals.Sphere("ManchaBranca", _pilotRoot.transform,
                    new Vector3(-0.26f, 1.66f, 0.12f),
                    new Vector3(0.46f, 0.46f, 0.46f), Color.white));
            }
            for (int s = -1; s <= 1; s += 2)
                PC(Visuals.Sphere("BochechaFocinho", _pilotRoot.transform,
                    new Vector3(s * 0.20f, 1.67f, 0.19f),
                    new Vector3(0.43f, 0.35f, 0.35f), muzzle));
            PC(Visuals.Sphere("Queixinho", _pilotRoot.transform,
                new Vector3(0f, 1.55f, 0.17f),
                new Vector3(0.35f, 0.27f, 0.31f), muzzle));
            // Listrinhas de tigrado na testa
            for (int i = -1; i <= 1; i++)
                PT(Visuals.Box("ListrinhaTesta", _pilotRoot.transform,
                    new Vector3(i * 0.18f, 2.16f, 0.10f),
                    new Vector3(0.07f, 0.23f, 0.06f), stripe,
                    new Vector3(-22f, 0f, i * -8f)));
            _eyes = new Transform[2];
            _eyeBaseScale = new Vector3[2];
            _ears = new Transform[2];
            _earBaseRot = new Quaternion[2];
            _earSide = new float[2];
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s < 0 ? 0 : 1;
                // Mimita: uma orelha caramelo, a outra preta
                Color earColor = isMimita && s > 0 ? patch : fur;
                var ear = Visuals.Cone("Orelha", _pilotRoot.transform,
                    new Vector3(s * 0.33f, 2.32f, -0.22f),
                    0.24f, 0.52f, earColor, 8);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, s * -12f);
                _ears[idx] = ear.transform;
                _earBaseRot[idx] = ear.transform.localRotation;
                _earSide[idx] = s;
                var inner = Visuals.Cone("OrelhaInterna", ear.transform,
                    new Vector3(0f, -0.05f, 0.10f),
                    0.09f, 0.30f, new Color(0.98f, 0.68f, 0.76f), 8);
                Visuals.NoShadow(inner, true);
                // Tufinho na ponta da orelha
                PT(Visuals.Cone("TufinhoOrelha", _pilotRoot.transform,
                    new Vector3(s * 0.40f, 2.60f, -0.22f),
                    0.08f, 0.24f, earColor, 6));
                // Olhos grandes amarelos com pupila e brilho (filhos do
                // olho: piscam junto)
                var eye = Visuals.Sphere("OlhoGato", _pilotRoot.transform,
                    new Vector3(s * 0.20f, 1.90f, 0.21f),
                    new Vector3(0.19f, 0.24f, 0.10f), _def.EyeColor);
                _eyes[idx] = eye.transform;
                _eyeBaseScale[idx] = eye.transform.localScale;
                var pupil = Visuals.Sphere("Pupila", eye.transform,
                    new Vector3(0f, 0f, 0.60f),
                    new Vector3(0.32f, 0.64f, 0.50f), Color.black);
                Visuals.NoShadow(pupil, true);
                var shine = Visuals.Sphere("BrilhoOlho", eye.transform,
                    new Vector3(-s * 0.22f, 0.30f, 0.72f),
                    new Vector3(0.34f, 0.27f, 0.60f), Color.white);
                Visuals.NoShadow(shine, true);
                PT(Visuals.Sphere("Bochecha", _pilotRoot.transform,
                    new Vector3(s * 0.38f, 1.72f, 0.16f),
                    new Vector3(0.22f, 0.14f, 0.08f),
                    new Color(0.97f, 0.63f, 0.70f)));
                // Bigodinhos: tres de cada lado, branquinhos (no Gaia
                // preto eles desenham o focinho)
                for (int w = 0; w < 3; w++)
                    PT(Visuals.Box("BigodeGato", _pilotRoot.transform,
                        new Vector3(s * 0.43f, 1.74f - w * 0.08f, 0.25f),
                        new Vector3(0.46f, 0.022f, 0.022f),
                        new Color(0.96f, 0.96f, 0.96f),
                        new Vector3(0f, s * -16f, s * (10f - w * 9f))));
            }
            PT(Visuals.Sphere("Nariz", _pilotRoot.transform,
                new Vector3(0f, 1.73f, 0.30f),
                new Vector3(0.16f, 0.11f, 0.09f),
                new Color(0.97f, 0.63f, 0.70f)));
            if (!isMimita)
            {
                // Boquinha de gato (a da Mimita sao os dentinhos, no
                // BuildEasterEgg, exatamente como definidos)
                Color mouth = new Color(0.35f, 0.20f, 0.22f);
                PT(Visuals.Box("Boquinha", _pilotRoot.transform,
                    new Vector3(0f, 1.63f, 0.31f),
                    new Vector3(0.04f, 0.09f, 0.03f), mouth));
                for (int s = -1; s <= 1; s += 2)
                    PT(Visuals.Box("CantoBoquinha", _pilotRoot.transform,
                        new Vector3(s * 0.08f, 1.60f, 0.30f),
                        new Vector3(0.11f, 0.03f, 0.03f), mouth,
                        new Vector3(0f, 0f, s * -24f)));
            }
            // Rabo curvado e fofinho, com listras e pontinha na cor de
            // cada gato (balanca no Animate)
            Vector3 tailBase = new Vector3(0.38f, 0.78f, -0.88f);
            _tail = new Transform[5];
            _tailBase = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Vector3 p = tailBase + new Vector3(0.28f * t, 0.62f * t, -0.42f * t);
                Color c = fur;
                if (i == 4)
                    c = isLuna ? patch
                        : isMimita ? patch
                        : isGaia ? new Color(0.98f, 0.80f, 0.15f)
                        : furDark;
                else if (i % 2 == 1)
                    c = isMimita ? furDark : stripe;
                _tail[i] = Visuals.Sphere("Rabo", _pilotRoot.transform, p,
                    Vector3.one * (0.28f - t * 0.05f), c).transform;
                _tailBase[i] = p;
            }
            if (isGaia)
            {
                // Coleira amarela bem visivel de tras com tachinhas e
                // guizo com brilho: e o contorno do Gaia preto contra o
                // asfalto e o banco escuro
                Color collar = new Color(0.98f, 0.80f, 0.15f);
                PC(Visuals.Cylinder("Coleira", _pilotRoot.transform,
                    new Vector3(0f, 1.46f, -0.20f),
                    new Vector3(0.88f, 0.15f, 0.88f), collar));
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    PC(Visuals.Sphere("TachinhaColeira", _pilotRoot.transform,
                        new Vector3(Mathf.Cos(a) * 0.44f, 1.46f,
                            -0.20f + Mathf.Sin(a) * 0.44f),
                        Vector3.one * 0.09f, collar));
                }
                PC(Visuals.Sphere("Guizo", _pilotRoot.transform,
                    new Vector3(0f, 1.37f, 0.20f),
                    Vector3.one * 0.19f, collar));
                PT(Visuals.Box("FendinhaGuizo", _pilotRoot.transform,
                    new Vector3(0f, 1.33f, 0.28f),
                    new Vector3(0.11f, 0.03f, 0.04f),
                    new Color(0.35f, 0.26f, 0.08f)));
                PT(Visuals.Sphere("BrilhoGuizo", _pilotRoot.transform,
                    new Vector3(-0.05f, 1.43f, 0.27f),
                    Vector3.one * 0.06f, Color.white));
            }
        }

        // Efeitos de estado montados uma vez e so ligados/desligados:
        // chamas do turbo, estrelinhas do giro, Zzz do cochilo, anel do
        // encolhimento e o itemzinho flutuando sobre a cabeca.
        void BuildStateEffects()
        {
            // Chamas do escapamento: cone externo laranja e miolo azul
            // clarinho por escapamento, ancorados na boca (a escala do
            // pai estica o comprimento sem descolar da boca)
            _flames = new Transform[2];
            for (int s = -1; s <= 1; s += 2)
            {
                var flameRoot = new GameObject("ChamaTurbo");
                flameRoot.transform.SetParent(transform, false);
                flameRoot.transform.localPosition = new Vector3(s * 0.36f, 0.36f, -1.70f);
                var outer = Visuals.Cone("ChamaFora", flameRoot.transform,
                    new Vector3(0f, 0f, -0.34f), 0.20f, 0.80f,
                    new Color(1f, 0.55f, 0.18f), 10);
                outer.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                outer.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(1f, 0.50f, 0.15f), 2.0f);
                Visuals.NoShadow(outer, true);
                var inner = Visuals.Cone("ChamaDentro", flameRoot.transform,
                    new Vector3(0f, 0f, -0.24f), 0.10f, 0.60f,
                    new Color(0.55f, 0.85f, 1f), 10);
                inner.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                inner.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(0.50f, 0.82f, 1f), 2.2f);
                Visuals.NoShadow(inner, true);
                flameRoot.SetActive(false);
                _flames[s < 0 ? 0 : 1] = flameRoot.transform;
            }
            // Estrelinhas girando sobre a cabeca de quem rodou
            _stars = new GameObject("EstrelinhasGiro");
            _stars.transform.SetParent(transform, false);
            _stars.transform.localPosition = new Vector3(0f, 2.58f, -0.18f);
            var starParts = new List<GameObject>();
            var starMat = Visuals.Emissive(new Color(1f, 0.85f, 0.30f), 1.9f);
            string[] star = { "..#..", ".###.", "#####", ".###.", "..#.." };
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                AddPixelPattern(starParts, _stars.transform, star,
                    new Vector3(Mathf.Cos(a) * 0.42f, 0f, Mathf.Sin(a) * 0.42f),
                    Vector3.right, Vector3.up, 0.05f,
                    new Color(1f, 0.85f, 0.30f), starMat, false);
            }
            Visuals.CombineStatic(_stars.transform, "EstrelasFundidas",
                starParts, false, false);
            _stars.SetActive(false);
            // Zzz do cochilo em bloquinhos crescentes, virado para a camera
            _zzz = new GameObject("ZzzCochilo");
            _zzz.transform.SetParent(transform, false);
            _zzz.transform.localPosition = new Vector3(0.55f, 2.55f, -0.10f);
            var zParts = new List<GameObject>();
            var zMat = Visuals.Emissive(new Color(0.62f, 0.78f, 1f), 1.4f);
            AddPixelText(zParts, _zzz.transform, "Z",
                new Vector3(-0.22f, -0.16f, 0f), Vector3.right, Vector3.up,
                0.045f, new Color(0.62f, 0.78f, 1f), zMat, false);
            AddPixelText(zParts, _zzz.transform, "Z",
                new Vector3(0.02f, 0.04f, 0f), Vector3.right, Vector3.up,
                0.065f, new Color(0.62f, 0.78f, 1f), zMat, false);
            AddPixelText(zParts, _zzz.transform, "Z",
                new Vector3(0.32f, 0.30f, 0f), Vector3.right, Vector3.up,
                0.090f, new Color(0.62f, 0.78f, 1f), zMat, false);
            Visuals.CombineStatic(_zzz.transform, "ZzzFundido", zParts, false, false);
            _zzz.SetActive(false);
            // Anel violeta com setinhas para baixo enquanto encolhido
            // (o miado fica legivel alem da escala menor do kart)
            _shrinkRing = new GameObject("AnelMiado");
            _shrinkRing.transform.SetParent(transform, false);
            _shrinkRing.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var shrinkDisc = Visuals.Cylinder("DiscoMiado", _shrinkRing.transform,
                Vector3.zero, new Vector3(2.45f, 0.025f, 2.45f),
                new Color(0.72f, 0.45f, 0.98f));
            shrinkDisc.GetComponent<MeshRenderer>().sharedMaterial =
                Visuals.Emissive(new Color(0.66f, 0.38f, 0.95f), 1.5f);
            Visuals.NoShadow(shrinkDisc, true);
            var shrinkParts = new List<GameObject>();
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f;
                var arrow = Visuals.Cone("SetinhaMiado", _shrinkRing.transform,
                    new Vector3(Mathf.Cos(a) * 1.05f, 0.42f, Mathf.Sin(a) * 1.05f),
                    0.10f, 0.40f, new Color(0.82f, 0.60f, 1f), 8);
                arrow.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                arrow.GetComponent<MeshRenderer>().sharedMaterial =
                    Visuals.Emissive(new Color(0.78f, 0.55f, 1f), 1.7f);
                Visuals.NoShadow(arrow, true);
                shrinkParts.Add(arrow);
            }
            Visuals.CombineStatic(_shrinkRing.transform, "MiadoFundido",
                shrinkParts, false, false);
            _shrinkRing.SetActive(false);
            // Itemzinho flutuando sobre a cabeca (roleta girando rapido,
            // item guardado balancando devagar): a cor diz qual e o item,
            // inclusive dos rivais, como nos karts de brinquedo
            _heldIcon = new GameObject("ItemFlutuante");
            _heldIcon.transform.SetParent(transform, false);
            _heldIcon.transform.localPosition = new Vector3(-0.58f, 2.80f, -0.05f);
            var packet = Visuals.Box("PacotinhoItem", _heldIcon.transform,
                Vector3.zero, new Vector3(0.34f, 0.42f, 0.16f),
                new Color(0.98f, 0.62f, 0.20f));
            Visuals.NoShadow(packet, true);
            _heldPacket = packet.GetComponent<MeshRenderer>();
            var topper = Visuals.Sphere("BolinhaItem", _heldIcon.transform,
                new Vector3(0f, 0.32f, 0f), Vector3.one * 0.18f, Color.white);
            Visuals.NoShadow(topper, true);
            _heldTopper = topper.GetComponent<MeshRenderer>();
            _heldIcon.SetActive(false);
            // Onda de choque do turbo: anel em espaco de mundo (fica
            // para tras enquanto o kart sai), um por kart, reaproveitado
            _boostRing = Visuals.Cylinder("OndaTurbo", null,
                new Vector3(0f, -50f, 0f), new Vector3(1.6f, 0.05f, 1.6f),
                Color.white);
            _boostRingMat = Visuals.UniqueTransparent(
                new Color(0.55f, 0.82f, 1f, 0.55f));
            _boostRingMat.EnableKeyword("_EMISSION");
            _boostRingMat.SetColor("_EmissionColor",
                new Color(0.40f, 0.72f, 1f) * 1.3f);
            _boostRing.GetComponent<MeshRenderer>().sharedMaterial =
                _boostRingMat;
            Visuals.NoShadow(_boostRing, true);
            _boostRing.SetActive(false);
            // Seta de mudanca de posicao (verde sobe, vermelha desce) e
            // exclamacao de sentido errado: bloquinhos fundidos num
            // renderizador cada, desligados fora do evento/estado
            _posArrowMat = UniqueEmissive(new Color(0.35f, 0.95f, 0.45f), 1.6f);
            _posArrow = BuildPixelSign("SetaPosicao",
                new[] { "..#..", ".###.", "#####", "..#..", "..#.." },
                0.075f, _posArrowMat);
            _wrongWayMat = UniqueEmissive(new Color(1f, 0.25f, 0.22f), 1.7f);
            _wrongWaySign = BuildPixelSign("SentidoErrado",
                new[] { "..#..", "..#..", "..#..", ".....", "..#.." },
                0.085f, _wrongWayMat);
            // Efeito aceso nao projeta sombra (chama/estrela/Zzz com
            // sombra no chao quebraria a ilusao de brinquedo)
            var effectRoots = new List<GameObject>
                { _stars, _zzz, _shrinkRing, _heldIcon, _posArrow,
                  _wrongWaySign };
            foreach (var flame in _flames) effectRoots.Add(flame.gameObject);
            foreach (var effectRoot in effectRoots)
            {
                var renderers =
                    effectRoot.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
        }

        // Emissivo proprio (cor muda por evento sem sujar o cache)
        static Material UniqueEmissive(Color color, float intensity)
        {
            var mat = new Material(Visuals.StdShader);
            mat.color = color;
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Glossiness", 0.35f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
            return mat;
        }

        GameObject BuildPixelSign(string name, string[] rows, float unit,
            Material material)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 3.05f, -0.10f);
            var parts = new List<GameObject>();
            AddPixelPattern(parts, root.transform, rows, Vector3.zero,
                Vector3.right, Vector3.up, unit, Color.white, material,
                false);
            Visuals.CombineStatic(root.transform, name + "Fundido",
                parts, false, false);
            root.SetActive(false);
            return root;
        }

        static Color ItemColor(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.AguinhaAzul: return new Color(0.25f, 0.65f, 1f);
                case ItemKind.AguinhaPlanta: return new Color(0.35f, 0.85f, 0.45f);
                case ItemKind.Sache: return new Color(0.98f, 0.62f, 0.20f);
                case ItemKind.MaoDoAmor: return new Color(1f, 0.50f, 0.72f);
                case ItemKind.Miado: return new Color(0.72f, 0.45f, 0.98f);
                case ItemKind.Cochilo: return new Color(0.35f, 0.40f, 0.85f);
                default: return Color.white;
            }
        }

        public void Animate(float speed, float steer, float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            _clock += dt;
            if (_kart == null) _kart = GetComponentInParent<KartController>();
            bool boosting = _kart != null && _kart.IsBoosting;
            bool drifting = _kart != null && _kart.IsDrifting;
            bool spinning = _kart != null && _kart.IsSpinning;
            bool sleeping = _kart != null && _kart.IsSleeping;
            bool shrunk = _kart != null && _kart.IsShrunk;
            bool invincible = _kart != null && _kart.IsInvincible;
            bool offroad = _kart != null && _kart.IsOffroad;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 26f);
            _steerSmooth = Mathf.Lerp(_steerSmooth, steer,
                1f - Mathf.Exp(-dt * 10f));
            _driftK = Mathf.Lerp(_driftK, drifting ? 1f : 0f,
                1f - Mathf.Exp(-dt * 6f));

            float spin = speed * dt * 140f;
            if (Wheels != null)
                foreach (var w in Wheels) w.Rotate(0f, spin, 0f, Space.Self);
            if (FrontWheelPivots != null)
                foreach (var p in FrontWheelPivots)
                    p.localRotation = Quaternion.Euler(0f, _steerSmooth * 28f, 0f);
            if (_steeringPivot != null)
                // Na derrapagem o piloto contra-esterca: o volante volta
                // para o meio mesmo com a direcao segurada
                _steeringPivot.localRotation = Quaternion.Euler(65f, 0f, 0f)
                    * Quaternion.Euler(0f,
                        -_steerSmooth * (48f - 30f * _driftK), 0f);

            // Corpo de brinquedo: inclina na curva (mais na derrapagem),
            // arfa na aceleracao, levanta o bico no turbo e vibra de leve
            // com a velocidade (mais fora da pista). So o visual se mexe.
            float targetLean = -_steerSmooth * (4.5f + 3.0f * _driftK) * speedFactor;
            if (spinning) targetLean += Mathf.Sin(_clock * 16f + _phase) * 3.5f;
            float accel = dt > 0.0001f ? (speed - _lastSpeed) / dt : 0f;
            _lastSpeed = speed;
            float targetPitch = Mathf.Clamp(-accel * 0.14f, -2.6f, 2.6f);
            if (boosting) targetPitch -= 1.8f;
            float targetYaw = _driftK * _steerSmooth * 5f;
            float blend = 1f - Mathf.Exp(-dt * 7f);
            _lean = Mathf.Lerp(_lean, targetLean, blend);
            _pitch = Mathf.Lerp(_pitch, targetPitch, blend);
            _yaw = Mathf.Lerp(_yaw, targetYaw, blend);
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, _lean);
            float bob = Mathf.Sin(_clock * (7f + speedFactor * 9f) + _phase)
                * 0.016f * speedFactor;
            if (offroad && speedFactor > 0.25f)
                bob += Mathf.Sin(_clock * 31f + _phase * 3f) * 0.022f * speedFactor;
            if (boosting)
                bob += Mathf.Sin(_clock * 43f + _phase) * 0.008f;
            transform.localPosition = new Vector3(0f, bob, 0f);

            UpdateSprings(dt, accel, speedFactor, boosting);
            bool finishedNow = _kart != null && _kart.Finished;
            _celebrateK = Mathf.MoveTowards(_celebrateK,
                finishedNow ? 1f : 0f, dt * 2.2f);
            UpdateEasterEggs(speed, dt);
            UpdatePilotPose(speed, speedFactor, accel, boosting, spinning,
                sleeping, shrunk, dt);
            UpdateArmPose(dt);
            UpdateFaceAndTail(speedFactor, boosting, spinning, sleeping,
                shrunk, dt, accel);
            UpdateStateEffects(speed, speedFactor, boosting, drifting,
                spinning, sleeping, shrunk, invincible, offroad, dt);
            UpdatePuffs(speed, dt);
            UpdateConfetti(dt);
        }

        // Molinha amortecida (pompom/coque): persegue um alvo que vem
        // da aceleracao e do balanco do kart, com atraso elastico.
        // Subpassos fixos: dt grande de engasgo nao explode a mola.
        void UpdateSprings(float dt, float accel, float speedFactor,
            bool boosting)
        {
            if (_pompom == null && _bun == null) return;
            float target = Mathf.Clamp(-accel * 0.007f, -0.09f, 0.09f)
                + Mathf.Sin(_clock * (8f + speedFactor * 8f) + _phase)
                    * 0.020f * speedFactor
                + (boosting ? -0.03f : 0f);
            float step = Mathf.Min(dt, 0.05f);
            for (int i = 0; i < 2; i++)
            {
                float h = step * 0.5f;
                if (h <= 0f) break;
                _pompomVel += ((target - _pompomOff) * 110f
                    - _pompomVel * 9f) * h;
                _pompomOff = Mathf.Clamp(_pompomOff + _pompomVel * h,
                    -0.16f, 0.16f);
                _bunVel += ((target * 0.8f - _bunOff) * 80f
                    - _bunVel * 8f) * h;
                _bunOff = Mathf.Clamp(_bunOff + _bunVel * h, -0.14f, 0.14f);
            }
            if (_pompom != null)
                _pompom.localPosition = _pompomBase + new Vector3(
                    -_steerSmooth * 0.06f * speedFactor, _pompomOff,
                    _pompomOff * 0.6f);
        }

        // Pose do piloto inteiro: inclina nas curvas, debruca no turbo,
        // desaba no cochilo, balanca no giro, respira parado
        void UpdatePilotPose(float speed, float speedFactor, float accel,
            bool boosting, bool spinning, bool sleeping, bool shrunk, float dt)
        {
            if (_pilotRoot == null) return;
            float pitch = Mathf.Clamp(-accel * 0.10f, -3f, 4f);
            if (boosting) pitch += 7f;
            if (sleeping) pitch += 15f;
            if (spinning) pitch += Mathf.Sin(_clock * 13f + _phase) * 5f;
            float roll = -_steerSmooth * (7f + 5f * _driftK) * speedFactor;
            if (spinning) roll += Mathf.Sin(_clock * 11f + _phase) * 6f;
            float itemK = ItemPoseK();
            float yaw = itemK * -14f; // vira um pouquinho ao usar o item
            _pilotRoot.localRotation = Quaternion.Euler(pitch, yaw, roll);
            float breathe = Mathf.Sin(_clock * 2.1f + _phase)
                * 0.014f * (1f - speedFactor);
            float bounce = Mathf.Sin(_clock * (8f + speedFactor * 8f) + _phase)
                * 0.018f * speedFactor;
            // Comemoracao da chegada: pulinhos no banco
            if (_celebrateK > 0f)
                bounce += Mathf.Abs(Mathf.Sin(_clock * 7f + _phase))
                    * 0.09f * _celebrateK;
            _pilotRoot.localPosition = _pilotAnchorPos
                + new Vector3(0f, breathe + bounce, 0f);
            float breathScale = 1f + Mathf.Sin(_clock * 2.1f + _phase)
                * 0.008f * (1f - speedFactor);
            _pilotRoot.localScale = _pilotAnchorScale * breathScale;
        }

        float ItemPoseK()
        {
            if (_itemPoseTimer <= 0f) return 0f;
            float t = 1f - _itemPoseTimer / 0.65f;
            return Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
        }

        // Bracos/patinhas: acompanham o volante nas curvas, levantam ao
        // usar item e flexionam na ultrapassagem do Willian (prioridade
        // do flex, como antes)
        void UpdateArmPose(float dt)
        {
            if (_arms == null || _hands == null) return;
            if (_itemPoseTimer > 0f) _itemPoseTimer -= dt;
            float itemK = ItemPoseK();
            float arc = -_steerSmooth * 0.66f; // radianos no aro do volante
            float cos = Mathf.Cos(arc);
            float sin = Mathf.Sin(arc);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Vector3 handBase = _handBase[i];
                Vector3 offset = handBase - new Vector3(0f, 0.90f, 0.42f);
                Vector3 hand = new Vector3(
                    offset.x * cos - offset.y * sin,
                    0.90f + offset.x * sin + offset.y * cos,
                    handBase.z);
                Vector3 arm = _armBase[i] + (hand - handBase) * 0.45f;
                Quaternion armRot = _armBaseRot[i]
                    * Quaternion.Euler(0f, 0f, -_steerSmooth * 16f);
                if (i == 1 && itemK > 0f)
                {
                    // Mao direita levanta o item bem alto
                    hand = Vector3.Lerp(hand,
                        new Vector3(0.56f, 1.98f, 0.22f), itemK);
                    arm = Vector3.Lerp(arm,
                        new Vector3(0.54f, 1.48f, 0.02f), itemK);
                    armRot = Quaternion.Slerp(armRot,
                        Quaternion.Euler(0f, 0f, -58f), itemK);
                }
                if (_flexK > 0f)
                {
                    hand = Vector3.Lerp(hand,
                        new Vector3(s * 0.90f, 1.74f, 0.02f), _flexK);
                    arm = Vector3.Lerp(arm,
                        new Vector3(s * 0.60f, 1.34f, 0.02f), _flexK);
                    armRot = Quaternion.Slerp(armRot,
                        Quaternion.Euler(0f, 0f, s * -58f), _flexK);
                }
                if (_celebrateK > 0f)
                {
                    // Bracos/patinhas para cima comemorando, balancando
                    float wave = Mathf.Sin(_clock * 9f + _phase
                        + (i == 0 ? 0f : Mathf.PI)) * 0.10f;
                    hand = Vector3.Lerp(hand,
                        new Vector3(s * (0.62f + wave), 2.05f, 0.05f),
                        _celebrateK);
                    arm = Vector3.Lerp(arm,
                        new Vector3(s * 0.52f, 1.55f, 0.0f), _celebrateK);
                    armRot = Quaternion.Slerp(armRot,
                        Quaternion.Euler(0f, 0f, s * -150f), _celebrateK);
                }
                _hands[i].localPosition = hand;
                _arms[i].localPosition = arm;
                _arms[i].localRotation = armRot;
            }
        }

        // Olhos, orelhas e rabo: a vida do chibi
        void UpdateFaceAndTail(float speedFactor, bool boosting,
            bool spinning, bool sleeping, bool shrunk, float dt, float accel)
        {
            if (_eyes != null)
            {
                // Piscada periodica (fase propria por piloto) e expressao
                // por estado: olho fechado no cochilo, apertado no giro e
                // no turbo, arregalado encolhido
                float cycle = Mathf.Repeat(_clock + _phase * 1.7f, 3.7f);
                float blink = cycle < 0.14f
                    ? 1f - Mathf.Sin(Mathf.PI * cycle / 0.14f) * 0.88f : 1f;
                float eyeK = blink;
                if (sleeping) eyeK = 0.10f;
                else if (spinning) eyeK = 0.38f
                    + Mathf.Sin(_clock * 18f + _phase) * 0.12f;
                else if (boosting) eyeK = Mathf.Min(eyeK, 0.74f);
                else if (shrunk) eyeK = 1.18f;
                for (int i = 0; i < _eyes.Length; i++)
                {
                    Vector3 b = _eyeBaseScale[i];
                    _eyes[i].localScale = new Vector3(
                        b.x * (1f + (1f - eyeK) * 0.15f),
                        b.y * eyeK, b.z);
                }
            }
            if (_ears != null && _def != null && _def.Name != "Gaia")
            {
                // Orelha deita para tras com o vento, desaba no cochilo
                // (a da Gaia acompanha a cabeca que segue o rival)
                float foldTarget = speedFactor * 20f + (boosting ? 10f : 0f)
                    + Mathf.Clamp(accel * 0.7f, -6f, 8f);
                // Orelha com atraso elastico: nao cola no vento de uma vez
                _earFold = Mathf.Lerp(_earFold, foldTarget,
                    1f - Mathf.Exp(-dt * 7f));
                float droop = sleeping ? 16f : 0f;
                for (int i = 0; i < _ears.Length; i++)
                {
                    float flick = Mathf.Sin(_clock * 2.3f + _phase
                        + i * 2.1f) > 0.985f ? 9f : 0f;
                    _ears[i].localRotation = _earBaseRot[i]
                        * Quaternion.Euler(-_earFold - flick, 0f,
                            _earSide[i] * (droop
                                - _steerSmooth * _driftK * 7f));
                }
            }
            if (_tail != null)
            {
                float wagFreq = sleeping ? 1.6f
                    : spinning ? 11f : 4.5f + speedFactor * 4f;
                float wagAmp = sleeping ? 0.020f
                    : spinning ? 0.11f : 0.055f;
                for (int i = 0; i < _tail.Length; i++)
                {
                    float t = i / 4f;
                    Vector3 p = _tailBase[i];
                    p.x += Mathf.Sin(_clock * wagFreq + _phase + i * 0.7f)
                        * wagAmp * t;
                    p.x += -_steerSmooth * _driftK * 0.20f * t;
                    p.y += Mathf.Sin(_clock * wagFreq * 0.7f + _phase + i * 0.5f)
                        * 0.030f * t;
                    if (boosting) { p.z -= 0.16f * t; p.y -= 0.10f * t; }
                    // Rabo fica para tras na acelerada e sobe na freada
                    p.z -= Mathf.Clamp(accel * 0.012f, -0.10f, 0.14f) * t;
                    if (_celebrateK > 0f)
                        p.y += Mathf.Abs(Mathf.Sin(_clock * 10f + i))
                            * 0.08f * t * _celebrateK;
                    if (sleeping) p.y -= 0.20f * t;
                    _tail[i].localPosition = p;
                }
            }
        }

        void UpdateStateEffects(float speed, float speedFactor, bool boosting,
            bool drifting, bool spinning, bool sleeping, bool shrunk,
            bool invincible, bool offroad, float dt)
        {
            // Transicoes de estado soltam uma nuvenzinha tematica
            if (boosting && !_wasBoost)
            {
                BurstAtExhaust(new Color(0.65f, 0.85f, 1f), 4, 0.34f);
                // Onda de choque no chao, em mundo: nasce sob o kart e
                // fica para tras enquanto ele dispara
                if (_boostRing != null)
                {
                    Vector3 wp = transform.position;
                    _boostRing.transform.position =
                        new Vector3(wp.x, wp.y + 0.10f, wp.z);
                    _boostRing.transform.localScale =
                        new Vector3(1.6f, 0.05f, 1.6f);
                    _boostRingTimer = 0.45f;
                    _boostRing.SetActive(true);
                }
            }
            if (_boostRingTimer > 0f && _boostRing != null)
            {
                _boostRingTimer -= dt;
                if (_boostRingTimer <= 0f) _boostRing.SetActive(false);
                else
                {
                    float t = 1f - _boostRingTimer / 0.45f;
                    float scale = 1.6f + t * 3.4f;
                    _boostRing.transform.localScale =
                        new Vector3(scale, 0.05f, scale);
                    Color c = _boostRingMat.color;
                    c.a = 0.55f * (1f - t) * (1f - t);
                    _boostRingMat.color = c;
                }
            }
            // Chegada: confete uma vez na transicao para Finished
            bool finished = _kart != null && _kart.Finished;
            if (finished && !_wasFinished) SpawnConfetti();
            _wasFinished = finished;
            UpdateSigns(dt);
            if (shrunk != _wasShrunk)
                BurstAroundBase(new Color(0.78f, 0.58f, 1f), 6);
            if (spinning && !_wasSpin)
                BurstAroundBase(new Color(0.92f, 0.92f, 0.95f), 5);
            if (sleeping && !_wasSleep)
                BurstAtHead(new Color(0.55f, 0.62f, 0.95f), 3);
            _wasBoost = boosting;
            _wasShrunk = shrunk;
            _wasSleep = sleeping;
            _wasSpin = spinning;

            // Impacto: salto de velocidade num frame (colisao) levanta
            // poeira na base; aceleracao normal e ordens de grandeza menor
            if (_impactCooldown > 0f) _impactCooldown -= dt;
            if (_kart != null)
            {
                Vector3 vel = _kart.Velocity;
                if (_hasPrevVel && _impactCooldown <= 0f
                    && (vel - _prevVel).sqrMagnitude > 30f)
                {
                    BurstAroundBase(new Color(0.90f, 0.86f, 0.78f), 5);
                    _impactCooldown = 0.8f;
                }
                _prevVel = vel;
                _hasPrevVel = true;
            }

            // Item usado: o item guardado some em velocidade -> pose de uso
            ItemKind held = _kart != null ? _kart.HeldItem : ItemKind.None;
            float roulette = _kart != null ? _kart.ItemRoulette : 0f;
            if (_prevHeld != ItemKind.None && held == ItemKind.None
                && speed > 2f)
                _itemPoseTimer = 0.65f;
            _prevHeld = held;

            // Chamas do turbo tremulando
            if (_flames != null)
                for (int i = 0; i < 2; i++)
                {
                    var flame = _flames[i];
                    if (flame.gameObject.activeSelf != boosting)
                        flame.gameObject.SetActive(boosting);
                    if (boosting)
                    {
                        float flicker = 0.85f
                            + Mathf.Sin(_clock * 47f + i * 2.4f + _phase) * 0.22f;
                        float length = 0.85f + speedFactor * 0.55f
                            + Mathf.Sin(_clock * 39f + i * 1.7f) * 0.28f;
                        flame.localScale = new Vector3(flicker, flicker, length);
                    }
                }
            // Estrelinhas do giro orbitando a cabeca
            if (_stars != null)
            {
                if (_stars.activeSelf != spinning) _stars.SetActive(spinning);
                if (spinning)
                {
                    float headY = 2.58f + Mathf.Max(0f, _gabiK - 1f) * 1.7f;
                    _stars.transform.localPosition = new Vector3(0f, headY, -0.18f);
                    _stars.transform.localRotation = Quaternion.Euler(
                        14f, _clock * 300f + _phase * 57f, 0f);
                    float s = 1f + Mathf.Sin(_clock * 9f + _phase) * 0.12f;
                    _stars.transform.localScale = Vector3.one * s;
                }
            }
            // Zzz subindo e balancando, sempre virado para a camera
            if (_zzz != null)
            {
                if (_zzz.activeSelf != sleeping) _zzz.SetActive(sleeping);
                if (sleeping)
                {
                    float headY = 2.55f + Mathf.Max(0f, _gabiK - 1f) * 1.7f;
                    _zzz.transform.localPosition = new Vector3(
                        0.55f + Mathf.Sin(_clock * 1.8f + _phase) * 0.08f,
                        headY + Mathf.Sin(_clock * 2.2f + _phase) * 0.07f,
                        -0.10f);
                    float s = 0.85f + Mathf.Sin(_clock * 2.2f + _phase) * 0.18f;
                    _zzz.transform.localScale = Vector3.one * s;
                    if (_cam == null) _cam = Camera.main;
                    if (_cam != null)
                        _zzz.transform.rotation = _cam.transform.rotation;
                }
            }
            // Anel do miado pulsando e girando enquanto encolhido
            if (_shrinkRing != null)
            {
                if (_shrinkRing.activeSelf != shrunk)
                    _shrinkRing.SetActive(shrunk);
                if (shrunk)
                {
                    float s = 1f + Mathf.Sin(_clock * 7f + _phase) * 0.07f;
                    _shrinkRing.transform.localScale = new Vector3(s, 1f, s);
                    _shrinkRing.transform.Rotate(0f, -160f * dt, 0f);
                }
            }
            // Aura da mao do amor respirando (a rotacao e do KartController)
            if (invincible && InvincibleRing != null)
            {
                float s = 1f + Mathf.Sin(_clock * 6f + _phase) * 0.055f;
                InvincibleRing.transform.localScale = new Vector3(s, 1f, s);
            }
            // Itemzinho sobre a cabeca
            if (_heldIcon != null)
            {
                bool show = held != ItemKind.None || roulette > 0f;
                if (_heldIcon.activeSelf != show) _heldIcon.SetActive(show);
                if (show)
                {
                    ItemKind shown = held;
                    if (roulette > 0f)
                    {
                        // Roleta: a cor pisca entre os seis itens
                        int cycle = (int)(_clock * 9f + _phase) % 6;
                        shown = (ItemKind)(cycle + 1);
                    }
                    if (shown != _heldShown && shown != ItemKind.None)
                    {
                        _heldShown = shown;
                        Color c = ItemColor(shown);
                        if (_heldPacket != null)
                            _heldPacket.sharedMaterial = Visuals.Glossy(c);
                        if (_heldTopper != null)
                            _heldTopper.sharedMaterial = Visuals.Emissive(c, 1.5f);
                    }
                    float headY = 2.80f + Mathf.Max(0f, _gabiK - 1f) * 1.7f;
                    _heldIcon.transform.localPosition = new Vector3(-0.58f,
                        headY + Mathf.Sin(_clock * 3.2f + _phase) * 0.06f, -0.05f);
                    float spinRate = roulette > 0f ? 540f : 130f;
                    _heldIcon.transform.Rotate(0f, spinRate * dt, 0f);
                    float s = roulette > 0f
                        ? 1f + Mathf.Sin(_clock * 14f) * 0.14f
                        : 1f + ItemPoseK() * 0.35f;
                    _heldIcon.transform.localScale = Vector3.one * s;
                }
                else _heldShown = ItemKind.None;
            }
            // Fumaca da derrapagem em niveis pelo tempo derrapando:
            // nivel 0 branquinha, nivel 1 azulada e maior (derrapagem
            // longa), nivel 2 dourada com faisca a cada duas (a
            // derrapagem que rende turbo). Tempo medido aqui do
            // IsDrifting exposto; sair da derrapagem zera rapido.
            if (drifting && speed > 8f) _driftTime += dt;
            else _driftTime = Mathf.Max(0f, _driftTime - dt * 3f);
            if (drifting && speed > 8f)
            {
                int tier = _driftTime > 1.6f ? 2
                    : _driftTime > 0.7f ? 1 : 0;
                _driftSmokeTimer -= dt;
                if (_driftSmokeTimer <= 0f)
                {
                    _driftSmokeTimer = tier == 2 ? 0.032f
                        : tier == 1 ? 0.038f : 0.045f;
                    _driftPuffFlip++;
                    float side = _driftPuffFlip % 2 == 0 ? -0.84f : 0.84f;
                    bool spark = tier == 2 ? _driftPuffFlip % 2 == 0
                        : tier == 1 ? _driftPuffFlip % 3 == 0
                        : _driftPuffFlip % 4 == 0;
                    Vector3 world = transform.TransformPoint(
                        new Vector3(side, 0.18f, -0.85f));
                    Vector3 vel = -transform.forward * 2.2f
                        + transform.right * (side > 0f ? 1.2f : -1.2f)
                        + Vector3.up * (spark ? 1.6f + tier * 0.35f : 0.9f);
                    Color smoke = tier == 2 ? new Color(1f, 0.82f, 0.55f)
                        : tier == 1 ? new Color(0.68f, 0.82f, 1f)
                        : new Color(0.94f, 0.94f, 0.97f);
                    SpawnPuff(world, vel, spark ? 0.35f : 0.70f,
                        spark ? 0.16f + tier * 0.035f
                            : 0.36f + tier * 0.07f,
                        spark ? new Color(1f, 0.62f, 0.22f) : smoke,
                        spark ? 0.55f + tier * 0.10f
                            : 0.30f + tier * 0.06f);
                }
            }
            if (offroad && speed > 9f)
            {
                _offroadTimer -= dt;
                if (_offroadTimer <= 0f)
                {
                    _offroadTimer = 0.09f;
                    _driftPuffFlip++;
                    float side = _driftPuffFlip % 2 == 0 ? -0.84f : 0.84f;
                    Vector3 world = transform.TransformPoint(
                        new Vector3(side, 0.16f, -0.85f));
                    SpawnPuff(world,
                        -transform.forward * 2.6f + Vector3.up * 1.1f,
                        0.65f, 0.38f, new Color(0.82f, 0.74f, 0.58f), 0.32f);
                }
            }
        }

        // Seta de posicao e alerta de sentido errado, virados para a
        // camera e pulsando; estados ja expostos (Position/WrongWay)
        void UpdateSigns(float dt)
        {
            float headY = 3.05f + Mathf.Max(0f, _gabiK - 1f) * 1.7f;
            if (_posArrowTimer > 0f) _posArrowTimer -= dt;
            bool showArrow = _posArrowTimer > 0f && _posArrow != null;
            if (_posArrow != null && _posArrow.activeSelf != showArrow)
                _posArrow.SetActive(showArrow);
            if (showArrow)
            {
                float t = 1f - _posArrowTimer / 0.9f;
                float pulse = 1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.16f;
                _posArrow.transform.localPosition = new Vector3(0.55f,
                    headY + t * 0.35f, -0.10f);
                _posArrow.transform.localScale = Vector3.one * pulse;
                if (_cam == null) _cam = Camera.main;
                if (_cam != null)
                    _posArrow.transform.rotation = _cam.transform.rotation
                        * Quaternion.Euler(0f, 0f, _posArrowUp ? 0f : 180f);
            }
            bool wrongWay = _kart != null && _kart.WrongWay;
            if (_wrongWaySign != null
                && _wrongWaySign.activeSelf != wrongWay)
                _wrongWaySign.SetActive(wrongWay);
            if (wrongWay && _wrongWaySign != null)
            {
                float pulse = 1f + Mathf.Sin(_clock * 10f) * 0.18f;
                _wrongWaySign.transform.localPosition = new Vector3(-0.55f,
                    headY + Mathf.Sin(_clock * 6f) * 0.06f, -0.10f);
                _wrongWaySign.transform.localScale = Vector3.one * pulse;
                if (_cam == null) _cam = Camera.main;
                if (_cam != null)
                    _wrongWaySign.transform.rotation = _cam.transform.rotation;
            }
        }

        void TriggerPositionArrow(bool up)
        {
            _posArrowUp = up;
            _posArrowTimer = 0.9f;
            if (_posArrowMat != null)
            {
                Color c = up ? new Color(0.35f, 0.95f, 0.45f)
                    : new Color(1f, 0.35f, 0.30f);
                _posArrowMat.color = c;
                _posArrowMat.SetColor("_EmissionColor", c * 1.6f);
            }
        }

        // Confete da chegada: plaquinhas coloridas em mundo, piscina
        // fixa criada so na primeira chegada deste visual
        void SpawnConfetti()
        {
            if (_confetti == null)
            {
                _confetti = new GameObject[ConfettiCount];
                _confettiVel = new Vector3[ConfettiCount];
                _confettiLife = new float[ConfettiCount];
                _confettiSpin = new float[ConfettiCount];
                Color[] palette =
                {
                    new Color(0.98f, 0.40f, 0.55f),
                    new Color(0.30f, 0.70f, 1f),
                    new Color(1f, 0.85f, 0.30f),
                    new Color(0.45f, 0.90f, 0.50f),
                    new Color(0.80f, 0.55f, 1f),
                    new Color(1f, 0.65f, 0.30f),
                };
                for (int i = 0; i < ConfettiCount; i++)
                {
                    var piece = Visuals.Box("Confete", null,
                        new Vector3(0f, -50f, 0f),
                        new Vector3(0.16f, 0.02f, 0.24f),
                        palette[i % palette.Length]);
                    Visuals.NoShadow(piece, true);
                    piece.SetActive(false);
                    _confetti[i] = piece;
                }
            }
            Vector3 origin = transform.position + Vector3.up * 2.2f;
            for (int i = 0; i < ConfettiCount; i++)
            {
                float a = i / (float)ConfettiCount * Mathf.PI * 2f + _phase;
                float radius = 1.6f + (i % 4) * 0.55f;
                _confetti[i].transform.position = origin;
                _confetti[i].transform.localScale =
                    new Vector3(0.16f, 0.02f, 0.24f);
                _confettiVel[i] = new Vector3(Mathf.Cos(a) * radius,
                    3.4f + (i % 5) * 0.55f, Mathf.Sin(a) * radius);
                _confettiLife[i] = 1.7f + (i % 4) * 0.22f;
                _confettiSpin[i] = 240f + (i % 5) * 90f;
                _confetti[i].SetActive(true);
            }
        }

        void UpdateConfetti(float dt)
        {
            if (_confetti == null || dt <= 0f) return;
            for (int i = 0; i < ConfettiCount; i++)
            {
                if (_confettiLife[i] <= 0f) continue;
                _confettiLife[i] -= dt;
                if (_confettiLife[i] <= 0f)
                {
                    _confetti[i].SetActive(false);
                    continue;
                }
                // Cai devagar, balancando de lado como papel de verdade
                _confettiVel[i] += Vector3.up * (-4.5f * dt);
                _confettiVel[i] = Vector3.Lerp(_confettiVel[i],
                    new Vector3(Mathf.Sin(_clock * 6f + i * 1.7f) * 0.8f,
                        -1.1f, Mathf.Cos(_clock * 5f + i) * 0.8f),
                    1f - Mathf.Exp(-dt * 2.4f));
                _confetti[i].transform.position += _confettiVel[i] * dt;
                _confetti[i].transform.Rotate(_confettiSpin[i] * dt,
                    _confettiSpin[i] * 0.6f * dt, 0f);
                float shrink = Mathf.Clamp01(_confettiLife[i] / 0.35f);
                _confetti[i].transform.localScale =
                    new Vector3(0.16f, 0.02f, 0.24f) * shrink;
            }
        }

        void BurstAroundBase(Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f + _phase;
                Vector3 local = new Vector3(Mathf.Cos(a) * 0.85f, 0.22f,
                    Mathf.Sin(a) * 0.85f);
                Vector3 world = transform.TransformPoint(local);
                Vector3 vel = transform.TransformDirection(
                    new Vector3(Mathf.Cos(a) * 1.8f, 0f, Mathf.Sin(a) * 1.8f))
                    + Vector3.up * 1.0f;
                SpawnPuff(world, vel, 0.55f, 0.34f, color, 0.36f);
            }
        }

        void BurstAtExhaust(Color color, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -0.36f : 0.36f;
                Vector3 world = transform.TransformPoint(
                    new Vector3(side, 0.36f, -1.80f));
                Vector3 vel = -transform.forward * (3.5f + i * 0.7f)
                    + Vector3.up * 0.7f;
                SpawnPuff(world, vel, 0.50f, size, color, 0.40f);
            }
        }

        void BurstAtHead(Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 world = transform.TransformPoint(
                    new Vector3((i - 1) * 0.30f, 2.45f, -0.15f));
                SpawnPuff(world, Vector3.up * (0.55f + i * 0.18f),
                    0.85f, 0.30f, color, 0.34f);
            }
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
            _puffMaxLife = new float[PuffCount];
            _puffSize = new float[PuffCount];
            _puffAlpha = new float[PuffCount];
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

        void SpawnPuff(Vector3 world, Vector3 vel, float life, float size,
            Color color, float alpha)
        {
            EnsurePuffs();
            int i = _puffNext;
            _puffNext = (_puffNext + 1) % PuffCount;
            _puffs[i].transform.position = world;
            _puffs[i].transform.localScale = Vector3.one * size;
            _puffVel[i] = vel;
            _puffLife[i] = life;
            _puffMaxLife[i] = life;
            _puffSize[i] = size;
            _puffAlpha[i] = alpha;
            _puffMats[i].color = new Color(color.r, color.g, color.b, alpha);
            _puffs[i].SetActive(true);
        }

        void UpdatePuffs(float speed, float dt)
        {
            // Sopra fumacinha fofa do escapamento: ritmada com a
            // velocidade, um soprinho lento parado no grid e baforadas
            // azuis no turbo. Cada bolinha nasce na boca do escapamento,
            // fica para tras, cresce e some.
            bool boosting = _kart != null && _kart.IsBoosting;
            float throttle = _kart != null ? _kart.ThrottleInput : 0f;
            _puffTimer -= dt;
            if (_puffTimer <= 0f)
            {
                if (boosting)
                {
                    _puffTimer = 0.055f;
                    float side = _puffNext % 2 == 0 ? -0.36f : 0.36f;
                    SpawnPuff(
                        transform.TransformPoint(new Vector3(side, 0.36f, -1.82f)),
                        -transform.forward * 4.5f + Vector3.up * 0.6f,
                        0.42f, 0.30f, new Color(0.70f, 0.88f, 1f), 0.38f);
                }
                else if (speed > 5f || throttle > 0.1f)
                {
                    _puffTimer = Mathf.Lerp(0.20f, 0.10f,
                        Mathf.Clamp01(Mathf.Abs(speed) / 26f));
                    float side = _puffNext % 2 == 0 ? -0.36f : 0.36f;
                    SpawnPuff(
                        transform.TransformPoint(new Vector3(side, 0.36f, -1.78f)),
                        -transform.forward * 1.6f + Vector3.up * 0.85f,
                        0.75f, 0.30f, new Color(0.96f, 0.97f, 1f), 0.34f);
                }
                else
                {
                    _puffTimer = 0.55f;
                    float side = _puffNext % 2 == 0 ? -0.36f : 0.36f;
                    SpawnPuff(
                        transform.TransformPoint(new Vector3(side, 0.36f, -1.78f)),
                        -transform.forward * 0.7f + Vector3.up * 0.55f,
                        0.80f, 0.22f, new Color(0.96f, 0.97f, 1f), 0.18f);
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
                float t = 1f - _puffLife[i] / _puffMaxLife[i];
                _puffVel[i] = Vector3.Lerp(_puffVel[i],
                    Vector3.up * 0.7f, 1f - Mathf.Exp(-dt * 2.2f));
                _puffs[i].transform.position += _puffVel[i] * dt;
                _puffs[i].transform.localScale =
                    Vector3.one * (_puffSize[i] * (1f + t * 1.7f));
                Color c = _puffMats[i].color;
                c.a = _puffAlpha[i] * (1f - t) * (1f - t);
                _puffMats[i].color = c;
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
                    var bun = WithMat(Visuals.Sphere("Coque", _pilotRoot,
                        new Vector3(0f, 2.46f, -0.40f),
                        Vector3.one * 0.01f, _def.HairColor),
                        HairMat(_def.HairColor));
                    _bun = bun.transform;
                    _bunBasePos = _bun.localPosition;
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
                    var mouth = PT(Visuals.Box("Boquinha", _pilotRoot,
                        new Vector3(0f, 1.585f, 0.325f),
                        new Vector3(0.30f, 0.07f, 0.06f),
                        new Color(0.30f, 0.16f, 0.18f)));
                    Visuals.NoShadow(mouth, true);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var tooth = PT(Visuals.Box("DentinhoBaixo", _pilotRoot,
                            new Vector3(s * 0.09f, 1.615f, 0.365f),
                            new Vector3(0.09f, 0.17f, 0.05f), Color.white,
                            new Vector3(0f, 0f, s * -6f)));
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
                    var footParts = new List<GameObject>();
                    footParts.Add(Visuals.Capsule("PernaFora", _lunaFoot,
                        new Vector3(0.24f, -0.02f, 0f),
                        new Vector3(0.26f, 0.42f, 0.26f), _def.SkinColor,
                        new Vector3(0f, 0f, 68f)));
                    footParts.Add(Visuals.Sphere("PataFora", _lunaFoot,
                        new Vector3(0.62f, -0.12f, 0f),
                        new Vector3(0.36f, 0.27f, 0.44f), _def.PatchColor));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var bean = Visuals.Sphere("Almofadinha", _lunaFoot,
                            new Vector3(0.78f, -0.10f, s * 0.11f),
                            Vector3.one * 0.10f, new Color(0.97f, 0.63f, 0.70f));
                        Visuals.NoShadow(bean, true);
                        footParts.Add(bean);
                    }
                    Visuals.CombineStatic(_lunaFoot, "PezinhoFundido",
                        footParts, false, true);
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
                    // A cabeca (pecas acima de y=1.5) gira junta para
                    // acompanhar o rival durante a ultrapassagem. Em vez
                    // de girar peca por peca, tudo entra num pivo no
                    // centro da cabeca e funde por material (os olhos
                    // ficam fora da fusao para continuar piscando; pupila
                    // e brilho sao filhos deles, orelha interna da orelha)
                    var headPivot = new GameObject("CabecaGaiaPivo");
                    headPivot.transform.SetParent(_pilotRoot.transform, false);
                    var headCenter = new Vector3(0f, 1.82f, -0.18f);
                    headPivot.transform.localPosition = headCenter;
                    var headChildren = new List<Transform>();
                    for (int i = 0; i < _pilotRoot.childCount; i++)
                    {
                        var child = _pilotRoot.GetChild(i);
                        if (child != headPivot.transform
                            && child.localPosition.y > 1.5f)
                            headChildren.Add(child);
                    }
                    var headMerge = new List<GameObject>();
                    foreach (var child in headChildren)
                    {
                        child.SetParent(headPivot.transform, false);
                        child.localPosition -= headCenter;
                        if (child.name != "OlhoGato")
                            headMerge.Add(child.gameObject);
                    }
                    Visuals.CombineStatic(headPivot.transform,
                        "CabecaGaiaFundida", headMerge, true, true);
                    _headParts = new[] { headPivot.transform };
                    _headBasePos = new[] { headCenter };
                    _headBaseRot = new[] { Quaternion.identity };
                    break;
                }
            }
        }

        // Pecinhas (olhos, bigodes, oculos...) nao projetam sombra: o
        // passe de sombras desenha o kart inteiro e so corpo/cabeca/kart
        // importam na silhueta. Economia grande, perda invisivel.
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
                {
                    NotifyOvertake();
                    TriggerPositionArrow(true);
                }
                else if (_lastPosition != 0 && _kart.Position > _lastPosition)
                {
                    NotifyOvertaken(speed);
                    if (speed > 2f) TriggerPositionArrow(false);
                }
                _lastPosition = _kart.Position;
            }

            // Willian flexiona os biceps ao ultrapassar (a pose dos
            // bracos e aplicada no UpdateArmPose, com prioridade)
            _flexK = 0f;
            if (_biceps != null && _arms != null)
            {
                if (_flexTimer > 0f) _flexTimer -= dt;
                _flexK = _flexTimer > 0f
                    ? Mathf.Sin(Mathf.PI * (1f - _flexTimer / 1.6f)) : 0f;
                for (int i = 0; i < 2; i++)
                    _biceps[i].localScale = new Vector3(0.44f, 0.54f, 0.44f)
                        * Mathf.Max(0.02f, _flexK);
            }

            // Andrielly prende o cabelo num coque bem grande na ultima volta
            if (_bun != null)
            {
                float target = lap >= RaceManager.TotalLaps ? 1f : 0f;
                _bunK = Mathf.MoveTowards(_bunK, target, dt * 1.5f);
                float e = EaseOutBack(_bunK);
                _bun.localScale = new Vector3(0.92f, 0.84f, 0.92f)
                    * Mathf.Max(0.01f, e);
                // Coque quica na molinha (so ja crescido, na ultima volta)
                _bun.localPosition = _bunBasePos + new Vector3(
                    -_steerSmooth * 0.05f, _bunOff * _bunK,
                    _bunOff * 0.6f * _bunK);
                if (_bunTie != null)
                    _bunTie.localScale = new Vector3(0.58f, 0.20f, 0.58f)
                        * Mathf.Max(0.01f, e);
                // O cabelo longo "sobe" para o coque: encolhe e levanta
                if (_hairParts != null)
                    for (int i = 0; i < _hairParts.Length; i++)
                    {
                        Vector3 bs = _hairBaseScale[i];
                        _hairParts[i].localScale = new Vector3(
                            bs.x * (1f - 0.25f * _bunK),
                            bs.y * (1f - 0.48f * _bunK), bs.z);
                        Vector3 bp = _hairBasePos[i];
                        bp.y += 0.28f * _bunK;
                        _hairParts[i].localPosition = bp;
                    }
            }

            // Gabi cresce (bem exagerado) a cada volta; o kart nao muda
            if (_def != null && _def.Name == "Gabi" && _pilotRoot != null)
            {
                // +45% por volta (volta 2: 1,45x; volta 3: 1,90x)
                float target = 1f + 0.45f
                    * (Mathf.Min(lap, RaceManager.TotalLaps) - 1);
                _gabiK = Mathf.Lerp(_gabiK, target, 1f - Mathf.Exp(-dt * 1.3f));
                _pilotAnchorScale = new Vector3(1f, _gabiK, 1f);
                // Ancora no banco (y=0.55): ele estica para cima, nao afunda
                _pilotAnchorPos = new Vector3(0f, 0.55f * (1f - _gabiK), 0f);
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
                    // O balao sobe junto com o Gabi esticado, senao fica
                    // dentro da cabeca dele na volta 3
                    _bubble.transform.localPosition = new Vector3(0.62f,
                        2.82f + Mathf.Max(0f, _gabiK - 1f) * 1.7f, 0f);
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
            // Malhas fundidas sao objetos proprios: destruir o visual sem
            // destrui-las vazava uma copia a cada troca de piloto no menu
            var filters = GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in filters)
            {
                if (filter == null || filter.sharedMesh == null) continue;
                string meshName = filter.sharedMesh.name;
                if (meshName != null && meshName.Contains("Fundid"))
                    Destroy(filter.sharedMesh);
            }
            // Efeitos em mundo e materiais proprios nao sao filhos:
            // destruir a mao para nao orfanar anel/confete entre corridas
            if (_boostRing != null) Destroy(_boostRing);
            if (_boostRingMat != null) Destroy(_boostRingMat);
            if (_posArrowMat != null) Destroy(_posArrowMat);
            if (_wrongWayMat != null) Destroy(_wrongWayMat);
            if (_confetti != null)
                for (int i = 0; i < _confetti.Length; i++)
                    if (_confetti[i] != null) Destroy(_confetti[i]);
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
