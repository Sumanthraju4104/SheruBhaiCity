using UnityEngine;

namespace SheruBhai
{
    /// <summary>Second half of the world builder: colony roads, realistic trees, the creepy Hyena Den and the stunt park.</summary>
    public static partial class World
    {
        public static readonly Vector3 StuntPark = new Vector3(170, 0, 165);
        public static readonly Vector3 PondCenter = new Vector3(90, 0, -96);
        /// <summary>Half-width (x) and half-depth (z) of the oval pond.</summary>
        public static readonly Vector2 PondRadius = new Vector2(27f, 21f);
        /// <summary>How far boats and the helicopter may go out to sea (square, centred on the village).</summary>
        public const float SeaLimit = 500f;
        public static readonly Vector3 SeaDock = new Vector3(Bound + 3.6f, 0.05f, -150f);

        public static bool InPond(Vector3 p, float margin)
        {
            float qx = (p.x - PondCenter.x) / (PondRadius.x - margin), qz = (p.z - PondCenter.z) / (PondRadius.y - margin);
            return qx * qx + qz * qz <= 1f;
        }
        /// <summary>The wooden boat dock on the west bank (it sticks out over the water, and is walkable).</summary>
        public static bool OnDock(Vector3 p)
        {
            float x0 = PondCenter.x - PondRadius.x - 3f - 1.2f, x1 = PondCenter.x - PondRadius.x - 3f + 11.2f;
            return p.x >= x0 && p.x <= x1 && Mathf.Abs(p.z - PondCenter.z) <= 1.9f;
        }
        /// <summary>Spots Sheru cannot walk onto: the pond (a little before the water starts) and the open sea. The dock is fine.</summary>
        public static bool WalkBlocked(Vector3 p)
        {
            if (OnDock(p) || OnPier(p) || OnBridge(p)) return false;
            return InPond(p, -1f) || InSea(p) || InCanal(p, -1f);
        }
        /// <summary>Open water outside the land, up to the sea limit.</summary>
        public static bool InSea(Vector3 p)
        {
            return (Mathf.Abs(p.x) > Bound + 2.5f || Mathf.Abs(p.z) > Bound + 2.5f) && Mathf.Abs(p.x) < SeaLimit && Mathf.Abs(p.z) < SeaLimit;
        }

        public static readonly Vector3 Helipad = new Vector3(197, 0, 196);
        public static readonly System.Collections.Generic.Dictionary<VehicleKind, Vehicle> SpecialVehicles = new System.Collections.Generic.Dictionary<VehicleKind, Vehicle>();

