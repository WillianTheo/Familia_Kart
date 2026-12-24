using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    public enum RaceState { Menu, Countdown, Racing, Finished }

    /// <summary>
    /// Corrida completa: selecao de piloto/dificuldade, grade de 8 karts,
    /// contagem, 3 voltas, posicoes, resultado e HUD (com toque em paisagem).
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public const int TotalLaps = 3;
        public const int GridSize = 8;

        TrackSpline _track;
        ItemManager _items;
        ChaseCamera _camera;
        readonly List<KartController> _karts = new List<KartController>();
        readonly Dictionary<KartController, AiDriver> _ai = new Dictionary<KartController, AiDriver>();
        KartController _player;
        RaceState _state = RaceState.Menu;
        int _selectedPilot = 4; // Guri
        Difficulty _difficulty = Difficulty.Cc100;
        float _countdown;
        float _goTimer; // "VAI!" logo apos a largada
        // Sem seed fixa (igual ao ItemManager): o sorteio da grade e as
        // linhas da IA variam a cada abertura do jogo, nao so por corrida.
        readonly System.Random _gridRng = new System.Random();
        bool _paused;
        int _lastCountdown = 99; // ultimo bipe da contagem
        int _prevLap = 1;
        int _prevPosition = 1;
        GUIStyle _title, _big, _label, _button, _small, _smallCenter;
        GUIStyle _subtitle, _cardName, _cardTrait, _attr, _attrVal, _badge;
        GUIStyle _startBtn, _rowName, _rowTime, _hudPos, _invisible;
        Texture2D _whiteTex, _roundTex, _circleTex, _gradientTex;
        int _hudLastLap = 1;          // so desenho: banner de ultima volta
        float _finalLapBannerUntil;   // so desenho (Time.time)
        // Apelidos da familia: progresso do frame anterior por slot, para
        // detectar o instante em que dois karts se cruzam (ver abaixo).
        readonly float[] _prevProgress = new float[GridSize];
        bool _progressInit;
        // Diagnostico na tela (build #4: corrida comecava mas nenhum
        // kart acelerava). Linha pequena no topo durante a corrida;
        // qualquer excecao capturada aparece nela para foto do Willian.
        string _lastError = "";
        float _lastErrorLogTime = -10f; // throttle do LogException
        int _frameCount;
        float _lastDt;
        bool _initialized; // Update/OnGUI so depois do Init completo
        // Listas de ordenacao reutilizadas (sem alocar a cada frame).
        readonly List<KartController> _sortedCache = new List<KartController>();
        readonly List<KartController> _standingsCache = new List<KartController>();

        public void Init(TrackSpline track, ItemManager items, ChaseCamera cam, Transform kartRoot)
        {
            if (_initialized || _track != null) return; // montar duas vezes duplicaria a grade
            // Argumento nulo nao monta meia corrida: sem _initialized o
            // Update/OnGUI ficam quietos em vez de explodir todo frame.
            if (track == null || items == null || cam == null || kartRoot == null)
            {
                Debug.LogError("RaceManager.Init: argumento nulo (track="
                    + (track != null) + " items=" + (items != null)
                    + " cam=" + (cam != null) + " kartRoot=" + (kartRoot != null) + ")");
                return;
            }
            _track = track;
            _items = items;
            _camera = cam;
            BuildGrid(kartRoot);
            _items.Init(_track, _karts, transform);
            ResetRace();
            _initialized = true; // so no fim: meia montagem nao roda
        }

        void BuildGrid(Transform kartRoot)
        {
            // Grade inicial; a selecao do jogador troca quem e o humano.
            for (int i = 0; i < GridSize; i++)
            {
                var go = new GameObject("Piloto" + i);
                go.transform.SetParent(kartRoot, false);
                var kart = go.AddComponent<KartController>();
                _karts.Add(kart);
            }
        }

        void AssignPilots()
        {
            // Grade de 8 sorteada: o piloto do jogador sempre entra (slot 0,
            // como antes) e os 7 rivais sao sorteados entre os outros 11
            // (Fisher-Yates parcial), entao Jose/Vaine/Eduarda/Ellyan tambem
            // aparecem como IA. Slots/posicoes da grade nao mudam.
            var rivals = new List<int>();
            for (int i = 0; i < Roster.All.Length; i++)
                if (i != _selectedPilot) rivals.Add(i);
            for (int i = 0; i < GridSize - 1; i++)
            {
                int j = i + _gridRng.Next(rivals.Count - i);
                int tmp = rivals[i]; rivals[i] = rivals[j]; rivals[j] = tmp;
            }
            var order = new List<int>();
            order.Add(_selectedPilot);
            for (int i = 0; i < GridSize - 1; i++) order.Add(rivals[i]);
            _ai.Clear();
            for (int i = 0; i < GridSize; i++)
            {
                var kart = _karts[i];
                // Recria o visual com o piloto certo.
                for (int c = kart.transform.childCount - 1; c >= 0; c--)
                    Destroy(kart.transform.GetChild(c).gameObject);
                kart.Init(Roster.All[order[i]], _track, i == 0);
                kart.name = "Kart_" + kart.Def.Name;
                if (i == 0) _player = kart;
                else _ai[kart] = new AiDriver(kart, _track, _gridRng.Next(1, 1000000));
            }
            _camera.Target = _player;
        }

        void ResetRace()
        {
            AssignPilots();
            for (int i = 0; i < GridSize; i++)
            {
                int row = i / 2;
                int col = i % 2;
                float dist = -8f - row * 7f;
                float lat = col == 0 ? -3.2f : 3.2f;
                _karts[i].GridSlot = i;
                _karts[i].PlaceOnGrid(dist, lat);
                _karts[i].ControlsLocked = true;
                _karts[i].PaceFactor = 1f;
            }
            _items.Reset();
            UpdatePositions();
            _camera.Snap();
            _paused = false;
            // Audio tambem sai da pausa: sair pela pausa para o menu
            // deixava motor/musica abafados na corrida seguinte.
            try { GameAudio.SetPaused(false); } catch { }
            _lastError = ""; // banner de erro nao vaza p/ a proxima corrida
            _lastErrorLogTime = -10f;
            _goTimer = 0f;
            // Nada da corrida anterior vaza para o menu/proxima corrida:
            // musica de ultima volta (um semitom acima) tocava no menu se
            // o jogador saisse pela pausa na ultima volta, e o banner/
            // avisos de volta e posicao herdavam o estado velho.
            GameAudio.SetFinalLapMusic(false);
            _hudLastLap = 1;
            _finalLapBannerUntil = 0f;
            _prevLap = 1;
            _prevPosition = 1;
            _progressInit = false;
            Time.timeScale = 1f;
            PlayerInputReader.ClearTouch();
        }

        void StartRace()
        {
            ResetRace();
            // Largada nunca nasce pausada nem com o tempo congelado,
            // venha o jogador do menu, do resultado ou da pausa.
            _paused = false;
            Time.timeScale = 1f;
            _state = RaceState.Countdown;
            _countdown = 3.6f;
            _lastCountdown = 99;
            _prevLap = 1;
            _prevPosition = 1;
            GameAudio.PlayUiConfirm();
            GameAudio.StopMusic();
            GameAudio.StartEngine();
        }

        void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            Time.timeScale = _paused ? 0f : 1f;
            GameAudio.SetPaused(_paused);
            GameAudio.PlayPause();
        }

        // Ligacao/notificacao no celular nao pode deixar a corrida andando,
        // nem a contagem: perder o foco no "3" e voltar no "VAI!" com os
        // karts ja andando e o jogador sem olhar era pior que pausar.
        // A pausa mostra o overlay (Continuar retoma a contagem de onde
        // parou, pois ela so anda com !_paused).
        void OnApplicationFocus(bool hasFocus)
        {
            if (!_initialized) return;
            if (!hasFocus && (_state == RaceState.Racing
                || _state == RaceState.Countdown))
                SetPaused(true);
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (!_initialized) return;
            if (pauseStatus && (_state == RaceState.Racing
                || _state == RaceState.Countdown))
                SetPaused(true);
        }

        void NoteError(string stage, System.Exception e)
        {
            // Throttle: o mesmo erro todo frame nao pode inundar o log
            // (nem custar fps no aparelho). Erro novo aparece na hora;
            // repetido, no maximo um log por segundo. O banner continua.
            string msg = stage + ": " + e.GetType().Name + " " + e.Message;
            float now = Time.realtimeSinceStartup;
            if (msg != _lastError || now - _lastErrorLogTime > 1f)
            {
                _lastError = msg;
                _lastErrorLogTime = now;
                Debug.LogException(e);
            }
        }

        void Update()
        {
            if (!_initialized) return;
            _frameCount++;
            // dt em tempo NAO escalado (build #4: contagem completava
            // mas nenhum kart acelerava, nem IA). A contagem ja era
            // imune a timeScale zerado; a fisica nao era: dt vinha de
            // Time.deltaTime, que e 0 com timeScale 0, e o dt era lido
            // ANTES da cura abaixo. Agora fisica, IA e itens usam o
            // mesmo relogio da contagem. A pausa de verdade continua
            // congelando tudo pelo retorno antecipado em _paused, e o
            // teto de 1/30 impede teleporte apos soluco/segundo plano.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _lastDt = dt;

            // Cura de dessincronia: se o timeScale ficou em 0 sem o
            // jogo estar pausado (build #3: contagem travada no "3"
            // para sempre, sem overlay de pausa), o tempo volta a
            // andar. Pausa de verdade e so via _paused, com overlay.
            if (!_paused && Time.timeScale == 0f) Time.timeScale = 1f;

            // Contagem em tempo NAO escalado, antes de qualquer outra
            // coisa: imune a timeScale zerado e a excecao na leitura
            // de toque/teclado. So congela na pausa manual (overlay
            // visivel, com botao Continuar).
            if (_state == RaceState.Countdown && !_paused)
            {
                _countdown -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                int cd = Mathf.CeilToInt(_countdown - 0.6f);
                if (cd != _lastCountdown && cd >= 1)
                {
                    _lastCountdown = cd;
                    try { GameAudio.PlayCountdown(cd); } catch { }
                }
                if (_countdown <= 0.6f)
                {
                    _state = RaceState.Racing;
                    _goTimer = 0.7f;
                    foreach (var k in _karts) k.ControlsLocked = false;
                    try
                    {
                        GameAudio.PlayCountdownGo();
                        GameAudio.StartRaceMusic();
                    }
                    catch { }
                }
            }
            if (_goTimer > 0f && !_paused)
                _goTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            // Nenhuma excecao pode bloquear a fisica (build #4: se a
            // leitura de toque/teclado/gamepad ou a IA lancasse algo
            // todo frame no aparelho, a contagem completava mas os
            // karts nunca andavam, sem nenhum aviso na tela). Cada
            // etapa vai isolada; o erro aparece na linha de debug.
            try
            {
                PlayerInputReader.PollTouch();
                if ((_state == RaceState.Racing || _state == RaceState.Countdown)
                    && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)
                    || Input.GetKeyDown(KeyCode.JoystickButton7)
                    || PlayerInputReader.TouchPausePressed))
                {
                    SetPaused(!_paused);
                }
                // Fora da corrida/pausado o Read nao roda: sincroniza a
                // borda do item para segurar ITEM nao disparar na largada
                // nem ao retomar da pausa.
                if (_state != RaceState.Racing || _paused)
                    PlayerInputReader.SyncItemEdge();
            }
            catch (System.Exception e) { NoteError("toque", e); }
            if (_paused) return;

            bool racing = _state == RaceState.Racing;
            // Destrava automatica: em Racing nenhum kart fica com os
            // controles travados (quem terminou e a unica excecao).
            if (racing)
                foreach (var k in _karts)
                    if (!k.Finished) k.ControlsLocked = false;
            if (racing && _player != null)
            {
                try { PlayerInputReader.Read(_player, _items); }
                catch (System.Exception e)
                {
                    NoteError("entrada", e);
                    // Reserva: botoes de toque direto, sem teclado/gamepad.
                    _player.SteerInput = (PlayerInputReader.TouchRight ? 1f : 0f)
                        - (PlayerInputReader.TouchLeft ? 1f : 0f);
                    _player.ThrottleInput = PlayerInputReader.TouchBrake ? -1f
                        : PlayerInputReader.TouchGas ? 1f : 0f;
                }
            }

            var diff = Difficulties.Get(_difficulty);
            if (racing && _player != null)
            {
                foreach (var pair in _ai)
                {
                    try
                    {
                        // Quem ja terminou continua circulando em ritmo modesto
                        // (sem item/elastico) em vez de parar na pista e bloquear
                        // quem ainda esta chegando. So enquanto o jogador corre:
                        // quando ele termina, todos deslizam atras do painel,
                        // como antes.
                        if (!pair.Key.Finished)
                            pair.Value.Tick(dt, diff, _player.TotalProgress, _items);
                        else
                            pair.Value.TickFinished(dt);
                    }
                    catch (System.Exception e)
                    {
                        NoteError("ia", e);
                        // Reserva: pelo menos acelera em frente.
                        if (!pair.Key.Finished) pair.Key.ThrottleInput = 1f;
                    }
                }
            }

            // Fisica em subpassos de no maximo 1/60: sem isso, a corrida a
            // 30fps terminava ~4s mais rapida que a 60fps (simulacao).
            // So "racing" de verdade conta tempo de corrida: antes a contagem
            // regressiva entrava no RaceTime e inflava todos os tempos em ~3s.
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / (1f / 60f)));
            float subDt = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                foreach (var kart in _karts)
                {
                    try { kart.Tick(subDt, racing); }
                    catch (System.Exception e) { NoteError("kart", e); }
                }

                for (int i = 0; i < _karts.Count; i++)
                    for (int j = i + 1; j < _karts.Count; j++)
                    {
                        try { _karts[i].CollideWith(_karts[j]); }
                        catch (System.Exception e) { NoteError("colisao", e); }
                    }
            }

            try { _items.Tick(dt, racing); }
            catch (System.Exception e) { NoteError("itens", e); }

            // Posicoes primeiro e em try proprio: excecao de audio nao
            // pode congelar a classificacao (e o aviso de posicao abaixo
            // ja le a posicao nova). Resultado congelado: posicoes nao
            // embaralham enquanto os karts deslizam atras do painel.
            try
            {
                if (_state != RaceState.Finished) UpdatePositions();
            }
            catch (System.Exception e) { NoteError("posicoes", e); }
            if (racing)
            {
                try { CheckNicknameCrossings(); }
                catch (System.Exception e) { NoteError("apelidos", e); }
            }

            // Motor/efeitos continuos do jogador + avisos de volta/posicao.
            try
            {
            if (_player != null && _state != RaceState.Menu)
            {
                GameAudio.UpdateEngine(
                    Mathf.Clamp01(Mathf.Abs(_player.Speed) / 30f),
                    _player.IsDrifting, _player.IsOffroad, _player.IsBoosting);
                GameAudio.SetInvincibleShimmer(_player.IsInvincible);
                if (_player.WrongWay) GameAudio.PlayWrongWay();
            }
            if (racing && _player != null)
            {
                if (_player.Lap != _prevLap)
                {
                    // Lap vira TotalLaps+1 ao cruzar a chegada: sem o teto,
                    // o jingle de ultima volta tocava junto com o de chegada.
                    if (_player.Lap <= TotalLaps) GameAudio.PlayLap(_player.Lap, TotalLaps);
                    _prevLap = _player.Lap;
                }
                if (_player.Position != _prevPosition)
                {
                    GameAudio.PlayPositionChange(_prevPosition, _player.Position);
                    // Guri ultrapassado reclama: "mao, mao mao"
                    if (_player.Position > _prevPosition && _player.Def != null
                        && _player.Def.Name == "Guri")
                        GameAudio.PlayGuriMaoMao();
                    _prevPosition = _player.Position;
                }
            }
            }
            catch (System.Exception e) { NoteError("som", e); }

            if (racing)
            {
                foreach (var kart in _karts)
                {
                    if (!kart.Finished && kart.TotalProgress >= _track.Length * TotalLaps)
                    {
                        kart.Finished = true;
                        kart.FinishTime = kart.RaceTime;
                        // Congela o progresso da chegada p/ desempate de
                        // tempo exato (o pos-chegada nao reordena nada).
                        kart.FinishProgress = kart.TotalProgress;
                        kart.ControlsLocked = true;
                    }
                }
                if (_player != null && _player.Finished)
                {
                    _state = RaceState.Finished;
                    // Cada chamada no seu try: uma excecao de audio nao
                    // pode impedir as outras (motor ligado atras do
                    // painel, musica de ultima volta vazando, etc.).
                    try { GameAudio.PlayFinish(_player.Position); }
                    catch (System.Exception e) { NoteError("som-chegada", e); }
                    try { GameAudio.StopEngine(); }
                    catch (System.Exception e) { NoteError("som-chegada", e); }
                    try { GameAudio.SetFinalLapMusic(false); }
                    catch (System.Exception e) { NoteError("som-chegada", e); }
                    try { GameAudio.StartMenuMusic(); }
                    catch (System.Exception e) { NoteError("som-chegada", e); }
                }
            }
        }

        // Apelidos da familia: quando dois karts se cruzam (a ordem de
        // progresso entre eles inverte num frame), quem tem apelido para o
        // outro fala no balaozinho. O cooldown do balao (KartVisual)
        // impede spam quando os dois ficam lado a lado trocando de ordem.
        void CheckNicknameCrossings()
        {
            if (!_progressInit)
            {
                for (int i = 0; i < _karts.Count && i < GridSize; i++)
                    _prevProgress[i] = _karts[i].TotalProgress;
                _progressInit = true;
                return;
            }
            // Limitado a GridSize: _prevProgress tem esse tamanho e um
            // _karts maior (montagem duplicada) estourava o indice.
            int n = Mathf.Min(_karts.Count, GridSize);
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    var a = _karts[i];
                    var b = _karts[j];
                    float prevDiff = _prevProgress[i] - _prevProgress[j];
                    float diff = a.TotalProgress - b.TotalProgress;
                    // So cruzamento de verdade: sinal inverteu com os dois
                    // juntinhos (teleporte/respawn nao inverte progresso,
                    // mas o teto de distancia protege mesmo assim).
                    if (prevDiff * diff >= 0f) continue;
                    if (Mathf.Abs(diff) > 4f || Mathf.Abs(prevDiff) > 4f) continue;
                    if (a.Finished || b.Finished) continue;
                    if (a.Def == null || b.Def == null) continue;
                    string phraseA = NicknamePhrase(a.Def.Name, b.Def.Name);
                    if (phraseA != null && a.Visual != null)
                        a.Visual.ShowPhrase(phraseA, 1.6f);
                    string phraseB = NicknamePhrase(b.Def.Name, a.Def.Name);
                    if (phraseB != null && b.Visual != null)
                        b.Visual.ShowPhrase(phraseB, 1.6f);
                }
            for (int i = 0; i < _karts.Count && i < GridSize; i++)
                _prevProgress[i] = _karts[i].TotalProgress;
        }

        static string NicknamePhrase(string speaker, string other)
        {
            switch (other)
            {
                case "Eduarda":
                    return speaker == "Willian" || speaker == "Ellyan"
                        ? "Edudarda" : null;
                case "José":
                    return speaker == "Willian" || speaker == "Ellyan"
                        || speaker == "Eduarda" ? "djudjé" : null;
                case "Vaine":
                    return speaker == "Willian" || speaker == "Andrielly"
                        ? "Vaina vainiando" : null;
                case "Guri":
                    return speaker == "Willian" || speaker == "Gabi"
                        || speaker == "Andrielly" ? "gataozudo" : null;
                case "Gaia":
                    return speaker == "Andrielly" || speaker == "Gabi"
                        ? "Gaiota" : null;
                default:
                    return null;
            }
        }

        void UpdatePositions()
        {
            // Lista reutilizada: roda todo frame, nao aloca.
            var sorted = _sortedCache;
            sorted.Clear();
            sorted.AddRange(_karts);
            sorted.Sort((a, b) =>
            {
                if (a.Finished && b.Finished)
                {
                    int byTime = a.FinishTime.CompareTo(b.FinishTime);
                    if (byTime != 0) return byTime;
                    // Empate exato de tempo: quem cruzou mais longe na
                    // frente (FinishProgress congelado na chegada; o
                    // progresso pos-chegada, com a IA circulando, nao
                    // reordena o resultado). Persistindo, slot da grade.
                    int byFinish = b.FinishProgress.CompareTo(a.FinishProgress);
                    if (byFinish != 0) return byFinish;
                    return a.GridSlot.CompareTo(b.GridSlot);
                }
                if (a.Finished) return -1;
                if (b.Finished) return 1;
                int byProg = b.TotalProgress.CompareTo(a.TotalProgress);
                if (byProg != 0) return byProg;
                // Empate (ex.: pares da grade): quem largou na frente fica na
                // frente, em vez da ordem arbitraria do Sort instavel.
                return a.GridSlot.CompareTo(b.GridSlot);
            });
            for (int i = 0; i < sorted.Count; i++) sorted[i].Position = i + 1;
        }

        List<KartController> Standings()
        {
            // Cache proprio (o OnGUI chama varias vezes por frame); quem
            // chama so le na hora, sem guardar a referencia.
            var sorted = _standingsCache;
            sorted.Clear();
            sorted.AddRange(_karts);
            sorted.Sort((a, b) => a.Position.CompareTo(b.Position));
            return sorted;
        }

        // ---------------- HUD / menus (IMGUI, sem prefabs) ----------------
        // Apresentacao round 2: cartoes de piloto com barras de atributo,
        // paineis arredondados gerados por codigo e layout calculado a
        // partir de w/h logicos (h ~720 sempre; w 960 em 4:3, 1280 em
        // 16:9, 1560 em 19.5:9). Nenhum comportamento de botao mudou.

        static readonly Color InkDark = new Color(0.10f, 0.16f, 0.22f);
        static readonly Color CreamCard = new Color(1f, 0.985f, 0.94f, 0.97f);
        static readonly Color CreamSelected = new Color(1f, 0.96f, 0.82f, 0.99f);
        static readonly Color Gold = new Color(1f, 0.80f, 0.22f);
        static readonly Color TealPanel = new Color(0.06f, 0.24f, 0.32f, 0.82f);
        static readonly Color TealDark = new Color(0.05f, 0.18f, 0.25f, 0.88f);
        static readonly Color GoGreen = new Color(0.22f, 0.78f, 0.32f);
        static readonly string[] AttrLabels = { "VEL", "ACE", "DIR", "PESO" };
        static readonly Difficulty[] DiffOptions =
            { Difficulty.Cc50, Difficulty.Cc100, Difficulty.Cc150 };
        static readonly Color[] MedalColors =
        {
            Gold, new Color(0.85f, 0.88f, 0.92f), new Color(0.92f, 0.62f, 0.36f),
        };

        void EnsureStyles()
        {
            if (_title != null) return;
            _whiteTex = SolidTex(Color.white);
            _roundTex = RoundedTex(64, 14);
            _circleTex = CircleTex(64);
            _gradientTex = GradientTex();
            _title = Style(46, true, TextAnchor.MiddleCenter, Color.white);
            _subtitle = Style(19, false, TextAnchor.MiddleCenter, new Color(0.85f, 0.95f, 1f));
            _big = Style(84, true, TextAnchor.MiddleCenter, Color.white);
            _label = Style(24, true, TextAnchor.MiddleLeft, Color.white);
            _small = Style(17, false, TextAnchor.MiddleLeft, Color.white);
            _smallCenter = Style(17, false, TextAnchor.MiddleCenter, Color.white);
            _button = Style(21, true, TextAnchor.MiddleCenter, Color.white);
            _startBtn = Style(30, true, TextAnchor.MiddleCenter, Color.white);
            _cardName = Style(25, true, TextAnchor.MiddleLeft, Color.white);
            _cardTrait = Style(13, false, TextAnchor.MiddleLeft, new Color(0.32f, 0.38f, 0.44f));
            _attr = Style(13, true, TextAnchor.MiddleLeft, InkDark);
            _attrVal = Style(13, true, TextAnchor.MiddleRight, InkDark);
            _badge = Style(13, true, TextAnchor.MiddleCenter, InkDark);
            _rowName = Style(23, true, TextAnchor.MiddleLeft, Color.white);
            _rowTime = Style(22, false, TextAnchor.MiddleRight, new Color(0.88f, 0.95f, 1f));
            _hudPos = Style(36, true, TextAnchor.MiddleLeft, Color.white);
            _invisible = new GUIStyle();
        }

        static GUIStyle Style(int size, bool bold, TextAnchor anchor, Color color)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = anchor,
            };
            s.normal.textColor = color;
            return s;
        }

        static Texture2D SolidTex(Color c)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        // Retangulo arredondado branco (tingido via GUI.color ao desenhar).
        static Texture2D RoundedTex(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0f);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        static Texture2D CircleTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(c - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        // Veu do menu: petroleo fundo no topo, mais leve embaixo para o
        // diorama (grade + arquibancada) aparecer atras dos cartoes.
        static Texture2D GradientTex()
        {
            var tex = new Texture2D(1, 128, TextureFormat.ARGB32, false);
            for (int y = 0; y < 128; y++)
            {
                float t = y / 127f; // 0 embaixo, 1 no topo da textura
                tex.SetPixel(0, y, new Color(0.05f, 0.20f, 0.28f,
                    Mathf.Lerp(0.52f, 0.86f, t)));
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        void DrawRound(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _roundTex);
            GUI.color = old;
        }

        void DrawCircle(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _circleTex);
            GUI.color = old;
        }

        void DrawSolid(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = old;
        }

        void ShadowLabel(Rect rect, string text, GUIStyle style)
        {
            Color old = GUI.contentColor;
            GUI.contentColor = new Color(0f, 0.05f, 0.10f, 0.55f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 3f, rect.width, rect.height), text, style);
            GUI.contentColor = old;
            GUI.Label(rect, text, style);
        }

        static bool Hovering(Rect rect)
        {
            return rect.Contains(Event.current.mousePosition);
        }

        // Botao pilula: sombra + fundo arredondado + texto; o clique e um
        // GUI.Button invisivel por cima (mesmo comportamento de sempre).
        bool PillButton(Rect rect, string text, Color bg, Color fg, GUIStyle style)
        {
            bool hover = Hovering(rect);
            Rect r = hover ? new Rect(rect.x, rect.y - 2f, rect.width, rect.height) : rect;
            DrawRound(new Rect(r.x, r.y + 4f, r.width, r.height),
                new Color(0f, 0.05f, 0.10f, 0.35f));
            Color face = hover
                ? new Color(Mathf.Min(1f, bg.r * 1.12f), Mathf.Min(1f, bg.g * 1.12f),
                    Mathf.Min(1f, bg.b * 1.12f), bg.a)
                : bg;
            DrawRound(r, face);
            Color old = GUI.contentColor;
            GUI.contentColor = fg;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
            return GUI.Button(rect, GUIContent.none, _invisible);
        }

        void OnGUI()
        {
            if (!_initialized) return;
            EnsureStyles();
            float scale = PlayerInputReader.HudScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            if (_state == RaceState.Menu) DrawMenu(w, h);
            else
            {
                DrawHud(w, h);
                DrawDebugLine(w, h);
                if (_state == RaceState.Countdown)
                {
                    string txt = _countdown > 2.6f ? "3" : _countdown > 1.6f ? "2" : "1";
                    float pulse = 1f + 0.10f * Mathf.Sin(Time.realtimeSinceStartup * 9f);
                    var disc = new Rect(w / 2f - 78f * pulse, h * 0.30f - 78f * pulse + 55f,
                        156f * pulse, 156f * pulse);
                    DrawCircle(disc, new Color(0.06f, 0.24f, 0.32f, 0.55f));
                    DrawCircle(new Rect(disc.x + 6f, disc.y + 6f, disc.width - 12f, disc.height - 12f),
                        new Color(1f, 0.80f, 0.22f, 0.28f));
                    ShadowLabel(new Rect(0f, h * 0.30f, w, 110f), txt, _big);
                }
                else if (_state == RaceState.Racing && _goTimer > 0f)
                {
                    DrawCircle(new Rect(w / 2f - 105f, h * 0.30f - 50f, 210f, 210f),
                        new Color(0.22f, 0.78f, 0.32f, 0.40f));
                    ShadowLabel(new Rect(0f, h * 0.30f, w, 110f), "VAI!", _big);
                }
                if ((_state == RaceState.Racing || _state == RaceState.Countdown)
                    && Input.touchSupported && !_paused)
                    DrawTouchControls(w, h);
                if (_state == RaceState.Finished) DrawResults(w, h);
                if (_paused) DrawPause(w, h);
            }
        }

        static string PilotTrait(string name)
        {
            switch (name)
            {
                case "Willian": return "Barba grande · flexiona!";
                case "Andrielly": return "Coque na última volta";
                case "Gabi": return "Gorro · cresce a cada volta!";
                case "Tom": return "Bibiiii! · rainha das curvas";
                case "Guri": return "Cinza · mão do amor";
                case "Mimita": return "Dentinhos de baixo";
                case "Luna": return "Pezinho pra fora";
                case "Gaia": return "Olhos amarelos · vigia rival";
                case "José": return "Óculos · pesado e firme";
                case "Vaine": return "Mechas roxas · curvas";
                case "Eduarda": return "Cabelo longo · arranque";
                case "Ellyan": return "Barba ralinha · velocidade";
                default: return "";
            }
        }

        void DrawMenu(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _gradientTex);
            float margin = 24f;
            ShadowLabel(new Rect(0f, 6f, w, 58f), "Kart da Família", _title);
            GUI.Label(new Rect(0f, 64f, w, 28f),
                "Circuito do Quintal · 3 voltas · escolha seu piloto", _subtitle);

            // Selo da pista (esquerda) e som (direita), fora do titulo.
            // Em janela estreita o selo some (o subtitulo ja diz a pista)
            // em vez de atropelar o titulo centralizado.
            if (w >= 980f)
            {
                DrawRound(new Rect(margin, 16f, 252f, 42f), TealDark);
                GUI.Label(new Rect(margin, 16f, 252f, 42f), "Circuito do Quintal", _smallCenter);
            }
            if (PillButton(new Rect(w - margin - 196f, 16f, 196f, 42f),
                GameAudio.Muted ? "Som: desligado" : "Som: ligado",
                TealDark, Color.white, _button))
                GameAudio.ToggleMuted();

            // Grade de pilotos: 4x3 ocupando o miolo da tela
            float gridY = 104f;
            float footerH = 148f;
            float gridH = Mathf.Max(240f, h - gridY - footerH);
            float cellH = gridH / 3f;
            float gridW = Mathf.Min(w - margin * 2f, 1220f);
            float x0 = (w - gridW) / 2f;
            float cellW = gridW / 4f;
            float gap = 10f;
            for (int i = 0; i < Roster.All.Length; i++)
            {
                var def = Roster.All[i];
                if (def == null) continue; // buraco no elenco nao quebra o menu
                int col = i % 4, row = i / 4;
                var cell = new Rect(x0 + col * cellW + gap * 0.5f,
                    gridY + row * cellH + gap * 0.5f, cellW - gap, cellH - gap);
                bool selected = i == _selectedPilot;
                float pop = selected
                    ? 1.030f + 0.010f * Mathf.Sin(Time.realtimeSinceStartup * 4f)
                    : Hovering(cell) ? 1.014f : 1f;
                var rect = new Rect(
                    cell.center.x - cell.width * pop * 0.5f,
                    cell.center.y - cell.height * pop * 0.5f,
                    cell.width * pop, cell.height * pop);
                DrawPilotCard(rect, def, selected);
                if (GUI.Button(cell, GUIContent.none, _invisible))
                { _selectedPilot = i; GameAudio.PlayUiMove(); }
            }

            // Rodape: dificuldade segmentada a esquerda, CORRER a direita
            float yF = gridY + gridH + 14f;
            float startW = Mathf.Clamp(gridW * 0.28f, 240f, 350f);
            float startX = x0 + gridW - startW;
            GUI.Label(new Rect(x0, yF + 2f, 170f, 36f), "Dificuldade:", _label);
            var diffs = DiffOptions; // estatico: OnGUI nao aloca por frame
            float segX = x0 + 176f;
            float segW = Mathf.Clamp((startX - 24f - segX) / 3f, 30f, 148f);
            DrawRound(new Rect(segX - 5f, yF - 5f, segW * 3f + 10f, 62f), TealDark);
            for (int i = 0; i < diffs.Length; i++)
            {
                var rect = new Rect(segX + i * segW, yF, segW - 6f, 52f);
                bool active = _difficulty == diffs[i];
                if (PillButton(rect, ((int)diffs[i]) + "cc",
                    active ? Gold : new Color(0.16f, 0.38f, 0.46f, 0.95f),
                    active ? InkDark : Color.white, _button))
                { _difficulty = diffs[i]; GameAudio.PlayUiMove(); }
            }
            var sel = _selectedPilot >= 0 && _selectedPilot < Roster.All.Length
                ? Roster.All[_selectedPilot] : null;
            GUI.Label(new Rect(x0, yF + 66f, startX - x0 - 16f, 30f),
                "Piloto: " + (sel != null ? sel.Name : "-") + " · "
                + ((int)_difficulty) + "cc · grade de 8 karts",
                _small);

            float pulse = 1f + 0.016f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f);
            var startRect = new Rect(startX, yF - 4f, startW, 72f);
            var startDraw = new Rect(
                startRect.center.x - startRect.width * pulse * 0.5f,
                startRect.center.y - startRect.height * pulse * 0.5f,
                startRect.width * pulse, startRect.height * pulse);
            if (PillButton(startDraw, "CORRER!", GoGreen, Color.white, _startBtn))
                StartRace();
            GUI.Label(new Rect(0f, h - 34f, w, 28f),
                "Teclado: setas/WASD + Espaço (item) · Controle: analógico + R1 · Celular: botões na tela",
                _smallCenter);
        }

        void DrawPilotCard(Rect rect, RacerDef def, bool selected)
        {
            if (def == null) return;
            // Sombra, borda dourada do selecionado e corpo creme
            DrawRound(new Rect(rect.x, rect.y + 5f, rect.width, rect.height),
                new Color(0f, 0.05f, 0.10f, 0.38f));
            if (selected)
                DrawRound(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f),
                    Gold);
            DrawRound(rect, selected ? CreamSelected : CreamCard);

            // Faixa superior na cor do kart (escurecida p/ nome branco ler)
            Color band = def.KartColor * 0.74f;
            band.a = 1f;
            DrawRound(new Rect(rect.x, rect.y, rect.width, 44f), band);
            DrawSolid(new Rect(rect.x, rect.y + 32f, rect.width, 12f), band);
            ShadowLabel(new Rect(rect.x + 14f, rect.y + 4f, rect.width - 84f, 38f),
                def.Name, _cardName);
            // Selo: VOCÊ no selecionado, GATO/FAMÍLIA nos demais
            var badgeRect = new Rect(rect.xMax - 76f, rect.y + 9f, 64f, 27f);
            DrawRound(badgeRect, selected ? Gold
                : new Color(1f, 1f, 1f, 0.28f));
            Color old = GUI.contentColor;
            GUI.contentColor = selected ? InkDark : Color.white;
            GUI.Label(badgeRect,
                selected ? "VOCÊ" : def.Kind == PilotKind.Cat ? "GATO" : "FAMÍLIA",
                _badge);
            GUI.contentColor = old;

            if (rect.height >= 125f)
                GUI.Label(new Rect(rect.x + 14f, rect.y + 48f, rect.width - 24f, 24f),
                    PilotTrait(def.Name), _cardTrait);

            // Barras de atributo 2x2 (VEL/ACE/DIR/PESO, escala 0..10)
            float barsY = rect.y + Mathf.Min(78f, rect.height * 0.54f);
            float colW = (rect.width - 40f) * 0.5f;
            float rowH = Mathf.Max(20f, (rect.yMax - barsY - 8f) * 0.5f);
            for (int k = 0; k < 4; k++)
            {
                int value = k == 0 ? def.Vel : k == 1 ? def.Ace
                    : k == 2 ? def.Dir : def.Peso;
                float bx = rect.x + 14f + (k % 2) * (colW + 12f);
                float by = barsY + (k / 2) * rowH;
                GUI.Label(new Rect(bx, by, 40f, 20f), AttrLabels[k], _attr);
                // Janela estreita: a barra encolhe ate sumir, nunca fica
                // com largura negativa (retangulo invertido no IMGUI).
                var track = new Rect(bx + 42f, by + 5f,
                    Mathf.Max(0f, colW - 66f), 11f);
                if (track.width > 0f)
                {
                    DrawRound(track, new Color(0.82f, 0.85f, 0.88f));
                    Color fill = value >= 8 ? Gold : band;
                    DrawRound(new Rect(track.x, track.y,
                        Mathf.Min(track.width,
                            Mathf.Max(11f, track.width * value / 10f)),
                        track.height), fill);
                }
                GUI.Label(new Rect(bx + colW - 22f, by, 22f, 20f),
                    value.ToString(), _attrVal);
            }
        }

        static Color ItemColor(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.AguinhaAzul: return new Color(0.25f, 0.60f, 0.98f);
                case ItemKind.AguinhaPlanta: return new Color(0.35f, 0.80f, 0.40f);
                case ItemKind.Sache: return new Color(0.98f, 0.55f, 0.20f);
                case ItemKind.MaoDoAmor: return new Color(0.98f, 0.50f, 0.75f);
                case ItemKind.Miado: return new Color(0.75f, 0.45f, 0.98f);
                case ItemKind.Cochilo: return new Color(0.45f, 0.55f, 0.95f);
                default: return new Color(0.75f, 0.80f, 0.85f);
            }
        }

        void DrawHud(float w, float h)
        {
            if (_player == null) return;
            // Painel esquerdo: posicao grande, volta e item com cor propria
            DrawRound(new Rect(14f, 12f, 308f, 112f), TealPanel);
            ShadowLabel(new Rect(30f, 16f, 130f, 52f), _player.Position + "º", _hudPos);
            GUI.Label(new Rect(118f, 34f, 70f, 30f), "de " + GridSize, _small);
            var lapPill = new Rect(196f, 24f, 110f, 36f);
            bool finalLap = _player.Lap >= TotalLaps;
            DrawRound(lapPill, finalLap ? Gold : new Color(0.16f, 0.38f, 0.46f, 0.95f));
            Color old = GUI.contentColor;
            GUI.contentColor = finalLap ? InkDark : Color.white;
            GUI.Label(lapPill, "Volta " + Mathf.Min(_player.Lap, TotalLaps) + "/" + TotalLaps,
                _smallCenter);
            GUI.contentColor = old;

            string item;
            Color dot;
            if (_player.ItemRoulette > 0f)
            {
                int dots = 1 + (int)(Time.time * 6f) % 3;
                item = "Item" + new string('.', dots);
                dot = Gold;
            }
            else if (_player.HeldItem != ItemKind.None)
            {
                item = ItemNames.Of(_player.HeldItem);
                dot = ItemColor(_player.HeldItem);
            }
            else { item = "Sem item"; dot = ItemColor(ItemKind.None); }
            DrawCircle(new Rect(30f, 82f, 22f, 22f), dot);
            GUI.Label(new Rect(62f, 76f, 240f, 34f), item, _label);

            // Painel direito: velocidade e cilindrada
            DrawRound(new Rect(w - 222f, 12f, 208f, 84f), TealPanel);
            int kmh = Mathf.RoundToInt(Mathf.Abs(_player.Speed) * 3.6f);
            ShadowLabel(new Rect(w - 206f, 16f, 180f, 46f), kmh + " km/h", _label);
            GUI.Label(new Rect(w - 206f, 56f, 180f, 28f),
                ((int)_difficulty) + "cc · "
                + (_player.Def != null ? _player.Def.Name : "-"), _small);

            // Banner de ultima volta (so desenho, 2.5s ao entrar nela)
            if (_player.Lap != _hudLastLap)
            {
                _hudLastLap = _player.Lap;
                if (_player.Lap == TotalLaps && _state == RaceState.Racing)
                    _finalLapBannerUntil = Time.time + 2.5f;
            }
            if (Time.time < _finalLapBannerUntil && _state == RaceState.Racing)
            {
                var banner = new Rect(w / 2f - 230f, h * 0.16f, 460f, 62f);
                DrawRound(banner, new Color(1f, 0.80f, 0.22f, 0.92f));
                Color oc = GUI.contentColor;
                GUI.contentColor = InkDark;
                GUI.Label(banner, "ÚLTIMA VOLTA!", _title);
                GUI.contentColor = oc;
            }

            if (_player.WrongWay)
            {
                float a = 0.72f + 0.28f * Mathf.Sin(Time.time * 10f);
                var banner = new Rect(w / 2f - 260f, h * 0.22f, 520f, 64f);
                DrawRound(banner, new Color(0.88f, 0.22f, 0.20f, a));
                ShadowLabel(banner, "SENTIDO ERRADO!", _title);
            }
        }

        // Linha de diagnostico (ligada nesta build): estado, relogio,
        // entrada e velocidade numa foto so. Sai quando o Willian
        // confirmar a corrida andando no aparelho.
        void DrawDebugLine(float w, float h)
        {
            if (_player == null) return;
            float aiThrottle = 0f;
            foreach (var pair in _ai) { aiThrottle = pair.Key.ThrottleInput; break; }
            string line = "DBG " + _state
                + " pausa=" + (_paused ? "S" : "N")
                + " ts=" + Time.timeScale.ToString("0.00")
                + " dt=" + _lastDt.ToString("0.000")
                + " acel=" + _player.ThrottleInput.ToString("0.00")
                + " dir=" + _player.SteerInput.ToString("0.00")
                + " vel=" + _player.Speed.ToString("0.0")
                + " trava=" + (_player.ControlsLocked ? "S" : "N")
                + " ia=" + aiThrottle.ToString("0.00")
                + " f=" + _frameCount;
            // Embaixo, no centro, logo acima dos botoes de toque: no topo
            // ela atropelava os paineis do HUD em telas 4:3 (w=960).
            float dbgY = PlayerInputReader.TouchRectGas(w, h).y - 38f;
            var rect = new Rect(w / 2f - 330f, dbgY, 660f, 30f);
            DrawRound(rect, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(rect, line, _smallCenter);
            if (!string.IsNullOrEmpty(_lastError))
            {
                var er = new Rect(w / 2f - 430f, dbgY - 34f, 860f, 30f);
                DrawRound(er, new Color(0.55f, 0.08f, 0.08f, 0.92f));
                GUI.Label(er, "ERRO " + _lastError, _smallCenter);
            }
        }

        void DrawTouchButton(Rect rect, string text, GUIStyle style, bool active)
        {
            DrawRound(new Rect(rect.x, rect.y + 4f, rect.width, rect.height),
                new Color(0f, 0.05f, 0.10f, 0.30f));
            DrawRound(rect, active
                ? new Color(1f, 0.80f, 0.22f, 0.92f)
                : new Color(0.06f, 0.24f, 0.32f, 0.52f));
            Color old = GUI.contentColor;
            GUI.contentColor = active ? InkDark : Color.white;
            GUI.Label(rect, text, style);
            GUI.contentColor = old;
        }

        void DrawTouchControls(float w, float h)
        {
            // So desenho: quem le os dedos e PlayerInputReader.PollTouch
            // (multitoque de verdade; RepeatButton nao sustenta dois botoes).
            DrawTouchButton(PlayerInputReader.TouchRectLeft(w, h), "◀", _big, PlayerInputReader.TouchLeft);
            DrawTouchButton(PlayerInputReader.TouchRectRight(w, h), "▶", _big, PlayerInputReader.TouchRight);
            DrawTouchButton(PlayerInputReader.TouchRectBrake(w, h), "FREIO", _button, PlayerInputReader.TouchBrake);
            DrawTouchButton(PlayerInputReader.TouchRectGas(w, h), "ACELERA", _button, PlayerInputReader.TouchGas);
            DrawTouchButton(PlayerInputReader.TouchRectItem(w, h), "ITEM", _button, PlayerInputReader.TouchItem);
            DrawTouchButton(PlayerInputReader.TouchRectPause(w, h), "II", _button, false);
        }

        void DrawResults(float w, float h)
        {
            DrawSolid(new Rect(0f, 0f, w, h), new Color(0.03f, 0.10f, 0.16f, 0.45f));
            float pw = Mathf.Min(640f, w - 40f);
            float ph = Mathf.Min(580f, h - 36f);
            float x = (w - pw) / 2f, y = (h - ph) / 2f;
            DrawRound(new Rect(x, y + 6f, pw, ph), new Color(0f, 0.05f, 0.10f, 0.40f));
            DrawRound(new Rect(x, y, pw, ph), TealDark);
            DrawRound(new Rect(x, y, pw, 8f), Gold);
            ShadowLabel(new Rect(x, y + 14f, pw, 56f), "Resultado", _title);
            string praise = _player != null && _player.Position == 1
                ? "Campeão da família!"
                : _player != null && _player.Position <= 3
                    ? "Pódio! A família comemora"
                    : "Boa corrida! O quintal agradece";
            GUI.Label(new Rect(x, y + 72f, pw, 30f), praise, _subtitle);

            var standings = Standings();
            float rowY = y + 114f;
            float rowH = Mathf.Max(20f, Mathf.Min(42f, (ph - 114f - 96f) / GridSize));
            var medalColors = MedalColors; // estatico, idem
            for (int i = 0; i < standings.Count; i++)
            {
                var k = standings[i];
                if (k == null) continue;
                var row = new Rect(x + 28f, rowY + i * rowH, pw - 56f, rowH - 6f);
                if (k.IsPlayer)
                    DrawRound(row, new Color(1f, 0.80f, 0.22f, 0.30f));
                else if (i % 2 == 0)
                    DrawRound(row, new Color(1f, 1f, 1f, 0.07f));
                // Medalha (1o-3o) ou numero cinza, barra na cor do kart
                float d = Mathf.Min(34f, row.height - 4f);
                var medal = new Rect(row.x + 8f, row.center.y - d * 0.5f, d, d);
                DrawCircle(medal, i < 3 ? medalColors[i]
                    : new Color(0.35f, 0.45f, 0.52f));
                Color old = GUI.contentColor;
                GUI.contentColor = InkDark;
                GUI.Label(medal, (i + 1).ToString(), _badge);
                GUI.contentColor = old;
                DrawSolid(new Rect(row.x + 52f, row.y + 6f, 7f, row.height - 12f),
                    k.Def != null ? k.Def.KartColor : Color.gray);
                GUI.Label(new Rect(row.x + 70f, row.y, row.width - 240f, row.height),
                    (k.Def != null ? k.Def.Name : "-")
                    + (k.IsPlayer ? "  (você)" : ""), _rowName);
                string time = k.Finished ? FormatTime(k.FinishTime) : "correndo...";
                GUI.Label(new Rect(row.xMax - 168f, row.y, 152f, row.height),
                    time, _rowTime);
            }

            float btnY = y + ph - 78f;
            float btnW = (pw - 72f) * 0.5f;
            if (PillButton(new Rect(x + 28f, btnY, btnW, 56f),
                "Correr de novo", GoGreen, Color.white, _button)) StartRace();
            if (PillButton(new Rect(x + pw - 28f - btnW, btnY, btnW, 56f),
                "Menu", new Color(0.16f, 0.38f, 0.46f, 0.95f), Color.white, _button))
            {
                GameAudio.PlayUiBack();
                GameAudio.StopEngine();
                GameAudio.StartMenuMusic();
                _state = RaceState.Menu;
                ResetRace();
            }
        }

        void DrawPause(float w, float h)
        {
            DrawSolid(new Rect(0f, 0f, w, h), new Color(0.03f, 0.10f, 0.16f, 0.55f));
            float pw = Mathf.Min(440f, w - 40f);
            float ph = 430f;
            float x = (w - pw) / 2f, y = (h - ph) / 2f;
            DrawRound(new Rect(x, y + 6f, pw, ph), new Color(0f, 0.05f, 0.10f, 0.40f));
            DrawRound(new Rect(x, y, pw, ph), TealDark);
            DrawRound(new Rect(x, y, pw, 8f), Gold);
            ShadowLabel(new Rect(x, y + 18f, pw, 58f), "Pausado", _title);
            if (_player != null)
                GUI.Label(new Rect(x, y + 80f, pw, 30f),
                    (_player.Def != null ? _player.Def.Name : "-")
                    + " · " + _player.Position + "º de " + GridSize
                    + " · Volta " + Mathf.Min(_player.Lap, TotalLaps) + "/" + TotalLaps
                    + " · " + ((int)_difficulty) + "cc", _subtitle);
            float bw = pw - 72f;
            if (PillButton(new Rect(x + 36f, y + 132f, bw, 58f),
                "Continuar", GoGreen, Color.white, _button))
            {
                SetPaused(false);
            }
            if (PillButton(new Rect(x + 36f, y + 206f, bw, 58f),
                "Menu", new Color(0.16f, 0.38f, 0.46f, 0.95f), Color.white, _button))
            {
                SetPaused(false);
                GameAudio.PlayUiBack();
                GameAudio.StopEngine();
                GameAudio.StartMenuMusic();
                _state = RaceState.Menu;
                ResetRace();
            }
            if (PillButton(new Rect(x + 36f, y + 280f, bw, 58f),
                GameAudio.Muted ? "Som: desligado" : "Som: ligado",
                new Color(0.16f, 0.38f, 0.46f, 0.95f), Color.white, _button))
                GameAudio.ToggleMuted();
            GUI.Label(new Rect(x, y + ph - 44f, pw, 28f),
                "Esc / P / botão II para continuar", _smallCenter);
        }

        static string FormatTime(float t)
        {
            // Decimos inteiros: 119,96s formatava "1:60.0" (o "00.0"
            // arredondava 59,96 para 60,0) e o separador decimal dependia
            // da cultura do aparelho (virgula no pt-BR).
            int tenths = Mathf.Max(0, Mathf.RoundToInt(t * 10f));
            int m = tenths / 600;
            int s = (tenths / 10) % 60;
            return m + ":" + s.ToString("00") + "." + (tenths % 10);
        }
    }
}
