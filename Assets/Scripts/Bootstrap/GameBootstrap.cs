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
            // Ceu pastel de diorama, casando com a neblina
            cam.backgroundColor = new Color(0.58f, 0.80f, 0.97f);
            // FOV mais fechado: sensacao de maquete fotografada de perto
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 760f;
            camGo.tag = "MainCamera";
            var chase = camGo.AddComponent<ChaseCamera>();
            gameObject.AddComponent<VignetteOverlay>();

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
            // AA leve no celular: bordas macias fazem parte do visual de brinquedo
            QualitySettings.antiAliasing = mobile ? 2 : 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = mobile ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.shadowDistance = mobile ? 110f : 200f;
            QualitySettings.shadowNearPlaneOffset = 2f;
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
                    float alpha = Mathf.Clamp01((dist - 0.72f) / 0.62f);
                    alpha = alpha * alpha * 0.34f;
                    _tex.SetPixel(x, y, new Color(0.10f, 0.14f, 0.28f, alpha));
                }
            _tex.Apply();
            _tex.wrapMode = TextureWrapMode.Clamp;
        }

        void OnGUI()
        {
            EnsureTexture();
            GUI.depth = 50; // atras do HUD/menus
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _tex);
        }
    }
}