        /// <summary>Wooden dock and speedboat at the pond, helipad with helicopter at the stunt park.</summary>
        static void WaterAndAir()
        {
            var wood = new Color(0.45f, 0.3f, 0.16f);
            var dark = new Color(0.3f, 0.2f, 0.1f);
            var gold = new Color(1f, 0.8f, 0.2f);
            // dock on the west bank, pointing into the water
            Vector3 d = PondCenter + new Vector3(-PondRadius.x - 3f, 0, 0);
            Prim.Box(root, d + new Vector3(5f, 0.35f, 0), new Vector3(12f, 0.2f, 3.2f), wood, false, 0.1f);
            for (float x = 0; x <= 10f; x += 2.5f)
                foreach (float z in new[] { -1.4f, 1.4f })
                    Prim.Box(root, d + new Vector3(x, 0.15f, z), new Vector3(0.25f, 0.9f, 0.25f), dark, false, 0.1f);
            Prim.Board(root, d + new Vector3(-2.5f, 0f, 3.0f), Vector3.left, 2.6f, 0.9f, "BOAT DOCK", gold, true);
            var boat = VehicleBuilder.Spawn(VehicleDefs.Boat, PondCenter + new Vector3(-PondRadius.x + 8f, 0.05f, 3.5f), 90f);
            boat.transform.SetParent(root, true);
            Blip.Add(boat.transform, new Color(0.2f, 0.8f, 1f), 7f);
            Zones.Add(new Zone { pos = PondCenter + new Vector3(-PondRadius.x + 8f, 0, 3.5f), radius = 8f, prompt = "WATCH AD TO RENT THE SPEEDBOAT", action = () => GameManager.RentFromDock(VehicleKind.SpeedBoat, "speedboat") });

            // sea dock on the east shore: a pier on the land and a speedboat waiting in the open water beside it
            blocked.Add(new Rect(Bound - 18f, SeaDock.z - 10f, 22f, 20f));
            for (float x = Bound - 12f; x <= Bound - 0.4f; x += 2f)
                Prim.Box(root, new Vector3(x, 0.4f, SeaDock.z), new Vector3(2f, 0.15f, 4f), wood, false, 0.1f);
            foreach (float z in new[] { SeaDock.z - 1.9f, SeaDock.z + 1.9f })
                for (float x = Bound - 11f; x <= Bound - 1f; x += 5f)
                    Prim.Box(root, new Vector3(x, 0.4f, z), new Vector3(0.25f, 1.2f, 0.25f), dark, false, 0.1f);
            Prim.Board(root, new Vector3(Bound - 14f, 0f, SeaDock.z - 4f), Vector3.left, 3.6f, 1.2f, "SEA DOCK\nBOATS GO OUT TO SEA", gold, true);
            var seaBoat = VehicleBuilder.Spawn(VehicleDefs.Boat, SeaDock, 90f);
            seaBoat.transform.SetParent(root, true);
            SpecialVehicles[VehicleKind.SpeedBoat] = seaBoat;
            Blip.Add(seaBoat.transform, new Color(0.2f, 0.8f, 1f), 7f);
            Zones.Add(new Zone { pos = SeaDock, radius = 8f, prompt = "WATCH AD TO RENT THE SPEEDBOAT", action = () => GameManager.RentFromDock(VehicleKind.SpeedBoat, "speedboat") });

            // helipad
            var pad = new Color(0.2f, 0.2f, 0.23f);
            Prim.Make(PrimitiveType.Cylinder, root, Helipad + Vector3.up * 0.04f, new Vector3(17f, 0.06f, 17f), pad, false, 0.2f);
            Prim.Glow(PrimitiveType.Cylinder, root, Helipad + Vector3.up * 0.08f, new Vector3(15f, 0.02f, 15f), new Color(1f, 0.8f, 0.2f), 1.8f);
            Prim.Make(PrimitiveType.Cylinder, root, Helipad + Vector3.up * 0.1f, new Vector3(14.2f, 0.02f, 14.2f), pad, false, 0.2f);
            Prim.Box(root, Helipad + new Vector3(-1.6f, 0.13f, 0), new Vector3(0.7f, 0.02f, 5.5f), Color.white, false);
            Prim.Box(root, Helipad + new Vector3(1.6f, 0.13f, 0), new Vector3(0.7f, 0.02f, 5.5f), Color.white, false);
            Prim.Box(root, Helipad + new Vector3(0, 0.13f, 0), new Vector3(3.2f, 0.02f, 0.7f), Color.white, false);
            var heli = VehicleBuilder.Spawn(VehicleDefs.Heli, Helipad + new Vector3(0, 0.1f, 0), 270f);
            heli.transform.SetParent(root, true);
            SpecialVehicles[VehicleKind.Helicopter] = heli;
            // tall light beams and signs so both can be spotted from far away
            Prim.Glow(PrimitiveType.Cylinder, root, Helipad + new Vector3(0, 25f, 0), new Vector3(0.8f, 25f, 0.8f), new Color(1f, 0.8f, 0.2f), 2.2f);
            foreach (var o in new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right })
                Prim.Board(root, Helipad + o * 11f, o, 3.4f, 0.9f, "SHERU HELICOPTER", gold);
            Prim.Glow(PrimitiveType.Cylinder, root, SeaDock + new Vector3(0, 18f, 0), new Vector3(0.6f, 18f, 0.6f), new Color(0.2f, 0.9f, 1f), 2.2f);
            Prim.Board(root, new Vector3(Bound - 14f, 0f, SeaDock.z + 4f), Vector3.left, 3.4f, 0.9f, "SHERU SPEEDBOAT", gold, true);
            Blip.Add(heli.transform, new Color(1f, 0.8f, 0.2f), 7f);
            Zones.Add(new Zone { pos = Helipad, radius = 9f, prompt = "WATCH AD TO RENT THE HELICOPTER", action = () => GameManager.RentFromDock(VehicleKind.Helicopter, "helicopter") });
        }

