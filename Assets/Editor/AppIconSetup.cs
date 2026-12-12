#if UNITY_EDITOR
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
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null)
            {
                Debug.LogError("App icon not found at " + IconPath);
                return;
            }
            var target = NamedBuildTarget.FromBuildTargetGroup(BuildTargetGroup.Android);
            int set = 0;
            // every icon slot Android uses (launcher, round, store), all from the same picture
            foreach (PlatformIconKind kind in System.Enum.GetValues(typeof(PlatformIconKind)))
            {
                PlatformIcon[] icons;
                try { icons = PlayerSettings.GetPlatformIcons(target, kind); }
                catch { continue; }
                if (icons == null || icons.Length == 0) continue;
                foreach (var icon in icons) icon.SetTextures(tex);
                PlayerSettings.SetPlatformIcons(target, kind, icons);
                set++;
            }
            Debug.Log("App icon applied to " + set + " Android icon slot(s).");
        }
    }
}
#endif
