using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Metodos de build chamaveis em batch mode (Unity Build Automation / CI):
///   Unity -batchmode -quit -projectPath . -executeMethod BuildScripts.BuildAndroidApk
/// Prioridade do projeto: Android (APK instalavel e AAB), depois PC/WebGL.
/// </summary>
public static class BuildScripts
{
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

    // O repositorio guarda so texto: o icone vive em base64
    // (Assets/Icons/AppIcon.png.b64.txt) e o PNG e regenerado aqui,
    // antes de cada build. O .png local continua funcionando igual.
    static void EnsureIconPng()
    {
        string iconsDir = Path.Combine(Application.dataPath, "Icons");
        string b64Path = Path.Combine(iconsDir, "AppIcon.png.b64.txt");
        if (!File.Exists(b64Path)) return;
        try
        {
            string b64 = File.ReadAllText(b64Path)
                .Replace("\r", "").Replace("\n", "").Replace(" ", "").Trim();
            Directory.CreateDirectory(iconsDir);
            File.WriteAllBytes(Path.Combine(iconsDir, "AppIcon.png"),
                Convert.FromBase64String(b64));
            AssetDatabase.ImportAsset("Assets/Icons/AppIcon.png",
                ImportAssetOptions.ForceUpdate);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Nao consegui gerar o icone do base64: " + e.Message);
        }
    }

    static void ApplyIcon()
    {
        EnsureIconPng();
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/AppIcon.png");
        if (icon == null) return;
        var icons = new[] { icon };
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, icons);
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, icons);
    }

    static void Run(BuildTarget target, string outputPath, BuildOptions options = BuildOptions.None)
    {
        ApplyIcon();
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
            EditorApplication.Exit(1);
        }
        Debug.Log("Build OK: " + outputPath + " (" + report.summary.totalSize + " bytes)");
    }

    // ---------- Android (prioridade) ----------

    public static void BuildAndroidApk()
    {
        PlayerSettings.Android.useCustomKeystore = false; // debug keystore: instala direto
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        Run(BuildTarget.Android, Path.Combine(OutputDir("Android"), "KartDaFamilia.apk"));
    }

    public static void BuildAndroidAab()
    {
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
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
