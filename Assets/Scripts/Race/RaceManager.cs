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
        GUIStyle _titleInk, _subtitleInk, _hudSpeed, _banner;
        GUIStyle _countNum, _goText, _touchArrow, _chip, _diffSub, _dbg;
        GUIStyle _rowWinner;
        Texture2D _whiteTex, _roundTex, _circleTex, _gradientTex;
        int _hudLastLap = 1;          // so desenho: banner de volta
        float _finalLapBannerUntil;   // so desenho (Time.time)
        string _lapBannerText = "";   // so desenho: "VOLTA 2"/"ULTIMA VOLTA!"
        int _hudPrevPos = 1;          // so desenho: chip de posicao
        int _hudPosDelta;             // so desenho: + ganhou / - perdeu
        float _hudPosChipUntil;       // so desenho (realtime)
        ItemKind _hudPrevItem = ItemKind.None; // so desenho: pop do item
        float _hudItemPopUntil;       // so desenho (realtime)
        // Pass 4 (so desenho): transicao entre telas, selecao de
        // piloto, entrada do aviso de sentido errado e do resultado.
        // Relogio realtime: pausa/timeScale nunca congelam a animacao
        // nem a contagem/fisica (o veu nao tem botao, nao bloqueia).
        RaceState _uiPrevState = RaceState.Menu;
        bool _uiStateInit;
        float _uiTransStart = -10f;   // realtime
        float _uiTransDur = 0.35f;
        float _uiTransAlpha = 0.55f;
        int _uiPrevPilot = -1;
        float _uiPilotChangeAt = -10f; // realtime: barras do selecionado
        bool _hudWrongWayShown;
        float _hudWrongWaySince = -10f; // realtime
        float _resultsShownAt = -10f;   // realtime: fileiras/confete
        // Apelidos da familia: progresso do frame anterior por slot, para
        // detectar o instante em que dois karts se cruzam (ver abaixo).
        readonly float[] _prevProgress = new float[GridSize];
        bool _progressInit;
        // Diagnostico na tela (build #4: corrida comecava mas nenhum
        // kart acelerava). Linha pequena no topo durante a corrida;
        // qualquer excecao capturada aparece nela para foto do Willian.
        string _lastError = "";
        // Toque manual nos menus (build #9: tocar em CORRER selecionava
        // a Eduarda, o cartao logo acima — o hit-test do IMGUI com
        // GUI.matrix escalada + teto de resolucao deslocava o toque na
        // vertical no Android). Agora quem testa o dedo e o Update,
        // com os MESMOS retangulos logicos que o OnGUI desenhou no
        // frame anterior e conversao por fracao da tela: desenho e
        // toque nao tem como divergir. GUI.Button saiu dos menus.
        enum TapAction { None, Pilot, Difficulty, Sound, Start,
            Resume, ToMenu }
        struct TapTarget { public Rect Rect; public TapAction Action;
            public int Arg; }
        readonly List<TapTarget> _tapTargets = new List<TapTarget>();
        float _tapW, _tapH; // tamanho logico do ultimo desenho
        Vector2 _pointerLogical = new Vector2(-9999f, -9999f);
        bool _pointerDown;
        // Build #10: o polling manual (Input.GetTouch no Update) nao
        // registrou toque nenhum no Android do Willian, embora na
        // #9 os toques chegassem pelo IMGUI (deslocados pelo teto
        // de resolucao, ja removido). Agora sao TRES caminhos
        // redundantes para o mesmo alvo, com deduplicacao: dedo
        // manual, mouse (emulado pelo toque) e GUI.Button
        // invisivel do IMGUI. Qualquer um que funcione no aparelho
        // acerta; os outros sao ignorados pela janela de dedupe.
        TapAction _lastTapAction = TapAction.None;
        int _lastTapArg = -1;
        float _lastTapAt = -10f; // realtime
        string _lastTapInfo = "-"; // diagnostico na tela
        readonly HashSet<int> _activeFingers = new HashSet<int>();
        readonly Dictionary<int, Vector2> _fingerStart =
            new Dictionary<int, Vector2>();
        readonly Dictionary<int, float> _fingerStartAt =
            new Dictionary<int, float>();
        readonly HashSet<int> _fingerFired = new HashSet<int>();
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
                try
                {
                    // Recria o visual com o piloto certo.
                    for (int c = kart.transform.childCount - 1; c >= 0; c--)
                        Destroy(kart.transform.GetChild(c).gameObject);
                    kart.Init(Roster.All[order[i]], _track, i == 0);
                    kart.name = "Kart_" + kart.Def.Name;
                }
                catch (System.Exception e)
                {
                    // Visual de um piloto falhando nao pode impedir a
                    // corrida: mantem o kart jogavel com o def certo.
                    NoteError("visual", e);
                    kart.Def = Roster.All[order[i]];
                    kart.IsPlayer = i == 0;
                }
                if (i == 0) _player = kart;
                else _ai[kart] = new AiDriver(kart, _track, _gridRng.Next(1, 1000000));
            }
            _camera.Target = _player;
        }

        void ResetRace()
        {
            // Cada etapa isolada: nenhuma falha de montagem pode deixar
            // o CORRER sem efeito (build #9 nao entrava na corrida).
            try { AssignPilots(); }
            catch (System.Exception e) { NoteError("grade", e); }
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
            try { _items.Reset(); }
            catch (System.Exception e) { NoteError("itens-reset", e); }
            try { UpdatePositions(); }
            catch (System.Exception e) { NoteError("posicoes", e); }
            try { _camera.Snap(); }
            catch (System.Exception e) { NoteError("camera", e); }
            _paused = false;
            // Audio tambem sai da pausa: sair pela pausa para o menu
            // deixava motor/musica abafados na corrida seguinte.
            try { GameAudio.SetPaused(false); } catch { }
            _lastErrorLogTime = -10f;
            _goTimer = 0f;
            // Nada da corrida anterior vaza para o menu/proxima corrida:
            // musica de ultima volta (um semitom acima) tocava no menu se
            // o jogador saisse pela pausa na ultima volta, e o banner/
            // avisos de volta e posicao herdavam o estado velho.
            try { GameAudio.SetFinalLapMusic(false); } catch { }
            _hudLastLap = 1;
            _finalLapBannerUntil = 0f;
            _lapBannerText = "";
            _hudPrevPos = 1;
            _hudPosDelta = 0;
            _hudPosChipUntil = 0f;
            _hudPrevItem = ItemKind.None;
            _hudItemPopUntil = 0f;
            _prevLap = 1;
            _prevPosition = 1;
            _progressInit = false;
            Time.timeScale = 1f;
            PlayerInputReader.ClearTouch();
        }

        void StartRace()
        {
            _lastError = "";
            try { ResetRace(); }
            catch (System.Exception e) { NoteError("largada", e); }
            // Largada nunca nasce pausada nem com o tempo congelado,
            // venha o jogador do menu, do resultado ou da pausa. O
            // estado muda SEMPRE: mesmo se a montagem falhou, o
            // jogador entra na contagem e o erro aparece na tela.
            _paused = false;
            Time.timeScale = 1f;
            _state = RaceState.Countdown;
            _countdown = 3.6f;
            _lastCountdown = 99;
            _prevLap = 1;
            _prevPosition = 1;
            _tapTargets.Clear();
            try
            {
                GameAudio.PlayUiConfirm();
                GameAudio.StopMusic();
                GameAudio.StartEngine();
            }
            catch (System.Exception e) { NoteError("audio-largada", e); }
        }

        // Converte posicao de tela (origem embaixo) para o espaco
        // logico do HUD por FRACAO da tela: imune a escala do
        // GUI.matrix e a teto de resolucao de renderizacao.
        Vector2 ScreenToLogical(Vector2 screenPos)
        {
            float w = _tapW > 0f ? _tapW : PlayerInputReader.HudWidth();
            float h = _tapH > 0f ? _tapH : PlayerInputReader.HudHeight();
            float fx = Screen.width > 0 ? screenPos.x / Screen.width : 0f;
            float fy = Screen.height > 0 ? screenPos.y / Screen.height : 0f;
            return new Vector2(fx * w, (1f - fy) * h);
        }

        void RegisterTap(Rect rect, TapAction action, int arg)
        {
            _tapTargets.Add(new TapTarget
                { Rect = rect, Action = action, Arg = arg });
        }

        // Dispara uma acao de toque com deduplicacao: o mesmo toque
        // chega por ate tres caminhos (dedo manual no Began, mouse
        // emulado, GUI.Button no soltar). Mesma acao+argumento em
        // menos de 1s = mesmo toque, ignora (sem isso o Som
        // ligava/desligava de volta ao segurar o dedo).
        void FireTap(TapAction action, int arg, string source)
        {
            float now = Time.realtimeSinceStartup;
            if (action == _lastTapAction && arg == _lastTapArg
                && now - _lastTapAt < 1.0f) return;
            _lastTapAction = action;
            _lastTapArg = arg;
            _lastTapAt = now;
            _lastTapInfo = action + "/" + arg + " via " + source;
            try { DoTapAction(new TapTarget
                { Action = action, Arg = arg }); }
            catch (System.Exception e) { NoteError("toque-menu", e); }
        }

        void HitTestTap(Vector2 logical, string source)
        {
            if (_tapTargets.Count == 0) return;
            // Ultimo desenhado = por cima: testa de tras para frente.
            for (int i = _tapTargets.Count - 1; i >= 0; i--)
            {
                var target = _tapTargets[i];
                if (!target.Rect.Contains(logical)) continue;
                FireTap(target.Action, target.Arg, source);
                return;
            }
            _lastTapInfo = "fora (" + logical.x.ToString("0")
                + "," + logical.y.ToString("0") + ") via " + source;
        }

        // Chamado no Update. Nao depende so do TouchPhase.Began
        // (build #10: toque morto no aparelho): dispara no Began,
        // no primeiro avistamento do dedo em qualquer fase, ao
        // soltar dentro do alvo se nada disparou, e pelo mouse
        // emulado sempre (nao so com touchCount==0).
        void PollMenuTaps()
        {
            _pointerDown = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 p = ScreenToLogical(t.position);
                _pointerLogical = p;
                bool ended = t.phase == TouchPhase.Ended
                    || t.phase == TouchPhase.Canceled;
                if (!ended) _pointerDown = true;
                if (!_activeFingers.Contains(t.fingerId))
                {
                    _activeFingers.Add(t.fingerId);
                    _fingerStart[t.fingerId] = p;
                    _fingerStartAt[t.fingerId] =
                        Time.realtimeSinceStartup;
                    if (!ended)
                    {
                        _fingerFired.Add(t.fingerId);
                        HitTestTap(p, "dedo");
                    }
                }
                if (ended)
                {
                    // Began perdido entre frames (fps baixo): toque
                    // curto que comecou e soltou no mesmo lugar vale.
                    if (!_fingerFired.Contains(t.fingerId)
                        && t.phase == TouchPhase.Ended
                        && _fingerStartAt.TryGetValue(t.fingerId,
                            out float startedAt)
                        && Time.realtimeSinceStartup - startedAt < 0.7f)
                        HitTestTap(p, "soltou");
                    _activeFingers.Remove(t.fingerId);
                    _fingerStart.Remove(t.fingerId);
                    _fingerStartAt.Remove(t.fingerId);
                    _fingerFired.Remove(t.fingerId);
                }
            }
            // Mouse sempre (editor/PC e emulacao do toque no
            // Android): se Input.GetTouch nao entregar nada no
            // aparelho, o mouse emulado ainda acerta o alvo.
            if (Input.GetMouseButton(0))
            {
                _pointerLogical = ScreenToLogical(Input.mousePosition);
                _pointerDown = true;
            }
            if (Input.GetMouseButtonDown(0))
                HitTestTap(ScreenToLogical(Input.mousePosition),
                    "mouse");
            // Teclado/controle tambem largam: Enter/Espaco/A no menu
            // ou resultado, sem depender de toque nenhum.
            if ((_state == RaceState.Menu || _state == RaceState.Finished)
                && !_paused
                && (Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.JoystickButton0)))
            {
                _lastTapInfo = "Start via tecla";
                StartRace();
            }
        }

        void DoTapAction(TapTarget target)
        {
            switch (target.Action)
            {
                case TapAction.Pilot:
                    _selectedPilot = target.Arg;
                    GameAudio.PlayUiMove();
                    break;
                case TapAction.Difficulty:
                    _difficulty = DiffOptions[target.Arg];
                    GameAudio.PlayUiMove();
                    break;
                case TapAction.Sound:
                    GameAudio.ToggleMuted();
                    break;
                case TapAction.Start:
                    StartRace();
                    break;
                case TapAction.Resume:
                    SetPaused(false);
                    break;
                case TapAction.ToMenu:
                    SetPaused(false);
                    GameAudio.PlayUiBack();
                    GameAudio.StopEngine();
                    GameAudio.StartMenuMusic();
                    _state = RaceState.Menu;
                    _tapTargets.Clear();
                    ResetRace();
                    break;
            }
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
            // Menus respondem ao dedo aqui, nao no IMGUI (ver
            // _tapTargets). Antes da pausa retornar: o menu de pausa
            // precisa do toque com o jogo pausado.
            try { PollMenuTaps(); }
            catch (System.Exception e) { NoteError("toque-menu", e); }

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

        // Paleta unica da apresentacao (pass 3): creme quente + teal
        // fundo + dourado, sem cor pura brigando com o cenario fofo.
        // Texto sobre creme = InkDark/TealInk; sobre teal = CreamText.
        static readonly Color InkDark = new Color(0.09f, 0.15f, 0.21f);
        static readonly Color CreamCard = new Color(1f, 0.98f, 0.92f, 0.97f);
        static readonly Color CreamSelected = new Color(1f, 0.95f, 0.80f, 0.99f);
        static readonly Color CreamText = new Color(1f, 0.98f, 0.92f);
        static readonly Color Gold = new Color(1f, 0.79f, 0.24f);
        static readonly Color GoldDeep = new Color(0.92f, 0.62f, 0.16f);
        static readonly Color TealPanel = new Color(0.05f, 0.23f, 0.31f, 0.84f);
        static readonly Color TealDark = new Color(0.04f, 0.17f, 0.24f, 0.90f);
        static readonly Color TealMid = new Color(0.13f, 0.36f, 0.44f, 0.95f);
        static readonly Color TealInk = new Color(0.07f, 0.30f, 0.38f);
        static readonly Color GoGreen = new Color(0.20f, 0.72f, 0.34f);
        static readonly Color CoralRed = new Color(0.86f, 0.26f, 0.22f);
        static readonly Color SkyText = new Color(0.82f, 0.93f, 0.98f);
        static readonly Color ShadowInk = new Color(0.02f, 0.07f, 0.12f, 0.42f);
        static readonly Color PanelEdge = new Color(1f, 0.98f, 0.92f, 0.32f);
        static readonly Color BarTrack = new Color(0.84f, 0.86f, 0.87f);
        static readonly string[] AttrLabels = { "VEL", "ACE", "DIR", "PESO" };
        static readonly string[] DiffLabels = { "passeio", "família", "turbo" };
        static readonly ItemKind[] RouletteKinds =
        {
            ItemKind.AguinhaAzul, ItemKind.Sache, ItemKind.AguinhaPlanta,
            ItemKind.Miado, ItemKind.MaoDoAmor, ItemKind.Cochilo,
        };
        static readonly Difficulty[] DiffOptions =
            { Difficulty.Cc50, Difficulty.Cc100, Difficulty.Cc150 };
        static readonly Color[] MedalColors =
        {
            Gold, new Color(0.85f, 0.88f, 0.92f), new Color(0.92f, 0.62f, 0.36f),
        };
        static readonly Color[] ConfettiColors =
        {
            Gold, GoGreen, CoralRed, new Color(0.30f, 0.62f, 0.92f),
            new Color(0.96f, 0.55f, 0.72f), TealMid,
        };

        void EnsureStyles()
        {
            if (_title != null) return;
            _whiteTex = SolidTex(Color.white);
            _roundTex = RoundedTex(64, 14);
            _circleTex = CircleTex(64);
            _gradientTex = GradientTex();
            _title = Style(48, true, TextAnchor.MiddleCenter, CreamText);
            _subtitle = Style(19, false, TextAnchor.MiddleCenter, SkyText);
            _big = Style(84, true, TextAnchor.MiddleCenter, Color.white);
            _label = Style(24, true, TextAnchor.MiddleLeft, Color.white);
            _small = Style(17, false, TextAnchor.MiddleLeft, Color.white);
            _smallCenter = Style(17, false, TextAnchor.MiddleCenter, Color.white);
            _button = Style(21, true, TextAnchor.MiddleCenter, Color.white);
            _startBtn = Style(30, true, TextAnchor.MiddleCenter, Color.white);
            _cardName = Style(25, true, TextAnchor.MiddleLeft, Color.white);
            _cardTrait = Style(13, false, TextAnchor.MiddleLeft, new Color(0.30f, 0.36f, 0.42f));
            _attr = Style(13, true, TextAnchor.MiddleLeft, TealInk);
            _attrVal = Style(13, true, TextAnchor.MiddleRight, InkDark);
            _badge = Style(13, true, TextAnchor.MiddleCenter, Color.white); // tingido no uso
            _rowName = Style(23, true, TextAnchor.MiddleLeft, InkDark);
            _rowTime = Style(22, false, TextAnchor.MiddleRight, TealInk);
            _hudPos = Style(44, true, TextAnchor.MiddleLeft, CreamText);
            _titleInk = Style(44, true, TextAnchor.MiddleCenter, InkDark);
            _subtitleInk = Style(19, false, TextAnchor.MiddleCenter, TealInk);
            _hudSpeed = Style(38, true, TextAnchor.MiddleLeft, CreamText);
            // Estilos brancos abaixo sao tingidos via GUI.contentColor.
            _banner = Style(42, true, TextAnchor.MiddleCenter, Color.white);
            _countNum = Style(92, true, TextAnchor.MiddleCenter, Color.white);
            _goText = Style(80, true, TextAnchor.MiddleCenter, Color.white);
            _touchArrow = Style(56, true, TextAnchor.MiddleCenter, Color.white);
            _chip = Style(20, true, TextAnchor.MiddleCenter, Color.white);
            _diffSub = Style(13, false, TextAnchor.MiddleCenter, Color.white);
            _dbg = Style(14, false, TextAnchor.MiddleCenter, Color.white);
            _rowWinner = Style(27, true, TextAnchor.MiddleLeft, InkDark);
            _invisible = new GUIStyle();
        }

        static GUIStyle Style(int size, bool bold, TextAnchor anchor, Color color)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = anchor,
                wordWrap = false, // rotulo curto nunca quebra p/ 2a linha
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
                tex.SetPixel(0, y, new Color(0.04f, 0.19f, 0.27f,
                    Mathf.Lerp(0.46f, 0.88f, t)));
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

        // Texto grande com contorno: legivel sobre ceu/grama claros do
        // diorama (contagem, VAI!, banners, titulo).
        void OutlineLabel(Rect rect, string text, GUIStyle style, Color face)
        {
            Color old = GUI.contentColor;
            GUI.contentColor = new Color(ShadowInk.r, ShadowInk.g,
                ShadowInk.b, 0.85f * face.a);
            GUI.Label(new Rect(rect.x - 2f, rect.y, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x + 2f, rect.y, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x, rect.y - 2f, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x, rect.y + 3f, rect.width, rect.height), text, style);
            GUI.contentColor = face;
            GUI.Label(rect, text, style);
            GUI.contentColor = old;
        }

        // Painel-placa do diorama: sombra macia + corpo + fio de luz
        // creme no topo (brinquedo de madeira pintada).
        void DrawPanel(Rect rect, Color fill)
        {
            DrawRound(new Rect(rect.x, rect.y + 5f, rect.width, rect.height),
                ShadowInk);
            DrawRound(rect, fill);
            DrawRound(new Rect(rect.x + 12f, rect.y + 3f,
                Mathf.Max(0f, rect.width - 24f), 3f), PanelEdge);
        }

        // Rotulo escalado em torno do centro (pop da contagem/VAI!):
        // compoe sobre a matriz do HUD e restaura em seguida.
        void ScaledLabel(Vector2 center, float w, float h, string text,
            GUIStyle style, float scale, Color face)
        {
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(
                new Vector3(center.x, center.y, 0f),
                Quaternion.identity, Vector3.one * scale);
            OutlineLabel(new Rect(-w * 0.5f, -h * 0.5f, w, h),
                text, style, face);
            GUI.matrix = old;
        }

        // Veu teal no topo/base da corrida: HUD e botoes de toque leem
        // sobre qualquer cenario claro, sem caixa dura atras de tudo.
        void DrawShade(float w, float h, bool top)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.42f);
            if (top)
                GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, w, 168f),
                    _gradientTex, new Rect(0f, 0f, 1f, 1f));
            else
                GUI.DrawTextureWithTexCoords(
                    new Rect(0f, h - 168f, w, 168f),
                    _gradientTex, new Rect(0f, 1f, 1f, -1f));
            GUI.color = old;
        }

        // --- Pass 4: ajudantes de desenho (sem alocacao por frame) ---
        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        // Pop com leve overshoot (chip de posicao, banner): passa de
        // 1 no meio e assenta em 1, sem depender de fonte/glifo.
        static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            float u = t - 1f;
            return 1f + 2.2f * u * u * u + 1.2f * u * u;
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // Faixa xadrez de bandeira (2 fileiras), deslizando devagar.
        // So quadradinhos DrawSolid: nenhum glifo novo entra na tela.
        void DrawCheckerStrip(Rect rect, float cell, float alpha)
        {
            if (rect.width <= 0f || cell <= 0f) return;
            float off = (Time.realtimeSinceStartup * 14f) % (cell * 2f);
            int n = Mathf.CeilToInt(rect.width / cell) + 2;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < n; i++)
                {
                    float x = rect.x - off + i * cell;
                    float x0 = Mathf.Max(x, rect.x);
                    float x1 = Mathf.Min(x + cell, rect.xMax);
                    if (x1 <= x0) continue;
                    bool dark = ((i + row) & 1) == 0;
                    DrawSolid(new Rect(x0, rect.y + row * rect.height * 0.5f,
                        x1 - x0, rect.height * 0.5f),
                        dark ? WithAlpha(InkDark, alpha)
                            : WithAlpha(CreamText, alpha));
                }
        }

        // Triangulo em degraus de pixel: a fonte padrao do aparelho
        // pode nao ter os glifos de seta (caixa vazia no Android), e
        // nao ha fallback configurado; desenhado, sempre aparece.
        void DrawTriangle(Rect rect, bool up, Color color)
        {
            const int steps = 5;
            float sh = rect.height / steps;
            for (int i = 0; i < steps; i++)
            {
                float frac = (i + 1f) / steps; // 0.2 .. 1
                float wdt = rect.width * frac;
                float y = up ? rect.yMax - (i + 1) * sh
                    : rect.y + i * sh;
                DrawSolid(new Rect(rect.center.x - wdt * 0.5f, y,
                    wdt, sh + 0.5f), color);
            }
        }

        // Seta lateral em degraus (botoes de direcao): mesmo motivo
        // do DrawTriangle — glifo de seta pode faltar na fonte.
        void DrawTriangleSide(Rect rect, bool right, Color color)
        {
            const int steps = 5;
            float sw = rect.width / steps;
            for (int i = 0; i < steps; i++)
            {
                float frac = (i + 1f) / steps;
                float hgt = rect.height * frac;
                float x = right ? rect.xMax - (i + 1) * sw
                    : rect.x + i * sw;
                DrawSolid(new Rect(x, rect.center.y - hgt * 0.5f,
                    sw + 0.5f, hgt), color);
            }
        }

        // Brilho varrendo um retangulo (titulo, item, vencedor):
        // barrinhas verticais com queda de alfa, recortadas na mao
        // no retangulo (sem BeginGroup/matriz, sem vazar p/ fora).
        // phase 0..1 atravessa; fora disso nao desenha nada.
        void DrawShine(Rect clip, float phase, float maxAlpha)
        {
            if (phase < 0f || phase > 1f || clip.width <= 0f) return;
            float cx = Mathf.Lerp(clip.x - 24f, clip.xMax + 24f, phase);
            float fade = Mathf.Sin(phase * Mathf.PI);
            for (int i = -3; i <= 3; i++)
            {
                float bx = cx + i * 7f - 3.5f;
                float x0 = Mathf.Max(bx, clip.x + 2f);
                float x1 = Mathf.Min(bx + 7f, clip.xMax - 2f);
                if (x1 <= x0) continue;
                float a = maxAlpha * fade * (1f - Mathf.Abs(i) / 4f);
                DrawSolid(new Rect(x0, clip.y + 2f, x1 - x0,
                    Mathf.Max(0f, clip.height - 4f)),
                    new Color(1f, 1f, 1f, a));
            }
        }

        // Fase periodica do brilho: varre em sweepSec e descansa o
        // resto do periodo (retorna >1 no descanso = nao desenha).
        static float ShinePhase(float period, float sweepSec, float offset)
        {
            float t = (Time.realtimeSinceStartup + offset) % period;
            return t / sweepSec;
        }

        // Veu de transicao entre telas (menu -> contagem -> corrida
        // -> resultado -> menu): alfa caindo em <=0.35s de relogio
        // realtime + filete dourado deslizando na base. Desenhado
        // por cima SEM nenhum controle IMGUI: botoes/toque seguem
        // valendo durante o veu e nenhum relogio de corrida muda.
        void DrawTransition(float w, float h)
        {
            float t = (Time.realtimeSinceStartup - _uiTransStart)
                / _uiTransDur;
            if (t >= 1f) return;
            float e = EaseOut(t);
            DrawSolid(new Rect(0f, 0f, w, h),
                WithAlpha(TealDark, _uiTransAlpha * (1f - e)));
            DrawSolid(new Rect(0f, h - 5f, w * e, 5f),
                WithAlpha(Gold, 0.85f * (1f - e)));
        }

        bool Hovering(Rect rect)
        {
            return rect.Contains(_pointerLogical);
        }

        // Botao pilula: sombra + fundo arredondado + texto; o toque e
        // registrado como alvo manual (PollMenuTaps no Update), nunca
        // GUI.Button (hit-test do IMGUI deslocava no Android).
        void PillButton(Rect rect, string text, Color bg, Color fg,
            GUIStyle style, TapAction action, int arg = 0)
        {
            RegisterTap(rect, action, arg);
            bool hover = Hovering(rect);
            bool pressed = hover && _pointerDown;
            Rect r = pressed
                ? new Rect(rect.x, rect.y + 2f, rect.width, rect.height)
                : hover
                    ? new Rect(rect.x, rect.y - 2f, rect.width, rect.height)
                    : rect;
            DrawRound(new Rect(r.x, r.y + (pressed ? 2f : 4f),
                r.width, r.height), ShadowInk);
            float k = pressed ? 0.86f : hover ? 1.12f : 1f;
            Color face = new Color(Mathf.Min(1f, bg.r * k),
                Mathf.Min(1f, bg.g * k), Mathf.Min(1f, bg.b * k), bg.a);
            DrawRound(r, face);
            Color old = GUI.contentColor;
            GUI.contentColor = fg;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
            // Caminho redundante IMGUI (build #9 provou que o toque
            // chega por aqui no aparelho; o deslocamento era o teto
            // de resolucao, removido). Dedupe no FireTap impede
            // disparar duas vezes com o caminho manual.
            if (GUI.Button(rect, "", _invisible))
                FireTap(action, arg, "imgui");
        }

        void OnGUI()
        {
            if (!_initialized) return;
            EnsureStyles();
            float scale = PlayerInputReader.HudScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            _tapW = w; _tapH = h;
            // Alvos de toque sao os desenhados NESTE frame; o Update
            // testa o dedo contra eles. Limpar so no Repaint para nao
            // apagar entre eventos do IMGUI no mesmo frame.
            if (Event.current.type == EventType.Repaint)
                _tapTargets.Clear();

            // Transicao (so desenho): qualquer troca de tela dispara
            // o veu; entrar em Racing e mais leve/curto para nao
            // esconder o disco do VAI!. A selecao de piloto mora no
            // proprio menu e anima nos cartoes, sem veu.
            if (!_uiStateInit)
            {
                _uiStateInit = true;
                _uiPrevState = _state;
                _uiTransStart = Time.realtimeSinceStartup;
            }
            else if (_state != _uiPrevState)
            {
                _uiPrevState = _state;
                _uiTransStart = Time.realtimeSinceStartup;
                bool racing = _state == RaceState.Racing;
                _uiTransDur = racing ? 0.25f : 0.35f;
                _uiTransAlpha = racing ? 0.26f : 0.55f;
                if (_state == RaceState.Finished)
                    _resultsShownAt = _uiTransStart;
            }

            if (_state == RaceState.Menu)
            {
                DrawMenu(w, h);
                DrawErrorBar(w, h);
                DrawTouchDebug(w, h);
            }
            else
            {
                if (_state != RaceState.Finished)
                {
                    DrawShade(w, h, true);
                    DrawShade(w, h, false);
                }
                DrawHud(w, h);
                DrawDebugLine(w, h);
                if (_state == RaceState.Countdown)
                {
                    // Placa redonda creme com aro dourado: o numero
                    // nasce grande (pop) e assenta a cada segundo.
                    Vector4 si = PlayerInputReader.SafeInsets();
                    float cx = w / 2f + (si.x - si.z) * 0.5f;
                    float cy = h * 0.34f + si.y * 0.5f;
                    float x = Mathf.Max(0f, _countdown - 0.6f); // 3..0
                    int n = Mathf.Clamp(Mathf.CeilToInt(x), 1, 3);
                    float phase = x - n + 1f; // 1 no nascimento, 0 no fim
                    float pop = 1f + 0.34f * phase * phase * phase;
                    float d = 168f * (1f + 0.08f * phase * phase);
                    DrawCircle(new Rect(cx - d * 0.5f, cy - d * 0.5f + 6f, d, d),
                        ShadowInk);
                    DrawCircle(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), Gold);
                    float inner = d - 16f;
                    DrawCircle(new Rect(cx - inner * 0.5f, cy - inner * 0.5f,
                        inner, inner), CreamCard);
                    ScaledLabel(new Vector2(cx, cy), 150f, 120f,
                        n.ToString(), _countNum, pop, InkDark);
                    // Tres pontinhos: quantos numeros ainda faltam.
                    for (int i = 0; i < 3; i++)
                    {
                        float dx = cx + (i - 1) * 34f;
                        DrawCircle(new Rect(dx - 8f, cy + d * 0.5f + 16f, 16f, 16f),
                            i < n ? Gold : new Color(1f, 0.98f, 0.92f, 0.35f));
                    }
                }
                else if (_state == RaceState.Racing && _goTimer > 0f)
                {
                    // VAI! verde com aro creme, pop de saida e fade no fim.
                    Vector4 si = PlayerInputReader.SafeInsets();
                    float cx = w / 2f + (si.x - si.z) * 0.5f;
                    float cy = h * 0.34f + si.y * 0.5f;
                    float t = Mathf.Clamp01(_goTimer / 0.7f);
                    float alpha = Mathf.Clamp01(_goTimer / 0.18f);
                    float d = 216f * (1f + 0.10f * t * t);
                    DrawCircle(new Rect(cx - d * 0.5f, cy - d * 0.5f + 6f, d, d),
                        new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b,
                            ShadowInk.a * alpha));
                    Color ring = CreamCard; ring.a = alpha;
                    DrawCircle(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), ring);
                    float inner = d - 16f;
                    Color face = GoGreen; face.a = 0.96f * alpha;
                    DrawCircle(new Rect(cx - inner * 0.5f, cy - inner * 0.5f,
                        inner, inner), face);
                    Color txt = CreamText; txt.a = alpha;
                    ScaledLabel(new Vector2(cx, cy), 240f, 120f, "VAI!",
                        _goText, 1f + 0.42f * t * t, txt);
                }
                if ((_state == RaceState.Racing || _state == RaceState.Countdown)
                    && Input.touchSupported && !_paused)
                    DrawTouchControls(w, h);
                if (_state == RaceState.Finished) DrawResults(w, h);
                if (_paused) DrawPause(w, h);
            }
            DrawTransition(w, h);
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
            // Area segura: notch/cantos nao comem titulo, grade nem rodape.
            Vector4 s = PlayerInputReader.SafeInsets();
            float margin = 24f + Mathf.Max(s.x, s.z);
            float gridW = Mathf.Min(w - margin * 2f, 1220f);
            float x0 = (w - gridW) / 2f;

            // Titulo vivo (pass 4): faixa xadrez deslizando no topo,
            // balanco/respiracao suaves em torno do centro e brilho
            // varrendo a cada ~4.5s. So rotulo: nenhum retangulo de
            // botao se mexe. Centro util desloca com o notch lateral.
            DrawCheckerStrip(new Rect(0f, 0f, w, 10f), 12f, 0.85f);
            float nowT = Time.realtimeSinceStartup;
            float titleCx = w / 2f + (s.x - s.z) * 0.5f;
            float bob = Mathf.Sin(nowT * 1.6f) * 2.5f;
            float breathe = 1f + 0.013f * Mathf.Sin(nowT * 1.6f + 0.9f);
            ScaledLabel(new Vector2(titleCx, 34f + s.y + bob),
                760f, 60f, "Kart da Família", _title, breathe, CreamText);
            float shineW = Mathf.Min(560f, w - margin * 2f);
            DrawShine(new Rect(titleCx - shineW * 0.5f, 8f + s.y + bob,
                shineW, 52f), ShinePhase(4.5f, 0.9f, 0f), 0.16f);
            // Troca de piloto: as barras do cartao novo enchem em
            // cascata (ver DrawPilotCard); na abertura tambem anima.
            if (_selectedPilot != _uiPrevPilot)
            {
                _uiPrevPilot = _selectedPilot;
                _uiPilotChangeAt = nowT;
            }
            float subW = Mathf.Min(620f, w - margin * 2f);
            var subPill = new Rect((w - subW) / 2f, 66f + s.y, subW, 30f);
            DrawRound(subPill, new Color(TealDark.r, TealDark.g, TealDark.b, 0.72f));
            GUI.Label(subPill,
                "Circuito do Quintal · 3 voltas · escolha seu piloto", _subtitle);

            // Selo da pista e som alinhados com as bordas da grade.
            // Em janela estreita o selo some (o subtitulo ja diz a pista)
            // em vez de atropelar o titulo centralizado.
            if (w >= 980f)
            {
                DrawRound(new Rect(x0, 16f + s.y, 252f, 42f), TealDark);
                GUI.Label(new Rect(x0, 16f + s.y, 252f, 42f),
                    "Circuito do Quintal", _smallCenter);
            }
            PillButton(new Rect(x0 + gridW - 196f, 16f + s.y, 196f, 42f),
                GameAudio.Muted ? "Som: desligado" : "Som: ligado",
                TealDark, CreamText, _button, TapAction.Sound);

            // Grade de pilotos: 4x3 ocupando o miolo da tela
            float gridY = 108f + s.y;
            float footerH = 150f + s.w;
            float gridH = Mathf.Max(240f, h - gridY - footerH);
            float cellH = gridH / 3f;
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
                RegisterTap(cell, TapAction.Pilot, i);
                if (GUI.Button(cell, "", _invisible))
                    FireTap(TapAction.Pilot, i, "imgui");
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
                PillButton(rect, "", active ? Gold : TealMid,
                    CreamText, _button, TapAction.Difficulty, i);
                Color old = GUI.contentColor;
                GUI.contentColor = active ? InkDark : CreamText;
                GUI.Label(new Rect(rect.x, rect.y + 3f, rect.width, 30f),
                    ((int)diffs[i]) + "cc", _button);
                GUI.contentColor = active
                    ? new Color(InkDark.r, InkDark.g, InkDark.b, 0.72f)
                    : SkyText;
                GUI.Label(new Rect(rect.x, rect.y + 31f, rect.width, 18f),
                    DiffLabels[i], _diffSub);
                GUI.contentColor = old;
            }
            var sel = _selectedPilot >= 0 && _selectedPilot < Roster.All.Length
                ? Roster.All[_selectedPilot] : null;
            if (sel != null)
                DrawCircle(new Rect(x0, yF + 72f, 16f, 16f), sel.KartColor);
            GUI.Label(new Rect(x0 + 24f, yF + 66f, startX - x0 - 40f, 30f),
                "Piloto: " + (sel != null ? sel.Name : "-") + " · "
                + ((int)_difficulty) + "cc · grade de 8 karts",
                _small);

            float pulse = 1f + 0.016f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f);
            var startRect = new Rect(startX, yF - 4f, startW, 72f);
            var startDraw = new Rect(
                startRect.center.x - startRect.width * pulse * 0.5f,
                startRect.center.y - startRect.height * pulse * 0.5f,
                startRect.width * pulse, startRect.height * pulse);
            // Aro dourado: o botao principal e o trofeu do menu.
            DrawRound(new Rect(startDraw.x - 5f, startDraw.y - 5f,
                startDraw.width + 10f, startDraw.height + 10f), Gold);
            PillButton(startDraw, "CORRER!", GoGreen, CreamText,
                _startBtn, TapAction.Start);
            float hintW = Mathf.Min(900f, w - margin * 2f);
            var hint = new Rect((w - hintW) / 2f, h - 36f - s.w, hintW, 28f);
            DrawRound(hint, new Color(TealDark.r, TealDark.g, TealDark.b, 0.72f));
            GUI.Label(hint,
                "Teclado: setas/WASD + Espaço (item) · Controle: analógico + R1 · Celular: botões na tela",
                _smallCenter);
        }

        void DrawPilotCard(Rect rect, RacerDef def, bool selected)
        {
            if (def == null) return;
            // Sombra, brilho/borda dourada do selecionado e corpo creme
            DrawRound(new Rect(rect.x, rect.y + 5f, rect.width, rect.height),
                ShadowInk);
            float nowC = Time.realtimeSinceStartup;
            if (selected)
            {
                // Brilho do selecionado respirando (pass 4): halo
                // dourado pulsa em alfa e respiro, aro firme por cima.
                float glow = 0.5f + 0.5f * Mathf.Sin(nowC * 4f);
                float grow = 8f + 2.5f * glow;
                DrawRound(new Rect(rect.x - grow, rect.y - grow,
                    rect.width + grow * 2f, rect.height + grow * 2f),
                    new Color(Gold.r, Gold.g, Gold.b, 0.20f + 0.16f * glow));
                DrawRound(new Rect(rect.x - 4f, rect.y - 4f,
                    rect.width + 8f, rect.height + 8f), Gold);
            }
            else if (Hovering(rect))
            {
                float glow = 0.5f + 0.5f * Mathf.Sin(nowC * 5f);
                DrawRound(new Rect(rect.x - 2f, rect.y - 2f,
                    rect.width + 4f, rect.height + 4f),
                    new Color(CreamText.r, CreamText.g, CreamText.b,
                        0.55f + 0.30f * glow));
            }
            DrawRound(rect, selected ? CreamSelected : CreamCard);
            // Volume de brinquedo (pass 4): luz na borda esquerda,
            // sombra interna na direita/base e veu da cor do kart
            // subindo do rodape em 3 degraus (gradiente barato).
            DrawSolid(new Rect(rect.x + 2f, rect.y + 46f, 3f,
                Mathf.Max(0f, rect.height - 52f)),
                new Color(1f, 1f, 1f, 0.55f));
            DrawSolid(new Rect(rect.xMax - 5f, rect.y + 46f, 3f,
                Mathf.Max(0f, rect.height - 52f)),
                WithAlpha(InkDark, 0.10f));
            for (int i = 0; i < 3; i++)
                DrawSolid(new Rect(rect.x + 6f,
                    rect.yMax - 10f - i * 7f,
                    Mathf.Max(0f, rect.width - 12f), 7f),
                    WithAlpha(def.KartColor, 0.05f + 0.04f * (2 - i)));

            // Faixa superior na cor do kart, escurecida conforme o
            // brilho dela para o nome creme ler em qualquer piloto
            // (Gaia dourada e Luna azul-clara eram as piores).
            Color kc = def.KartColor;
            float lum = 0.299f * kc.r + 0.587f * kc.g + 0.114f * kc.b;
            float darken = lum > 0.55f ? 0.50f : lum > 0.35f ? 0.66f : 0.82f;
            Color band = kc * darken;
            band.a = 1f;
            DrawRound(new Rect(rect.x, rect.y, rect.width, 44f), band);
            DrawSolid(new Rect(rect.x, rect.y + 32f, rect.width, 12f), band);
            // Faixa com listras de brilho + pe sombreado (pass 4):
            // listras verticais alternadas dao o verniz do brinquedo
            // sem textura nova; o nome/selo desenham por cima.
            for (float sx = rect.x + 8f; sx < rect.xMax - 6f; sx += 22f)
                DrawSolid(new Rect(sx, rect.y + 3f, 9f, 38f),
                    new Color(1f, 1f, 1f, selected ? 0.10f : 0.07f));
            DrawSolid(new Rect(rect.x, rect.y + 40f, rect.width, 4f),
                WithAlpha(InkDark, 0.22f));
            DrawSolid(new Rect(rect.x + 10f, rect.y + 3f,
                Mathf.Max(0f, rect.width - 20f), 3f),
                new Color(1f, 1f, 1f, 0.30f));
            ShadowLabel(new Rect(rect.x + 14f, rect.y + 4f, rect.width - 84f, 38f),
                def.Name, _cardName);
            // Selo com contraste garantido: VOCÊ dourado, GATO teal,
            // FAMÍLIA creme — texto sempre do lado oposto do fundo.
            var badgeRect = new Rect(rect.xMax - 76f, rect.y + 9f, 64f, 27f);
            bool isCat = def.Kind == PilotKind.Cat;
            DrawRound(badgeRect, selected ? Gold
                : isCat ? TealMid
                : new Color(CreamCard.r, CreamCard.g, CreamCard.b, 0.94f));
            Color old = GUI.contentColor;
            GUI.contentColor = selected || !isCat ? InkDark : CreamText;
            GUI.Label(badgeRect,
                selected ? "VOCÊ" : isCat ? "GATO" : "FAMÍLIA", _badge);
            GUI.contentColor = old;

            if (rect.height >= 125f)
                GUI.Label(new Rect(rect.x + 14f, rect.y + 48f, rect.width - 24f, 24f),
                    PilotTrait(def.Name), _cardTrait);

            // Barras de atributo 2x2 (VEL/ACE/DIR/PESO, escala 0..10):
            // trilho claro, preenchimento na cor da faixa (dourado no
            // 8+), brilho de brinquedo e marquinha no meio da escala.
            float barsY = rect.y + Mathf.Min(78f, rect.height * 0.54f);
            float colW = (rect.width - 40f) * 0.5f;
            float rowH = Mathf.Max(20f, (rect.yMax - barsY - 14f) * 0.5f);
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
                    DrawRound(track, BarTrack);
                    Color fill = value >= 8 ? GoldDeep : band;
                    // Selecionado recem-trocado: barras enchem em
                    // cascata (0.05s entre atributos, 0.45s cada).
                    float fillK = selected
                        ? EaseOut((nowC - _uiPilotChangeAt - k * 0.05f)
                            / 0.45f)
                        : 1f;
                    float fw = Mathf.Min(track.width,
                        Mathf.Max(11f * fillK,
                            track.width * value / 10f * fillK));
                    if (fw > 1f)
                    {
                        DrawRound(new Rect(track.x, track.y, fw,
                            track.height), fill);
                        DrawRound(new Rect(track.x, track.y, fw, 5f),
                            new Color(1f, 1f, 1f, 0.28f));
                        // Ponta acesa enquanto enche (pass 4).
                        if (fillK < 1f)
                            DrawCircle(new Rect(track.x + fw - 6f,
                                track.y - 1f, 12f, 13f),
                                WithAlpha(Gold, 0.85f));
                    }
                    // Marcas de escala a cada 2.5 (pass 4).
                    for (int tick = 1; tick < 4; tick++)
                        DrawSolid(new Rect(
                            track.x + track.width * tick * 0.25f - 1f,
                            track.y, 2f, track.height),
                            new Color(CreamCard.r, CreamCard.g,
                                CreamCard.b, tick == 2 ? 0.85f : 0.55f));
                }
                GUI.Label(new Rect(bx + colW - 22f, by, 22f, 20f),
                    value.ToString(), _attrVal);
            }
            // Filete na cor do kart fechando o cartao por baixo.
            DrawRound(new Rect(rect.x + 16f, rect.yMax - 9f,
                Mathf.Max(0f, rect.width - 32f), 4f), kc);
        }

        static Color ItemColor(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.AguinhaAzul: return new Color(0.30f, 0.62f, 0.92f);
                case ItemKind.AguinhaPlanta: return new Color(0.42f, 0.78f, 0.45f);
                case ItemKind.Sache: return new Color(0.95f, 0.58f, 0.28f);
                case ItemKind.MaoDoAmor: return new Color(0.96f, 0.55f, 0.72f);
                case ItemKind.Miado: return new Color(0.72f, 0.52f, 0.92f);
                case ItemKind.Cochilo: return new Color(0.50f, 0.60f, 0.92f);
                default: return new Color(0.72f, 0.78f, 0.82f);
            }
        }

        void DrawHud(float w, float h)
        {
            if (_player == null) return;
            // Paineis recuados pela area segura (notch/cantos): o
            // centro util desloca junto para banners nao desalinharem.
            Vector4 s = PlayerInputReader.SafeInsets();
            float cx = w / 2f + (s.x - s.z) * 0.5f;
            float now = Time.realtimeSinceStartup;

            // Feedback so de desenho: chip de posicao, pop do item e
            // banner de volta. Nenhum estado de corrida muda aqui.
            if (_player.Position != _hudPrevPos)
            {
                if (_state == RaceState.Racing)
                {
                    _hudPosDelta = _hudPrevPos - _player.Position;
                    _hudPosChipUntil = now + 1.4f;
                }
                _hudPrevPos = _player.Position;
            }
            if (_player.HeldItem != _hudPrevItem)
            {
                if (_player.HeldItem != ItemKind.None)
                    _hudItemPopUntil = now + 0.45f;
                _hudPrevItem = _player.HeldItem;
            }
            if (_player.Lap != _hudLastLap)
            {
                _hudLastLap = _player.Lap;
                if (_state == RaceState.Racing && _player.Lap == TotalLaps)
                {
                    _lapBannerText = "ÚLTIMA VOLTA!";
                    _finalLapBannerUntil = Time.time + 2.5f;
                }
                else if (_state == RaceState.Racing
                    && _player.Lap > 1 && _player.Lap < TotalLaps)
                {
                    _lapBannerText = "VOLTA " + _player.Lap;
                    _finalLapBannerUntil = Time.time + 1.8f;
                }
            }

            // Painel esquerdo: posicao grande, volta e item com cor propria
            var panel = new Rect(14f + s.x, 12f + s.y, 322f, 118f);
            DrawPanel(panel, TealPanel);
            if (_player.Def != null)
                DrawRound(new Rect(panel.x + 10f, panel.y + 14f, 6f, 90f),
                    _player.Def.KartColor);
            // Numero da posicao da um pulinho quando ela muda.
            float chipAge = 1.4f - (_hudPosChipUntil - now);
            float posBounce = _hudPosDelta != 0 && chipAge >= 0f
                && chipAge < 0.35f
                ? Mathf.Sin(chipAge / 0.35f * Mathf.PI) * 3.5f : 0f;
            ShadowLabel(new Rect(panel.x + 28f,
                panel.y + 8f - posBounce, 110f, 56f),
                _player.Position + "º", _hudPos);
            GUI.Label(new Rect(panel.x + 106f, panel.y + 32f, 70f, 30f),
                "de " + GridSize, _small);
            var lapPill = new Rect(panel.x + 196f, panel.y + 18f, 112f, 38f);
            bool finalLap = _player.Lap >= TotalLaps;
            if (finalLap && _state == RaceState.Racing)
            {
                // Pilula da ultima volta pulsa com halo dourado.
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 5f);
                DrawRound(new Rect(lapPill.x - 4f, lapPill.y - 4f,
                    lapPill.width + 8f, lapPill.height + 8f),
                    WithAlpha(Gold, 0.22f + 0.28f * pulse));
                float grow = 1f + 0.035f * pulse;
                lapPill = new Rect(
                    lapPill.center.x - lapPill.width * grow * 0.5f,
                    lapPill.center.y - lapPill.height * grow * 0.5f,
                    lapPill.width * grow, lapPill.height * grow);
            }
            DrawRound(lapPill, finalLap ? Gold : TealMid);
            Color old = GUI.contentColor;
            GUI.contentColor = finalLap ? InkDark : CreamText;
            GUI.Label(lapPill, "Volta " + Mathf.Min(_player.Lap, TotalLaps)
                + "/" + TotalLaps, _smallCenter);
            GUI.contentColor = old;

            // Chip +1/-1 (pass 4): entra deslizando da esquerda com
            // pop (overshoot), sobe e some. A seta e desenhada em
            // degraus de pixel — sem depender de glifo da fonte.
            if (now < _hudPosChipUntil && _hudPosDelta != 0)
            {
                float remain = _hudPosChipUntil - now;
                float age = 1.4f - remain;
                float rise = age * 9f;
                float alpha = Mathf.Clamp01(remain / 0.45f)
                    * EaseOut(age / 0.12f);
                float pop = EaseOutBack(age / 0.28f);
                float slide = (1f - EaseOut(age / 0.22f)) * -12f;
                Color chipBg = _hudPosDelta > 0 ? GoGreen : CoralRed;
                chipBg.a = 0.94f * alpha;
                float cw = 58f * pop, chh = 30f * pop;
                var chip = new Rect(panel.x + 168f - cw * 0.5f + slide,
                    panel.y + 29f - chh * 0.5f - rise, cw, chh);
                DrawRound(new Rect(chip.x, chip.y + 3f,
                    chip.width, chip.height),
                    WithAlpha(ShadowInk, ShadowInk.a * alpha));
                DrawRound(chip, chipBg);
                DrawTriangle(new Rect(chip.x + 7f * pop,
                    chip.center.y - 6f * pop, 13f * pop, 12f * pop),
                    _hudPosDelta > 0,
                    new Color(CreamText.r, CreamText.g, CreamText.b, alpha));
                GUI.contentColor = new Color(CreamText.r, CreamText.g,
                    CreamText.b, alpha);
                GUI.Label(new Rect(chip.x + 18f * pop, chip.y,
                    chip.width - 18f * pop, chip.height),
                    (_hudPosDelta > 0 ? "+" : "-")
                    + Mathf.Abs(_hudPosDelta), _chip);
                GUI.contentColor = old;
            }

            // Item: casinha propria; na roleta as cores ciclam e a
            // borda pulsa dourada, ao cair o item da um pop.
            var slot = new Rect(panel.x + 28f, panel.y + 70f, 44f, 40f);
            bool roulette = _player.ItemRoulette > 0f;
            if (roulette)
            {
                float pulse = 0.55f + 0.40f
                    * Mathf.Sin(Time.realtimeSinceStartup * 12f);
                DrawRound(new Rect(slot.x - 3f, slot.y - 3f,
                    slot.width + 6f, slot.height + 6f),
                    new Color(Gold.r, Gold.g, Gold.b, pulse));
            }
            DrawRound(slot, TealDark);
            string item;
            Color dot;
            if (roulette)
            {
                int idx = (int)(Time.realtimeSinceStartup * 9f)
                    % RouletteKinds.Length;
                dot = ItemColor(RouletteKinds[idx]);
                int dots = 1 + (int)(Time.realtimeSinceStartup * 6f) % 3;
                item = "Sorteando" + new string('.', dots);
            }
            else if (_player.HeldItem != ItemKind.None)
            {
                item = ItemNames.Of(_player.HeldItem);
                dot = ItemColor(_player.HeldItem);
            }
            else { item = "Sem item"; dot = ItemColor(ItemKind.None); }
            float popK = now < _hudItemPopUntil
                ? (_hudItemPopUntil - now) / 0.45f : 0f;
            float dotD = 26f * (1f + 0.45f * popK * popK);
            DrawCircle(new Rect(slot.center.x - dotD * 0.5f,
                slot.center.y - dotD * 0.5f, dotD, dotD), dot);
            DrawCircle(new Rect(slot.center.x - dotD * 0.22f,
                slot.center.y - dotD * 0.30f, dotD * 0.30f, dotD * 0.30f),
                new Color(1f, 1f, 1f, 0.45f));
            // Brilho varrendo a casinha (pass 4): rapido na roleta,
            // calmo com item guardado, nenhum sem item.
            if (roulette)
                DrawShine(slot, ShinePhase(0.9f, 0.45f, 0f), 0.30f);
            else if (_player.HeldItem != ItemKind.None)
                DrawShine(slot, ShinePhase(2.8f, 0.7f, 0.4f), 0.26f);
            GUI.contentColor = SkyText;
            GUI.Label(new Rect(panel.x + 86f, panel.y + 64f, 120f, 20f),
                "ITEM", _diffSub);
            GUI.contentColor = _player.HeldItem != ItemKind.None || roulette
                ? CreamText : new Color(SkyText.r, SkyText.g, SkyText.b, 0.75f);
            GUI.Label(new Rect(panel.x + 86f, panel.y + 82f, 226f, 34f),
                item, _label);
            GUI.contentColor = old;

            // Painel direito: velocidade, barrinha, tempo e estado
            var speed = new Rect(w - 14f - s.z - 224f, 12f + s.y, 224f, 118f);
            DrawPanel(speed, TealPanel);
            int kmh = Mathf.RoundToInt(Mathf.Abs(_player.Speed) * 3.6f);
            ShadowLabel(new Rect(speed.x + 18f, speed.y + 6f, 110f, 50f),
                kmh.ToString(), _hudSpeed);
            GUI.Label(new Rect(speed.x + 104f, speed.y + 24f, 70f, 28f),
                "km/h", _small);
            var bar = new Rect(speed.x + 18f, speed.y + 60f,
                speed.width - 36f, 10f);
            DrawRound(bar, TealDark);
            // Barra segmentada em gradiente (pass 4): teal -> verde
            // -> dourado -> coral conforme o segmento; no turbo os
            // segmentos acesos pulsam dourados. Mesmo retangulo.
            float fillK = Mathf.Clamp01(kmh / 125f);
            const int segs = 12;
            float segW = bar.width / segs;
            for (int i = 0; i < segs; i++)
            {
                float segFill = Mathf.Clamp01(fillK * segs - i);
                if (segFill <= 0f) continue;
                float tSeg = i / (segs - 1f);
                Color segColor = tSeg < 0.5f
                    ? Color.Lerp(new Color(0.38f, 0.76f, 0.80f),
                        GoGreen, tSeg * 2f)
                    : Color.Lerp(GoGreen,
                        tSeg < 0.82f ? Gold : CoralRed,
                        (tSeg - 0.5f) * 2f);
                if (_player.IsBoosting)
                    segColor = Color.Lerp(segColor, Gold,
                        0.55f + 0.35f * Mathf.Sin(now * 10f - i * 0.7f));
                var seg = new Rect(bar.x + i * segW + 1f, bar.y + 1f,
                    Mathf.Max(0f, (segW - 2f) * segFill), bar.height - 2f);
                DrawRound(seg, segColor);
                DrawRound(new Rect(seg.x, seg.y, seg.width, 3f),
                    new Color(1f, 1f, 1f, 0.30f));
            }
            GUI.Label(new Rect(speed.x + 18f, speed.y + 78f, 150f, 30f),
                FormatTime(Mathf.Max(0f, _player.RaceTime)) + " · "
                + ((int)_difficulty) + "cc", _small);
            if (_player.IsBoosting || _player.IsInvincible)
            {
                bool boost = _player.IsBoosting;
                var tag = new Rect(speed.xMax - 118f, speed.y + 78f, 100f, 30f);
                DrawRound(tag, boost ? Gold
                    : ItemColor(ItemKind.MaoDoAmor));
                GUI.contentColor = InkDark;
                GUI.Label(tag, boost ? "TURBO!" : "INVENCÍVEL", _badge);
                GUI.contentColor = old;
            }

            // Banner de volta (dourado na ultima, teal nas demais),
            // com fade de saida; some na pausa junto com o relogio.
            if (Time.time < _finalLapBannerUntil
                && _state == RaceState.Racing && _lapBannerText.Length > 0)
            {
                bool isFinal = _player.Lap >= TotalLaps;
                float bw = isFinal ? 480f : 360f;
                float remainB = _finalLapBannerUntil - Time.time;
                float alpha = Mathf.Clamp01(remainB / 0.4f);
                // Entrada com pop; ultima volta ganha halo pulsante
                // e faixas xadrez no topo/base da placa (pass 4).
                float ageB = (isFinal ? 2.5f : 1.8f) - remainB;
                float popB = 0.92f + 0.08f * EaseOutBack(ageB / 0.32f);
                bw *= popB;
                float bh = 64f * popB;
                var banner = new Rect(cx - bw * 0.5f,
                    h * 0.15f + s.y + (64f - bh) * 0.5f, bw, bh);
                if (isFinal)
                {
                    float halo = 0.5f + 0.5f * Mathf.Sin(now * 6f);
                    DrawRound(new Rect(banner.x - 6f, banner.y - 6f,
                        banner.width + 12f, banner.height + 12f),
                        WithAlpha(Gold, (0.18f + 0.20f * halo) * alpha));
                }
                DrawRound(new Rect(banner.x, banner.y + 5f,
                    banner.width, banner.height),
                    new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b,
                        ShadowInk.a * alpha));
                Color bg = isFinal ? Gold : TealPanel;
                bg.a = (isFinal ? 0.94f : 0.88f) * alpha;
                DrawRound(banner, bg);
                if (isFinal)
                {
                    DrawCheckerStrip(new Rect(banner.x + 14f,
                        banner.y + 5f, banner.width - 28f, 8f),
                        9f, 0.75f * alpha);
                    DrawCheckerStrip(new Rect(banner.x + 14f,
                        banner.yMax - 13f, banner.width - 28f, 8f),
                        9f, 0.75f * alpha);
                }
                Color fg = isFinal ? InkDark : CreamText;
                fg.a = alpha;
                OutlineLabel(banner, _lapBannerText, _banner, fg);
            }

            if (_player.WrongWay)
            {
                if (!_hudWrongWayShown)
                {
                    _hudWrongWayShown = true;
                    _hudWrongWaySince = now;
                }
                float a = 0.78f + 0.22f
                    * Mathf.Sin(Time.realtimeSinceStartup * 10f);
                // Entrada deslizando de cima + disco do "!" pulsando
                // com anel (pass 4); posicao final e a de sempre.
                float slideIn = (1f - EaseOut(
                    (now - _hudWrongWaySince) / 0.25f)) * -16f;
                var banner = new Rect(cx - 270f,
                    h * 0.25f + s.y + slideIn, 540f, 68f);
                DrawRound(new Rect(banner.x - 3f, banner.y - 3f,
                    banner.width + 6f, banner.height + 6f),
                    new Color(CreamText.r, CreamText.g, CreamText.b, 0.9f * a));
                Color bg = CoralRed; bg.a = a;
                DrawRound(banner, bg);
                float discPulse = 1f + 0.13f
                    * Mathf.Sin(Time.realtimeSinceStartup * 10f);
                float discD = 42f * discPulse;
                var bang = new Rect(banner.x + 37f - discD * 0.5f,
                    banner.center.y - discD * 0.5f, discD, discD);
                DrawCircle(new Rect(bang.x - 5f, bang.y - 5f,
                    discD + 10f, discD + 10f),
                    WithAlpha(CreamText, 0.35f * a));
                DrawCircle(bang, CreamCard);
                GUI.contentColor = CoralRed;
                GUI.Label(bang, "!", _banner);
                GUI.contentColor = old;
                OutlineLabel(new Rect(banner.x + 52f, banner.y,
                    banner.width - 52f, banner.height),
                    "SENTIDO ERRADO!", _banner, CreamText);
            }
            else _hudWrongWayShown = false;
        }

        // Linha de diagnostico (ligada nesta build): estado, relogio,
        // entrada e velocidade numa foto so. Sai quando o Willian
        // confirmar a corrida andando no aparelho.
        // Erro visivel tambem no menu: falha ao largar nunca mais e
        // um botao que "nao faz nada" sem explicacao.
        void DrawErrorBar(float w, float h)
        {
            if (string.IsNullOrEmpty(_lastError)) return;
            float errW = Mathf.Min(880f, w - 24f);
            var er = new Rect((w - errW) * 0.5f, h - 76f, errW, 30f);
            DrawRound(er, new Color(0.55f, 0.08f, 0.08f, 0.92f));
            GUI.Label(er, "ERRO " + _lastError, _dbg);
        }

        // Diagnostico de toque no menu (build #10: toque morto sem
        // explicacao). Uma foto mostra se o dedo chega
        // (toque>0 / marcador dourado sob o dedo), onde cai em
        // coordenadas logicas, quantos alvos existem e qual foi a
        // ultima acao e por qual caminho. Sai junto com o DBG
        // quando o Willian confirmar jogando no aparelho.
        void DrawTouchDebug(float w, float h)
        {
            Vector4 si = PlayerInputReader.SafeInsets();
            string line = "TOQUE n=" + Input.touchCount
                + " pos=(" + _pointerLogical.x.ToString("0") + ","
                + _pointerLogical.y.ToString("0") + ")"
                + " alvos=" + _tapTargets.Count
                + " ult=" + _lastTapInfo
                + " tela=" + Screen.width + "x" + Screen.height
                + " f=" + _frameCount;
            float dbgW = Mathf.Min(860f, w - 24f);
            var rect = new Rect((w - dbgW) * 0.5f,
                h - 72f - si.w, dbgW, 28f);
            DrawRound(rect, new Color(0.02f, 0.05f, 0.08f, 0.55f));
            GUI.Label(rect, line, _dbg);
            if (_pointerDown)
                DrawCircle(new Rect(_pointerLogical.x - 18f,
                    _pointerLogical.y - 18f, 36f, 36f),
                    new Color(Gold.r, Gold.g, Gold.b, 0.65f));
        }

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
                + " toque=" + Input.touchCount
                + " f=" + _frameCount;
            // Embaixo, no centro, logo acima dos botoes de toque: no topo
            // ela atropelava os paineis do HUD em telas 4:3 (w=960).
            float dbgY = PlayerInputReader.TouchRectGas(w, h).y - 38f;
            Vector4 si = PlayerInputReader.SafeInsets();
            float cx = w / 2f + (si.x - si.z) * 0.5f;
            float dbgW = Mathf.Min(780f, w - 24f);
            var rect = new Rect(cx - dbgW * 0.5f, dbgY, dbgW, 30f);
            DrawRound(rect, new Color(0.02f, 0.05f, 0.08f, 0.55f));
            GUI.Label(rect, line, _dbg);
            if (!string.IsNullOrEmpty(_lastError))
            {
                float errW = Mathf.Min(880f, w - 24f);
                var er = new Rect(cx - errW * 0.5f, dbgY - 34f, errW, 30f);
                DrawRound(er, new Color(0.55f, 0.08f, 0.08f, 0.92f));
                GUI.Label(er, "ERRO " + _lastError, _dbg);
            }
        }

        void DrawTouchButton(Rect rect, string text, GUIStyle style, bool active)
        {
            // Mesmo retangulo de sempre (quem le o dedo e o
            // PlayerInputReader): aro creme, face teal translucida e
            // ativo dourado afundando 2px, como botao de brinquedo.
            DrawRound(new Rect(rect.x, rect.y + 4f, rect.width, rect.height),
                ShadowInk);
            DrawRound(rect, new Color(CreamText.r, CreamText.g,
                CreamText.b, active ? 0.95f : 0.50f));
            float inset = active ? 5f : 3f;
            var face = new Rect(rect.x + inset,
                rect.y + inset + (active ? 2f : 0f),
                rect.width - inset * 2f, rect.height - inset * 2f);
            Color bg = active ? Gold : TealPanel;
            if (!active) bg.a = 0.58f;
            DrawRound(face, bg);
            DrawRound(new Rect(face.x + 8f, face.y + 4f,
                Mathf.Max(0f, face.width - 16f), 3f), PanelEdge);
            Color old = GUI.contentColor;
            GUI.contentColor = active ? InkDark : CreamText;
            if (text == "◀" || text == "▶")
                DrawTriangleSide(new Rect(face.center.x - 17f,
                    face.center.y - 21f, 34f, 42f), text == "▶",
                    active ? InkDark : CreamText);
            else
                GUI.Label(face, text, style);
            GUI.contentColor = old;
        }

        void DrawTouchControls(float w, float h)
        {
            // So desenho: quem le os dedos e PlayerInputReader.PollTouch
            // (multitoque de verdade; RepeatButton nao sustenta dois botoes).
            DrawTouchButton(PlayerInputReader.TouchRectLeft(w, h), "◀", _touchArrow, PlayerInputReader.TouchLeft);
            DrawTouchButton(PlayerInputReader.TouchRectRight(w, h), "▶", _touchArrow, PlayerInputReader.TouchRight);
            DrawTouchButton(PlayerInputReader.TouchRectBrake(w, h), "FREIO", _button, PlayerInputReader.TouchBrake);
            DrawTouchButton(PlayerInputReader.TouchRectGas(w, h), "ACELERA", _button, PlayerInputReader.TouchGas);
            DrawTouchButton(PlayerInputReader.TouchRectItem(w, h), "ITEM", _button, PlayerInputReader.TouchItem);
            DrawTouchButton(PlayerInputReader.TouchRectPause(w, h), "II", _button, false);
        }

        void DrawResults(float w, float h)
        {
            DrawSolid(new Rect(0f, 0f, w, h),
                new Color(TealDark.r, TealDark.g, TealDark.b, 0.52f));
            Vector4 s = PlayerInputReader.SafeInsets();
            float pw = Mathf.Min(640f, w - 40f - s.x - s.z);
            float ph = Mathf.Min(580f, h - 36f - s.y - s.w);
            float x = (w - pw) / 2f + (s.x - s.z) * 0.5f;
            float y = (h - ph) / 2f + (s.y - s.w) * 0.5f;
            // Placa creme de podio: faixa dourada no topo, filete na
            // cor do kart do jogador e linhas de papel pautado.
            DrawPanel(new Rect(x, y, pw, ph), CreamCard);
            DrawRound(new Rect(x, y, pw, 10f), Gold);
            DrawSolid(new Rect(x, y + 6f, pw, 4f), Gold);
            if (_player != null && _player.Def != null)
                DrawSolid(new Rect(x + 28f, y + 106f, pw - 56f, 3f),
                    _player.Def.KartColor);
            GUI.Label(new Rect(x, y + 14f, pw, 56f), "Resultado", _titleInk);
            string praise = _player != null && _player.Position == 1
                ? "Campeão da família!"
                : _player != null && _player.Position <= 3
                    ? "Pódio! A família comemora"
                    : "Boa corrida! O quintal agradece";
            GUI.Label(new Rect(x, y + 72f, pw, 30f), praise, _subtitleInk);

            var standings = Standings();
            float rowY = y + 118f;
            float rowH = Mathf.Max(20f, Mathf.Min(42f, (ph - 118f - 96f) / GridSize));
            var medalColors = MedalColors; // estatico, idem
            float nowR = Time.realtimeSinceStartup;
            for (int i = 0; i < standings.Count; i++)
            {
                var k = standings[i];
                if (k == null) continue;
                // Revelacao em cascata (pass 4): cada fileira entra
                // deslizando da direita com fade, 0.07s apos a outra.
                // Botoes abaixo nao esperam: clicaveis desde ja.
                float reveal = EaseOut(
                    (nowR - _resultsShownAt - i * 0.07f) / 0.35f);
                if (reveal <= 0f) continue;
                float slideX = (1f - reveal) * 40f;
                var row = new Rect(x + 28f + slideX, rowY + i * rowH,
                    pw - 56f, rowH - 6f);
                // Degrau de podio atras dos 3 primeiros: bloco na cor
                // da medalha, mais alto p/ o vencedor (pass 4).
                if (i < 3)
                {
                    float stepH = row.height * (i == 0 ? 1f
                        : i == 1 ? 0.78f : 0.58f);
                    DrawRound(new Rect(row.x, row.yMax - stepH,
                        row.width, stepH),
                        WithAlpha(medalColors[i],
                            (i == 0 ? 0.34f : 0.22f) * reveal));
                    DrawSolid(new Rect(row.x, row.yMax - stepH,
                        row.width, 3f),
                        WithAlpha(medalColors[i], 0.85f * reveal));
                }
                if (k.IsPlayer)
                {
                    DrawRound(new Rect(row.x - 3f, row.y - 3f,
                        row.width + 6f, row.height + 6f),
                        WithAlpha(Gold, reveal));
                    DrawRound(row, new Color(Gold.r, Gold.g, Gold.b,
                        0.34f * reveal));
                }
                else if (i >= 3 && i % 2 == 0)
                    DrawRound(row, new Color(InkDark.r, InkDark.g,
                        InkDark.b, 0.06f * reveal));
                // Medalha (1o-3o) ou numero teal, barra na cor do kart
                float d = Mathf.Min(34f, row.height - 4f);
                var medal = new Rect(row.x + 8f, row.center.y - d * 0.5f, d, d);
                if (i == 0)
                {
                    // Vencedor: halo pulsante + coroinha de pixel.
                    float halo = 0.5f + 0.5f * Mathf.Sin(nowR * 4f);
                    DrawCircle(new Rect(medal.x - 5f, medal.y - 5f,
                        d + 10f, d + 10f),
                        WithAlpha(Gold, (0.25f + 0.30f * halo) * reveal));
                    for (int cix = 0; cix < 3; cix++)
                        DrawSolid(new Rect(medal.x + 3f + cix * (d - 12f) * 0.5f,
                            medal.y - 7f - (cix == 1 ? 3f : 0f), 6f,
                            7f + (cix == 1 ? 3f : 0f)),
                            WithAlpha(GoldDeep, reveal));
                }
                DrawCircle(new Rect(medal.x, medal.y + 2f, d, d),
                    WithAlpha(ShadowInk, ShadowInk.a * reveal));
                DrawCircle(medal, WithAlpha(
                    i < 3 ? medalColors[i] : TealMid, reveal));
                Color old = GUI.contentColor;
                GUI.contentColor = WithAlpha(
                    i < 3 ? InkDark : CreamText, reveal);
                GUI.Label(medal, (i + 1).ToString(), _badge);
                GUI.contentColor = new Color(1f, 1f, 1f, reveal);
                DrawRound(new Rect(row.x + 52f, row.y + 6f, 7f,
                    Mathf.Max(0f, row.height - 12f)),
                    WithAlpha(k.Def != null ? k.Def.KartColor
                        : Color.gray, reveal));
                GUI.Label(new Rect(row.x + 70f, row.y, row.width - 240f, row.height),
                    (k.Def != null ? k.Def.Name : "-")
                    + (k.IsPlayer ? "  (você)" : ""),
                    i == 0 ? _rowWinner : _rowName);
                string time = k.Finished ? FormatTime(k.FinishTime) : "correndo...";
                GUI.Label(new Rect(row.xMax - 168f, row.y, 152f, row.height),
                    time, _rowTime);
                GUI.contentColor = old;
                if (i == 0)
                    DrawShine(row, ShinePhase(3.2f, 0.8f, 0.6f),
                        0.20f * reveal);
            }
            // Confete barato (pass 4): 42 pontinhos deterministicos
            // caindo dentro da placa por ~2.6s; sem alocacao, sem
            // fisica, some sozinho. Botoes desenham por cima.
            float confAge = nowR - _resultsShownAt;
            if (confAge >= 0f && confAge < 2.6f)
            {
                float confAlpha = Mathf.Clamp01((2.6f - confAge) / 0.6f);
                for (int i = 0; i < 42; i++)
                {
                    float fx = Mathf.Repeat(
                        Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f);
                    float fy = Mathf.Repeat(
                        Mathf.Sin(i * 78.233f) * 12543.123f, 1f);
                    float fallH = Mathf.Max(60f, ph - 200f);
                    float cyy = y + 112f + Mathf.Repeat(
                        fy * fallH + confAge * (46f + (i % 5) * 15f),
                        fallH);
                    float cxx = x + 24f + fx * (pw - 48f)
                        + Mathf.Sin(nowR * 3f + i * 1.7f) * 6f;
                    float cs = 5f + (i % 3) * 2f;
                    Color cc = WithAlpha(
                        ConfettiColors[i % ConfettiColors.Length],
                        0.85f * confAlpha);
                    if ((i & 1) == 0)
                        DrawCircle(new Rect(cxx, cyy, cs, cs), cc);
                    else
                        DrawSolid(new Rect(cxx, cyy, cs, cs * 0.6f), cc);
                }
            }

            float btnY = y + ph - 78f;
            float btnW = (pw - 72f) * 0.5f;
            PillButton(new Rect(x + 28f, btnY, btnW, 56f),
                "Correr de novo", GoGreen, CreamText, _button,
                TapAction.Start);
            PillButton(new Rect(x + pw - 28f - btnW, btnY, btnW, 56f),
                "Menu", TealMid, CreamText, _button, TapAction.ToMenu);
        }

        void DrawPause(float w, float h)
        {
            DrawSolid(new Rect(0f, 0f, w, h),
                new Color(TealDark.r, TealDark.g, TealDark.b, 0.58f));
            Vector4 s = PlayerInputReader.SafeInsets();
            float pw = Mathf.Min(440f, w - 40f - s.x - s.z);
            float ph = Mathf.Min(430f, h - 36f - s.y - s.w);
            float x = (w - pw) / 2f + (s.x - s.z) * 0.5f;
            float y = (h - ph) / 2f + (s.y - s.w) * 0.5f;
            // Mesma placa creme do resultado: pausa e familia, nao erro.
            DrawPanel(new Rect(x, y, pw, ph), CreamCard);
            DrawRound(new Rect(x, y, pw, 10f), Gold);
            DrawSolid(new Rect(x, y + 6f, pw, 4f), Gold);
            GUI.Label(new Rect(x, y + 18f, pw, 58f), "Pausado", _titleInk);
            if (_player != null)
            {
                if (_player.Def != null)
                    DrawRound(new Rect(x + pw * 0.5f - 70f, y + 76f, 140f, 5f),
                        _player.Def.KartColor);
                GUI.Label(new Rect(x, y + 86f, pw, 30f),
                    (_player.Def != null ? _player.Def.Name : "-")
                    + " · " + _player.Position + "º de " + GridSize
                    + " · Volta " + Mathf.Min(_player.Lap, TotalLaps) + "/" + TotalLaps
                    + " · " + ((int)_difficulty) + "cc", _subtitleInk);
            }
            float bw = pw - 72f;
            PillButton(new Rect(x + 36f, y + 132f, bw, 58f),
                "Continuar", GoGreen, CreamText, _button,
                TapAction.Resume);
            PillButton(new Rect(x + 36f, y + 206f, bw, 58f),
                "Menu", TealMid, CreamText, _button, TapAction.ToMenu);
            PillButton(new Rect(x + 36f, y + 280f, bw, 58f),
                GameAudio.Muted ? "Som: desligado" : "Som: ligado",
                BarTrack, InkDark, _button, TapAction.Sound);
            Color old = GUI.contentColor;
            GUI.contentColor = TealInk;
            GUI.Label(new Rect(x, y + ph - 44f, pw, 28f),
                "Esc / P / botão II para continuar", _smallCenter);
            GUI.contentColor = old;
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
