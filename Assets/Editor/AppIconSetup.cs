#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>Sets the Android app icon from Assets/AppIcon/app_icon.png. Runs before every build, and from the menu.</summary>
    public class AppIconSetup : IPreprocessBuildWithReport
    {
        const string IconPath = "Assets/AppIcon/app_icon.png";
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platformGroup == BuildTargetGroup.Android) ApplyIcon();
        }

        [MenuItem("Sheru Bhai/Apply App Icon")]
        public static void ApplyIcon()
        {
            // never stop the build over the icon: log a warning and carry on
            try
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                if (tex == null)
                {
                    Debug.LogWarning("App icon not found at " + IconPath + " - the default icon will be used.");
                    return;
                }
                var target = NamedBuildTarget.FromBuildTargetGroup(BuildTargetGroup.Android);
                int set = 0;
                // PlatformIconKind is not an enum in this Unity version: its kinds are static properties, so list them by reflection
                foreach (var prop in typeof(PlatformIconKind).GetProperties(BindingFlags.Public | BindingFlags.Static))
                {
                    if (prop.PropertyType != typeof(PlatformIconKind)) continue;
                    var kind = (PlatformIconKind)prop.GetValue(null);
                    try
                    {
                        var icons = PlayerSettings.GetPlatformIcons(target, kind);
                        if (icons == null || icons.Length == 0) continue;
                        foreach (var icon in icons) icon.SetTextures(tex);
                        PlayerSettings.SetPlatformIcons(target, kind, icons);
                        set++;
                    }
                    catch (System.Exception) { /* this kind does not exist for Android in this version */ }
                }
                Debug.Log("App icon applied to " + set + " Android icon slot(s).");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("App icon could not be set: " + e.Message);
            }
        }
    }
}
#endif
