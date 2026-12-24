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
        int _raceSeed;  // varia linhas/tempos da IA a cada corrida
        bool _paused;
        int _lastCountdown = 99; // ultimo bipe da contagem
        int _prevLap = 1;
        int _prevPosition = 1;
        GUIStyle _title, _big, _label, _button, _small, _smallCenter;
        Texture2D _panelTex;

        public void Init(TrackSpline track, ItemManager items, ChaseCamera cam, Transform kartRoot)
        {
            _track = track;
            _items = items;
            _camera = cam;
            BuildGrid(kartRoot);
            _items.Init(_track, _karts, transform);
            ResetRace();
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
            var order = new List<int>();
            order.Add(_selectedPilot);
            for (int i = 0; i < Roster.All.Length && order.Count < GridSize; i++)
                if (i != _selectedPilot) order.Add(i);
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
                else _ai[kart] = new AiDriver(kart, _track, order[i] + 1 + _raceSeed * 131);
            }
            _camera.Target = _player;
        }

        void ResetRace()
        {
            _raceSeed++;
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
            _goTimer = 0f;
            Time.timeScale = 1f;
            PlayerInputReader.ClearTouch();
        }

        void StartRace()
        {
            ResetRace();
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

        // Ligacao/notificacao no celular nao pode deixar a corrida andando.
        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && (_state == RaceState.Racing || _state == RaceState.Countdown))
                SetPaused(true);
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && (_state == RaceState.Racing || _state == RaceState.Countdown))
                SetPaused(true);
        }

        void Update()
        {
            // Teto de dt: um soluco (ou volta do segundo plano) nao pode
            // teleportar o kart dezenas de metros num frame so.
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            PlayerInputReader.PollTouch();
            if ((_state == RaceState.Racing || _state == RaceState.Countdown)
                && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)
                || Input.GetKeyDown(KeyCode.JoystickButton7)
                || PlayerInputReader.TouchPausePressed))
            {
                SetPaused(!_paused);
            }
            if (_paused) return;

            if (_state == RaceState.Countdown)
            {
                _countdown -= dt;
                int cd = Mathf.CeilToInt(_countdown - 0.6f);
                if (cd != _lastCountdown && cd >= 1)
                {
                    _lastCountdown = cd;
                    GameAudio.PlayCountdown(cd);
                }
                if (_countdown <= 0.6f)
                {
                    _state = RaceState.Racing;
                    _goTimer = 0.7f;
                    foreach (var k in _karts) k.ControlsLocked = false;
                    GameAudio.PlayCountdownGo();
                    GameAudio.StartRaceMusic();
                }
            }
            if (_goTimer > 0f) _goTimer -= dt;

            bool racing = _state == RaceState.Racing;
            if (racing && _player != null)
                PlayerInputReader.Read(_player, _items);

            var diff = Difficulties.Get(_difficulty);
            if (racing && _player != null)
            {
                foreach (var pair in _ai)
                    if (!pair.Key.Finished)
                        pair.Value.Tick(dt, diff, _player.TotalProgress, _items);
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
                    kart.Tick(subDt, racing);

                for (int i = 0; i < _karts.Count; i++)
                    for (int j = i + 1; j < _karts.Count; j++)
                        _karts[i].CollideWith(_karts[j]);
            }

            _items.Tick(dt, racing);

            // Motor/efeitos continuos do jogador + avisos de volta/posicao.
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
                    GameAudio.PlayLap(_player.Lap, TotalLaps);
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
            // Resultado congelado: posicoes nao embaralham enquanto os karts
            // deslizam atras do painel.
            if (_state != RaceState.Finished) UpdatePositions();

            if (racing)
            {
                foreach (var kart in _karts)
                {
                    if (!kart.Finished && kart.TotalProgress >= _track.Length * TotalLaps)
                    {
                        kart.Finished = true;
                        kart.FinishTime = kart.RaceTime;
                        kart.ControlsLocked = true;
                    }
                }
                if (_player != null && _player.Finished)
                {
                    _state = RaceState.Finished;
                    GameAudio.PlayFinish(_player.Position);
                    GameAudio.StopEngine();
                    GameAudio.SetFinalLapMusic(false);
                    GameAudio.StartMenuMusic();
                }
            }
        }

        void UpdatePositions()
        {
            var sorted = new List<KartController>(_karts);
            sorted.Sort((a, b) =>
            {
                if (a.Finished && b.Finished)
                {
                    int byTime = a.FinishTime.CompareTo(b.FinishTime);
                    if (byTime != 0) return byTime;
                    int byProgress = b.TotalProgress.CompareTo(a.TotalProgress);
                    if (byProgress != 0) return byProgress;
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
            var sorted = new List<KartController>(_karts);
            sorted.Sort((a, b) => a.Position.CompareTo(b.Position));
            return sorted;
        }

        // ---------------- HUD / menus (IMGUI, sem prefabs) ----------------

        void EnsureStyles()
        {
            if (_title != null) return;
            _panelTex = new Texture2D(1, 1);
            // Painel azul-petroleo translucido, combinando com o diorama
            _panelTex.SetPixel(0, 0, new Color(0.07f, 0.22f, 0.30f, 0.78f));
            _panelTex.Apply();
            _title = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _title.normal.textColor = Color.white;
            _big = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            _small.normal.textColor = Color.white;
            _smallCenter = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 21, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            EnsureStyles();
            float scale = PlayerInputReader.HudScale();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            if (_state == RaceState.Menu) DrawMenu(w, h);
            else
            {
                DrawHud(w, h);
                if (_state == RaceState.Countdown)
                {
                    string txt = _countdown > 2.6f ? "3" : _countdown > 1.6f ? "2" : "1";
                    GUI.Label(new Rect(0f, h * 0.32f, w, 110f), txt, _big);
                }
                else if (_state == RaceState.Racing && _goTimer > 0f)
                {
                    GUI.Label(new Rect(0f, h * 0.32f, w, 110f), "VAI!", _big);
                }
                if ((_state == RaceState.Racing || _state == RaceState.Countdown)
                    && Input.touchSupported && !_paused)
                    DrawTouchControls(w, h);
                if (_state == RaceState.Finished) DrawResults(w, h);
                if (_paused) DrawPause(w, h);
            }
        }

        void DrawMenu(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _panelTex);
            GUI.Label(new Rect(0f, 18f, w, 60f), "Kart da Família", _title);
            GUI.Label(new Rect(0f, 82f, w, 34f), "Circuito do Quintal · escolha seu piloto", _smallCenter);

            float gridW = Mathf.Min(w - 40f, 980f);
            float x0 = (w - gridW) / 2f;
            float cellW = gridW / 4f;
            float cellH = 86f;
            float y0 = 128f;
            for (int i = 0; i < Roster.All.Length; i++)
            {
                var def = Roster.All[i];
                int col = i % 4, row = i / 4;
                var rect = new Rect(x0 + col * cellW + 5f, y0 + row * cellH + 5f, cellW - 10f, cellH - 10f);
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = i == _selectedPilot ? new Color(1f, 0.85f, 0.25f) : def.KartColor;
                string text = def.Name + "\nVEL " + def.Vel + " ACE " + def.Ace + " DIR " + def.Dir + " PESO " + def.Peso;
                if (GUI.Button(rect, text, _button)) { _selectedPilot = i; GameAudio.PlayUiMove(); }
                GUI.backgroundColor = old;
            }

            float y = y0 + 3f * cellH + 18f;
            GUI.Label(new Rect(x0, y, 220f, 40f), "Dificuldade:", _label);
            var diffs = new[] { Difficulty.Cc50, Difficulty.Cc100, Difficulty.Cc150 };
            for (int i = 0; i < diffs.Length; i++)
            {
                var rect = new Rect(x0 + 230f + i * 150f, y, 140f, 44f);
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = _difficulty == diffs[i] ? new Color(1f, 0.85f, 0.25f) : Color.white;
                if (GUI.Button(rect, ((int)diffs[i]) + "cc", _button)) { _difficulty = diffs[i]; GameAudio.PlayUiMove(); }
                GUI.backgroundColor = old;
            }

            var startRect = new Rect(w / 2f - 170f, y + 66f, 340f, 64f);
            GUI.backgroundColor = new Color(0.25f, 0.85f, 0.35f);
            if (GUI.Button(startRect, "CORRER!", _button)) StartRace();
            GUI.backgroundColor = Color.white;
            var muteRect = new Rect(w - 226f, 18f, 208f, 48f);
            if (GUI.Button(muteRect, GameAudio.Muted ? "Som: desligado" : "Som: ligado", _button))
                GameAudio.ToggleMuted();
            GUI.Label(new Rect(0f, y + 142f, w, 30f),
                "Teclado: setas/WASD + Espaço (item) · Controle: analógico + R1 · Celular: botões na tela", _smallCenter);
        }

        void DrawHud(float w, float h)
        {
            if (_player == null) return;
            GUI.DrawTexture(new Rect(14f, 12f, 300f, 96f), _panelTex);
            GUI.Label(new Rect(28f, 18f, 280f, 40f),
                _player.Position + "º de " + GridSize + "   Volta " + Mathf.Min(_player.Lap, TotalLaps) + "/" + TotalLaps, _label);
            string item = _player.ItemRoulette > 0f ? "Item: ..."
                : _player.HeldItem != ItemKind.None ? "Item: " + ItemNames.Of(_player.HeldItem) : "Sem item";
            GUI.Label(new Rect(28f, 58f, 280f, 34f), item, _small);

            GUI.DrawTexture(new Rect(w - 214f, 12f, 200f, 62f), _panelTex);
            int kmh = Mathf.RoundToInt(Mathf.Abs(_player.Speed) * 3.6f);
            GUI.Label(new Rect(w - 200f, 18f, 180f, 34f), kmh + " km/h", _label);
            GUI.Label(new Rect(w - 200f, 48f, 180f, 26f), ((int)_difficulty) + "cc", _small);

            if (_player.WrongWay)
                GUI.Label(new Rect(0f, h * 0.22f, w, 60f), "SENTIDO ERRADO!", _title);
        }

        void DrawTouchButton(Rect rect, string text, GUIStyle style, bool active)
        {
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = active
                ? new Color(1f, 0.85f, 0.25f, 0.95f)
                : new Color(1f, 1f, 1f, 0.55f);
            GUI.Box(rect, text, style);
            GUI.backgroundColor = old;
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
            float pw = 520f, ph = 470f;
            float x = (w - pw) / 2f, y = (h - ph) / 2f;
            GUI.DrawTexture(new Rect(x, y, pw, ph), _panelTex);
            GUI.Label(new Rect(x, y + 16f, pw, 54f), "Resultado", _title);
            var standings = Standings();
            for (int i = 0; i < standings.Count; i++)
            {
                var k = standings[i];
                string time = k.Finished ? FormatTime(k.FinishTime) : "correndo...";
                string line = (i + 1) + "º  " + k.Def.Name + (k.IsPlayer ? "  (você)" : "") + "   " + time;
                GUI.Label(new Rect(x + 60f, y + 86f + i * 36f, pw - 120f, 34f), line, _label);
            }
            if (GUI.Button(new Rect(x + 40f, y + ph - 76f, 200f, 54f), "Correr de novo", _button)) StartRace();
            if (GUI.Button(new Rect(x + pw - 240f, y + ph - 76f, 200f, 54f), "Menu", _button))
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
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _panelTex);
            GUI.Label(new Rect(0f, h * 0.36f, w, 70f), "Pausado", _title);
            if (GUI.Button(new Rect(w / 2f - 140f, h * 0.36f + 90f, 280f, 56f), "Continuar", _button))
            {
                SetPaused(false);
            }
            if (GUI.Button(new Rect(w / 2f - 140f, h * 0.36f + 162f, 280f, 56f), "Menu", _button))
            {
                SetPaused(false);
                GameAudio.PlayUiBack();
                GameAudio.StopEngine();
                GameAudio.StartMenuMusic();
                _state = RaceState.Menu;
                ResetRace();
            }
            if (GUI.Button(new Rect(w / 2f - 140f, h * 0.36f + 234f, 280f, 56f),
                GameAudio.Muted ? "Som: desligado" : "Som: ligado", _button))
                GameAudio.ToggleMuted();
        }

        static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            float s = t - m * 60f;
            return m + ":" + s.ToString("00.0");
        }
    }
}
