using System;
using UnityEngine;
using UnityEngine.UI;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace SheruBhai
{
    /// <summary>Ad unit configuration. Keep UseTestAds = true while developing; flip it and fill in your IDs for release.</summary>
    public static class AdConfig
    {
        public const bool UseTestAds = true;
        public const int MaxAdsPerDay = 50;             // per device, per day, across every ad button
        public const float MinSecondsBetweenAds = 45f; // gap between any two ads
        // Google's official sample rewarded ad unit for Android (safe to use while testing).
        public const string AndroidRewardedTest = "ca-app-pub-3940256099942544/5224354917";
        // Create a Rewarded ad unit in your AdMob account and paste its ID here for release builds.
        public const string AndroidRewardedLive = "ca-app-pub-1383284536379615/2942592480";
        // AdMob publisher ID (pub-1383284536379615). The Android App ID for the plugin settings is
        // ca-app-pub-1383284536379615~6753844986 (Assets > Google Mobile Ads > Settings > Android App ID).

        public static string RewardedUnit => UseTestAds ? AndroidRewardedTest : AndroidRewardedLive;
    }

    public interface IAdProvider
    {
        bool IsReady { get; }
        void Load();
        void Show(Action<bool> done);   // done(true) = user earned the reward
    }

    /// <summary>
    /// Rewarded-ad entry point for the whole game. Everything else calls ShowRewarded / WatchForCoins.
    /// Providers may call back from a non-main thread, so results are handed over and processed in Update.
    /// </summary>
    public class AdService : MonoBehaviour
    {
        public static AdService I;
        public static bool Showing { get; private set; }
        static float lastAdAt;                          // unscaled time the last ad started
        public static float NextFreeCoinsAt;           // unscaled time; throttles the HUD "free coins" button

        IAdProvider provider;
        Action<bool> callback;
        volatile bool resultReady;
        volatile bool resultValue;
        float prevScale = 1f;
        float nextLoadTry;

        public static bool IsReady => I != null && I.provider != null && I.provider.IsReady;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("AdService");
            DontDestroyOnLoad(go);
            I = go.AddComponent<AdService>();
#if GOOGLE_MOBILE_ADS
            I.provider = new AdMobProvider();
#else
            I.provider = new MockAdProvider();
#endif
            I.provider.Load();
        }

        void Update()
        {
            if (resultReady)
            {
                resultReady = false;
                bool ok = resultValue;
                Showing = false;
                Time.timeScale = prevScale;
                AudioListener.pause = false;
                provider.Load();
                var cb = callback; callback = null;
                cb?.Invoke(ok);
            }
            else if (!Showing && !provider.IsReady && Time.unscaledTime > nextLoadTry)
            {
                nextLoadTry = Time.unscaledTime + 15f;
                provider.Load();   // keep retrying so an ad is ready when the player wants one
            }
        }

        /// <summary>Shows a rewarded ad. done(true) only if the player watched it to the end.</summary>
        public static void ShowRewarded(Action<bool> done)
        {
            if (I == null || Showing) { done?.Invoke(false); return; }
            // global safety limits for EVERY rewarded ad (keeps traffic natural so the AdMob account stays safe)
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString("sb_adday", "") != today) { PlayerPrefs.SetString("sb_adday", today); PlayerPrefs.SetInt("sb_adcount", 0); }
            if (PlayerPrefs.GetInt("sb_adcount", 0) >= AdConfig.MaxAdsPerDay)
            {
                Hud.Toast("Daily ad limit reached - more ads tomorrow!", 3f);
                done?.Invoke(false);
                return;
            }
            float gap = lastAdAt + AdConfig.MinSecondsBetweenAds - Time.unscaledTime;
            if (lastAdAt > 0f && gap > 0f)
            {
                Hud.Toast("Please wait - you can watch another ad in " + WaitText(gap) + ". (Ads are limited so everyone gets a fair turn.)", 3.5f);
                done?.Invoke(false);
                return;
            }
            if (!I.provider.IsReady)
            {
                Hud.Toast("No ad available right now - please try again in a moment.");
                I.provider.Load();
                done?.Invoke(false);
                return;
            }
            Showing = true;
            lastAdAt = Time.unscaledTime;
            PlayerPrefs.SetInt("sb_adcount", PlayerPrefs.GetInt("sb_adcount", 0) + 1);
            PlayerPrefs.Save();
            I.callback = done;
            I.prevScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            I.provider.Show(ok => { I.resultValue = ok; I.resultReady = true; });
        }

        /// <summary>"45 sec" / "1:05 min" style time for cooldown messages.</summary>
        public static string WaitText(float seconds)
        {
            int s = Mathf.Max(1, Mathf.CeilToInt(seconds));
            return s >= 60 ? (s / 60) + ":" + (s % 60).ToString("00") + " min" : s + " sec";
        }

        public static void GrantCoins()
        {
            GameManager.AddMoney(Balance.AdRewardCoins);
            GameManager.Save();
            Sfx.Cash(Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            Hud.Toast("+" + Balance.AdRewardCoins.ToString("N0") + " Ghop Ghop Bit Coins! Thank you!");
        }

        /// <summary>Watch an ad, get Balance.AdRewardCoins coins.</summary>
        public static void WatchForCoins(Action onRewarded = null)
        {
            ShowRewarded(ok =>
            {
                if (!ok) return;
                GrantCoins();
                NextFreeCoinsAt = Time.unscaledTime + Balance.FreeCoinsCooldown;
                onRewarded?.Invoke();
            });
        }
    }

    // ------------------------------------------------------------------------------------------
    // Development provider: a fake ad screen so the whole reward flow can be tested in the Editor
    // and in Development builds without any SDK. It is NOT ready in release builds, so it can never
    // hand out free coins to real players.
    // ------------------------------------------------------------------------------------------
    public class MockAdProvider : IAdProvider
    {
        public bool IsReady => Application.isEditor || Debug.isDebugBuild;
        public void Load() { }

        public void Show(Action<bool> done)
        {
            var go = new GameObject("MockAdScreen");
            go.AddComponent<MockAdScreen>().Begin(done);
        }
    }

    public class MockAdScreen : MonoBehaviour
    {
        const float Length = 5f;
        Action<bool> done;
        float t;
        Text label;
        Button claim;

        public void Begin(Action<bool> d)
        {
            done = d;
            var canvasGo = new GameObject("MockAdCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var sc = canvasGo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = UIKit.Box(canvasGo.transform, "AdBG", new Color(0.05f, 0.05f, 0.2f, 1f));
            UIKit.Stretch(bg.rectTransform);
            var title = UIKit.Txt(bg.transform, "SIMULATED REWARDED AD", 70, new Color(1f, 0.85f, 0.2f));
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 120));
            var sub = UIKit.Txt(bg.transform, "(In the real build a Google AdMob video plays here)", 34, Color.white);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1400, 60));
            label = UIKit.Txt(bg.transform, "", 56, Color.white);
            UIKit.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1400, 90));

            claim = UIKit.Btn(bg.transform, "CLAIM REWARD", 44, new Color(0.15f, 0.65f, 0.3f), new Vector2(520, 120), () => Finish(true));
            UIKit.Place((RectTransform)claim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(520, 120));
            claim.gameObject.SetActive(false);

            var skip = UIKit.Btn(bg.transform, "X  CLOSE (no reward)", 28, new Color(0.5f, 0.15f, 0.15f), new Vector2(380, 70), () => Finish(false));
            UIKit.Place((RectTransform)skip.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 70));
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t < Length) label.text = "Reward in " + Mathf.CeilToInt(Length - t) + "s";
            else
            {
                label.text = "Ad complete!";
                claim.gameObject.SetActive(true);
            }
        }

        void Finish(bool rewarded)
        {
            var d = done; done = null;
            Destroy(gameObject);
            d?.Invoke(rewarded);
        }
    }

