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
                g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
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
            if (!Blocked(o, dir)) return dir;
            for (int i = 1; i <= 3; i++)
            {
                var a = Quaternion.Euler(0, 40f * i, 0) * dir;
                if (!Blocked(o, a)) return a;
                var b = Quaternion.Euler(0, -40f * i, 0) * dir;
                if (!Blocked(o, b)) return b;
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
