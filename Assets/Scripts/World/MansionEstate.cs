using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Sheru's estate: a very big walled compound in the south-east of the village (gate in the north wall, facing the
    /// main road) with royal gardens, a fountain roundabout, the private garage, and the two-floor mansion
    /// (ground floor + a first floor with a balcony over the town, reached by a staircase).
    /// </summary>
    public static partial class World
    {
        // compound walls: west / east x, south / north z
        public const float EstateX0 = 42f, EstateX1 = 118f, EstateZ0 = -72f, EstateZ1 = -14f;
        public static readonly Vector3 Gate = new Vector3(96f, 0f, -14f);

        static readonly Color Gold = new Color(1f, 0.8f, 0.2f);

        public static bool InsideEstate(Vector3 p, float pad = 0f)
        {
            return p.x > EstateX0 - pad && p.x < EstateX1 + pad && p.z > EstateZ0 - pad && p.z < EstateZ1 + pad;
        }

        static void MansionEstate()
        {
            roadRects.Add(new Rect(Gate.x - 4f, EstateZ1, 8f, 9f));
            blocked.Add(new Rect(EstateX0 - 3f, EstateZ0 - 3f, EstateX1 - EstateX0 + 6f, EstateZ1 - EstateZ0 + 6f));
            blocked.Add(new Rect(Gate.x - 9f, EstateZ1, 18f, 10f));
            EstateWalls();
            EstateGate();
            EstateGrounds();
            MansionHouse(Mansion);
        }

        // ------------------------------------------------------------------ walls and gate
        static void WallRun(float x0, float z0, float x1, float z1)
        {
            var stone = new Color(0.88f, 0.84f, 0.74f);
            float t = 1.2f, h = 4.6f;
            bool alongX = Mathf.Abs(z1 - z0) < 0.01f;
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            Vector3 mid = new Vector3((x0 + x1) / 2f, 0, (z0 + z1) / 2f);
            Prim.Box(root, mid + Vector3.up * h / 2f, alongX ? new Vector3(len + t, h, t) : new Vector3(t, h, len + t), stone, true, 0.2f);
            Prim.Box(root, mid + Vector3.up * (h + 0.11f), alongX ? new Vector3(len + t + 0.3f, 0.22f, t + 0.3f) : new Vector3(t + 0.3f, 0.22f, len + t + 0.3f), Gold, false, 0.9f, 1f);
            Prim.Box(root, mid + Vector3.up * 0.3f, alongX ? new Vector3(len + t + 0.3f, 0.6f, t + 0.3f) : new Vector3(t + 0.3f, 0.6f, len + t + 0.3f), new Color(0.7f, 0.66f, 0.58f), false, 0.2f);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 9f));
            for (int i = 0; i <= n; i++)
            {
                float f = (float)i / n;
                EstatePillar(new Vector3(Mathf.Lerp(x0, x1, f), 0, Mathf.Lerp(z0, z1, f)));
            }
        }

        static void EstatePillar(Vector3 p)
        {
            Prim.Box(root, p + Vector3.up * 2.9f, new Vector3(1.9f, 5.8f, 1.9f), new Color(0.82f, 0.78f, 0.68f), true, 0.25f);
            Prim.Box(root, p + Vector3.up * 5.9f, new Vector3(2.3f, 0.25f, 2.3f), Gold, false, 0.9f, 1f);
            Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 6.5f, Vector3.one * 0.7f, new Color(1f, 0.92f, 0.6f), 1.8f);
        }

        static void EstateWalls()
        {
            float gh = 5.2f;                                           // half width of the gate opening
            WallRun(EstateX0, EstateZ1, Gate.x - gh, EstateZ1);        // north wall, west of the gate
            WallRun(Gate.x + gh, EstateZ1, EstateX1, EstateZ1);        // north wall, east of the gate
            float lg = LakeGateX;                                      // small gate in the south wall, straight down to the lake pier
            WallRun(EstateX0, EstateZ0, lg - 2.6f, EstateZ0);          // south wall, west of the small gate
            WallRun(lg + 2.6f, EstateZ0, EstateX1, EstateZ0);          // south wall, east of the small gate
            LakeGate();
            WallRun(EstateX0, EstateZ0, EstateX0, EstateZ1);           // west wall
            WallRun(EstateX1, EstateZ0, EstateX1, EstateZ1);           // east wall
        }

        static void EstateGate()
        {
            var navy = new Color(0.07f, 0.08f, 0.2f);
            var stone = new Color(0.84f, 0.8f, 0.7f);
            float gh = 5.2f;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 p = Gate + new Vector3(s * (gh + 1.2f), 0, 0);
                Prim.Box(root, p + Vector3.up * 3.7f, new Vector3(2.4f, 7.4f, 2.4f), stone, true, 0.3f);
                Prim.Box(root, p + Vector3.up * 7.5f, new Vector3(2.8f, 0.3f, 2.8f), Gold, false, 0.9f, 1f);
                Prim.Glow(PrimitiveType.Sphere, root, p + Vector3.up * 8.3f, Vector3.one * 0.9f, new Color(1f, 0.92f, 0.6f), 2f);
                Gems.Diamond(root, p + Vector3.up * 9.5f, 0.9f, new Color(0.75f, 0.95f, 1f), true);
                // gate leaves, swung open against the driveway
                var leaf = Prim.Box(root, Gate + new Vector3(s * (gh - 0.2f), 1.9f, -2.6f), new Vector3(0.18f, 3.6f, 4.8f), new Color(0.08f, 0.08f, 0.1f), false, 0.7f, 0.6f);
                for (int k = 0; k < 5; k++)
                    Prim.Box(root, Gate + new Vector3(s * (gh - 0.32f), 1.9f, -0.6f - k * 1.0f), new Vector3(0.08f, 3.4f, 0.1f), Gold, false, 0.9f, 1f);
            }
            // arch beam across the top, with the estate name on both faces
            Prim.Box(root, Gate + new Vector3(0, 7.9f, 0), new Vector3(2f * (gh + 1.2f) + 2.4f, 1.3f, 1.5f), navy, true, 0.5f);
            Prim.Box(root, Gate + new Vector3(0, 8.6f, 0), new Vector3(2f * (gh + 1.2f) + 2.6f, 0.18f, 1.7f), Gold, false, 0.9f, 1f);
            Prim.Box(root, Gate + new Vector3(0, 7.2f, 0), new Vector3(2f * (gh + 1.2f) + 2.6f, 0.14f, 1.7f), Gold, false, 0.9f, 1f);
            string name = "SHERU BHAI'S ESTATE";
            float size = Prim.FitSize(name, 12.5f, 0.75f);
            Prim.WallText(root, name, Gate + new Vector3(0, 7.9f, 0.77f), size, Gold, Vector3.forward);
            Prim.WallText(root, "WELCOME HOME, SHERU BHAI", Gate + new Vector3(0, 7.9f, -0.77f), Prim.FitSize("WELCOME HOME, SHERU BHAI", 12.5f, 0.75f), Gold, Vector3.back);
            // the road from the main road up to the gate
            var tarmac = new Color(0.22f, 0.22f, 0.25f);
            Prim.Box(root, new Vector3(Gate.x, 0.105f, -9.5f), new Vector3(8f, 0.03f, 9f), tarmac, false, 0.15f);
            for (float dz = -6.5f; dz > -13.5f; dz -= 3f) Prim.Box(root, new Vector3(Gate.x, 0.125f, dz), new Vector3(0.2f, 0.02f, 1.6f), new Color(1f, 0.85f, 0.2f), false);
            PointLight(Gate + new Vector3(0, 6f, -4f), new Color(1f, 0.9f, 0.7f), 14f, 1.4f);
        }

        // ------------------------------------------------------------------ gardens
        static void RoundSolid(Vector3 center, float r, float h)
        {
            const int n = 10;
            float side = 2f * r * Mathf.Tan(Mathf.PI / n);
            for (int k = 0; k < n; k++)
            {
                float a = k * 360f / n;
                var g = new GameObject("Solid");
                g.transform.SetParent(root, false);
                g.transform.position = center + Quaternion.Euler(0, a, 0) * new Vector3(0, h / 2f, r * Mathf.Cos(Mathf.PI / n) + 0.15f);
                g.transform.rotation = Quaternion.Euler(0, a, 0);
                g.AddComponent<BoxCollider>().size = new Vector3(side + 0.2f, h, 0.3f);
            }
        }

        static void LionStatue(Vector3 p)
        {
            Prim.Box(root, p + Vector3.up * 0.55f, new Vector3(1.3f, 1.1f, 1.3f), new Color(0.9f, 0.88f, 0.82f), true, 0.5f);
            Prim.Box(root, p + Vector3.up * 1.15f, new Vector3(1.5f, 0.12f, 1.5f), Gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Capsule, root, p + Vector3.up * 2.1f, new Vector3(0.7f, 0.75f, 0.7f), Gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, root, p + Vector3.up * 3.0f, Vector3.one * 0.6f, Gold, false, 0.9f, 1f);
        }

        static void EstateGrounds()
        {
            var cream = new Color(0.8f, 0.74f, 0.62f);
            var warm = new Color(1f, 0.9f, 0.6f);
            float cx = (EstateX0 + EstateX1) / 2f, cz = (EstateZ0 + EstateZ1) / 2f;
            float w = EstateX1 - EstateX0 - 1.4f, d = EstateZ1 - EstateZ0 - 1.4f;
            // striped lawn
            int stripes = 19;
            float sw = w / stripes;
            for (int i = 0; i < stripes; i++)
                Prim.Box(root, new Vector3(EstateX0 + 0.7f + sw * (i + 0.5f), 0.02f, cz), new Vector3(sw, 0.03f, d), i % 2 == 0 ? new Color(0.2f, 0.52f, 0.2f) : new Color(0.25f, 0.6f, 0.25f), false, 0.05f);

            // driveway from the gate to the mansion steps, with gold edges
            float dz0 = EstateZ1, dz1 = Mansion.z + 8.4f;
            float dlen = dz0 - dz1;
            var tarmac = new Color(0.22f, 0.22f, 0.25f);
            Prim.Box(root, new Vector3(Gate.x, 0.05f, (dz0 + dz1) / 2f), new Vector3(8f, 0.05f, dlen), tarmac, false, 0.15f);
            for (float dz = dz0 - 2f; dz > dz1 + 1f; dz -= 5f)
                if (Mathf.Abs(dz - (Gate.z - 15f)) > 9f) Prim.Box(root, new Vector3(Gate.x, 0.08f, dz), new Vector3(0.2f, 0.02f, 2.4f), new Color(1f, 0.85f, 0.2f), false);
            foreach (float sx in new[] { -4f, 4f }) Prim.Glow(PrimitiveType.Cube, root, new Vector3(Gate.x + sx, 0.08f, (dz0 + dz1) / 2f), new Vector3(0.14f, 0.04f, dlen), Gold, 1.4f);
            // marble apron in front of the mansion
            Prim.Box(root, new Vector3(Mansion.x, 0.055f, Mansion.z + 11.2f), new Vector3(26f, 0.05f, 5.6f), new Color(0.93f, 0.9f, 0.84f), false, 0.5f);
            // roundabout and fountain
            Vector3 fc = new Vector3(Gate.x, 0, Gate.z - 15f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 0.06f, new Vector3(19f, 0.025f, 19f), tarmac, false, 0.15f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 0.075f, new Vector3(9.6f, 0.03f, 9.6f), new Color(0.22f, 0.58f, 0.22f), false, 0.05f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 0.4f, new Vector3(6.4f, 0.35f, 6.4f), new Color(0.95f, 0.94f, 0.9f), false, 0.7f);
            Prim.Glow(PrimitiveType.Cylinder, root, fc + Vector3.up * 0.7f, new Vector3(5.6f, 0.03f, 5.6f), new Color(0.35f, 0.75f, 1f), 0.9f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 1.3f, new Vector3(0.7f, 0.6f, 0.7f), Gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 1.95f, new Vector3(2.6f, 0.1f, 2.6f), new Color(0.95f, 0.94f, 0.9f), false, 0.7f);
            Prim.Make(PrimitiveType.Cylinder, root, fc + Vector3.up * 2.55f, new Vector3(0.45f, 0.5f, 0.45f), Gold, false, 0.9f, 1f);
            Prim.Glow(PrimitiveType.Sphere, root, fc + Vector3.up * 3.3f, Vector3.one * 0.5f, new Color(0.6f, 0.9f, 1f), 1.6f);
            Gems.Diamond(root, fc + Vector3.up * 4.1f, 0.7f, new Color(0.75f, 0.95f, 1f), true);
            RoundSolid(fc, 3.3f, 1.0f);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f * Mathf.Deg2Rad;
                Color[] fl = { new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.55f, 0.75f), Color.white };
                Prim.Make(PrimitiveType.Sphere, root, fc + new Vector3(Mathf.Cos(a) * 4.0f, 0.2f, Mathf.Sin(a) * 4.0f), Vector3.one * 0.38f, fl[i % fl.Length], false, 0.1f);
            }
            PointLight(fc + new Vector3(0, 4f, 0), new Color(0.8f, 0.92f, 1f), 14f, 1.2f);

            // royal lamps down the driveway and in the garden
            var pole = new Color(0.12f, 0.12f, 0.15f);
            foreach (float sx in new[] { -6f, 6f })
            {
                LampNow(new Vector3(Gate.x + sx, 0, EstateZ1 - 3f), pole);
                LampNow(new Vector3(Gate.x + sx, 0, Mansion.z + 12f), pole);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                LampNow(fc + new Vector3(Mathf.Cos(a) * 10.5f, 0, Mathf.Sin(a) * 10.5f), pole);
            }
            for (int k = 0; k < 3; k++)
                foreach (float sx in new[] { -4.6f, 4.6f })
                {
                    float z = EstateZ1 - 5.5f - k * 2.2f;
                    Prim.Make(PrimitiveType.Cylinder, root, new Vector3(Gate.x + sx, 0.4f, z), new Vector3(0.15f, 0.4f, 0.15f), Gold, false, 0.9f, 1f);
                    Prim.Glow(PrimitiveType.Sphere, root, new Vector3(Gate.x + sx, 0.95f, z), Vector3.one * 0.3f, warm, 2f);
                }

            // flowering hedges along the inside of the north wall
            var hedge = new Color(0.1f, 0.38f, 0.15f);
            foreach (var run in new[] { new Vector2(EstateX0 + 1.6f, Gate.x - 6.5f), new Vector2(Gate.x + 6.5f, EstateX1 - 1.6f) })
            {
                float len = run.y - run.x;
                Prim.Box(root, new Vector3((run.x + run.y) / 2f, 0.6f, EstateZ1 - 1.7f), new Vector3(len, 1.2f, 0.9f), hedge, true, 0.1f);
                for (float x = run.x + 1f; x < run.y; x += 2.2f)
                    Prim.Make(PrimitiveType.Sphere, root, new Vector3(x, 1.25f, EstateZ1 - 1.7f), Vector3.one * 0.4f, x % 4.4f < 2.2f ? new Color(1f, 0.4f, 0.5f) : new Color(1f, 0.85f, 0.25f), false, 0.1f);
            }
            // gold lions guarding the gate and the porch
            foreach (float sx in new[] { -7.5f, 7.5f })
            {
                LionStatue(new Vector3(Gate.x + sx, 0, EstateZ1 - 3.2f));
                LionStatue(new Vector3(Mansion.x + sx + Mathf.Sign(sx) * 7.5f, 0, Mansion.z + 11.5f));
            }
            // trees along the walls
            for (float z = EstateZ1 - 8f; z > EstateZ0 + 4f; z -= 8.5f)
            {
                if (!(z < -50f && z > -72f)) MakeTree(new Vector3(EstateX0 + 3.2f, 0, z), 1.2f, ((int)(-z)) % 10);   // west side (the garage sits in the south-west)
                MakeTree(new Vector3(EstateX1 - 3.2f, 0, z), 1.25f, ((int)(-z) + 3) % 10);
            }
            for (float x = EstateX1 - 12f; x > Mansion.x + 14f; x -= 8f) MakeTree(new Vector3(x, 0, EstateZ0 + 3f), 1.3f, ((int)x) % 10);
            // gazebo on the east lawn
            Vector3 gz = new Vector3(EstateX1 - 8f, 0, Gate.z - 12f);
            Prim.Make(PrimitiveType.Cylinder, root, gz + Vector3.up * 0.1f, new Vector3(6.6f, 0.1f, 6.6f), new Color(0.93f, 0.9f, 0.84f), false, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Prim.Make(PrimitiveType.Cylinder, root, gz + new Vector3(Mathf.Cos(a) * 2.7f, 2.1f, Mathf.Sin(a) * 2.7f), new Vector3(0.4f, 2.1f, 0.4f), Color.white, true, 0.6f);
            }
            Prim.Make(PrimitiveType.Sphere, root, gz + Vector3.up * 4.4f, new Vector3(7.2f, 1.8f, 7.2f), Gold, false, 0.9f, 1f);
            Prim.Glow(PrimitiveType.Sphere, root, gz + Vector3.up * 5.6f, Vector3.one * 0.5f, warm, 2f);
            // a bench under it
            Prim.Box(root, gz + new Vector3(0, 0.5f, 1.5f), new Vector3(2.2f, 0.15f, 0.6f), new Color(0.5f, 0.32f, 0.16f), true, 0.3f);
            PointLight(gz + Vector3.up * 3.5f, warm, 10f, 1.2f);
            // royal garden bed with an urn in front of the mansion's side lawns
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 6; i++)
                    Prim.Make(PrimitiveType.Sphere, root, new Vector3(Mansion.x + s * (16.5f + i * 0.8f), 0.25f, Mansion.z + 11.5f), Vector3.one * 0.5f, i % 2 == 0 ? new Color(1f, 0.4f, 0.5f) : new Color(1f, 0.85f, 0.25f), false, 0.1f);
        }

        // ------------------------------------------------------------------ the mansion: ground floor, first floor, balcony, stairs
        static void WallBox(Vector3 c, float x0, float x1, float y0, float y1, float z, float t, Color col)
        {
            Prim.Box(root, c + new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, z), new Vector3(x1 - x0, y1 - y0, t), col, true, 0.3f);
        }

        static void MansionHouse(Vector3 c)
        {
            var white = new Color(0.97f, 0.96f, 0.92f);
            var wood = new Color(0.35f, 0.2f, 0.1f);
            var slabCol = new Color(0.42f, 0.27f, 0.15f);
            var navy = new Color(0.08f, 0.1f, 0.22f);
            var warm = new Color(1f, 0.9f, 0.6f);
            var ice = new Color(0.75f, 0.95f, 1f);
            const float t = 0.6f, H = 8f, FL = 4.6f;     // wall thickness, wall height, first-floor level
            const float IW = 14f;                         // half width of the rooms (28 m wide)
            const float BZ = -10f, FZ = 6f;               // back and front inner walls (16 m deep)
            const float MZ = (BZ + FZ) / 2f, DEP = FZ - BZ;
            float WX = IW + 0.3f;                          // centre of the side walls
            var artCols = new[] { new Color(0.9f, 0.5f, 0.2f), new Color(0.3f, 0.6f, 0.8f), new Color(0.6f, 0.8f, 0.4f), new Color(0.85f, 0.3f, 0.4f) };

            // ---- shell
            Prim.Box(root, c + new Vector3(0, 0.05f, MZ), new Vector3(2 * IW, 0.1f, DEP), new Color(0.45f, 0.3f, 0.18f), true, 0.6f);
            // back wall, with a door on the right-hand side that leads out to the garden, the lake gate and the pier
            WallBox(c, -IW - 0.6f, 5.5f, 0, H, BZ - 0.3f, t, white);
            WallBox(c, 8.5f, IW + 0.6f, 0, H, BZ - 0.3f, t, white);
            WallBox(c, 5.5f, 8.5f, 3.6f, H, BZ - 0.3f, t, white);
            Deco(c + new Vector3(7f, 3.7f, BZ - 0.62f), new Vector3(3.4f, 0.2f, 0.1f), Gold, 0.9f, 1f);
            foreach (float dx in new[] { 5.4f, 8.6f }) Deco(c + new Vector3(dx, 1.8f, BZ - 0.62f), new Vector3(0.2f, 3.6f, 0.1f), Gold, 0.9f, 1f);
            Prim.WallText(root, "TO THE LAKE & BOAT", c + new Vector3(7f, 4.4f, BZ - 0.66f), 0.4f, Gold, Vector3.back);
            Deco(c + new Vector3(7f, 0.045f, BZ - 1.2f), new Vector3(3.4f, 0.04f, 1.2f), new Color(0.85f, 0.83f, 0.8f), 0.4f);
            foreach (float s in new[] { -1f, 1f })
                Prim.Box(root, c + new Vector3(s * WX, H / 2, MZ), new Vector3(t, H, DEP + 1.2f), white, true, 0.3f);                // side walls
            // front wall: ground-floor door and a balcony door on the first floor
            WallBox(c, -IW - 0.6f, -2.5f, 0, H, 6.3f, t, white);
            WallBox(c, 2.5f, IW + 0.6f, 0, H, 6.3f, t, white);
            WallBox(c, -2.5f, -1.8f, 0, FL, 6.3f, t, white);
            WallBox(c, 1.8f, 2.5f, 0, FL, 6.3f, t, white);
            WallBox(c, -1.8f, 1.8f, 4.2f, FL, 6.3f, t, white);
            WallBox(c, -2.5f, 2.5f, 7.4f, H, 6.3f, t, white);
            Prim.Box(root, c + new Vector3(0, H + 0.3f, MZ), new Vector3(2 * IW + 1.8f, 0.6f, DEP + 1.8f), Gold, true, 0.4f);        // roof
            Deco(c + new Vector3(0, 9.5f, MZ), new Vector3(10, 2, 8), white, 0.4f);
            Deco(c + new Vector3(0, 10.6f, MZ), new Vector3(11, 0.4f, 9), Gold, 0.9f, 1f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 8.3f, 6.95f), new Vector3(2 * IW + 1.2f, 0.12f, 0.12f), Gold, 2.4f);
            Gems.Diamond(root, c + new Vector3(0, 12.6f, MZ), 2.2f, ice, true);

            // ---- first-floor slab (with the stairwell opening) and the balcony
            float mainW = 2 * IW - 3f;
            Prim.Box(root, c + new Vector3(-1.5f, 4.4f, MZ), new Vector3(mainW, 0.4f, DEP), slabCol, true, 0.5f);
            Prim.Box(root, c + new Vector3(IW - 1.5f, 4.4f, 2.85f), new Vector3(3f, 0.4f, 6.3f), slabCol, true, 0.5f);
            const float BW = 24f;                                                                                                    // balcony width
            Prim.Box(root, c + new Vector3(0, 4.4f, 8.4f), new Vector3(BW, 0.4f, 3.6f), new Color(0.92f, 0.9f, 0.84f), true, 0.5f);
            Collide(c + new Vector3(0, 5.15f, 10.1f), new Vector3(BW, 1.1f, 0.2f));
            foreach (float sx in new[] { -BW / 2f + 0.1f, BW / 2f - 0.1f }) Collide(c + new Vector3(sx, 5.15f, 8.4f), new Vector3(0.2f, 1.1f, 3.6f));
            Deco(c + new Vector3(0, 5.7f, 10.1f), new Vector3(BW, 0.1f, 0.14f), Gold, 0.9f, 1f);
            foreach (float sx in new[] { -BW / 2f + 0.1f, BW / 2f - 0.1f }) Deco(c + new Vector3(sx, 5.7f, 8.4f), new Vector3(0.14f, 0.1f, 3.6f), Gold, 0.9f, 1f);
            for (float x = -BW / 2f + 0.1f; x <= BW / 2f; x += 2f) Deco(c + new Vector3(x, 5.1f, 10.1f), new Vector3(0.1f, 1.1f, 0.1f), Gold, 0.9f, 1f);
            for (int i = -3; i <= 3; i++)
                if (i != 0) Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(i * 3.6f, 3.6f, 9.9f), new Vector3(0.9f, 3.6f, 0.9f), Color.white, true, 0.6f);
            Deco(c + new Vector3(0, 7.2f, 8.5f), new Vector3(BW + 1f, 0.5f, 4.6f), Gold, 0.9f, 1f);                                 // balcony roof
            Deco(c + new Vector3(0, 6.9f, 10.85f), new Vector3(BW + 1f, 1.0f, 0.3f), navy, 0.5f);                                   // name fascia
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 7.45f, 10.8f), new Vector3(BW, 0.1f, 0.1f), Gold, 2.4f);
            string mname = "SHERU BHAI'S MANSION";
            Prim.WallText(root, mname, c + new Vector3(0, 6.9f, 11.02f), Prim.FitSize(mname, 17f, 0.8f), Gold, Vector3.forward);
            // front door trim and steps
            Deco(c + new Vector3(0, 4.3f, 6.68f), new Vector3(4f, 0.25f, 0.12f), Gold, 0.9f, 1f);
            foreach (float s in new[] { -1.9f, 1.9f }) Deco(c + new Vector3(s, 2.1f, 6.68f), new Vector3(0.25f, 4.2f, 0.12f), Gold, 0.9f, 1f);
            Deco(c + new Vector3(0, 0.15f, 7.6f), new Vector3(6, 0.3f, 2.2f), new Color(0.85f, 0.83f, 0.8f), 0.4f);

            // ---- windows (glow after dark): front, and both sides, on both floors
            foreach (float wy in new[] { 2.3f, 6.1f })
            {
                foreach (float wx in new[] { -12.2f, -8.6f, -5.2f, 5.2f, 8.6f, 12.2f })
                {
                    Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(wx, wy, 6.62f), new Vector3(1.6f, 1.7f, 0.05f), warm, 1.1f);
                    Deco(c + new Vector3(wx, wy + 0.9f, 6.66f), new Vector3(1.8f, 0.1f, 0.1f), Gold, 0.9f, 1f);
                    Deco(c + new Vector3(wx, wy - 0.9f, 6.66f), new Vector3(1.8f, 0.1f, 0.1f), Gold, 0.9f, 1f);
                }
                foreach (float sx in new[] { -WX - 0.32f, WX + 0.32f })
                    foreach (float wz in new[] { -7.5f, -3.5f, 0.5f, 4f })
                        Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(sx, wy, wz), new Vector3(0.05f, 1.7f, 1.6f), warm, 1.0f);
            }

            // ---- staircase to the first floor (back right corner, climbing towards the back wall)
            const int steps = 20; const float rise = 0.23f, run = 0.27f;
            float sxc = IW - 1.6f;
            for (int i = 1; i <= steps; i++)
            {
                float top = i * rise;
                Prim.Box(root, c + new Vector3(sxc, top / 2f, -0.5f - (i - 0.5f) * run), new Vector3(2.8f, top, run), i % 2 == 0 ? new Color(0.5f, 0.33f, 0.18f) : new Color(0.58f, 0.4f, 0.22f), true, 0.4f);
            }
            Deco(c + new Vector3(sxc, 0.9f, -0.3f), new Vector3(2.8f, 1.8f, 0.05f), new Color(0.3f, 0.2f, 0.1f), 0.3f);
            Collide(c + new Vector3(IW - 3f, 5.15f, -2.4f), new Vector3(0.12f, 1.1f, 4.2f));                                       // rails round the stairwell
            Deco(c + new Vector3(IW - 3f, 5.7f, -2.4f), new Vector3(0.1f, 0.1f, 4.2f), Gold, 0.9f, 1f);
            Collide(c + new Vector3(IW - 1.5f, 5.15f, -0.3f), new Vector3(3f, 1.1f, 0.12f));
            Deco(c + new Vector3(IW - 1.5f, 5.7f, -0.3f), new Vector3(3f, 0.1f, 0.1f), Gold, 0.9f, 1f);

            // ---- ground floor: great hall
            Deco(c + new Vector3(0, 0.11f, -1.5f), new Vector3(3.4f, 0.02f, 14f), new Color(0.6f, 0.08f, 0.1f), 0.1f);          // red carpet
            float bz = -7.2f;                                                                                                       // king bed near the back wall
            Prim.Box(root, c + new Vector3(0, 0.3f, bz), new Vector3(4f, 0.6f, 4.6f), wood, true, 0.4f);
            Deco(c + new Vector3(0, 0.78f, bz), new Vector3(3.7f, 0.36f, 4.3f), Color.white, 0.2f);
            Deco(c + new Vector3(0, 1.0f, bz + 0.9f), new Vector3(3.7f, 0.14f, 2.7f), new Color(0.7f, 0.1f, 0.2f), 0.2f);
            Deco(c + new Vector3(-0.9f, 1.04f, bz - 1.6f), new Vector3(1.3f, 0.28f, 0.8f), new Color(1f, 0.85f, 0.85f), 0.2f);
            Deco(c + new Vector3(0.9f, 1.04f, bz - 1.6f), new Vector3(1.3f, 0.28f, 0.8f), new Color(1f, 0.85f, 0.85f), 0.2f);
            Deco(c + new Vector3(0, 1.3f, bz - 2.35f), new Vector3(4.2f, 2f, 0.3f), wood, 0.5f);
            Prim.WallText(root, "BED - SLEEP & SAVE", c + new Vector3(0, 3.4f, BZ + 0.04f), 0.6f, Gold, Vector3.forward);
            BedPos = c + new Vector3(0, 1.05f, bz + 0.2f);
            var blue = new Color(0.15f, 0.25f, 0.55f);                                                                              // lounge (left)
            Prim.Box(root, c + new Vector3(-12.3f, 0.3f, 0f), new Vector3(1.2f, 0.6f, 3.8f), blue, true, 0.3f);
            Deco(c + new Vector3(-12.85f, 0.85f, 0f), new Vector3(0.3f, 1f, 3.8f), blue, 0.3f);
            Prim.Box(root, c + new Vector3(-9.6f, 0.22f, 0f), new Vector3(0.9f, 0.45f, 1.9f), new Color(0.4f, 0.25f, 0.12f), true, 0.6f);
            Prim.Box(root, c + new Vector3(-10.2f, 0.3f, 3.2f), new Vector3(1.2f, 0.6f, 1.2f), blue, true, 0.3f);
            Prim.Box(root, c + new Vector3(-10.2f, 0.3f, -3.2f), new Vector3(1.2f, 0.6f, 1.2f), blue, true, 0.3f);
            Prim.Box(root, c + new Vector3(-12.3f, 0.3f, -6.5f), new Vector3(1.2f, 0.6f, 2.6f), blue, true, 0.3f);
            // dining table and chairs (right)
            Prim.Box(root, c + new Vector3(8.2f, 0.5f, 1.2f), new Vector3(1.8f, 1f, 5f), new Color(0.4f, 0.25f, 0.12f), true, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float z = -0.6f + (i % 3) * 2.4f; float x = i < 3 ? 6.7f : 9.7f;
                Prim.Box(root, c + new Vector3(x, 0.3f, z), new Vector3(0.7f, 0.6f, 0.7f), new Color(0.55f, 0.3f, 0.15f), true, 0.4f);
            }
            for (int i = 0; i < 4; i++) Deco(c + new Vector3(8.2f + (i % 2 - 0.5f) * 0.8f, 1.1f, -0.3f + i * 1.0f), new Vector3(0.28f, 0.2f, 0.28f), new Color(1f, 0.3f, 0.2f), 0.9f);
            // ground-floor chandeliers hung from the first-floor slab
            foreach (float chx in new[] { -8f, 0f, 8f })
            {
                Deco(c + new Vector3(chx, 3.95f, 0.5f), new Vector3(0.06f, 0.5f, 0.06f), Gold, 0.9f, 1f);
                Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(chx, 3.55f, 0.5f), Vector3.one * 0.7f, Gold, false, 0.95f, 1f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(chx + Mathf.Cos(a) * 0.8f, 3.45f, 0.5f + Mathf.Sin(a) * 0.8f), Vector3.one * 0.2f, new Color(1f, 0.97f, 0.8f), false, 1f);
                }
                PointLight(c + new Vector3(chx, 3.2f, 0.5f), new Color(1f, 0.92f, 0.75f), 12f, 1.8f);
            }
            PointLight(c + new Vector3(0, 2.5f, bz), new Color(1f, 0.8f, 0.6f), 8f, 1.0f);
            // paintings and lion statues
            foreach (float py in new[] { 2.5f, 6.8f })
                for (int i = 0; i < 2; i++)
                {
                    float pz = i == 0 ? -4.5f : 2.5f;
                    Deco(c + new Vector3(-IW + 0.2f, py, pz), new Vector3(0.1f, 1.7f, 2.4f), Gold, 0.9f, 1f);
                    Deco(c + new Vector3(-IW + 0.26f, py, pz), new Vector3(0.06f, 1.4f, 2.1f), artCols[i + (py > 5f ? 2 : 0)], 0.3f);
                    if (py < 5f)
                    {
                        float x = i == 0 ? -8f : 12f;                      // (the right-hand one is moved clear of the back door)
                        Deco(c + new Vector3(x, py, BZ + 0.2f), new Vector3(2.4f, 1.7f, 0.1f), Gold, 0.9f, 1f);
                        Deco(c + new Vector3(x, py, BZ + 0.26f), new Vector3(2.1f, 1.4f, 0.06f), artCols[i], 0.3f);
                    }
                }
            for (int s = -1; s <= 1; s += 2)
            {
                var sp = c + new Vector3(s * 3.4f, 0, 4.8f);
                Prim.Box(root, sp + Vector3.up * 0.5f, new Vector3(0.9f, 1f, 0.9f), new Color(0.85f, 0.85f, 0.85f), true, 0.5f);
                Prim.Make(PrimitiveType.Capsule, root, sp + Vector3.up * 1.6f, new Vector3(0.5f, 0.55f, 0.5f), Gold, false, 0.9f, 1f);
                Prim.Make(PrimitiveType.Sphere, root, sp + Vector3.up * 2.35f, Vector3.one * 0.45f, Gold, false, 0.9f, 1f);
            }
            Zones.Add(new Zone { pos = c + new Vector3(0, 0, bz + 3f), radius = 3.8f, prompt = "SLEEP", action = GameManager.Rest });

            // ---- first floor: royal lounge, library, billiards, throne, balcony over the town
            Deco(c + new Vector3(-2f, 4.615f, -1f), new Vector3(13.4f, 0.01f, 9.2f), Gold, 0.6f, 0.6f);
            Deco(c + new Vector3(-2f, 4.625f, -1f), new Vector3(13f, 0.02f, 8.8f), new Color(0.12f, 0.15f, 0.45f), 0.1f);
            var maroon = new Color(0.6f, 0.1f, 0.2f);
            Prim.Box(root, c + new Vector3(-12.3f, 4.9f, 0.3f), new Vector3(1.2f, 0.6f, 3.8f), maroon, true, 0.3f);
            Deco(c + new Vector3(-12.85f, 5.45f, 0.3f), new Vector3(0.3f, 1f, 3.8f), maroon, 0.3f);
            Prim.Box(root, c + new Vector3(-8.0f, 4.9f, 3.8f), new Vector3(3.6f, 0.6f, 1.2f), maroon, true, 0.3f);
            Prim.Box(root, c + new Vector3(-8.0f, 4.82f, 0.3f), new Vector3(1.8f, 0.45f, 1.1f), new Color(0.4f, 0.25f, 0.12f), true, 0.6f);
            // bookshelves with books along the back wall
            Prim.Box(root, c + new Vector3(-8.5f, 6.1f, BZ + 0.25f), new Vector3(9.6f, 3f, 0.5f), new Color(0.28f, 0.17f, 0.09f), true, 0.4f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 17; i++)
                    Deco(c + new Vector3(-12.8f + i * 0.55f, 5.35f + row * 0.9f, BZ + 0.55f), new Vector3(0.36f, 0.7f, 0.3f), artCols[(i + row) % artCols.Length] * 0.9f, 0.2f);
            // billiard table
            Prim.Box(root, c + new Vector3(-1f, 5.25f, -5.5f), new Vector3(2.4f, 1.3f, 4.4f), new Color(0.3f, 0.18f, 0.09f), true, 0.5f);
            Prim.Box(root, c + new Vector3(-1f, 5.93f, -5.5f), new Vector3(2.0f, 0.06f, 4.0f), new Color(0.05f, 0.45f, 0.2f), false, 0.1f);
            Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(-1.3f, 6.03f, -5.0f), Vector3.one * 0.15f, Color.white, false, 0.9f);
            Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(-0.8f, 6.03f, -6.2f), Vector3.one * 0.15f, new Color(0.9f, 0.1f, 0.1f), false, 0.9f);
            // golden throne
            Prim.Box(root, c + new Vector3(6f, 5.05f, BZ + 0.8f), new Vector3(1.4f, 0.9f, 1.2f), Gold, true, 0.9f, 1f);
            Deco(c + new Vector3(6f, 6.1f, BZ + 0.35f), new Vector3(1.4f, 2.3f, 0.2f), Gold, 0.9f, 1f);
            Deco(c + new Vector3(6f, 4.65f, BZ + 0.9f), new Vector3(2.2f, 0.06f, 2.0f), new Color(0.65f, 0.05f, 0.15f), 0.1f);
            Gems.Diamond(root, c + new Vector3(6f, 7.5f, BZ + 0.35f), 0.5f, ice, true);
            // telescope on the balcony
            Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(5.6f, 5.3f, 9.4f), new Vector3(0.1f, 0.7f, 0.1f), new Color(0.15f, 0.15f, 0.18f), false, 0.5f, 0.6f);
            var tube = Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(5.6f, 6.1f, 9.55f), new Vector3(0.22f, 0.7f, 0.22f), Gold, false, 0.9f, 1f);
            tube.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
            // lights and chandeliers of the first floor
            foreach (float chx in new[] { -7f, 0f, 7f })
            {
                PointLight(c + new Vector3(chx, 7.2f, 0.5f), new Color(1f, 0.92f, 0.75f), 14f, 1.8f);
                Deco(c + new Vector3(chx, 7.5f, 0.5f), new Vector3(0.06f, 1f, 0.06f), Gold, 0.9f, 1f);
                Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(chx, 6.6f, 0.5f), Vector3.one * 0.9f, Gold, false, 0.95f, 1f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Prim.Make(PrimitiveType.Sphere, root, c + new Vector3(chx + Mathf.Cos(a) * 0.9f, 6.4f, 0.5f + Mathf.Sin(a) * 0.9f), Vector3.one * 0.22f, new Color(1f, 0.97f, 0.8f), false, 1f);
                }
                Gems.Diamond(root, c + new Vector3(chx, 6.0f, 0.5f), 0.8f, ice, true);
            }
            PointLight(c + new Vector3(0, 6.3f, 9f), new Color(1f, 0.9f, 0.7f), 12f, 1.4f);
        }
    }
}
