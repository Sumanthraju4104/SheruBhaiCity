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

        /// <summary>Places inside the Den where killed hyenas can reappear (GTA-style refill).</summary>
        public static readonly List<Vector3> DenSpawnPoints = new List<Vector3>();
        public class Stall { public Vector3 pos; public float yaw; }
        public static readonly List<Stall> Stalls = new List<Stall>();
        public static Vector3 ShopkeeperPos;
        /// <summary>Top of Sheru's mattress (where he lies down) and which way he faces there (degrees).</summary>
        public static Vector3 BedPos;
        public const float BedYaw = 0f;
        public static readonly Vector3 HomeGaragePos = new Vector3(54, 0, -24);
        public static readonly Dictionary<VehicleKind, Vehicle> HomeVehicles = new Dictionary<VehicleKind, Vehicle>();
        /// <summary>Sheru's rare-car showroom, behind the mansion (door faces +Z, reached by a paved path along x = 35).</summary>
        public static readonly Vector3 Showroom = new Vector3(22, 0, -76);
        public static readonly Dictionary<VehicleKind, Vehicle> ShowroomVehicles = new Dictionary<VehicleKind, Vehicle>();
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
            blocked.Clear(); Zones.Clear(); GarageVehicles.Clear(); HomeVehicles.Clear(); ShowroomVehicles.Clear(); DenSpawnPoints.Clear(); Stalls.Clear();
            root = new GameObject("World").transform;

            Ground();
            Roads();
            Sidewalks();
            Plaza();
            MarketStalls();
            MansionBuilding();
            HomeGarage();
            ShowroomBuilding();
            MallBuilding();
            GarageBuilding();
            DenBuilding();
            Pond();
            Houses();
            Trees();
            Flowers();
            Clouds();
            Boundary();
            HealthPacks();
            Richness();
        }

        // ------------------------------------------------------------------ village life: sidewalks, lamps, crossings, stalls
        static void Sidewalks()
        {
            var stone = new Color(0.66f, 0.63f, 0.58f);
            // raised pavements either side of both roads (split so they do not cover the crossing road)
            foreach (float s in new[] { -Sidewalk.S, Sidewalk.S })
                foreach (float sign in new[] { -1f, 1f })
                {
                    float len = Bound - 5.5f;
                    float mid = sign * (5.5f + len / 2f);
                    Prim.Box(root, new Vector3(mid, 0.05f, s), new Vector3(len, 0.1f, 4.4f), stone, false, 0.1f);
                    Prim.Box(root, new Vector3(s, 0.052f, mid), new Vector3(4.4f, 0.1f, len), stone, false, 0.1f);
                }
            // zebra crossings where villagers cross
            var white = new Color(0.95f, 0.95f, 0.95f);
            foreach (float s in new[] { -Sidewalk.S, Sidewalk.S })
                for (int i = -4; i <= 4; i++)
                {
                    Prim.Box(root, new Vector3(s, 0.085f, i * 1.0f), new Vector3(3f, 0.02f, 0.5f), white, false);
                    Prim.Box(root, new Vector3(i * 1.0f, 0.088f, s), new Vector3(0.5f, 0.02f, 3f), white, false);
                }
            // street lamps
            var pole = new Color(0.18f, 0.18f, 0.2f);
            for (float x = -130; x <= 130; x += 26)
            {
                if (Mathf.Abs(x) < 14) continue;
                foreach (float z in new[] { -9.2f, 9.2f }) { Lamp(new Vector3(x, 0, z), pole); Lamp(new Vector3(z, 0, x), pole); }
            }
        }

        static void Lamp(Vector3 p, Color pole)
        {
            Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 2.2f, new Vector3(0.16f, 2.2f, 0.16f), pole, true, 0.5f, 0.6f);
            Prim.Box(root, p + new Vector3(0, 0.15f, 0), new Vector3(0.6f, 0.3f, 0.6f), pole, false, 0.5f, 0.6f);
            Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 4.6f, Vector3.one * 0.55f, new Color(1f, 0.9f, 0.55f), 1.8f);
            Prim.Box(root, p + Vector3.up * 4.35f, new Vector3(0.32f, 0.12f, 0.32f), new Color(1f, 0.8f, 0.2f), false, 0.9f, 1f);   // gold collar
        }

        static void MarketStalls()
        {
            // benches, a flower ring (not on the roads) and market stalls around the plaza
            Color[] fl = { new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.55f, 0.75f), new Color(0.7f, 0.4f, 0.9f), Color.white };
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                if (Mathf.Abs(Mathf.Cos(a) * 11.6f) < 6f || Mathf.Abs(Mathf.Sin(a) * 11.6f) < 6f) continue;
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * 11.6f, 0.25f, Mathf.Sin(a) * 11.6f), Vector3.one * 0.55f, i % 3 == 0 ? new Color(0.2f, 0.55f, 0.2f) : fl[i % fl.Length], false, 0.1f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                var bp = new Vector3(Mathf.Cos(a) * 14.4f, 0, Mathf.Sin(a) * 14.4f);
                var b = new GameObject("Bench").transform;
                b.SetParent(root, false); b.position = bp;
                b.rotation = Quaternion.LookRotation(new Vector3(-bp.x, 0, -bp.z));
                var wood = new Color(0.5f, 0.32f, 0.16f);
                Prim.Box(b, new Vector3(0, 0.5f, 0), new Vector3(2f, 0.15f, 0.6f), wood, true, 0.3f);
                Prim.Box(b, new Vector3(0, 0.85f, -0.28f), new Vector3(2f, 0.5f, 0.1f), wood, false, 0.3f);
                Prim.Box(b, new Vector3(-0.8f, 0.25f, 0), new Vector3(0.1f, 0.5f, 0.5f), new Color(0.2f, 0.2f, 0.2f), false);
                Prim.Box(b, new Vector3(0.8f, 0.25f, 0), new Vector3(0.1f, 0.5f, 0.5f), new Color(0.2f, 0.2f, 0.2f), false);
            }

            // four market stalls with vendors around the plaza
            string[] names = { "FRUITS", "SPICES", "SWEETS", "CHAI" };
            Color[] awn = { new Color(0.85f, 0.2f, 0.2f), new Color(0.95f, 0.6f, 0.1f), new Color(0.9f, 0.3f, 0.6f), new Color(0.2f, 0.55f, 0.8f) };
            Vector2[] sp = { new Vector2(13f, 13f), new Vector2(-13f, 13f), new Vector2(-13f, -13f), new Vector2(13f, -13f) };
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector3(sp[i].x, 0, sp[i].y);
                var g = new GameObject("Stall " + names[i]).transform;
                g.SetParent(root, false); g.position = pos;
                g.rotation = Quaternion.LookRotation(new Vector3(-pos.x, 0, -pos.z));   // local +Z faces the plaza
                var post = new Color(0.45f, 0.3f, 0.15f);
                foreach (float x in new[] { -1.3f, 1.3f })
                    foreach (float z in new[] { -0.9f, 1.0f })
                        Prim.Box(g, new Vector3(x, 1.1f, z), new Vector3(0.1f, 2.2f, 0.1f), post, false);
                for (int k = 0; k < 6; k++)
                    Prim.Box(g, new Vector3(-1.25f + k * 0.5f, 2.3f, 0.05f), new Vector3(0.5f, 0.08f, 2.4f), k % 2 == 0 ? awn[i] : Color.white, false, 0.2f);
                Prim.Box(g, new Vector3(0, 0.45f, 0.55f), new Vector3(2.6f, 0.9f, 0.9f), new Color(0.55f, 0.38f, 0.2f), true, 0.3f);
                for (int k = 0; k < 8; k++)
                    Prim.Make(PrimitiveType.Sphere, g, new Vector3(-1.0f + (k % 4) * 0.65f, 1.0f, 0.4f + (k / 4) * 0.35f), Vector3.one * 0.28f, fl[(k + i) % fl.Length], false, 0.7f);
                Prim.Label(g, names[i], new Vector3(0, 2.7f, 1.1f), 0.5f, Color.white, 180f);
                Stalls.Add(new Stall { pos = g.TransformPoint(new Vector3(0, 0, -0.5f)), yaw = g.eulerAngles.y });
            }
        }

        static void Flowers()
        {
            Color[] fl = { new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.55f, 0.75f), new Color(0.7f, 0.4f, 0.9f), Color.white, new Color(1f, 0.6f, 0.2f) };
            int placed = 0;
            for (int i = 0; i < 400 && placed < 70; i++)
            {
                float x = R(-Bound + 8, Bound - 8), z = R(-Bound + 8, Bound - 8);
                if (IsBlocked(x, z, 4)) continue;
                for (int k = 0; k < 3; k++)
                    Prim.Make(PrimitiveType.Sphere, root, new Vector3(x + R(-0.6f, 0.6f), 0.2f, z + R(-0.6f, 0.6f)), Vector3.one * R(0.25f, 0.4f), fl[rng.Next(fl.Length)], false, 0.1f);
                placed++;
            }
            // lawn colour variation
            for (int i = 0; i < 30; i++)
            {
                float x = R(-Bound, Bound), z = R(-Bound, Bound);
                if (IsBlocked(x, z, 6)) continue;
                var g = Prim.Box(root, new Vector3(x, 0.012f, z), new Vector3(R(10, 26), 0.02f, R(10, 26)), new Color(R(0.26f, 0.4f), R(0.5f, 0.66f), R(0.18f, 0.28f)), false, 0.02f);
                g.transform.rotation = Quaternion.Euler(0, R(0, 90), 0);
            }
        }

        static void Clouds()
        {
            for (int i = 0; i < 14; i++)
            {
                var c = new GameObject("Cloud").transform;
                c.SetParent(root, false);
                c.position = new Vector3(R(-230, 230), R(85, 120), R(-230, 230));
                for (int k = 0; k < 4; k++)
                    Prim.Make(PrimitiveType.Sphere, c, new Vector3(R(-9, 9), R(-1, 2), R(-4, 4)), new Vector3(R(10, 18), R(4, 7), R(8, 12)), Color.white, false, 0f);
                c.gameObject.AddComponent<CloudDrift>().speed = R(1.5f, 3.5f);
            }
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
            Prim.Box(root, new Vector3(0, 0.8f, 0), new Vector3(2.6f, 1.6f, 2.6f), new Color(0.85f, 0.85f, 0.85f), true, 0.5f);
            Prim.Make(PrimitiveType.Capsule, root, new Vector3(0, 2.8f, 0), new Vector3(1.2f, 1.2f, 1.2f), gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0, 4.3f, 0), Vector3.one * 1.0f, gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0, 4.3f, -0.1f), new Vector3(1.5f, 1.5f, 0.9f), new Color(0.85f, 0.6f, 0.15f), false, 0.9f, 1f);
            Prim.Label(root, "SHERU BHAI CITY", new Vector3(0, 5.8f, 0), 1.2f, new Color(1f, 0.85f, 0.2f)).AddComponent<Billboard>();
            Block(Vector3.zero, 30, 30, 0);
        }

        // ------------------------------------------------------------------ building helpers
        /// <summary>A walk-in building: floor, four walls with a doorway in the front wall, and a roof. Front is -Z or +Z.</summary>
        static void Hollow(Vector3 c, float w, float d, float h, float doorW, float doorH, bool frontNegZ, Color wall, Color floorCol, Color roof, float t = 0.6f)
        {
            float fs = frontNegZ ? -1f : 1f;
            Prim.Box(root, c + new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), floorCol, true, 0.6f);
            Prim.Box(root, c + new Vector3(0, h / 2, -fs * (d / 2 + t / 2)), new Vector3(w + 2 * t, h, t), wall, true, 0.3f);
            for (int s = -1; s <= 1; s += 2)
                Prim.Box(root, c + new Vector3(s * (w / 2 + t / 2), h / 2, 0), new Vector3(t, h, d + 2 * t), wall, true, 0.3f);
            float seg = (w - doorW) / 2f;
            for (int s = -1; s <= 1; s += 2)
                Prim.Box(root, c + new Vector3(s * (doorW / 2 + seg / 2), h / 2, fs * (d / 2 + t / 2)), new Vector3(seg, h, t), wall, true, 0.3f);
            Prim.Box(root, c + new Vector3(0, doorH + (h - doorH) / 2, fs * (d / 2 + t / 2)), new Vector3(doorW, h - doorH, t), wall, true, 0.3f);
            Prim.Box(root, c + new Vector3(0, h + 0.3f, 0), new Vector3(w + 2 * t + 0.6f, 0.6f, d + 2 * t + 0.6f), roof, true, 0.4f);
        }

        static void PointLight(Vector3 p, Color col, float range, float intensity)
        {
            var g = new GameObject("InteriorLight");
            g.transform.SetParent(root, false);
            g.transform.position = p;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        /// <summary>Invisible collider so furniture is solid without extra meshes.</summary>
        static void Collide(Vector3 pos, Vector3 size)
        {
            var g = new GameObject("Solid");
            g.transform.SetParent(root, false);
            g.transform.position = pos;
            g.AddComponent<BoxCollider>().size = size;
        }

        static GameObject Deco(Vector3 pos, Vector3 size, Color col, float smooth = 0.3f, float metal = 0f)
        {
            return Prim.Box(root, pos, size, col, false, smooth, metal);
        }

        static void Rack(Vector3 p, int seed)
        {
            Color[] cols = { new Color(0.85f, 0.2f, 0.25f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.75f, 0.15f), new Color(0.3f, 0.7f, 0.4f), new Color(0.7f, 0.3f, 0.75f), new Color(0.95f, 0.95f, 0.95f) };
            Deco(p + new Vector3(0, 1.75f, 0), new Vector3(3.2f, 0.08f, 0.1f), new Color(0.7f, 0.7f, 0.75f), 0.9f, 1f);
            Deco(p + new Vector3(-1.55f, 0.88f, 0), new Vector3(0.08f, 1.76f, 0.08f), new Color(0.7f, 0.7f, 0.75f), 0.9f, 1f);
            Deco(p + new Vector3(1.55f, 0.88f, 0), new Vector3(0.08f, 1.76f, 0.08f), new Color(0.7f, 0.7f, 0.75f), 0.9f, 1f);
            for (int i = 0; i < 6; i++)
                Deco(p + new Vector3(-1.25f + i * 0.5f, 1.15f, 0), new Vector3(0.38f, 1.1f, 0.12f), cols[(i + seed) % cols.Length], 0.2f);
            Collide(p + new Vector3(0, 0.9f, 0), new Vector3(3.2f, 1.8f, 0.5f));
        }

        static void Mannequin(Vector3 p, Outfit o)
        {
            Deco(p + new Vector3(0, 0.03f, 0), new Vector3(0.7f, 0.06f, 0.7f), new Color(0.3f, 0.3f, 0.33f));
            Prim.Make(PrimitiveType.Capsule, root, p + new Vector3(0, 0.62f, 0), new Vector3(0.3f, 0.45f, 0.3f), o.pants, false, 0.3f);
            Prim.Make(PrimitiveType.Cube, root, p + new Vector3(0, 1.3f, 0), new Vector3(0.52f, 0.62f, 0.28f), o.jacket, false, 0.3f);
            Prim.Make(PrimitiveType.Sphere, root, p + new Vector3(0, 1.78f, 0), Vector3.one * 0.26f, new Color(0.9f, 0.85f, 0.78f), false, 0.4f);
            Prim.Make(PrimitiveType.Cube, root, p + new Vector3(0, 1.45f, 0.15f), new Vector3(0.1f, 0.4f, 0.03f), o.accent, false, 0.4f);
            Collide(p + new Vector3(0, 0.95f, 0), new Vector3(0.6f, 1.9f, 0.5f));
        }

        // ------------------------------------------------------------------ Sheru's mansion (walk-in, bed to sleep in)
        static void MansionBuilding()
        {
            var c = Mansion;
            var white = new Color(0.97f, 0.96f, 0.92f);
            var gold = new Color(1f, 0.8f, 0.2f);
            Hollow(c, 20, 12, 8, 3.6f, 4.2f, false, white, new Color(0.45f, 0.3f, 0.18f), gold);
            Deco(c + new Vector3(0, 9.5f, 0), new Vector3(8, 2, 8), white, 0.4f);
            Deco(c + new Vector3(0, 10.6f, 0), new Vector3(9, 0.4f, 9), gold, 0.9f, 1f);
            for (int i = -2; i <= 2; i++)
                if (i != 0) Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(i * 3.6f, 3.5f, 7.5f), new Vector3(0.9f, 3.5f, 0.9f), Color.white, true, 0.6f);
            Deco(c + new Vector3(0, 7.2f, 7.6f), new Vector3(16, 0.5f, 3.2f), gold, 0.9f, 1f);
            for (int i = -3; i <= 3; i++)
                if (i != 0) Deco(c + new Vector3(i * 2.6f, 5.3f, 6.35f), new Vector3(1.4f, 1.6f, 0.15f), new Color(0.5f, 0.75f, 0.95f), 1f);
            // door frame and steps
            Deco(c + new Vector3(0, 4.3f, 6.35f), new Vector3(4f, 0.25f, 0.4f), gold, 0.9f, 1f);
            for (int s = -1; s <= 1; s += 2) Deco(c + new Vector3(s * 1.9f, 2.1f, 6.35f), new Vector3(0.25f, 4.2f, 0.4f), gold, 0.9f, 1f);
            Deco(c + new Vector3(0, 0.15f, 7.4f), new Vector3(6, 0.3f, 2f), new Color(0.85f, 0.83f, 0.8f), 0.4f);
            Deco(c + new Vector3(0, 0.04f, 13f), new Vector3(4, 0.04f, 12), new Color(0.75f, 0.72f, 0.66f), 0.2f);
            Prim.Label(root, "SHERU BHAI'S MANSION", c + new Vector3(0, 6.2f, 9.3f), 0.9f, gold, 180f);
            Block(c, 24, 18, 3);

            // golden gate posts
            for (int i = -1; i <= 1; i += 2)
                Prim.Box(root, c + new Vector3(i * 6f, 1.2f, 14f), new Vector3(1, 2.4f, 1), gold, true, 0.9f, 1f);

            // ---- interior ----
            Deco(c + new Vector3(0, 0.11f, 1.5f), new Vector3(3f, 0.02f, 9f), new Color(0.6f, 0.08f, 0.1f), 0.1f);          // red carpet
            // king bed against the back wall
            var wood = new Color(0.35f, 0.2f, 0.1f);
            Prim.Box(root, c + new Vector3(0, 0.3f, -3.2f), new Vector3(4f, 0.6f, 4.6f), wood, true, 0.4f);
            Deco(c + new Vector3(0, 0.78f, -3.2f), new Vector3(3.7f, 0.36f, 4.3f), Color.white, 0.2f);
            Deco(c + new Vector3(0, 1.0f, -2.3f), new Vector3(3.7f, 0.14f, 2.7f), new Color(0.7f, 0.1f, 0.2f), 0.2f);
            Deco(c + new Vector3(-0.9f, 1.04f, -4.8f), new Vector3(1.3f, 0.28f, 0.8f), new Color(1f, 0.85f, 0.85f), 0.2f);
            Deco(c + new Vector3(0.9f, 1.04f, -4.8f), new Vector3(1.3f, 0.28f, 0.8f), new Color(1f, 0.85f, 0.85f), 0.2f);
            Deco(c + new Vector3(0, 1.3f, -5.55f), new Vector3(4.2f, 2f, 0.3f), wood, 0.5f);
            Prim.Label(root, "BED - SLEEP & SAVE", c + new Vector3(0, 4.3f, -5.6f), 0.6f, gold);
            BedPos = c + new Vector3(0, 1.05f, -3.4f);
            // sofa, armchairs, coffee table (left)
            var blue = new Color(0.15f, 0.25f, 0.55f);
            Prim.Box(root, c + new Vector3(-8.3f, 0.3f, 0f), new Vector3(1.2f, 0.6f, 3.4f), blue, true, 0.3f);
            Deco(c + new Vector3(-8.85f, 0.85f, 0f), new Vector3(0.3f, 1f, 3.4f), blue, 0.3f);
            Prim.Box(root, c + new Vector3(-5.8f, 0.22f, 0f), new Vector3(0.9f, 0.45f, 1.7f), new Color(0.4f, 0.25f, 0.12f), true, 0.6f);
            Prim.Box(root, c + new Vector3(-6.2f, 0.3f, 3.0f), new Vector3(1.2f, 0.6f, 1.2f), blue, true, 0.3f);
            Prim.Box(root, c + new Vector3(-6.2f, 0.3f, -3.0f), new Vector3(1.2f, 0.6f, 1.2f), blue, true, 0.3f);
            // dining table and chairs (right)
            Prim.Box(root, c + new Vector3(6.5f, 0.5f, 1.5f), new Vector3(1.8f, 1f, 4f), new Color(0.4f, 0.25f, 0.12f), true, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.3f + (i % 2) * 2.4f; float x = i < 2 ? 5.0f : 8.0f;
                Prim.Box(root, c + new Vector3(x, 0.3f, z), new Vector3(0.7f, 0.6f, 0.7f), new Color(0.55f, 0.3f, 0.15f), true, 0.4f);
            }
            for (int i = 0; i < 4; i++) Deco(c + new Vector3(6.5f + (i % 2 - 0.5f) * 0.8f, 1.1f, 0.4f + i * 0.8f), new Vector3(0.28f, 0.2f, 0.28f), new Color(1f, 0.3f, 0.2f), 0.9f);
            // chandelier
            Deco(c + new Vector3(0, 7.2f, 0.5f), new Vector3(0.06f, 1.6f, 0.06f), gold, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(0, 6.3f, 0.5f), Vector3.one * 0.9f, gold, false, 0.95f, 1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(Mathf.Cos(a) * 0.9f, 6.1f, 0.5f + Mathf.Sin(a) * 0.9f), Vector3.one * 0.22f, new Color(1f, 0.97f, 0.8f), false, 1f);
            }
            PointLight(c + new Vector3(0, 5.8f, 0.5f), new Color(1f, 0.92f, 0.75f), 18f, 2.4f);
            PointLight(c + new Vector3(0, 3f, -3.5f), new Color(1f, 0.8f, 0.6f), 9f, 1.2f);
            // paintings and golden lion statues
            Color[] art = { new Color(0.9f, 0.5f, 0.2f), new Color(0.3f, 0.6f, 0.8f), new Color(0.6f, 0.8f, 0.4f), new Color(0.85f, 0.3f, 0.4f) };
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * 6.3f;
                Deco(c + new Vector3(x, 4.5f, -5.8f), new Vector3(2.4f, 1.7f, 0.1f), gold, 0.9f, 1f);
                Deco(c + new Vector3(x, 4.5f, -5.74f), new Vector3(2.1f, 1.4f, 0.06f), art[i], 0.3f);
                Deco(c + new Vector3(-9.8f, 4.5f, i == 0 ? -2.5f : 2.5f), new Vector3(0.1f, 1.7f, 2.4f), gold, 0.9f, 1f);
                Deco(c + new Vector3(-9.74f, 4.5f, i == 0 ? -2.5f : 2.5f), new Vector3(0.06f, 1.4f, 2.1f), art[i + 2], 0.3f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var sp = c + new Vector3(s * 3.4f, 0, 4.8f);
                Prim.Box(root, sp + Vector3.up * 0.5f, new Vector3(0.9f, 1f, 0.9f), new Color(0.85f, 0.85f, 0.85f), true, 0.5f);
                Prim.Make(PrimitiveType.Capsule, root, sp + Vector3.up * 1.6f, new Vector3(0.5f, 0.55f, 0.5f), gold, false, 0.9f, 1f);
                Prim.Make(PrimitiveType.Sphere, root, sp + Vector3.up * 2.35f, Vector3.one * 0.45f, gold, false, 0.9f, 1f);
            }

            Zones.Add(new Zone { pos = c + new Vector3(0, 0, -0.2f), radius = 3.8f, prompt = "SLEEP", action = GameManager.Rest });
        }

        // ------------------------------------------------------------------ Sheru's private garage (next to the mansion)
        /// <summary>Parking bay i inside the private garage: two rows of 8 (front row first, nearest the door).</summary>
        public static Vector3 HomeSlot(int i)
        {
            int row = i / 8, col = i % 8;
            float x = -12.6f + col * 3.6f;
            float z = row == 0 ? 3.2f : -3.2f;
            return HomeGaragePos + new Vector3(x, 0, z);
        }

        static void HomeGarage()
        {
            var c = HomeGaragePos;
            var wall = new Color(0.96f, 0.93f, 0.85f);
            var gold = new Color(1f, 0.8f, 0.2f);
            Hollow(c, 30, 14, 5.5f, 9f, 4.5f, false, wall, new Color(0.5f, 0.5f, 0.54f), new Color(0.55f, 0.15f, 0.12f));
            Deco(c + new Vector3(0, 0.04f, 14f), new Vector3(12f, 0.06f, 18f), new Color(0.35f, 0.35f, 0.38f), 0.1f);          // driveway to the road
            Deco(c + new Vector3(0, 4.7f, 7.4f), new Vector3(10f, 0.3f, 0.3f), gold, 0.9f, 1f);                                  // gold door trim
            Prim.Label(root, "SHERU'S PRIVATE GARAGE", c + new Vector3(0, 5.1f, 7.95f), 0.55f, gold, 180f);
            Prim.Label(root, "YOUR CARS PARK HERE", c + new Vector3(0, 3.2f, -6.6f), 0.5f, gold);
            // gold bay lines
            for (int row = 0; row < 2; row++)
                for (int col = 0; col <= 8; col++)
                    Deco(c + new Vector3(-14.4f + col * 3.6f, 0.11f, row == 0 ? 3.2f : -3.2f), new Vector3(0.1f, 0.02f, 5.8f), gold, 0.5f, 0.5f);
            for (int i = -2; i <= 2; i++) PointLight(c + new Vector3(i * 6f, 4.8f, 0), new Color(1f, 0.95f, 0.85f), 12f, 2.0f);
            Block(c, 34, 18, 4);
            Block(c + new Vector3(0, 0, 14f), 14, 18, 1);

            foreach (var def in VehicleDefs.Home)
                HomeVehicles[def.kind] = VehicleBuilder.Spawn(def, HomeSlot(def.kind == VehicleKind.Limo ? 4 : 5) + new Vector3(0, 0.3f, 0), 0f);
        }

        // ------------------------------------------------------------------ Sheru's rare collection showroom
        static void ShowroomBuilding()
        {
            var c = Showroom;
            var navy = new Color(0.07f, 0.08f, 0.17f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var ice = new Color(0.75f, 0.95f, 1f);
            Hollow(c, 26, 16, 8, 9f, 5f, false, navy, new Color(0.04f, 0.04f, 0.07f), gold);

            // facade: gold door frame, glowing sign, glowing roof edge, diamonds on top
            Deco(c + new Vector3(0, 5.2f, 8.75f), new Vector3(10f, 0.3f, 0.3f), gold, 0.9f, 1f);
            foreach (float s in new[] { -4.65f, 4.65f }) Deco(c + new Vector3(s, 2.6f, 8.75f), new Vector3(0.3f, 5.2f, 0.3f), gold, 0.9f, 1f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 8.1f, 8.8f), new Vector3(27f, 0.16f, 0.12f), gold, 2.4f);
            Prim.Label(root, "SHERU'S RARE COLLECTION", c + new Vector3(0, 6.6f, 8.95f), 0.95f, gold, 180f);
            Prim.Label(root, "GOLD  *  DIAMOND  *  PLATINUM", c + new Vector3(0, 6.0f, 8.95f), 0.4f, Color.white, 180f);
            Gems.Diamond(root, c + new Vector3(0, 10.2f, 8f), 2.2f, ice, true);
            Gems.Diamond(root, c + new Vector3(-8f, 9.4f, 8f), 1.1f, new Color(1f, 0.5f, 0.8f), true);
            Gems.Diamond(root, c + new Vector3(8f, 9.4f, 8f), 1.1f, new Color(0.5f, 1f, 0.8f), true);
            // glowing windows either side of the door
            foreach (float s in new[] { -8.7f, 8.7f })
            {
                Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(s, 3.0f, 8.68f), new Vector3(4.6f, 3.4f, 0.05f), new Color(0.6f, 0.8f, 1f), 0.9f);
                Deco(c + new Vector3(s, 4.8f, 8.72f), new Vector3(4.9f, 0.14f, 0.1f), gold, 0.9f, 1f);
                Deco(c + new Vector3(s, 1.2f, 8.72f), new Vector3(4.9f, 0.14f, 0.1f), gold, 0.9f, 1f);
            }

            // approach: paved path with glowing gold edges, from the main road round the mansion to the door
            var stone = new Color(0.72f, 0.68f, 0.6f);
            Deco(new Vector3(35f, 0.045f, -35.5f), new Vector3(4f, 0.06f, 61f), stone, 0.2f);
            Deco(new Vector3(27.25f, 0.046f, -65.5f), new Vector3(19.5f, 0.06f, 4f), stone, 0.2f);
            Deco(c + new Vector3(0, 0.047f, 12f), new Vector3(11f, 0.06f, 8f), stone, 0.2f);
            foreach (float s in new[] { 33.1f, 36.9f }) Prim.Glow(PrimitiveType.Cube, root, new Vector3(s, 0.07f, -35.5f), new Vector3(0.12f, 0.04f, 61f), gold, 1.5f);
            Prim.Label(root, "RARE CARS  >", new Vector3(35f, 2.2f, -8f), 0.7f, gold, 90f);

            // inside: dark mirror floor, mirror wall with gold glow strips, red carpet, chandelier
            Deco(c + new Vector3(0, 0.11f, 4.5f), new Vector3(5f, 0.02f, 7f), new Color(0.65f, 0.05f, 0.15f), 0.1f);
            Deco(c + new Vector3(0, 3.5f, -7.7f), new Vector3(25f, 6f, 0.2f), new Color(0.1f, 0.12f, 0.28f), 1f, 0.9f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 6.7f, -7.55f), new Vector3(25f, 0.12f, 0.1f), gold, 2.2f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 0.4f, -7.55f), new Vector3(25f, 0.1f, 0.1f), gold, 2.2f);
            Gems.Diamond(root, c + new Vector3(0, 6.2f, 0f), 1.4f, ice, true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Gems.Diamond(root, c + new Vector3(Mathf.Cos(a) * 2.2f, 6.5f, Mathf.Sin(a) * 2.2f), 0.4f, ice, true);
            }
            Prim.Glow(PrimitiveType.Cylinder, root, c + new Vector3(0, 7.2f, 0), new Vector3(5.2f, 0.05f, 5.2f), gold, 1.6f);
            PointLight(c + new Vector3(0, 6.5f, 0), new Color(1f, 0.95f, 0.85f), 18f, 2.2f);
            PointLight(c + new Vector3(-8f, 5f, -2f), new Color(0.8f, 0.7f, 1f), 12f, 1.8f);
            PointLight(c + new Vector3(8f, 5f, -2f), new Color(1f, 0.8f, 0.5f), 12f, 1.8f);

            // the five rare cars on glowing turntables, with price tags
            Color[] glows = { new Color(0.6f, 0.2f, 1f), new Color(1f, 0.6f, 0.1f), new Color(0.1f, 1f, 0.5f), new Color(0.3f, 0.9f, 1f), new Color(0.9f, 0.95f, 1f) };
            for (int i = 0; i < VehicleDefs.Rare.Length; i++)
            {
                var def = VehicleDefs.Rare[i];
                float x = (i - 2) * 5.0f;
                var pc = c + new Vector3(x, 0, -1.2f);
                Prim.Glow(PrimitiveType.Cylinder, root, pc + new Vector3(0, 0.12f, 0), new Vector3(5.2f, 0.04f, 5.2f), glows[i], 1.8f);
                Prim.Make(PrimitiveType.Cylinder, root, pc + new Vector3(0, 0.15f, 0), new Vector3(4.8f, 0.04f, 4.8f), new Color(0.05f, 0.05f, 0.08f), false, 1f, 0.8f);
                var v = VehicleBuilder.Spawn(def, pc + new Vector3(0, 0.3f, 0), 0f);
                ShowroomVehicles[def.kind] = v;
                Prim.Label(root, def.name + "\n" + def.price.ToString("N0") + " coins", pc + new Vector3(0, 3.0f, 3.3f), 0.42f, gold).AddComponent<Billboard>();
            }

            // collection desk (opens the buy menu)
            Prim.Box(root, c + new Vector3(-10.4f, 0.6f, 6.8f), new Vector3(3.2f, 1.2f, 1.2f), new Color(0.1f, 0.1f, 0.2f), true, 0.8f, 0.5f);
            Deco(c + new Vector3(-10.4f, 1.24f, 6.8f), new Vector3(3.3f, 0.08f, 1.3f), gold, 0.9f, 1f);
            Gems.Diamond(root, c + new Vector3(-10.4f, 1.7f, 6.8f), 0.45f, ice, true);
            Prim.Label(root, "BUY RARE CARS", c + new Vector3(-10.4f, 2.7f, 6.8f), 0.5f, Color.yellow).AddComponent<Billboard>();
            Zones.Add(new Zone { pos = c + new Vector3(-10.4f, 0, 5.6f), radius = 3.4f, prompt = "RARE CARS", action = () => MenuUI.OpenCollection() });
            Block(c, 28, 20, 5);
            blocked.Add(new Rect(31f, -70f, 8f, 66f));   // keep houses and trees off the path
        }

        // ------------------------------------------------------------------ extra shine for the whole village
        static void Richness()
        {
            var gold = new Color(1f, 0.8f, 0.2f);
            var ice = new Color(0.75f, 0.95f, 1f);
            var warm = new Color(1f, 0.9f, 0.6f);

            // plaza: glowing gold ring, spinning crown diamond over the statue, obelisks with gems, warm light
            Prim.Glow(PrimitiveType.Cylinder, root, new Vector3(0, 0.07f, 0), new Vector3(23.6f, 0.03f, 23.6f), gold, 1.4f);
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0, 0.08f, 0), new Vector3(22.6f, 0.03f, 22.6f), new Color(0.72f, 0.66f, 0.55f), false, 0.3f);
            Gems.Diamond(root, new Vector3(0, 7.6f, 0), 1.6f, ice, true);
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + i * 45f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 8.5f, 0, Mathf.Sin(a) * 8.5f);
                Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 1.2f, new Vector3(0.45f, 1.2f, 0.45f), gold, false, 0.9f, 1f);
                Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 2.55f, Vector3.one * 0.4f, warm, 2f);
                Gems.Diamond(root, p + Vector3.up * 3.2f, 0.5f, i % 2 == 0 ? ice : new Color(1f, 0.6f, 0.85f), true);
            }
            PointLight(new Vector3(0, 8f, 0), warm, 30f, 2.2f);

            // Sheru Mall: glowing windows with gold frames, neon roof edge, red carpet, gold pillars with orbs, diamond crown
            var m = Mall;
            var pink = new Color(1f, 0.35f, 0.7f);
            foreach (int sgn in new[] { -1, 1 })
                for (int j = 0; j < 2; j++)
                {
                    float y = 2.2f + j * 4f;
                    Prim.Glow(PrimitiveType.Cube, root, m + new Vector3(sgn * 7.5f, y, -8.72f), new Vector3(3.0f, 2.3f, 0.05f), new Color(0.65f, 0.88f, 1f), 0.9f);
                    Prim.Glow(PrimitiveType.Cube, root, m + new Vector3(sgn * 11.5f, y, -8.72f), new Vector3(2.0f, 2.3f, 0.05f), new Color(0.65f, 0.88f, 1f), 0.9f);
                    foreach (float cx in new[] { 7.5f, 11.5f })
                    {
                        float w = cx > 9 ? 2.3f : 3.3f;
                        Deco(m + new Vector3(sgn * cx, y + 1.25f, -8.75f), new Vector3(w, 0.12f, 0.1f), gold, 0.9f, 1f);
                        Deco(m + new Vector3(sgn * cx, y - 1.25f, -8.75f), new Vector3(w, 0.12f, 0.1f), gold, 0.9f, 1f);
                    }
                }
            Prim.Glow(PrimitiveType.Cube, root, m + new Vector3(0, 10.5f, -8.9f), new Vector3(29f, 0.16f, 0.12f), pink, 2.6f);
            Prim.Glow(PrimitiveType.Cube, root, m + new Vector3(0, 9.4f, -8.9f), new Vector3(24f, 0.1f, 0.1f), new Color(1f, 0.9f, 0.4f), 2.2f);
            Gems.Diamond(root, m + new Vector3(0, 13f, -8.6f), 2.8f, new Color(1f, 0.8f, 0.95f), true);
            Gems.Diamond(root, m + new Vector3(-9f, 12f, -8.6f), 1.2f, ice, true);
            Gems.Diamond(root, m + new Vector3(9f, 12f, -8.6f), 1.2f, ice, true);
            Deco(m + new Vector3(0, 0.07f, -14f), new Vector3(5f, 0.02f, 12f), new Color(0.75f, 0.05f, 0.2f), 0.1f);
            foreach (float sx in new[] { -4.6f, 4.6f })
            {
                Prim.Make(PrimitiveType.Cylinder, root, m + new Vector3(sx, 2.6f, -9.4f), new Vector3(0.7f, 2.6f, 0.7f), gold, false, 0.9f, 1f);
                Prim.Glow(PrimitiveType.Sphere, root, m + new Vector3(sx, 5.5f, -9.4f), Vector3.one * 0.7f, warm, 2.2f);
                Gems.Diamond(root, m + new Vector3(sx, 6.6f, -9.4f), 0.7f, ice, true);
            }
            PointLight(m + new Vector3(0, 4f, -13f), new Color(1f, 0.85f, 0.9f), 20f, 2f);

            // Mansion: gold glow on the portico, windows that light up, diamonds on gateposts and tower, garden lights
            var c = Mansion;
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 7.0f, 9.25f), new Vector3(16f, 0.12f, 0.12f), gold, 2.4f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 8.3f, 6.7f), new Vector3(21.2f, 0.12f, 0.12f), gold, 2.4f);
            Gems.Diamond(root, c + new Vector3(0, 12.6f, 0), 2.2f, ice, true);
            for (int i = -3; i <= 3; i++)
                if (i != 0)
                {
                    Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(i * 2.6f, 5.3f, 6.66f), new Vector3(1.3f, 1.5f, 0.05f), warm, 1.1f);
                    Deco(c + new Vector3(i * 2.6f, 6.1f, 6.7f), new Vector3(1.5f, 0.1f, 0.08f), gold, 0.9f, 1f);
                    Deco(c + new Vector3(i * 2.6f, 4.5f, 6.7f), new Vector3(1.5f, 0.1f, 0.08f), gold, 0.9f, 1f);
                }
            foreach (float gx in new[] { -6f, 6f })
            {
                Prim.Glow(PrimitiveType.Sphere, root, c + new Vector3(gx, 2.8f, 14f), Vector3.one * 0.6f, warm, 2f);
                Gems.Diamond(root, c + new Vector3(gx, 3.8f, 14f), 0.8f, ice, true);
            }
            for (int i = 0; i < 6; i++)
                foreach (float sx in new[] { -2.7f, 2.7f })
                {
                    var bp = c + new Vector3(sx, 0, 10f + i * 2.4f);
                    Prim.Make(PrimitiveType.Cylinder, root, bp + Vector3.up * 0.4f, new Vector3(0.15f, 0.4f, 0.15f), gold, false, 0.9f, 1f);
                    Prim.Glow(PrimitiveType.Sphere, root, bp + Vector3.up * 0.95f, Vector3.one * 0.3f, warm, 2f);
                }
            // hall chandelier
            Gems.Diamond(root, c + new Vector3(0, 6.6f, 0.5f), 1.0f, ice, true);
            Prim.Glow(PrimitiveType.Cylinder, root, c + new Vector3(0, 7.2f, 0.5f), new Vector3(3f, 0.05f, 3f), gold, 1.6f);

            // Sheru Garage (public): glowing sign bar and diamond
            var g = Garage;
            Prim.Glow(PrimitiveType.Cube, root, g + new Vector3(0, 7.2f, -7.55f), new Vector3(23.2f, 0.14f, 0.1f), gold, 2.4f);
            Gems.Diamond(root, g + new Vector3(0, 10.2f, -7.4f), 1.8f, ice, true);

            // private garage: glow above the door
            var h = HomeGaragePos;
            Prim.Glow(PrimitiveType.Cube, root, h + new Vector3(0, 5.8f, 7.75f), new Vector3(10f, 0.12f, 0.1f), gold, 2.4f);
            Gems.Diamond(root, h + new Vector3(0, 7.6f, 7.0f), 1.2f, ice, true);
        }

        // ------------------------------------------------------------------ Sheru Mall (walk-in; the counter opens the shop)
        static void MallBuilding()
        {
            var c = Mall;
            var wall = new Color(0.9f, 0.55f, 0.75f);
            Hollow(c, 28, 16, 10, 8f, 5f, true, wall, new Color(0.93f, 0.92f, 0.9f), new Color(0.35f, 0.15f, 0.4f));
            // exterior dressing on the front wall (outer face is at z = -8.6)
            Deco(c + new Vector3(0, 5.3f, -10f), new Vector3(11, 0.3f, 3.2f), new Color(0.95f, 0.8f, 0.2f), 0.7f, 0.6f);        // awning
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 2; j++)
                {
                    Deco(c + new Vector3(s * 7.5f, 2.2f + j * 4f, -8.65f), new Vector3(3.2f, 2.5f, 0.2f), new Color(0.6f, 0.85f, 1f), 1f, 0.6f);
                    Deco(c + new Vector3(s * 11.5f, 2.2f + j * 4f, -8.65f), new Vector3(2.2f, 2.5f, 0.2f), new Color(0.6f, 0.85f, 1f), 1f, 0.6f);
                }
            Prim.Label(root, "SHERU MALL", c + new Vector3(0, 8.1f, -8.9f), 1.6f, Color.white);
            Prim.Label(root, "DRESSES  *  WEAPONS  *  MEDICINE", c + new Vector3(0, 6.6f, -8.9f), 0.45f, new Color(1f, 0.9f, 0.4f));
            Block(c, 30, 18, 4);
            // parking forecourt
            Deco(c + new Vector3(0, 0.03f, -16f), new Vector3(24, 0.06f, 14), new Color(0.35f, 0.35f, 0.38f), 0.1f);

            // ---- interior (x -14..14, z -8..8 around c) ----
            Deco(c + new Vector3(0, 0.11f, -1f), new Vector3(5f, 0.02f, 15f), new Color(0.75f, 0.1f, 0.3f), 0.1f);          // carpet runner
            for (int i = -1; i <= 1; i += 2) Deco(c + new Vector3(i * 8f, 0.11f, 0), new Vector3(0.3f, 0.02f, 15f), new Color(0.9f, 0.7f, 0.2f), 0.5f, 0.5f);

            // dress racks (left side) + mannequins along the carpet
            for (int i = 0; i < 3; i++) { Rack(c + new Vector3(-11f, 0, -4f + i * 4f), i); Rack(c + new Vector3(-6.5f, 0, -4f + i * 4f), i + 3); }
            for (int i = 0; i < Outfits.All.Length && i < 5; i++)
                Mannequin(c + new Vector3(i % 2 == 0 ? -3.6f : 3.6f, 0, -6f + (i / 2) * 4.5f), Outfits.All[i]);
            Prim.Label(root, "DRESSES", c + new Vector3(-13.3f, 5.5f, 0), 1.0f, new Color(1f, 0.9f, 0.4f), 270f);

            // weapons wall (right side)
            Deco(c + new Vector3(13.6f, 2.3f, 0), new Vector3(0.2f, 3.2f, 10f), new Color(0.2f, 0.14f, 0.1f), 0.4f);
            for (int i = 0; i < Weapons.Player.Length; i++)
            {
                var wd = Weapons.Player[i];
                float zz = -4.4f + (i / 3) * 2.3f;      // 4 columns x 3 rows on the wall
                float yy = 2.0f + (i % 3) * 0.95f;
                // real gun model lying on its side against the wall, barrel pointing along -Z
                var gunHolder = new GameObject("Display " + wd.name).transform;
                gunHolder.SetParent(root, false);
                gunHolder.position = c + new Vector3(13.1f, yy - 0.05f, zz - wd.gunLength * 0.75f);
                gunHolder.rotation = Quaternion.Euler(-90f, 0f, 0f);
                gunHolder.localScale = Vector3.one * 1.5f;
                GunBuilder.Build(gunHolder, wd);
                Deco(c + new Vector3(13.4f, yy - 0.18f, zz), new Vector3(0.06f, 0.05f, 0.5f + wd.gunLength * 1.4f), new Color(0.12f, 0.1f, 0.1f), 0.5f);   // shelf
            }
            Prim.Box(root, c + new Vector3(12.2f, 0.55f, 0), new Vector3(1.2f, 1.1f, 10f), new Color(0.12f, 0.12f, 0.16f), true, 0.9f, 0.4f);
            Prim.Label(root, "WEAPONS", c + new Vector3(13.3f, 5.5f, 0), 1.0f, new Color(1f, 0.5f, 0.4f), 90f);

            // counter, till and the medicine shelf behind it
            Prim.Box(root, c + new Vector3(0, 0.6f, 4.5f), new Vector3(7f, 1.2f, 1.4f), new Color(0.2f, 0.2f, 0.28f), true, 0.5f);
            Deco(c + new Vector3(0, 1.24f, 4.5f), new Vector3(7.2f, 0.08f, 1.5f), new Color(1f, 0.8f, 0.2f), 0.9f, 1f);
            Deco(c + new Vector3(2f, 1.5f, 4.4f), new Vector3(0.55f, 0.4f, 0.4f), new Color(0.1f, 0.1f, 0.12f), 0.6f);
            for (int row = 0; row < 3; row++)
            {
                Deco(c + new Vector3(0, 2f + row * 1.1f, 7.6f), new Vector3(10f, 0.1f, 0.6f), new Color(0.85f, 0.85f, 0.88f), 0.5f);
                for (int i = 0; i < 12; i++)
                    Deco(c + new Vector3(-4.8f + i * 0.87f, 2.3f + row * 1.1f, 7.6f), new Vector3(0.4f, 0.45f, 0.35f), i % 2 == 0 ? new Color(0.9f, 0.15f, 0.15f) : Color.white, 0.3f);
            }
            Prim.Label(root, "MEDICINE", c + new Vector3(0, 6.1f, 7.6f), 0.8f, new Color(1f, 0.4f, 0.4f));
            Prim.Label(root, "SHERU MALL", c + new Vector3(0, 8.2f, 7.6f), 1.3f, Color.white);
            Prim.Label(root, "SHOP HERE", c + new Vector3(0, 2.4f, 4.5f), 0.5f, Color.yellow).AddComponent<Billboard>();
            ShopkeeperPos = c + new Vector3(0, 0, 6.0f);

            // plants by the door
            for (int s = -1; s <= 1; s += 2)
            {
                var pp = c + new Vector3(s * 6f, 0, -7f);
                Prim.Make(PrimitiveType.Cylinder, root, pp + Vector3.up * 0.3f, new Vector3(0.8f, 0.3f, 0.8f), new Color(0.7f, 0.35f, 0.2f), false, 0.3f);
                Prim.Make(PrimitiveType.Sphere, root, pp + Vector3.up * 1.2f, new Vector3(1.3f, 1.3f, 1.3f), new Color(0.15f, 0.55f, 0.2f), false, 0.1f);
                Collide(pp + Vector3.up * 0.9f, new Vector3(0.9f, 1.8f, 0.9f));
            }
            // ceiling lights
            for (int i = 0; i < 6; i++)
                Deco(c + new Vector3(-9f + (i % 3) * 9f, 9.85f, i < 3 ? -3f : 3f), new Vector3(3f, 0.1f, 1f), new Color(1f, 0.98f, 0.85f), 0.1f);
            PointLight(c + new Vector3(-8f, 8f, 0), new Color(1f, 0.95f, 0.85f), 15f, 2.2f);
            PointLight(c + new Vector3(0, 8f, 0), new Color(1f, 0.95f, 0.85f), 15f, 2.2f);
            PointLight(c + new Vector3(8f, 8f, 0), new Color(1f, 0.95f, 0.85f), 15f, 2.2f);

            Zones.Add(new Zone { pos = c + new Vector3(0, 0, 2.3f), radius = 3.6f, prompt = "SHOP", action = () => MenuUI.OpenShop() });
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
            Vector2[] spawnPts = { new Vector2(-20, 20), new Vector2(20, -20), new Vector2(-20, -20), new Vector2(0, 22), new Vector2(-22, 2), new Vector2(2, -22), new Vector2(22, -4) };
            foreach (var sp in spawnPts) DenSpawnPoints.Add(c + new Vector3(sp.x, 0.1f, sp.y));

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

            // finishing touches: white window frames, flower boxes, chimney, door step and a warm glow in the windows
            var trim = new Color(0.97f, 0.95f, 0.9f);
            foreach (float sx in new[] { -w * 0.28f, w * 0.28f })
            {
                Prim.Glow(PrimitiveType.Cube, h, new Vector3(sx, 2.2f, -d / 2 - 0.08f), new Vector3(0.95f, 0.85f, 0.03f), new Color(1f, 0.85f, 0.55f), 0.6f);
                Prim.Box(h, new Vector3(sx, 2.78f, -d / 2 - 0.1f), new Vector3(1.3f, 0.1f, 0.12f), trim, false, 0.3f);
                Prim.Box(h, new Vector3(sx, 1.62f, -d / 2 - 0.1f), new Vector3(1.3f, 0.1f, 0.12f), trim, false, 0.3f);
                Prim.Box(h, new Vector3(sx, 1.5f, -d / 2 - 0.22f), new Vector3(1.2f, 0.18f, 0.28f), new Color(0.45f, 0.28f, 0.14f), false, 0.3f);
                Prim.Box(h, new Vector3(sx, 1.68f, -d / 2 - 0.22f), new Vector3(1.1f, 0.14f, 0.22f), new Color(R(0.8f, 1f), R(0.2f, 0.6f), R(0.3f, 0.7f)), false, 0.2f);
            }
            Prim.Box(h, new Vector3(0, 0.08f, -d / 2 - 0.45f), new Vector3(1.8f, 0.16f, 0.9f), new Color(0.6f, 0.58f, 0.55f), false, 0.2f);
            Prim.Box(h, new Vector3(w * 0.3f, 5.3f, d * 0.15f), new Vector3(0.6f, 1.6f, 0.6f), new Color(0.55f, 0.28f, 0.2f), false, 0.1f);
            Prim.Box(h, new Vector3(0.45f, 1.1f, -d / 2 - 0.1f), new Vector3(0.1f, 0.1f, 0.06f), new Color(1f, 0.8f, 0.2f), false, 0.9f, 1f);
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

namespace SheruBhai
{
    /// <summary>Slowly drifts a cloud across the sky and wraps it around.</summary>
    public class CloudDrift : UnityEngine.MonoBehaviour
    {
        public float speed = 2f;
        void Update()
        {
            var p = transform.position;
            p.x += speed * UnityEngine.Time.deltaTime;
            if (p.x > 240f) p.x = -240f;
            transform.position = p;
        }
    }
}
