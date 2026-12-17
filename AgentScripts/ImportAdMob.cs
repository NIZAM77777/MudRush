using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Imports the Google Mobile Ads plugin, enables the define and sets the Google TEST app id.</summary>
public static class ImportAdMob
{
    public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
    public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";

    public static string Import(string packagePath)
    {
        if (!System.IO.File.Exists(packagePath)) return "MISSING " + packagePath;
        AssetDatabase.ImportPackage(packagePath, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return "IMPORTED hasFolder=" + AssetDatabase.IsValidFolder("Assets/GoogleMobileAds");
    }

    public static string Configure()
    {
        MudRider.EditorTools.ProjectSetupTool.ApplyDefines();
        // GoogleMobileAdsSettings lives in the plugin's editor assembly; use reflection so this compiles without it.
        System.Type settingsType = null;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            settingsType = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
            if (settingsType != null) break;
        }
        if (settingsType == null) return "SETTINGS TYPE NOT FOUND (plugin editor assembly not compiled yet?)";
        var load = settingsType.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var instance = load.Invoke(null, null);
        var sb = new System.Text.StringBuilder();
        foreach (var pair in new[] { ("GoogleMobileAdsAndroidAppId", TestAndroidAppId), ("GoogleMobileAdsIOSAppId", TestIosAppId) })
        {
            var prop = settingsType.GetProperty(pair.Item1, BindingFlags.Instance | BindingFlags.Public);
            if (prop != null && prop.CanWrite) { prop.SetValue(instance, pair.Item2); sb.Append(pair.Item1).Append(" set; "); }
            else sb.Append(pair.Item1).Append(" NOT FOUND; ");
        }
        var delay = settingsType.GetProperty("DelayAppMeasurementInit", BindingFlags.Instance | BindingFlags.Public);
        if (delay != null && delay.CanWrite) delay.SetValue(instance, true);
        EditorUtility.SetDirty((Object)instance);
        AssetDatabase.SaveAssets();
        PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android, out string[] defines);
        sb.Append(" androidDefines=").Append(string.Join(";", defines));
        return sb.ToString();
    }
}
