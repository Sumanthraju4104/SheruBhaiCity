using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Paints the imported lion model without needing its colour map (Mixamo strips textures).
    /// Every vertex is classified by the bone that moves it (head, hands, arms, torso, legs, feet) and by where it
    /// is on the body (face / mane, jacket / shirt / tie, trousers, shoes). The colours are baked into a texture
    /// through the model's own UV layout, so lighting and shading still work. Changing outfit re-bakes the texture,
    /// so every suit Sheru buys actually shows on his body.
    ///
    /// The classification is an estimate. If a colour lands in the wrong place, tune the numbers in Classify().
    /// </summary>
    public class ProceduralPaint : MonoBehaviour
    {
        // ---------------- colours (fur / mane / shoes never change; suit parts come from the outfit) ----------------
        // face, hair (mane) and hands all share one colour: #C17A32
        public Color furColor = new Color(0.757f, 0.478f, 0.196f);
        public Color muzzleColor = new Color(0.757f, 0.478f, 0.196f);
        public Color maneColor = new Color(0.757f, 0.478f, 0.196f);
        public Color maneTipColor = new Color(0.757f, 0.478f, 0.196f);
        public Color shoeColor = new Color(0.07f, 0.05f, 0.04f);
        public Color noseColor = new Color(0.12f, 0.06f, 0.06f);
        public Color shirtColor = new Color(0.97f, 0.97f, 0.97f);

        enum R : byte { Fur, Muzzle, Mane, Shoe, Nose, Jacket, Pants, Shirt, Tie, Gold }

        class Part
        {
            public SkinnedMeshRenderer smr;
            public Vector2[] uv;
            public int[] tris;
            public R[] region;
            public float[] tone;      // per-vertex brightness variation (fur texture, mane tips)
            public float[] tip;       // 0..1, how far out in the mane the vertex is
            public Texture2D tex, emTex;
        }

        readonly List<Part> parts = new List<Part>();
        const int Res = 1024;
        Color jacket = Color.white, pants = Color.white, accent = Color.red;
        int style;

        /// <summary>Call right after the model is instantiated and scaled (bind pose).</summary>
        public void Build(Transform modelRoot, float height)
        {
            parts.Clear();
            Transform head = null, hips = null;
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = Clean(t.name);
                if (head == null && n == "head") head = t;
                if (hips == null && n == "hips") hips = t;
            }
            Vector3 headPos = head != null ? head.position : modelRoot.position + Vector3.up * height * 0.9f;
            Vector3 hipsPos = hips != null ? hips.position : modelRoot.position + Vector3.up * height * 0.5f;
            Vector3 fwd = modelRoot.forward, right = modelRoot.right;

            foreach (var smr in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null) continue;
                Vector3[] verts; Vector2[] uv; BoneWeight[] bw; int[] tris;
                try { verts = mesh.vertices; uv = mesh.uv; bw = mesh.boneWeights; tris = mesh.triangles; }
                catch (System.Exception e) { Debug.LogWarning("ProceduralPaint: mesh not readable (" + e.Message + ")"); continue; }
                if (uv == null || uv.Length != verts.Length || bw == null || bw.Length != verts.Length) continue;

                var bones = smr.bones;
                var names = new string[bones.Length];
                for (int i = 0; i < bones.Length; i++) names[i] = bones[i] != null ? Clean(bones[i].name) : "";

                var p = new Part { smr = smr, uv = uv, tris = tris, region = new R[verts.Length], tone = new float[verts.Length], tip = new float[verts.Length] };
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 w = smr.transform.TransformPoint(verts[i]);
                    int bi = Dominant(bw[i]);
                    string bn = bi >= 0 && bi < names.Length ? names[bi] : "";
                    Vector3 fromHead = w - headPos, fromHips = w - hipsPos;
                    float dz = Vector3.Dot(fromHead, fwd) / height;
                    float dx = Vector3.Dot(fromHead, right) / height;
                    float dy = fromHead.y / height;
                    float hz = Vector3.Dot(fromHips, fwd) / height;
                    float hx = Vector3.Dot(fromHips, right) / height;
                    float hy = fromHips.y / height;
                    p.region[i] = Classify(bn, dx, dy, dz, hx, hy, hz);
                    float noise = Mathf.PerlinNoise(w.x * 23f + 11f, w.y * 23f + w.z * 17f);
                    p.tone[i] = 0.97f + 0.06f * noise;
                    p.tip[i] = Mathf.Clamp01(new Vector2(dx, dz).magnitude / 0.09f);
                }
                parts.Add(p);
            }
        }

        static string Clean(string n)
        {
            n = n.ToLowerInvariant();
            int c = n.LastIndexOf(':');
            return c >= 0 ? n.Substring(c + 1) : n;
        }

        static int Dominant(BoneWeight b)
        {
            int idx = b.boneIndex0; float w = b.weight0;
            if (b.weight1 > w) { idx = b.boneIndex1; w = b.weight1; }
            if (b.weight2 > w) { idx = b.boneIndex2; w = b.weight2; }
            if (b.weight3 > w) { idx = b.boneIndex3; }
            return idx;
        }

        /// <summary>Coordinates are fractions of the body height: d* relative to the head bone, h* relative to the hips bone.</summary>
        static R Classify(string bone, float dx, float dy, float dz, float hx, float hy, float hz)
        {
            if (bone.Contains("hand") || bone.Contains("thumb") || bone.Contains("index") || bone.Contains("middle") || bone.Contains("ring") || bone.Contains("pinky"))
                return R.Fur;
            if (bone.Contains("foot") || bone.Contains("toe")) return R.Shoe;
            if (bone.Contains("head") || bone.Contains("eye") || bone.Contains("jaw"))
            {
                bool front = dz > 0.012f && Mathf.Abs(dx) < 0.07f;
                if (front && dz > 0.05f && dy < 0.03f && dy > -0.012f && Mathf.Abs(dx) < 0.014f) return R.Nose;
                if (front && dz > 0.035f && dy < 0.025f) return R.Muzzle;
                return front ? R.Fur : R.Mane;
            }
            if (bone.Contains("neck")) return dz > 0.0f ? R.Fur : R.Mane;
            if (bone.Contains("arm") || bone.Contains("shoulder")) return R.Jacket;
            if (bone.Contains("leg")) return R.Pants;
            // hips / spine: trousers below the waist, jacket above, shirt + tie down the chest front
            if (hy < 0.045f) return R.Pants;
            if (hz > 0.0f)
            {
                float ax = Mathf.Abs(hx);
                if (ax < 0.012f && hy > 0.09f && hy < 0.24f) return R.Tie;
                if (ax < 0.045f && hy > 0.10f) return R.Shirt;
                if (ax < 0.006f && hy < 0.09f) return R.Gold;   // belt buckle / button line
            }
            return R.Jacket;
        }

        /// <summary>Re-bakes the colour texture for a new outfit.</summary>
        /// <summary>A tie colour that suits the suit: contrast for white/black, complementary hue otherwise.</summary>
        public static Color TieColor(Color j, int style)
        {
            if (style == OutfitStyle.Gold) return new Color(0.5f, 0.03f, 0.08f);
            if (style == OutfitStyle.Diamond) return new Color(0.1f, 0.2f, 0.75f);
            Color.RGBToHSV(j, out float h, out float s, out float v);
            if (v < 0.22f) return new Color(1f, 0.8f, 0.2f);
            if (s < 0.18f) return new Color(0.7f, 0.05f, 0.12f);
            h = (h + 0.5f) % 1f;
            return Color.HSVToRGB(h, 0.85f, v > 0.7f ? 0.55f : 0.85f);
        }

        public void SetOutfit(Color jacketCol, Color pantsCol, Color accentCol, int outfitStyle = 0)
        {
            jacket = jacketCol; pants = pantsCol; accent = TieColor(jacketCol, outfitStyle); style = outfitStyle;
            foreach (var p in parts) Bake(p);
        }

        Color RegionColor(R r, float tone, float tip)
        {
            Color c;
            switch (r)
            {
                case R.Fur: c = furColor * tone; break;
                case R.Muzzle: c = muzzleColor * (0.95f + 0.05f * tone); break;
                case R.Mane: c = Color.Lerp(maneColor, maneTipColor, tip) * tone; break;
                case R.Shoe: c = shoeColor; break;
                case R.Nose: c = noseColor; break;
                case R.Jacket: c = jacket * (0.96f + 0.08f * tone); break;
                case R.Pants: c = jacket * 0.88f * (0.96f + 0.08f * tone); break;   // trousers: a slightly darker shade of the same suit
                case R.Shirt: c = jacket * (0.96f + 0.08f * tone); break;   // the whole suit takes the outfit colour
                case R.Tie: c = accent; break;
                default: c = new Color(1f, 0.8f, 0.2f); break;
            }
            c.a = 1f;
            return c;
        }

        static float Hash(int x, int y)
        {
            float s = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        static float Lum(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        void Bake(Part p)
        {
            var px = new Color32[Res * Res];
            var pr = new byte[Res * Res];
            Color32 bg = RegionColor(R.Fur, 1f, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            int n = p.tris.Length;
            for (int t = 0; t < n; t += 3)
            {
                int a = p.tris[t], b = p.tris[t + 1], c = p.tris[t + 2];
                Vector2 ua = p.uv[a] * Res, ub = p.uv[b] * Res, uc = p.uv[c] * Res;
                Color ca = RegionColor(p.region[a], p.tone[a], p.tip[a]);
                Color cb = RegionColor(p.region[b], p.tone[b], p.tip[b]);
                Color cc = RegionColor(p.region[c], p.tone[c], p.tip[c]);

                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.x, Mathf.Min(ub.x, uc.x)) - 1));
                int maxX = Mathf.Min(Res - 1, Mathf.CeilToInt(Mathf.Max(ua.x, Mathf.Max(ub.x, uc.x)) + 1));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.y, Mathf.Min(ub.y, uc.y)) - 1));
                int maxY = Mathf.Min(Res - 1, Mathf.CeilToInt(Mathf.Max(ua.y, Mathf.Max(ub.y, uc.y)) + 1));
                float den = (ub.y - uc.y) * (ua.x - uc.x) + (uc.x - ub.x) * (ua.y - uc.y);
                if (Mathf.Abs(den) < 1e-6f) continue;
                float inv = 1f / den;
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float fx = x + 0.5f, fy = y + 0.5f;
                        float w0 = ((ub.y - uc.y) * (fx - uc.x) + (uc.x - ub.x) * (fy - uc.y)) * inv;
                        float w1 = ((uc.y - ua.y) * (fx - uc.x) + (ua.x - uc.x) * (fy - uc.y)) * inv;
                        float w2 = 1f - w0 - w1;
                        const float e = -0.12f;   // slightly outside the triangle: hides seams between UV islands
                        if (w0 < e || w1 < e || w2 < e) continue;
                        w0 = Mathf.Clamp01(w0); w1 = Mathf.Clamp01(w1); w2 = Mathf.Clamp01(w2);
                        float s = w0 + w1 + w2; w0 /= s; w1 /= s; w2 /= s;
                        int idx = y * Res + x;
                        px[idx] = (Color32)(ca * w0 + cb * w1 + cc * w2);
                        pr[idx] = (byte)(w0 >= w1 && w0 >= w2 ? p.region[a] : (w1 >= w2 ? p.region[b] : p.region[c]));
                    }
            }

            Color32[] em = null;
            if (style == OutfitStyle.Gold || style == OutfitStyle.Diamond || style == OutfitStyle.Sequin) em = new Color32[Res * Res];
            if (style != OutfitStyle.Plain) ApplyStyle(px, pr, em);

            if (p.tex == null) { p.tex = new Texture2D(Res, Res, TextureFormat.RGBA32, true); p.tex.wrapMode = TextureWrapMode.Clamp; }
            p.tex.SetPixels32(px);
            p.tex.Apply(true, false);
            if (em != null)
            {
                if (p.emTex == null) { p.emTex = new Texture2D(Res, Res, TextureFormat.RGBA32, true); p.emTex.wrapMode = TextureWrapMode.Clamp; }
                p.emTex.SetPixels32(em);
                p.emTex.Apply(true, false);
            }

            foreach (var m in p.smr.materials)
            {
                if (m == null) continue;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", p.tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", p.tex);
                bool shiny = style == OutfitStyle.Gold || style == OutfitStyle.Diamond;
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", shiny ? 0.88f : style == OutfitStyle.Sequin ? 0.6f : 0.2f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", style == OutfitStyle.Gold ? 0.55f : style == OutfitStyle.Diamond ? 0.3f : 0f);
                if (em != null)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * (style == OutfitStyle.Diamond ? 2.2f : style == OutfitStyle.Gold ? 0.9f : 1.6f));
                    if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", p.emTex);
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        /// <summary>Patterns / shine on the suit pixels (jacket, trousers, shirt) only.</summary>
        void ApplyStyle(Color32[] px, byte[] pr, Color32[] em)
        {
            var gold = new Color(1f, 0.82f, 0.25f);
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    int idx = y * Res + x;
                    var r = (R)pr[idx];
                    if (r != R.Jacket && r != R.Pants && r != R.Shirt) continue;
                    Color c = px[idx];
                    float h = Hash(x, y);
                    switch (style)
                    {
                        case OutfitStyle.Gold:
                        {
                            float k = 0.85f + 0.3f * Mathf.Sin((x * 0.9f + y * 0.5f) * 0.05f) + 0.12f * Hash(x / 3, y / 3);
                            c = Color.Lerp(c * k, Color.white, Mathf.Clamp01(k - 1.0f) * 0.8f);
                            if (em != null && k > 1.0f) em[idx] = (Color32)(c * Mathf.Clamp01((k - 1.0f) * 2.5f));
                            break;
                        }
                        case OutfitStyle.Diamond:
                        {
                            int cx = (x + y) / 14, cy = (x - y + Res) / 14;
                            float f = 0.75f + 0.45f * Hash(cx, cy);
                            c = Color.Lerp(c * f, Color.white, Mathf.Clamp01(f - 0.95f) * 1.6f);
                            if ((x + y) % 14 < 1 || (x - y + Res) % 14 < 1) c = Color.Lerp(c, Color.white, 0.55f);
                            if (h > 0.985f) { c = Color.white; if (em != null) em[idx] = new Color32(255, 255, 255, 255); }
                            else if (em != null && f > 1.05f) em[idx] = (Color32)(c * 0.25f);
                            break;
                        }
                        case OutfitStyle.Pinstripe:
                            if (x % 14 < 2) c = Lum(c) > 0.35f ? c * 0.6f : c + new Color(0.3f, 0.3f, 0.3f, 0f);
                            break;
                        case OutfitStyle.Checks:
                            if (((x / 36) + (y / 36)) % 2 == 0) c = Lum(c) > 0.35f ? c * 0.75f : c * 1.9f + new Color(0.05f, 0.05f, 0.05f, 0f);
                            break;
                        case OutfitStyle.Dots:
                        {
                            int xx = ((y / 34) % 2 == 1) ? x + 17 : x;
                            int dx = xx % 34 - 17, dy = y % 34 - 17;
                            if (dx * dx + dy * dy < 32) c = gold;
                            break;
                        }
                        case OutfitStyle.Sequin:
                        {
                            float v = Hash(x / 7, y / 7);
                            c = c * (0.55f + v * 1.1f);
                            if (v > 0.88f) { c = Color.Lerp(c, new Color(0.9f, 0.95f, 1f), 0.85f); if (em != null) em[idx] = (Color32)c; }
                            break;
                        }
                    }
                    c.a = 1f;
                    px[idx] = (Color32)c;
                }
        }
    }
}
