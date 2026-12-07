using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>All on-screen UI: health, coins, weapon, minimap, touch controls, toasts, ad offers, death screen.</summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public Canvas canvas;

        RectTransform healthFill;
        Text healthText, moneyText, weaponText, suitText, toastText, dangerText, promptText;
        GameObject promptBtn, downPanel;
        float toastUntil;
        Minimap minimap;

        // free coins button
        Button freeBtn;
        Text freeText;

        // pop-up ad offer
        GameObject offerPanel;
        Text offerText, offerBtnText;
        Action offerAction;
        float offerUntil, nextOfferAt;

        // death screen
        Button reviveBtn;

        public static string Coins(int n) { return n.ToString("N0"); }

        public static void Toast(string msg, float seconds = 2.5f)
        {
            if (I == null || I.toastText == null) return;
            I.toastText.text = msg;
            I.toastUntil = Time.unscaledTime + seconds;
        }

        public static void ShowDown(bool show)
        {
            if (I != null && I.downPanel != null) I.downPanel.SetActive(show);
        }

        public static void SetPrompt(string label)
        {
            if (I == null) return;
            bool on = !string.IsNullOrEmpty(label);
            if (I.promptBtn.activeSelf != on) I.promptBtn.SetActive(on);
            if (on) I.promptText.text = label;
        }

        /// <summary>
        /// Shows a "watch an ad for a reward" pop-up at a good moment (boss killed, low health ...).
        /// Offers are rate-limited so the game never feels spammy. onReward runs only if the ad was fully watched.
        /// </summary>
        public static void Offer(string message, string buttonLabel, Action onReward, float seconds = 9f)
        {
            if (I == null || !AdService.IsReady || GameManager.MenuOpen || AdService.Showing) return;
            if (Time.unscaledTime < I.nextOfferAt) return;
            I.nextOfferAt = Time.unscaledTime + Balance.OfferCooldown;
            I.offerText.text = message;
            I.offerBtnText.text = buttonLabel;
            I.offerAction = onReward;
            I.offerUntil = Time.unscaledTime + seconds;
            I.offerPanel.SetActive(true);
        }

        void AcceptOffer()
        {
            var act = offerAction;
            offerPanel.SetActive(false);
            AdService.ShowRewarded(ok => { if (ok) act?.Invoke(); });
        }

        public static void Create(Transform playerTransform)
        {
            var go = new GameObject("HUD");
            var h = go.AddComponent<Hud>();
            I = h;
            h.Build(playerTransform);
        }

        void Build(Transform player)
        {
            // EventSystem for touch + mouse
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                var mod = es.AddComponent<InputSystemUIInputModule>();
                mod.AssignDefaultActions();
            }

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            var ct = canvas.transform;

            // camera look pad (behind everything else)
            var pad = UIKit.Box(ct, "LookPad", new Color(0, 0, 0, 0));
            UIKit.Stretch(pad.rectTransform);
            pad.gameObject.AddComponent<LookPad>();

            BuildStatus(ct);
            BuildMinimap(ct, player);
            BuildControls(ct);
            BuildOffer(ct);
            BuildTeam(ct);

            toastText = UIKit.Txt(ct, "", 44, Color.white);
            UIKit.Place(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1300, 80));

            dangerText = UIKit.Txt(ct, "HYENA TERRITORY - DANGER!", 52, new Color(1f, 0.2f, 0.15f));
            UIKit.Place(dangerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(1200, 80));
            dangerText.gameObject.SetActive(false);

            BuildDownPanel(ct);
            BuildMap(ct);
        }

        void BuildStatus(Transform ct)
        {
            var bg = UIKit.RoundBox(ct, "HealthBG", new Color(0, 0, 0, 0.55f));
            UIKit.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(480, 44));
            var fill = UIKit.RoundBox(bg.transform, "HealthFill", new Color(0.85f, 0.15f, 0.15f));
            healthFill = fill.rectTransform;
            healthFill.anchorMin = Vector2.zero; healthFill.anchorMax = Vector2.one;
            healthFill.offsetMin = new Vector2(4, 4); healthFill.offsetMax = new Vector2(-4, -4);
            healthText = UIKit.Txt(bg.transform, "HEALTH", 28, Color.white);
            UIKit.Stretch(healthText.rectTransform);

            suitText = UIKit.Txt(ct, "", 26, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleLeft);
            UIKit.Place(suitText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -80), new Vector2(700, 34));
            moneyText = UIKit.Txt(ct, "", 40, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleLeft);
            UIKit.Place(moneyText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -120), new Vector2(700, 50));
            weaponText = UIKit.Txt(ct, "", 30, Color.white, TextAnchor.MiddleLeft);
            UIKit.Place(weaponText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -172), new Vector2(800, 40));

            // always-available "watch an ad, get coins" button
            freeBtn = UIKit.Btn(ct, "", 28, new Color(0.95f, 0.6f, 0.05f, 0.95f), new Vector2(400, 70), () =>
            {
                if (Time.unscaledTime < AdService.NextFreeCoinsAt) { Toast("Next free coins in " + Mathf.CeilToInt(AdService.NextFreeCoinsAt - Time.unscaledTime) + "s"); return; }
                AdService.WatchForCoins();
            });
            UIKit.Place((RectTransform)freeBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -220), new Vector2(400, 70));
            freeText = freeBtn.GetComponentInChildren<Text>();
        }

        // ---- "MY TEAM" dropdown: choose who follows Sheru ----
        GameObject teamBtnObj, teamPanel;
        Text[] teamRowText = new Text[6];
        Button[] teamRowBtn = new Button[6];
        static readonly string[] TeamNames = { "Panther", "Cheetah", "Bear", "Chota Sheru (son)", "EVERYONE FOLLOWS", "NOBODY FOLLOWS" };

        void BuildTeam(Transform ct)
        {
            var tb = UIKit.Btn(ct, "MY TEAM  v", 28, new Color(0.2f, 0.35f, 0.7f, 0.95f), new Vector2(400, 64), () => { teamPanel.SetActive(!teamPanel.activeSelf); RefreshTeam(); });
            UIKit.Place((RectTransform)tb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -300), new Vector2(400, 64));
            teamBtnObj = tb.gameObject;

            var panel = UIKit.RoundBox(ct, "TeamPanel", new Color(0.05f, 0.05f, 0.1f, 0.94f));
            UIKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -368), new Vector2(400, 6 * 68 + 12));
            teamPanel = panel.gameObject;
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var b = UIKit.Btn(panel.transform, "", 26, new Color(0.3f, 0.3f, 0.35f), new Vector2(380, 60), () => TeamClick(idx));
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8 - i * 68), new Vector2(380, 60));
                teamRowBtn[i] = b;
                teamRowText[i] = b.GetComponentInChildren<Text>();
            }
            teamPanel.SetActive(false);
        }

        void TeamClick(int i)
        {
            if (i < 4) GameManager.SetFollower(GameManager.TeamTypes[i], !GameManager.IsFollower(GameManager.TeamTypes[i]));
            else foreach (var t in GameManager.TeamTypes) GameManager.SetFollower(t, i == 4);
            RefreshTeam();
        }

        void RefreshTeam()
        {
            for (int i = 0; i < 6; i++)
            {
                if (i < 4)
                {
                    bool on = GameManager.IsFollower(GameManager.TeamTypes[i]);
                    teamRowText[i].text = (on ? "ON   " : "OFF  ") + TeamNames[i];
                    teamRowBtn[i].image.color = on ? new Color(0.15f, 0.6f, 0.3f) : new Color(0.4f, 0.2f, 0.2f);
                }
                else
                {
                    teamRowText[i].text = TeamNames[i];
                    teamRowBtn[i].image.color = new Color(0.3f, 0.3f, 0.4f);
                }
            }
        }

        // ---- full-screen map ----
        GameObject mapPanel;
        Text autoViewText;

        void OpenMap()
        {
            if (GameManager.MenuOpen || GameManager.IsDead) return;
            minimap.SetBig(true);
            mapPanel.SetActive(true);
            GameManager.SetMenuOpen(true);
        }

        void CloseMap()
        {
            minimap.SetBig(false);
            mapPanel.SetActive(false);
            GameManager.SetMenuOpen(false);
        }

        void BuildMap(Transform ct)
        {
            var dim = UIKit.Box(ct, "MapOverlay", new Color(0, 0, 0, 0.9f));
            UIKit.Stretch(dim.rectTransform);
            var closeBtn = dim.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = dim;
            closeBtn.onClick.AddListener(CloseMap);
            mapPanel = dim.gameObject;

            var frame = UIKit.RoundBox(dim.transform, "MapFrame", new Color(0.9f, 0.78f, 0.35f));
            UIKit.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(940, 940));
            frame.raycastTarget = false;
            var raw = UIKit.NewRect("Map", frame.transform);
            UIKit.Stretch(raw, 20, 20, 20, 20);
            var ri = raw.gameObject.AddComponent<RawImage>();
            ri.texture = minimap.BigTexture;
            ri.raycastTarget = false;

            float k = 900f / 550f;   // pixels per world unit
            (string, Vector3, Color)[] places =
            {
                ("SHERU MALL", World.Mall, new Color(1f, 0.6f, 0.85f)),
                ("SHERU GARAGE", World.Garage, new Color(0.7f, 0.85f, 1f)),
                ("MANSION", World.Mansion, new Color(1f, 0.9f, 0.4f)),
                ("PRIVATE GARAGE", World.HomeGaragePos + new Vector3(0, 0, -9f), new Color(1f, 0.9f, 0.4f)),
                ("RARE CARS", World.Showroom, new Color(0.7f, 0.9f, 1f)),
                ("HYENA DEN", World.Den, new Color(1f, 0.3f, 0.25f)),
                ("PLAZA", new Vector3(0, 0, 0), Color.white),
                ("STUNT PARK", World.StuntPark, new Color(1f, 0.6f, 0.2f)),
                ("POND", new Vector3(70, 0, -55), new Color(0.6f, 0.85f, 1f)),
            };
            foreach (var pl in places)
            {
                var t = UIKit.Txt(raw, pl.Item1, 24, pl.Item3);
                UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(pl.Item2.x * k, pl.Item2.z * k), new Vector2(320, 40));
            }
            var title = UIKit.Txt(dim.transform, "VILLAGE MAP   -   yellow dot = Sheru, red = hyenas   -   tap anywhere to close", 30, Color.white);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1600, 50));
            mapPanel.SetActive(false);
        }

        void BuildOffer(Transform ct)
        {
            var panel = UIKit.RoundBox(ct, "OfferPanel", new Color(0.05f, 0.05f, 0.1f, 0.92f));
            UIKit.Place(panel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(820, 130));
            offerPanel = panel.gameObject;
            offerText = UIKit.Txt(panel.transform, "", 30, Color.white, TextAnchor.MiddleLeft);
            offerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Stretch(offerText.rectTransform, 24, 0, 330, 0);
            var b = UIKit.Btn(panel.transform, "WATCH AD", 28, new Color(0.15f, 0.65f, 0.3f), new Vector2(260, 90), AcceptOffer);
            UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(260, 90));
            offerBtnText = b.GetComponentInChildren<Text>();
            var x = UIKit.Btn(panel.transform, "X", 26, new Color(0.5f, 0.15f, 0.15f), new Vector2(40, 40), () => offerPanel.SetActive(false));
            UIKit.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -4), new Vector2(40, 40));
            offerPanel.SetActive(false);
        }

        void BuildDownPanel(Transform ct)
        {
            var dp = UIKit.Box(ct, "Down", new Color(0.4f, 0, 0, 0.6f));
            UIKit.Stretch(dp.rectTransform);
            dp.raycastTarget = false;
            downPanel = dp.gameObject;
            var t = UIKit.Txt(dp.transform, "SHERU DOWN!", 100, Color.white);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1400, 140));

            reviveBtn = UIKit.Btn(dp.transform, "WATCH AD - REVIVE HERE", 40, new Color(0.15f, 0.65f, 0.3f), new Vector2(720, 120), () =>
            {
                AdService.ShowRewarded(ok =>
                {
                    if (ok) GameManager.ChooseRespawn(1);
                });
            });
            UIKit.Place((RectTransform)reviveBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(720, 120));

            var hosp = UIKit.Btn(dp.transform, "GO TO HOSPITAL  (lose 10% coins)", 32, new Color(0.35f, 0.35f, 0.4f), new Vector2(720, 90), () => GameManager.ChooseRespawn(2));
            UIKit.Place((RectTransform)hosp.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(720, 90));
            downPanel.SetActive(false);
        }

        void BuildMinimap(Transform ct, Transform player)
        {
            minimap = Minimap.Create(player);
            var frame = UIKit.Box(ct, "MinimapFrame", new Color(0, 0, 0, 0.7f), true);
            UIKit.Place(frame.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(290, 290));
            var mapBtn = frame.gameObject.AddComponent<Button>();   // tap the mini map to open the big map
            mapBtn.targetGraphic = frame;
            mapBtn.onClick.AddListener(OpenMap);
            var viewBtn = UIKit.Btn(ct, "", 24, new Color(0.2f, 0.2f, 0.25f, 0.85f), new Vector2(290, 56), () =>
            {
                CameraRig.AutoFollow = !CameraRig.AutoFollow;
                PlayerPrefs.SetInt("sb_autoview", CameraRig.AutoFollow ? 1 : 0);
                Toast(CameraRig.AutoFollow ? "Auto view ON: the camera turns with Sheru" : "Auto view OFF: drag to look around");
            });
            UIKit.Place((RectTransform)viewBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -322), new Vector2(290, 56));
            autoViewText = viewBtn.GetComponentInChildren<Text>();
            var mask = frame.gameObject.AddComponent<Mask>();   // circular crop of the map
            mask.showMaskGraphic = true;
            var raw = UIKit.NewRect("Minimap", frame.transform);
            UIKit.Stretch(raw, 8, 8, 8, 8);
            var ri = raw.gameObject.AddComponent<RawImage>();
            ri.texture = minimap.texture;
            ri.raycastTarget = false;
        }

        void BuildControls(Transform ct)
        {
            // joystick
            var jb = UIKit.Box(ct, "JoystickBase", new Color(1, 1, 1, 0.18f), true);
            UIKit.Place(jb.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(260, 260), new Vector2(320, 320));
            var knob = UIKit.Box(jb.transform, "Knob", new Color(1, 1, 1, 0.5f), true);
            UIKit.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));
            knob.raycastTarget = false;
            var js = jb.gameObject.AddComponent<Joystick>();
            js.baseRect = jb.rectTransform; js.knob = knob.rectTransform;

            // fire
            var fire = UIKit.Btn(ct, "FIRE", 40, new Color(0.85f, 0.15f, 0.12f, 0.8f), new Vector2(250, 250), null, true);
            UIKit.Place((RectTransform)fire.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-200, 200), new Vector2(250, 250));
            fire.gameObject.AddComponent<HoldButton>();

            // reload
            var rel = UIKit.Btn(ct, "RELOAD", 26, new Color(0.2f, 0.4f, 0.8f, 0.8f), new Vector2(150, 150), () => GameInput.PressReload(), true);
            UIKit.Place((RectTransform)rel.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-440, 120), new Vector2(150, 150));

            // switch weapon
            var sw = UIKit.Btn(ct, "", 28, new Color(0.9f, 0.6f, 0.1f, 0.8f), new Vector2(150, 150), () => GameInput.PressSwitch(), true);
            UIKit.Place((RectTransform)sw.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-120, 420), new Vector2(150, 150));
            // gun symbol drawn from simple shapes: barrel, slide, grip, trigger guard
            gunIcon = new Image[4];
            (Vector2 pos, Vector2 size, float rot)[] parts =
            {
                (new Vector2(6, 14), new Vector2(86, 20), 0f),      // slide / barrel
                (new Vector2(-6, 2), new Vector2(60, 16), 0f),      // frame
                (new Vector2(-20, -18), new Vector2(22, 44), -14f), // grip
                (new Vector2(2, -6), new Vector2(18, 6), 0f),       // trigger guard
            };
            for (int i = 0; i < 4; i++)
            {
                var piece = UIKit.Box(sw.transform, "GunPart" + i, Color.white);
                piece.raycastTarget = false;
                UIKit.Place(piece.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), parts[i].pos, parts[i].size);
                piece.rectTransform.localRotation = Quaternion.Euler(0, 0, parts[i].rot);
                gunIcon[i] = piece;
            }
            gunCaption = UIKit.Txt(sw.transform, "PISTOL", 17, Color.white);
            gunCaption.raycastTarget = false;
            UIKit.Place(gunCaption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(150, 26));

            // context action (enter vehicle / shop / garage / rest)
            var act = UIKit.Btn(ct, "ACTION", 30, new Color(0.15f, 0.65f, 0.3f, 0.9f), new Vector2(210, 210), () => GameInput.PressInteract(), true);
            UIKit.Place((RectTransform)act.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-390, 330), new Vector2(210, 210));
            promptBtn = act.gameObject;
            promptText = act.GetComponentInChildren<Text>();
            promptBtn.SetActive(false);
        }

        Image[] gunIcon;
        Text gunCaption;

        void Update()
        {
            if (toastText != null && Time.unscaledTime > toastUntil && toastText.text.Length > 0) toastText.text = "";

            // offer pop-up lifetime
            if (offerPanel.activeSelf && (Time.unscaledTime > offerUntil || GameManager.IsDead || GameManager.MenuOpen))
                offerPanel.SetActive(false);

            if (autoViewText != null) autoViewText.text = CameraRig.AutoFollow ? "VIEW: AUTO TURN" : "VIEW: MANUAL";
            var p = GameManager.Player;
            if (p == null) return;
            var hp = p.health;
            float f = Mathf.Clamp01(hp.current / hp.max);
            healthFill.anchorMax = new Vector2(f, 1f);
            healthText.text = "HEALTH  " + Mathf.CeilToInt(hp.current) + " / " + Mathf.CeilToInt(hp.max);
            moneyText.text = "COINS  " + Coins(GameManager.Money);

            var o = Outfits.All[GameManager.OutfitIndex];
            suitText.text = o.name + "  (" + Mathf.RoundToInt(o.armor * 100f) + "% armor)";

            var sh = p.shooter;
            weaponText.text = sh.unarmed ? "EMPTY HANDS" : sh.weapon.name + "   " + sh.ammo + "/" + sh.weapon.mag + (sh.IsReloading ? "   RELOADING..." : "");
            if (gunCaption != null) gunCaption.text = sh.unarmed ? "EMPTY" : sh.weapon.name.ToUpperInvariant();
            if (gunIcon != null) foreach (var gi in gunIcon) gi.color = sh.unarmed ? new Color(1f, 1f, 1f, 0.3f) : Color.white;

            dangerText.gameObject.SetActive(!GameManager.IsDead && World.InDen(p.transform.position));

            // free-coins button: pulses when ready, shows a countdown otherwise
            bool menu = GameManager.MenuOpen;
            freeBtn.gameObject.SetActive(!GameManager.IsDead && !menu);
            teamBtnObj.SetActive(!GameManager.IsDead && !menu);
            if ((GameManager.IsDead || menu) && teamPanel.activeSelf) teamPanel.SetActive(false);
            float wait = AdService.NextFreeCoinsAt - Time.unscaledTime;
            if (wait > 0f)
            {
                freeText.text = "Next free coins in " + Mathf.CeilToInt(wait) + "s";
                freeBtn.image.color = new Color(0.4f, 0.4f, 0.4f, 0.8f);
                freeBtn.transform.localScale = Vector3.one;
            }
            else
            {
                freeText.text = "FREE " + Coins(Balance.AdRewardCoins) + " COINS - WATCH AD";
                freeBtn.image.color = new Color(0.95f, 0.6f, 0.05f, 0.95f);
                freeBtn.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            reviveBtn.gameObject.SetActive(AdService.IsReady);
        }
    }
}
