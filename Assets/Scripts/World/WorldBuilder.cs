using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Generates the whole village from primitives:
    /// plaza + roads, Sheru's mansion, Sheru Mall, Sheru Garage, houses, trees, a pond and the Hyena Den.
    /// Z is north. Spawn is near the mansion; the Hyena Den is in the south-west corner.
    /// </summary>
    public static class World
    {
        public static readonly Vector3 Spawn = new Vector3(14, 0.1f, -22);
        public static readonly Vector3 Mansion = new Vector3(20, 0, -40);
        public static readonly Vector3 Mall = new Vector3(42, 0, 32);
        public static readonly Vector3 Garage = new Vector3(-42, 0, 32);
        public static readonly Vector3 Den = new Vector3(-85, 0, -85);
        public const float DenHalf = 27f;
        public const float Bound = 150f;

        public class Zone
        {
            public Vector3 pos; public float radius; public string prompt; public System.Action action;
        }
        public static readonly List<Zone> Zones = new List<Zone>();
        public static readonly Dictionary<VehicleKind, Vehicle> GarageVehicles = new Dictionary<VehicleKind, Vehicle>();
        public static Vector3 GarageForecourt => new Vector3(Garage.x, 0.3f, Garage.z - 14f);

        static readonly List<Rect> blocked = new List<Rect>();
        static System.Random rng;
        static Transform root;

        static void Block(Vector3 c, float w, float d, float pad = 3f)
        {
            blocked.Add(new Rect(c.x - w / 2 - pad, c.z - d / 2 - pad, w + 2 * pad, d + 2 * pad));
        }

        static bool IsBlocked(float x, float z, float pad = 0f)
        {
            if (Mathf.Abs(x) < 9f + pad || Mathf.Abs(z) < 9f + pad) return true;   // main roads
            var p = new Vector2(x, z);
            foreach (var r in blocked) if (r.Contains(p)) return true;
            return false;
        }

        public static bool InDen(Vector3 p)
        {
            return Mathf.Abs(p.x - Den.x) < DenHalf && Mathf.Abs(p.z - Den.z) < DenHalf;
        }

        static float R(float a, float b) { return (float)(a + rng.NextDouble() * (b - a)); }

        public static void Build()
        {
            rng = new System.Random(1947);
            blocked.Clear(); Zones.Clear(); GarageVehicles.Clear();
            root = new GameObject("World").transform;

            Ground();
            Roads();
            Plaza();
            MansionBuilding();
            MallBuilding();
            GarageBuilding();
            DenBuilding();
            Pond();
            Houses();
            Trees();
            Boundary();
            HealthPacks();
        }

        // ------------------------------------------------------------------ terrain
        static void Ground()
        {
            Prim.Box(root, new Vector3(0, -0.5f, 0), new Vector3(420, 1, 420), new Color(0.33f, 0.58f, 0.24f), true, 0.05f);
            // farmland patches
            for (int i = 0; i < 6; i++)
            {
                var c = new Vector3(R(-130, -20), 0.02f, R(30, 130));
                if (IsBlocked(c.x, c.z, 12)) continue;
                Prim.Box(root, c, new Vector3(R(14, 24), 0.04f, R(14, 24)), new Color(0.45f, 0.33f, 0.18f), false, 0.02f);
            }
        }

        static void Roads()
        {
            var asphalt = new Color(0.24f, 0.24f, 0.26f);
            var dirt = new Color(0.55f, 0.42f, 0.28f);
            Prim.Box(root, new Vector3(0, 0.03f, 0), new Vector3(300, 0.06f, 10), asphalt, false, 0.05f);
            Prim.Box(root, new Vector3(0, 0.035f, 0), new Vector3(10, 0.06f, 300), asphalt, false, 0.05f);
            // lane markings
            var line = new Color(1f, 0.85f, 0.2f);
            for (int i = -17; i <= 17; i++)
            {
                if (Mathf.Abs(i) < 2) continue;
                Prim.Box(root, new Vector3(i * 8f, 0.07f, 0), new Vector3(3f, 0.02f, 0.2f), line, false);
                Prim.Box(root, new Vector3(0, 0.075f, i * 8f), new Vector3(0.2f, 0.02f, 3f), line, false);
            }
            // side roads to the buildings
            Prim.Box(root, new Vector3(Mall.x, 0.032f, Mall.z / 2f - 2f), new Vector3(9, 0.06f, Mall.z - 4f), asphalt, false, 0.05f);
            Prim.Box(root, new Vector3(Garage.x, 0.032f, Garage.z / 2f - 2f), new Vector3(9, 0.06f, Garage.z - 4f), asphalt, false, 0.05f);
            Prim.Box(root, new Vector3(Mansion.x, 0.032f, Mansion.z / 2f + 2f), new Vector3(8, 0.06f, Mathf.Abs(Mansion.z) - 4f), asphalt, false, 0.05f);
            // dirt track towards the hyena den
            var track = Prim.Box(root, new Vector3(-40, 0.032f, -40), new Vector3(5, 0.06f, 85), dirt, false, 0.02f);
            track.transform.rotation = Quaternion.Euler(0, 225, 0);
            blocked.Add(new Rect(-70, -70, 60, 60)); // keep trees/houses off the track
        }

        static void Plaza()
        {
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0, 0.045f, 0), new Vector3(26, 0.04f, 26), new Color(0.72f, 0.66f, 0.55f), false, 0.1f);
            // golden Sheru statue on a pedestal
            var gold = new Color(1f, 0.8f, 0.2f);
            Prim.Box(root, new Vector3(0, 0.8f, 0), new Vector3(3.2f, 1.6f, 3.2f), new Color(0.85f, 0.85f, 0.85f), true, 0.5f);
            Prim.Make(PrimitiveType.Capsule, root, new Vector3(0, 2.8f, 0), new Vector3(1.2f, 1.2f, 1.2f), gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0, 4.3f, 0), Vector3.one * 1.0f, gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0, 4.3f, -0.1f), new Vector3(1.5f, 1.5f, 0.9f), new Color(0.85f, 0.6f, 0.15f), false, 0.9f, 1f);
            Prim.Label(root, "SHERU BHAI CITY", new Vector3(0, 5.8f, 0), 1.2f, new Color(1f, 0.85f, 0.2f)).AddComponent<Billboard>();
            Block(Vector3.zero, 30, 30, 0);
        }

        // ------------------------------------------------------------------ Sheru's mansion
        static void MansionBuilding()
        {
            var c = Mansion;
            var white = new Color(0.97f, 0.96f, 0.92f);
            var gold = new Color(1f, 0.8f, 0.2f);
            Prim.Box(root, c + new Vector3(0, 4f, 0), new Vector3(20, 8, 12), white, true, 0.4f);
            Prim.Box(root, c + new Vector3(0, 8.3f, 0), new Vector3(21, 0.6f, 13), gold, false, 0.9f, 1f);
            Prim.Box(root, c + new Vector3(0, 9.5f, 0), new Vector3(8, 2, 8), white, false, 0.4f);
            Prim.Box(root, c + new Vector3(0, 10.6f, 0), new Vector3(9, 0.4f, 9), gold, false, 0.9f, 1f);
            Prim.Box(root, c + new Vector3(0, 2f, 6.05f), new Vector3(3.2f, 4f, 0.2f), new Color(0.35f, 0.2f, 0.1f), false, 0.4f);
            for (int i = -2; i <= 2; i++)
                if (i != 0) Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(i * 3.6f, 3.5f, 7.5f), new Vector3(0.9f, 3.5f, 0.9f), Color.white, true, 0.6f);
            Prim.Box(root, c + new Vector3(0, 7.2f, 7.6f), new Vector3(16, 0.5f, 3.2f), gold, false, 0.9f, 1f);
            for (int i = -3; i <= 3; i++)
                if (i != 0) Prim.Box(root, c + new Vector3(i * 2.6f, 5.3f, 6.05f), new Vector3(1.4f, 1.6f, 0.15f), new Color(0.5f, 0.75f, 0.95f), false, 1f);
            Prim.Label(root, "SHERU BHAI'S MANSION", c + new Vector3(0, 6.2f, 9.3f), 0.9f, gold, 180f);
            Block(c, 24, 18, 3);

            // golden gate posts
            for (int i = -1; i <= 1; i += 2)
                Prim.Box(root, c + new Vector3(i * 6f, 1.2f, 14f), new Vector3(1, 2.4f, 1), gold, true, 0.9f, 1f);

            Zones.Add(new Zone { pos = c + new Vector3(0, 0, 10f), radius = 4.5f, prompt = "REST", action = GameManager.Rest });
        }

        // ------------------------------------------------------------------ Sheru Mall
        static void MallBuilding()
        {
            var c = Mall;
            var wall = new Color(0.9f, 0.55f, 0.75f);
            Prim.Box(root, c + new Vector3(0, 5f, 0), new Vector3(28, 10, 16), wall, true, 0.4f);
            Prim.Box(root, c + new Vector3(0, 10.3f, 0), new Vector3(29, 0.6f, 17), new Color(0.35f, 0.15f, 0.4f), false, 0.4f);
            Prim.Box(root, c + new Vector3(0, 2.5f, -8.05f), new Vector3(8, 5, 0.3f), new Color(0.1f, 0.35f, 0.45f), false, 1f, 0.6f); // glass door
            Prim.Box(root, c + new Vector3(0, 5.3f, -9.4f), new Vector3(11, 0.3f, 3.2f), new Color(0.95f, 0.8f, 0.2f), false, 0.7f, 0.6f); // awning
            for (int i = -2; i <= 2; i++)
                for (int j = 0; j < 2; j++)
                    if (Mathf.Abs(i) > 0) Prim.Box(root, c + new Vector3(i * 5f, 2.2f + j * 4f, -8.05f), new Vector3(3.2f, 2.5f, 0.2f), new Color(0.6f, 0.85f, 1f), false, 1f, 0.6f);
            Prim.Label(root, "SHERU MALL", c + new Vector3(0, 8.1f, -8.5f), 1.6f, Color.white);
            Prim.Label(root, "DRESSES  *  WEAPONS  *  MEDICINE", c + new Vector3(0, 6.6f, -8.5f), 0.45f, new Color(1f, 0.9f, 0.4f));
            Block(c, 30, 18, 4);
            // parking forecourt
            Prim.Box(root, c + new Vector3(0, 0.03f, -16f), new Vector3(24, 0.06f, 14), new Color(0.35f, 0.35f, 0.38f), false, 0.1f);
            Zones.Add(new Zone { pos = c + new Vector3(0, 0, -11f), radius = 4.5f, prompt = "ENTER MALL", action = () => MenuUI.OpenShop() });
        }

        // ------------------------------------------------------------------ Sheru Garage
        static void GarageBuilding()
        {
            var c = Garage;
            var wall = new Color(0.45f, 0.5f, 0.58f);
            Prim.Box(root, c + new Vector3(0, 0.04f, 0), new Vector3(22, 0.08f, 14), new Color(0.55f, 0.55f, 0.58f), true, 0.5f);      // floor
            Prim.Box(root, c + new Vector3(0, 3.5f, 7f), new Vector3(23, 7, 0.6f), wall, true, 0.3f);                                    // back wall
            Prim.Box(root, c + new Vector3(-11.3f, 3.5f, 0), new Vector3(0.6f, 7, 14.6f), wall, true, 0.3f);                           // left wall
            Prim.Box(root, c + new Vector3(11.3f, 3.5f, 0), new Vector3(0.6f, 7, 14.6f), wall, true, 0.3f);                            // right wall
            Prim.Box(root, c + new Vector3(0, 7.3f, 0), new Vector3(23.5f, 0.6f, 15.5f), new Color(0.3f, 0.3f, 0.35f), false, 0.3f);   // roof
            Prim.Box(root, c + new Vector3(0, 6.4f, -7.2f), new Vector3(23, 1.2f, 0.6f), new Color(0.9f, 0.7f, 0.1f), false, 0.6f, 0.5f); // header with sign
            Prim.Label(root, "SHERU GARAGE", c + new Vector3(0, 6.4f, -7.6f), 1.1f, Color.black);
            Prim.Label(root, "GOLD  *  DIAMOND  *  TRACTOR  *  ROYAL ENFIELD", c + new Vector3(0, 8.2f, -7.7f), 0.5f, new Color(1f, 0.9f, 0.4f));
            // counter
            Prim.Box(root, c + new Vector3(-9.2f, 0.6f, -4.6f), new Vector3(2.4f, 1.2f, 1f), new Color(0.2f, 0.2f, 0.25f), true, 0.5f);
            Prim.Label(root, "BUY / TAKE OUT", c + new Vector3(-9.2f, 2f, -4.6f), 0.5f, Color.yellow).AddComponent<Billboard>();
            Block(c, 26, 18, 4);
            // forecourt
            Prim.Box(root, c + new Vector3(0, 0.03f, -15f), new Vector3(24, 0.06f, 16), new Color(0.35f, 0.35f, 0.38f), false, 0.1f);
            Zones.Add(new Zone { pos = c + new Vector3(-9.2f, 0, -6.4f), radius = 3.6f, prompt = "GARAGE", action = () => MenuUI.OpenGarage() });

            // display slots: Tractor, Royal Enfield, Gold car, Diamond car
            float[] xs = { -5.5f, -1.8f, 2.5f, 7.2f };
            for (int i = 0; i < VehicleDefs.All.Length; i++)
            {
                var def = VehicleDefs.All[i];
                var v = VehicleBuilder.Spawn(def, c + new Vector3(xs[i], 0.3f, 2.5f), 180f);
                GarageVehicles[def.kind] = v;
                Prim.Label(root, def.name, c + new Vector3(xs[i], 4.5f, 5.8f), 0.45f, Color.white);
            }
            // a free tractor parked outside the mansion so there is something to drive straight away
            VehicleBuilder.Spawn(VehicleDefs.All[0], new Vector3(Mansion.x - 9f, 0.3f, -22f), 90f);
        }

        // ------------------------------------------------------------------ Hyena Den
        static void DenBuilding()
        {
            var c = Den;
            Prim.Box(root, c + new Vector3(0, 0.025f, 0), new Vector3(DenHalf * 2, 0.05f, DenHalf * 2), new Color(0.22f, 0.17f, 0.14f), false, 0.02f);
            var wood = new Color(0.45f, 0.3f, 0.15f);
            var wood2 = new Color(0.35f, 0.24f, 0.12f);

            // crate fence with a gap on the north-east corner (the entrance)
            for (int i = -5; i <= 5; i++)
            {
                float o = i * 5f;
                Vector3[] ps = { new Vector3(o, 0, DenHalf), new Vector3(o, 0, -DenHalf), new Vector3(DenHalf, 0, o), new Vector3(-DenHalf, 0, o) };
                foreach (var p in ps)
                {
                    if (p.x > 10 && p.z > 10) continue;
                    var cr = Prim.Box(root, c + p + new Vector3(0, 1.2f, 0), new Vector3(2.6f, 2.4f, 2.6f), (i & 1) == 0 ? wood : wood2, true, 0.1f);
                    cr.transform.rotation = Quaternion.Euler(0, R(-12, 12), 0);
                }
            }
            // cover inside the den (works for both sides)
            Vector2[] cover = { new Vector2(-8, 6), new Vector2(6, -6), new Vector2(12, 8), new Vector2(-14, -2), new Vector2(0, 12), new Vector2(-4, -14), new Vector2(14, -12), new Vector2(-18, 14), new Vector2(5, 2) };
            for (int i = 0; i < cover.Length; i++)
            {
                var p = c + new Vector3(cover[i].x, 0, cover[i].y);
                if (i % 3 == 2) Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 0.9f, new Vector3(1.4f, 0.9f, 1.4f), new Color(0.7f, 0.15f, 0.1f), true, 0.5f, 0.4f); // barrel
                else Prim.Box(root, p + Vector3.up * 0.9f, new Vector3(2.2f, 1.8f, 2.2f), i % 2 == 0 ? wood : wood2, true, 0.1f);
            }
            // shacks
            Prim.Box(root, c + new Vector3(-16, 2f, -16), new Vector3(10, 4, 7), new Color(0.25f, 0.2f, 0.18f), true, 0.1f);
            Prim.Box(root, c + new Vector3(-16, 4.2f, -16), new Vector3(11, 0.4f, 8), new Color(0.15f, 0.1f, 0.08f), false, 0.1f);
            Prim.Box(root, c + new Vector3(16, 1.8f, -18), new Vector3(7, 3.6f, 6), new Color(0.3f, 0.22f, 0.18f), true, 0.1f);
            Prim.Box(root, c + new Vector3(16, 3.8f, -18), new Vector3(8, 0.4f, 7), new Color(0.15f, 0.1f, 0.08f), false, 0.1f);
            // red banner
            Prim.Box(root, c + new Vector3(-2, 3f, 0), new Vector3(0.2f, 6f, 0.2f), new Color(0.2f, 0.2f, 0.2f), true);
            Prim.Box(root, c + new Vector3(-0.8f, 5f, 0), new Vector3(2.4f, 1.6f, 0.05f), new Color(0.75f, 0.05f, 0.05f), false);
            // entrance sign (faces the village side)
            Prim.Box(root, c + new Vector3(DenHalf - 1, 1.6f, DenHalf - 8), new Vector3(0.3f, 3.2f, 0.3f), wood2, true);
            Prim.Box(root, c + new Vector3(DenHalf - 9, 1.6f, DenHalf - 0), new Vector3(0.3f, 3.2f, 0.3f), wood2, true);
            Prim.Label(root, "HYENA DEN\nKEEP OUT!", c + new Vector3(DenHalf + 3f, 3.4f, DenHalf + 3f), 0.9f, new Color(1f, 0.2f, 0.15f), 225f);
            Block(c, DenHalf * 2 + 6, DenHalf * 2 + 6, 6);
        }

        public static void SpawnHyenas()
        {
            var c = Den;
            // three packs of three + the boss
            Vector2[][] packs =
            {
                new[] { new Vector2(-14, 10), new Vector2(-10, 14), new Vector2(-18, 12) },
                new[] { new Vector2(8, -10), new Vector2(12, -6), new Vector2(4, -14) },
                new[] { new Vector2(-3, 3), new Vector2(3, 5), new Vector2(0, -3) },
            };
            foreach (var pack in packs)
                for (int i = 0; i < pack.Length; i++)
                {
                    var wp = i == 2 ? Weapons.HyenaSmg : Weapons.HyenaPistol;
                    var go = Spawner.Create(CharType.Hyena, c + new Vector3(pack[i].x, 0.1f, pack[i].y), Team.Hyena, Balance.HyenaHealth, wp, out _);
                    var ai = go.AddComponent<HyenaAI>();
                    ai.Setup();
                }
            var boss = Spawner.Create(CharType.HyenaBoss, c + new Vector3(-12, 0.1f, -6), Team.Hyena, Balance.HyenaBossHealth, Weapons.HyenaShotgun, out _);
            var bai = boss.AddComponent<HyenaAI>();
            bai.bounty = Balance.BossBounty;
            bai.isBoss = true;
            bai.Setup();
            boss.name = "Hyena Boss";
        }

        // ------------------------------------------------------------------ scenery
        static void Pond()
        {
            var c = new Vector3(70, 0, -55);
            Prim.Make(PrimitiveType.Cylinder, root, c + Vector3.up * 0.05f, new Vector3(26, 0.06f, 20), new Color(0.2f, 0.45f, 0.75f), false, 0.95f, 0.1f);
            Block(c, 30, 24, 3);
        }

        static void Houses()
        {
            Color[] walls = { new Color(0.85f, 0.75f, 0.55f), new Color(0.8f, 0.55f, 0.4f), new Color(0.9f, 0.88f, 0.8f), new Color(0.7f, 0.6f, 0.45f), new Color(0.75f, 0.85f, 0.7f) };
            Color[] roofs = { new Color(0.6f, 0.2f, 0.12f), new Color(0.5f, 0.15f, 0.1f), new Color(0.35f, 0.25f, 0.2f) };
            for (float x = -130; x <= 130; x += 24)
                for (float z = -130; z <= 130; z += 24)
                {
                    float px = x + R(-4, 4), pz = z + R(-4, 4);
                    if (IsBlocked(px, pz, 6) || rng.NextDouble() < 0.3) continue;
                    if (Mathf.Abs(px) > Bound - 10 || Mathf.Abs(pz) > Bound - 10) continue;
                    House(new Vector3(px, 0, pz), walls[rng.Next(walls.Length)], roofs[rng.Next(roofs.Length)]);
                    Block(new Vector3(px, 0, pz), 9, 8, 3);
                }
        }

        static void House(Vector3 p, Color wall, Color roof)
        {
            float w = R(6.5f, 8.5f), d = R(5.5f, 7f);
            float yaw = rng.Next(4) * 90f;
            var h = new GameObject("House").transform;
            h.SetParent(root, false);
            h.position = p;
            h.rotation = Quaternion.Euler(0, yaw, 0);
            Prim.Box(h, new Vector3(0, 1.8f, 0), new Vector3(w, 3.6f, d), wall, true, 0.05f);
            // gable roof
            var r1 = Prim.Box(h, new Vector3(-w * 0.2f, 4.1f, 0), new Vector3(w * 0.65f, 0.3f, d + 0.8f), roof, false, 0.1f);
            r1.transform.localRotation = Quaternion.Euler(0, 0, 28);
            var r2 = Prim.Box(h, new Vector3(w * 0.2f, 4.1f, 0), new Vector3(w * 0.65f, 0.3f, d + 0.8f), roof, false, 0.1f);
            r2.transform.localRotation = Quaternion.Euler(0, 0, -28);
            Prim.Box(h, new Vector3(0, 1.1f, -d / 2 - 0.02f), new Vector3(1.2f, 2.2f, 0.1f), new Color(0.35f, 0.2f, 0.1f), false);
            Prim.Box(h, new Vector3(w * 0.28f, 2.2f, -d / 2 - 0.02f), new Vector3(1.1f, 1f, 0.1f), new Color(0.55f, 0.8f, 0.95f), false, 1f);
            Prim.Box(h, new Vector3(-w * 0.28f, 2.2f, -d / 2 - 0.02f), new Vector3(1.1f, 1f, 0.1f), new Color(0.55f, 0.8f, 0.95f), false, 1f);
        }

        static void Trees()
        {
            int placed = 0;
            for (int i = 0; i < 400 && placed < 110; i++)
            {
                float x = R(-Bound + 5, Bound - 5), z = R(-Bound + 5, Bound - 5);
                if (IsBlocked(x, z, 2) || Vector2.Distance(new Vector2(x, z), new Vector2(Spawn.x, Spawn.z)) < 12) continue;
                float s = R(0.8f, 1.5f);
                var t = new GameObject("Tree").transform;
                t.SetParent(root, false);
                t.position = new Vector3(x, 0, z);
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f * s, 0), new Vector3(0.5f * s, 1.3f * s, 0.5f * s), new Color(0.4f, 0.27f, 0.15f), true, 0.05f);
                var leaf = new Color(R(0.15f, 0.25f), R(0.45f, 0.65f), R(0.12f, 0.2f));
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 3.6f * s, 0), new Vector3(3.2f, 2.8f, 3.2f) * s, leaf, false, 0.05f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.5f * s, 4.5f * s, 0.3f * s), new Vector3(2.2f, 2f, 2.2f) * s, leaf * 1.1f, false, 0.05f);
                blocked.Add(new Rect(x - 1.5f, z - 1.5f, 3, 3));
                placed++;
            }
        }

        static void Boundary()
        {
            // invisible walls
            float b = Bound;
            var wallsRoot = new GameObject("Boundary").transform;
            wallsRoot.SetParent(root, false);
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject("Wall" + i);
                g.transform.SetParent(wallsRoot, false);
                var bc = g.AddComponent<BoxCollider>();
                bool ns = i < 2;
                float sign = (i % 2 == 0) ? 1 : -1;
                g.transform.position = ns ? new Vector3(0, 10, sign * (b + 1)) : new Vector3(sign * (b + 1), 10, 0);
                bc.size = ns ? new Vector3(2 * b + 10, 20, 2) : new Vector3(2, 20, 2 * b + 10);
            }
            // mountains behind the walls
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI * 2f / 28f;
                float r = 185f + R(-8, 8);
                float h = R(25, 55);
                Color c = Color.Lerp(new Color(0.35f, 0.4f, 0.3f), new Color(0.55f, 0.55f, 0.58f), R(0f, 1f));
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * r, h * 0.2f, Mathf.Sin(a) * r), new Vector3(R(55, 80), h, R(55, 80)), c, false, 0.02f);
            }
        }

        static void HealthPacks()
        {
            Vector3[] spots =
            {
                new Vector3(16, 0, -30), new Vector3(-20, 0, -14), new Vector3(30, 0, 12), new Vector3(-30, 0, 14),
                Den + new Vector3(24, 0, 20), Den + new Vector3(-20, 0, 20), Den + new Vector3(20, 0, -20),
                new Vector3(-60, 0, -55),
            };
            foreach (var s in spots) Pickup.SpawnHealth(s, true);
        }
    }
}
