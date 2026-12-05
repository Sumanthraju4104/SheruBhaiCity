# Sheru Bhai City

A GTA Vice City-style open-world game for Android, set in a village. You play **Sheru Bhai**
(lion head, white suit, human body) with his son **Chota Sheru** and bodyguards **Panther, Cheetah and Bear**.
Enemies are the **Hyenas** in the Hyena Den (south-west corner).

## Run it
1. Open the project in Unity 6 (6000.6.12f1). Open `Assets/Scenes/SampleScene` and press **Play**.
   Nothing needs wiring up: `GameManager.cs` bootstraps the whole game (world, characters, UI) at startup.
2. **PC test controls:** WASD move, Space/F fire, E action, R reload, Q switch gun, hold right mouse + drag to look.
3. **Android:** menu **Sheru Bhai > Apply Android Settings**, then File > Build Profiles > Android > Switch Platform > Build.
   Touch controls: left joystick, drag the right side to look, FIRE / RELOAD / GUN buttons, and a green ACTION button
   that appears near vehicles, the Mall, the Garage and the mansion.

## What is in the game
- **Village:** plaza with golden Sheru statue, roads, ~25 houses, trees, pond, mountains, invisible map edge.
- **Sheru Mall** (north-east): DRESSES (6 suits, each gives armor), WEAPONS (SMG, Shotgun, Rifle), MEDICINE.
- **Sheru Garage** (north-west): Tractor (free), Royal Enfield, Gold Plated Car, Diamond Supercar.
  Buy at the counter, then BRING OUT. Gold/Diamond cars partly block bullets. Vehicles run over hyenas.
- **Sheru's Mansion** (south-east, spawn): REST to heal and save.
- **Combat:** auto-aim shooting, health + slow regen, health packs, death -> hospital respawn (lose 10% money).
  Hyena packs and bodyguards fight with real weapons. Hyenas drop cash; the Boss drops Rs 1500.
- Hyenas open fire when you come near, when shot, or when a packmate is alerted. They respawn after 90 s.
- Minimap, progress saved with PlayerPrefs.

## Coins and rewarded ads
- Currency is **coins**. Fighting hyenas drops coins, and every **rewarded ad gives 1,000 coins** (`Balance.AdRewardCoins`).
- Prices: dresses 1,000 / 10,000 / 25,000 / 50,000 / 100,000, weapons 5,000 / 10,000 / 25,000,
  Royal Enfield 5,000, Gold car 50,000, Diamond car 100,000. Edit them in `Core/Data.cs`.
- Where ads are offered (always optional, always rewarded - the player chooses):
  - **FREE COINS** button on the HUD (pulses, 15 s cooldown after each reward).
  - **WATCH AD +1,000** on top of the Mall/Garage and on every item you cannot afford yet.
  - **Death screen:** watch an ad to revive on the spot (or go to hospital and lose 10%).
  - **Pop-up offers**, rate-limited to one per 45 s: double the Boss bounty, bonus every 5 kills, full heal at low health.
- Ads run through `Ads/AdService.cs`. In the Editor and Development builds a **simulated 5-second ad screen** is used,
  so the whole flow is testable. In a release build with no ad SDK, no ads show and no free coins are given.

### Turning on real AdMob ads
1. Create an AdMob account + app, then a **Rewarded** ad unit.
2. Import the Google Mobile Ads Unity plugin (developers.google.com/admob/unity/quick-start).
3. Assets > Google Mobile Ads > Settings: paste your Android **App ID**.
4. Menu **Sheru Bhai > Enable AdMob**.
5. In `AdService.cs` set `AdConfig.AndroidRewardedLive` to your ad unit ID and `UseTestAds = false` for release.
   Keep `UseTestAds = true` while testing - clicking your own live ads can get an AdMob account banned.

## Balancing the fights
Everything is in `Assets/Scripts/Core/Data.cs` (`Balance`, `Weapons`, `Outfits`, `VehicleDefs`).
Make hyenas miss less with a lower `HyenaAimErrorDeg`, react faster with a lower `HyenaReaction`, etc.

## Code map
- `Core/` data, input, health, helpers, effects and procedural sound
- `Characters/` procedural animal-headed characters, animation, shooting, player, hyena AI, bodyguard AI
- `World/` village generator, vehicles, pickups, camera, minimap
- `UI/` touch HUD, shop and garage menus
- `GameManager.cs` startup, save data, interactions, respawn

## Next steps (art & content)
All models are code-built primitives so the game runs with zero imported assets. To upgrade, replace
`CharacterBuilder` / `VehicleBuilder` / `WorldBuilder` output with real models and keep the logic scripts.
