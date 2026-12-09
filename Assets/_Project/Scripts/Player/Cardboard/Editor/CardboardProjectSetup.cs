#if G13_CARDBOARD && G13_XR_MANAGEMENT
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

/// <summary>
/// Cardboard（Android 手機 VR）一鍵設定與打包（劉承勳）。
/// 上方選單 G13 → 劉承勳：
///   3. 設定 Cardboard（Android）：照 Google 官方 Quickstart 設好 Player Settings、Gradle 範本、XR Plug-in Management
///   4. 打包 Cardboard 測試 APK：只打包 01_Game，輸出到專案資料夾的 Builds/Android/
///
/// 第 3 項只要整組做一次，做完把產生的檔案 commit 就好（見 README_Player.md）。
/// </summary>
public static class CardboardProjectSetup
{
    const string CardboardLoaderType = "Google.XR.Cardboard.XRLoader";
    const string AndroidPackageName = "tw.edu.fju.g13.spacestationescape";
    const string GameScenePath = "Assets/_Project/Scenes/01_Game.unity";
    const string ApkPath = "Builds/Android/G13_SpaceStationEscape_Cardboard.apk";
    const string GradleDir = "Assets/Plugins/Android";

    // 來源：https://developers.google.com/cardboard/develop/unity/quickstart（Cardboard XR Plugin 1.36.0）
    static readonly string[] GradleDependencies =
    {
        "implementation 'androidx.appcompat:appcompat:1.6.1'",
        "implementation 'com.google.android.gms:play-services-vision:20.1.3'",
        "implementation 'com.google.android.material:material:1.12.0'",
        "implementation 'com.google.protobuf:protobuf-javalite:3.19.4'",
    };

    static readonly string[] GradleProperties =
    {
        "android.enableJetifier=true",
        "android.useAndroidX=true",
    };

