using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>
    /// Full-screen shop (Sheru Mall) and garage menus. The game is paused while a menu is open.
    /// Anything the player cannot afford gets a "WATCH AD +1,000" button right on that row.
    /// </summary>
    public class MenuUI : MonoBehaviour
    {
        enum Mode { None, Shop, Garage, Collection }
        enum Tab { Clothes, Weapons, Supplies }

        static MenuUI I;
        static readonly Color AdOrange = new Color(0.95f, 0.55f, 0.05f);

        GameObject overlay;
        Text title, moneyLabel;
        RectTransform rows;
        GameObject tabBar;
        Button[] tabButtons;
        Mode mode;
        Tab tab;

        public static void Create(Transform canvas)
        {
            var go = new GameObject("MenuUI");
            go.transform.SetParent(canvas, false);
            I = go.AddComponent<MenuUI>();
            I.Build(canvas);
        }

        public static void OpenShop() { I.Open(Mode.Shop); }
        public static void OpenGarage() { I.Open(Mode.Garage); }
        public static void OpenCollection() { I.Open(Mode.Collection); }

        void Build(Transform canvas)
        {
            var dim = UIKit.Box(canvas, "MenuOverlay", new Color(0, 0, 0, 0.75f));
            UIKit.Stretch(dim.rectTransform);
            overlay = dim.gameObject;

            var win = UIKit.RoundBox(overlay.transform, "Window", new Color(0.09f, 0.09f, 0.13f, 0.98f));
            UIKit.Place(win.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 880));

            title = UIKit.Txt(win.transform, "", 52, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleLeft);
            UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -20), new Vector2(600, 70));

            moneyLabel = UIKit.Txt(win.transform, "", 36, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleLeft);
            UIKit.Place(moneyLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -92), new Vector2(500, 50));

            var close = UIKit.Btn(win.transform, "CLOSE", 34, new Color(0.7f, 0.15f, 0.15f), new Vector2(190, 70), Close);
            UIKit.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(190, 70));

            // always-visible earn button
            var ad = UIKit.Btn(win.transform, "WATCH AD  +" + Balance.AdRewardCoins.ToString("N0") + " GHOP GHOP BIT COINS", 22, AdOrange, new Vector2(520, 90), WatchAd);
            UIKit.Place((RectTransform)ad.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-240, -20), new Vector2(520, 90));

            // tabs (shop only)
            var tb = UIKit.NewRect("Tabs", win.transform);
            UIKit.Place(tb, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1120, 70));
            tabBar = tb.gameObject;
            string[] names = { "DRESSES", "WEAPONS", "MEDICINE" };
            tabButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UIKit.Btn(tb, names[i], 32, new Color(0.25f, 0.25f, 0.35f), new Vector2(360, 66), () => { tab = (Tab)idx; rows.anchoredPosition = Vector2.zero; Refresh(); });
                UIKit.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 380, 0), new Vector2(360, 66));
                tabButtons[i] = b;
            }

            // scrollable list (drag with finger / mouse wheel) so long shop lists are never cut off
            var view = UIKit.Box(win.transform, "Viewport", new Color(0, 0, 0, 0.01f));
            UIKit.Place(view.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -235), new Vector2(1120, 625));
            view.gameObject.AddComponent<RectMask2D>();
            rows = UIKit.NewRect("Rows", view.transform);
            rows.anchorMin = new Vector2(0, 1); rows.anchorMax = new Vector2(1, 1); rows.pivot = new Vector2(0.5f, 1);
            rows.anchoredPosition = Vector2.zero; rows.sizeDelta = Vector2.zero;
            var vl = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var fit = rows.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = rows; sr.viewport = view.rectTransform;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 45f;

            overlay.SetActive(false);
            BuildPreviewBar(canvas);
        }

        void Open(Mode m)
        {
            mode = m;
            tab = Tab.Clothes;
            rows.anchoredPosition = Vector2.zero;
            overlay.SetActive(true);
            GameManager.SetMenuOpen(true);
            Refresh();
        }

        void Close()
        {
            overlay.SetActive(false);
            GameManager.SetMenuOpen(false);
            GameManager.Save();
        }

        void WatchAd()
        {
            AdService.WatchForCoins(Refresh);
        }

        void Refresh()
        {
            foreach (Transform c in rows) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            moneyLabel.text = "GHOP GHOP BIT COINS  " + Hud.Coins(GameManager.Money);
            tabBar.SetActive(mode == Mode.Shop);
            if (mode == Mode.Shop)
            {
                title.text = "SHERU MALL";
                for (int i = 0; i < 3; i++) tabButtons[i].image.color = i == (int)tab ? new Color(0.8f, 0.55f, 0.1f) : new Color(0.25f, 0.25f, 0.35f);
                if (tab == Tab.Clothes) BuildClothes();
                else if (tab == Tab.Weapons) BuildWeapons();
                else BuildSupplies();
            }
            else if (mode == Mode.Collection) BuildCollection();
            else BuildGarage();
        }

        void Row(string name, string desc, string btnLabel, bool enabled, Action click, Color? btnColor = null, Action preview = null)
        {
            var row = UIKit.RoundBox(rows, "Row", new Color(1, 1, 1, 0.07f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 88;
            var t = UIKit.Txt(row.transform, name + "\n<size=24><color=#AAAAAA>" + desc + "</color>" + (preview != null ? "  <color=#B8A8FF>(tap to preview)</color>" : "") + "</size>", 32, Color.white, TextAnchor.MiddleLeft);
            t.supportRichText = true;
            UIKit.Stretch(t.rectTransform, 22, 0, 450, 0);
            var b = UIKit.Btn(row.transform, btnLabel, 26, btnColor ?? (enabled ? new Color(0.15f, 0.6f, 0.3f) : new Color(0.3f, 0.3f, 0.3f)), new Vector2(430, 78), enabled ? click : null);
            var bt = b.GetComponentInChildren<Text>(); if (bt != null) { bt.supportRichText = true; bt.horizontalOverflow = HorizontalWrapMode.Overflow; }
            UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(430, 78));
            b.interactable = enabled;
            if (preview != null)
            {
                // tap anywhere on the row to see the item on Sheru; the price is shown in the preview bar
                var rb = row.gameObject.AddComponent<Button>();
                rb.targetGraphic = row;
                rb.onClick.AddListener(() => preview());
            }
        }

        /// <summary>Row for something that costs coins: BUY if affordable, otherwise an in-row WATCH AD button.</summary>
        void PriceRow(string name, string desc, int price, Action onBuy, Action preview = null)
        {
            if (GameManager.Money >= price)
            {
                Row(name, desc, "BUY  " + Hud.Coins(price), true, onBuy, null, preview);
            }
            else
            {
                int missing = price - GameManager.Money;
                string label = "WATCH AD  +" + Hud.Coins(Balance.AdRewardCoins) + "\n<size=19><color=#FF6B6B>Costs " + Hud.Coins(price) + "  -  need " + Hud.Coins(missing) + " more</color></size>";
                Row(name, desc, label, true, WatchAd, new Color(0.2f, 0.17f, 0.26f), preview);
            }
        }

        // ---------------------------------------------------------------- shop
        void BuildClothes()
        {
            foreach (int i in Enumerable.Range(0, Outfits.All.Length).OrderBy(k => Outfits.All[k].price))
            {
                int idx = i;
                var o = Outfits.All[i];
                Action pv = () => PreviewOutfit(idx);
                bool owned = GameManager.OwnedOutfits.Contains(i);
                bool wearing = GameManager.OutfitIndex == i;
                bool borrowed = GameManager.IsOutfitRented(i);
                if (wearing && !borrowed) { Row(o.name, o.desc, "WEARING", false, null); continue; }
                if (owned) { Row(o.name, o.desc, "WEAR", true, () => { GameManager.SetOutfit(idx); Close(); }, null, pv); continue; }
                if (o.adWear)
                {
                    if (borrowed) Row(o.name, o.desc + "  <color=#FFD27F>Borrowed - buy it to keep</color>", "WEARING", false, null);
                    else Row(o.name, o.desc + "  <color=#FFD27F>Try it free for 10 min</color>", "WATCH AD  WEAR 10 MIN", true,
                        () => AdService.ShowRewarded(ok => { if (!ok) return; GameManager.WearTemp(idx); Hud.Toast("Wearing " + o.name + " for 10 minutes. Buy it to keep it!"); Close(); }), AdOrange, pv);
                    if (borrowed) { }
                    // fall through to the buy row below so it can be bought for good
                }
                PriceRow(o.name, o.desc, o.price, () =>
                {
                    if (!GameManager.SpendMoney(o.price)) return;
                    GameManager.OwnedOutfits.Add(idx);
                    GameManager.SetOutfit(idx);
                    Sfx.Cash(Camera.main.transform.position);
                    Hud.Toast("You bought " + o.name + "! It is yours for good.");
                    Close();
                }, pv);
            }
        }

        /// <summary>Closes the shop for a few seconds and turns Sheru round in the outfit so the player can see it.</summary>
        void PreviewOutfit(int idx)
        {
            overlay.SetActive(false);
            previewIdx = idx;
            reopenShop = true;
            GameManager.PreviewOutfit(idx, () =>
            {
                previewBar.SetActive(false);
                if (reopenShop) { overlay.SetActive(true); Refresh(); } else Close();
                reopenShop = true;
            });
            UpdatePreviewBar();
            previewBar.transform.SetAsLastSibling();
            previewBar.SetActive(true);
        }

        // ---- preview bar: shown at the bottom while Sheru models an outfit; says what it costs and lets the player buy it ----
        GameObject previewBar;
        Text previewText, previewBuyText;
        Button previewBuy;
        int previewIdx;
        bool reopenShop = true;

        void BuildPreviewBar(Transform canvas)
        {
            var bar = UIKit.RoundBox(canvas, "PreviewBar", new Color(0.06f, 0.06f, 0.1f, 0.94f));
            UIKit.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1250, 170));
            previewBar = bar.gameObject;
            previewText = UIKit.Txt(bar.transform, "", 36, Color.white, TextAnchor.MiddleLeft);
            previewText.supportRichText = true;
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Stretch(previewText.rectTransform, 30, 0, 420, 0);
            previewBuy = UIKit.Btn(bar.transform, "BUY", 28, new Color(0.15f, 0.6f, 0.3f), new Vector2(380, 70), OnPreviewBuy);
            UIKit.Place((RectTransform)previewBuy.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 40), new Vector2(380, 70));
            previewBuyText = previewBuy.GetComponentInChildren<Text>();
            var back = UIKit.Btn(bar.transform, "BACK TO SHOP", 26, new Color(0.35f, 0.3f, 0.75f), new Vector2(380, 62), () => GameManager.StopPreview());
            UIKit.Place((RectTransform)back.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, -40), new Vector2(380, 62));
            previewBar.SetActive(false);
        }

        void UpdatePreviewBar()
        {
            var o = Outfits.All[previewIdx];
            bool owned = GameManager.OwnedOutfits.Contains(previewIdx);
            if (owned)
            {
                previewText.text = o.name + "\n<size=28><color=#9CFF9C>You already own this suit.</color></size>";
                previewBuyText.text = "WEAR IT";
                previewBuy.image.color = new Color(0.15f, 0.6f, 0.3f);
            }
            else if (GameManager.Money >= o.price)
            {
                previewText.text = o.name + "\n<size=28>You need <color=#FFD84A>" + Hud.Coins(o.price) + " Ghop Ghop Bit Coins</color> to own this suit - you have enough!</size>";
                previewBuyText.text = "BUY  " + Hud.Coins(o.price);
                previewBuy.image.color = new Color(0.15f, 0.6f, 0.3f);
            }
            else
            {
                previewText.text = o.name + "\n<size=28>You need <color=#FFD84A>" + Hud.Coins(o.price) + " Ghop Ghop Bit Coins</color> to own this suit.\n<color=#FF9999>You have " + Hud.Coins(GameManager.Money) + " - " + Hud.Coins(o.price - GameManager.Money) + " more needed</color></size>";
                previewBuyText.text = "WATCH AD  +" + Hud.Coins(Balance.AdRewardCoins);
                previewBuy.image.color = AdOrange;
            }
        }

        void OnPreviewBuy()
        {
            var o = Outfits.All[previewIdx];
            if (GameManager.OwnedOutfits.Contains(previewIdx))
            {
                GameManager.SetOutfit(previewIdx);
                reopenShop = false;
                GameManager.StopPreview();
            }
            else if (GameManager.Money >= o.price)
            {
                if (!GameManager.SpendMoney(o.price)) return;
                GameManager.OwnedOutfits.Add(previewIdx);
                GameManager.SetOutfit(previewIdx);
                Sfx.Cash(Camera.main.transform.position);
                Hud.Toast("You bought " + o.name + "! It is yours for good.");
                reopenShop = false;
                GameManager.StopPreview();
            }
            else AdService.WatchForCoins(UpdatePreviewBar);
        }

        void BuildWeapons()
        {
            foreach (int i in Enumerable.Range(0, Weapons.Player.Length).OrderBy(k => Weapons.Player[k].price))
            {
                int idx = i;
                var w = Weapons.Player[i];
                bool owned = GameManager.OwnedWeapons.Contains(i);
                bool current = GameManager.WeaponIndex == i;
                string stats = w.desc + "  Dmg " + w.damage + (w.pellets > 1 ? "x" + w.pellets : "") + "  Mag " + w.mag;
                if (current) { Row(w.name, stats, "EQUIPPED", false, null); continue; }
                if (owned) { Row(w.name, stats, "EQUIP", true, () => { GameManager.EquipWeapon(idx); Close(); }); continue; }
                PriceRow(w.name, stats, w.price, () =>
                {
                    if (!GameManager.SpendMoney(w.price)) return;
                    GameManager.OwnedWeapons.Add(idx);
                    GameManager.EquipWeapon(idx);
                    Sfx.Cash(Camera.main.transform.position);
                    Hud.Toast("You bought the " + w.name + "!");
                    Close();
                });
            }
        }

        void BuildSupplies()
        {
            var p = GameManager.Player;
            bool hurt = p.health.current < p.health.max;
            if (!hurt) Row("You are at full health", "Nothing to heal right now.", "OK", false, null);
            else
            {
                PriceRow("Chai & Samosa", "Restore 40 health.", 100, () =>
                {
                    if (!GameManager.SpendMoney(100)) return;
                    p.health.Heal(40f); Sfx.Cash(Camera.main.transform.position); Hud.Toast("Yum! +40 health"); Close();
                });
                PriceRow("First Aid Kit", "Restore full health.", 300, () =>
                {
                    if (!GameManager.SpendMoney(300)) return;
                    p.health.Heal(p.health.max); Sfx.Cash(Camera.main.transform.position); Hud.Toast("Fully healed!"); Close();
                });
            }
        }

        // ---------------------------------------------------------------- rare collection (Sheru's showroom)
        void BuildCollection()
        {
            title.text = "RARE COLLECTION";
            foreach (var d in VehicleDefs.Rare)
            {
                var def = d;
                string stats = def.desc + "  Top speed " + Mathf.RoundToInt(def.maxSpeed * Balance.VehicleSpeed * 3.6f) + " km/h";
                if (GameManager.OwnedVehicles.Contains((int)def.kind))
                    Row(def.name, stats, "OWNED", false, null);
                else
                    PriceRow(def.name, stats, def.price, () =>
                    {
                        if (!GameManager.SpendMoney(def.price)) return;
                        GameManager.OwnedVehicles.Add((int)def.kind);
                        GameManager.ParkOwned();
                        Hud.Toast(def.name + " is yours! It is parked in your private garage next to the mansion.", 5f);
                        Sfx.Cash(Camera.main.transform.position);
                        Close();
                    });
            }
        }

        // ---------------------------------------------------------------- garage
        void BuildGarage()
        {
            title.text = "SHERU GARAGE";
            foreach (var d in VehicleDefs.Shop)
            {
                var def = d;
                bool owned = GameManager.OwnedVehicles.Contains((int)def.kind);
                string stats = def.desc + "  Top speed " + Mathf.RoundToInt(def.maxSpeed * Balance.VehicleSpeed * 3.6f) + " km/h";
                if (owned)
                {
                    Row(def.name, stats + "  <color=#9CFF9C>" + (VehicleDefs.IsSpecial(def.kind) ? "Waiting at " + VehicleDefs.Where(def.kind) : "Parked in your private garage") + "</color>", "OWNED", false, null);
                }
                else
                {
                    if (def.adRent)
                    {
                        if (GameManager.IsRented(def.kind))
                            Row(def.name + " (ad pass)", "<color=#FFD27F>Usable for " + Mathf.CeilToInt(GameManager.RentLeft(def.kind) / 60f) + " more min - find it at " + VehicleDefs.Where(def.kind) + "</color>", "ACTIVE", false, null);
                        else
                            Row(def.name + " (ad pass)", stats + "  <color=#FFD27F>Use it free for " + GameManager.RentMinutes(def.kind) + " min</color>", "WATCH AD  " + GameManager.RentMinutes(def.kind) + " MIN", true,
                                () => AdService.ShowRewarded(ok =>
                                {
                                    if (!ok) return;
                                    GameManager.RentVehicle(def.kind);
                                    Hud.Toast("Ad pass active! Take the " + def.name + " from " + VehicleDefs.Where(def.kind) + " for " + GameManager.RentMinutes(def.kind) + " minutes.");
                                    Close();
                                }), AdOrange);
                    }
                    // the boat and helicopter are rent-only (ads): no purchase row for them
                    if (!VehicleDefs.IsSpecial(def.kind)) PriceRow(def.name + (def.adRent ? " (own it)" : ""), stats, def.price, () =>
                    {
                        if (!GameManager.SpendMoney(def.price)) return;
                        GameManager.OwnedVehicles.Add((int)def.kind);
                        GameManager.ParkOwned();
                        Hud.Toast(def.name + (VehicleDefs.IsSpecial(def.kind) ? " is yours! Find it at " + VehicleDefs.Where(def.kind) + " (use your PHONE to mark it on the map)." : " is yours! It is now parked in your private garage next to the mansion."), 5f);
                        Sfx.Cash(Camera.main.transform.position);
                        Close();
                    });
                }
            }
        }
    }
}
