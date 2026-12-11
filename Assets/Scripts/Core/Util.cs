using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SheruBhai
{
    public static class Layers
    {
        public const int Characters = 6;  // players, enemies, guards, vehicles
        public const int Minimap = 5;     // minimap blips (hidden from the main camera)
    }

    /// <summary>Shared material cache so hundreds of primitives batch well on mobile.</summary>
    public static class Mat
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material template;

        public static Material Get(Color c, float smooth = 0.2f, float metal = 0f)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + smooth.ToString("F2") + metal.ToString("F2");
            if (cache.TryGetValue(key, out var m) && m != null) return m;

            if (template == null)
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                if (rp != null) template = rp.defaultMaterial;
                if (template == null)
                {
                    var s = Shader.Find("Universal Render Pipeline/Lit");
                    if (s == null) s = Shader.Find("Standard");
                    template = new Material(s);
                }
            }
            m = new Material(template);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            cache[key] = m;
            return m;
        }

        /// <summary>Glossy material that also glows (windows, neon signs, gems, lights). Works with bloom.</summary>
        public static Material Glow(Color c, float intensity = 1.5f, float smooth = 0.9f, float metal = 0.2f)
        {
            string key = "GLOW" + ColorUtility.ToHtmlStringRGBA(c) + intensity.ToString("F2") + smooth.ToString("F2") + metal.ToString("F2");
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Get(c, smooth, metal));
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            cache[key] = m;
            return m;
        }
    }

    public static class Prim
    {
        public static GameObject Make(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color col,
            bool collider = false, float smooth = 0.2f, float metal = 0f, string name = null)
        {
            var g = GameObject.CreatePrimitive(t);
            if (name != null) g.name = name;
            if (!collider)
            {
                var c = g.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = Mat.Get(col, smooth, metal);
            return g;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 scale, Color col, bool collider = true, float smooth = 0.2f, float metal = 0f)
            => Make(PrimitiveType.Cube, parent, pos, scale, col, collider, smooth, metal);

        /// <summary>A primitive with a glowing material (no collider).</summary>
        public static GameObject Glow(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color col, float intensity = 1.5f)
        {
            var g = Make(t, parent, pos, scale, col, false);
            g.GetComponent<Renderer>().sharedMaterial = Mat.Glow(col, intensity);
            return g;
        }

        static Material labelMat;
        /// <summary>The default font shader ignores depth (text shows through walls). This one is depth-tested.</summary>
        static Material LabelMaterial(Font font)
        {
            if (labelMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) return font.material;
                labelMat = new Material(sh) { name = "LabelDepth" };
                labelMat.mainTexture = font.material.mainTexture;
            }
            return labelMat;
        }

        /// <summary>World-space text label (TextMesh). Readable when looked at from the -Z side.</summary>
        public static GameObject Label(Transform parent, string text, Vector3 pos, float size, Color color, float yaw = 0f)
        {
            var g = new GameObject("Label_" + text);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tm = g.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size * 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.fontStyle = FontStyle.Bold;
            if (font != null)
            {
                tm.font = font;
                g.GetComponent<MeshRenderer>().sharedMaterial = LabelMaterial(font);
            }
            g.AddComponent<LabelFace>();      // only drawn from the side it can be read from (never mirrored, never through a wall)
            return g;
        }

        /// <summary>Text painted on a wall: it reads correctly for anyone standing on the 'outward' side and is invisible from behind.</summary>
        public static GameObject WallText(Transform parent, string text, Vector3 pos, float size, Color color, Vector3 outward)
        {
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.001f) outward = Vector3.back;
            outward.Normalize();
            var rot = Quaternion.LookRotation(-outward, Vector3.up);
            // a dark navy plate with gold edges behind the lettering, so the text is readable on any wall colour
            string[] lines = text.Split('\n');
            int longest = 1;
            foreach (var l in lines) longest = Mathf.Max(longest, l.Length);
            float pw = 0.82f * size * longest + size * 0.9f, ph = size * 1.05f * lines.Length + size * 0.5f;
            var plate = new GameObject("Plate");
            plate.transform.SetParent(parent, false);
            plate.transform.position = parent.TransformPoint(pos);
            plate.transform.rotation = rot;
            Box(plate.transform, Vector3.zero, new Vector3(pw, ph, 0.02f), new Color(0.99f, 0.95f, 0.82f), false, 0.3f);          // ivory plate
            var frameCol = new Color(0.42f, 0.24f, 0.08f);
            foreach (float sy in new[] { -1f, 1f })
                Box(plate.transform, new Vector3(0, sy * (ph / 2f), -0.012f), new Vector3(pw + 0.1f, 0.07f, 0.02f), frameCol, false, 0.5f);
            foreach (float sx in new[] { -1f, 1f })
                Box(plate.transform, new Vector3(sx * (pw / 2f), 0, -0.012f), new Vector3(0.07f, ph, 0.02f), frameCol, false, 0.5f);
            color = new Color(0.38f, 0.05f, 0.1f);                                                                          // deep maroon lettering
            return Label(parent, text, pos + outward * 0.02f, size, color, rot.eulerAngles.y);
        }

        /// <summary>Biggest label size that makes the text fit inside a w x h panel (characters are about 0.82 x size wide).</summary>
        public static float FitSize(string text, float w, float h)
        {
            string[] lines = text.Split('\n');
            int longest = 1;
            foreach (var l in lines) longest = Mathf.Max(longest, l.Length);
            return Mathf.Min(w / (0.82f * longest), h / (1.05f * lines.Length));
        }

        /// <summary>
        /// A proper signboard on two posts (so no text floats in the air). 'outward' is the way the front faces.
        /// Pass bothSides to print the text on the back as well, so it reads from either direction.
        /// </summary>
        public static GameObject Board(Transform parent, Vector3 basePos, Vector3 outward, float w, float h, string text, Color textColor, bool bothSides = false, float postH = 1.2f)
        {
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.001f) outward = Vector3.back;
            var g = new GameObject("Board_" + text);
            g.transform.SetParent(parent, false);
            g.transform.position = basePos;
            g.transform.rotation = Quaternion.LookRotation(-outward.normalized, Vector3.up);   // its front (-Z side) faces outward
            // one clean scheme for every sign: deep navy board, gold trim, cream lettering
            // (warning signs, in red, get a dark red board with white lettering)
            bool warn = textColor.r > 0.85f && textColor.g < 0.45f && textColor.b < 0.4f;
            var panel = warn ? new Color(1f, 0.82f, 0.1f) : new Color(0.99f, 0.95f, 0.82f);                 // ivory (warning: hazard yellow)
            var frame = warn ? new Color(0.6f, 0.05f, 0.05f) : new Color(0.42f, 0.24f, 0.08f);            // wooden frame (warning: red)
            textColor = warn ? new Color(0.12f, 0.02f, 0.02f) : new Color(0.38f, 0.05f, 0.1f);            // maroon lettering (warning: near black)
            var gold = new Color(1f, 0.8f, 0.2f);
            float cy = postH + h / 2f;
            foreach (float sx in new[] { -1f, 1f })
                Box(g.transform, new Vector3(sx * (w / 2f - 0.2f), (postH + h) / 2f, 0), new Vector3(0.14f, postH + h, 0.14f), new Color(0.3f, 0.2f, 0.1f), true, 0.2f);
            Box(g.transform, new Vector3(0, cy, 0), new Vector3(w, h, 0.12f), panel, true, 0.4f);
            foreach (float sy in new[] { -1f, 1f })
                Box(g.transform, new Vector3(0, cy + sy * (h / 2f), 0), new Vector3(w + 0.3f, 0.15f, 0.17f), frame, false, 0.5f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(g.transform, new Vector3(sx * (w / 2f), cy, 0), new Vector3(0.15f, h, 0.17f), frame, false, 0.5f);
                foreach (float sy in new[] { -1f, 1f })
                    Make(PrimitiveType.Sphere, g.transform, new Vector3(sx * (w / 2f), cy + sy * (h / 2f), -0.09f), Vector3.one * 0.14f, gold, false, 0.9f, 1f);   // gold corner studs
            }
            float size = FitSize(text, w - 0.5f, h - 0.3f);
            var front = Label(g.transform, text, new Vector3(0, cy, -0.075f), size, textColor, 0f);
            if (bothSides) Label(g.transform, text, new Vector3(0, cy, 0.075f), size, textColor, 180f);
            return g;
        }
    }

    public static class Util
    {
        /// <summary>Raycast mask that only sees static world geometry (not characters/vehicles/minimap).</summary>
        public static readonly int WorldMask = ~((1 << Layers.Characters) | (1 << Layers.Minimap) | (1 << 2));

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        public static float FlatDist(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        public static bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.1f) return true;
            return !Physics.Raycast(from, d / len, len, WorldMask, QueryTriggerInteraction.Ignore);
        }
    }

    public static class Blip
    {
        public static GameObject Add(Transform parent, Color c, float size)
        {
            var g = Prim.Make(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(size, 0.05f, size), c, false, 0f, 0f, "Blip");
            g.transform.position = parent.position + Vector3.up * 40f;
            g.layer = Layers.Minimap;
            var f = g.AddComponent<BlipFollow>();
            f.target = parent;
            return g;
        }
    }

    /// <summary>Keeps the minimap blip directly above its owner but unrotated (no tilt when the owner turns).</summary>
    public class BlipFollow : MonoBehaviour
    {
        public Transform target;
        void LateUpdate()
        {
            if (target == null) { Destroy(gameObject); return; }
            transform.position = target.position + Vector3.up * 40f;
            transform.rotation = Quaternion.identity;
        }
    }

    public static class Nav
    {
        /// <summary>Very small obstacle-avoidance: if something is in the way, try rotating the direction.</summary>
        public static Vector3 Steer(Transform t, Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.001f) return Vector3.zero;
            dir.Normalize();
            Vector3 o = t.position + Vector3.up * 0.6f;
            Vector3 res = dir;
            if (Blocked(o, dir))
            {
                for (int i = 1; i <= 3; i++)
                {
                    var a = Quaternion.Euler(0, 40f * i, 0) * dir;
                    if (!Blocked(o, a)) { res = a; break; }
                    var b = Quaternion.Euler(0, -40f * i, 0) * dir;
                    if (!Blocked(o, b)) { res = b; break; }
                }
            }
            return AvoidPeople(t, o, res);
        }

        /// <summary>
        /// Two people walking towards each other would push head-on and get stuck. Everybody sidesteps to
        /// their own right, so they pass each other like pedestrians do. Also steps around vehicles.
        /// </summary>
        static Vector3 AvoidPeople(Transform t, Vector3 o, Vector3 dir)
        {
            const float look = 2.2f;
            if (Physics.SphereCast(o, 0.3f, dir, out var hit, look, 1 << Layers.Characters, QueryTriggerInteraction.Ignore)
                && hit.collider.gameObject != t.gameObject && !hit.collider.transform.IsChildOf(t))
            {
                float close = 1f - Mathf.Clamp01(hit.distance / look);          // 0 far .. 1 touching
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                Vector3 side = (dir + right * (0.7f + close * 1.5f)).normalized;
                if (!Blocked(o, side)) return side;
                Vector3 left = (dir - right * (0.7f + close * 1.5f)).normalized;   // wall on the right: try the other way
                if (!Blocked(o, left)) return left;
            }
            return dir;
        }

        static bool Blocked(Vector3 o, Vector3 d)
        {
            return Physics.SphereCast(o, 0.35f, d, out _, 1.5f, Util.WorldMask, QueryTriggerInteraction.Ignore);
        }

        public static void FaceFlat(Transform t, Vector3 dir, float speed = 10f)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) return;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-speed * Time.deltaTime));
        }
    }
}
