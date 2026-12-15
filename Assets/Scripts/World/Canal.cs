using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// A canal from the pond east to the ocean (ring roads cross it on arched bridges), a fishing dockyard on the
    /// pond's west dock, and Sheru's private lake gate + pier behind the mansion with a boat waiting.
    /// </summary>
    public static partial class World
    {
        public const float CanalZ = -96f, CanalHalf = 9f;   // twice as wide as before
        public static float CanalX0 { get { return PondCenter.x + PondRadius.x - 4f; } }
        public static float CanalX1 { get { return Bound + 3f; } }
        static readonly float[] BridgeX = { 125f, 215f };
        public static float LakeGateX { get { return Mansion.x + 7f; } }

        /// <summary>Water of the canal (margin works like InPond: positive shrinks it).</summary>
        public static bool InCanal(Vector3 p, float margin)
        {
            return p.x > CanalX0 && p.x < CanalX1 && Mathf.Abs(p.z - CanalZ) < CanalHalf - margin;
        }

        /// <summary>The road deck of a canal bridge (walkable and drivable even though it is over the water).</summary>
        public static bool OnBridge(Vector3 p)
        {
            if (Mathf.Abs(p.z - CanalZ) > CanalHalf + 1.2f) return false;
            foreach (float bx in BridgeX) if (Mathf.Abs(p.x - bx) < BridgeW / 2f + 0.2f) return true;
            return false;
        }

        /// <summary>Sheru's private wooden pier that runs from the lake gate out into the pond.</summary>
        public static bool OnPier(Vector3 p)
        {
            return Mathf.Abs(p.x - LakeGateX) <= 1.9f && p.z <= EstateZ0 - 0.4f && p.z >= EstateZ0 - 21f;
        }

        static void Canal()
        {
            var water = new Color(0.2f, 0.45f, 0.75f);
            var stone = new Color(0.62f, 0.6f, 0.56f);
            float x0 = CanalX0, x1 = CanalX1, len = x1 - x0, mid = (x0 + x1) / 2f;
            Prim.Make(PrimitiveType.Cube, root, new Vector3(mid, 0.04f, CanalZ), new Vector3(len, 0.06f, CanalHalf * 2f), water, false, 0.95f, 0.1f);
            foreach (float s in new[] { -1f, 1f })
                Prim.Box(root, new Vector3(mid, 0.11f, CanalZ + s * (CanalHalf + 0.25f)), new Vector3(len, 0.22f, 0.5f), stone, false, 0.2f);       // stone banks
            blocked.Add(new Rect(x0, CanalZ - CanalHalf - 4.5f, len, 2f * (CanalHalf + 4.5f)));
            // little bank lights between the bridges
            for (float x = x0 + 14f; x < x1 - 8f; x += 18f)
            {
                bool nearBridge = false;
                foreach (float bx in BridgeX) if (Mathf.Abs(x - bx) < 14f) nearBridge = true;
                if (nearBridge) continue;
                foreach (float s in new[] { -1f, 1f })
                {
                    var p = new Vector3(x, 0, CanalZ + s * (CanalHalf + 1.1f));
                    Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 0.4f, new Vector3(0.14f, 0.4f, 0.14f), Gold, false, 0.9f, 1f);
                    Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 0.95f, Vector3.one * 0.3f, new Color(1f, 0.9f, 0.6f), 2f);
                }
            }
            foreach (float bx in BridgeX) Bridge(bx);
            DockLife();
            LakePier();
        }

        // ---- bridge: a flat deck high above the water (boats pass under) with smooth curved ramps on both sides (a hump, like an arch)
        public const float BridgeW = 12f;         // the same 12 m width as the ring roads it joins
        public const float BridgeDeckY = 4.5f;    // deck height above the water
        public const float BridgeRampLen = 30f;   // length of each curved ramp (longer = gentler climb; the deck height stays for boats)

        static void Bridge(float bx)
        {
            var asphalt = new Color(0.22f, 0.22f, 0.25f);
            var stone = new Color(0.8f, 0.77f, 0.7f);
            const float thick = 0.6f, segs = 12f;
            float flat = CanalHalf + 1.0f;
            // flat deck over the canal
            Prim.Box(root, new Vector3(bx, BridgeDeckY - 0.15f, CanalZ), new Vector3(BridgeW, 0.3f, flat * 2f), asphalt, true, 0.1f);
            for (float dz = -flat + 1.2f; dz < flat - 0.8f; dz += 3f)
                Prim.Box(root, new Vector3(bx, BridgeDeckY + 0.005f, CanalZ + dz), new Vector3(0.2f, 0.02f, 1.6f), new Color(1f, 0.85f, 0.2f), false);
            // curved ramps: the height follows (1 + cos) / 2 from the deck down to the ground (one smooth surface each side)
            foreach (float sgn in new[] { -1f, 1f })
                RampMesh(bx, sgn, flat, asphalt);
            // solid parapets along both edges of the deck, with gold caps and glowing end posts
            foreach (float sx in new[] { -1f, 1f })
            {
                float ex = bx + sx * (BridgeW / 2f - 0.2f);
                Prim.Box(root, new Vector3(ex, BridgeDeckY + 0.55f, CanalZ), new Vector3(0.4f, 1.1f, flat * 2f + 0.4f), stone, true, 0.2f);
                Prim.Box(root, new Vector3(ex, BridgeDeckY + 1.15f, CanalZ), new Vector3(0.55f, 0.12f, flat * 2f + 0.55f), Gold, false, 0.9f, 1f);
                foreach (float sz in new[] { -1f, 1f })
                {
                    Prim.Box(root, new Vector3(ex, BridgeDeckY + 0.9f, CanalZ + sz * flat), new Vector3(0.7f, 1.8f, 0.7f), stone, true, 0.2f);
                    Prim.Glow(PrimitiveType.Sphere, root, new Vector3(ex, BridgeDeckY + 2.0f, CanalZ + sz * flat), Vector3.one * 0.4f, new Color(1f, 0.92f, 0.6f), 2f);
                }
            }
        }

        /// <summary>One smooth ramp surface on one side of the deck, with a collider. A row of joined slabs left small steps
        /// that stopped cars (the drive check treats a step face as a wall); a single surface has none.</summary>
        static void RampMesh(float bx, float sgn, float flat, Color col)
        {
            const int n = 40;
            var v = new Vector3[(n + 1) * 2];
            for (int i = 0; i <= n; i++)
            {
                float s = BridgeRampLen * i / n;
                float y = BridgeDeckY * (1f + Mathf.Cos(Mathf.PI * s / BridgeRampLen)) / 2f;
                float z = CanalZ + sgn * (flat + s);
                v[i * 2] = new Vector3(bx - BridgeW / 2f, y, z);
                v[i * 2 + 1] = new Vector3(bx + BridgeW / 2f, y, z);
            }
            var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                AddUpTri(v, t, a, c, b);
                AddUpTri(v, t, b, c, d);
            }
            var mesh = new Mesh { name = "BridgeRamp", vertices = v, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            var go = new GameObject("BridgeRamp");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Get(col, 0.1f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Adds a triangle wound so its face points up.</summary>
        static void AddUpTri(Vector3[] v, List<int> t, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y < 0f) { t.Add(a); t.Add(c); t.Add(b); }
            else { t.Add(a); t.Add(b); t.Add(c); }
        }

        // ---- the fishing dockyard on the pond's west dock ----
        static void DockLife()
        {
            Vector3 d = new Vector3(Bound - 11.2f, 0f, -124f);   // the fishing dock is on the sea shore, north of the canal mouth
            // the pier: a wooden deck running out to the ocean edge (top y = 0.45, same height as the dock)
            var pierDark = new Color(0.3f, 0.2f, 0.1f);
            Prim.Box(root, new Vector3(Bound - 6.2f, 0.35f, d.z), new Vector3(11.6f, 0.2f, 3.2f), new Color(0.5f, 0.33f, 0.17f), false, 0.1f);
            for (float x = Bound - 12f; x <= Bound - 0.4f; x += 2.5f)
                foreach (float pz in new[] { d.z - 1.4f, d.z + 1.4f })
                    Prim.Box(root, new Vector3(x, 0.15f, pz), new Vector3(0.25f, 0.9f, 0.25f), pierDark, false, 0.1f);
            Prim.Board(root, new Vector3(Bound - 13f, 0f, d.z - 3f), Vector3.left, 3.2f, 1.0f, "FISHING PIER", new Color(1f, 0.8f, 0.2f), true);
            var wood = new Color(0.5f, 0.33f, 0.17f);
            float top = 0.45f;                                                  // top of the dock deck
            Fisherman(d + new Vector3(3.0f, top, 1.35f), Vector3.forward, new Color(0.8f, 0.25f, 0.2f), 3.4f);
            Fisherman(d + new Vector3(5.8f, top, -1.35f), Vector3.back, new Color(0.2f, 0.5f, 0.7f), 3.0f);
            Fisherman(d + new Vector3(8.4f, top, 1.35f), Vector3.forward, new Color(0.9f, 0.75f, 0.2f), 3.8f);
            // dockside hut, crates, barrels, a fish bucket and a drying net
            Prim.Box(root, d + new Vector3(-7f, 1.3f, -5f), new Vector3(4f, 2.6f, 3f), wood, true, 0.2f);
            Prim.Box(root, d + new Vector3(-7f, 2.75f, -5f), new Vector3(4.6f, 0.25f, 3.6f), new Color(0.55f, 0.2f, 0.15f), false, 0.2f);
            Prim.Box(root, d + new Vector3(-5.0f, 1.0f, -5f), new Vector3(0.06f, 2f, 1.0f), new Color(0.25f, 0.15f, 0.08f), false, 0.2f);
            Prim.WallText(root, "FISHERMEN'S HUT", d + new Vector3(-7f, 2.2f, -3.46f), 0.3f, Gold, Vector3.forward);
            Prim.Box(root, d + new Vector3(-3.2f, 0.4f, -2.6f), new Vector3(0.8f, 0.8f, 0.8f), new Color(0.6f, 0.42f, 0.2f), true, 0.2f);
            Prim.Box(root, d + new Vector3(-4.1f, 0.4f, -2.6f), new Vector3(0.8f, 0.8f, 0.8f), new Color(0.55f, 0.38f, 0.18f), true, 0.2f);
            Prim.Box(root, d + new Vector3(-3.6f, 1.2f, -2.6f), new Vector3(0.8f, 0.8f, 0.8f), new Color(0.62f, 0.45f, 0.22f), true, 0.2f);
            foreach (float bz in new[] { -3.7f, -4.5f })
                Prim.Make(PrimitiveType.Cylinder, root, d + new Vector3(-2.3f, 0.5f, bz), new Vector3(0.7f, 0.5f, 0.7f), new Color(0.2f, 0.3f, 0.55f), true, 0.3f);
            Prim.Make(PrimitiveType.Cylinder, root, d + new Vector3(0.6f, top + 0.18f, -1.2f), new Vector3(0.4f, 0.18f, 0.4f), new Color(0.7f, 0.7f, 0.75f), false, 0.6f, 0.5f);   // bucket
            for (int i = 0; i < 3; i++) Prim.Make(PrimitiveType.Sphere, root, d + new Vector3(0.55f + i * 0.08f, top + 0.38f, -1.2f + i * 0.05f), new Vector3(0.22f, 0.08f, 0.1f), new Color(0.75f, 0.8f, 0.85f), false, 0.9f, 0.5f);
            foreach (float pz in new[] { -2.2f, 0.2f })
                Prim.Box(root, d + new Vector3(-9.5f, 0.9f, pz - 5.5f), new Vector3(0.12f, 1.8f, 0.12f), wood, true, 0.2f);
            Prim.Box(root, d + new Vector3(-9.5f, 1.2f, -6.6f), new Vector3(0.03f, 1.2f, 2.2f), new Color(0.25f, 0.55f, 0.5f), false, 0.1f);      // net
            // lanterns on the dock
            foreach (float lx in new[] { 1.5f, 9.5f })
                foreach (float lz in new[] { -1.5f, 1.5f })
                {
                    Prim.Make(PrimitiveType.Cylinder, root, d + new Vector3(lx, top + 0.7f, lz), new Vector3(0.08f, 0.7f, 0.08f), new Color(0.2f, 0.12f, 0.06f), false, 0.2f);
                    Prim.Glow(PrimitiveType.Sphere, root, d + new Vector3(lx, top + 1.5f, lz), Vector3.one * 0.3f, new Color(1f, 0.85f, 0.5f), 2f);
                }
            PointLight(d + new Vector3(5f, 3f, 0), new Color(1f, 0.85f, 0.6f), 12f, 1.2f);
        }

        // ---- Sheru's private lake gate, pier and boat ----
        static void LakeGate()
        {
            float gx = LakeGateX, z = EstateZ0;
            var stone = new Color(0.84f, 0.8f, 0.7f);
            var navy = new Color(0.08f, 0.1f, 0.22f);
            Prim.Box(root, new Vector3(gx, 5.0f, z), new Vector3(6.4f, 0.8f, 1.3f), navy, true, 0.5f);            // lintel across the two wall pillars
            Prim.Box(root, new Vector3(gx, 5.5f, z), new Vector3(6.6f, 0.14f, 1.5f), Gold, false, 0.9f, 1f);
            Prim.WallText(root, "SHERU'S LAKE PIER", new Vector3(gx, 5.0f, z - 0.67f), Prim.FitSize("SHERU'S LAKE PIER", 5.4f, 0.6f), Gold, Vector3.back);
            Prim.WallText(root, "WELCOME BACK", new Vector3(gx, 5.0f, z + 0.67f), Prim.FitSize("WELCOME BACK", 5.4f, 0.6f), Gold, Vector3.forward);
            foreach (float s in new[] { -1f, 1f })
            {
                Prim.Box(root, new Vector3(gx + s * 2.6f, 0.9f, z + 0.2f), new Vector3(0.14f, 1.8f, 0.14f), new Color(0.08f, 0.08f, 0.1f), false, 0.7f, 0.6f);   // open gate leaf
            }
            PointLight(new Vector3(gx, 4f, z - 3f), new Color(1f, 0.9f, 0.7f), 10f, 1.2f);
            // stone path from the mansion's back door to the gate
            var path = new Color(0.8f, 0.76f, 0.68f);
            float z0 = Mansion.z - 10.9f, len = z0 - (z - 0.6f);
            Prim.Box(root, new Vector3(gx, 0.03f, (z0 + z - 0.6f) / 2f), new Vector3(3.2f, 0.035f, len), path, false, 0.3f);
            foreach (float s in new[] { -1.6f, 1.6f })
                Prim.Glow(PrimitiveType.Cube, root, new Vector3(gx + s, 0.05f, (z0 + z - 0.6f) / 2f), new Vector3(0.1f, 0.03f, len), Gold, 1.2f);
        }

        static void LakePier()
        {
            float gx = LakeGateX;
            var wood = new Color(0.5f, 0.33f, 0.17f);
            var dark = new Color(0.3f, 0.2f, 0.1f);
            float zStart = EstateZ0 - 1.2f, zEnd = EstateZ0 - 20f, len = zStart - zEnd, mid = (zStart + zEnd) / 2f;
            Prim.Box(root, new Vector3(gx, 0.07f, mid), new Vector3(3.2f, 0.14f, len), wood, false, 0.15f);
            for (float zz = zStart - 1f; zz > zEnd; zz -= 1.4f)
                Prim.Box(root, new Vector3(gx, 0.145f, zz), new Vector3(3.2f, 0.02f, 0.06f), dark, false, 0.1f);      // plank lines
            int n = 0;
            for (float zz = zStart - 0.5f; zz > zEnd; zz -= 3f, n++)
                foreach (float sx in new[] { -1.55f, 1.55f })
                {
                    Prim.Make(PrimitiveType.Cylinder, root, new Vector3(gx + sx, 0.45f, zz), new Vector3(0.22f, 0.6f, 0.22f), dark, false, 0.1f);
                    if (n % 2 == 0) Prim.Glow(PrimitiveType.Sphere, root, new Vector3(gx + sx, 1.2f, zz), Vector3.one * 0.28f, new Color(1f, 0.85f, 0.5f), 2f);
                }
            Prim.Board(root, new Vector3(gx + 3.2f, 0f, zStart + 0.2f - 1.0f), Vector3.back, 2.8f, 0.9f, "PRIVATE BOAT PIER", Gold, true);
            Fisherman(new Vector3(gx - 1.6f, 0.14f, mid + 1.5f), Vector3.left, new Color(0.3f, 0.6f, 0.35f), 3.0f);
            // Sheru's boat waits at the end of the pier
            var boat = VehicleBuilder.Spawn(VehicleDefs.Boat, new Vector3(gx + 3.1f, 0.05f, zEnd + 5f), 180f);
            boat.transform.SetParent(root, true);
            Blip.Add(boat.transform, new Color(0.2f, 0.8f, 1f), 7f);
            Zones.Add(new Zone { pos = new Vector3(LakeGateX, 0, EstateZ0 - 12f), radius = 6f, prompt = "WATCH AD TO RENT THE SPEEDBOAT", action = () => GameManager.RentFromDock(VehicleKind.SpeedBoat, "speedboat") });
        }

        // ---- a seated fisherman with a rod, a line and a bobber (he sits on the edge, facing the water) ----
        static void Fisherman(Vector3 pos, Vector3 facing, Color shirt, float lineLen)
        {
            facing.y = 0f; facing.Normalize();
            var g = new GameObject("Fisherman").transform;
            g.SetParent(root, false);
            g.position = pos;
            g.rotation = Quaternion.LookRotation(facing);
            var skin = new Color(0.78f, 0.58f, 0.42f);
            var pants = new Color(0.2f, 0.25f, 0.4f);
            Prim.Make(PrimitiveType.Capsule, g, new Vector3(0, 0.75f, -0.05f), new Vector3(0.42f, 0.38f, 0.42f), shirt, false, 0.2f);                 // torso
            Prim.Make(PrimitiveType.Sphere, g, new Vector3(0, 1.34f, 0f), Vector3.one * 0.3f, skin, false, 0.3f);                                 // head
            Prim.Make(PrimitiveType.Cylinder, g, new Vector3(0, 1.52f, 0f), new Vector3(0.52f, 0.03f, 0.52f), new Color(0.9f, 0.8f, 0.4f), false, 0.1f);   // straw hat brim
            Prim.Make(PrimitiveType.Cylinder, g, new Vector3(0, 1.58f, 0f), new Vector3(0.28f, 0.07f, 0.28f), new Color(0.9f, 0.8f, 0.4f), false, 0.1f);
            foreach (float sx in new[] { -0.12f, 0.12f })
            {
                var thigh = Prim.Make(PrimitiveType.Capsule, g, new Vector3(sx, 0.4f, 0.3f), new Vector3(0.2f, 0.3f, 0.2f), pants, false, 0.2f);
                thigh.transform.localRotation = Quaternion.Euler(90, 0, 0);
                Prim.Make(PrimitiveType.Capsule, g, new Vector3(sx, 0.1f, 0.62f), new Vector3(0.18f, 0.28f, 0.18f), pants, false, 0.2f);          // lower legs hang over the edge
            }
            foreach (float sx in new[] { -0.25f, 0.25f })
            {
                var arm = Prim.Make(PrimitiveType.Capsule, g, new Vector3(sx * 0.6f, 0.95f, 0.25f), new Vector3(0.12f, 0.26f, 0.12f), shirt, false, 0.2f);
                arm.transform.localRotation = Quaternion.Euler(65, 0, 0);
            }
            Vector3 hand = new Vector3(0, 0.98f, 0.5f);
            Vector3 tip = hand + new Vector3(0, Mathf.Sin(35f * Mathf.Deg2Rad), Mathf.Cos(35f * Mathf.Deg2Rad)) * 1.9f;
            Vector3 bob = new Vector3(0, 0.07f - pos.y, lineLen);
            var rod = Prim.Make(PrimitiveType.Cylinder, g, (hand + tip) / 2f, new Vector3(0.035f, (tip - hand).magnitude / 2f, 0.035f), new Color(0.25f, 0.15f, 0.08f), false, 0.3f);
            rod.transform.localRotation = Quaternion.LookRotation(tip - hand) * Quaternion.Euler(90, 0, 0);
            var line = Prim.Make(PrimitiveType.Cylinder, g, (tip + bob) / 2f, new Vector3(0.008f, (tip - bob).magnitude / 2f, 0.008f), new Color(0.9f, 0.9f, 0.9f), false, 0.3f);
            line.transform.localRotation = Quaternion.LookRotation(bob - tip) * Quaternion.Euler(90, 0, 0);
            var bobber = Prim.Make(PrimitiveType.Sphere, g, bob, Vector3.one * 0.13f, new Color(0.95f, 0.15f, 0.12f), false, 0.6f);
            bobber.AddComponent<BobberBob>();
            // solid, so Sheru cannot walk through him
            var cap = g.gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.8f, 0.1f); cap.radius = 0.38f; cap.height = 1.6f;
        }
    }

    /// <summary>A fishing float that bobs gently on the water.</summary>
    public class BobberBob : MonoBehaviour
    {
        Vector3 basePos; float phase;
        void Start() { basePos = transform.localPosition; phase = Random.value * 6f; }
        void Update()
        {
            var p = basePos;
            p.y += Mathf.Sin(Time.time * 1.8f + phase) * 0.03f;
            transform.localPosition = p;
        }
    }
}
