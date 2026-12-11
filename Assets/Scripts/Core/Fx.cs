using UnityEngine;

namespace SheruBhai
{
    /// <summary>Tiny visual effects built from primitives.</summary>
    public static class Fx
    {
        public static void Tracer(Vector3 a, Vector3 b, Color c)
        {
            float len = Vector3.Distance(a, b);
            if (len < 1f) return;
            var g = Prim.Make(PrimitiveType.Cube, null, (a + b) * 0.5f, new Vector3(0.04f, 0.04f, len), c, false, 0.1f, 0f, "Tracer");
            g.transform.rotation = Quaternion.LookRotation(b - a);
            Object.Destroy(g, 0.06f);
        }

        public static void Spark(Vector3 p, Color c, float size = 0.2f)
        {
            var g = Prim.Make(PrimitiveType.Sphere, null, p, Vector3.one * size, c, false, 0.1f, 0f, "Spark");
            Object.Destroy(g, 0.1f);
        }

        public static void Flash(Vector3 p)
        {
            var g = Prim.Make(PrimitiveType.Sphere, null, p, Vector3.one * 0.28f, new Color(1f, 0.85f, 0.3f), false, 0f, 0f, "Flash");
            Object.Destroy(g, 0.04f);
        }
    }

    /// <summary>Procedurally generated sound effects (no audio files needed).</summary>
    public static class Sfx
    {
        static AudioClip shot, boom, hit, cash, click, ouch, horn, engine;
        static readonly System.Collections.Generic.Dictionary<string, AudioClip> engines = new System.Collections.Generic.Dictionary<string, AudioClip>();

        /// <summary>Loads a real recording from Assets/Resources/Audio (null if missing, so the synthesized fallback is used).</summary>
        static AudioClip Recording(string name) { return Resources.Load<AudioClip>("Audio/" + name); }

        /// <summary>Which recording a vehicle uses for its engine. Null = the generated tone.</summary>
        static string EngineFile(VehicleKind k)
        {
            switch (k)
            {
                case VehicleKind.RoyalEnfield: case VehicleKind.SportBike: case VehicleKind.CruiserBike:
                case VehicleKind.SheruBike: case VehicleKind.CivBike:
                    return "engine_bike";
                case VehicleKind.GoldCar: case VehicleKind.DiamondCar:
                    return "engine_sports";
                case VehicleKind.RareMaharaja: case VehicleKind.RareBlackPearl: case VehicleKind.RareEmerald:
                case VehicleKind.RareVega: case VehicleKind.RarePlatinum:
                    return "engine_race";
                case VehicleKind.Limo: case VehicleKind.Suv: case VehicleKind.CivCar:
                    return "engine_car";
                default:
                    return null;
            }
        }

        static AudioClip Noise(string name, float len, float decay, float smooth, float freq = 0f)
        {
            int rate = 22050;
            int n = (int)(rate * len);
            var data = new float[n];
            float prev = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-decay * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * smooth + noise * (1f - smooth);
                float tone = freq > 0f ? Mathf.Sin(2f * Mathf.PI * freq * t * (1f - t)) : 0f;
                data[i] = (prev * 1.6f + tone * 0.5f) * env;
            }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip Tone(string name, float len, float f0, float f1)
        {
            int rate = 22050;
            int n = (int)(rate * len);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * (i / (float)rate)) * (1f - t) * 0.5f;
            }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static void Play(AudioClip c, Vector3 p, float vol)
        {
            if (c != null) AudioSource.PlayClipAtPoint(c, p, vol);
        }

        public static void Shot(Vector3 p, bool heavy = false)
        {
            if (shot == null) shot = Noise("shot", 0.16f, 28f, 0.55f);
            if (boom == null) boom = Noise("boom", 0.3f, 14f, 0.8f, 90f);
            Play(heavy ? boom : shot, p, heavy ? 0.9f : 0.6f);
        }

        public static void Hit(Vector3 p)
        {
            if (hit == null) hit = Noise("hit", 0.07f, 40f, 0.3f);
            Play(hit, p, 0.4f);
        }

        public static void Cash(Vector3 p)
        {
            if (cash == null) cash = Tone("cash", 0.25f, 900f, 1500f);
            Play(cash, p, 0.7f);
        }

        public static void Click(Vector3 p)
        {
            if (click == null) click = Tone("click", 0.05f, 700f, 500f);
            Play(click, p, 0.5f);
        }

        /// <summary>Two-tone car horn.</summary>
        public static void Horn(Vector3 p)
        {
            if (horn == null) horn = Recording("horn");
            if (horn == null)
            {
                int rate = 22050, n = (int)(rate * 0.7f);
                var data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.7f - t) / 0.08f);
                    float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 420f * t)), b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 530f * t));
                    data[i] = (a + b) * 0.18f * env;
                }
                horn = AudioClip.Create("horn", n, 1, rate, false);
                horn.SetData(data, 0);
            }
            Play(horn, p, 1f);
        }

        /// <summary>Seamless engine loop (60 Hz base with harmonics); the pitch is changed with speed.</summary>
        public static AudioClip EngineLoop(VehicleKind kind)
        {
            string file = EngineFile(kind);
            if (file == null) return EngineLoop();
            if (!engines.TryGetValue(file, out var clip) || clip == null)
            {
                clip = Recording(file);
                if (clip == null) return EngineLoop();
                engines[file] = clip;
            }
            return clip;
        }

        public static AudioClip EngineLoop()
        {
            if (engine == null)
            {
                int rate = 22050, n = rate / 2;      // 0.5 s = exactly 30 cycles of 60 Hz
                var data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)rate;
                    float s = 0f;
                    for (int h = 1; h <= 7; h++) s += Mathf.Sin(2f * Mathf.PI * 60f * h * t) / h;
                    s *= 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 120f * t);
                    data[i] = s * 0.35f;
                }
                engine = AudioClip.Create("engine", n, 1, rate, false);
                engine.SetData(data, 0);
            }
            return engine;
        }

        public static void Ouch(Vector3 p)
        {
            if (ouch == null) ouch = Tone("ouch", 0.3f, 300f, 90f);
            Play(ouch, p, 0.8f);
        }
    }
}
