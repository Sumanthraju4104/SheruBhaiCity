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
        GameObject toastBg;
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
        Text downTitle, reviveLabel;

        public static string Coins(int n) { return n.ToString("N0"); }

        public static void Toast(string msg, float seconds = 2.5f)
        {
            if (I == null || I.toastText == null) return;
            I.toastText.text = msg;
            if (I.toastBg != null) I.toastBg.SetActive(true);
            I.toastUntil = Time.unscaledTime + seconds;
        }

        public static void SetDownMode(bool drowned)
        {
            if (I == null || I.downTitle == null) return;
            I.downTitle.text = drowned ? "SHERU DROWNED!" : "SHERU DOWN!";
            I.reviveLabel.text = drowned ? "WATCH AD - BACK TO START" : "WATCH AD - REVIVE HERE";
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
            BuildPhone(ct);
            BuildBodyguards(ct);

            // top message: black panel, 60% of the screen wide, long text wraps onto the next line
            var tbg = UIKit.Box(ct, "ToastBG", new Color(0f, 0f, 0f, 0.85f));
            tbg.rectTransform.anchorMin = new Vector2(0.2f, 1f);
            tbg.rectTransform.anchorMax = new Vector2(0.8f, 1f);
            tbg.rectTransform.pivot = new Vector2(0.5f, 1f);
            tbg.rectTransform.anchoredPosition = new Vector2(0, -150);
            tbg.rectTransform.sizeDelta = new Vector2(0, 80);
            tbg.raycastTarget = false;
            var tvl = tbg.gameObject.AddComponent<VerticalLayoutGroup>();
            tvl.padding = new RectOffset(28, 28, 12, 12);
            tvl.childControlWidth = true; tvl.childControlHeight = true; tvl.childForceExpandHeight = false;
            var tfit = tbg.gameObject.AddComponent<ContentSizeFitter>();
            tfit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            toastBg = tbg.gameObject;
            toastBg.SetActive(false);
            toastText = UIKit.Txt(tbg.transform, "", 40, Color.white);
            toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
            toastText.verticalOverflow = VerticalWrapMode.Overflow;
            toastText.raycastTarget = false;

            dangerText = UIKit.Txt(ct, "HYENA TERRITORY - DANGER!", 52, new Color(1f, 0.2f, 0.15f));
            UIKit.Place(dangerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(1200, 80));
            dangerText.gameObject.SetActive(false);
            waveText = UIKit.Txt(ct, "", 34, new Color(1f, 0.85f, 0.3f));
            UIKit.Place(waveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1000, 50));
            BuildReticle(ct);
            BuildWheel(ct);
            speedText = UIKit.Txt(ct, "", 46, Color.white, TextAnchor.MiddleLeft);
            UIKit.Place(speedText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 330), new Vector2(400, 60));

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

            // always-available "watch an ad, get Ghop Ghop Bit Coins" button
            freeBtn = UIKit.Btn(ct, "", 20, new Color(0.95f, 0.6f, 0.05f, 0.95f), new Vector2(460, 50), () =>
            {
                if (Time.unscaledTime < AdService.NextFreeCoinsAt) { Toast("You can watch an ad for free coins again in " + AdService.WaitText(AdService.NextFreeCoinsAt - Time.unscaledTime) + ". Please wait a little!", 3.5f); return; }
                AdService.WatchForCoins();
            });
            UIKit.Place((RectTransform)freeBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -212), new Vector2(460, 50));
            freeText = freeBtn.GetComponentInChildren<Text>();
        }

        // ---- "MY TEAM" dropdown: choose who follows Sheru ----
        GameObject teamBtnObj, teamPanel;
        float teamCloseAt;     // the dropdown closes itself 3 s after the last selection
        Text[] teamRowText = new Text[6];
        Button[] teamRowBtn = new Button[6];
        static readonly string[] TeamNames = { "Panther", "Cheetah", "Bear", "Chota Sheru (son)", "EVERYONE FOLLOWS", "NOBODY FOLLOWS" };

        void BuildTeam(Transform ct)
        {
            var tb = UIKit.Btn(ct, "MY TEAM", 20, new Color(0.2f, 0.35f, 0.7f, 0.95f), new Vector2(210, 46), () => { phonePanel.SetActive(false); teamPanel.SetActive(!teamPanel.activeSelf); teamCloseAt = 0f; RefreshTeam(); });
            UIKit.Place((RectTransform)tb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -270), new Vector2(210, 46));
            teamBtnObj = tb.gameObject;

            var panel = UIKit.RoundBox(ct, "TeamPanel", new Color(0.05f, 0.05f, 0.1f, 0.94f));
            UIKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(242, -270), new Vector2(316, 6 * 52 + 10));
            teamPanel = panel.gameObject;
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var b = UIKit.Btn(panel.transform, "", 19, new Color(0.3f, 0.3f, 0.35f), new Vector2(300, 46), () => TeamClick(idx));
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6 - i * 52), new Vector2(300, 46));
                teamRowBtn[i] = b;
                teamRowText[i] = b.GetComponentInChildren<Text>();
            }
            teamPanel.SetActive(false);
        }

        // ---- PHONE: lists Sheru's vehicles; tapping one brings it to him ----
        GameObject phoneBtnObj, phonePanel;

        void BuildPhone(Transform ct)
        {
            var pb = UIKit.Btn(ct, "Summon Vehicle", 20, new Color(0.15f, 0.55f, 0.55f, 0.95f), new Vector2(210, 46), () => TogglePhone());
            UIKit.Place((RectTransform)pb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -322), new Vector2(210, 46));
            phoneBtnObj = pb.gameObject;
            var label = pb.GetComponentInChildren<Text>();
            if (label != null) UIKit.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16, 0), new Vector2(150, 40));
            // little phone icon
            var body = UIKit.RoundBox(pb.transform, "PhoneIcon", Color.white);
            body.raycastTarget = false;
            UIKit.Place(body.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(20, 32));
            var screen = UIKit.RoundBox(body.transform, "Screen", new Color(0.1f, 0.2f, 0.25f));
            screen.raycastTarget = false;
            UIKit.Place(screen.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(15, 24));

            var panel = UIKit.RoundBox(ct, "PhonePanel", new Color(0.05f, 0.05f, 0.1f, 0.95f));
            UIKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(242, -322), new Vector2(316, 100));
            phonePanel = panel.gameObject;
            phonePanel.SetActive(false);
        }

        GameObject bullBtnObj;
        Image bullBtnImg;

        void BuildBodyguards(Transform ct)
        {
            var bb = UIKit.Btn(ct, "BODYGUARDS", 20, new Color(0.45f, 0.3f, 0.2f, 0.95f), new Vector2(210, 46), () => GameManager.ToggleBodyguards());
            UIKit.Place((RectTransform)bb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -374), new Vector2(210, 46));
            bullBtnObj = bb.gameObject;
            bullBtnImg = bb.GetComponent<Image>();
        }

        void TogglePhone()
        {
            if (phonePanel.activeSelf) { phonePanel.SetActive(false); return; }
            teamPanel.SetActive(false);
            var rt = (RectTransform)phonePanel.transform;
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
            var list = GameManager.MyVehicles();
            int cols = list.Count > 8 ? 2 : 1;
            int perCol = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)cols));
            rt.sizeDelta = new Vector2(cols * 316, perCol * 52 + 10);
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                int c = i / perCol, r = i % perCol;
                string name = def.name + (GameManager.OwnedVehicles.Contains((int)def.kind) ? "" : GameManager.IsRented(def.kind) ? "  (rented)" : "  (show on map)");
                var b = UIKit.Btn(rt, name, 17, new Color(0.2f, 0.4f, 0.45f), new Vector2(300, 46), () =>
                {
                    GameManager.CallVehicle(def.kind);
                    phonePanel.SetActive(false);
                });
                UIKit.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(8 + c * 316 + 150, -6 - r * 52 - 23), new Vector2(300, 46));
            }
            phonePanel.SetActive(true);
        }

        void TeamClick(int i)
        {
            if (i < 4) GameManager.SetFollower(GameManager.TeamTypes[i], !GameManager.IsFollower(GameManager.TeamTypes[i]));
            else foreach (var t in GameManager.TeamTypes) GameManager.SetFollower(t, i == 4);
            teamCloseAt = Time.unscaledTime + 3f;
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
            mapZoom = 1f; mapPan = Vector2.zero; ApplyMapZoom();
            mapPanel.SetActive(true);
            GameManager.SetMenuOpen(true);
        }

        // ---- destination pin: set on the big map; shows a route line there, a beacon in the world and an arrow on screen ----
        const float MapK = 900f / 550f;
        RectTransform mapRaw, pinMark, navArrow;
        Image[] dots;
        Text pinLabel, navText;
        GameObject navGroup, pinAnchor;
        bool hasPin;
        Vector3 pinPos;

        void OnMapTap(UnityEngine.EventSystems.PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRaw, e.position, e.pressEventCamera, out local)) return;
            SetPin(new Vector3(Mathf.Clamp(local.x / MapK, -255f, 255f), 0f, Mathf.Clamp(local.y / MapK, -255f, 255f)));
        }

        void SetPin(Vector3 w)
        {
            hasPin = true; pinPos = w;
            if (pinAnchor != null) Destroy(pinAnchor);
            pinAnchor = new GameObject("DestinationPin");
            pinAnchor.transform.position = w;
            var col = new Color(1f, 0.2f, 0.3f);
            var beam = Prim.Glow(PrimitiveType.Cylinder, pinAnchor.transform, Vector3.up * 30f, new Vector3(1.2f, 30f, 1.2f), col, 2.5f);
            beam.transform.localPosition = Vector3.up * 30f;
            Blip.Add(pinAnchor.transform, col, 10f);
            pinMark.anchoredPosition = new Vector2(w.x * MapK, w.z * MapK);
            pinMark.gameObject.SetActive(true);
            Toast("Pin dropped! Follow the arrow or the red light beam.", 3f);
        }

        void ClearPin()
        {
            hasPin = false;
            if (pinAnchor != null) Destroy(pinAnchor);
            pinAnchor = null;
            if (pinMark != null) pinMark.gameObject.SetActive(false);
            if (dots != null) foreach (var d in dots) d.gameObject.SetActive(false);
            if (navGroup != null) navGroup.SetActive(false);
        }

        void NavUpdate(PlayerController p)
        {
            if (!hasPin) return;
            Vector3 d = pinPos - p.transform.position; d.y = 0;
            float dist = d.magnitude;
            if (dist < 8f) { Toast("You have arrived at your destination!", 3f); ClearPin(); return; }
            navGroup.SetActive(!GameManager.IsDead);
            string txt = "DESTINATION  " + Mathf.RoundToInt(dist) + " m";
            navText.text = txt;
            float ang = Vector3.SignedAngle(Quaternion.Euler(0, CameraRig.Yaw, 0) * Vector3.forward, d, Vector3.up);
            navArrow.localRotation = Quaternion.Euler(0, 0, 90f - ang);
            if (mapPanel.activeSelf)
            {
                pinLabel.text = Mathf.RoundToInt(dist) + " m";
                Vector2 a = new Vector2(p.transform.position.x, p.transform.position.z) * MapK;
                Vector2 b = new Vector2(pinPos.x, pinPos.z) * MapK;
                float len = Vector2.Distance(a, b);
                int n = Mathf.Min(dots.Length, Mathf.FloorToInt(len / 28f));
                for (int i = 0; i < dots.Length; i++)
                {
                    bool on = i < n;
                    if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on);
                    if (on) dots[i].rectTransform.anchoredPosition = Vector2.Lerp(a, b, (i + 1f) / (n + 1f));
                }
            }
        }

        float mapZoom = 1f;
        Vector2 mapPan;
        const float MapZoomMax = 3.5f;

        void ZoomMap(float factor)
        {
            mapZoom = Mathf.Clamp(mapZoom * factor, 1f, MapZoomMax);
            ApplyMapZoom();
        }

        void PanMap(Vector2 screenDelta)
        {
            var canvas = mapRaw.GetComponentInParent<Canvas>();
            float s = canvas != null ? canvas.scaleFactor : 1f;
            mapPan += screenDelta / Mathf.Max(0.01f, s);
            ApplyMapZoom();
        }

        void ApplyMapZoom()
        {
            if (mapRaw == null) return;
            float lim = (mapZoom - 1f) * 450f;
            mapPan = new Vector2(Mathf.Clamp(mapPan.x, -lim, lim), Mathf.Clamp(mapPan.y, -lim, lim));
            mapRaw.localScale = new Vector3(mapZoom, mapZoom, 1f);
            mapRaw.anchoredPosition = mapPan;
        }

        float lastPinch;
        /// <summary>Pinch with two fingers, or use the mouse wheel, to zoom the big map.</summary>
        void MapZoomInput()
        {
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && ts.touches.Count >= 2)
            {
                var a = ts.touches[0]; var b = ts.touches[1];
                if (a.press.isPressed && b.press.isPressed)
                {
                    float d = Vector2.Distance(a.position.ReadValue(), b.position.ReadValue());
                    if (lastPinch > 1f && d > 1f) ZoomMap(d / lastPinch);
                    lastPinch = d;
                    return;
                }
            }
            lastPinch = 0f;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null)
            {
                float sc = m.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > 0.1f) ZoomMap(sc > 0 ? 1.2f : 1f / 1.2f);
            }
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
            mapRaw = raw;
            frame.gameObject.AddComponent<RectMask2D>();   // zoomed map is cropped to the frame

            // tapping the map drops the destination pin
            var tapLayer = UIKit.Box(raw, "TapLayer", new Color(0, 0, 0, 0.003f));
            UIKit.Stretch(tapLayer.rectTransform);
            tapLayer.gameObject.AddComponent<MapTap>().onTap = OnMapTap;
            tapLayer.GetComponent<MapTap>().onDrag = PanMap;

            float k = MapK;   // pixels per world unit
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
                ("POND", World.PondCenter, new Color(0.6f, 0.85f, 1f)),
                ("FUEL STATION", World.FuelPump, new Color(1f, 0.6f, 0.1f)),
                ("HELIPAD", World.Helipad, new Color(1f, 0.85f, 0.3f)),
                ("SEA DOCK", new Vector3(World.Bound - 6f, 0, World.SeaDock.z), new Color(0.6f, 0.85f, 1f)),
            };
            foreach (var pl in places)
            {
                var t = UIKit.Txt(raw, pl.Item1, 24, pl.Item3);
                UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(pl.Item2.x * k, pl.Item2.z * k), new Vector2(320, 40));
            }
            // route guide: dotted line from Sheru to the pin, the pin itself and its distance label
            dots = new Image[70];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = UIKit.Box(raw, "RouteDot", new Color(1f, 0.9f, 0.2f, 0.95f), true);
                d.raycastTarget = false;
                UIKit.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
                d.gameObject.SetActive(false);
                dots[i] = d;
            }
            var pm = UIKit.Box(raw, "Pin", new Color(0.95f, 0.15f, 0.2f), true);
            pm.raycastTarget = false;
            UIKit.Place(pm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            var pin2 = UIKit.Box(pm.transform, "PinCore", Color.white, true);
            pin2.raycastTarget = false;
            UIKit.Place(pin2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11));
            pinLabel = UIKit.Txt(pm.transform, "", 22, Color.white);
            pinLabel.raycastTarget = false;
            UIKit.Place(pinLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 34), new Vector2(360, 34));
            pinMark = pm.rectTransform;
            pinMark.gameObject.SetActive(false);

            var title = UIKit.Txt(dim.transform, "VILLAGE MAP   -   TAP TO DROP A PIN  -  DRAG TO MOVE  -  PINCH OR + / - TO ZOOM", 26, Color.white);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1700, 50));
            var clr = UIKit.Btn(dim.transform, "CLEAR PIN", 20, new Color(0.7f, 0.25f, 0.2f), new Vector2(190, 48), ClearPin);
            UIKit.Place((RectTransform)clr.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 40), new Vector2(190, 48));
            var cls = UIKit.Btn(dim.transform, "CLOSE", 20, new Color(0.3f, 0.3f, 0.4f), new Vector2(190, 48), CloseMap);
            UIKit.Place((RectTransform)cls.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(190, 48));
            var zin = UIKit.Btn(dim.transform, "+", 52, new Color(0.2f, 0.55f, 0.3f, 0.95f), new Vector2(90, 90), () => ZoomMap(1.5f), true);
            UIKit.Place((RectTransform)zin.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 60), new Vector2(90, 90));
            var zout = UIKit.Btn(dim.transform, "-", 52, new Color(0.6f, 0.3f, 0.2f, 0.95f), new Vector2(90, 90), () => ZoomMap(1f / 1.5f), true);
            UIKit.Place((RectTransform)zout.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, -60), new Vector2(90, 90));
            mapPanel.SetActive(false);

            // on-screen guidance while a pin is set: distance and an arrow pointing the way
            var ng = UIKit.NewRect("NavGroup", ct);
            UIKit.Place(ng, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -285), new Vector2(10, 10));
            navGroup = ng.gameObject;
            navText = UIKit.Txt(ng, "", 26, new Color(1f, 0.9f, 0.3f));
            UIKit.Place(navText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(600, 36));
            navArrow = Chevron(ng, 90f, 0.6f);
            UIKit.Place(navArrow, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(10, 10));
            navGroup.SetActive(false);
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
            downTitle = t;

            reviveBtn = UIKit.Btn(dp.transform, "WATCH AD - REVIVE HERE", 40, new Color(0.15f, 0.65f, 0.3f), new Vector2(720, 120), () =>
            {
                AdService.ShowRewarded(ok =>
                {
                    if (ok) GameManager.ChooseRespawn(1);
                });
            });
            UIKit.Place((RectTransform)reviveBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(720, 120));
            reviveLabel = reviveBtn.GetComponentInChildren<Text>();

            var hosp = UIKit.Btn(dp.transform, "GO TO HOSPITAL  (lose 10% Ghop Ghop Bit Coins)", 32, new Color(0.35f, 0.35f, 0.4f), new Vector2(720, 90), () => GameManager.ChooseRespawn(2));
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
            var viewBtn = UIKit.Btn(ct, "", 18, new Color(0.2f, 0.2f, 0.25f, 0.85f), new Vector2(230, 42), () =>
            {
                CameraRig.AutoFollow = !CameraRig.AutoFollow;
                PlayerPrefs.SetInt("sb_autoview", CameraRig.AutoFollow ? 1 : 0);
                Toast(CameraRig.AutoFollow ? "Auto view ON: the camera turns with Sheru" : "Auto view OFF: drag to look around");
            });
            UIKit.Place((RectTransform)viewBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -322), new Vector2(230, 42));
            autoViewText = viewBtn.GetComponentInChildren<Text>();

            // sound on / off (remembered)
            bool soundOn = PlayerPrefs.GetInt("sb_sound", 1) == 1;
            AudioListener.volume = soundOn ? 1f : 0f;
            Text soundText = null;
            var soundBtn = UIKit.Btn(ct, soundOn ? "SOUND: ON" : "SOUND: OFF", 17, new Color(0.2f, 0.3f, 0.45f, 0.9f), new Vector2(230, 42), () =>
            {
                bool on = AudioListener.volume < 0.5f;
                AudioListener.volume = on ? 1f : 0f;
                PlayerPrefs.SetInt("sb_sound", on ? 1 : 0);
                if (soundText != null) soundText.text = on ? "SOUND: ON" : "SOUND: OFF";
            });
            UIKit.Place((RectTransform)soundBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -372), new Vector2(230, 42));
            soundText = soundBtn.GetComponentInChildren<Text>();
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
            UIKit.Place(jb.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(210, 210), new Vector2(300, 300));
            var knob = UIKit.Box(jb.transform, "Knob", new Color(1, 1, 1, 0.5f), true);
            UIKit.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(125, 125));
            knob.raycastTarget = false;
            joyObj = jb.gameObject;
            var js = jb.gameObject.AddComponent<Joystick>();
            js.baseRect = jb.rectTransform; js.knob = knob.rectTransform; js.radius = 105f;

            // fire
            var fire = UIKit.Btn(ct, "FIRE", 40, new Color(0.85f, 0.15f, 0.12f, 0.8f), new Vector2(225, 225), null, true);
            UIKit.Place((RectTransform)fire.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-140, 150), new Vector2(225, 225));
            fire.gameObject.AddComponent<HoldButton>();
            fireObj = fire.gameObject;

            // reload
            var rel = UIKit.Btn(ct, "RELOAD", 22, new Color(0.2f, 0.4f, 0.8f, 0.8f), new Vector2(135, 135), () => GameInput.PressReload(), true);
            UIKit.Place((RectTransform)rel.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-375, 90), new Vector2(135, 135));
            relObj = rel.gameObject;

            // switch weapon
            var sw = UIKit.Btn(ct, "", 28, new Color(0.9f, 0.6f, 0.1f, 0.8f), new Vector2(135, 135), null, true);
            var toh = sw.gameObject.AddComponent<TapOrHold>();
            toh.onTap = () => GameInput.PressSwitch();
            toh.onHold = OpenWheel;
            UIKit.Place((RectTransform)sw.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-100, 335), new Vector2(135, 135));
            swObj = sw.gameObject;
            var jump = UIKit.Btn(ct, "JUMP", 22, new Color(0.3f, 0.5f, 0.9f, 0.85f), new Vector2(125, 125), () => GameInput.PressJump(), true);
            UIKit.Place((RectTransform)jump.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-100, 480), new Vector2(125, 125));
            jumpObj = jump.gameObject;
            // sprint: just above the joystick (also kicks in by holding the stick fully forward for 3 s)
            var spr = UIKit.Btn(ct, "SPRINT", 20, new Color(0.95f, 0.55f, 0.1f, 0.8f), new Vector2(120, 120), () => GameInput.ToggleSprint(), true);
            sprintImg = spr.image;
            UIKit.Place((RectTransform)spr.transform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(210, 470), new Vector2(120, 120));
            sprintObj = spr.gameObject;
            BuildDriveControls(ct);
            // gun symbol drawn from simple shapes: barrel, slide, grip, trigger guard
            gunIcon = new Image[4];
            (Vector2 pos, Vector2 size, float rot)[] parts =
            {
                (new Vector2(7, 16), new Vector2(101, 23), 0f),      // slide / barrel
                (new Vector2(-7, 2), new Vector2(70, 19), 0f),      // frame
                (new Vector2(-23, -21), new Vector2(26, 51), -14f), // grip
                (new Vector2(2, -7), new Vector2(21, 7), 0f),       // trigger guard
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
            var act = UIKit.Btn(ct, "ACTION", 22, new Color(0.1f, 0.75f, 0.25f, 0.95f), new Vector2(140, 140), () => GameInput.PressInteract(), true);
            UIKit.Place((RectTransform)act.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-300, 250), new Vector2(140, 140));
            promptBtn = act.gameObject;
            promptText = act.GetComponentInChildren<Text>();
            promptBtn.SetActive(false);
        }

        Image[] gunIcon;
        Text gunCaption;
        Text camViewText;
        Image sprintImg;
        GameObject joyObj, fireObj, relObj, swObj, jumpObj, sprintObj, driveObj;

        /// <summary>Arrow made of two bars; rotation 0 = points right, 90 = up, 180 = left, 270 = down.</summary>
        static RectTransform Chevron(Transform parent, float rot, float scale = 1f)
        {
            var holder = UIKit.NewRect("Arrow", parent);
            UIKit.Place(holder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            holder.localRotation = Quaternion.Euler(0, 0, rot);
            for (int i = 0; i < 2; i++)
            {
                var bar = UIKit.RoundBox(holder, "Bar", Color.white);
                bar.raycastTarget = false;
                UIKit.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8, i == 0 ? 22 : -22) * scale, new Vector2(78, 18) * scale);
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? -45f : 45f);
            }
            return holder;
        }

        GameObject DrivePad(Transform parent, string label, int which, Color col, Vector2 anchor, Vector2 pos, Vector2 size, float arrowRot, bool round = true)
        {
            var b = UIKit.Btn(parent, label, round ? 15 : 20, col, size, null, round);
            UIKit.Place((RectTransform)b.transform, anchor, new Vector2(0.5f, 0.5f), pos, size);
            b.gameObject.AddComponent<DriveButton>().which = which;
            if (!float.IsNaN(arrowRot)) Chevron(b.transform, arrowRot, size.x >= 160 ? 0.75f : 0.55f);
            var t = b.GetComponentInChildren<Text>();
            if (t != null && !float.IsNaN(arrowRot)) UIKit.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(size.x, 28));
            return b.gameObject;
        }

        /// <summary>Shown only while driving: steering on the left hand, accelerator and reverse on the right hand.</summary>
        void BuildDriveControls(Transform ct)
        {
            var g = UIKit.NewRect("DriveControls", ct);
            UIKit.Stretch(g);
            driveObj = g.gameObject;
            var steer = new Color(0.4f, 0.37f, 0.33f, 0.72f);
            var grey = steer;
            DrivePad(g, "", 0, steer, new Vector2(0, 0), new Vector2(130, 145), new Vector2(175, 175), 180f);
            DrivePad(g, "", 1, steer, new Vector2(0, 0), new Vector2(340, 145), new Vector2(175, 175), 0f);
            DrivePad(g, "GAS", 2, grey, new Vector2(1, 0), new Vector2(-110, 310), new Vector2(185, 185), 90f);
            DrivePad(g, "REVERSE", 3, grey, new Vector2(1, 0), new Vector2(-110, 120), new Vector2(145, 145), 270f);
            brakeObj = DrivePad(g, "BRAKE", 7, new Color(0.75f, 0.2f, 0.18f, 0.8f), new Vector2(1, 0), new Vector2(-440, 90), new Vector2(115, 115), float.NaN);
            // horn, nitro (hold), helicopter climb / descend
            var hornB = UIKit.Btn(g, "HORN", 20, new Color(0.9f, 0.75f, 0.1f, 0.92f), new Vector2(90, 90), () => GameInput.PressHorn(), true);
            UIKit.Place((RectTransform)hornB.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-300, 395), new Vector2(90, 90));
            nitroBtnObj = DrivePad(g, "NITRO", 4, new Color(0.15f, 0.5f, 0.95f, 0.92f), new Vector2(1, 0), new Vector2(-300, 100), new Vector2(105, 105), 90f, true);
            upObj = DrivePad(g, "UP", 5, new Color(0.2f, 0.65f, 0.85f, 0.92f), new Vector2(1, 0), new Vector2(-520, 355), new Vector2(125, 135), 90f);
            downObj = DrivePad(g, "DOWN", 6, new Color(0.85f, 0.4f, 0.25f, 0.92f), new Vector2(1, 0), new Vector2(-520, 215), new Vector2(125, 135), 270f);

            var nb = UIKit.RoundBox(g, "NitroBar", new Color(0.05f, 0.05f, 0.1f, 0.85f));
            nb.raycastTarget = false;
            UIKit.Place(nb.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-190, 475), new Vector2(260, 22));
            nitroBarObj = nb.gameObject;
            var fb = UIKit.RoundBox(g, "FuelBar", new Color(0.05f, 0.05f, 0.1f, 0.85f));
            fb.raycastTarget = false;
            UIKit.Place(fb.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-190, 450), new Vector2(260, 22));
            fuelBarObj = fb.gameObject;
            var ff = UIKit.RoundBox(fb.transform, "Fill", new Color(1f, 0.65f, 0.1f));
            ff.raycastTarget = false;
            UIKit.Stretch(ff.rectTransform);
            fuelFill = ff.rectTransform; fuelFillImg = ff;
            fuelText = UIKit.Txt(fb.transform, "FUEL", 15, Color.white);
            fuelText.raycastTarget = false;
            UIKit.Stretch(fuelText.rectTransform);
            // camera switch: TPP <-> FPP
            var cv = UIKit.Btn(g, "", 18, new Color(0.25f, 0.2f, 0.45f, 0.85f), new Vector2(80, 80), () => { CameraRig.FirstPerson = !CameraRig.FirstPerson; }, true);
            UIKit.Place((RectTransform)cv.transform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(129, -368), new Vector2(80, 80));   // top-left, under MY TEAM
            camViewText = cv.GetComponentInChildren<Text>();
            var nf = UIKit.RoundBox(nb.transform, "Fill", new Color(0.25f, 0.7f, 1f));
            nf.raycastTarget = false;
            UIKit.Stretch(nf.rectTransform);
            nitroFill = nf.rectTransform;
            var nt = UIKit.Txt(nb.transform, "NITRO", 15, Color.white);
            nt.raycastTarget = false;
            UIKit.Stretch(nt.rectTransform);

            // MODIFY VEHICLE: opens the customisation list (paint, neon, wheels, spoiler) for the car being driven
            var tb = UIKit.Btn(g, "MODIFY VEHICLE", 18, new Color(0.55f, 0.25f, 0.7f, 0.95f), new Vector2(210, 46), () => { tuneOpen = !tuneOpen; });
            UIKit.Place((RectTransform)tb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -322), new Vector2(210, 46));
            tuneBtnObj = tb.gameObject;
            var tp = UIKit.RoundBox(g, "TunePanel", new Color(0.05f, 0.05f, 0.1f, 0.95f));
            UIKit.Place(tp.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(242, -322), new Vector2(410, 4 * 52 + 10));
            tunePanel = tp.gameObject;
            tuneTexts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                int what = i;
                var b = UIKit.Btn(tp.transform, "", 16, new Color(0.35f, 0.2f, 0.5f), new Vector2(394, 46), () => GameManager.TuneVehicle(what));
                UIKit.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(205, -6 - i * 52 - 23), new Vector2(394, 46));
                tuneTexts[i] = b.GetComponentInChildren<Text>();
            }
            driveObj.SetActive(false);
        }

        // ---- weapon wheel (tap the GUN button): pick any owned weapon or bare fists ----
        GameObject wheelPanel;
        RectTransform wheelRing;
        Text wheelInfo;

        void BuildWheel(Transform ct)
        {
            var dim = UIKit.Box(ct, "WeaponWheel", new Color(0, 0, 0, 0.62f));
            UIKit.Stretch(dim.rectTransform);
            var closeBtn = dim.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = dim;
            closeBtn.transition = Selectable.Transition.None;
            closeBtn.onClick.AddListener(CloseWheel);
            wheelPanel = dim.gameObject;
            var disc = UIKit.Box(dim.transform, "Disc", new Color(0.12f, 0.12f, 0.16f, 0.9f), true);
            disc.sprite = UIKit.GlossyCircle;
            disc.raycastTarget = false;
            UIKit.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 720));
            wheelRing = disc.rectTransform;
            wheelInfo = UIKit.Txt(disc.transform, "", 28, Color.white);
            UIKit.Place(wheelInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 140));
            wheelPanel.SetActive(false);
        }

        void OpenWheel()
        {
            if (GameManager.MenuOpen || GameManager.IsDead) return;
            var p = GameManager.Player;
            if (p == null || p.vehicle != null) return;
            for (int i = wheelRing.childCount - 1; i >= 0; i--)
                if (wheelRing.GetChild(i).name.StartsWith("Slot")) Destroy(wheelRing.GetChild(i).gameObject);
            var owned = new System.Collections.Generic.List<int>(GameManager.OwnedWeapons);
            owned.Sort();
            int n = owned.Count + 1;            // + bare fists
            float radius = n > 8 ? 285f : 255f;
            float size = n > 8 ? 112f : 130f;
            for (int i = 0; i < n; i++)
            {
                float a = (360f * i / n) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
                bool fist = i == n - 1;
                int idx = fist ? -1 : owned[i];
                bool current = fist ? GameManager.Unarmed : (!GameManager.Unarmed && GameManager.WeaponIndex == idx);
                string name = fist ? "FISTS" : Weapons.Player[idx].name;
                Color col = current ? new Color(0.95f, 0.7f, 0.1f, 0.95f) : new Color(0.3f, 0.32f, 0.4f, 0.95f);
                var b = UIKit.Btn(wheelRing, name, 15, col, new Vector2(size, size), () =>
                {
                    if (fist) GameManager.EquipFists(); else GameManager.EquipWeapon(idx);
                    Toast(fist ? "Empty hands" : Weapons.Player[idx].name);
                    CloseWheel();
                }, true);
                b.gameObject.name = "Slot" + i;
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
                var t = b.GetComponentInChildren<Text>();
                if (t != null)
                {
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    UIKit.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(size - 10, 44));
                }
                // little gun silhouette (length follows the gun) above the name
                var bar = UIKit.Box(b.transform, "Gun", fist ? new Color(1f, 0.85f, 0.7f) : Color.Lerp(Color.white, Weapons.Player[idx].color, 0.35f));
                bar.raycastTarget = false;
                float len = fist ? 26f : Mathf.Clamp(Weapons.Player[idx].gunLength * 120f, 34f, 78f);
                UIKit.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 16), new Vector2(len, fist ? 26f : 12f));
                if (!fist)
                {
                    var grip = UIKit.Box(b.transform, "Grip", bar.color);
                    grip.raycastTarget = false;
                    UIKit.Place(grip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-len * 0.25f, 4), new Vector2(10, 18));
                }
            }
            var sh = p.shooter;
            wheelInfo.text = "WEAPONS\n" + (sh.unarmed ? "Fists" : sh.weapon.name + "\n" + sh.ammo + " / " + sh.weapon.mag);
            wheelPanel.transform.SetAsLastSibling();
            wheelPanel.SetActive(true);
            GameManager.SetMenuOpen(true);
        }

        void CloseWheel()
        {
            if (!wheelPanel.activeSelf) return;
            wheelPanel.SetActive(false);
            GameManager.SetMenuOpen(false);
        }

        Text waveText, speedText;
        RectTransform reticle;
        Image[] reticleParts;

        /// <summary>Aiming crosshair: drawn on screen where the bullet will go; turns red when locked on a hyena.</summary>
        void BuildReticle(Transform ct)
        {
            reticle = UIKit.NewRect("Crosshair", ct);
            UIKit.Place(reticle, new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            reticleParts = new Image[6];
            var ring = UIKit.Box(reticle, "Ring", new Color(1f, 1f, 1f, 0.28f), true);
            ring.raycastTarget = false;
            UIKit.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
            reticleParts[0] = ring;
            var dot = UIKit.Box(reticle, "Dot", Color.white, true);
            dot.raycastTarget = false;
            UIKit.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));
            reticleParts[1] = dot;
            for (int i = 0; i < 4; i++)
            {
                bool horiz = i < 2;
                float sgn = i % 2 == 0 ? 1f : -1f;
                var bar = UIKit.Box(reticle, "Tick", Color.white);
                bar.raycastTarget = false;
                UIKit.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), horiz ? new Vector2(sgn * 22f, 0) : new Vector2(0, sgn * 22f), horiz ? new Vector2(14, 3) : new Vector2(3, 14));
                reticleParts[2 + i] = bar;
            }
            reticle.gameObject.SetActive(false);
        }

        void UpdateReticle(PlayerController p)
        {
            Vector3 pt = Vector3.zero; bool onT = false;
            var c = Camera.main;
            bool show = !GameManager.IsDead && !GameManager.MenuOpen && c != null && p.AimInfo(out pt, out onT);
            if (show)
            {
                Vector3 sp = c.WorldToScreenPoint(pt);
                if (sp.z <= 0f) show = false;
                else
                {
                    var canvas = reticle.GetComponentInParent<Canvas>();
                    float k = canvas != null ? canvas.scaleFactor : 1f;
                    reticle.anchoredPosition = new Vector2(sp.x, sp.y) / k;
                    Color col = onT ? new Color(1f, 0.2f, 0.2f) : Color.white;
                    for (int i = 1; i < reticleParts.Length; i++) reticleParts[i].color = col;
                    reticleParts[0].color = new Color(col.r, col.g, col.b, 0.3f);
                }
            }
            if (reticle.gameObject.activeSelf != show) reticle.gameObject.SetActive(show);
        }

        GameObject nitroBtnObj, brakeObj, upObj, downObj, nitroBarObj, tuneBtnObj, tunePanel;
        RectTransform nitroFill, fuelFill;
        GameObject fuelBarObj;
        Image fuelFillImg;
        Text fuelText;
        Text[] tuneTexts;
        bool tuneOpen;

        public static void PinTo(Vector3 w, string name) { if (I != null) I.SetPin(w); }

        /// <summary>Per-vehicle driving widgets: nitro for cars, climb/descend for the helicopter, TUNE for customisable cars.</summary>
        void UpdateDriveExtras(Vehicle dv)
        {
            if (driveObj == null || tunePanel == null) return;
            bool tunable = dv != null && Tuning.Customisable(dv.def.kind);
            bool heli = dv != null && dv.IsHeli, boat = dv != null && dv.IsBoat;
            nitroBtnObj.SetActive(dv != null && !heli);
            brakeObj.SetActive(dv != null && !heli);
            speedText.text = dv != null ? Mathf.RoundToInt(dv.Speed * 3.6f) + " Km/h" : "";
            nitroBarObj.SetActive(dv != null && !heli);
            upObj.SetActive(heli); downObj.SetActive(heli);
            if (fuelBarObj != null)
            {
                fuelBarObj.SetActive(dv != null && dv.UsesFuel);
                if (dv != null && dv.UsesFuel)
                {
                    fuelFill.anchorMax = new Vector2(Mathf.Clamp01(dv.fuel), 1f);
                    fuelFillImg.color = dv.fuel < 0.2f ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.65f, 0.1f);
                    fuelText.text = "FUEL" + (GameManager.FuelCans > 0 ? "   (cans: " + GameManager.FuelCans + ")" : "")
                        + (dv.fuel < 0.2f ? "   STATION " + Mathf.RoundToInt(Util.FlatDist(dv.transform.position, World.FuelPump)) + " m" : "");
                }
            }
            tuneBtnObj.SetActive(tunable);
            if (!tunable) tuneOpen = false;
            tunePanel.SetActive(tuneOpen);
            if (dv != null)
            {
                nitroFill.anchorMax = new Vector2(Mathf.Clamp01(dv.nitro), 1f);
                if (tuneOpen) for (int i = 0; i < 4; i++) if (tuneTexts[i] != null) tuneTexts[i].text = Tuning.Label(dv.def.kind, i);
            }
        }

        static bool Over(GameObject g, Vector2 screen)
        {
            if (g == null || !g.activeInHierarchy) return false;
            var rt = (RectTransform)g.transform;
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screen, cam);
        }

        /// <summary>Tapping anywhere outside an open dropdown (MY TEAM / PHONE) closes it.</summary>
        void CloseDropdownsOnOutsideTap()
        {
            var ptr = UnityEngine.InputSystem.Pointer.current;
            if (ptr == null || !ptr.press.wasPressedThisFrame) return;
            bool tuneShown = tunePanel != null && tunePanel.activeSelf;
            if (!teamPanel.activeSelf && !phonePanel.activeSelf && !tuneShown) return;
            Vector2 pos = ptr.position.ReadValue();
            // any tap outside the TUNE menu (even on another button) closes it
            if (tuneShown && !Over(tunePanel, pos) && !Over(tuneBtnObj, pos)) { tuneOpen = false; tunePanel.SetActive(false); tuneShown = false; }
            if (!teamPanel.activeSelf && !phonePanel.activeSelf) return;
            // taps on an open menu (or its own button) are left alone; a tap anywhere else closes MY TEAM / PHONE / TUNE
            if (Over(teamPanel, pos) || Over(phonePanel, pos) || Over(teamBtnObj, pos) || Over(phoneBtnObj, pos)) return;

            teamPanel.SetActive(false); teamCloseAt = 0f;
            phonePanel.SetActive(false);

        }

        void Update()
        {
            CloseDropdownsOnOutsideTap();
            if (mapPanel != null && mapPanel.activeSelf) MapZoomInput();
            if (toastText != null && Time.unscaledTime > toastUntil && toastText.text.Length > 0)
            {
                toastText.text = "";
                if (toastBg != null) toastBg.SetActive(false);
            }

            // offer pop-up lifetime
            if (offerPanel.activeSelf && (Time.unscaledTime > offerUntil || GameManager.IsDead || GameManager.MenuOpen))
                offerPanel.SetActive(false);

            if (autoViewText != null) autoViewText.text = CameraRig.AutoFollow ? "VIEW: AUTO TURN" : "VIEW: MANUAL";
            var p = GameManager.Player;
            if (p == null) return;
            NavUpdate(p);
            // driving: pedals and steering buttons replace the joystick and gun buttons
            bool driving = p.vehicle != null;
            if (camViewText != null) camViewText.text = "\u21BB\n" + (CameraRig.FirstPerson ? "TPP" : "FPP");
            if (driveObj != null && driveObj.activeSelf != driving)
            {
                driveObj.SetActive(driving);
                joyObj.SetActive(!driving);
                fireObj.SetActive(!driving);
                relObj.SetActive(!driving);
                swObj.SetActive(!driving);
                jumpObj.SetActive(!driving);
                sprintObj.SetActive(!driving);
            }
            if (sprintImg != null)
                sprintImg.color = GameInput.SprintOn ? new Color(0.15f, 0.8f, 0.3f, 0.95f) : new Color(0.95f, 0.55f, 0.1f, 0.8f);
            UpdateDriveExtras(p.vehicle);
            UpdateReticle(p);
            waveText.text = HyenaWaves.NearDen(p.transform.position) ? HyenaWaves.Status : "";
            var hp = p.health;
            float f = Mathf.Clamp01(hp.current / hp.max);
            healthFill.anchorMax = new Vector2(f, 1f);
            healthText.text = "HEALTH  " + Mathf.CeilToInt(hp.current) + " / " + Mathf.CeilToInt(hp.max);
            moneyText.text = "GHOP GHOP BIT COINS  " + Coins(GameManager.Money);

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
            bool phoneOk = !GameManager.IsDead && !menu && p.vehicle == null;
            phoneBtnObj.SetActive(phoneOk);
            bullBtnObj.SetActive(phoneOk);
            bullBtnImg.color = GameManager.BullsOn ? new Color(0.75f, 0.2f, 0.15f, 0.95f) : new Color(0.45f, 0.3f, 0.2f, 0.95f);
            if (!phoneOk && phonePanel.activeSelf) phonePanel.SetActive(false);
            if ((GameManager.IsDead || menu) && teamPanel.activeSelf) teamPanel.SetActive(false);
            if (teamPanel.activeSelf && teamCloseAt > 0f && Time.unscaledTime >= teamCloseAt) { teamPanel.SetActive(false); teamCloseAt = 0f; }
            float wait = AdService.NextFreeCoinsAt - Time.unscaledTime;
            if (wait > 0f)
            {
                freeText.text = "Next free Ghop Ghop Bit Coins in " + Mathf.CeilToInt(wait) + "s";
                freeBtn.image.color = new Color(0.4f, 0.4f, 0.4f, 0.8f);
                freeBtn.transform.localScale = Vector3.one;
            }
            else
            {
                freeText.text = "FREE " + Coins(Balance.AdRewardCoins) + " GHOP GHOP BIT COINS - AD";
                freeBtn.image.color = new Color(0.95f, 0.6f, 0.05f, 0.95f);
                freeBtn.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            reviveBtn.gameObject.SetActive(true);
        }
    }
}
