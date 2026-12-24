using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Monta o jogo inteiro por codigo ao abrir a cena principal:
    /// camera, pista, itens, karts e corrida. Nenhum prefab e necessario.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        static bool _started;

        // Sem recarregar o dominio (Enter Play Mode Options no editor), o
        // estatico sobreviveria entre sessoes e o jogo nao montaria na
        // segunda vez. Zera antes de qualquer cena carregar.
        // Nota: os caches estaticos (materiais/malhas do Visuals, instancia
        // do GameAudio) NAO sao zerados aqui de proposito; eles sobrevivem
        // a sessao e as checagens de fake-null recriam o que tiver morrido.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStarted() { _started = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (_started) return;
            // NAO marcar _started aqui: o Awake roda dentro do AddComponent
            // e se destruiria achando que e duplicado (o jogo nunca montava
            // se a cena nao tivesse o Bootstrap). Quem marca e o Awake.
            var go = new GameObject("KartFamiliaBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            // A cena ja tem um Bootstrap E o AutoStart cria outro: sem esta
            // trava o jogo inteiro era montado duas vezes (duas cameras,
            // dois AudioListeners, dois menus). A primeira instancia vence.
            if (_started)
            {
                Destroy(gameObject);
                return;
            }
            // _started so vira true depois que camera/sol/listener nascem:
            // se essa etapa falhar, outro Bootstrap (cena x AutoStart)
            // ainda pode tentar montar o jogo em vez de desistir.

            ChaseCamera chase = null;
            GameObject fallbackSun = null;
            Light fallbackLight = null;
            try
            {
                // ORDEM A PROVA DE TELA PRETA (bug do Android, build #2):
                // camera e luz nascem PRIMEIRO, com cor de ceu. Se qualquer
                // etapa seguinte falhar, o jogador ve ceu + aviso na tela,
                // nunca um preto sem explicacao. Cada etapa vai isolada em
                // try/catch: uma falha nao derruba as outras.
                var camGo = new GameObject("CameraPrincipal");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                // Ceu pastel de diorama, um tom mais fundo que a neblina para
                // as nuvens brancas e montanhas se destacarem, mas perto o
                // bastante para o horizonte nao mostrar costura
                // Mesma cor do horizonte da cupula de ceu e perto da
                // neblina: se a cupula nao carregar, o fundo continua
                // sendo o ceu creme-azulado do diorama, sem costura
                cam.backgroundColor = new Color(0.86f, 0.90f, 0.96f);
                // FOV mais fechado: sensacao de maquete fotografada de perto
                cam.fieldOfView = 55f;
                cam.allowHDR = false; // built-in: HDR so custaria banda no celular
                cam.allowMSAA = true;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 700f;
                cam.cullingMask = ~0;
                cam.enabled = true;
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 26f, -34f);
                camGo.transform.LookAt(Vector3.zero);
                chase = camGo.AddComponent<ChaseCamera>();

                // Sol de reserva: o TrackBuilder cria o sol "oficial"; se ele
                // falhar no meio, esta luz garante cena iluminada mesmo assim.
                // (Se os dois existirem, o reserva se apaga no fim do Awake.)
                fallbackSun = new GameObject("SolReserva");
                fallbackLight = fallbackSun.AddComponent<Light>();
                fallbackLight.type = LightType.Directional;
                // Identico ao sol oficial do TrackBuilder (angulo,
                // cor, intensidade, sombra): se a pista falhar, a
                // cena que sobra tem a mesma tarde dourada, nao uma
                // luz de emergencia com outra cara.
                fallbackLight.intensity = 1.32f;
                fallbackLight.color = new Color(1f, 0.90f, 0.74f);
                fallbackLight.shadows = LightShadows.Soft;
                fallbackLight.shadowStrength = 0.62f;
                fallbackLight.shadowBias = 0.03f;
                fallbackLight.shadowNormalBias = 0.40f;
                fallbackSun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

                var audio = new GameObject("AudioListener");
                audio.AddComponent<AudioListener>();

            }
            catch (System.Exception e)
            {
                // Sem camera nao ha jogo: registra, libera a trava para
                // outra instancia tentar e nao segue para as etapas.
                Debug.LogException(e);
                _bootErrors += "[camera] " + e.GetType().Name
                    + ": " + e.Message + "\n";
                _started = false;
                return;
            }
            _started = true;

            // Entrada explicita (build #10: toque morto no Android):
            // multitoque ligado e toque emulando mouse, para os tres
            // caminhos de leitura (dedo, mouse, IMGUI) terem chance.
            try
            {
                Input.multiTouchEnabled = true;
                Input.simulateMouseWithTouches = true;
            }
            catch (System.Exception e) { Debug.LogException(e); }

            TryStage("qualidade", ApplyAdaptiveQuality);
            // Governador de qualidade: so ABAIXA o nivel se o aparelho
            // nao sustentar o ritmo (nunca sobe no meio da corrida).
            TryStage("governador", () =>
                gameObject.AddComponent<QualityGovernor>());

            var track = new TrackSpline();
            TryStage("pista", () =>
            {
                var world = new GameObject("Mundo");
                TrackBuilder.Build(track, world.transform);
            });
            // O sol reserva so fica se for a UNICA luz direcional: se o
            // TrackBuilder criou o sol oficial (mesmo falhando depois),
            // dois sois lavavam a cena e dobravam o passe de sombras.
            if (fallbackSun != null)
            {
                bool otherSun = false;
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light != null && light != fallbackLight
                        && light.type == LightType.Directional)
                        otherSun = true;
                if (otherSun) Destroy(fallbackSun);
            }

            TryStage("vinheta", () => gameObject.AddComponent<VignetteOverlay>());

            // Som e musica 100% sintetizados em codigo (sem arquivos).
            TryStage("audio", () =>
            {
                GameAudio.Initialize();
                GameAudio.StartMenuMusic();
            });

            // A corrida/menu nasce mesmo se a pista falhou: o menu IMGUI
            // aparece e o aviso de erro explica o que houve.
            TryStage("corrida", () =>
            {
                var kartRoot = new GameObject("Karts");
                var raceGo = new GameObject("Corrida");
                var items = raceGo.AddComponent<ItemManager>();
                var race = raceGo.AddComponent<RaceManager>();
                race.Init(track, items, chase, kartRoot.transform);
            });
        }

        // Erros de boot mostrados na tela (diagnostico sem cabo/logcat).
        static string _bootErrors = "";

        static bool TryStage(string name, System.Action stage)
        {
            try
            {
                stage();
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                _bootErrors += "[" + name + "] " + e.GetType().Name
                    + ": " + e.Message + "\n";
                return false;
            }
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(_bootErrors)) return;
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = -100; // por cima de tudo
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.Max(14, Screen.height / 36);
            style.normal.textColor = Color.white;
            style.wordWrap = true;
            float w = Screen.width * 0.92f;
            float h = Screen.height * 0.34f;
            var rect = new Rect((Screen.width - w) / 2f, 12f, w, h);
            GUI.color = new Color(0.55f, 0.08f, 0.08f, 0.92f);
            GUI.Box(rect, "");
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 14f, rect.y + 10f,
                    rect.width - 28f, rect.height - 20f),
                "Ops! Algo falhou ao montar o jogo. Manda uma foto desta tela:\n"
                + _bootErrors, style);
        }

        // true se o aparelho e celular (definido em ApplyAdaptiveQuality;
        // o QualityGovernor le daqui para saber a escada de niveis).
        internal static bool MobileQuality;

        /// <summary>
        /// Qualidade inicial. Sem QualitySettings.asset no repo, tudo e
        /// definido aqui em runtime (a etapa ja roda isolada em TryStage:
        /// se algo falhar, o erro aparece no aviso e o jogo monta igual).
        /// Comeca no nivel 0 (o mais bonito) e o QualityGovernor desce a
        /// escada sozinho se o aparelho nao aguentar: comecar bonito e
        /// descer e melhor que comecar feio num aparelho forte.
        /// </summary>
        static void ApplyAdaptiveQuality()
        {
            bool mobile = Application.isMobilePlatform
                || Application.platform == RuntimePlatform.Android
                || Application.platform == RuntimePlatform.IPhonePlayer;
            MobileQuality = mobile;
            QualitySettings.vSyncCount = mobile ? 0 : 1;
            Application.targetFrameRate = mobile ? 60 : -1;
            // Uma unica luz direcional na cena inteira (sol; o reserva se
            // apaga): pixelLightCount baixo nao muda um pixel e corta o
            // custo de luzes extras que nao existem.
            QualitySettings.pixelLightCount = mobile ? 1 : 2;
            QualitySettings.lodBias = mobile ? 1.0f : 1.4f;
            QualitySettings.maximumLODLevel = 0;
            // Sem limite de mipmap: as texturas procedurais sao pequenas
            // (<=256px) e o quadriculado/grama precisam da resolucao cheia
            // de perto; quem protege o desempenho e o teto de resolucao.
            QualitySettings.globalTextureMipmapLimit = 0;
            // Anisotropia forcada: a pista e vista em angulo rasante o
            // tempo todo, e sem ela o asfalto/grama vira sopa a 20m.
            // Teto de 8x (minimo 2x) segura o custo de amostragem.
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(2, 8);
            // Sem sistema de particulas e sem sondas de reflexao na cena:
            // nao pagar por nenhum dos dois.
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.streamingMipmapsActive = false;
            // StableFit: sombra nao "nada" enquanto a camera se move
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowNearPlaneOffset = 2f;
            ApplyQualityTier(0);
            if (mobile)
            {
                // SEM teto de resolucao via Screen.SetResolution: na
                // build #9 ele deslocava o toque na vertical no
                // Android (tocar em CORRER selecionava o cartao logo
                // acima, a Eduarda) — posicao de toque/IMGUI e
                // Screen.width/height caiam em espacos diferentes.
                // Desempenho quem protege e o QualityGovernor
                // (MSAA/sombras), nao a resolucao.
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                // Paisagem dos dois lados (virar o celular nao inverte o
                // jogo de cabeca para baixo nem trava num lado so).
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }

        /// <summary>
        /// Escada de qualidade (0 = mais bonito). So o QualityGovernor
        /// desce; nada sobe de volta durante a sessao, para o visual nao
        /// ficar oscilando no meio da corrida. Ordem dos cortes: primeiro
        /// o MSAA (custo de banda em tela cheia), depois resolucao/
        /// distancia da sombra, por ultimo sombra dura.
        /// Nivel 0 no celular: MSAA 4x + sombra High a 90m/2 cascatas.
        /// A cena e low-poly, forward, com resolucao teto de 1920 e um
        /// punhado de transparentes; em GPU tile-based o MSAA 4x sai
        /// barato e e o que mais vende o brinquedo (aresta macia em
        /// tudo). Se o aparelho for fraco, o governador desce em
        /// segundos, ainda no menu/largada.
        /// </summary>
        internal static void ApplyQualityTier(int tier)
        {
            bool mobile = MobileQuality;
            switch (tier)
            {
                case 0:
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = mobile ? 90f : 180f;
                    QualitySettings.shadowCascades = mobile ? 2 : 4;
                    break;
                case 1:
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = mobile ? 90f : 150f;
                    QualitySettings.shadowCascades = mobile ? 2 : 4;
                    break;
                case 2:
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = mobile ? 75f : 110f;
                    QualitySettings.shadowCascades = 2;
                    break;
                case 3:
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = mobile ? 60f : 85f;
                    QualitySettings.shadowCascades = 2;
                    break;
                default:
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = mobile ? 45f : 60f;
                    QualitySettings.shadowCascades = 1;
                    break;
            }
        }
    }

    /// <summary>
    /// Governador de qualidade por FPS: mede o tempo medio de frame em
    /// janelas de 1,5s (depois de 1,5s de aquecimento do boot) e desce
    /// um nivel da escada do GameBootstrap quando o aparelho nao
    /// sustenta ~49fps. Histerese: janela ruim isolada (engasgo de
    /// carregamento, notificacao) nao derruba a qualidade; sao duas
    /// janelas ruins seguidas, ou uma muito ruim (abaixo de ~38fps),
    /// com 3s de respiro entre descidas para medir o efeito da anterior.
    /// Nunca sobe de nivel: visual estavel vale mais que recuperar um
    /// degrau e oscilar. Sem alocacao por frame.
    /// </summary>
    public class QualityGovernor : MonoBehaviour
    {
        const int MaxTier = 4;
        const float WarmupSeconds = 1.5f;
        const float WindowSeconds = 1.5f;
        const float BadFrameMs = 20.5f;    // abaixo de ~49fps sustentado
        const float SevereFrameMs = 26f;   // abaixo de ~38fps: desce ja
        const float CooldownSeconds = 3f;

        int _tier;
        float _elapsed;
        float _windowTime;
        float _windowFrameMs;
        int _windowFrames;
        int _badWindows;
        float _cooldown;

        void Update()
        {
            if (_tier >= MaxTier) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.25f) return; // pausa/engasgo isolado
            _elapsed += dt;
            if (_elapsed < WarmupSeconds) return;
            if (_cooldown > 0f)
            {
                _cooldown -= dt;
                return;
            }
            _windowTime += dt;
            _windowFrameMs += dt * 1000f;
            _windowFrames++;
            if (_windowTime < WindowSeconds) return;
            float avgMs = _windowFrameMs / Mathf.Max(1, _windowFrames);
            _windowTime = 0f;
            _windowFrameMs = 0f;
            _windowFrames = 0;
            if (avgMs > SevereFrameMs) _badWindows = 2;
            else if (avgMs > BadFrameMs) _badWindows++;
            else _badWindows = 0;
            if (_badWindows < 2) return;
            // O ultimo degrau (sombra dura/baixa) e perda visual grande:
            // so desce para ele com engasgo severo, nao com lentidao
            // moderada (que pode ser so a taxa da tela).
            if (_tier == MaxTier - 1 && avgMs <= SevereFrameMs)
            {
                _badWindows = 0;
                return;
            }
            _badWindows = 0;
            _tier++;
            _cooldown = CooldownSeconds;
            try
            {
                GameBootstrap.ApplyQualityTier(_tier);
                Debug.Log("[qualidade] nivel " + _tier
                    + " (frame medio " + avgMs.ToString("0.0") + "ms)");
            }
            catch (System.Exception e)
            {
                // Qualidade e enfeite: se o aparelho recusar o ajuste,
                // segue no nivel atual e para de tentar.
                Debug.LogException(e);
                _tier = MaxTier;
            }
        }
    }

    /// <summary>
    /// Vinheta suave desenhada por cima da tela: escurece so os cantos e
    /// reforca a sensacao de maquete/diorama fotografado. Sem pos-processamento,
    /// so uma textura radial gerada por codigo.
    /// </summary>
    public class VignetteOverlay : MonoBehaviour
    {
        Texture2D _tex;

        void EnsureTexture()
        {
            if (_tex != null) return;
            const int size = 256;
            _tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (float)(size - 1) * 2f - 1f;
                    float dy = y / (float)(size - 1) * 2f - 1f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((dist - 0.86f) / 0.52f);
                    // Vinheta leve e quente: emoldura a maquete sem
                    // escurecer HUD nem apagar o pastel dos cantos
                    alpha = alpha * alpha * 0.17f;
                    _tex.SetPixel(x, y, new Color(0.16f, 0.10f, 0.20f, alpha));
                }
            _tex.Apply();
            _tex.wrapMode = TextureWrapMode.Clamp;
        }

        void OnGUI()
        {
            EnsureTexture();
            // O HUD deixa GUI.matrix escalada; a vinheta e tela cheia crua.
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = 50; // atras do HUD/menus
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _tex);
        }
    }
}
