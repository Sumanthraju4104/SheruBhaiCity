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
                case VehicleKind.Tractor: case VehicleKind.CivTractor:
                    return "engine_tractor";
                case VehicleKind.SpeedBoat:
                    return "engine_marine";
                case VehicleKind.Helicopter:
                    return "engine_heli";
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
                clip = SynthEngine(file);   // made in code, not from a recording
                engines[file] = clip;
            }
            return clip;
        }

        /// <summary>One engine voice per family: a base note, how many overtones, how fast they fall off, and the rough "lumpy" pulse.</summary>
        static AudioClip SynthEngine(string key)
        {
            float baseHz, rolloff, pulseAmt;
            int harmonics;
            switch (key)
            {
                case "engine_bike":   baseHz = 130f; harmonics = 6;  rolloff = 0.9f; pulseAmt = 0.25f; break;   // high, buzzy
                case "engine_sports": baseHz = 90f;  harmonics = 10; rolloff = 0.8f; pulseAmt = 0.30f; break;   // growly
                case "engine_race":   baseHz = 110f; harmonics = 12; rolloff = 0.7f; pulseAmt = 0.35f; break;   // loud and raw
                case "engine_tractor": baseHz = 36f; harmonics = 9;  rolloff = 1.3f; pulseAmt = 0.50f; break;   // slow diesel knock
                case "engine_marine":  baseHz = 60f; harmonics = 6;  rolloff = 1.0f; pulseAmt = 0.20f; break;   // outboard drone
                case "engine_heli":    baseHz = 120f; harmonics = 4; rolloff = 1.5f; pulseAmt = 0.60f; break;   // turbine whine with rotor chop
                default:              baseHz = 70f;  harmonics = 8;  rolloff = 1.1f; pulseAmt = 0.15f; break;   // deep car
            }
            const int rate = 22050;
            const float len = 0.5f;                       // a 0.5 s loop
            // every frequency is a whole number of cycles in the 0.5 s loop, so it joins with no click
            float f = Mathf.Round(baseHz / 4f) * 4f;      // a multiple of 4 Hz (so f/2 also fits)
            int n = (int)(rate * len);
            var rng = new System.Random(key.GetHashCode());   // the same sound every time the game runs
            var amp = new float[harmonics + 1];
            var phase = new float[harmonics + 1];
            for (int h = 1; h <= harmonics; h++)
            {
                // each overtone gets its own level and phase: this gives the rough, uneven texture of a real engine
                amp[h] = (float)(0.6 + 0.8 * rng.NextDouble()) / Mathf.Pow(h, rolloff);
                phase[h] = (float)(rng.NextDouble() * 2.0 * Mathf.PI);
            }
            // intake and mechanical hiss: white noise smoothed with a wrap-around filter, so the loop still joins
            var hiss = new float[n];
            for (int i = 0; i < n; i++) hiss[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            for (int pass = 0; pass < 3; pass++)
            {
                var sm = new float[n];
                for (int i = 0; i < n; i++)
                    sm[i] = (hiss[(i + n - 2) % n] + hiss[(i + n - 1) % n] + hiss[i] + hiss[(i + 1) % n] + hiss[(i + 2) % n]) * 0.2f;
                hiss = sm;
            }
            // exhaust resonance: the overtones near this frequency are louder, which gives the engine its colour
            float formant = key == "engine_bike" ? 900f : key == "engine_race" ? 600f : 380f;
            var data = new float[n];
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                // combustion: a sharp burst four times per loop, with a deep rumble at half the firing note
                float fire = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 4f * t)), 4f);
                float s = 0f;
                for (int h = 1; h <= harmonics; h++)
                {
                    float hz = f * h;
                    float res = 1f / (1f + Mathf.Pow((hz - formant) / (formant * 0.6f), 2f));   // resonance around the formant
                    s += amp[h] * (0.4f + res) * Mathf.Sin(2f * Mathf.PI * hz * t + phase[h]);
                }
                float rumble = Mathf.Sin(2f * Mathf.PI * (f / 2f) * t) * 0.6f * pulseAmt * 3f;
                float v = s * (0.3f + 0.7f * fire) + rumble * fire + hiss[i] * (0.15f + 0.5f * fire) * pulseAmt * 4f;
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            // normalise so every engine has the same loudness before the volume settings apply
            float gain = peak > 0f ? 0.95f / peak : 1f;   // full scale: the volume is set in the vehicle, not here
            for (int i = 0; i < n; i++) data[i] *= gain;
            var c = AudioClip.Create(key, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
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
