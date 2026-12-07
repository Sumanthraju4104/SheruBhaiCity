using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SheruBhai
{
    /// <summary>Post-processing for a richer picture: bloom (makes gems, gold lights and neon glow), colour pop, soft vignette.</summary>
    public static class Look
    {
        /// <summary>Set to false to turn the glow/colour effects off (e.g. for very slow phones).</summary>
        public static bool Enabled = true;

        public static void Apply(Camera cam)
        {
            if (!Enabled || cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;

            var go = new GameObject("PostFX");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = prof.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.75f);
            bloom.scatter.Override(0.6f);

            var adj = prof.Add<ColorAdjustments>(true);
            adj.saturation.Override(14f);
            adj.contrast.Override(8f);

            var vig = prof.Add<Vignette>(true);
            vig.intensity.Override(0.17f);
            vig.smoothness.Override(0.5f);

            var tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);

            vol.sharedProfile = prof;
        }
    }
}
