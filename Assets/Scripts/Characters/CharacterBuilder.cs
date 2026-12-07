using UnityEngine;

namespace SheruBhai
{
    public enum CharType { Sheru, ChotaSheru, Panther, Cheetah, Bear, Hyena, HyenaBoss, Bull }

    /// <summary>Handles to the moving parts of a procedurally built character.</summary>
    public class CharRig
    {
        public Transform root, armL, armR, legL, legR, head, muzzle;
        public Renderer torso, tie;
        public Renderer[] arms, legs;
        public GameObject gun;
        public ModelAnimator modelAnim;   // set when an imported model replaces the primitive body

        public Color lastJacket = Color.white, lastPants = Color.white, lastAccent = new Color(0.7f, 0.05f, 0.1f);

        public int lastStyle;

        public void SetOutfit(Color jacket, Color pants, Color accent, int style = 0)
        {
            lastJacket = jacket; lastPants = pants; lastAccent = accent; lastStyle = style;
            Material Cloth(Color col, float smooth)
            {
                if (style == OutfitStyle.Gold) return Mat.Get(col, 0.9f, 0.8f);
                if (style == OutfitStyle.Diamond) return Mat.Glow(Color.Lerp(col, Color.white, 0.4f), 0.5f);
                return Mat.Get(col, smooth);
            }
            torso.sharedMaterial = Cloth(jacket, 0.35f);
            foreach (var r in arms) r.sharedMaterial = Cloth(jacket, 0.35f);
            foreach (var r in legs) r.sharedMaterial = Cloth(pants, 0.3f);
            tie.sharedMaterial = Mat.Get(ProceduralPaint.TieColor(jacket, style), 0.4f);
            if (modelAnim != null) modelAnim.SetOutfitColors(jacket, pants, accent, style);   // the imported model's white suit takes the outfit colour
        }

