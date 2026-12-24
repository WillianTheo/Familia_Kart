using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Metodos de build chamaveis em batch mode (Unity Build Automation / CI):
///   Unity -batchmode -quit -projectPath . -executeMethod BuildScripts.BuildAndroidApk
/// Prioridade do projeto: Android (APK instalavel e AAB), depois PC/WebGL.
///
/// ICONE NO BUILD PADRAO DO BUILD AUTOMATION:
/// O target Android padrao do dashboard NAO chama nenhum metodo daqui, entao
/// sem hook o APK sairia com o icone padrao do Unity (o PNG do icone nem
/// existe no repositorio: ele e gerado do base64). Para o icone entrar,
/// cole exatamente isto no campo "Pre-Export Method Name" das Advanced
/// settings do build target no dashboard:
///
///     BuildScripts.PreExport
///
/// Como rede de seguranca, IconBuildPreprocess (abaixo) tambem aplica o
/// icone em qualquer build de player, mesmo se o hook nao for configurado.
/// Os dois caminhos sao idempotentes e nenhum deles derruba o build se o
/// icone falhar: registram aviso no log e o build segue (com icone padrao).
/// </summary>
public static class BuildScripts
{
    const string IconAssetPath = "Assets/Icons/AppIcon.png";
    const string IconB64Path = "Assets/Icons/AppIcon.png.b64.txt";

    static string[] Scenes
    {
        get { return new[] { "Assets/Scenes/Main.unity" }; }
    }