        // ------------------------------------------------------------------ colony roads
        static void RoadSeg(bool alongX, float fixedCoord, float a, float b, float width = 8f, bool furniture = true)
        {
            var asphalt = new Color(0.24f, 0.24f, 0.26f);
            var line = new Color(1f, 0.85f, 0.2f);
            float lo = Mathf.Min(a, b), hi = Mathf.Max(a, b), len = hi - lo, mid = (lo + hi) / 2f;
            Vector3 center = alongX ? new Vector3(mid, 0.031f, fixedCoord) : new Vector3(fixedCoord, 0.031f, mid);
            Vector3 size = alongX ? new Vector3(len, 0.06f, width) : new Vector3(width, 0.06f, len);
            Prim.Box(root, center, size, asphalt, false, 0.05f);
            roadRects.Add(alongX ? new Rect(lo, fixedCoord - width / 2f, len, width) : new Rect(fixedCoord - width / 2f, lo, width, len));
            int own = roadRects.Count - 1;   // this road's own rectangle; props must avoid the OTHER roads only
            for (float t = lo + 8; t < hi - 8; t += 16f)
            {
                Vector3 p = alongX ? new Vector3(t, 0.07f, fixedCoord) : new Vector3(fixedCoord, 0.07f, t);
                Prim.Box(root, p, alongX ? new Vector3(6f, 0.02f, 0.2f) : new Vector3(0.2f, 0.02f, 6f), line, false);
            }
            float pad = width / 2f + 9f;
            if (alongX) blocked.Add(new Rect(lo, fixedCoord - pad, len, pad * 2)); else blocked.Add(new Rect(fixedCoord - pad, lo, pad * 2, len));
            if (!furniture) return;
            var pole = new Color(0.18f, 0.18f, 0.2f);
            int n = 0;
            for (float t = lo + 20; t < hi - 10; t += 40f, n++)
            {
                Vector3 lp = alongX ? new Vector3(t, 0, fixedCoord + width / 2 + 1f) : new Vector3(fixedCoord + width / 2 + 1f, 0, t);
                if (!FreeSpot(lp) || OnRoadExcept(lp, 0.3f, own)) continue;
                Lamp(lp, pole);
            }
            for (float t = lo + 30; t < hi - 10; t += 36f)
            {
                float side = (((int)(t / 36f)) & 1) == 0 ? -1f : 1f;
                float off = side * (width / 2 + 6.5f);
                Vector3 tp = alongX ? new Vector3(t, 0, fixedCoord + off) : new Vector3(fixedCoord + off, 0, t);
                if (!FreeSpot(tp) || OnRoadExcept(tp, 2f, own)) continue;
                MakeTree(tp, R(0.9f, 1.4f), rng.Next(10));
            }
        }

        /// <summary>Roadside props stay off the main roads and the stunt park.</summary>
        static bool FreeSpot(Vector3 p)
        {
            if (Mathf.Abs(p.x) < 9f || Mathf.Abs(p.z) < 9f) return false;
            if (p.x > 128f && p.x < 214f && p.z > 122f && p.z < 214f) return false;
            return true;
        }

        static void ColonyRoads()
        {
            // ring roads round the colonies
            foreach (float h in new[] { 125f, 215f })
            {
                RoadSeg(true, h, -h, h, 12f); RoadSeg(true, -h, -h, h, 12f);
                RoadSeg(false, h, -h, h, 12f); RoadSeg(false, -h, -h, h, 12f);
            }
            // lanes between the two rings (the north-east block is the stunt park)
            RoadSeg(false, -170, 125, 215); RoadSeg(false, -170, -215, -125); RoadSeg(false, 170, -215, -125);
            RoadSeg(true, -170, 125, 215); RoadSeg(true, -170, -215, -125); RoadSeg(true, 170, -215, -125);
            // inner colony streets in the northern half of the village
            RoadSeg(true, 80, -125, 125);
            // (they start on the main east-west road so the junction is closed, not a dead end 4 m short of it)
            RoadSeg(false, 80, 0, 125); RoadSeg(false, -80, 0, 125);
            // road from the ring to the stunt park
            RoadSeg(true, 125, 125, 195);
            // the first canal bridge (x = 125): its north ramp lands at z = -140, and the road bends from there onto the ring road
            // (quarter circle, centre (113,-140), radius 12: starts heading south at the ramp foot, ends heading west on the ring)
            ArcRoad(113f, -140f, 12f, 0f, 90f, 12f);
        }

