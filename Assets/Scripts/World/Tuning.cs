using UnityEngine;

namespace SheruBhai
{
    /// <summary>Car customisation: paint, neon underglow, wheel rims and spoiler. Saved per vehicle type.</summary>
    public static class Tuning
    {
        public static readonly string[] PaintNames = { "Stock", "Crimson", "Midnight", "Pearl White", "Royal Blue", "Lime", "Hot Pink", "Sunset Orange", "Violet", "Gold" };
        public static readonly Color[] Paints =
        {
            Color.white, new Color(0.8f, 0.08f, 0.1f), new Color(0.03f, 0.03f, 0.06f), new Color(0.95f, 0.95f, 0.97f), new Color(0.1f, 0.3f, 0.85f),
            new Color(0.3f, 0.85f, 0.15f), new Color(1f, 0.25f, 0.6f), new Color(1f, 0.5f, 0.05f), new Color(0.5f, 0.15f, 0.8f), new Color(1f, 0.78f, 0.15f)
        };
        public static readonly string[] NeonNames = { "Off", "Cyan", "Pink", "Lime", "Red", "Purple", "White", "Gold" };
        public static readonly Color[] Neons =
        {
            Color.black, new Color(0.1f, 0.9f, 1f), new Color(1f, 0.2f, 0.7f), new Color(0.3f, 1f, 0.2f), new Color(1f, 0.1f, 0.1f),
            new Color(0.6f, 0.2f, 1f), Color.white, new Color(1f, 0.75f, 0.1f)
        };
        public static readonly string[] WheelNames = { "Stock", "Chrome", "Gold", "Red", "Black" };
        public static readonly Color[] Wheels =
        {
            Color.white, new Color(0.88f, 0.9f, 0.95f), new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.1f, 0.1f), new Color(0.06f, 0.06f, 0.07f)
        };
        public const int PaintCost = 400, NeonCost = 600, WheelCost = 500, SpoilerCost = 1000;

        static readonly System.Collections.Generic.Dictionary<int, int[]> data = new System.Collections.Generic.Dictionary<int, int[]>();

        public static bool Customisable(VehicleKind k)
        {
            return k == VehicleKind.GoldCar || k == VehicleKind.DiamondCar || k == VehicleKind.Limo || k == VehicleKind.Suv || (int)k >= 20 && (int)k < 30;
        }

        /// <summary>[paint, neon, wheels, spoiler]</summary>
        public static int[] Get(VehicleKind k)
        {
            if (data.TryGetValue((int)k, out var a)) return a;
            a = new int[4];
            var parts = PlayerPrefs.GetString("sb_tune_" + (int)k, "").Split(',');
            for (int i = 0; i < 4 && i < parts.Length; i++) int.TryParse(parts[i], out a[i]);
            data[(int)k] = a;
            return a;
        }

        static void Save(VehicleKind k)
        {
            var a = Get(k);
            PlayerPrefs.SetString("sb_tune_" + (int)k, a[0] + "," + a[1] + "," + a[2] + "," + a[3]);
            PlayerPrefs.Save();
        }

        public static int Cost(VehicleKind k, int what)
        {
            if (what == 0) return PaintCost;
            if (what == 1) return NeonCost;
            if (what == 2) return WheelCost;
            return Get(k)[3] == 0 ? SpoilerCost : 0;
        }

        public static string Label(VehicleKind k, int what)
        {
            var a = Get(k);
            switch (what)
            {
                case 0: return "PAINT:  " + PaintNames[a[0]] + "   (" + PaintCost + ")";
                case 1: return "NEON UNDERGLOW:  " + NeonNames[a[1]] + "   (" + NeonCost + ")";
                case 2: return "WHEELS:  " + WheelNames[a[2]] + "   (" + WheelCost + ")";
                default: return "SPOILER:  " + (a[3] == 0 ? "Off   (" + SpoilerCost + ")" : "On   (tap to remove)");
            }
        }

