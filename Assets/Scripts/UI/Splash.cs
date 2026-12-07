using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>Start-up wallpaper with a spinning loading symbol, shown for 3 seconds (game keeps loading underneath, input is blocked).</summary>
    public class Splash : MonoBehaviour
    {
        const float Duration = 3f, Fade = 0.5f;
        float t0;
        RectTransform spinner;
        Text dots;
        CanvasGroup group;

        public static void Show()
        {
            var go = new GameObject("Splash");
            go.AddComponent<Splash>();
        }

        void Start()
        {
            t0 = Time.unscaledTime;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();

            // wallpaper: sunset gradient, sun, village skyline
            var bg = new GameObject("Wallpaper", typeof(RectTransform)).AddComponent<RawImage>();
            bg.transform.SetParent(transform, false);
            UIKit.Stretch(bg.rectTransform);
            bg.texture = MakeWallpaper();

            var title = UIKit.Txt(transform, "SHERU BHAI CITY", 120, new Color(1f, 0.82f, 0.25f));
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 160));
            var sub = UIKit.Txt(transform, "THE VILLAGE KING", 40, Color.white);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1000, 60));

            // loading ring
            spinner = UIKit.NewRect("Spinner", transform);
            UIKit.Place(spinner, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(90, 90));
            for (int i = 0; i < 12; i++)
            {
                var d = UIKit.Box(spinner, "Dot", new Color(1f, 0.85f, 0.3f, Mathf.Lerp(1f, 0.1f, i / 12f)), true);
                float a = -i * 30f * Mathf.Deg2Rad;
                UIKit.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 36f, Vector2.one * (14f - i * 0.6f));
            }
            dots = UIKit.Txt(transform, "Loading", 34, Color.white);
            UIKit.Place(dots.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(400, 50));
        }

        static Texture2D MakeWallpaper()
        {
            const int W = 512, H = 288;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[W * H];
            Color top = new Color(0.12f, 0.1f, 0.35f), mid = new Color(0.95f, 0.4f, 0.3f), low = new Color(1f, 0.8f, 0.35f);
            var rng = new System.Random(7);
            // skyline heights
            var h = new float[W];
            int x = 0;
            while (x < W)
            {
                int w = 10 + rng.Next(22); float bh = 25 + (float)rng.NextDouble() * 55;
                for (int i = 0; i < w && x + i < W; i++) h[x + i] = bh;
                x += w;
            }
            for (int y = 0; y < H; y++)
                for (int xx = 0; xx < W; xx++)
                {
                    float v = y / (float)H;
                    Color c = v < 0.45f ? Color.Lerp(low, mid, v / 0.45f) : Color.Lerp(mid, top, (v - 0.45f) / 0.55f);
                    float dx = xx - W * 0.5f, dy = y - 105f;
                    float sun = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 45f);
                    c = Color.Lerp(c, new Color(1f, 0.95f, 0.7f), Mathf.SmoothStep(0, 1, sun * 1.6f));
                    if (y < h[xx] * 0.8f + 10f) c = new Color(0.05f, 0.04f, 0.1f);
                    if (y > 140 && rng.NextDouble() < 0.002) c = Color.white;   // stars
                    px[y * W + xx] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        void Update()
        {
            float t = Time.unscaledTime - t0;
            if (spinner != null) spinner.localRotation = Quaternion.Euler(0, 0, -t * 360f);
            if (dots != null) dots.text = "Loading" + new string('.', 1 + (int)(t * 3f) % 3);
            if (t > Duration) group.alpha = 1f - (t - Duration) / Fade;
            if (t > Duration + Fade) { Destroy(gameObject); }
        }
    }
}
