#if UNITY_EDITOR_WIN
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class SmallHoldAndroidRelease
{
    const string Menu = "Dungeon Matcher/Android/";
    const string Package = "com.smallholdgames.dungeonmatcher";
    const string Product = "Dungeon Matcher";
    static readonly string Root = Path.GetDirectoryName(Application.dataPath);
    static readonly string Builds = Path.Combine(Root, "Builds", "Android");
    internal static bool ExportingUnsigned { get; private set; }

    [MenuItem(Menu + "Build Testing APK", false, 1)]
    public static void Testing() => Build(false);

    [MenuItem(Menu + "Build Google Play Release", false, 2)]
    public static void Release() => Build(true);

    [MenuItem(Menu + "Verify Release", false, 3)]
    public static void Verify()
    {
        var file = Application.isBatchMode
            ? Environment.GetEnvironmentVariable("DM_VERIFY_AAB")
            : EditorUtility.OpenFilePanel("Select a signed Dungeon Matcher bundle", Builds, "aab");
        if (string.IsNullOrEmpty(file) && !Application.isBatchMode) return;
        if (!File.Exists(file)) throw new BuildFailedException("Select an existing signed .aab file.");
        Check("Verify", file);
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("Verified", "Upload signature, identity, version and bundle checks passed.", "OK");
    }

    [MenuItem(Menu + "Advance Android Version Code", false, 20)]
    public static void NextCode()
    {
        int old = PlayerSettings.Android.bundleVersionCode;
        if (old >= 2100000000) throw new BuildFailedException("Android version code limit reached.");
        if (!EditorUtility.DisplayDialog("New upload", $"Change the Android version code from {old} to {old + 1}? " +
            "Use a new code for each new bundle uploaded to Play. The display version stays the same.", "Advance", "Cancel")) return;
        PlayerSettings.Android.bundleVersionCode = old + 1;
        AssetDatabase.SaveAssets();
    }

    static void Build(bool play)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer ||
            EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Stop Play Mode and switch the active Unity build profile to Android.");
        string version = PlayerSettings.bundleVersion;
        int code = PlayerSettings.Android.bundleVersionCode;
        string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        if (id != Package || PlayerSettings.companyName != "SmallHold Games" || PlayerSettings.productName != Product ||
            !Regex.IsMatch(version, @"^\d+\.\d+\.\d+$") || code < 1 || code > 2100000000 ||
            (int)PlayerSettings.Android.targetSdkVersion < 36 ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            throw new BuildFailedException("Check the studio, application ID, version, SDK and ARM64 IL2CPP settings.");
        if (PlayerSettings.Android.useCustomKeystore)
            throw new BuildFailedException("Turn off Custom Keystore. This export signs outside Unity.");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Any(s => !File.Exists(s)) || !scenes.Select(s => Path.GetFileNameWithoutExtension(s))
            .SequenceEqual(new[] { "Startup", "MainMenu", "Game", "Tutorial" }))
            throw new BuildFailedException("Check the enabled scenes and startup order.");
        if (play && !Application.isBatchMode && !EditorUtility.DisplayDialog("Sign for Google Play",
            $"{Product} {version} • code {code}\n{Package}\n\nUse the local upload key? This creates a file only. " +
            "If you already uploaded this code, advance it first.", "Build and sign", "Cancel")) return;

        string folder = Path.Combine(Builds, $"{version}-{code}", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"DungeonMatcher-{version}" + (play ? ".aab" : "-playtest.apk"));
        string raw = Path.Combine(folder, play ? "intermediate.aab" : "intermediate.apk");
        if (File.Exists(raw) || File.Exists(file)) throw new BuildFailedException("Build path already exists.");
        bool bundle = EditorUserBuildSettings.buildAppBundle, export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        bool dev = EditorUserBuildSettings.development, debug = EditorUserBuildSettings.allowDebugging;
        try
        {
            try
            {
                EditorUserBuildSettings.buildAppBundle = play;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.development = false;
                EditorUserBuildSettings.allowDebugging = false;
                if (!play)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package + ".playtest");
                    PlayerSettings.productName = Product + " Test";
                }
                ExportingUnsigned = play;
                var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.Android, scenes = scenes, locationPathName = raw, options = BuildOptions.None
                }).summary;
                Debug.Log($"DM_BUILD {summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} " +
                    $"duration={summary.totalTime} scenes={string.Join(",", scenes)}");
                if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 || !File.Exists(raw))
                    throw new BuildFailedException("Android export failed.");
            }
            finally
            {
                ExportingUnsigned = false;
                if (!play)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
                    PlayerSettings.productName = Product;
                }
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                EditorUserBuildSettings.development = dev;
                EditorUserBuildSettings.allowDebugging = debug;
            }
            if (play) Check("Sign", raw, file);
            else
            {
                Check("TestApk", raw);
                File.Move(raw, file);
            }
            Debug.Log("DM_OUTPUT " + file);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(file);
        }
        finally
        {
            if (File.Exists(raw)) File.Delete(raw);
        }
    }

    static void Check(string action, string file, string output = null)
    {
        string script = Path.Combine(Root, "Tools", "AndroidRelease.ps1");
        string android = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
        string version = PlayerSettings.bundleVersion;
        if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+$")) throw new BuildFailedException("Use a version such as 1.0.0.");
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File \"{script}\" -Action {action} " +
                $"-AndroidTools \"{android}\" -InputFile \"{Path.GetFullPath(file)}\" -Version {version} " +
                $"-VersionCode {PlayerSettings.Android.bundleVersionCode}" +
                (output == null ? "" : $" -OutputFile \"{output}\""),
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        using var process = Process.Start(start);
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0 || !stdout.Result.Contains("DM_VERIFIED " + action + " "))
            throw new BuildFailedException($"Android {action} failed.\n{stderr.Result}\n{stdout.Result}");
        Debug.Log(stdout.Result);
    }
}

#if UNITY_ANDROID
// Unity normally signs with the debug key. Only this menu's Play build needs an unsigned intermediate.
public sealed class SmallHoldBundleExport : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1001;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (!SmallHoldAndroidRelease.ExportingUnsigned) return;
        string launcher = Path.GetFullPath(Path.Combine(path, "../launcher/build.gradle"));
        string text = File.ReadAllText(launcher);
        string unsigned = Regex.Replace(text, @"(?m)^[ \t]*signingConfig[ \t]+=?[ \t]*signingConfigs\.debug[ \t]*\r?$", "");
        if (text != unsigned) File.WriteAllText(launcher, unsigned);
    }
}
#endif
#endif
