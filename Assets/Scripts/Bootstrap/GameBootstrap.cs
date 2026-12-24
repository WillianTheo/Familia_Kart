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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (_started) return;
            _started = true;
            var go = new GameObject("KartFamiliaBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            ApplyAdaptiveQuality();

            var track = new TrackSpline();

            var world = new GameObject("Mundo");
            TrackBuilder.Build(track, world.transform);

            var camGo = new GameObject("CameraPrincipal");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.70f, 0.95f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 700f;
            camGo.tag = "MainCamera";
            var chase = camGo.AddComponent<ChaseCamera>();

            var audio = new GameObject("AudioListener");
            audio.AddComponent<AudioListener>();

            var kartRoot = new GameObject("Karts");
            var raceGo = new GameObject("Corrida");
            var items = raceGo.AddComponent<ItemManager>();
            var race = raceGo.AddComponent<RaceManager>();
            race.Init(track, items, chase, kartRoot.transform);
        }

        /// <summary>
        /// Qualidade adaptativa: Android/celular com sombras leves e resolucao
        /// controlada; PC com tudo no alto. Ajusta tambem pelo desempenho inicial.
        /// </summary>
        static void ApplyAdaptiveQuality()
        {
            bool mobile = Application.isMobilePlatform
                || Application.platform == RuntimePlatform.Android
                || Application.platform == RuntimePlatform.IPhonePlayer;
            QualitySettings.vSyncCount = mobile ? 0 : 1;
            Application.targetFrameRate = mobile ? 60 : -1;
            QualitySettings.antiAliasing = mobile ? 0 : 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = mobile ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.shadowDistance = mobile ? 90f : 180f;
            QualitySettings.shadowCascades = mobile ? 2 : 4;
            QualitySettings.pixelLightCount = mobile ? 1 : 4;
            QualitySettings.lodBias = mobile ? 0.8f : 1.4f;
            QualitySettings.maximumLODLevel = 0;
            if (mobile)
            {
                // Limita a resolucao de renderizacao em telas muito densas.
                float maxDim = 1920f;
                float scale = Mathf.Min(1f, maxDim / Mathf.Max(Screen.width, Screen.height));
                if (scale < 1f)
                    Screen.SetResolution(Mathf.RoundToInt(Screen.width * scale),
                        Mathf.RoundToInt(Screen.height * scale), true);
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                Screen.orientation = ScreenOrientation.LandscapeLeft;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
            }
        }
    }
}