        /// <summary>A road that bends: a circular arc of straight pieces, each registered as road.</summary>
        static void ArcRoad(float cx, float cz, float r, float a0, float a1, float width)
        {
            var asphalt = new Color(0.24f, 0.24f, 0.26f);
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float t0 = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)n) * Mathf.Deg2Rad;
                Vector3 p0 = new Vector3(cx + r * Mathf.Cos(t0), 0.031f, cz + r * Mathf.Sin(t0));
                Vector3 p1 = new Vector3(cx + r * Mathf.Cos(t1), 0.031f, cz + r * Mathf.Sin(t1));
                Vector3 d = p1 - p0;
                float len = d.magnitude + 0.3f;   // a little overlap so the bends have no gaps
                var g = Prim.Box(root, (p0 + p1) / 2f, new Vector3(len, 0.06f, width), asphalt, false, 0.05f);
                g.transform.rotation = Quaternion.Euler(0f, -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, 0f);
                float minX = Mathf.Min(p0.x, p1.x) - width / 2f, maxX = Mathf.Max(p0.x, p1.x) + width / 2f;
                float minZ = Mathf.Min(p0.z, p1.z) - width / 2f, maxZ = Mathf.Max(p0.z, p1.z) + width / 2f;
                roadRects.Add(new Rect(minX, minZ, maxX - minX, maxZ - minZ));   // props keep off the bend
            }
        }

        // ------------------------------------------------------------------ trees
        static void Trees()
        {
            int placed = 0;
            for (int i = 0; i < 1500 && placed < 180; i++)
            {
                float x = R(-Bound + 8, Bound - 8), z = R(-Bound + 8, Bound - 8);
                if (IsBlocked(x, z, 2) || Vector2.Distance(new Vector2(x, z), new Vector2(Spawn.x, Spawn.z)) < 12) continue;
                MakeTree(new Vector3(x, 0, z), R(0.85f, 1.55f), rng.Next(10));
                blocked.Add(new Rect(x - 1.5f, z - 1.5f, 3, 3));
                placed++;
            }
        }

        /// <summary>kind 0-6: broad oak with a flared trunk, branches and clumped leaves; 7-9: layered pine.</summary>
        static void MakeTree(Vector3 pos, float s, int kind)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(root, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, R(0, 360), 0);
            var bark = new Color(R(0.32f, 0.4f), R(0.22f, 0.28f), R(0.12f, 0.17f));
            var solid = t.gameObject.AddComponent<CapsuleCollider>();     // a solid trunk Sheru and vehicles cannot pass through
            solid.center = new Vector3(0, 2f * s, 0);
            solid.radius = (kind >= 7 ? 0.75f : 0.6f) * s;
            solid.height = 4f * s;
            if (kind >= 7)
            {
                // pine
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 1.4f * s, 0), new Vector3(0.45f * s, 1.4f * s, 0.45f * s), bark, true, 0.05f);
                var pine = new Color(R(0.08f, 0.14f), R(0.3f, 0.42f), R(0.12f, 0.2f));
                float[] w = { 3.4f, 2.8f, 2.1f, 1.4f };
                for (int i = 0; i < 4; i++)
                    Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, (2.1f + i * 1.15f) * s, 0), new Vector3(w[i], 1.7f, w[i]) * s, Color.Lerp(pine, pine * 1.35f, i / 3f), false, 0.05f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 6.5f * s, 0), new Vector3(0.7f, 1.4f, 0.7f) * s, pine * 1.4f, false, 0.05f);
                return;
            }
            // oak
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 0.3f * s, 0), new Vector3(1.0f * s, 0.3f * s, 1.0f * s), bark * 0.85f, false, 0.03f);           // root flare
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 1.5f * s, 0), new Vector3(0.62f * s, 1.5f * s, 0.62f * s), bark, true, 0.03f);                    // trunk
            for (int i = 0; i < 2; i++)
            {
                float az = i * 180f + R(-30, 30);
                var br = Prim.Make(PrimitiveType.Capsule, t, new Vector3(0, 3.2f * s, 0), new Vector3(0.22f * s, 0.9f * s, 0.22f * s), bark, false, 0.03f);
                br.transform.localRotation = Quaternion.Euler(0, az, 48f);
                br.transform.localPosition += br.transform.up * 0.6f * s;
            }
            var leaf = new Color(R(0.14f, 0.26f), R(0.44f, 0.62f), R(0.1f, 0.2f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad + R(-0.4f, 0.4f);
                float rr = i == 0 ? 0f : 1.25f * s;
                float y = (i == 0 ? 5.2f : 3.9f + R(0f, 1.2f)) * s;
                float d = R(1.9f, 2.7f) * s;
                var c = Color.Lerp(leaf * 0.78f, leaf * 1.18f, y / (6f * s));
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), new Vector3(d, d * 0.85f, d), c, false, 0.05f);
            }
        }

        static void DeadTree(Vector3 pos, float s)
        {
            var t = new GameObject("DeadTree").transform;
            t.SetParent(root, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, R(0, 360), 0);
            var bark = new Color(0.16f, 0.13f, 0.11f);
            var solid = t.gameObject.AddComponent<CapsuleCollider>();
            solid.center = new Vector3(0, 2f * s, 0); solid.radius = 0.5f * s; solid.height = 4f * s;
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 0.3f * s, 0), new Vector3(0.9f * s, 0.3f * s, 0.9f * s), bark, false, 0.02f);
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 1.8f * s, 0), new Vector3(0.5f * s, 1.8f * s, 0.5f * s), bark, true, 0.02f);
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.1f * s, 4.2f * s, 0), new Vector3(0.28f * s, 0.9f * s, 0.28f * s), bark, false, 0.02f).transform.localRotation = Quaternion.Euler(0, 0, 8);
            for (int i = 0; i < 6; i++)
            {
                float az = i * 60f + R(-15, 15);
                float y = (3.0f + i * 0.45f) * s;
                var br = Prim.Make(PrimitiveType.Capsule, t, new Vector3(0, y, 0), new Vector3(0.14f * s, 1.1f * s, 0.14f * s), bark, false, 0.02f);
                br.transform.localRotation = Quaternion.Euler(0, az, R(40, 75));
                br.transform.localPosition += br.transform.up * 0.9f * s;
                var tw = Prim.Make(PrimitiveType.Capsule, t, br.transform.localPosition + br.transform.up * 0.8f * s, new Vector3(0.08f * s, 0.55f * s, 0.08f * s), bark, false, 0.02f);
                tw.transform.localRotation = Quaternion.Euler(0, az + R(-40, 40), R(20, 85));
            }
        }

        // ------------------------------------------------------------------ creepy Hyena Den
        static void CreepyDen()
        {
            var c = Den;
            var bone = new Color(0.86f, 0.82f, 0.7f);
            var blood = new Color(0.32f, 0.02f, 0.02f);
            var redEye = new Color(1f, 0.1f, 0.05f);

            // dried blood on the ground
            for (int i = 0; i < 12; i++)
            {
                var b = Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(R(-22, 22), 0.06f, R(-22, 22)), new Vector3(R(1.2f, 3.2f), 0.01f, R(1.0f, 2.6f)), blood, false, 0.6f);
                b.transform.rotation = Quaternion.Euler(0, R(0, 180), 0);
            }

            // bones and skulls on the ground
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = c + new Vector3(R(-23, 23), 0, R(-23, 23));
                for (int k = 0; k < 3; k++)
                {
                    var bn = Prim.Make(PrimitiveType.Capsule, root, p + new Vector3(R(-0.5f, 0.5f), 0.1f, R(-0.5f, 0.5f)), new Vector3(0.09f, 0.4f, 0.09f), bone, false, 0.2f);
                    bn.transform.rotation = Quaternion.Euler(R(70, 100), R(0, 360), R(-20, 20));
                }
                if (i % 2 == 0) Skull(p + new Vector3(0.3f, 0.2f, 0.1f), 0.55f, R(0, 360), false);
            }

            // skulls on stakes around the outside of the fence, with glowing red eyes
            for (int i = -4; i <= 4; i++)
            {
                float o = i * 6f;
                Vector3[] ps = { new Vector3(o, 0, -DenHalf - 2.2f), new Vector3(-DenHalf - 2.2f, 0, o), new Vector3(o, 0, DenHalf + 2.2f), new Vector3(DenHalf + 2.2f, 0, o) };
                int pick = (i + 8) % 4;
                var p = c + ps[pick];
                if (ps[pick].x > 8 && ps[pick].z > 8) continue;
                Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 1.1f, new Vector3(0.12f, 1.1f, 0.12f), new Color(0.2f, 0.14f, 0.08f), false, 0.05f);
                Skull(p + Vector3.up * 2.35f, 0.6f, pick * 90f + 180f, true);
            }

            // fire barrels with flickering light
            Vector2[] fires = { new Vector2(-6, 8), new Vector2(10, 2), new Vector2(-12, -10), new Vector2(4, -16) };
            foreach (var f in fires)
            {
                var p = c + new Vector3(f.x, 0, f.y);
                Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 0.6f, new Vector3(0.9f, 0.6f, 0.9f), new Color(0.12f, 0.1f, 0.1f), true, 0.3f, 0.5f);
                Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 1.35f, new Vector3(0.7f, 0.9f, 0.7f), new Color(1f, 0.45f, 0.08f), 2.5f);
                var lg = new GameObject("Fire");
                lg.transform.SetParent(root, false);
                lg.transform.position = p + Vector3.up * 1.8f;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.15f); l.range = 14f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                lg.AddComponent<Flicker>();
            }

            // eerie red and green light
            PointLight(c + new Vector3(0, 6f, 0), new Color(0.9f, 0.1f, 0.1f), 30f, 1.6f);
            PointLight(c + new Vector3(-14, 4f, 12), new Color(0.35f, 1f, 0.4f), 16f, 1.4f);
            PointLight(c + new Vector3(14, 4f, -12), new Color(0.8f, 0.1f, 0.9f), 16f, 1.2f);

            // tattered black-and-red flags on tall poles at the corners
            foreach (var fp in new[] { new Vector2(-DenHalf, -DenHalf), new Vector2(-DenHalf, DenHalf), new Vector2(DenHalf, -DenHalf) })
            {
                var p = c + new Vector3(fp.x, 0, fp.y);
                Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 4f, new Vector3(0.15f, 4f, 0.15f), new Color(0.1f, 0.08f, 0.06f), true, 0.1f);
                for (int k = 0; k < 3; k++)
                {
                    var fl = Prim.Box(root, p + new Vector3(0.7f, 7f - k * 0.55f, 0), new Vector3(1.4f - k * 0.2f, 0.45f, 0.04f), k % 2 == 0 ? new Color(0.45f, 0.02f, 0.02f) : new Color(0.06f, 0.05f, 0.05f), false, 0.1f);
                    fl.transform.rotation = Quaternion.Euler(0, R(-10, 10), R(-8, 8));
                }
            }

            // dead trees ringing the den
            Vector2[] dead = { new Vector2(-DenHalf - 8, -10), new Vector2(-DenHalf - 7, 14), new Vector2(-12, -DenHalf - 8), new Vector2(12, DenHalf + 8), new Vector2(-14, DenHalf + 7), new Vector2(DenHalf + 8, -14), new Vector2(DenHalf + 9, 4), new Vector2(8, -DenHalf - 9) };
            foreach (var d in dead) DeadTree(c + new Vector3(d.x, 0, d.y), R(1.0f, 1.5f));
        }

        static void Skull(Vector3 p, float size, float yaw, bool glowEyes)
        {
            var bone = new Color(0.9f, 0.86f, 0.75f);
            var g = new GameObject("Skull").transform;
            g.SetParent(root, false);
            g.position = p;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            Prim.Make(PrimitiveType.Sphere, g, Vector3.zero, new Vector3(0.8f, 0.85f, 0.85f) * size, bone, false, 0.25f);
            Prim.Make(PrimitiveType.Sphere, g, new Vector3(0, -0.4f, 0.1f) * size, new Vector3(0.5f, 0.3f, 0.5f) * size, bone * 0.92f, false, 0.2f);
            foreach (float dx in new[] { -0.2f, 0.2f })
            {
                if (glowEyes) Prim.Glow(PrimitiveType.Sphere, g, new Vector3(dx, 0.02f, 0.36f) * size, Vector3.one * 0.22f * size, new Color(1f, 0.1f, 0.05f), 3f);
                else Prim.Make(PrimitiveType.Sphere, g, new Vector3(dx, 0.02f, 0.36f) * size, Vector3.one * 0.22f * size, new Color(0.03f, 0.03f, 0.03f), false, 0.1f);
            }
            Prim.Make(PrimitiveType.Sphere, g, new Vector3(0, -0.15f, 0.42f) * size, new Vector3(0.1f, 0.14f, 0.08f) * size, new Color(0.05f, 0.04f, 0.04f), false, 0.1f);
        }

        // ------------------------------------------------------------------ stunt park (north-east corner)
        static void StuntParkBuilding()
        {
            var gold = new Color(1f, 0.8f, 0.2f);
            var orange = new Color(1f, 0.5f, 0.1f);
            var cyan = new Color(0.2f, 0.9f, 1f);
            blocked.Add(new Rect(132f, 122f, 78f, 90f));

            // big flat landing and apron area
            Deco(new Vector3(170, 0.034f, 190), new Vector3(60f, 0.06f, 30f), new Color(0.2f, 0.2f, 0.23f), 0.1f);
            for (int i = -3; i <= 3; i++)
                Deco(new Vector3(170 + i * 8f, 0.075f, 205), new Vector3(0.4f, 0.02f, 6f), Color.white, 0.2f);

            // lane 1: steeper ramp for cars / lane 2: gentler ramp (bikes, tractor)
            StuntLane(160f, 162f, 13f, 14f, 6.5f, cyan);
            StuntLane(180f, 164f, 11f, 11f, 6.5f, orange);

            // start gantry over the entrance
            foreach (float gx in new[] { 150f, 190f })
            {
                Prim.Make(PrimitiveType.Cylinder, root, new Vector3(gx, 3.5f, 129), new Vector3(0.5f, 3.5f, 0.5f), new Color(0.15f, 0.15f, 0.18f), true, 0.5f, 0.6f);
                Gems.Diamond(root, new Vector3(gx, 7.6f, 129), 0.8f, new Color(0.75f, 0.95f, 1f), true);
            }
            Deco(new Vector3(170, 7.2f, 129), new Vector3(41f, 1.4f, 0.4f), new Color(0.12f, 0.12f, 0.16f), 0.6f, 0.5f);
            Prim.Glow(PrimitiveType.Cube, root, new Vector3(170, 8.0f, 128.75f), new Vector3(41f, 0.15f, 0.1f), orange, 2.6f);
            Prim.Glow(PrimitiveType.Cube, root, new Vector3(170, 6.4f, 128.75f), new Vector3(41f, 0.15f, 0.1f), gold, 2.2f);
            Prim.WallText(root, "STUNT PARK", new Vector3(170, 7.2f, 128.78f), 1.2f, gold, Vector3.back);
            Prim.WallText(root, "BOOST  >  RAMP  >  FIRE RING", new Vector3(170, 6.65f, 128.78f), 0.3f, Color.white, Vector3.back);
            Prim.Board(root, new Vector3(140f, 0f, 118.5f), Vector3.forward, 3.4f, 1.0f, "STUNT PARK\nENTRANCE AHEAD", gold);
            PointLight(new Vector3(170, 9f, 135), new Color(1f, 0.85f, 0.7f), 30f, 2f);
            PointLight(new Vector3(170, 9f, 180), new Color(0.8f, 0.9f, 1f), 30f, 2f);

            // side crash barriers (red and white blocks)
            for (int i = 0; i < 20; i++)
                foreach (float bx in new[] { 150f, 190f })
                    Prim.Box(root, new Vector3(bx, 0.4f, 133f + i * 3.4f), new Vector3(0.7f, 0.8f, 3f), i % 2 == 0 ? new Color(0.85f, 0.1f, 0.1f) : Color.white, true, 0.2f);
        }

        static void StuntLane(float x, float rampStart, float rampLen, float deg, float width, Color glow)
        {
            // lane surface from the road to the end of the landing area
            Deco(new Vector3(x, 0.033f, 165), new Vector3(width + 3f, 0.06f, 80f), new Color(0.17f, 0.17f, 0.2f), 0.1f);
            Deco(new Vector3(x - (width + 3f) / 2f, 0.07f, 165), new Vector3(0.2f, 0.02f, 80f), Color.white, 0.2f);
            Deco(new Vector3(x + (width + 3f) / 2f, 0.07f, 165), new Vector3(0.2f, 0.02f, 80f), Color.white, 0.2f);

            // boost pad with glowing chevrons
            float pz = 143f;
            Deco(new Vector3(x, 0.08f, pz), new Vector3(width, 0.03f, 13f), new Color(0.04f, 0.1f, 0.16f), 0.5f);
            for (int i = 0; i < 5; i++)
            {
                float cz = pz - 5f + i * 2.4f;
                foreach (float sd in new[] { -1f, 1f })
                {
                    var arm = Prim.Glow(PrimitiveType.Cube, root, new Vector3(x + sd * 1.0f, 0.1f, cz + 0.4f), new Vector3(0.35f, 0.03f, 2.6f), glow, 2.4f);
                    arm.transform.rotation = Quaternion.Euler(0, sd * -51.3f, 0);
                }
            }
            var trig = new GameObject("BoostPad");
            trig.transform.SetParent(root, false);
            trig.transform.position = new Vector3(x, 1f, pz);
            var bc = trig.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = new Vector3(width, 2f, 13f);
            trig.AddComponent<BoostPad>();

            // ramp
            Ramp(x, rampStart, rampLen, deg, width, glow);

            // fire ring above the landing zone
            float th = deg * Mathf.Deg2Rad;
            float lipZ = rampStart + Mathf.Cos(th) * rampLen;
            float lipH = Mathf.Sin(th) * rampLen;
            FireRing(new Vector3(x, lipH + 1.6f, lipZ + 13.5f), 3.1f);
        }

        static void Ramp(float x, float z0, float len, float deg, float width, Color glow)
        {
            float th = deg * Mathf.Deg2Rad, c = Mathf.Cos(th), s = Mathf.Sin(th);
            float thick = 0.4f;
            var normal = new Vector3(0, c, -s);
            var mid = new Vector3(x, s * len / 2f, z0 + c * len / 2f);
            var top = Prim.Box(root, mid - normal * (thick / 2f), new Vector3(width, thick, len), new Color(0.3f, 0.3f, 0.34f), true, 0.3f);
            top.transform.rotation = Quaternion.Euler(-deg, 0, 0);
            // glowing edge strips along the ramp surface
            foreach (float sd in new[] { -1f, 1f })
            {
                var e = Prim.Glow(PrimitiveType.Cube, root, mid + normal * 0.03f + new Vector3(sd * (width / 2f - 0.3f), 0, 0), new Vector3(0.3f, 0.03f, len * 0.98f), glow, 2.2f);
                e.transform.rotation = Quaternion.Euler(-deg, 0, 0);
            }
            var lipGlow = Prim.Glow(PrimitiveType.Cube, root, new Vector3(x, s * len + 0.02f, z0 + c * len), new Vector3(width, 0.12f, 0.2f), new Color(1f, 0.85f, 0.2f), 2.6f);
            lipGlow.transform.rotation = Quaternion.Euler(-deg, 0, 0);
            // solid-looking underside: stepped slabs (no colliders)
            int n = 8;
            for (int k = 0; k < n; k++)
            {
                float f = (k + 0.5f) / n;
                float h = Mathf.Max(0.05f, s * len * f - 0.5f);
                Deco(new Vector3(x, h / 2f, z0 + c * len * f), new Vector3(width - 0.1f, h, c * len / n + 0.05f), new Color(0.18f, 0.18f, 0.2f), 0.2f);
            }
        }

        static void FireRing(Vector3 center, float r)
        {
            var fire = new Color(1f, 0.45f, 0.05f);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                Prim.Glow(PrimitiveType.Sphere, root, center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), new Vector3(0.55f, 0.55f, 0.55f), i % 2 == 0 ? fire : new Color(1f, 0.8f, 0.2f), 3f);
            }
            foreach (float sx in new[] { -r - 0.6f, r + 0.6f })
                Prim.Make(PrimitiveType.Cylinder, root, new Vector3(center.x + sx, (center.y - r) / 2f + 0.3f, center.z), new Vector3(0.3f, Mathf.Max(0.5f, (center.y - r) / 2f + 0.3f), 0.3f), new Color(0.15f, 0.15f, 0.18f), false, 0.5f, 0.5f);
            var lg = new GameObject("RingFire");
            lg.transform.SetParent(root, false);
            lg.transform.position = center;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.15f); l.range = 16f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            lg.AddComponent<Flicker>();
            var tr = new GameObject("StuntHoop");
            tr.transform.SetParent(root, false);
            tr.transform.position = center;
            var sc = tr.AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = r * 0.9f;
            tr.AddComponent<StuntHoop>();
        }
    }

    /// <summary>Marks the invisible edge-of-island walls: they stop people and land vehicles, but boats and helicopters pass through.</summary>
    public class WaterWall : MonoBehaviour { }
}
