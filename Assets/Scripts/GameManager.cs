using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Builds the world, spawns Sheru + his gang + the hyenas, owns the save data
    /// (money, clothes, weapons, vehicles) and runs the context-sensitive ACTION button.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public static PlayerController Player;
        public static bool IsDead;
        public static bool MenuOpen;

        public static int Money;
        public static int OutfitIndex;
        public static int WeaponIndex;
        public static HashSet<int> OwnedOutfits = new HashSet<int>();
        public static HashSet<int> OwnedWeapons = new HashSet<int>();
        public static HashSet<int> OwnedVehicles = new HashSet<int>();
        public static int Kills;
        public static bool Unarmed;   // empty hands (the GUN button cycles through the guns, then empty hands)

        // ---- ad rentals (session only): watch an ad to use a car / wear an outfit for a while; buy it to keep it for good
        public const float RentSeconds = 600f;
        static readonly Dictionary<int, float> vehicleRent = new Dictionary<int, float>();
        static int rentedOutfit = -1;
        static float rentedOutfitUntil;

        public static bool IsRented(VehicleKind k) => vehicleRent.TryGetValue((int)k, out float t) && Time.unscaledTime < t;
        public static float RentLeft(VehicleKind k) => vehicleRent.TryGetValue((int)k, out float t) ? Mathf.Max(0f, t - Time.unscaledTime) : 0f;
        /// <summary>Boat and helicopter: every ad gives 5 minutes. Other rentals 10 minutes.</summary>
        // every ad rental is 5 minutes, for the boat and helicopter too; watching again adds another 5 minutes
        public static float RentDuration(VehicleKind k) { return VehicleDefs.IsSpecial(k) ? 300f : RentSeconds; }
        public static int RentMinutes(VehicleKind k) { return Mathf.RoundToInt(RentDuration(k) / 60f); }
        public static void RentVehicle(VehicleKind k)
        {
            float now = Time.unscaledTime;
            float start = vehicleRent.TryGetValue((int)k, out float t) && t > now ? t : now;   // extra time stacks on what is left
            lastRentGranted = RentDuration(k);
            vehicleRent[(int)k] = start + lastRentGranted;
            specialRentedBefore.Add((int)k);
            Save();
        }
        public static bool CanUse(Vehicle v) => OwnedVehicles.Contains((int)v.def.kind) || v.stolen || IsRented(v.def.kind);

        public static bool IsOutfitRented(int idx) => rentedOutfit == idx && Time.unscaledTime < rentedOutfitUntil;
        public static void WearTemp(int idx)
        {
            rentedOutfit = idx; rentedOutfitUntil = Time.unscaledTime + RentSeconds;
            ApplyOutfitLook(idx);
        }
        static void ApplyOutfitLook(int idx)
        {
            if (Player == null) return;
            var o = Outfits.All[idx];
            Player.rig.SetOutfit(o.jacket, o.pants, o.accent, o.style);
            Player.health.damageMultiplier = 1f - o.armor;
        }

        /// <summary>Every vehicle Sheru may use right now: bought ones plus ad-rented ones.</summary>
        public static List<VehicleDef> MyVehicles()
        {
            var list = new List<VehicleDef>();
            foreach (var arr in new[] { VehicleDefs.Home, VehicleDefs.All, VehicleDefs.Rare, VehicleDefs.Special })
                foreach (var d in arr)
                    if ((OwnedVehicles.Contains((int)d.kind) || IsRented(d.kind)) && !list.Exists(x => x.kind == d.kind)) list.Add(d);
            // the boat and helicopter are always listed so the phone can mark where they are on the map
            foreach (var d in VehicleDefs.Special) if (!list.Exists(x => x.kind == d.kind)) list.Add(d);
            return list;
        }

        /// <summary>Phone: bring one of Sheru's vehicles to stand right in front of him, ready to drive.</summary>
        public static void CallVehicle(VehicleKind kind)
        {
            if (Player == null) return;
            if (Player.vehicle != null) { Hud.Toast("Get out of the vehicle first."); return; }
            if (VehicleDefs.IsSpecial(kind))
            {
                Vehicle sv;
                if (World.SpecialVehicles.TryGetValue(kind, out sv) && sv != null)
                {
                    Hud.PinTo(sv.transform.position, sv.def.name);
                    Hud.Toast(sv.def.name + " is at " + VehicleDefs.Where(kind) + ". Follow the map pin!", 4f);
                }
                return;
            }
            Vehicle v;
            if (!World.HomeVehicles.TryGetValue(kind, out v) && !World.GarageVehicles.TryGetValue(kind, out v)) World.ShowroomVehicles.TryGetValue(kind, out v);
            if (v == null) { Hud.Toast("That vehicle is not available."); return; }
            if (v.driver != null) { Hud.Toast("It is already being driven."); return; }
            outVehicles.RemoveWhere(x => x == null);
            NoteTakenOut(v);
            var previous = new List<Vehicle>();
            foreach (var o in outVehicles) if (o != v && o.driver == null) previous.Add(o);
            Transform pt = Player.transform;
            Vector3 pos = pt.position + pt.forward * 6f;
            pos.y = 0.3f;
            v.ResetTo(pos, pt.eulerAngles.y);
            foreach (var o in previous) SendHome(o);       // the earlier vehicle goes back to the garage
            Hud.Toast(v.def.name + " is waiting in front of you. Press " + (v.def.open ? "RIDE" : "DRIVE") + ".", 3.5f);
        }

        /// <summary>Pay for the next paint / neon / wheel / spoiler option on the car Sheru is driving.</summary>
        public static void TuneVehicle(int what)
        {
            var v = Player != null ? Player.vehicle : null;
            if (v == null || !Tuning.Customisable(v.def.kind)) return;
            int cost = Tuning.Cost(v.def.kind, what);
            if (cost > 0 && !SpendMoney(cost)) return;
            Tuning.Cycle(v, what);
            Sfx.Cash(Camera.main.transform.position);
        }

        // ---- phone-called / used vehicles: only one stays out with Sheru, the rest go back to the garage ----
        static readonly HashSet<Vehicle> outVehicles = new HashSet<Vehicle>();
        static readonly Dictionary<Vehicle, KeyValuePair<Vector3, float>> vehOrigin = new Dictionary<Vehicle, KeyValuePair<Vector3, float>>();

        public static void NoteTakenOut(Vehicle v)
        {
            if (v == null || v.stolen || !(OwnedVehicles.Contains((int)v.def.kind) || IsRented(v.def.kind))) return;
            if (outVehicles.Contains(v)) return;
            vehOrigin[v] = new KeyValuePair<Vector3, float>(v.transform.position, v.transform.eulerAngles.y);
            outVehicles.Add(v);
        }

        static void SendHome(Vehicle v)
        {
            outVehicles.Remove(v);
            if (v == null || v.driver != null) return;
            if (OwnedVehicles.Contains((int)v.def.kind)) ParkOwned();
            else if (vehOrigin.TryGetValue(v, out var o)) v.ResetTo(o.Key + Vector3.up * 0.3f, o.Value);
        }

        /// <summary>Owned cars live in Sheru's private garage: move each one into its own bay.</summary>
        public static void ParkOwned()
        {
            var kinds = OwnedVehicles.OrderBy(k => k).ToList();
            int slot = 0;
            foreach (int k in kinds)
            {
                var kind = (VehicleKind)k;
                Vehicle v = null;
                if (!World.HomeVehicles.TryGetValue(kind, out v) && !World.GarageVehicles.TryGetValue(kind, out v)) World.ShowroomVehicles.TryGetValue(kind, out v);
                if (v == null) continue;
                if (v.driver != null || outVehicles.Contains(v)) { slot++; continue; }   // being driven or out with Sheru: leave it be
                v.ResetTo(World.HomeSlot(slot) + Vector3.up * 0.3f, 0f);
                slot++;
            }
        }

        Camera cam;
        System.Action pendingAction;

        // ------------------------------------------------------------ startup
        void Awake()
        {
            I = this;
            bulls.Clear(); BullsOn = false;
            outVehicles.Clear(); vehOrigin.Clear();
            IsDead = false; MenuOpen = false; Kills = 0;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            gameObject.AddComponent<GameInput>();
            Load();
        }

        void Start()
        {
            AdService.Create();
            SetupLighting();
            World.Build();
            SpawnPlayer();
            Player.shooter.SetUnarmed(Unarmed);
            SpawnCompanions();
            foreach (var tt in TeamTypes) ApplyFollower(tt, false);
            World.SpawnHyenas();
            Sidewalk.Build();
            CivilianManager.Spawn();
            TrafficManager.Spawn();
            SetupCamera();
            Hud.Create(Player.transform);
            MenuUI.Create(Hud.I.canvas.transform);
            SetOutfit(OutfitIndex);
            ParkOwned();
            Hud.Toast("Welcome to Sheru Bhai City! Earn Ghop Ghop Bit Coins by fighting hyenas or tap the FREE button, then shop at the Mall!", 6f);
        }

        void SetupLighting()
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            if (!lights.Any(l => l.type == LightType.Directional))
            {
                var lg = new GameObject("Sun");
                var l = lg.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.shadows = LightShadows.Soft;
                lg.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
            // warm afternoon sun and a soft haze make the village look nicer
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, 0.95f, 0.84f);
                    l.intensity = 1.2f;
                    l.transform.rotation = Quaternion.Euler(46, -35, 0);
                }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.6f, 0.66f);
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var g = new GameObject("Main Camera");
                g.tag = "MainCamera";
                cam = g.AddComponent<Camera>();
                g.AddComponent<AudioListener>();
            }
            var rig = cam.gameObject.AddComponent<CameraRig>();
            rig.Init(Player.transform);
            Look.Apply(cam);
        }

        void SpawnPlayer()
        {
            var go = Spawner.Create(CharType.Sheru, World.MansionStart, Team.Sheru, Balance.PlayerHealth, Weapons.Player[WeaponIndex], out var rig);
            go.name = "Sheru Bhai";
            Player = go.AddComponent<PlayerController>();
            Player.Setup(rig);
            Player.health.Died += (h, src) =>
            {
                if (src != null && src.GetComponentInParent<HyenaAI>() != null) Dialogue.Say(Dialogue.Died);
                OnPlayerDied();
            };
        }

        void SpawnCompanions()
        {
            Companion(CharType.Panther, Weapons.GuardSmg, Balance.GuardHealth, 150f, 3.2f, 6.2f, true);
            Companion(CharType.Cheetah, Weapons.GuardPistol, Balance.GuardHealth, 210f, 3.6f, 7.5f, true);
            Companion(CharType.Bear, Weapons.GuardShotgun, Balance.BearHealth, 180f, 4.4f, 5.0f, true);
            Companion(CharType.ChotaSheru, null, 60f, 175f, 2.0f, 6.0f, false);
        }

        // ---- team selection (which companions follow Sheru) ----
        public static readonly CharType[] TeamTypes = { CharType.Panther, CharType.Cheetah, CharType.Bear, CharType.ChotaSheru };
        public static HashSet<int> Followers = new HashSet<int> { (int)CharType.Panther, (int)CharType.Cheetah, (int)CharType.Bear, (int)CharType.ChotaSheru };
        static readonly Dictionary<CharType, GameObject> companionObjs = new Dictionary<CharType, GameObject>();

        public static bool IsFollower(CharType t) { return Followers.Contains((int)t); }

        public static void SetFollower(CharType t, bool on)
        {
            if (Player != null && Player.vehicle != null) { Hud.Toast("Get out of the vehicle to change your team."); return; }
            if (on) Followers.Add((int)t); else Followers.Remove((int)t);
            ApplyFollower(t, true);
            Save();
        }

        static void ApplyFollower(CharType t, bool announce)
        {
            if (!companionObjs.TryGetValue(t, out var go) || go == null) return;
            bool on = Followers.Contains((int)t);
            if (on && !go.activeSelf)
            {
                go.SetActive(true);
                var ai = go.GetComponent<CompanionAI>();
                if (ai != null) ai.Summon();
                if (announce) Hud.Toast(go.name + " joined your team!");
            }
            else if (!on && go.activeSelf)
            {
                go.SetActive(false);
                if (announce) Hud.Toast(go.name + " stays behind.");
            }
        }

        // ---- BODYGUARDS button: four armed bull-faced guards who follow and fight for Sheru; press again and they leave ----
        static readonly List<GameObject> bulls = new List<GameObject>();
        public static bool BullsOn;

        static void SpawnBulls()
        {
            WeaponDef[] guns = { Weapons.GuardSmg, Weapons.GuardShotgun, Weapons.GuardSmg, Weapons.GuardShotgun };
            float[] trail = { 3.2f, 3.2f, 5.0f, 5.0f };
            float[] side = { -2.8f, 2.8f, -1.1f, 1.4f };
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = Player.transform.position - Player.transform.forward * trail[i] + Player.transform.right * side[i];
                var go = Spawner.Create(CharType.Bull, pos, Team.Sheru, Balance.BearHealth * 1.2f, guns[i], out _);
                go.name = "Bull Guard " + (i + 1);
                var ai = go.AddComponent<CompanionAI>();
                ai.fights = true; ai.trailDist = trail[i]; ai.sideOff = side[i]; ai.runSpeed = 9f;
                ai.Setup();
                go.SetActive(false);
                bulls.Add(go);
            }
        }

        public static void ToggleBodyguards()
        {
            if (Player == null) return;
            if (Player.vehicle != null) { Hud.Toast("Get out of the vehicle to call or dismiss the bodyguards."); return; }
            if (bulls.Count == 0 || bulls[0] == null) { bulls.Clear(); SpawnBulls(); }
            BullsOn = !BullsOn;
            foreach (var b in bulls)
            {
                if (b == null) continue;
                b.SetActive(BullsOn);
                if (BullsOn) { var ai = b.GetComponent<CompanionAI>(); if (ai != null) ai.Summon(); }
            }
            Hud.Toast(BullsOn ? "4 Bull Bodyguards have arrived and will fight for you!" : "The Bull Bodyguards have left.", 3f);
        }

        void Companion(CharType t, WeaponDef w, float hp, float angle, float dist, float speed, bool fights)
        {
            Vector3 pos = Player.transform.position + Quaternion.Euler(0, angle, 0) * Vector3.back * dist;
            var go = Spawner.Create(t, pos, Team.Sheru, hp, w, out _);
            go.name = t == CharType.ChotaSheru ? "Chota Sheru" : t.ToString();
            var ai = go.AddComponent<CompanionAI>();
            ai.fights = fights; ai.slotAngle = angle; ai.slotDist = dist; ai.runSpeed = speed * 1.4f;
            // where each one walks: Chota level with Sheru on his right, guards just behind him, fanned out so the camera sees them
            switch (t)
            {
                case CharType.ChotaSheru: ai.beside = true; ai.trailDist = 0.3f; ai.sideOff = 1.5f; break;
                case CharType.Panther: ai.trailDist = 2.3f; ai.sideOff = -1.7f; break;
                case CharType.Cheetah: ai.trailDist = 2.5f; ai.sideOff = 1.8f; break;
                case CharType.Bear: ai.trailDist = 3.6f; ai.sideOff = -0.2f; break;
            }
            ai.Setup();
            companionObjs[t] = go;
        }

        // ------------------------------------------------------------ save / load
        static string Join(HashSet<int> s) => string.Join(",", s.OrderBy(x => x));
        static HashSet<int> Parse(string s, params int[] defaults)
        {
            var h = new HashSet<int>(defaults);
            foreach (var p in (s ?? "").Split(',')) if (int.TryParse(p, out int v)) h.Add(v);
            return h;
        }

        public static void Load()
        {
            bool firstRun = !PlayerPrefs.HasKey("sb_money");
            Money = PlayerPrefs.GetInt("sb_money", Balance.StartMoney);
            if (firstRun) { Save(); joinBonusPending = true; }
            FuelCans = Mathf.Clamp(PlayerPrefs.GetInt("sb_cans", 0), 0, MaxFuelCans);
            OutfitIndex = Mathf.Clamp(PlayerPrefs.GetInt("sb_outfit", 0), 0, Outfits.All.Length - 1);
            WeaponIndex = Mathf.Clamp(PlayerPrefs.GetInt("sb_weapon", 0), 0, Weapons.Player.Length - 1);
            Unarmed = PlayerPrefs.GetInt("sb_unarmed", 0) == 1;
            OwnedOutfits = Parse(PlayerPrefs.GetString("sb_outfits"), 0);
            OwnedWeapons = Parse(PlayerPrefs.GetString("sb_weapons"), 0);
            OwnedVehicles = Parse(PlayerPrefs.GetString("sb_vehicles"), (int)VehicleKind.Tractor, (int)VehicleKind.Limo, (int)VehicleKind.Suv, (int)VehicleKind.SheruBike);
            OwnedVehicles.Add((int)VehicleKind.SheruBike);   // older saves get Sheru's own bike too
            if (!OwnedWeapons.Contains(WeaponIndex)) WeaponIndex = 0;
            if (PlayerPrefs.HasKey("sb_team")) Followers = Parse(PlayerPrefs.GetString("sb_team"));
            // ad passes for the boat and helicopter carry over between sessions
            foreach (var d in VehicleDefs.Special)
            {
                float left = PlayerPrefs.GetFloat("sb_rentleft_" + (int)d.kind, 0f);
                if (left > 1f) vehicleRent[(int)d.kind] = Time.unscaledTime + left;
            }
        }

        public static void Save()
        {
            foreach (var d in VehicleDefs.Special) PlayerPrefs.SetFloat("sb_rentleft_" + (int)d.kind, RentLeft(d.kind));
            PlayerPrefs.SetInt("sb_money", Money);
            PlayerPrefs.SetInt("sb_cans", FuelCans);
            PlayerPrefs.SetInt("sb_outfit", OutfitIndex);
            PlayerPrefs.SetInt("sb_weapon", WeaponIndex);
            PlayerPrefs.SetInt("sb_unarmed", Unarmed ? 1 : 0);
            PlayerPrefs.SetString("sb_outfits", Join(OwnedOutfits));
            PlayerPrefs.SetString("sb_weapons", Join(OwnedWeapons));
            PlayerPrefs.SetString("sb_vehicles", Join(OwnedVehicles));
            PlayerPrefs.SetString("sb_team", Join(Followers));
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------ economy / inventory
        public static void AddMoney(int amount) { Money += amount; }

        // ------------------------------------------------------------ fuel
        public static int FuelCans;
        public const int FuelFullPrice = 400, FuelCanPrice = 250, MaxFuelCans = 3;
        const float FuelCanAmount = 0.6f;

        public static void RefuelVehicle(Vehicle v)
        {
            if (v == null || !v.UsesFuel) return;
            float missing = 1f - v.fuel;
            if (missing < 0.03f) { Hud.Toast("The tank is already full."); return; }
            int cost = Mathf.Max(1, Mathf.CeilToInt(missing * FuelFullPrice));
            if (!SpendMoney(cost)) { Hud.Toast("Not enough Ghop Ghop Bit Coins - refuel costs " + Hud.Coins(cost)); return; }
            v.fuel = 1f;
            Hud.Toast("Tank filled! Paid " + Hud.Coins(cost) + " Ghop Ghop Bit Coins");
        }

        public const int DeliveryPrice = 300;
        const float DeliveryAmount = 0.5f;

        /// <summary>Directions to the fuel station relative to where the vehicle is facing, e.g. "230 m away - straight ahead".</summary>
        public static string FuelDirections(Transform t)
        {
            Vector3 to = World.FuelPump - t.position; to.y = 0f;
            int dist = Mathf.RoundToInt(to.magnitude);
            if (dist < 12) return "you are at the Fuel Station";
            Vector3 f = t.forward; f.y = 0f;
            float a = Vector3.SignedAngle(f, to, Vector3.up);
            string dir = Mathf.Abs(a) < 30f ? "straight ahead" : Mathf.Abs(a) > 150f ? "behind you - turn around" : Mathf.Abs(a) > 100f ? (a > 0 ? "back to your right" : "back to your left") : a > 0 ? "to your right" : "to your left";
            return dist + " m away, " + dir + " (orange marker on the map)";
        }

        /// <summary>Emergency fuel brought to the stranded vehicle: costs more than the station but needs no trip. A carried can is used first.</summary>
        public static void BuyFuelHere(Vehicle v)
        {
            if (v == null || !v.UsesFuel) return;
            if (FuelCans > 0)
            {
                FuelCans--; v.fuel = Mathf.Min(1f, v.fuel + FuelCanAmount); Save();
                Hud.Toast("Poured a fuel can into the tank (" + FuelCans + " left). You can drive again!");
                return;
            }
            if (!SpendMoney(DeliveryPrice)) { Hud.Toast("Fuel delivery costs " + Hud.Coins(DeliveryPrice) + " Ghop Ghop Bit Coins - you need more coins. Watch an ad in the menu for free coins!", 4f); return; }
            v.fuel = Mathf.Min(1f, v.fuel + DeliveryAmount);
            Hud.Toast("Fuel delivered to your vehicle! Half a tank added for " + Hud.Coins(DeliveryPrice) + ".", 3.5f);
        }

        public static void BuyFuelCan()
        {
            if (FuelCans >= MaxFuelCans) { Hud.Toast("You can carry only " + MaxFuelCans + " fuel cans."); return; }
            if (!SpendMoney(FuelCanPrice)) { Hud.Toast("A fuel can costs " + Hud.Coins(FuelCanPrice) + " Ghop Ghop Bit Coins"); return; }
            FuelCans++;
            Save();
            Hud.Toast("Fuel can bought (" + FuelCans + " in your bag). It refills a stopped vehicle automatically when you get in.");
        }

        /// <summary>Get in a vehicle; if its tank is nearly empty and Sheru carries a can, the can is poured in first.</summary>
        static void EnterWithFuel(Vehicle v)
        {
            if (v.UsesFuel && v.fuel < 0.15f)
            {
                if (FuelCans > 0)
                {
                    FuelCans--; v.fuel = Mathf.Min(1f, v.fuel + FuelCanAmount); Save();
                    Hud.Toast("Poured a fuel can into the " + v.def.name + " (" + FuelCans + " left).");
                }
                else if (v.fuel <= 0f) Hud.Toast("This vehicle is out of fuel! Get in and press the button to buy fuel right here (" + Hud.Coins(DeliveryPrice) + "), or go to the Fuel Station: " + FuelDirections(v.transform), 6f);
            }
            Player.EnterVehicle(v);
        }

        public static bool SpendMoney(int amount)
        {
            if (Money < amount) return false;
            Money -= amount;
            Save();
            return true;
        }

        public static void SetOutfit(int idx)
        {
            OutfitIndex = idx;
            rentedOutfit = -1;
            ApplyOutfitLook(idx);
            Save();
        }

        /// <summary>Shows an outfit on Sheru for a few seconds while he turns round (shop preview). Nothing is bought or saved.</summary>
        public static void PreviewOutfit(int idx, System.Action done)
        {
            if (Player == null || I == null) { done?.Invoke(); return; }
            I.StartCoroutine(PreviewRoutine(idx, done));
        }

        static bool previewing;
        /// <summary>Ends the shop preview (the outfit goes back to what Sheru really wears).</summary>
        public static void StopPreview() { previewing = false; }

        static IEnumerator PreviewRoutine(int idx, System.Action done)
        {
            var p = Player;
            previewing = true;
            CameraRig.PreviewMode = true;
            ApplyOutfitLook(idx);
            bool oldAuto = CameraRig.AutoFollow;
            CameraRig.AutoFollow = false;
            var start = p.transform.rotation;
            float t = 0f;
            // Sheru turns slowly round in the outfit until the player closes the preview
            while (previewing)
            {
                t += Time.unscaledDeltaTime;
                p.transform.rotation = start * Quaternion.Euler(0f, 360f * ((t / 8f) % 1f), 0f);
                yield return null;
            }
            p.transform.rotation = start;
            CameraRig.PreviewMode = false;
            CameraRig.AutoFollow = oldAuto;
            ApplyOutfitLook(rentedOutfit >= 0 && Time.unscaledTime < rentedOutfitUntil ? rentedOutfit : OutfitIndex);
            done?.Invoke();
        }

        public static void EquipWeapon(int idx)
        {
            WeaponIndex = idx;
            Unarmed = false;
            Player.shooter.SetUnarmed(false);
            Player.shooter.SetWeapon(Weapons.Player[idx]);
            Save();
        }

        /// <summary>GUN button: next weapon, ... last weapon, then empty hands, then back to the first weapon.</summary>
        public static void CycleWeapon()
        {
            var seq = OwnedWeapons.OrderBy(x => x).ToList();
            seq.Add(-1);   // -1 = empty hands
            int cur = Unarmed ? -1 : WeaponIndex;
            int next = seq[(seq.IndexOf(cur) + 1) % seq.Count];
            if (next == -1)
            {
                Unarmed = true;
                Player.shooter.SetUnarmed(true);
                Hud.Toast("Empty hands");
                Save();
            }
            else
            {
                EquipWeapon(next);
                Hud.Toast(Weapons.Player[next].name);
            }
        }

        /// <summary>Weapon wheel: bare fists.</summary>
        public static void EquipFists()
        {
            Unarmed = true;
            Player.shooter.SetUnarmed(true);
            Save();
        }

        public static void SetMenuOpen(bool open)
        {
            MenuOpen = open;
            GameInput.Blocked = open;
            Time.timeScale = open ? 0f : 1f;
        }

        static bool resting;

        public static void Rest()
        {
            if (resting || Player == null || Player.sleeping) return;
            var ma = Player.rig != null ? Player.rig.modelAnim : null;
            if (ma == null || !ma.CanSleep || I == null)
            {
                // no sleeping animation available: heal straight away
                Player.health.Revive();
                Save();
                Hud.Toast("Zzz... You slept well in your own bed. Health restored & game saved.");
                return;
            }
            I.StartCoroutine(RestRoutine(ma));
        }

        /// <summary>Waits while keeping his whole body inside the bed, so he never lies half inside a wall.</summary>
        static System.Collections.IEnumerator SleepWait(PlayerController p, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                FitToBed(p);
                t += Time.deltaTime;
                yield return null;
            }
        }

        static void FitToBed(PlayerController p)
        {
            bool has = false; Bounds b = default(Bounds);
            foreach (var r in p.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            if (!has) return;
            // the mattress: a little inside the bed frame, clear of the headboard on the back wall
            Vector3 c = World.BedPos;
            float xMin = c.x - 1.7f, xMax = c.x + 1.7f, zMin = c.z - 1.8f, zMax = c.z + 2.3f;
            float dx = FitAxis(b.min.x, b.max.x, xMin, xMax), dz = FitAxis(b.min.z, b.max.z, zMin, zMax);
            if (dx != 0f || dz != 0f) p.transform.position += new Vector3(dx, 0f, dz);
        }

        static float FitAxis(float lo, float hi, float areaLo, float areaHi)
        {
            if (hi - lo > areaHi - areaLo) return (areaLo + areaHi) * 0.5f - (lo + hi) * 0.5f;   // longer than the bed: centre him
            if (lo < areaLo) return areaLo - lo;
            if (hi > areaHi) return areaHi - hi;
            return 0f;
        }

        /// <summary>Lie down on the bed, sleep, get up; then health is restored and the game saved.</summary>
        static System.Collections.IEnumerator RestRoutine(ModelAnimator ma)
        {
            resting = true;
            var p = Player;
            p.health.invulnerableUntil = Time.time + 60f;
            p.BeginSleep(World.BedPos, World.BedYaw);
            ma.SetSleeping(true);                        // lying down (clip plays forward)
            yield return SleepWait(p, ma.SleepClipLength);
            Hud.Toast("Zzz...");
            yield return SleepWait(p, 4f);               // asleep (holds the lying pose)
            p.health.Revive();
            Save();
            ma.SetSleeping(false);                       // getting up (clip plays backwards)
            yield return SleepWait(p, ma.SleepClipLength + 0.3f);

            Vector3 side = World.BedPos + new Vector3(3.2f, 0, 0);
            side.y = 0.05f;
            p.EndSleep(side);
            p.health.invulnerableUntil = Time.time + 1.5f;
            Hud.Toast("You slept well. Health restored & game saved.");
            resting = false;
        }

        public static void OnCivilianKilledByPlayer()
        {
            int loss = Mathf.Min(Money, 300);
            Money -= loss;
            Hud.Toast("You hurt a villager! Fine: -" + Hud.Coins(loss) + " Ghop Ghop Bit Coins");
        }

        static float lastDenClear = -999f;

        public static void OnHyenaKilled(bool boss)
        {
            Kills++;
            bool anyAlive = false;
            foreach (var h in HyenaAI.All) if (!h.health.IsDead) { anyAlive = true; break; }
            if (boss)
            {
                Hud.Toast("You defeated the Hyena Boss! +" + Hud.Coins(Balance.BossBounty) + " Ghop Ghop Bit Coins", 4f);
                Hud.Offer("Hyena Boss down! Double the bounty?", "WATCH AD  +" + Hud.Coins(Balance.BossBounty), () =>
                {
                    AddMoney(Balance.BossBounty); Save();
                    Hud.Toast("Bounty doubled! +" + Hud.Coins(Balance.BossBounty) + " Ghop Ghop Bit Coins");
                });
            }
            else if (Kills % 5 == 0)
            {
                Hud.Offer(Kills + " hyenas defeated! Claim a bonus?", "WATCH AD  +" + Hud.Coins(Balance.AdRewardCoins), AdService.GrantCoins);
            }
        }

        // ------------------------------------------------------------ ad offers during play
        float nextLowHpOffer;

        void CheckLowHealthOffer()
        {
            var h = Player.health;
            if (IsDead || MenuOpen || h.current > h.max * 0.25f || Time.time - h.LastDamageTime > 3f || Time.time < nextLowHpOffer) return;
            nextLowHpOffer = Time.time + 60f;
            Hud.Offer("Low health! Heal fully?", "WATCH AD  FULL HEALTH", () =>
            {
                if (!IsDead) { Player.health.Heal(Player.health.max); Hud.Toast("Fully healed!"); }
            });
        }

        // ------------------------------------------------------------ death & respawn
        static bool joinBonusPending;
        public static bool DrownDeath;   // true when the current death was by drowning
        static int respawnChoice;   // 0 = waiting, 1 = revived by watching an ad, 2 = hospital

        public static void ChooseRespawn(int choice) { if (IsDead && respawnChoice == 0) respawnChoice = choice; }

        void OnPlayerDied()
        {
            IsDead = true;
            GameInput.UiFire = false;
            Hud.SetDownMode(DrownDeath);
            Player.OnDeath();
            Hud.ShowDown(true);
            Sfx.Ouch(Player.transform.position);
            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            respawnChoice = 0;
            Vector3 deathPos = Player.transform.position;
            // the player must pick: watch an ad to revive, or go to the hospital (no automatic choice)
            while (respawnChoice == 0)
                yield return null;
            bool drowned = DrownDeath;
            DrownDeath = false;
            if (respawnChoice == 1 && drowned)
            {
                Player.Respawn(World.Spawn, 3f);
                Hud.Toast("Back at the starting point! Protected for 3 seconds.", 3f);
            }
            else if (respawnChoice == 1)
            {
                Player.Respawn(new Vector3(deathPos.x, 0.1f, deathPos.z), 3f);
                Hud.Toast("Back on your feet! Protected for 3 seconds.", 3f);
            }
            else
            {
                int loss = Mathf.RoundToInt(Money * Balance.DeathMoneyLossPct);
                Money -= loss;
                Save();
                Player.Respawn(World.Spawn, 2f);
                Hud.Toast("The doctors fixed you up. Hospital bill: " + Hud.Coins(loss) + " Ghop Ghop Bit Coins", 4f);
            }
            IsDead = false;
            Hud.ShowDown(false);
        }

        // ------------------------------------------------------------ context action button
        // ------------------------------------------------------------ boat and helicopter rent (watch an ad)
        static readonly HashSet<int> specialRentedBefore = new HashSet<int>();
        static readonly HashSet<int> lowWarned = new HashSet<int>(), overWarned = new HashSet<int>();
        static float lastRentGranted = 300f, nextRentCheck;
        public static int LastRentMinutes => Mathf.RoundToInt(lastRentGranted / 60f);

        /// <summary>Watch an ad at the dock to rent the boat or helicopter (first time 5 minutes, then 10 more each time).</summary>
        public static void RentFromDock(VehicleKind k, string nm)
        {
            if (IsRented(k)) { Hud.Toast("The " + nm + " is ready - " + Mathf.CeilToInt(RentLeft(k) / 60f) + " minute(s) left."); return; }
            bool again = specialRentedBefore.Contains((int)k);
            AdService.ShowRewarded(ok =>
            {
                if (!ok) return;
                RentVehicle(k);
                Hud.Toast((again ? "Extended! " : "") + "The " + nm + " is yours for " + LastRentMinutes + " minutes.", 3.5f);
            });
        }

        /// <summary>Warns before and after the rent runs out, and hides a boat or helicopter that is parked at its dock while it is not rented.</summary>
        static void RentWatch()
        {
            if (Time.unscaledTime < nextRentCheck) return;
            nextRentCheck = Time.unscaledTime + 0.5f;
            foreach (var k in new[] { VehicleKind.Helicopter, VehicleKind.SpeedBoat })
            {
                int ki = (int)k;
                string nm = k == VehicleKind.Helicopter ? "helicopter" : "speedboat";
                if (IsRented(k))
                {
                    overWarned.Remove(ki);
                    if (RentLeft(k) < 60f && lowWarned.Add(ki)) Hud.Toast("Your " + nm + " rent ends in 1 minute! Watch one more video at its dock to extend 5 minutes.", 5f);
                }
                else
                {
                    lowWarned.Remove(ki);
                    if (specialRentedBefore.Contains(ki) && overWarned.Add(ki)) Hud.Toast("Your " + nm + " rent time is over! Watch one more video at its dock to extend 5 minutes.", 5f);
                }
            }
            foreach (var v in Vehicle.SpecialAll)
            {
                if (v == null) continue;
                bool show = true;   // always visible at its dock or pad; only driving it needs a rent (CanUse)
                if (v.gameObject.activeSelf != show) v.gameObject.SetActive(show);
            }
        }

        bool wasInDen;
        void Update()
        {
            RentWatch();
            // Sheru walks into the hyena den
            bool inDen = !IsDead && Player != null && World.InDen(Player.transform.position);
            if (inDen && !wasInDen) Dialogue.Say(Dialogue.FinishHyena);
            wasInDen = inDen;

            if (Player == null) return;
            if (rentedOutfit >= 0 && Time.unscaledTime >= rentedOutfitUntil)
            {
                rentedOutfit = -1;
                ApplyOutfitLook(OutfitIndex);
                Hud.Toast("Your borrowed outfit has gone back to the Mall. Buy it to keep it!");
            }
            if (joinBonusPending && !MenuOpen) { joinBonusPending = false; Hud.Toast("Welcome! Joining bonus: " + Hud.Coins(Balance.StartMoney) + " Ghop Ghop Bit Coins!", 5f); }
            UpdateInteraction();
            CheckLowHealthOffer();
            CheckBreakReminder();
        }

        // ------------------------------------------------------------ healthy-play reminder
        float playSeconds, nextBreakAt = BreakEverySeconds;
        const float BreakEverySeconds = 15f * 60f;

        /// <summary>Every 15 minutes of actual play: a friendly "take a break" note, with an optional (never forced) bonus ad.</summary>
        void CheckBreakReminder()
        {
            if (IsDead || MenuOpen || AdService.Showing) return;
            playSeconds += Time.unscaledDeltaTime;
            if (playSeconds < nextBreakAt) return;
            nextBreakAt += BreakEverySeconds;
            Hud.Toast("You have been playing for " + Mathf.RoundToInt(playSeconds / 60f) + " minutes - please take a short break and rest your eyes!", 7f);
            Hud.Offer("Time for a break! Rest a little - or watch an ad for a small thank-you bonus.", "WATCH AD  +" + Hud.Coins(Balance.AdRewardCoins), AdService.GrantCoins, 12f);
        }

        void UpdateInteraction()
        {
            pendingAction = null;
            string prompt = null;

            if (!IsDead && !MenuOpen)
            {
                if (Player.vehicle != null)
                {
                    var dv = Player.vehicle;
                    if (dv.def.kind == VehicleKind.Helicopter && dv.transform.position.y > 2.5f)
                    {
                        prompt = "LAND TO EXIT";
                        pendingAction = () => Hud.Toast("Land the helicopter first - hold DOWN.");
                    }
                    else if (dv.UsesFuel && dv.fuel < 0.97f && Util.FlatDist(dv.transform.position, World.FuelPump) < 8f && dv.Speed < 1.5f
                             && Money >= Mathf.CeilToInt((1f - dv.fuel) * FuelFullPrice))
                    {
                        int cost = Mathf.Max(1, Mathf.CeilToInt((1f - dv.fuel) * FuelFullPrice));
                        prompt = "REFUEL  " + Hud.Coins(cost);
                        pendingAction = () => RefuelVehicle(dv);
                    }
                    else if (dv.UsesFuel && dv.fuel <= 0f && (FuelCans > 0 || Money >= DeliveryPrice))
                    {
                        prompt = FuelCans > 0 ? "USE FUEL CAN (" + FuelCans + ")" : "BUY FUEL HERE  " + Hud.Coins(DeliveryPrice);
                        pendingAction = () => BuyFuelHere(dv);
                    }
                    else
                    {
                        prompt = "EXIT";
                        pendingAction = () => Player.ExitVehicle();
                    }
                }
                else
                {
                    Vector3 p = Player.transform.position;
                    Vehicle nearest = null;
                    float bd = 3.0f;
                    foreach (var v in Vehicle.All)
                    {
                        if (v.aiControlled) continue;
                        var col = v.GetComponent<BoxCollider>();
                        float d = col != null ? Vector3.Distance(p, col.ClosestPoint(p)) : Vector3.Distance(p, v.transform.position);
                        if (d < bd) { bd = d; nearest = v; }
                    }
                    if (nearest != null)
                    {
                        var v = nearest;
                        prompt = !CanUse(v) && v.def.adRent ? "WATCH AD TO DRIVE" : v.def.open ? "RIDE" : "DRIVE";
                        pendingAction = () =>
                        {
                            if (v.driver != null) return;
                            if (CanUse(v)) { EnterWithFuel(v); return; }
                            if (v.def.adRent)
                            {
                                Hud.Toast("Watching an ad lets you use the " + v.def.name + " for " + RentMinutes(v.def.kind) + " minutes...");
                                AdService.ShowRewarded(ok =>
                                {
                                    if (!ok) return;
                                    RentVehicle(v.def.kind);
                                    Hud.Toast("Enjoy the " + v.def.name + " for " + LastRentMinutes + " minutes - no more ads until then! Buy it in the Garage to keep it forever.");
                                    EnterWithFuel(v);
                                });
                            }
                            else
                                Hud.Toast((int)v.def.kind >= 20
                                    ? "Locked! Buy the " + v.def.name + " at the desk in Sheru's Rare Collection showroom (" + Hud.Coins(v.def.price) + " Ghop Ghop Bit Coins)"
                                    : "Locked! Buy the " + v.def.name + " at the Garage (" + Hud.Coins(v.def.price) + " Ghop Ghop Bit Coins)");
                        };
                    }
                    else
                    {
                        foreach (var z in World.Zones)
                            if (Util.FlatDist(p, z.pos) < z.radius) { prompt = z.prompt; pendingAction = z.action; break; }
                    }
                }
            }

            Hud.SetPrompt(prompt);
            if (GameInput.InteractPressed && pendingAction != null) pendingAction();
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() { Save(); }
    }

    public static class GameBootstrap
    {
        /// <summary>Runs automatically when any scene starts, so no scene setup is required.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            new GameObject("GameManager").AddComponent<GameManager>();   // no start-up splash or loading screen
            PlayStartingAudio();
        }

        /// <summary>The opening clip (Resources/Audio/starting) plays once when the game starts.</summary>
        static void PlayStartingAudio()
        {
            var clip = Resources.Load<AudioClip>("Audio/starting");
            if (clip == null) return;
            var go = new GameObject("StartingAudio");
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.playOnAwake = false;
            src.spatialBlend = 0f;   // plain 2D sound, not positioned in the world
            src.Play();
            Object.Destroy(go, clip.length + 0.5f);
        }
    }
}