    static string OutputDir(string sub)
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Build", sub);
        Directory.CreateDirectory(dir);
        return dir;
    }

    // ---------- Icone do app ----------

    /// <summary>
    /// Hook de Pre-Export do Unity Build Automation (campo "Pre-Export
    /// Method Name": BuildScripts.PreExport). Roda no editor da nuvem
    /// depois da compilacao dos scripts e antes da exportacao do player,
    /// entao as mudancas em PlayerSettings valem para esse build.
    /// Nunca lanca excecao: se algo der errado, loga e o build continua.
    /// </summary>
    public static void PreExport()
    {
        try
        {
            ApplyIcon();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[KartFamilia] PreExport: nao consegui aplicar o icone, " +
                             "o build segue com o icone padrao. Motivo: " + e.Message);
        }
    }

    // O repositorio guarda so texto: o icone vive em base64
    // (Assets/Icons/AppIcon.png.b64.txt) e o PNG e regenerado aqui,
    // antes de cada build. O .png local continua funcionando igual.
    // Retorna a textura importada, ou null se nao deu (sem lancar).
    static Texture2D EnsureIconTexture()
    {
        string iconsDir = Path.Combine(Application.dataPath, "Icons");
        string b64Path = Path.Combine(iconsDir, "AppIcon.png.b64.txt");
        string pngPath = Path.Combine(iconsDir, "AppIcon.png");
        if (!File.Exists(b64Path))
        {
            Debug.LogWarning("[KartFamilia] Icone: " + IconB64Path + " nao encontrado.");
            return null;
        }

        string b64 = File.ReadAllText(b64Path)
            .Replace("\r", "").Replace("\n", "").Replace(" ", "").Trim();
        byte[] png = Convert.FromBase64String(b64);

        // So reescreve/reimporta se o PNG em disco for diferente do base64:
        // PreExport + preprocess + Run podem chamar isto varias vezes no
        // mesmo build, e reimportar a toa no meio do build e ruido.
        bool upToDate = false;
        if (File.Exists(pngPath))
        {
            byte[] current = File.ReadAllBytes(pngPath);
            if (current.Length == png.Length)
            {
                upToDate = true;
                for (int i = 0; i < png.Length; i++)
                    if (current[i] != png[i]) { upToDate = false; break; }
            }
        }
        if (!upToDate)
        {
            Directory.CreateDirectory(iconsDir);
            File.WriteAllBytes(pngPath, png);
            AssetDatabase.ImportAsset(IconAssetPath, ImportAssetOptions.ForceUpdate);
        }

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
        if (icon == null && upToDate)
        {
            // PNG ja estava em disco mas fora do AssetDatabase (ex.: clone
            // novo com o .meta orfao): importa e tenta de novo.
            AssetDatabase.ImportAsset(IconAssetPath, ImportAssetOptions.ForceUpdate);
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
        }
        if (icon == null)
        {
            Debug.LogWarning("[KartFamilia] Icone: nao consegui importar " + IconAssetPath + ".");
            return null;
        }

        // Icone sem compressao e em tamanho cheio: os slots de icone sao
        // gerados a partir desta textura, entao ela e a fonte de qualidade.
        var importer = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
        if (importer != null &&
            (importer.textureCompression != TextureImporterCompression.Uncompressed ||
             importer.maxTextureSize < 1024))
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
        }
        return icon;
    }

    // PlayerSettings.SetIcons so atribui se o array tiver EXATAMENTE o
    // tamanho de GetIconSizes para a plataforma (um array de 1 textura e
    // ignorado em silencio). Preenchemos todos os slots com o mesmo PNG
    // 1024x1024 e o Unity reduz para cada tamanho.
    static void SetLegacyIcons(NamedBuildTarget target, Texture2D icon)
    {
        try
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes == null || sizes.Length == 0) return;
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
        }
        catch (Exception e)
        {
            // Plataforma sem suporte instalado neste editor cai aqui ou e
            // ignorada pelo SetIcons; nao e motivo para falhar o build.
            Debug.LogWarning("[KartFamilia] Icone: falha ao aplicar em " + target +
                             ": " + e.Message);
        }
    }

    static void ApplyIcon()
    {
        Texture2D icon = null;
        try { icon = EnsureIconTexture(); }
        catch (Exception e)
        {
            Debug.LogWarning("[KartFamilia] Icone: falha ao gerar o PNG do base64: " + e.Message);
        }
        if (icon == null) return;

        SetLegacyIcons(NamedBuildTarget.Android, icon);
        SetLegacyIcons(NamedBuildTarget.Standalone, icon);
        SetLegacyIcons(NamedBuildTarget.iOS, icon);

#if UNITY_ANDROID
        // Icone adaptativo (Android 8+): sem ele, alguns launchers mostram
        // o icone legado encolhido num fundo branco. Usamos a mesma arte
        // nas duas camadas (fundo e frente): a mascara do launcher recorta
        // o centro (o Guri no kart) e, se a frente encolher, o fundo e a
        // mesma cena, sem borda estranha. Conferir o recorte no aparelho.
        // UnityEditor.Android so existe com o Android Build Support, por
        // isso o #if: em build de outra plataforma esta parte some e o
        // icone legado acima continua valendo.
        try
        {
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (slots != null && slots.Length > 0)
            {
                for (int i = 0; i < slots.Length; i++)
                    slots[i].SetTextures(new[] { icon, icon });
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[KartFamilia] Icone adaptativo nao aplicado " +
                             "(segue so o legado): " + e.Message);
        }
#endif

        Debug.Log("[KartFamilia] Icone aplicado a partir de " + IconB64Path + ".");
    }

    // ---------- Build generico ----------

    static void Run(BuildTarget target, string outputPath, BuildOptions options = BuildOptions.None)
    {
        PreExport(); // icone; nunca lanca
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = outputPath,
            target = target,
            options = options,
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Build falhou: " + report.summary.result + " (" + report.summary.totalErrors + " erros)");
            // Pensado para batch mode/CI: codigo de saida != 0 marca o
            // build como falho no Build Automation. Nao chamar Run de
            // dentro do editor interativo sem querer fechar o Unity.
            EditorApplication.Exit(1);
            return; // Exit pode nao interromper na hora; sem isto o log abaixo diria "Build OK"
        }
        Debug.Log("Build OK: " + outputPath + " (" + report.summary.totalSize + " bytes)");
    }

    // ---------- Android (prioridade) ----------

    static void ConfigureAndroid(bool appBundle)
    {
        EditorUserBuildSettings.buildAppBundle = appBundle;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        // targetSdkVersion fica no automatico (maior SDK instalado no
        // editor da nuvem): fixar um numero aqui pode pedir um SDK que a
        // imagem do Build Automation nao tem e quebrar o build.
    }

    public static void BuildAndroidApk()
    {
        PlayerSettings.Android.useCustomKeystore = false; // debug keystore: instala direto
        ConfigureAndroid(false);
        Run(BuildTarget.Android, Path.Combine(OutputDir("Android"), "KartDaFamilia.apk"));
    }

    public static void BuildAndroidAab()
    {
        // Nao forca debug keystore: AAB e o formato da Play Store, entao
        // usa a keystore configurada no projeto/dashboard se houver uma;
        // sem nenhuma, o Unity assina com a de debug (a Play recusa, mas
        // serve para testar o pacote). Publicar exige keystore de release.
        ConfigureAndroid(true);
        Run(BuildTarget.Android, Path.Combine(OutputDir("Android"), "KartDaFamilia.aab"));
    }

    // ---------- PC / Web (depois) ----------

    public static void BuildWindows()
    {
        Run(BuildTarget.StandaloneWindows64,
            Path.Combine(OutputDir("Windows"), "KartDaFamilia.exe"));
    }

    public static void BuildWebGL()
    {
        Run(BuildTarget.WebGL, OutputDir("WebGL"));
    }

    // ---------- iOS (futuro; exige conta Apple Developer) ----------

    public static void BuildIOS()
    {
        Run(BuildTarget.iOS, OutputDir("iOS"));
    }
}

/// <summary>
/// Rede de seguranca do icone: roda no inicio de QUALQUER build de player
/// (inclusive o build padrao do Build Automation, mesmo se o campo
/// Pre-Export do dashboard ficar vazio, e builds locais pelo editor).
/// O caminho principal continua sendo o hook BuildScripts.PreExport, que
/// roda antes da exportacao; este aqui e idempotente e tambem nao lanca.
/// </summary>
public class IconBuildPreprocess : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        BuildScripts.PreExport();
    }
}
