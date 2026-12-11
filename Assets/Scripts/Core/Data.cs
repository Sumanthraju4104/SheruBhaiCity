using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// ALL gameplay tuning lives here. Change these numbers to make fights easier/harder.
    /// The defaults are tuned so that a lone Sheru vs a pack of hyenas is roughly a coin flip,
    /// and Sheru + his bodyguards usually wins a fair fight.
    /// </summary>
    public static class Balance
    {
        // Sheru
        public const float PlayerHealth = 100f;
        public const float PlayerSpeed = 8f;
        public const float SprintMultiplier = 1.7f;
        public const float VehicleSpeed = 1.35f;     // multiplier on every vehicle's top speed and acceleration (village traffic excluded)
        public const float RegenDelay = 7f;      // seconds without damage before regen starts
        public const float RegenPerSec = 3f;
        public const float DeathMoneyLossPct = 0.10f;
        public const int StartMoney = 15000;   // joining bonus on a fresh install

        // Rewarded ads
        public const int AdRewardCoins = 5000;       // coins per rewarded ad
        public const float FreeCoinsCooldown = 15f;  // seconds before the HUD "free coins" button can be used again
        public const float OfferCooldown = 45f;      // minimum seconds between pop-up ad offers

        // Hyenas (enemies)
        public const float HyenaHealth = 70f;
        public const float HyenaBossHealth = 220f;
        public const float HyenaSpeed = 3.6f;
        public const float HyenaAimErrorDeg = 3.5f;   // extra spread on top of weapon spread (higher = they miss more)
        public const float HyenaReaction = 0.8f;      // seconds before they open fire after spotting you
        public const float HyenaAggroRadius = 26f;
        public const float HyenaLoseRadius = 45f;
        public static bool HyenasRespawn = false;       // set to false if you want killed hyenas to stay dead
        public const float HyenaRespawnDelay = 30f;    // seconds after death before reinforcements arrive
        public const float HyenaRespawnMinDistance = 22f; // they never appear closer than this to Sheru
        public const int HyenaBounty = 150;
        public const int BossBounty = 1500;

        // Bodyguards
        public const float GuardHealth = 100f;
        public const float BearHealth = 180f;
        public const float GuardAimErrorDeg = 2.5f;
        public const float GuardRespawn = 25f;
    }

    public class WeaponDef
    {
        public string name, desc, shape = "pistol";
        public float damage, fireRate, range, spread, reload, gunLength;
        public int pellets = 1, mag, price;
        public Color color;
    }

    public static class Weapons
    {
        // ---- Sheru's weapons (bought at Sheru Mall) ----
        public static readonly WeaponDef Pistol = new WeaponDef { name = "Golden Pistol", shape = "pistol", desc = "Accurate sidearm. Free.", damage = 22, fireRate = 3f, range = 45, spread = 1.2f, mag = 12, reload = 1.1f, price = 0, color = new Color(0.9f, 0.75f, 0.2f), gunLength = 0.28f };
        public static readonly WeaponDef Smg = new WeaponDef { name = "Desi SMG", shape = "smg", desc = "Fast fire, wide spread.", damage = 11, fireRate = 9f, range = 40, spread = 4f, mag = 30, reload = 1.6f, price = 5000, color = new Color(0.2f, 0.2f, 0.22f), gunLength = 0.42f };
        public static readonly WeaponDef Shotgun = new WeaponDef { name = "Sher Shotgun", shape = "shotgun", desc = "Devastating up close.", damage = 9, pellets = 8, fireRate = 1.1f, range = 22, spread = 7f, mag = 6, reload = 2f, price = 10000, color = new Color(0.45f, 0.28f, 0.12f), gunLength = 0.6f };
        public static readonly WeaponDef Rifle = new WeaponDef { name = "Royal Rifle", shape = "rifle", desc = "Long range, strong.", damage = 20, fireRate = 6f, range = 70, spread = 2.2f, mag = 30, reload = 2f, price = 25000, color = new Color(0.15f, 0.25f, 0.15f), gunLength = 0.7f };
        // more guns for the armory (appended so saved purchase indices stay valid; the shop sorts them by price)
        public static readonly WeaponDef Revolver = new WeaponDef { name = "Desi Revolver", shape = "revolver", desc = "Slow but hits very hard.", damage = 45, fireRate = 1.6f, range = 50, spread = 0.8f, mag = 6, reload = 1.8f, price = 3000, color = new Color(0.7f, 0.7f, 0.75f), gunLength = 0.32f };
        public static readonly WeaponDef MachinePistol = new WeaponDef { name = "Tez Machine Pistol", shape = "smg", desc = "Compact and quick.", damage = 13, fireRate = 7f, range = 35, spread = 3f, mag = 20, reload = 1.4f, price = 7500, color = new Color(0.25f, 0.25f, 0.3f), gunLength = 0.34f };
        public static readonly WeaponDef AutoShotgun = new WeaponDef { name = "Auto Shotgun", shape = "shotgun", desc = "Rapid close-range blasts.", damage = 8, pellets = 7, fireRate = 2.2f, range = 24, spread = 6.5f, mag = 8, reload = 2.2f, price = 18000, color = new Color(0.35f, 0.2f, 0.12f), gunLength = 0.62f };
        public static readonly WeaponDef Ak = new WeaponDef { name = "Tiger AK", shape = "ak", desc = "Reliable assault rifle.", damage = 17, fireRate = 8f, range = 60, spread = 2.8f, mag = 30, reload = 2f, price = 40000, color = new Color(0.3f, 0.2f, 0.1f), gunLength = 0.72f };
        public static readonly WeaponDef Sniper = new WeaponDef { name = "Eagle Sniper", shape = "sniper", desc = "One shot, huge range.", damage = 90, fireRate = 0.8f, range = 120, spread = 0.3f, mag = 5, reload = 2.6f, price = 60000, color = new Color(0.12f, 0.2f, 0.12f), gunLength = 0.95f };
        public static readonly WeaponDef Minigun = new WeaponDef { name = "Sher Minigun", shape = "minigun", desc = "A wall of bullets.", damage = 8, fireRate = 16f, range = 50, spread = 5f, mag = 120, reload = 4f, price = 100000, color = new Color(0.1f, 0.1f, 0.12f), gunLength = 0.8f };
        public static readonly WeaponDef GoldRifle = new WeaponDef { name = "Maharaja Gold Rifle", shape = "goldrifle", desc = "Gold plated. Best in class.", damage = 30, fireRate = 7f, range = 80, spread = 1.8f, mag = 40, reload = 2f, price = 150000, color = new Color(1f, 0.8f, 0.2f), gunLength = 0.75f };
        public static readonly WeaponDef[] Player = { Pistol, Smg, Shotgun, Rifle, Revolver, MachinePistol, AutoShotgun, Ak, Sniper, Minigun, GoldRifle };

        // ---- Hyena weapons (weaker per hit than Sheru's - they compensate with numbers) ----
        public static readonly WeaponDef HyenaPistol = new WeaponDef { name = "Rusty Pistol", shape = "pistol", damage = 8, fireRate = 2.2f, range = 40, spread = 3f, mag = 12, reload = 2f, color = new Color(0.3f, 0.3f, 0.3f), gunLength = 0.28f };
        public static readonly WeaponDef HyenaSmg = new WeaponDef { name = "Rusty SMG", shape = "smg", damage = 5f, fireRate = 7f, range = 35, spread = 5f, mag = 25, reload = 2.5f, color = new Color(0.25f, 0.25f, 0.25f), gunLength = 0.42f };
        public static readonly WeaponDef HyenaShotgun = new WeaponDef { name = "Boss Shotgun", shape = "shotgun", damage = 5f, pellets = 6, fireRate = 1f, range = 22, spread = 8f, mag = 6, reload = 2.5f, color = new Color(0.1f, 0.1f, 0.1f), gunLength = 0.6f };

        // ---- Bodyguard weapons ----
        public static readonly WeaponDef GuardSmg = new WeaponDef { name = "Guard SMG", shape = "smg", damage = 9, fireRate = 7f, range = 40, spread = 4f, mag = 30, reload = 1.8f, color = new Color(0.15f, 0.15f, 0.18f), gunLength = 0.42f };
        public static readonly WeaponDef GuardPistol = new WeaponDef { name = "Guard Pistol", shape = "pistol", damage = 14, fireRate = 3.5f, range = 45, spread = 2.5f, mag = 15, reload = 1.4f, color = new Color(0.2f, 0.2f, 0.2f), gunLength = 0.28f };
        public static readonly WeaponDef GuardShotgun = new WeaponDef { name = "Bear Shotgun", shape = "shotgun", damage = 7, pellets = 7, fireRate = 1.1f, range = 22, spread = 7f, mag = 6, reload = 2f, color = new Color(0.3f, 0.2f, 0.1f), gunLength = 0.6f };
    }

    public class Outfit
    {
        public string name, desc;
        public Color jacket, pants, accent;
        public int price;
        public float armor; // fraction of damage ignored
        public int style;    // OutfitStyle: 0 plain, 1 shiny gold, 2 diamond-covered, 3 pinstripe, 4 checks, 5 gold dots, 6 sequins
        public bool adWear;  // can be worn for a while by watching an ad (or bought for good)
    }

    public static class OutfitStyle { public const int Plain = 0, Gold = 1, Diamond = 2, Pinstripe = 3, Checks = 4, Dots = 5, Sequin = 6; }

    public static class Outfits
    {
        public static readonly Outfit[] All =
        {
            new Outfit { name = "Royal White Suit", desc = "Sheru's signature look.", jacket = new Color(0.97f,0.97f,0.97f), pants = new Color(0.97f,0.97f,0.97f), accent = new Color(0.7f,0.05f,0.1f), price = 0, armor = 0.05f },
            new Outfit { name = "Blue Safari Suit", adWear = true, desc = "Light and breezy. 6% armor.", jacket = new Color(0.15f,0.3f,0.75f), pants = new Color(0.85f,0.8f,0.65f), accent = Color.white, price = 1000, armor = 0.06f },
            new Outfit { name = "Red Party Blazer", adWear = true, desc = "Dress to impress. 8% armor.", jacket = new Color(0.8f,0.1f,0.15f), pants = new Color(0.95f,0.95f,0.95f), accent = Color.black, price = 10000, armor = 0.08f },
            new Outfit { name = "Black Don Suit", style = 3, desc = "Respect. 12% armor.", jacket = new Color(0.07f,0.07f,0.08f), pants = new Color(0.07f,0.07f,0.08f), accent = new Color(1f,0.8f,0.2f), price = 125000, armor = 0.12f },
            new Outfit { name = "Pink Nawab Sherwani", style = 5, desc = "Royal pink. 15% armor.", jacket = new Color(0.95f,0.5f,0.65f), pants = new Color(0.95f,0.9f,0.8f), accent = new Color(1f,0.8f,0.2f), price = 250000, armor = 0.15f },
            new Outfit { name = "Golden Maharaja Suit", style = 1, desc = "Solid shiny gold. 20% armor.", jacket = new Color(1f,0.8f,0.2f), pants = new Color(0.98f,0.9f,0.6f), accent = new Color(0.6f,0.05f,0.1f), price = 500000, armor = 0.20f },
            // more outfits (appended; the shop sorts them by price)
            new Outfit { name = "Green Kurta", adWear = true, desc = "Village style. 7% armor.", jacket = new Color(0.2f,0.6f,0.3f), pants = new Color(0.95f,0.93f,0.85f), accent = new Color(1f,0.85f,0.3f), price = 2500, armor = 0.07f },
            new Outfit { name = "Orange Kurta Pyjama", adWear = true, desc = "Festival ready. 8% armor.", jacket = new Color(0.95f,0.55f,0.1f), pants = new Color(0.97f,0.97f,0.97f), accent = new Color(0.6f,0.1f,0.1f), price = 5000, armor = 0.08f },
            new Outfit { name = "Denim Cowboy", adWear = true, desc = "Rough and ready. 10% armor.", jacket = new Color(0.25f,0.4f,0.65f), pants = new Color(0.2f,0.25f,0.4f), accent = new Color(0.55f,0.35f,0.15f), price = 25000, armor = 0.10f },
            new Outfit { name = "Purple Raja Blazer", desc = "Royal purple. 13% armor.", jacket = new Color(0.5f,0.2f,0.65f), pants = new Color(0.1f,0.1f,0.12f), accent = new Color(1f,0.8f,0.2f), price = 50000, armor = 0.13f },
            new Outfit { name = "Camo Combat Suit", desc = "Built for battle. 18% armor.", jacket = new Color(0.3f,0.4f,0.2f), pants = new Color(0.25f,0.32f,0.18f), accent = new Color(0.1f,0.1f,0.1f), price = 100000, armor = 0.18f },
            new Outfit { name = "Platinum Tuxedo", style = 1, desc = "Silver and sharp. 17% armor.", jacket = new Color(0.8f,0.82f,0.88f), pants = new Color(0.15f,0.15f,0.2f), accent = new Color(0.8f,0.1f,0.15f), price = 500000, armor = 0.17f },
            new Outfit { name = "Diamond Emperor Suit", style = 2, desc = "Covered in diamonds. 25% armor.", jacket = new Color(0.65f,0.93f,1f), pants = new Color(0.97f,0.97f,1f), accent = new Color(1f,0.8f,0.2f), price = 100000, armor = 0.25f },
            // fancy suits
            new Outfit { name = "Pinstripe Boss Suit", style = 3, desc = "Sharp navy pinstripes. 11% armor.", jacket = new Color(0.1f,0.13f,0.32f), pants = new Color(0.1f,0.13f,0.32f), accent = Color.white, price = 20000, armor = 0.11f },
            new Outfit { name = "Checkered Dandy Blazer", style = 4, desc = "Bold checks. 9% armor.", jacket = new Color(0.62f,0.42f,0.22f), pants = new Color(0.62f,0.42f,0.22f), accent = Color.white, price = 25000, armor = 0.09f },
            new Outfit { name = "Emerald Velvet Suit", style = 5, desc = "Emerald with gold studs. 14% armor.", jacket = new Color(0.05f,0.5f,0.25f), pants = new Color(0.05f,0.5f,0.25f), accent = Color.white, price = 450000, armor = 0.14f },
            new Outfit { name = "Peacock Sherwani", style = 5, desc = "Teal and gold. 16% armor.", jacket = new Color(0.05f,0.5f,0.56f), pants = new Color(0.05f,0.5f,0.56f), accent = Color.white, price = 600000, armor = 0.16f },
            new Outfit { name = "Midnight Sequin Tuxedo", style = 6, desc = "Sparkles in the dark. 19% armor.", jacket = new Color(0.05f,0.05f,0.1f), pants = new Color(0.05f,0.05f,0.1f), accent = Color.white, price = 900000, armor = 0.19f },
            new Outfit { name = "Rose Gold Gala Suit", style = 1, desc = "Shiny rose gold. 22% armor.", jacket = new Color(0.93f,0.58f,0.52f), pants = new Color(0.93f,0.58f,0.52f), accent = Color.white, price = 1500000, armor = 0.22f },
        };
    }

    public enum VehicleKind
    {
        Tractor = 0, RoyalEnfield = 1, GoldCar = 2, DiamondCar = 3, Limo = 4, Suv = 5, SportBike = 6, CruiserBike = 7, SheruBike = 8,
        CivCar = 10, CivBike = 11, CivTractor = 12,
        // rare collection (Sheru's showroom) - very expensive
        RareMaharaja = 20, RareBlackPearl = 21, RareEmerald = 22, RareVega = 23, RarePlatinum = 24,
        // water and air (pond dock and helipad)
        SpeedBoat = 30, Helicopter = 31
    }

    public class VehicleDef
    {
        public VehicleKind kind;
        public string name, desc;
        public int price;
        public float maxSpeed, accel, turn, protection; // protection: fraction of bullet damage that reaches the driver
        public bool open;   // open vehicles keep Sheru visible
        public Vector3 seat;
        public int passengers;  // extra seats for bodyguards / Chota Sheru
        public bool adRent;     // can be driven for a while by watching an ad (or bought to keep in the garage)
    }

    public static class VehicleDefs
    {
        public static readonly VehicleDef[] All =
        {
            new VehicleDef { kind = VehicleKind.Tractor, name = "Village Tractor", desc = "Slow but tough. Free.", price = 0, maxSpeed = 9f, accel = 5f, turn = 60f, protection = 0.7f, open = true, passengers = 2, seat = new Vector3(0, 1.55f, -0.4f) },
            new VehicleDef { kind = VehicleKind.RoyalEnfield, name = "Royal Enfield Bullet", desc = "Fast and stylish.", adRent = true, price = 5000, maxSpeed = 20f, accel = 9f, turn = 100f, protection = 1f, open = true, passengers = 1, seat = new Vector3(0, 1.0f, -0.15f) },
            new VehicleDef { kind = VehicleKind.SportBike, name = "Thunder Sport Bike", desc = "Very fast and nimble.", adRent = true, price = 25000, maxSpeed = 27f, accel = 13f, turn = 110f, protection = 1f, open = true, passengers = 1, seat = new Vector3(0, 1.0f, -0.2f) },
            new VehicleDef { kind = VehicleKind.CruiserBike, name = "Gold Cruiser Bike", desc = "A royal chopper with chrome and gold.", adRent = true, price = 12000, maxSpeed = 22f, accel = 9f, turn = 95f, protection = 1f, open = true, passengers = 1, seat = new Vector3(0, 0.95f, -0.15f) },
            new VehicleDef { kind = VehicleKind.GoldCar, name = "Gold Plated Car", adRent = true, desc = "Fast, 55% bullet resistant.", price = 50000, maxSpeed = 28f, accel = 10f, turn = 85f, protection = 0.45f, open = false, passengers = 3, seat = new Vector3(0, 0.9f, 0) },
            new VehicleDef { kind = VehicleKind.DiamondCar, name = "Diamond Supercar", desc = "Fastest, 65% bullet resistant.", price = 100000, maxSpeed = 34f, accel = 12f, turn = 90f, protection = 0.35f, open = false, passengers = 3, seat = new Vector3(0, 0.9f, 0) },
        };

        // Sheru's private garage (free, always owned) - the limo seats the whole family, the SUV only two passengers
        public static readonly VehicleDef Limo = new VehicleDef { kind = VehicleKind.Limo, name = "Sheru Royal Limo", desc = "Seats Sheru, Chota Sheru and all bodyguards.", price = 0, maxSpeed = 24f, accel = 8f, turn = 75f, protection = 0.4f, open = false, passengers = 4, seat = new Vector3(0, 0.9f, 0.3f) };
        public static readonly VehicleDef Suv = new VehicleDef { kind = VehicleKind.Suv, name = "Sheru Black SUV", desc = "Seats Sheru and two passengers.", price = 0, maxSpeed = 26f, accel = 10f, turn = 85f, protection = 0.5f, open = false, passengers = 2, seat = new Vector3(0, 1.0f, 0.2f) };
        public static readonly VehicleDef SheruBike = new VehicleDef { kind = VehicleKind.SheruBike, name = "Sheru Royal Bike", desc = "Sheru's own black and gold bike.", price = 0, maxSpeed = 25f, accel = 11f, turn = 105f, protection = 1f, open = true, passengers = 1, seat = new Vector3(0, 1.0f, -0.2f) };
        public static readonly VehicleDef[] Home = { Limo, Suv, SheruBike };

        // ---- Rare collection: displayed in Sheru's showroom, must be bought (very expensive) ----
        public static readonly VehicleDef[] Rare =
        {
            new VehicleDef { kind = VehicleKind.RareBlackPearl, name = "Black Pearl Coupe", desc = "Midnight black, gold trim, purple glow. 55% armor.", price = 400000, maxSpeed = 36f, accel = 12f, turn = 90f, protection = 0.45f, open = false, passengers = 1, seat = new Vector3(0, 0.9f, 0) },
            new VehicleDef { kind = VehicleKind.RareMaharaja, name = "Maharaja Phantom", desc = "Solid gold with rubies. 70% armor.", price = 750000, maxSpeed = 34f, accel = 11f, turn = 85f, protection = 0.3f, open = false, passengers = 3, seat = new Vector3(0, 0.9f, 0.1f) },
            new VehicleDef { kind = VehicleKind.RareEmerald, name = "Emerald Royale", desc = "Emerald body, diamond roof. 60% armor.", price = 1200000, maxSpeed = 38f, accel = 13f, turn = 90f, protection = 0.4f, open = false, passengers = 3, seat = new Vector3(0, 0.9f, 0) },
            new VehicleDef { kind = VehicleKind.RareVega, name = "Diamond Vega Hypercar", desc = "Crystal hypercar. The fastest road car alive.", price = 2000000, maxSpeed = 48f, accel = 17f, turn = 100f, protection = 0.5f, open = false, passengers = 1, seat = new Vector3(0, 0.8f, 0) },
            new VehicleDef { kind = VehicleKind.RarePlatinum, name = "Platinum Sheru Edition", desc = "One of one. Covered in diamonds. 80% armor.", price = 5000000, maxSpeed = 44f, accel = 15f, turn = 92f, protection = 0.2f, open = false, passengers = 4, seat = new Vector3(0, 0.9f, 0.2f) },
        };

        // ---- speedboat (pond dock) and helicopter (helipad east of the stunt park): not parked in the garage ----
        public static readonly VehicleDef Boat = new VehicleDef { kind = VehicleKind.SpeedBoat, name = "Sheru Speedboat", desc = "Cruise round the pond.", adRent = true, price = 60000, maxSpeed = 24f, accel = 9f, turn = 80f, protection = 0.6f, open = true, passengers = 2, seat = new Vector3(0, 0.95f, -0.3f) };
        public static readonly VehicleDef Heli = new VehicleDef { kind = VehicleKind.Helicopter, name = "Sheru Helicopter", desc = "Fly over the whole city.", adRent = true, price = 250000, maxSpeed = 40f, accel = 12f, turn = 75f, protection = 0.5f, open = false, passengers = 3, seat = new Vector3(0, 1.0f, 0.5f) };
        public static readonly VehicleDef[] Special = { Boat, Heli };

        /// <summary>Everything in the Sheru Garage shop: road vehicles, then the boat and helicopter.</summary>
        public static readonly VehicleDef[] Shop = MakeShop();
        static VehicleDef[] MakeShop()
        {
            var list = new System.Collections.Generic.List<VehicleDef>(All);
            list.AddRange(Special);
            return list.ToArray();
        }

        public static bool IsSpecial(VehicleKind k) { return k == VehicleKind.SpeedBoat || k == VehicleKind.Helicopter; }
        public static string Where(VehicleKind k) { return k == VehicleKind.SpeedBoat ? "the Sea Dock on the east shore" : k == VehicleKind.Helicopter ? "the helipad in the Stunt Park" : "the Sheru Garage"; }

        // village traffic (AI driven, not for sale)
        public static readonly VehicleDef CivCar = new VehicleDef { kind = VehicleKind.CivCar, name = "Village Car", price = 0, maxSpeed = 14f, accel = 5f, turn = 80f, protection = 1f, open = false, seat = new Vector3(0, 0.9f, 0) };
        public static readonly VehicleDef CivBike = new VehicleDef { kind = VehicleKind.CivBike, name = "Village Bike", price = 0, maxSpeed = 11f, accel = 5f, turn = 100f, protection = 1f, open = true, seat = new Vector3(0, 1.0f, -0.15f) };
        public static readonly VehicleDef CivTractor = new VehicleDef { kind = VehicleKind.CivTractor, name = "Village Tractor", price = 0, maxSpeed = 6f, accel = 3f, turn = 60f, protection = 1f, open = true, seat = new Vector3(0, 1.55f, -0.4f) };
    }
}