        /// <summary>Move one setting on to its next option (the caller has already charged the cost).</summary>
        public static void Cycle(Vehicle v, int what)
        {
            var a = Get(v.def.kind);
            if (what == 0) a[0] = (a[0] + 1) % Paints.Length;
            else if (what == 1) a[1] = (a[1] + 1) % Neons.Length;
            else if (what == 2) a[2] = (a[2] + 1) % Wheels.Length;
            else a[3] = a[3] == 0 ? 1 : 0;
            Save(v.def.kind);
            Apply(v);
        }

        public static void Apply(Vehicle v)
        {
            if (v == null || !Customisable(v.def.kind)) return;
            var a = Get(v.def.kind);

            // paint
            if (v.bodyOrig == null) { v.bodyOrig = new Material[v.body.Count]; for (int i = 0; i < v.body.Count; i++) v.bodyOrig[i] = v.body[i].sharedMaterial; }
            for (int i = 0; i < v.body.Count; i++)
                v.body[i].sharedMaterial = a[0] == 0 ? v.bodyOrig[i] : Mat.Get(Paints[a[0]], 0.9f, 0.85f);

            // wheel rims
            if (v.rimOrig == null) { v.rimOrig = new Material[v.rims.Count]; for (int i = 0; i < v.rims.Count; i++) v.rimOrig[i] = v.rims[i].sharedMaterial; }
            for (int i = 0; i < v.rims.Count; i++)
                v.rims[i].sharedMaterial = a[2] == 0 ? v.rimOrig[i] : Mat.Get(Wheels[a[2]], 0.85f, 1f);

            var bc = v.GetComponent<BoxCollider>();
            float len = bc != null ? bc.size.z : 4.2f, wid = bc != null ? bc.size.x : 2f;

            // neon underglow: glowing slab under the car plus a light that colours the road
            var old = v.transform.Find("Neon");
            if (old != null) Object.Destroy(old.gameObject);
            if (a[1] > 0)
            {
                var n = new GameObject("Neon").transform;
                n.SetParent(v.transform, false);
                Prim.Glow(PrimitiveType.Cube, n, new Vector3(0, 0.1f, 0), new Vector3(wid - 0.25f, 0.02f, len * 0.85f), Neons[a[1]], 3f);
                var lg = new GameObject("NeonLight").AddComponent<Light>();
                lg.transform.SetParent(n, false);
                lg.transform.localPosition = new Vector3(0, 0.45f, 0);
                lg.type = LightType.Point;
                lg.color = Neons[a[1]];
                lg.range = 7f;
                lg.intensity = 2.5f;
                lg.shadows = LightShadows.None;
            }

            // spoiler on the boot
            var oldS = v.transform.Find("Spoiler");
            if (oldS != null) Object.Destroy(oldS.gameObject);
            if (a[3] > 0 && bc != null)
            {
                var s = new GameObject("Spoiler").transform;
                s.SetParent(v.transform, false);
                float rear = bc.center.z - bc.size.z * 0.5f, top = bc.center.y + bc.size.y * 0.5f;
                var dark = new Color(0.05f, 0.05f, 0.07f);
                var gold = new Color(1f, 0.8f, 0.2f);
                foreach (float x in new[] { -0.6f, 0.6f }) Prim.Box(s, new Vector3(x, top - 0.1f, rear + 0.4f), new Vector3(0.07f, 0.35f, 0.1f), dark, false, 0.8f, 0.6f);
                Prim.Box(s, new Vector3(0, top + 0.1f, rear + 0.3f), new Vector3(wid * 0.92f, 0.07f, 0.5f), dark, false, 0.9f, 0.7f);
                Prim.Box(s, new Vector3(0, top + 0.145f, rear + 0.3f), new Vector3(wid * 0.92f, 0.015f, 0.1f), gold, false, 0.9f, 1f);
                foreach (float x in new[] { -wid * 0.46f, wid * 0.46f }) Prim.Box(s, new Vector3(x, top + 0.1f, rear + 0.3f), new Vector3(0.05f, 0.2f, 0.55f), dark, false, 0.8f, 0.6f);
            }
        }
    }
}
