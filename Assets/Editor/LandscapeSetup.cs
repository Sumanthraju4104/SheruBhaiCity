#if UNITY_EDITOR
using UnityEditor;

namespace SheruBhai
{
    /// <summary>Sets the Android/iOS player settings to landscape-only every time the project loads.</summary>
    [InitializeOnLoad]
    public static class LandscapeSetup
    {
        static LandscapeSetup()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }
    }
}
#endif