    [MenuItem("G13/劉承勳/3. 設定 Cardboard（Android）")]
    public static void SetupCardboard()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("還沒裝 Android 模組",
                "請先打開 Unity Hub → Installs → 這個 Unity 版本右邊的齒輪 → Add modules，\n" +
                "勾選 Android Build Support（連同底下的 OpenJDK、Android SDK & NDK Tools），\n" +
                "安裝完重新打開專案，再執行一次這個選單。", "好");
            return;
        }

        var log = new StringBuilder();
        bool ok = true;

        ConfigurePlayerSettings(log);
        ok &= ConfigureGradleTemplates(log);
        ok &= ConfigureXRManagement(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine();
        log.AppendLine(ok
            ? "全部設定完成。請用 GitHub Desktop 把 ProjectSettings、Assets/XR、Assets/Plugins/Android 的變更 commit。"
            : "有項目沒設定成功（上面標 ✗ 的），請截圖 Console 給劉承勳。");
        Debug.Log("[G13 Cardboard]\n" + log);

        bool switchNow = EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                         EditorUtility.DisplayDialog("Cardboard 設定" + (ok ? "完成" : "有問題"),
                             log + "\n\n要現在把平台切到 Android 嗎？（第一次會重新匯入素材，要等幾分鐘）",
                             "切換到 Android", "先不要");

        if (switchNow)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        else if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            EditorUtility.DisplayDialog("Cardboard 設定" + (ok ? "完成" : "有問題"), log.ToString(), "好");
    }

    [MenuItem("G13/劉承勳/4. 打包 Cardboard 測試 APK（只含 01_Game）")]
    public static void BuildTestApk()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("還沒裝 Android 模組", "請先執行選單 G13 → 劉承勳 → 3.，照提示安裝 Android Build Support。", "好");
            return;
        }

        if (!XRPackageMetadataStore.IsLoaderAssigned(CardboardLoaderType, BuildTargetGroup.Android) &&
            !EditorUtility.DisplayDialog("Cardboard 還沒設定",
                "Android 平台還沒啟用 Cardboard XR Plugin，打包出來不會是 VR 畫面。\n建議先執行選單 G13 → 劉承勳 → 3.。",
                "還是要打包", "取消"))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));

        var options = new BuildPlayerOptions
        {
            // 00_MainMenu 目前是空場景，直接從 01_Game 開始才能測 VR
            scenes = new[] { GameScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[G13 Cardboard] APK 打包完成：{Path.GetFullPath(ApkPath)}（{report.summary.totalSize / (1024 * 1024)} MB）");
            EditorUtility.RevealInFinder(ApkPath);
        }
        else
        {
            Debug.LogError($"[G13 Cardboard] 打包失敗（{report.summary.result}），往上看 Console 的紅字找原因。");
        }
    }

    // ---------------------------------------------------------------- Player Settings

    static void ConfigurePlayerSettings(StringBuilder log)
    {
        // Resolution and Presentation
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        SetAndroidSetting("optimizedFramePacing", false, log);

        // Other Settings
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;   // Android 8.0，Cardboard 最低要求
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageName);
        SetAndroidSetting("applicationEntry", "Activity", log);

        log.AppendLine("✓ Player Settings：橫向（Landscape Left）、OpenGLES3、最低 API 26、IL2CPP、ARM64、需要網路、Activity");
        log.AppendLine("  套件名稱：" + AndroidPackageName);
    }

    /// <summary>
    /// 用反射設定比較新的 Android 選項，Unity 改名時只會跳警告，不會讓整個專案編譯失敗。
    /// </summary>
    static void SetAndroidSetting(string propertyName, object value, StringBuilder log)
    {
        try
        {
            PropertyInfo prop = typeof(PlayerSettings.Android).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            if (prop == null || !prop.CanWrite)
            {
                log.AppendLine($"△ 找不到 PlayerSettings.Android.{propertyName}，請到 Player Settings 手動確認");
                return;
            }

            object converted = value is string text && prop.PropertyType.IsEnum
                ? Enum.Parse(prop.PropertyType, text)
                : value;
            prop.SetValue(null, converted);
        }
        catch (Exception e)
        {
            log.AppendLine($"△ 設定 PlayerSettings.Android.{propertyName} 失敗：{e.Message}");
        }
    }

    // ---------------------------------------------------------------- Gradle 範本

    static bool ConfigureGradleTemplates(StringBuilder log)
    {
        string unityTemplates = FindUnityGradleTemplateDirectory();
        if (unityTemplates == null)
        {
            log.AppendLine("✗ 找不到 Unity 內建的 Gradle 範本。請到 Player Settings → Publishing Settings 勾選 " +
                           "Custom Main Gradle Template 和 Custom Gradle Properties Template，再執行一次");
            return false;
        }

        Directory.CreateDirectory(GradleDir);
        bool ok = true;

        ok &= PatchTemplate(unityTemplates, "mainTemplate.gradle", log, text =>
        {
            var deps = new StringBuilder();
            foreach (string line in GradleDependencies)
                if (!text.Contains(line)) deps.Append("    ").Append(line).Append('\n');

            if (deps.Length == 0) return text;
            if (text.Contains("**DEPS**")) return text.Replace("**DEPS**", deps + "**DEPS**");

            int index = text.IndexOf("dependencies {", StringComparison.Ordinal);
            if (index < 0) return null;
            index += "dependencies {".Length;
            return text.Insert(index, "\n" + deps);
        });

        ok &= PatchTemplate(unityTemplates, "gradleTemplate.properties", log, text =>
        {
            var sb = new StringBuilder(text);
            if (!text.EndsWith("\n")) sb.Append('\n');
            foreach (string line in GradleProperties)
                if (!text.Contains(line)) sb.Append(line).Append('\n');
            return sb.ToString();
        });

        if (ok) log.AppendLine("✓ Gradle 範本：已加入 Cardboard 需要的 AndroidX、protobuf 等相依套件（Assets/Plugins/Android）");
        return ok;
    }

    static bool PatchTemplate(string unityTemplates, string fileName, StringBuilder log, Func<string, string> patch)
    {
        string projectPath = Path.Combine(GradleDir, fileName);
        string source = File.Exists(projectPath) ? projectPath : Path.Combine(unityTemplates, fileName);
        if (!File.Exists(source))
        {
            log.AppendLine($"✗ 找不到 {fileName}");
            return false;
        }

        string patched = patch(File.ReadAllText(source));
        if (patched == null)
        {
            log.AppendLine($"✗ {fileName} 的格式和預期不同，請手動加入相依套件（見 README_Player.md）");
            return false;
        }

        File.WriteAllText(projectPath, patched);
        return true;
    }

    static string FindUnityGradleTemplateDirectory()
    {
        string[] engineDirs =
        {
            SafePlaybackEngineDirectory(),
            Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer"),
        };

        foreach (string engineDir in engineDirs)
        {
            if (string.IsNullOrEmpty(engineDir)) continue;
            string dir = Path.Combine(engineDir, "Tools", "GradleTemplates");
            if (File.Exists(Path.Combine(dir, "mainTemplate.gradle"))) return dir;
        }
        return null;
    }

    static string SafePlaybackEngineDirectory()
    {
        // 用反射呼叫：這個 API 在不同 Unity 版本的參數不一樣，找不到就改用下一個路徑
        try
        {
            MethodInfo method = typeof(BuildPipeline).GetMethod("GetPlaybackEngineDirectory",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(BuildTarget), typeof(BuildOptions) }, null);
            return method?.Invoke(null, new object[] { BuildTarget.Android, BuildOptions.None }) as string;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---------------------------------------------------------------- XR Plug-in Management

    static bool ConfigureXRManagement(StringBuilder log)
    {
        XRGeneralSettingsPerBuildTarget perTarget;
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget);

        if (perTarget == null)
        {
            string[] found = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            if (found.Length > 0)
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(found[0]));
        }

        if (perTarget == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        }

        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);

        if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

        XRGeneralSettings android = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
        android.InitManagerOnStart = true;
        EditorUtility.SetDirty(android);

        bool assigned = XRPackageMetadataStore.AssignLoader(android.Manager, CardboardLoaderType, BuildTargetGroup.Android);
        EditorUtility.SetDirty(android.Manager);
        EditorUtility.SetDirty(perTarget);

        if (assigned && XRPackageMetadataStore.IsLoaderAssigned(CardboardLoaderType, BuildTargetGroup.Android))
        {
            log.AppendLine("✓ XR Plug-in Management：Android 啟用 Cardboard XR Plugin、Initialize XR on Startup");
            return true;
        }

        log.AppendLine("✗ XR Plug-in Management 沒能啟用 Cardboard。請到 Project Settings → XR Plug-in Management → " +
                       "Android 分頁手動勾選 Cardboard XR Plugin");
        return false;
    }
}
#endif
