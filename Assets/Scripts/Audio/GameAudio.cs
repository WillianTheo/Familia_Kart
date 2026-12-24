using System;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Audio 100% procedural do Kart da Familia: nenhum arquivo de som.
    /// Todos os clipes (motor, efeitos, miados e musicas em loop) sao
    /// sintetizados uma unica vez na inicializacao com AudioClip.Create
    /// e amostras geradas por codigo (seno/triangulo/quadrada suave/ruido).
    ///
    /// Uso: chame GameAudio.Initialize() uma vez no GameBootstrap (depois
    /// de criar o AudioListener) e depois os metodos estaticos Play*/Start*/
    /// UpdateEngine de onde o evento acontece. Todos os metodos sao seguros
    /// mesmo sem Initialize (criam a instancia sob demanda), com o som mudo,
    /// ou se a geracao falhar: nesse caso viram no-op silencioso e o jogo
    /// nunca trava por causa de audio.
    ///
    /// Taxa de sintese fixa de 22050 Hz mono: metade da memoria e do custo
    /// de geracao de 44100 Hz, mais que suficiente para timbres de brinquedo
    /// (o Unity reamostra para a saida do aparelho). Volumes sao modestos de
    /// proposito; a musica fica abaixo dos efeitos e abaixa (ducking) sozinha
    /// durante os jingles.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // Constantes e estado
        // ---------------------------------------------------------------

        const int Rate = 22050;               // Hz, mono, todos os clipes
        const int VoiceCount = 14;            // fontes de efeitos (pool)
        const string PrefMuted = "KartFamilia.Audio.Muted";
        const string PrefSfx = "KartFamilia.Audio.SfxVolume";
        const string PrefMusic = "KartFamilia.Audio.MusicVolume";

        enum Sfx
        {
            UiMove, UiConfirm, UiBack, PauseBlip,
            CountBeep, CountGo, LapJingle, FinalLapSting,
            FinishWin, FinishLose, ResultsFanfare,
            BoxPickup, RouletteTick, RouletteDone,
            ItemAzul, ItemPlanta, PlantaSlip, SacheLaunch, SacheHit,
            MaoDoAmor, Miado, Cochilo, CochiloHit,
            Collision, MiniTurbo, WrongWay, PositionGain, PositionLose,
            MeowShort, MeowMaoMao, SpinOut, ShrinkDown, SleepSnore,
            EngineLoop, DriftLoop, OffroadLoop, ShimmerLoop,
            MusicMenu, MusicRace,
            Count
        }

        static GameAudio _instance;
        static bool _quitting;

        AudioClip[] _clips;
        AudioSource[] _voices;
        int _nextVoice;
        AudioSource _music, _engine, _drift, _offroad, _shimmer;
        bool _ready;
        bool _muted;
        float _sfxVolume = 0.9f;
        float _musicVolume = 0.85f;

        // Musica: volume alvo x atual (fade), ducking de jingle, volta final.
        float _musicLevel;          // 0..1, segue _musicTarget
        float _musicTarget;
        bool _musicStopping;
        float _duckUntil;           // Time.unscaledTime
        bool _finalLapMusic;

        // Motor/derrapagem/fora-de-pista: alvos definidos por UpdateEngine.
        bool _engineRunning;
        float _enginePitch = 0.75f, _enginePitchTarget = 0.75f;
        float _engineLevel, _engineLevelTarget;
        float _driftLevel, _driftLevelTarget;
        float _offroadLevel, _offroadLevelTarget;
        bool _shimmerOn;

        bool _paused;

        // Roleta de item: ticks acelerando ate o "ding" final.
        float _rouletteLeft, _rouletteTotal, _rouletteNextTick;

        // Anti-spam por efeito (segundos minimos entre repeticoes).
        readonly float[] _lastPlayedAt = new float[(int)Sfx.Count];

        // ---------------------------------------------------------------
        // Ciclo de vida / fachada estatica
        // ---------------------------------------------------------------

        /// <summary>Cria o sistema de audio (idempotente). Chamar no bootstrap.</summary>
        public static void Initialize()
        {
            Ensure();
        }

        public static bool IsReady
        {
            get { return _instance != null && _instance._ready; }
        }

        static GameAudio Ensure()
        {
            if (_instance != null) return _instance;
            if (_quitting) return null;
            try
            {
                var go = new GameObject("KartFamiliaAudio");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _instance = go.AddComponent<GameAudio>();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GameAudio] nao foi possivel criar o audio: " + e.Message);
                _instance = null;
            }
            return _instance;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            try
            {
                _muted = PlayerPrefs.GetInt(PrefMuted, 0) != 0;
                _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, 0.9f));
                _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusic, 0.85f));

                float t0 = Time.realtimeSinceStartup;
                _clips = BuildAllClips();
                float genMs = (Time.realtimeSinceStartup - t0) * 1000f;

                _voices = new AudioSource[VoiceCount];
                for (int i = 0; i < VoiceCount; i++)
                    _voices[i] = MakeSource("Voz" + i, false, 128);
                _music = MakeSource("Musica", true, 32);
                _engine = MakeSource("Motor", true, 48);
                _drift = MakeSource("Derrapagem", true, 96);
                _offroad = MakeSource("ForaDePista", true, 96);
                _shimmer = MakeSource("BrilhoMaoDoAmor", true, 96);
                _engine.clip = _clips[(int)Sfx.EngineLoop];
                _drift.clip = _clips[(int)Sfx.DriftLoop];
                _offroad.clip = _clips[(int)Sfx.OffroadLoop];
                _shimmer.clip = _clips[(int)Sfx.ShimmerLoop];

                long samples = 0;
                for (int i = 0; i < _clips.Length; i++)
                    if (_clips[i] != null) samples += _clips[i].samples;

                _ready = true;
                ApplyMute();
                Debug.Log("[GameAudio] " + _clips.Length + " clipes sintetizados em "
                    + Mathf.RoundToInt(genMs) + " ms, ~"
                    + (samples * 4 / 1024) + " KB de amostras (mono " + Rate + " Hz).");
            }
            catch (Exception e)
            {
                // Sem audio o jogo continua: tudo vira no-op.
                Debug.LogWarning("[GameAudio] sintese falhou, seguindo sem som: " + e.Message);
                _ready = false;
            }
        }

        AudioSource MakeSource(string name, bool loop, int priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.volume = 0f;
            src.spatialBlend = 0f;   // tudo 2D: som de familia no sofa
            src.dopplerLevel = 0f;
            src.priority = priority; // menor = mais importante
            return src;
        }

        void OnApplicationQuit()
        {
            _quitting = true;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        // ---------------------------------------------------------------
        // Mudo e volumes (persistidos)
        // ---------------------------------------------------------------

        public static bool Muted
        {
            get { GameAudio a = Ensure(); return a != null && a._muted; }
        }

        public static void SetMuted(bool muted)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._muted = muted;
            PlayerPrefs.SetInt(PrefMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            a.ApplyMute();
        }

        public static void ToggleMuted()
        {
            SetMuted(!Muted);
        }

        void ApplyMute()
        {
            // Mudo global: tambem silencia qualquer outra fonte futura.
            try { AudioListener.volume = _muted ? 0f : 1f; }
            catch { /* aparelho sem saida de audio: ignora */ }
        }

        public static void SetSfxVolume(float volume01)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._sfxVolume = Mathf.Clamp01(volume01);
            PlayerPrefs.SetFloat(PrefSfx, a._sfxVolume);
            PlayerPrefs.Save();
        }

        public static void SetMusicVolume(float volume01)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._musicVolume = Mathf.Clamp01(volume01);
            PlayerPrefs.SetFloat(PrefMusic, a._musicVolume);
            PlayerPrefs.Save();
        }

        public static float SfxVolume
        {
            get { GameAudio a = Ensure(); return a != null ? a._sfxVolume : 0f; }
        }

        public static float MusicVolume
        {
            get { GameAudio a = Ensure(); return a != null ? a._musicVolume : 0f; }
        }

        /// <summary>
        /// Pausa musica/motor (menu de pausa). Efeitos de UI continuam tocando.
        /// </summary>
        public static void SetPaused(bool paused)
        {
            GameAudio a = Ensure();
            if (a == null || !a._ready || a._paused == paused) return;
            a._paused = paused;
            try
            {
                if (paused)
                {
                    a._music.Pause(); a._engine.Pause(); a._drift.Pause();
                    a._offroad.Pause(); a._shimmer.Pause();
                }
                else
                {
                    if (a._musicTarget > 0f) a._music.UnPause();
                    if (a._engineRunning)
                    {
                        a._engine.UnPause(); a._drift.UnPause(); a._offroad.UnPause();
                    }
                    if (a._shimmerOn) a._shimmer.UnPause();
                }
            }
            catch { /* nunca travar o jogo por audio */ }
        }

        // ---------------------------------------------------------------
        // Motor, derrapagem, fora-de-pista, brilho da mao do amor
        // ---------------------------------------------------------------

        public static void StartEngine()
        {
            GameAudio a = Ensure();
            if (a == null || !a._ready) return;
            a._engineRunning = true;
            try
            {
                if (!a._engine.isPlaying) a._engine.Play();
                if (!a._drift.isPlaying) a._drift.Play();
                if (!a._offroad.isPlaying) a._offroad.Play();
                if (a._paused)
                {
                    a._engine.Pause(); a._drift.Pause(); a._offroad.Pause();
                }
            }
            catch { }
        }

        public static void StopEngine()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._engineRunning = false;
            a._engineLevelTarget = 0f;
            a._driftLevelTarget = 0f;
            a._offroadLevelTarget = 0f;
            a.SetShimmer(false);
        }

        /// <summary>Chamar a cada frame com a velocidade do jogador (0..1).</summary>
        public static void UpdateEngine(float speed01, bool drifting)
        {
            UpdateEngine(speed01, drifting, false, false);
        }

        /// <summary>
        /// Versao completa: fora-de-pista vira um ronco grave e o turbo
        /// empurra o tom do motor para cima. Sem alocacoes por frame.
        /// </summary>
        public static void UpdateEngine(float speed01, bool drifting, bool offroad, bool boosting)
        {
            GameAudio a = Ensure();
            if (a == null || !a._ready) return;
            if (!a._engineRunning) StartEngine();
            float s = Mathf.Clamp01(speed01);
            // Tom de brinquedo: sobe com a velocidade, sem ficar estridente.
            a._enginePitchTarget = 0.72f + s * 1.05f + (boosting ? 0.16f : 0f)
                + (drifting ? 0.05f : 0f);
            a._engineLevelTarget = 0.10f + s * 0.16f;
            a._driftLevelTarget = drifting && s > 0.25f ? 0.10f + s * 0.05f : 0f;
            a._offroadLevelTarget = offroad && s > 0.08f ? 0.05f + s * 0.10f : 0f;
        }

        /// <summary>Brilho sonoro enquanto a mao do amor protege o jogador.</summary>
        public static void SetInvincibleShimmer(bool on)
        {
            GameAudio a = Ensure();
            if (a != null) a.SetShimmer(on);
        }

        void SetShimmer(bool on)
        {
            if (!_ready || _shimmerOn == on) return;
            _shimmerOn = on;
            try
            {
                if (on)
                {
                    _shimmer.volume = 0.10f * _sfxVolume;
                    if (!_shimmer.isPlaying) _shimmer.Play();
                    if (_paused) _shimmer.Pause();
                }
                else
                {
                    _shimmer.Stop();
                }
            }
            catch { }
        }

        // ---------------------------------------------------------------
        // Musica
        // ---------------------------------------------------------------

        public static void StartMenuMusic()
        {
            GameAudio a = Ensure();
            if (a != null) a.StartMusic(Sfx.MusicMenu);
        }

        public static void StartRaceMusic()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._finalLapMusic = false;
            a.StartMusic(Sfx.MusicRace);
        }

        public static void StopMusic()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a._musicTarget = 0f;
            a._musicStopping = true;
        }

        /// <summary>
        /// Ultima volta: a mesma musica um semitom acima e um pouco mais
        /// presente (truque classico de kart), sem gerar outro clipe.
        /// </summary>
        public static void SetFinalLapMusic(bool finalLap)
        {
            GameAudio a = Ensure();
            if (a != null) a._finalLapMusic = finalLap;
        }

        void StartMusic(Sfx id)
        {
            if (!_ready) return;
            try
            {
                AudioClip clip = _clips[(int)id];
                if (_music.clip != clip)
                {
                    _music.clip = clip;
                    _musicLevel = 0f;
                    _music.Play();
                }
                else if (!_music.isPlaying)
                {
                    _music.Play();
                }
                if (_paused) _music.Pause();
                _musicTarget = 1f;
                _musicStopping = false;
            }
            catch { }
        }

        void DuckMusic(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            if (until > _duckUntil) _duckUntil = until;
        }

        // ---------------------------------------------------------------
        // Reproducao de efeitos (pool de vozes, anti-spam)
        // ---------------------------------------------------------------

        void Play(Sfx id, float volume, float pitch, float minInterval)
        {
            if (!_ready || _muted) return;
            AudioClip clip = _clips[(int)id];
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (minInterval > 0f && now - _lastPlayedAt[(int)id] < minInterval) return;
            _lastPlayedAt[(int)id] = now;
            try
            {
                AudioSource voice = _voices[_nextVoice];
                _nextVoice = (_nextVoice + 1) % _voices.Length;
                voice.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
                voice.PlayOneShot(clip, Mathf.Clamp01(volume) * _sfxVolume);
            }
            catch { }
        }

        static void PlayStatic(Sfx id, float volume, float pitch, float minInterval)
        {
            GameAudio a = Ensure();
            if (a != null) a.Play(id, volume, pitch, minInterval);
        }

        // Variacaozinha de tom deterministica (sem Random por chamada).
        float PitchWobble(float amount)
        {
            float t = Time.unscaledTime * 12.9898f;
            float frac = t - Mathf.Floor(t);
            return 1f + (frac * 2f - 1f) * amount;
        }

        // ---------------------------------------------------------------
        // API publica de efeitos
        // ---------------------------------------------------------------

        // --- Menu / UI ---
        public static void PlayUiMove() { PlayStatic(Sfx.UiMove, 0.55f, 1f, 0.03f); }
        public static void PlayUiConfirm() { PlayStatic(Sfx.UiConfirm, 0.7f, 1f, 0.03f); }
        public static void PlayUiBack() { PlayStatic(Sfx.UiBack, 0.6f, 1f, 0.03f); }
        public static void PlayPause() { PlayStatic(Sfx.PauseBlip, 0.6f, 1f, 0.05f); }

        // --- Contagem, voltas, chegada ---
        /// <summary>n = 3, 2, 1 para os bipes; n &lt;= 0 para o VAI!</summary>
        public static void PlayCountdown(int n)
        {
            if (n <= 0) PlayCountdownGo();
            else PlayStatic(Sfx.CountBeep, 0.85f, 1f, 0.1f);
        }

        public static void PlayCountdownGo()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a.DuckMusic(0.5f);
            a.Play(Sfx.CountGo, 0.95f, 1f, 0.1f);
        }

        public static void PlayLapComplete()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a.DuckMusic(0.7f);
            a.Play(Sfx.LapJingle, 0.9f, 1f, 0.2f);
        }

        public static void PlayFinalLap()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a.DuckMusic(0.9f);
            a.Play(Sfx.FinalLapSting, 0.95f, 1f, 0.2f);
        }

        /// <summary>
        /// Atalho para quando a volta do jogador muda: jingle de volta,
        /// ou o sting + musica acelerada na ultima volta.
        /// </summary>
        public static void PlayLap(int lap, int totalLaps)
        {
            if (lap >= totalLaps)
            {
                PlayFinalLap();
                SetFinalLapMusic(true);
            }
            else if (lap > 1)
            {
                PlayLapComplete();
            }
        }

        /// <summary>Chegada: podio (1o-3o) ganha fanfarra, o resto um tema gentil.</summary>
        public static void PlayFinish(int position)
        {
            PlayFinish(position <= 3);
        }

        public static void PlayFinish(bool won)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a.DuckMusic(1.6f);
            a.Play(won ? Sfx.FinishWin : Sfx.FinishLose, 0.95f, 1f, 0.5f);
        }

        public static void PlayResultsFanfare()
        {
            GameAudio a = Ensure();
            if (a == null) return;
            a.DuckMusic(1.2f);
            a.Play(Sfx.ResultsFanfare, 0.85f, 1f, 0.5f);
        }

        // --- Itens ---
        public static void PlayItemBoxPickup(bool isPlayer)
        {
            PlayStatic(Sfx.BoxPickup, isPlayer ? 0.85f : 0.35f, 1f, 0.05f);
        }

        /// <summary>
        /// Ticks da roleta durante a duracao dada (padrao 0,9 s, igual ao
        /// ItemRoulette do ItemManager), terminando num "ding".
        /// </summary>
        public static void PlayRoulette(float durationSeconds)
        {
            GameAudio a = Ensure();
            if (a == null || !a._ready) return;
            a._rouletteTotal = Mathf.Max(0.2f, durationSeconds);
            a._rouletteLeft = a._rouletteTotal;
            a._rouletteNextTick = 0f;
        }

        public static void PlayRoulette() { PlayRoulette(0.9f); }

        public static void PlayRouletteTick() { PlayStatic(Sfx.RouletteTick, 0.5f, 1f, 0f); }

        /// <summary>Som de uso de cada item; rivais soam mais baixos.</summary>
        public static void PlayItemUse(ItemKind kind, bool isPlayer)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            float v = isPlayer ? 0.95f : 0.45f;
            switch (kind)
            {
                case ItemKind.AguinhaAzul: a.Play(Sfx.ItemAzul, v, 1f, 0.05f); break;
                case ItemKind.AguinhaPlanta: a.Play(Sfx.ItemPlanta, v, 1f, 0.05f); break;
                case ItemKind.Sache: a.Play(Sfx.SacheLaunch, v, 1f, 0.05f); break;
                case ItemKind.MaoDoAmor:
                    a.DuckMusic(0.8f);
                    a.Play(Sfx.MaoDoAmor, v, 1f, 0.05f);
                    break;
                case ItemKind.Miado: a.Play(Sfx.Miado, v, 1f, 0.1f); break;
                case ItemKind.Cochilo: a.Play(Sfx.Cochilo, v, 1f, 0.05f); break;
            }
        }

        public static void PlayItemUse(ItemKind kind) { PlayItemUse(kind, true); }

        /// <summary>Impactos: sache acertou / escorregou na poca / cochilou.</summary>
        public static void PlaySacheHit(bool victimIsPlayer)
        {
            PlayStatic(Sfx.SacheHit, victimIsPlayer ? 0.95f : 0.5f, 1f, 0.08f);
        }

        public static void PlayPlantaSlip(bool victimIsPlayer)
        {
            PlayStatic(Sfx.PlantaSlip, victimIsPlayer ? 0.9f : 0.45f, 1f, 0.08f);
        }

        public static void PlayCochiloHit(bool victimIsPlayer)
        {
            PlayStatic(Sfx.CochiloHit, victimIsPlayer ? 0.9f : 0.45f, 1f, 0.08f);
        }

        // --- Eventos de corrida ---
        /// <summary>Batida entre karts; strength01 = forca da aproximacao.</summary>
        public static void PlayCollision(float strength01, bool involvesPlayer)
        {
            GameAudio a = Ensure();
            if (a == null) return;
            float s = Mathf.Clamp01(strength01);
            if (s < 0.04f) return; // encostadinha nao faz barulho
            float v = (0.35f + s * 0.65f) * (involvesPlayer ? 1f : 0.4f);
            a.Play(Sfx.Collision, v, a.PitchWobble(0.08f), 0.09f);
        }

        public static void PlayMiniTurbo() { PlayStatic(Sfx.MiniTurbo, 0.85f, 1f, 0.1f); }

        /// <summary>Pode chamar todo frame enquanto estiver no sentido errado.</summary>
        public static void PlayWrongWay() { PlayStatic(Sfx.WrongWay, 0.7f, 1f, 0.95f); }

        public static void PlayPositionGain() { PlayStatic(Sfx.PositionGain, 0.7f, 1f, 0.4f); }
        public static void PlayPositionLose() { PlayStatic(Sfx.PositionLose, 0.65f, 1f, 0.4f); }

        /// <summary>Posicao mudou: blip de ganho ou de perda (ignora igual).</summary>
        public static void PlayPositionChange(int oldPosition, int newPosition)
        {
            if (newPosition < oldPosition) PlayPositionGain();
            else if (newPosition > oldPosition) PlayPositionLose();
        }

        public static void PlaySpinOut(bool isPlayer)
        {
            PlayStatic(Sfx.SpinOut, isPlayer ? 0.85f : 0.4f, 1f, 0.1f);
        }

        public static void PlayShrink(bool isPlayer)
        {
            PlayStatic(Sfx.ShrinkDown, isPlayer ? 0.8f : 0.4f, 1f, 0.1f);
        }

        public static void PlaySleepSnore() { PlayStatic(Sfx.SleepSnore, 0.7f, 1f, 0.3f); }

        // --- Miados da familia ---
        /// <summary>Miado curto (ultrapassagem de gato, vitoria de gato...).</summary>
        public static void PlayMeow()
        {
            GameAudio a = Ensure();
            if (a != null) a.Play(Sfx.MeowShort, 0.8f, a.PitchWobble(0.05f), 0.5f);
        }

        /// <summary>O "mao, mao mao" do Guri: tres miadinhos seguidos.</summary>
        public static void PlayGuriMaoMao()
        {
            PlayStatic(Sfx.MeowMaoMao, 0.85f, 1f, 0.8f);
        }

        // ---------------------------------------------------------------
        // Atualizacao por frame (sem alocacoes)
        // ---------------------------------------------------------------

        void Update()
        {
            if (!_ready || _paused) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            try
            {
                // Musica: fade + ducking + semitom da ultima volta.
                float musicGoal = _musicTarget;
                _musicLevel = Mathf.MoveTowards(_musicLevel, musicGoal, dt * 0.8f);
                float duck = Time.unscaledTime < _duckUntil ? 0.45f : 1f;
                float musicBase = 0.34f * _musicVolume * (_finalLapMusic ? 1.15f : 1f);
                _music.volume = _musicLevel * musicBase * duck;
                float pitchGoal = _finalLapMusic ? 1.0595f : 1f;
                _music.pitch = Mathf.Lerp(_music.pitch, pitchGoal, 1f - Mathf.Exp(-3f * dt));
                if (_musicStopping && _musicLevel <= 0.001f)
                {
                    _music.Stop();
                    _musicStopping = false;
                }

                // Motor e loops de superficie: suavizacao exponencial.
                float k = 1f - Mathf.Exp(-8f * dt);
                _enginePitch = Mathf.Lerp(_enginePitch, _enginePitchTarget, k);
                _engineLevel = Mathf.Lerp(_engineLevel, _engineRunning ? _engineLevelTarget : 0f, k);
                _engine.pitch = _enginePitch;
                _engine.volume = _engineLevel * _sfxVolume;
                _driftLevel = Mathf.Lerp(_driftLevel, _driftLevelTarget, k);
                _drift.volume = _driftLevel * _sfxVolume;
                _offroadLevel = Mathf.Lerp(_offroadLevel, _offroadLevelTarget, k);
                _offroad.volume = _offroadLevel * _sfxVolume;
                if (!_engineRunning && _engineLevel < 0.002f && _engine.isPlaying)
                {
                    _engine.Stop(); _drift.Stop(); _offroad.Stop();
                }

                // Roleta: ticks cada vez mais rapidos e agudos, ding no fim.
                if (_rouletteLeft > 0f)
                {
                    _rouletteLeft -= dt;
                    _rouletteNextTick -= dt;
                    if (_rouletteLeft <= 0f)
                    {
                        Play(Sfx.RouletteDone, 0.8f, 1f, 0f);
                    }
                    else if (_rouletteNextTick <= 0f)
                    {
                        float progress = 1f - _rouletteLeft / _rouletteTotal;
                        Play(Sfx.RouletteTick, 0.45f, 0.9f + progress * 0.5f, 0f);
                        _rouletteNextTick = Mathf.Lerp(0.13f, 0.055f, progress);
                    }
                }
            }
            catch { /* audio nunca derruba o frame */ }
        }

        // ---------------------------------------------------------------
        // Sintese: construtor de amostras
        // ---------------------------------------------------------------

        enum Wave { Sine, Triangle, SoftSquare, SoftSaw }

        /// <summary>
        /// Buffer de amostras mono onde os sons sao somados (mixagem).
        /// Com wrap=true, caudas que passam do fim voltam para o inicio:
        /// e o que torna os loops de musica/motor perfeitamente continuos.
        /// </summary>
        class Synth
        {
            readonly float[] _buf;
            readonly bool _wrap;
            uint _rng;

            public Synth(float durationSeconds, bool wrap, uint seed)
            {
                int len = Mathf.Max(64, Mathf.RoundToInt(durationSeconds * Rate));
                _buf = new float[len];
                _wrap = wrap;
                _rng = seed != 0 ? seed : 22222u;
            }

            float NextNoise() // LCG: ruido branco deterministico em -1..1
            {
                _rng = _rng * 1664525u + 1013904223u;
                return ((_rng >> 9) & 0x7FFFFF) / 4194303.5f - 1f;
            }

            void Add(int index, float value)
            {
                if (_wrap)
                {
                    int len = _buf.Length;
                    index %= len;
                    if (index < 0) index += len;
                    _buf[index] += value;
                }
                else if (index >= 0 && index < _buf.Length)
                {
                    _buf[index] += value;
                }
            }

            static float WaveValue(Wave wave, float phase) // phase em ciclos
            {
                float s = Mathf.Sin(phase * 6.2831853f);
                switch (wave)
                {
                    case Wave.Triangle:
                        return 2f * Mathf.Abs(2f * (phase - Mathf.Floor(phase + 0.5f))) - 1f;
                    case Wave.SoftSquare:
                    {
                        float x = 2.4f * s; // tanh aproximado: quadrada sem aspereza
                        return x * (27f + x * x) / (27f + 9f * x * x);
                    }
                    case Wave.SoftSaw:
                        return 0.62f * s
                            + 0.31f * Mathf.Sin(phase * 12.566371f)
                            + 0.20f * Mathf.Sin(phase * 18.849556f);
                    default:
                        return s;
                }
            }

            /// <summary>
            /// Tom com glide exponencial opcional (freqEnd &lt;= 0 = fixo),
            /// ataque curto e decaimento exponencial (decay = taxa/s;
            /// 0 = sustentado ate o release final de 12 ms).
            /// </summary>
            public void Tone(float start, float duration, float freqStart, float freqEnd,
                Wave wave, float amplitude, float attack, float decay)
            {
                int first = Mathf.RoundToInt(start * Rate);
                int count = Mathf.Max(1, Mathf.RoundToInt(duration * Rate));
                float phase = 0f;
                float ratio = freqEnd > 0f && freqStart > 0f ? freqEnd / freqStart : 1f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    float u = i / (float)count;
                    float freq = freqStart * Mathf.Pow(ratio, u);
                    phase += freq / Rate;
                    float env = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
                    if (decay > 0f) env *= Mathf.Exp(-decay * t);
                    if (!_wrap || decay > 0f)
                    {
                        float release = (duration - t) / 0.012f;
                        if (release < 1f) env *= Mathf.Max(0f, release);
                    }
                    Add(first + i, WaveValue(wave, phase) * amplitude * env);
                }
            }

            public void Tone(float start, float duration, float freq,
                Wave wave, float amplitude, float decay)
            {
                Tone(start, duration, freq, 0f, wave, amplitude, 0.004f, decay);
            }

            /// <summary>
            /// Ruido filtrado: coeficiente do passa-baixas desliza de
            /// coeffStart a coeffEnd (0..1; menor = mais grave/abafado).
            /// highPass=true subtrai uma media lenta (chiado/agudo).
            /// </summary>
            public void Noise(float start, float duration, float amplitude,
                float coeffStart, float coeffEnd, bool highPass,
                float attack, float decay)
            {
                int first = Mathf.RoundToInt(start * Rate);
                int count = Mathf.Max(1, Mathf.RoundToInt(duration * Rate));
                float low = 0f, slow = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    float u = i / (float)count;
                    float coeff = Mathf.Lerp(coeffStart, coeffEnd, u);
                    low += coeff * (NextNoise() - low);
                    float value = low;
                    if (highPass)
                    {
                        slow += 0.02f * (low - slow);
                        value = (low - slow) * 1.6f;
                    }
                    float env = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
                    if (decay > 0f) env *= Mathf.Exp(-decay * t);
                    float release = (duration - t) / 0.015f;
                    if (release < 1f) env *= Mathf.Max(0f, release);
                    Add(first + i, value * amplitude * env);
                }
            }

            /// <summary>
            /// Miado sintetizado: contorno de altura sobe-e-desce ("mi-aaa-o"),
            /// vibrato leve e harmonicos ponderados por dois formantes que
            /// deslizam, imitando a boca do gato abrindo e fechando.
            /// baseFreq ~700-850 Hz = gatinho fofo; menor = gato grande.
            /// </summary>
            public void Meow(float start, float duration, float amplitude, float baseFreq)
            {
                int first = Mathf.RoundToInt(start * Rate);
                int count = Mathf.Max(1, Mathf.RoundToInt(duration * Rate));
                float phase = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    float u = i / (float)count;
                    // Contorno: 0,72 -> 1,28 (ataque) -> 1,02 -> 0,60 (queda)
                    float contour;
                    if (u < 0.22f) contour = Mathf.Lerp(0.72f, 1.28f, u / 0.22f);
                    else if (u < 0.55f) contour = Mathf.Lerp(1.28f, 1.02f, (u - 0.22f) / 0.33f);
                    else contour = Mathf.Lerp(1.02f, 0.60f, (u - 0.55f) / 0.45f);
                    float vibrato = 1f + 0.012f * Mathf.Sin(t * 34.5f) * Mathf.Clamp01(u * 3f);
                    float freq = baseFreq * contour * vibrato;
                    phase += freq / Rate;

                    float formant1 = Mathf.Lerp(950f, 620f, u);
                    float formant2 = Mathf.Lerp(1900f, 1350f, u);
                    float value = 0f;
                    for (int k = 1; k <= 6; k++)
                    {
                        float hf = freq * k;
                        float d1 = (hf - formant1) / 520f;
                        float d2 = (hf - formant2) / 720f;
                        float weight = (Mathf.Exp(-d1 * d1) + 0.55f * Mathf.Exp(-d2 * d2) + 0.25f) / k;
                        value += weight * Mathf.Sin(phase * k * 6.2831853f);
                    }
                    float env = Mathf.Clamp01(t / 0.045f);
                    float release = (duration - t) / (duration * 0.35f);
                    if (release < 1f) env *= Mathf.Max(0f, release);
                    Add(first + i, value * amplitude * 0.42f * env);
                }
            }

            /// <summary>
            /// Motor: harmonicos inteiros do fundamental com modulacao de
            /// amplitude "putt-putt" (fundamental/5). Preenche o buffer
            /// inteiro; exige duracao com ciclos inteiros para loop continuo.
            /// </summary>
            public void EngineHarmonics(float fundamental)
            {
                float[] amps = new float[] { 0.52f, 0.30f, 0.16f, 0.08f, 0.045f };
                for (int i = 0; i < _buf.Length; i++)
                {
                    float t = i / (float)Rate;
                    float value = 0f;
                    for (int k = 0; k < amps.Length; k++)
                        value += amps[k] * Mathf.Sin(t * fundamental * (k + 1) * 6.2831853f);
                    float putt = 0.76f + 0.24f * Mathf.Sin(t * fundamental * 0.2f * 6.2831853f - 1.5707963f);
                    _buf[i] += value * putt;
                }
            }

            /// <summary>
            /// Cruza o fim do buffer com o inicio (loops de ruido sem clique).
            /// </summary>
            public void LoopCrossfade(float seconds)
            {
                int n = Mathf.Min(_buf.Length / 2, Mathf.RoundToInt(seconds * Rate));
                for (int i = 0; i < n; i++)
                {
                    float w = i / (float)n;
                    int tail = _buf.Length - n + i;
                    float mixed = _buf[tail] * (1f - w) + _buf[i] * w;
                    _buf[tail] = mixed;
                    _buf[i] = mixed;
                }
            }

            public AudioClip Build(string name)
            {
                // Normaliza so se passar do teto (preserva a dinamica pensada)
                // e aplica micro-fades nas bordas dos clipes que nao sao loop.
                float peak = 0f;
                for (int i = 0; i < _buf.Length; i++)
                {
                    float a = Mathf.Abs(_buf[i]);
                    if (a > peak) peak = a;
                }
                float scale = peak > 0.92f ? 0.92f / peak : 1f;
                int fade = _wrap ? 0 : Mathf.Min(96, _buf.Length / 4);
                for (int i = 0; i < _buf.Length; i++)
                {
                    float v = _buf[i] * scale;
                    if (fade > 0)
                    {
                        if (i < fade) v *= i / (float)fade;
                        int fromEnd = _buf.Length - 1 - i;
                        if (fromEnd < fade) v *= fromEnd / (float)fade;
                    }
                    _buf[i] = v;
                }
                AudioClip clip = AudioClip.Create(name, _buf.Length, 1, Rate, false);
                clip.SetData(_buf, 0);
                return clip;
            }
        }

        static float Note(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        // Sequencia de colcheias: -1 = pausa, -2 = sustenta a nota anterior.
        static void Steps(Synth synth, float stepSeconds, int[] steps,
            Wave wave, float amplitude, float decay)
        {
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] <= 0) continue;
                int length = 1;
                while (i + length < steps.Length && steps[i + length] == -2) length++;
                float duration = stepSeconds * length * 0.94f;
                synth.Tone(i * stepSeconds, duration, Note(steps[i]), wave, amplitude, decay);
                // Oitava acima bem baixinha: brilho de caixinha de musica.
                synth.Tone(i * stepSeconds, duration, Note(steps[i] + 12),
                    Wave.Sine, amplitude * 0.22f, decay * 1.4f);
            }
        }

        static void Arpeggio(Synth synth, float start, float stepSeconds,
            int[] midis, Wave wave, float amplitude, float decay)
        {
            for (int i = 0; i < midis.Length; i++)
                synth.Tone(start + i * stepSeconds, stepSeconds * 3.2f,
                    Note(midis[i]), wave, amplitude, decay);
        }

        // ---------------------------------------------------------------
        // Receitas de cada clipe (geradas uma vez, no Awake)
        // ---------------------------------------------------------------

        static AudioClip[] BuildAllClips()
        {
            var clips = new AudioClip[(int)Sfx.Count];
            Synth s;

            // --- UI ---
            s = new Synth(0.09f, false, 11);
            s.Tone(0f, 0.08f, 880f, 990f, Wave.SoftSquare, 0.16f, 0.003f, 14f);
            clips[(int)Sfx.UiMove] = s.Build("UiMove");

            s = new Synth(0.28f, false, 12);
            s.Tone(0f, 0.16f, Note(76), Wave.Triangle, 0.30f, 9f);       // Mi
            s.Tone(0.08f, 0.20f, Note(83), Wave.Triangle, 0.30f, 8f);    // Si
            clips[(int)Sfx.UiConfirm] = s.Build("UiConfirm");

            s = new Synth(0.22f, false, 13);
            s.Tone(0f, 0.20f, 660f, 440f, Wave.Triangle, 0.28f, 0.004f, 7f);
            clips[(int)Sfx.UiBack] = s.Build("UiBack");

            s = new Synth(0.18f, false, 14);
            s.Tone(0f, 0.09f, 587f, Wave.SoftSquare, 0.16f, 10f);
            s.Tone(0.09f, 0.09f, 587f, Wave.SoftSquare, 0.16f, 10f);
            clips[(int)Sfx.PauseBlip] = s.Build("PauseBlip");

            // --- Contagem / voltas / chegada ---
            s = new Synth(0.30f, false, 21);
            s.Tone(0f, 0.28f, 392f, Wave.SoftSquare, 0.30f, 2.5f);       // Sol grave
            s.Tone(0f, 0.28f, 784f, Wave.Sine, 0.10f, 2.5f);
            clips[(int)Sfx.CountBeep] = s.Build("CountBeep");

            s = new Synth(0.70f, false, 22);
            s.Tone(0f, 0.65f, 784f, Wave.SoftSquare, 0.30f, 1.8f);       // VAI! uma oitava acima
            s.Tone(0f, 0.65f, 1568f, Wave.Sine, 0.12f, 2.2f);
            s.Noise(0f, 0.35f, 0.10f, 0.25f, 0.7f, true, 0.02f, 6f);     // sopro de largada
            clips[(int)Sfx.CountGo] = s.Build("CountGo");

            s = new Synth(0.85f, false, 23);
            Arpeggio(s, 0f, 0.11f, new int[] { 72, 76, 79, 84 }, Wave.Triangle, 0.32f, 5f);
            clips[(int)Sfx.LapJingle] = s.Build("LapJingle");

            s = new Synth(1.05f, false, 24);
            Arpeggio(s, 0f, 0.10f, new int[] { 79, 79, 84, 88 }, Wave.SoftSquare, 0.20f, 4f);
            s.Noise(0f, 0.7f, 0.10f, 0.15f, 0.8f, true, 0.25f, 2f);      // subida de tensao
            s.Tone(0.40f, 0.55f, Note(84), Wave.Triangle, 0.22f, 3f);
            s.Tone(0.40f, 0.55f, Note(88), Wave.Triangle, 0.18f, 3f);
            clips[(int)Sfx.FinalLapSting] = s.Build("FinalLapSting");

            s = new Synth(2.0f, false, 25);
            Arpeggio(s, 0f, 0.13f, new int[] { 72, 76, 79, 84, 79, 84 }, Wave.Triangle, 0.32f, 3.5f);
            s.Tone(0.78f, 1.1f, Note(72), Wave.Triangle, 0.20f, 1.6f);   // acorde final Do maior
            s.Tone(0.78f, 1.1f, Note(76), Wave.Triangle, 0.18f, 1.6f);
            s.Tone(0.78f, 1.1f, Note(79), Wave.Triangle, 0.18f, 1.6f);
            s.Tone(0.78f, 1.1f, Note(84), Wave.Sine, 0.16f, 1.8f);
            s.Noise(0.78f, 0.5f, 0.07f, 0.5f, 0.9f, true, 0.01f, 5f);    // confete
            clips[(int)Sfx.FinishWin] = s.Build("FinishWin");

            s = new Synth(1.7f, false, 26);
            Arpeggio(s, 0f, 0.22f, new int[] { 76, 72, 69, 65 }, Wave.Triangle, 0.28f, 3f);
            s.Tone(0.88f, 0.75f, Note(60), Wave.Triangle, 0.20f, 2f);    // termina em Do: "na proxima!"
            s.Tone(0.88f, 0.75f, Note(64), Wave.Triangle, 0.14f, 2f);
            clips[(int)Sfx.FinishLose] = s.Build("FinishLose");

            s = new Synth(1.5f, false, 27);
            Arpeggio(s, 0f, 0.09f, new int[] { 72, 76, 79, 84, 88, 84 }, Wave.Sine, 0.26f, 4f);
            s.Tone(0.54f, 0.85f, Note(67), Wave.Triangle, 0.16f, 2f);
            s.Tone(0.54f, 0.85f, Note(72), Wave.Triangle, 0.16f, 2f);
            s.Tone(0.54f, 0.85f, Note(76), Wave.Triangle, 0.14f, 2f);
            clips[(int)Sfx.ResultsFanfare] = s.Build("ResultsFanfare");

            // --- Caixinha e roleta ---
            s = new Synth(0.55f, false, 31);
            s.Tone(0f, 0.12f, 520f, 900f, Wave.Sine, 0.22f, 0.003f, 10f); // "pop"
            Arpeggio(s, 0.03f, 0.06f, new int[] { 84, 88, 91, 96 }, Wave.Sine, 0.20f, 9f);
            clips[(int)Sfx.BoxPickup] = s.Build("BoxPickup");

            s = new Synth(0.05f, false, 32);
            s.Tone(0f, 0.045f, 1750f, Wave.SoftSquare, 0.14f, 60f);
            clips[(int)Sfx.RouletteTick] = s.Build("RouletteTick");

            s = new Synth(0.45f, false, 33);
            s.Tone(0f, 0.40f, Note(91), Wave.Sine, 0.26f, 7f);
            s.Tone(0f, 0.40f, Note(96), Wave.Sine, 0.16f, 8f);
            s.Tone(0.07f, 0.35f, Note(88), Wave.Triangle, 0.18f, 7f);
            clips[(int)Sfx.RouletteDone] = s.Build("RouletteDone");

            // --- Itens ---
            // Aguinha azul: jato de agua + bolhinhas subindo (turbo).
            s = new Synth(0.85f, false, 41);
            s.Noise(0f, 0.75f, 0.34f, 0.12f, 0.75f, true, 0.06f, 2.2f);
            s.Tone(0f, 0.70f, 380f, 1250f, Wave.Sine, 0.16f, 0.05f, 1.5f);
            s.Tone(0.10f, 0.16f, 700f, 1150f, Wave.Sine, 0.12f, 0.01f, 12f);
            s.Tone(0.24f, 0.16f, 850f, 1400f, Wave.Sine, 0.12f, 0.01f, 12f);
            s.Tone(0.38f, 0.18f, 1000f, 1650f, Wave.Sine, 0.12f, 0.01f, 12f);
            clips[(int)Sfx.ItemAzul] = s.Build("ItemAguinhaAzul");

            // Aguinha de planta: splash com gotinhas caindo.
            s = new Synth(0.70f, false, 42);
            s.Noise(0f, 0.45f, 0.42f, 0.55f, 0.12f, false, 0.008f, 6f);
            s.Tone(0.05f, 0.14f, 950f, 520f, Wave.Sine, 0.14f, 0.005f, 14f);
            s.Tone(0.16f, 0.14f, 820f, 460f, Wave.Sine, 0.12f, 0.005f, 14f);
            s.Tone(0.28f, 0.16f, 700f, 400f, Wave.Sine, 0.10f, 0.005f, 14f);
            clips[(int)Sfx.ItemPlanta] = s.Build("ItemAguinhaPlanta");

            // Escorregou na poca: apito deslizante de desenho animado + splash.
            s = new Synth(0.85f, false, 43);
            s.Tone(0f, 0.30f, 650f, 1450f, Wave.Sine, 0.24f, 0.02f, 0.5f);
            s.Tone(0.30f, 0.42f, 1450f, 420f, Wave.Sine, 0.24f, 0.01f, 2f);
            s.Noise(0.05f, 0.55f, 0.22f, 0.45f, 0.10f, false, 0.03f, 5f);
            clips[(int)Sfx.PlantaSlip] = s.Build("PlantaSlip");

            // Sache voando: arremesso com assobio subindo.
            s = new Synth(0.55f, false, 44);
            s.Noise(0f, 0.45f, 0.26f, 0.20f, 0.65f, true, 0.04f, 3f);
            s.Tone(0f, 0.42f, 620f, 1180f, Wave.Sine, 0.15f, 0.03f, 1.2f);
            clips[(int)Sfx.SacheLaunch] = s.Build("SacheLaunch");

            // Sache acertou: baque macio + guincho do saquinho apertado.
            s = new Synth(0.55f, false, 45);
            s.Tone(0f, 0.30f, 170f, 58f, Wave.Sine, 0.55f, 0.004f, 11f);
            s.Noise(0f, 0.22f, 0.30f, 0.35f, 0.08f, false, 0.004f, 13f);
            s.Tone(0.03f, 0.22f, 880f, 1420f, Wave.Sine, 0.14f, 0.01f, 9f);
            clips[(int)Sfx.SacheHit] = s.Build("SacheHit");

            // Mao do amor: acorde quente de sino + carinho em arpejo.
            s = new Synth(1.7f, false, 46);
            s.Tone(0f, 1.5f, Note(60), Wave.Sine, 0.20f, 1.8f);
            s.Tone(0f, 1.5f, Note(64), Wave.Sine, 0.17f, 1.9f);
            s.Tone(0f, 1.5f, Note(67), Wave.Sine, 0.15f, 2.0f);
            s.Tone(0f, 1.5f, Note(71), Wave.Sine, 0.11f, 2.1f);
            Arpeggio(s, 0.05f, 0.13f, new int[] { 72, 76, 79, 83, 88 }, Wave.Sine, 0.14f, 4f);
            clips[(int)Sfx.MaoDoAmor] = s.Build("MaoDoAmor");

            // Miado (item): o miazao do Guri + sparkle de encolher os rivais.
            s = new Synth(1.15f, false, 47);
            s.Meow(0f, 0.72f, 0.85f, 700f);
            Arpeggio(s, 0.42f, 0.07f, new int[] { 91, 86, 81, 76 }, Wave.Sine, 0.13f, 8f);
            clips[(int)Sfx.Miado] = s.Build("Miado");

            // Cochilo (uso): cantiga descendo + bocejo.
            s = new Synth(1.25f, false, 48);
            Arpeggio(s, 0f, 0.20f, new int[] { 76, 72, 69 }, Wave.Sine, 0.24f, 2.5f);
            s.Tone(0.45f, 0.65f, 520f, 240f, Wave.Sine, 0.16f, 0.12f, 1.2f);
            clips[(int)Sfx.Cochilo] = s.Build("Cochilo");

            // Cochilo (vitima): dois ronquinhos fofos.
            s = new Synth(1.35f, false, 49);
            s.Noise(0f, 0.42f, 0.40f, 0.06f, 0.03f, false, 0.10f, 2.5f);
            s.Tone(0f, 0.42f, 92f, 74f, Wave.Sine, 0.20f, 0.10f, 2.5f);
            s.Noise(0.62f, 0.48f, 0.34f, 0.05f, 0.03f, false, 0.10f, 2.5f);
            s.Tone(0.62f, 0.48f, 86f, 70f, Wave.Sine, 0.17f, 0.10f, 2.5f);
            clips[(int)Sfx.CochiloHit] = s.Build("CochiloHit");

            // --- Eventos de corrida ---
            s = new Synth(0.32f, false, 51);
            s.Tone(0f, 0.28f, 145f, 52f, Wave.Sine, 0.60f, 0.003f, 13f);
            s.Noise(0f, 0.18f, 0.34f, 0.30f, 0.06f, false, 0.003f, 16f);
            clips[(int)Sfx.Collision] = s.Build("Collision");

            s = new Synth(0.65f, false, 52);
            s.Noise(0f, 0.55f, 0.24f, 0.15f, 0.70f, true, 0.05f, 2.5f);
            Arpeggio(s, 0f, 0.06f, new int[] { 72, 76, 79, 84 }, Wave.Triangle, 0.20f, 6f);
            clips[(int)Sfx.MiniTurbo] = s.Build("MiniTurbo");

            s = new Synth(0.42f, false, 53);
            s.Tone(0f, 0.16f, 622f, Wave.SoftSquare, 0.18f, 4f);
            s.Tone(0.20f, 0.20f, 466f, Wave.SoftSquare, 0.18f, 4f);
            clips[(int)Sfx.WrongWay] = s.Build("WrongWay");

            s = new Synth(0.30f, false, 54);
            s.Tone(0f, 0.14f, Note(79), Wave.Triangle, 0.26f, 8f);
            s.Tone(0.10f, 0.18f, Note(84), Wave.Triangle, 0.26f, 7f);
            clips[(int)Sfx.PositionGain] = s.Build("PositionGain");

            s = new Synth(0.34f, false, 55);
            s.Tone(0f, 0.16f, Note(72), Wave.Triangle, 0.22f, 7f);
            s.Tone(0.12f, 0.20f, Note(67), Wave.Triangle, 0.22f, 6f);
            clips[(int)Sfx.PositionLose] = s.Build("PositionLose");

            s = new Synth(0.95f, false, 56);
            s.Tone(0f, 0.85f, 920f, 300f, Wave.Sine, 0.22f, 0.02f, 1.4f);
            s.Noise(0f, 0.7f, 0.16f, 0.35f, 0.12f, true, 0.05f, 2.5f);
            clips[(int)Sfx.SpinOut] = s.Build("SpinOut");

            s = new Synth(0.60f, false, 57);
            Arpeggio(s, 0f, 0.07f, new int[] { 84, 79, 74, 69, 64 }, Wave.SoftSquare, 0.14f, 6f);
            clips[(int)Sfx.ShrinkDown] = s.Build("ShrinkDown");

            s = new Synth(1.0f, false, 58);
            s.Noise(0f, 0.38f, 0.34f, 0.05f, 0.03f, false, 0.09f, 2.8f);
            s.Tone(0f, 0.38f, 88f, 72f, Wave.Sine, 0.16f, 0.09f, 2.8f);
            clips[(int)Sfx.SleepSnore] = s.Build("SleepSnore");

            // --- Miados ---
            s = new Synth(0.48f, false, 61);
            s.Meow(0f, 0.44f, 0.80f, 800f);
            clips[(int)Sfx.MeowShort] = s.Build("MeowShort");

            // "Mao, mao mao": o miadinho triplo do Guri.
            s = new Synth(1.05f, false, 62);
            s.Meow(0.00f, 0.30f, 0.78f, 760f);
            s.Meow(0.34f, 0.26f, 0.72f, 800f);
            s.Meow(0.64f, 0.36f, 0.78f, 740f);
            clips[(int)Sfx.MeowMaoMao] = s.Build("MeowMaoMao");

            // --- Loops de motor/superficie/brilho ---
            clips[(int)Sfx.EngineLoop] = BuildEngineLoop();
            clips[(int)Sfx.DriftLoop] = BuildDriftLoop();
            clips[(int)Sfx.OffroadLoop] = BuildOffroadLoop();
            clips[(int)Sfx.ShimmerLoop] = BuildShimmerLoop();

            // --- Musicas ---
            clips[(int)Sfx.MusicMenu] = BuildMenuMusic();
            clips[(int)Sfx.MusicRace] = BuildRaceMusic();

            return clips;
        }

        /// <summary>
        /// Motor de brinquedo em loop: fundamental de 60 Hz com harmonicos
        /// inteiros e pulsacao "putt-putt" de 12 Hz. Como 0,5 s contem um
        /// numero inteiro de ciclos de tudo, o loop e perfeitamente continuo;
        /// a velocidade entra pelo pitch da fonte (0,72x parado a ~1,9x turbo).
        /// </summary>
        static AudioClip BuildEngineLoop()
        {
            var s = new Synth(0.5f, true, 71);
            s.EngineHarmonics(60f);
            return s.Build("EngineLoop");
        }

        static AudioClip BuildDriftLoop()
        {
            var s = new Synth(0.7f, true, 72);
            // Chiado de pneu: ruido agudo + assobio discreto ondulando.
            s.Noise(0f, 0.7f, 0.55f, 0.85f, 0.85f, true, 0f, 0f);
            s.Tone(0f, 0.7f, 1350f, Wave.Sine, 0.05f, 0f);
            s.Tone(0f, 0.7f, 1980f, Wave.Sine, 0.03f, 0f);
            s.LoopCrossfade(0.12f);
            return s.Build("DriftLoop");
        }

        static AudioClip BuildOffroadLoop()
        {
            var s = new Synth(0.6f, true, 73);
            // Ronco de grama/terra: ruido bem grave e "fofo".
            s.Noise(0f, 0.6f, 0.85f, 0.045f, 0.045f, false, 0f, 0f);
            s.Tone(0f, 0.6f, 50f, Wave.Sine, 0.12f, 0f);
            s.LoopCrossfade(0.15f);
            return s.Build("OffroadLoop");
        }

        static AudioClip BuildShimmerLoop()
        {
            // Arpejo de sininhos em Do maior, 2 s, caudas envolvem o loop.
            var s = new Synth(2.0f, true, 74);
            Arpeggio(s, 0f, 0.25f, new int[] { 84, 88, 91, 95, 91, 88, 84, 79 },
                Wave.Sine, 0.16f, 3.2f);
            return s.Build("ShimmerLoop");
        }

        // ---------------------------------------------------------------
        // Musica: melodias geradas (Do maior, clima de quintal)
        // ---------------------------------------------------------------

        /// <summary>
        /// Tema da corrida: 8 compassos a 138 bpm, progressao
        /// Do - Fa - Do - Sol - Lam - Fa - Do - Sol, melodia saltitante em
        /// triangulo, baixo pulando oitava/quinta, bumbo, caixa e chimbal
        /// sintetizados. Loop de ~13,9 s sem emenda (caudas envolvem).
        /// </summary>
        static AudioClip BuildRaceMusic()
        {
            const float beat = 60f / 138f;
            const float eighth = beat * 0.5f;
            var s = new Synth(beat * 32f, true, 81); // 8 compassos 4/4

            int[] melody = new int[]
            {
                76, 79, 84, -1, 79, 76, 74, 76,   // Do
                77, 81, 79, 77, 76, 77, 74, -1,   // Fa
                76, 79, 84, -1, 83, 79, 81, 79,   // Do
                74, 79, 83, -1, 81, 79, 78, 79,   // Sol
                81, 79, 76, 72, 74, 76, 79, -1,   // Lam
                77, 81, 84, -1, 81, 77, 79, 81,   // Fa
                79, 76, 72, 76, 77, 74, 76, -1,   // Do
                71, 74, 79, 83, 84, -2, -2, -1    // Sol -> Do (volta ao inicio)
            };
            Steps(s, eighth, melody, Wave.Triangle, 0.30f, 2.2f);

            int[] roots = new int[] { 48, 53, 48, 55, 57, 53, 48, 55 };
            bool[] minor = new bool[] { false, false, false, false, true, false, false, false };
            for (int bar = 0; bar < 8; bar++)
            {
                float barStart = bar * beat * 4f;
                int root = roots[bar];
                // Baixo: raiz, oitava, quinta, oitava (colcheias pares).
                int[] bassPattern = new int[] { 0, 12, 7, 12 };
                for (int i = 0; i < 4; i++)
                    s.Tone(barStart + i * beat, beat * 0.92f, Note(root + bassPattern[i]),
                        Wave.Triangle, 0.34f, 2.6f);
                // Acordes curtinhos nos tempos 2 e 4 (contratempo alegre).
                int third = minor[bar] ? 3 : 4;
                for (int hit = 0; hit < 2; hit++)
                {
                    float at = barStart + (hit * 2 + 1) * beat + eighth;
                    s.Tone(at, eighth * 0.9f, Note(root + 24), Wave.SoftSquare, 0.055f, 9f);
                    s.Tone(at, eighth * 0.9f, Note(root + 24 + third), Wave.SoftSquare, 0.05f, 9f);
                    s.Tone(at, eighth * 0.9f, Note(root + 31), Wave.SoftSquare, 0.05f, 9f);
                }
                // Bateria: bumbo nos tempos, caixa no 2 e 4, chimbal no contratempo.
                for (int i = 0; i < 4; i++)
                {
                    float at = barStart + i * beat;
                    s.Tone(at, 0.14f, 125f, 46f, Wave.Sine, 0.42f, 0.002f, 16f);
                    s.Noise(at + eighth, 0.05f, 0.10f, 0.9f, 0.9f, true, 0.002f, 45f);
                    if (i == 1 || i == 3)
                        s.Noise(at, 0.11f, 0.20f, 0.55f, 0.35f, true, 0.002f, 26f);
                }
            }
            return s.Build("MusicRace");
        }

        /// <summary>
        /// Tema do menu: 4 compassos a 104 bpm, caixinha de musica sobre
        /// Do - Fa - Lam - Sol, sem bateria. Loop de ~9,2 s.
        /// </summary>
        static AudioClip BuildMenuMusic()
        {
            const float beat = 60f / 104f;
            const float eighth = beat * 0.5f;
            var s = new Synth(beat * 16f, true, 82); // 4 compassos 4/4

            int[] melody = new int[]
            {
                76, -1, 79, -1, 84, -1, 79, -1,   // Do
                81, -1, 77, -1, 81, -1, 79, -1,   // Fa
                76, -1, 81, -1, 79, -1, 76, -1,   // Lam
                74, -1, 71, -1, 74, -2, -1, -1    // Sol
            };
            Steps(s, eighth, melody, Wave.Sine, 0.30f, 3.4f);

            int[] roots = new int[] { 48, 53, 57, 55 };
            bool[] minor = new bool[] { false, false, true, false };
            for (int bar = 0; bar < 4; bar++)
            {
                float barStart = bar * beat * 4f;
                int root = roots[bar];
                int third = minor[bar] ? 3 : 4;
                // Baixo macio em semibreves + acorde-colchao bem baixinho.
                s.Tone(barStart, beat * 1.9f, Note(root), Wave.Triangle, 0.26f, 0.7f);
                s.Tone(barStart + beat * 2f, beat * 1.9f, Note(root + 7), Wave.Triangle, 0.20f, 0.7f);
                s.Tone(barStart, beat * 3.9f, Note(root + 24), Wave.Sine, 0.055f, 0.35f);
                s.Tone(barStart, beat * 3.9f, Note(root + 24 + third), Wave.Sine, 0.05f, 0.35f);
                s.Tone(barStart, beat * 3.9f, Note(root + 31), Wave.Sine, 0.045f, 0.35f);
            }
            return s.Build("MusicMenu");
        }
    }
}