#if GOOGLE_MOBILE_ADS
    // ------------------------------------------------------------------------------------------
    // Real provider (Google AdMob). Compiled only once the Google Mobile Ads Unity plugin is imported
    // and the GOOGLE_MOBILE_ADS scripting define is set (menu: Sheru Bhai > Enable AdMob).
    // ------------------------------------------------------------------------------------------
    public class AdMobProvider : IAdProvider
    {
        RewardedAd ad;
        bool loading;
        bool initialised;

        public AdMobProvider()
        {
            MobileAds.Initialize(status => { initialised = true; Load(); });
        }

        public bool IsReady => ad != null && ad.CanShowAd();

        public void Load()
        {
            if (loading || !initialised || IsReady) return;
            loading = true;
            if (ad != null) { ad.Destroy(); ad = null; }
            RewardedAd.Load(AdConfig.RewardedUnit, new AdRequest(), (RewardedAd loaded, LoadAdError error) =>
            {
                loading = false;
                if (error != null || loaded == null) return;
                ad = loaded;
            });
        }

        public void Show(Action<bool> done)
        {
            bool rewarded = false;
            var current = ad;
            ad = null;   // an ad can only be shown once
            current.OnAdFullScreenContentClosed += () => done(rewarded);
            current.OnAdFullScreenContentFailed += (AdError e) => done(false);
            current.Show((Reward r) => { rewarded = true; });
        }
    }
#endif
}