        /// <summary>Shows the gun model for this weapon and puts the muzzle at the end of its barrel.</summary>
        public void SetGun(WeaponDef w)
        {
            var t = gun.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i);
                child.SetParent(null);
                Object.Destroy(child.gameObject);
            }
            t.localScale = Vector3.one;
            t.localRotation = Quaternion.identity;
            t.localPosition = new Vector3(0, -0.54f, 0);
            GunBuilder.Build(t, w);
            muzzle.localPosition = new Vector3(0, -0.54f - w.gunLength, 0);
            Util.SetLayer(gun, gun.transform.parent != null ? gun.transform.parent.gameObject.layer : 0);
        }

        public void SetGun(Color c, float length)
        {
            SetGun(new WeaponDef { shape = "pistol", color = c, gunLength = length });
        }
    }

    /// <summary>
    /// Builds a man-shaped character from primitives with an animal head.
    /// Sheru = lion head + white suit, Chota Sheru = small lion, Panther/Cheetah/Bear = bodyguards, Hyena = enemies.
    /// </summary>
    public static class CharacterBuilder
    {
        struct Spec
        {
            public Color fur, jacket, pants, accent;
            public float scale, torsoW;
        }

        static Spec SpecFor(CharType t)
        {
            switch (t)
            {
                case CharType.Sheru: return new Spec { fur = new Color(0.9f, 0.65f, 0.25f), jacket = Color.white, pants = Color.white, accent = new Color(0.7f, 0.05f, 0.1f), scale = 1.2f, torsoW = 1f };
                case CharType.ChotaSheru: return new Spec { fur = new Color(0.95f, 0.75f, 0.35f), jacket = new Color(0.85f, 0.15f, 0.15f), pants = new Color(0.2f, 0.3f, 0.6f), accent = new Color(1f, 0.85f, 0.2f), scale = 0.62f, torsoW = 1f };
                case CharType.Panther: return new Spec { fur = new Color(0.08f, 0.08f, 0.1f), jacket = new Color(0.035f, 0.035f, 0.04f), pants = new Color(0.035f, 0.035f, 0.04f), accent = Color.white, scale = 0.92f, torsoW = 1f };
                case CharType.Cheetah: return new Spec { fur = new Color(0.95f, 0.8f, 0.3f), jacket = new Color(0.035f, 0.035f, 0.04f), pants = new Color(0.035f, 0.035f, 0.04f), accent = Color.white, scale = 0.89f, torsoW = 0.9f };
                case CharType.Bear: return new Spec { fur = new Color(0.4f, 0.25f, 0.12f), jacket = new Color(0.035f, 0.035f, 0.04f), pants = new Color(0.035f, 0.035f, 0.04f), accent = new Color(1f, 0.8f, 0.2f), scale = 1.07f, torsoW = 1.3f };
                case CharType.Bull: return new Spec { fur = new Color(0.32f, 0.19f, 0.11f), jacket = new Color(0.05f, 0.05f, 0.09f), pants = new Color(0.05f, 0.05f, 0.09f), accent = new Color(0.75f, 0.06f, 0.06f), scale = 1.12f, torsoW = 1.5f };
                case CharType.HyenaBoss: return new Spec { fur = new Color(0.45f, 0.4f, 0.32f), jacket = new Color(0.08f, 0.08f, 0.08f), pants = new Color(0.15f, 0.1f, 0.1f), accent = new Color(1f, 0.8f, 0.2f), scale = 1.2f, torsoW = 1.2f };
                default: return new Spec { fur = new Color(0.6f, 0.52f, 0.38f), jacket = new Color(0.5f, 0.1f, 0.1f), pants = new Color(0.3f, 0.25f, 0.2f), accent = Color.black, scale = 1f, torsoW = 1f };
            }
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, float smooth = 0.15f, float metal = 0f)
            => Prim.Make(t, parent, pos, scale, c, false, smooth, metal);

        public static CharRig Build(CharType type, Transform parent)
        {
            var s = SpecFor(type);
            var r = new CharRig();
            var root = new GameObject("Model").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * s.scale;
            r.root = root;
            float tw = s.torsoW;
            bool bull = type == CharType.Bull;
            float armT = bull ? 0.26f : 0.17f;     // bulls have big muscular arms

            // torso
            var torso = P(PrimitiveType.Capsule, root, new Vector3(0, 1.18f, 0), new Vector3(0.6f * tw, 0.4f, 0.34f * (0.5f + tw * 0.5f)), s.jacket, 0.35f);   // rounded torso
            r.torso = torso.GetComponent<Renderer>();
            // tie / shirt accent
            var tie = P(PrimitiveType.Cube, root, new Vector3(0, 1.2f, 0.16f * (0.5f + tw * 0.5f)), new Vector3(0.07f, 0.34f, 0.03f), s.accent, 0.4f);
            r.tie = tie.GetComponent<Renderer>();

            // legs
            var legs = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var pivot = new GameObject(i == 0 ? "LegL" : "LegR").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3(0.14f * tw * side, 0.86f, 0);
                var leg = P(PrimitiveType.Capsule, pivot, new Vector3(0, -0.43f, 0), new Vector3(0.21f * tw, 0.43f, 0.21f), s.pants, 0.3f);
                legs[i] = leg.GetComponent<Renderer>();
                P(PrimitiveType.Sphere, pivot, new Vector3(0, -0.83f, 0.06f), new Vector3(0.22f * tw, 0.12f, 0.34f), new Color(0.05f, 0.05f, 0.05f), 0.6f);   // rounded shoe
                if (i == 0) r.legL = pivot; else r.legR = pivot;
            }
            r.legs = legs;

            // arms
            var arms = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var pivot = new GameObject(i == 0 ? "ArmL" : "ArmR").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3((0.36f * tw + 0.04f) * side, 1.45f, 0);
                var arm = P(PrimitiveType.Capsule, pivot, new Vector3(0, -0.31f, 0), new Vector3(armT, 0.31f, armT), s.jacket, 0.35f);
                arms[i] = arm.GetComponent<Renderer>();
                P(PrimitiveType.Sphere, pivot, new Vector3(0, -0.64f, 0), Vector3.one * (bull ? 0.2f : 0.15f), s.fur);
                if (bull) P(PrimitiveType.Sphere, pivot, new Vector3(0, -0.17f, 0.02f), new Vector3(0.3f, 0.26f, 0.28f), s.jacket, 0.35f);   // bulging biceps
                if (i == 0) r.armL = pivot; else r.armR = pivot;
            }
            r.arms = arms;

            // tailoring details: neck, shoulders, shirt collar, lapels, belt, cuffs (makes the suit read as a real suit)
            {
                Color shirtCol = Color.white;
                Color lapel = Color.Lerp(s.jacket, Color.black, 0.3f);
                float jw = 0.55f * tw;
                P(PrimitiveType.Cylinder, root, new Vector3(0, 1.57f, 0), new Vector3(0.15f, 0.07f, 0.15f), s.fur, 0.1f);
                foreach (float sd in new[] { -1f, 1f })
                {
                    P(PrimitiveType.Sphere, root, new Vector3((jw * 0.5f + 0.03f) * sd, 1.46f, 0), new Vector3(0.2f, 0.17f, 0.22f) * (bull ? 1.4f : 1f), s.jacket, 0.35f);                    // shoulder
                    var lp = P(PrimitiveType.Cube, root, new Vector3(0.1f * sd, 1.36f, 0.157f * (0.5f + tw * 0.5f)), new Vector3(0.07f, 0.34f, 0.02f), lapel, 0.4f);   // lapel
                    lp.transform.localRotation = Quaternion.Euler(0, 0, -22f * sd);
                    var cl = P(PrimitiveType.Cube, root, new Vector3(0.065f * sd, 1.5f, 0.15f), new Vector3(0.07f, 0.05f, 0.04f), shirtCol, 0.3f);                      // collar
                    cl.transform.localRotation = Quaternion.Euler(0, 0, 25f * sd);
                }
                P(PrimitiveType.Cube, root, new Vector3(0, 1.36f, 0.152f * (0.5f + tw * 0.5f)), new Vector3(0.13f, 0.32f, 0.015f), shirtCol, 0.3f);                       // shirt front
                P(PrimitiveType.Cylinder, root, new Vector3(0, 0.88f, 0), new Vector3(0.5f * tw, 0.025f, 0.28f * (0.5f + tw * 0.5f)), new Color(0.05f, 0.04f, 0.04f), 0.6f);   // belt
                P(PrimitiveType.Cube, root, new Vector3(0, 0.88f, 0.16f * (0.5f + tw * 0.5f)), new Vector3(0.08f, 0.06f, 0.02f), new Color(1f, 0.8f, 0.2f), 0.9f, 1f);   // buckle
                foreach (var armPivot in new[] { r.armL, r.armR })
                    P(PrimitiveType.Cylinder, armPivot, new Vector3(0, -0.55f, 0), new Vector3(0.15f, 0.025f, 0.15f), shirtCol, 0.3f);                                  // cuffs
            }

            if (bull)
            {
                // broad chest: pecs, thick neck
                foreach (float sd in new[] { -1f, 1f })
                    P(PrimitiveType.Sphere, root, new Vector3(0.17f * sd, 1.33f, 0.16f * (0.5f + tw * 0.5f)), new Vector3(0.28f, 0.2f, 0.16f), Color.Lerp(s.jacket, Color.white, 0.12f), 0.35f);
                P(PrimitiveType.Cylinder, root, new Vector3(0, 1.58f, 0), new Vector3(0.28f, 0.08f, 0.26f), s.fur, 0.1f);
            }

            // gun in right hand
            var gun = new GameObject("Gun");
            gun.transform.SetParent(r.armR, false);
            r.gun = gun;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(r.armR, false);
            r.muzzle = muzzle;
            r.SetGun(new Color(0.2f, 0.2f, 0.2f), 0.3f);

            // head
            var head = new GameObject("Head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 1.75f, 0);
            r.head = head;
            BuildHead(type, head, s);

            // Sheru's bling: gold buttons, collar chain and pendant
            if (type == CharType.Sheru)
            {
                var gold = new Color(1f, 0.82f, 0.2f);
                for (int i = 0; i < 3; i++)
                    P(PrimitiveType.Sphere, root, new Vector3(0.0f, 0.98f + i * 0.14f, 0.155f), Vector3.one * 0.045f, gold, 0.8f, 1f);
                P(PrimitiveType.Cylinder, root, new Vector3(0, 1.5f, 0.02f), new Vector3(0.36f, 0.012f, 0.3f), gold, 0.9f, 1f);
                P(PrimitiveType.Sphere, root, new Vector3(0, 1.36f, 0.17f), Vector3.one * 0.07f, gold, 0.9f, 1f);
            }
            if (type == CharType.ChotaSheru) r.gun.SetActive(false);

            // optional imported model (Assets/Resources/Models/Sheru.fbx) replaces the primitive body
            if (type == CharType.Sheru && parent != null)
                ModelLoader.TryReplace(r, "Sheru", ModelLoader.SheruHeight);
            if (type == CharType.ChotaSheru && parent != null)
                ModelLoader.TryReplace(r, "Sheru", ModelLoader.ChotaHeight, false);

            return r;
        }

        static void BuildHead(CharType type, Transform h, Spec s)
        {
            Color fur = s.fur;
            Color light = Color.Lerp(fur, Color.white, 0.35f);
            Color dark = fur * 0.35f; dark.a = 1f;
            Color eyeWhite = Color.white;
            Color pupil = Color.black;

            bool bull = type == CharType.Bull;
            bool lion = type == CharType.Sheru || type == CharType.ChotaSheru;
            bool hyena = type == CharType.Hyena || type == CharType.HyenaBoss;

            float faceS = type == CharType.Bear ? 0.48f : 0.42f;
            P(PrimitiveType.Sphere, h, Vector3.zero, new Vector3(faceS, faceS * (hyena ? 0.92f : 1f), faceS * (hyena ? 1.05f : 1f)), fur, 0.1f);

            // eyes
            Color eyeCol = eyeWhite;
            if (type == CharType.Panther) eyeCol = new Color(0.75f, 0.95f, 0.15f);
            if (hyena) eyeCol = new Color(1f, 0.85f, 0.2f);
            float ez = hyena ? 0.19f : 0.185f;
            float es = type == CharType.Bear ? 0.07f : 0.09f;
            P(PrimitiveType.Sphere, h, new Vector3(-0.095f, 0.05f, ez), Vector3.one * es, eyeCol, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(0.095f, 0.05f, ez), Vector3.one * es, eyeCol, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(-0.095f, 0.05f, ez + 0.035f), Vector3.one * es * 0.5f, pupil, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(0.095f, 0.05f, ez + 0.035f), Vector3.one * es * 0.5f, pupil, 0.6f);

            if (lion)
            {
                float m = type == CharType.Sheru ? 1f : 0.8f;
                var mane = new Color(0.5f, 0.27f, 0.08f);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.03f, -0.08f), new Vector3(0.68f, 0.68f, 0.46f) * m, mane, 0.05f);
                // mane tufts around the face
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 2f / 8f;
                    P(PrimitiveType.Sphere, h, new Vector3(Mathf.Cos(a) * 0.27f * m, Mathf.Sin(a) * 0.27f * m - 0.02f, 0.02f), Vector3.one * 0.15f * m, mane, 0.05f);
                }
                // face is re-drawn in front of the mane
                P(PrimitiveType.Sphere, h, new Vector3(0, 0, 0.05f), new Vector3(0.36f, 0.38f, 0.34f), fur, 0.1f);
                P(PrimitiveType.Sphere, h, new Vector3(-0.17f, 0.2f, -0.02f), Vector3.one * 0.11f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(0.17f, 0.2f, -0.02f), Vector3.one * 0.11f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.07f, 0.2f), new Vector3(0.2f, 0.14f, 0.18f), light);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.02f, 0.285f), Vector3.one * 0.06f, new Color(0.2f, 0.08f, 0.05f), 0.5f);
                if (type == CharType.Sheru)
                    P(PrimitiveType.Cube, h, new Vector3(0, 0.055f, 0.215f), new Vector3(0.34f, 0.07f, 0.05f), Color.black, 0.9f, 0.3f); // sunglasses
            }
            else if (bull)
            {
                Color horn = new Color(0.95f, 0.92f, 0.78f), hornTip = new Color(0.35f, 0.3f, 0.22f);
                Color snout = new Color(0.78f, 0.58f, 0.5f);
                // heavy brow, wide muzzle, flared nostrils, golden nose ring, horns, side ears, forelock
                P(PrimitiveType.Cube, h, new Vector3(0, 0.125f, 0.19f), new Vector3(0.34f, 0.045f, 0.06f), Color.Lerp(fur, Color.black, 0.45f), 0.1f);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.11f, 0.2f), new Vector3(0.3f, 0.22f, 0.26f), snout, 0.2f);
                P(PrimitiveType.Sphere, h, new Vector3(-0.065f, -0.07f, 0.325f), new Vector3(0.05f, 0.04f, 0.04f), Color.black, 0.5f);
                P(PrimitiveType.Sphere, h, new Vector3(0.065f, -0.07f, 0.325f), new Vector3(0.05f, 0.04f, 0.04f), Color.black, 0.5f);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 10f;
                    P(PrimitiveType.Sphere, h, new Vector3(Mathf.Cos(a) * 0.05f, -0.15f + Mathf.Sin(a) * 0.05f, 0.335f), Vector3.one * 0.022f, new Color(1f, 0.82f, 0.2f), 0.9f, 1f);
                }
                foreach (float sd in new[] { -1f, 1f })
                {
                    var hb = P(PrimitiveType.Cylinder, h, new Vector3(0.24f * sd, 0.2f, -0.02f), new Vector3(0.085f, 0.11f, 0.085f), horn, 0.5f);
                    hb.transform.localRotation = Quaternion.Euler(0, 0, -62f * sd);
                    var hm = P(PrimitiveType.Cylinder, h, new Vector3(0.38f * sd, 0.3f, -0.02f), new Vector3(0.06f, 0.1f, 0.06f), horn, 0.5f);
                    hm.transform.localRotation = Quaternion.Euler(0, 0, -25f * sd);
                    P(PrimitiveType.Sphere, h, new Vector3(0.42f * sd, 0.42f, -0.02f), Vector3.one * 0.06f, hornTip, 0.5f);
                    var ear = P(PrimitiveType.Sphere, h, new Vector3(0.29f * sd, 0.09f, -0.04f), new Vector3(0.17f, 0.07f, 0.11f), fur, 0.15f);
                    ear.transform.localRotation = Quaternion.Euler(0, 0, 18f * sd);
                }
                P(PrimitiveType.Sphere, h, new Vector3(0, 0.2f, 0.12f), new Vector3(0.18f, 0.1f, 0.12f), Color.Lerp(fur, Color.black, 0.4f), 0.1f);
            }
            else if (type == CharType.Panther)
            {
                P(PrimitiveType.Sphere, h, new Vector3(-0.16f, 0.21f, 0), new Vector3(0.1f, 0.13f, 0.06f), fur);
                P(PrimitiveType.Sphere, h, new Vector3(0.16f, 0.21f, 0), new Vector3(0.1f, 0.13f, 0.06f), fur);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.07f, 0.2f), new Vector3(0.17f, 0.12f, 0.17f), new Color(0.16f, 0.16f, 0.18f));
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.02f, 0.28f), Vector3.one * 0.055f, new Color(0.9f, 0.5f, 0.55f), 0.5f);
            }
            else if (type == CharType.Cheetah)
            {
                P(PrimitiveType.Sphere, h, new Vector3(-0.17f, 0.2f, 0), Vector3.one * 0.1f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(0.17f, 0.2f, 0), Vector3.one * 0.1f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.07f, 0.2f), new Vector3(0.16f, 0.12f, 0.17f), light);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.02f, 0.28f), Vector3.one * 0.05f, Color.black, 0.5f);
                // tear marks and spots
                P(PrimitiveType.Cube, h, new Vector3(-0.1f, -0.03f, 0.205f), new Vector3(0.02f, 0.13f, 0.02f), Color.black);
                P(PrimitiveType.Cube, h, new Vector3(0.1f, -0.03f, 0.205f), new Vector3(0.02f, 0.13f, 0.02f), Color.black);
                Vector3[] spots = { new Vector3(-0.12f, 0.17f, 0.14f), new Vector3(0.12f, 0.17f, 0.14f), new Vector3(0f, 0.2f, 0.14f), new Vector3(-0.19f, 0.02f, 0.1f), new Vector3(0.19f, 0.02f, 0.1f), new Vector3(-0.15f, -0.1f, 0.12f), new Vector3(0.15f, -0.1f, 0.12f) };
                foreach (var sp in spots) P(PrimitiveType.Sphere, h, sp, Vector3.one * 0.045f, new Color(0.15f, 0.1f, 0.05f));
            }
            else if (type == CharType.Bear)
            {
                var inner = new Color(0.65f, 0.5f, 0.35f);
                P(PrimitiveType.Sphere, h, new Vector3(-0.2f, 0.22f, -0.02f), Vector3.one * 0.15f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(0.2f, 0.22f, -0.02f), Vector3.one * 0.15f, fur);
                P(PrimitiveType.Sphere, h, new Vector3(-0.2f, 0.22f, 0.04f), Vector3.one * 0.08f, inner);
                P(PrimitiveType.Sphere, h, new Vector3(0.2f, 0.22f, 0.04f), Vector3.one * 0.08f, inner);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.08f, 0.2f), new Vector3(0.25f, 0.19f, 0.2f), inner);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.01f, 0.3f), new Vector3(0.09f, 0.06f, 0.06f), Color.black, 0.6f);
            }
            else if (hyena)
            {
                // tall pointed ears, long dark muzzle, spots, ridge of mane
                P(PrimitiveType.Sphere, h, new Vector3(-0.17f, 0.26f, -0.03f), new Vector3(0.12f, 0.24f, 0.06f), fur);
                P(PrimitiveType.Sphere, h, new Vector3(0.17f, 0.26f, -0.03f), new Vector3(0.12f, 0.24f, 0.06f), fur);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.08f, 0.23f), new Vector3(0.17f, 0.13f, 0.26f), dark);
                P(PrimitiveType.Sphere, h, new Vector3(0, -0.03f, 0.35f), Vector3.one * 0.055f, Color.black, 0.5f);
                P(PrimitiveType.Cube, h, new Vector3(0, 0.2f, -0.12f), new Vector3(0.06f, 0.1f, 0.25f), dark);
                Vector3[] spots = { new Vector3(-0.13f, 0.14f, 0.13f), new Vector3(0.13f, 0.14f, 0.13f), new Vector3(-0.19f, -0.02f, 0.08f), new Vector3(0.19f, -0.02f, 0.08f), new Vector3(0f, 0.19f, 0.1f) };
                foreach (var sp in spots) P(PrimitiveType.Sphere, h, sp, Vector3.one * 0.05f, dark);
                if (type == CharType.HyenaBoss)
                {
                    P(PrimitiveType.Cube, h, new Vector3(-0.095f, 0.05f, 0.235f), new Vector3(0.11f, 0.11f, 0.03f), Color.black); // eye patch
                    P(PrimitiveType.Cube, h, new Vector3(0.0f, 0.055f, 0.22f), new Vector3(0.4f, 0.02f, 0.02f), Color.black);
                }
            }
        }
    }
}
