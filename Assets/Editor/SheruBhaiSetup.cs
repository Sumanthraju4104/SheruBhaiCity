#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>Menu items under "Sheru Bhai" to prepare the project for an Android build and reset the save.</summary>
    public static class SheruBhaiSetup
    {
        [MenuItem("Sheru Bhai/Apply Android Settings")]
        public static void ApplyAndroidSettings()
        {
            PlayerSettings.productName = "Sheru Bhai City";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sherubhai.city");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EnsureShaderIncluded("Universal Render Pipeline/Lit");
            Debug.Log("Sheru Bhai City: Android settings applied (landscape, IL2CPP, ARM64, min API 26). " +
                      "Now use File > Build Profiles > Android > Switch Platform > Build.");
        }

        // The game builds every material at runtime from the URP Lit shader, so it must never be stripped from a build.
        static void EnsureShaderIncluded(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) return;
            var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }

        const string AdDefine = "GOOGLE_MOBILE_ADS";

        // Run this AFTER importing the Google Mobile Ads Unity plugin. It switches the game from the
        // simulated ad screen to real AdMob rewarded ads.
        [MenuItem("Sheru Bhai/Enable AdMob (after importing the plugin)")]
        public static void EnableAdMob() { SetDefine(true); }

        [MenuItem("Sheru Bhai/Disable AdMob (use simulated ads)")]
        public static void DisableAdMob() { SetDefine(false); }

        static void SetDefine(bool on)
        {
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.Standalone })
            {
                var list = new System.Collections.Generic.List<string>(PlayerSettings.GetScriptingDefineSymbols(target).Split(';', System.StringSplitOptions.RemoveEmptyEntries));
                list.Remove(AdDefine);
                if (on) list.Add(AdDefine);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
            }
            Debug.Log("Sheru Bhai City: " + AdDefine + (on ? " enabled - real AdMob ads active." : " removed - simulated ads active."));
        }

        [MenuItem("Sheru Bhai/Reset Save Data")]
        public static void ResetSave()
        {
            foreach (var k in new[] { "sb_money", "sb_outfit", "sb_weapon", "sb_outfits", "sb_weapons", "sb_vehicles" })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            Debug.Log("Sheru Bhai City: save data cleared.");
        }
    }
}
#endif
