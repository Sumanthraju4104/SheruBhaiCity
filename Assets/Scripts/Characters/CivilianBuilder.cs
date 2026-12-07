using UnityEngine;

namespace SheruBhai
{
    public enum Species { Goat, Cow, Rabbit, Dog, Cat, Sheep, Elephant }

    /// <summary>Builds the animal-faced villagers (men, women, shopkeepers, vendors, riders) from primitives.</summary>
    public static class CivilianBuilder
    {
        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, float smooth = 0.15f)
            => Prim.Make(t, parent, pos, scale, c, false, smooth, 0f);

        public static Color Fur(Species sp)
        {
            switch (sp)
            {
                case Species.Goat: return new Color(0.92f, 0.9f, 0.82f);
                case Species.Cow: return new Color(0.96f, 0.95f, 0.92f);
                case Species.Rabbit: return new Color(0.86f, 0.83f, 0.8f);
                case Species.Dog: return new Color(0.7f, 0.5f, 0.3f);
                case Species.Cat: return new Color(0.95f, 0.6f, 0.25f);
                case Species.Sheep: return new Color(0.25f, 0.25f, 0.28f);
                default: return new Color(0.6f, 0.62f, 0.68f);
            }
        }

        public static float Scale(Species sp)
        {
            return sp == Species.Elephant ? 1.15f : sp == Species.Rabbit ? 0.92f : 1f;
        }

        public static CharRig Build(Species sp, Transform parent, Color shirt, Color pants, bool female, bool turban, Color turbanCol)
        {
            var r = new CharRig();
            var root = new GameObject("Model").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * Scale(sp);
            r.root = root;
            Color fur = Fur(sp);

            var torso = P(PrimitiveType.Capsule, root, new Vector3(0, 1.18f, 0), new Vector3(0.57f, 0.4f, 0.34f), shirt, 0.3f);
            r.torso = torso.GetComponent<Renderer>();
            r.tie = r.torso;

            var legs = new Renderer[2];
            var arms = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var lp = new GameObject(i == 0 ? "LegL" : "LegR").transform;
                lp.SetParent(root, false);
                lp.localPosition = new Vector3(0.14f * side, 0.86f, 0);
                legs[i] = P(PrimitiveType.Capsule, lp, new Vector3(0, -0.43f, 0), new Vector3(0.21f, 0.43f, 0.21f), pants, 0.3f).GetComponent<Renderer>();
                P(PrimitiveType.Sphere, lp, new Vector3(0, -0.83f, 0.06f), new Vector3(0.22f, 0.12f, 0.34f), new Color(0.25f, 0.15f, 0.1f), 0.4f);
                if (i == 0) r.legL = lp; else r.legR = lp;

                var ap = new GameObject(i == 0 ? "ArmL" : "ArmR").transform;
                ap.SetParent(root, false);
                ap.localPosition = new Vector3(0.31f * side, 1.45f, 0);
                arms[i] = P(PrimitiveType.Capsule, ap, new Vector3(0, -0.31f, 0), new Vector3(0.17f, 0.31f, 0.17f), shirt, 0.3f).GetComponent<Renderer>();
                P(PrimitiveType.Sphere, ap, new Vector3(0, -0.64f, 0), Vector3.one * 0.15f, fur);
                if (i == 0) r.armL = ap; else r.armR = ap;
            }
            r.legs = legs;
            r.arms = arms;

            // neck, shoulders, collar, belt and cuffs
            P(PrimitiveType.Cylinder, root, new Vector3(0, 1.57f, 0), new Vector3(0.14f, 0.07f, 0.14f), fur, 0.1f);
            foreach (float sd in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, root, new Vector3(0.29f * sd, 1.46f, 0), new Vector3(0.19f, 0.16f, 0.2f), shirt, 0.3f);
                var cl = P(PrimitiveType.Cube, root, new Vector3(0.06f * sd, 1.5f, 0.15f), new Vector3(0.07f, 0.05f, 0.04f), Color.Lerp(shirt, Color.white, 0.55f), 0.3f);
                cl.transform.localRotation = Quaternion.Euler(0, 0, 25f * sd);
            }
            if (!female) P(PrimitiveType.Cylinder, root, new Vector3(0, 0.88f, 0), new Vector3(0.48f, 0.025f, 0.28f), new Color(0.2f, 0.12f, 0.08f), 0.5f);
            foreach (var armPivot in new[] { r.armL, r.armR })
                P(PrimitiveType.Cylinder, armPivot, new Vector3(0, -0.55f, 0), new Vector3(0.15f, 0.025f, 0.15f), Color.Lerp(shirt, Color.white, 0.5f), 0.3f);

            // saree / long skirt for women
            if (female)
            {
                P(PrimitiveType.Cylinder, root, new Vector3(0, 0.66f, 0), new Vector3(0.64f, 0.33f, 0.5f), pants, 0.3f);
                P(PrimitiveType.Cube, root, new Vector3(-0.05f, 1.3f, 0.16f), new Vector3(0.52f, 0.1f, 0.04f), Color.Lerp(pants, Color.white, 0.3f), 0.3f);
            }

            var head = new GameObject("Head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 1.75f, 0);
            r.head = head;
            Head(sp, head, fur);

            if (turban && (sp == Species.Dog || sp == Species.Elephant))
            {
                P(PrimitiveType.Sphere, head, new Vector3(0, 0.2f, -0.01f), new Vector3(0.42f, 0.24f, 0.42f), turbanCol, 0.3f);
                P(PrimitiveType.Sphere, head, new Vector3(0, 0.3f, 0f), new Vector3(0.18f, 0.12f, 0.18f), Color.Lerp(turbanCol, Color.white, 0.4f), 0.3f);
            }
            else if (female && sp != Species.Rabbit && sp != Species.Sheep)
            {
                // flower in the hair
                P(PrimitiveType.Sphere, head, new Vector3(0.17f, 0.2f, 0.05f), Vector3.one * 0.1f, new Color(1f, 0.3f, 0.5f), 0.4f);
            }
            return r;
        }

        static void Eyes(Transform h, float size, float z, Color white)
        {
            P(PrimitiveType.Sphere, h, new Vector3(-0.095f, 0.05f, z), Vector3.one * size, white, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(0.095f, 0.05f, z), Vector3.one * size, white, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(-0.095f, 0.05f, z + 0.03f), Vector3.one * size * 0.5f, Color.black, 0.6f);
            P(PrimitiveType.Sphere, h, new Vector3(0.095f, 0.05f, z + 0.03f), Vector3.one * size * 0.5f, Color.black, 0.6f);
        }

        static void Head(Species sp, Transform h, Color fur)
        {
            Color light = Color.Lerp(fur, Color.white, 0.4f);
            Color dark = fur * 0.4f; dark.a = 1f;
            Color pink = new Color(0.95f, 0.65f, 0.7f);
            Color cream = new Color(0.9f, 0.85f, 0.7f);

            P(PrimitiveType.Sphere, h, Vector3.zero, new Vector3(0.42f, 0.44f, 0.42f), fur, 0.1f);
            Eyes(h, sp == Species.Sheep ? 0.075f : 0.09f, 0.185f, sp == Species.Sheep ? new Color(1f, 0.95f, 0.7f) : Color.white);

            switch (sp)
            {
                case Species.Goat:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var horn = P(PrimitiveType.Capsule, h, new Vector3(s * 0.1f, 0.26f, -0.05f), new Vector3(0.05f, 0.13f, 0.05f), cream);
                        horn.transform.localRotation = Quaternion.Euler(-30, 0, -s * 15);
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.24f, 0.07f, -0.02f), new Vector3(0.18f, 0.07f, 0.1f), fur);
                    }
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.08f, 0.19f), new Vector3(0.2f, 0.15f, 0.2f), light);
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.04f, 0.285f), Vector3.one * 0.05f, Color.black, 0.5f);
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.21f, 0.12f), new Vector3(0.07f, 0.15f, 0.07f), light);   // beard
                    break;
                case Species.Cow:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var horn = P(PrimitiveType.Capsule, h, new Vector3(s * 0.17f, 0.22f, -0.02f), new Vector3(0.05f, 0.1f, 0.05f), new Color(0.7f, 0.7f, 0.65f));
                        horn.transform.localRotation = Quaternion.Euler(0, 0, -s * 55);
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.25f, 0.1f, -0.02f), new Vector3(0.2f, 0.08f, 0.12f), fur);
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.12f, 0.12f, 0.15f), new Vector3(0.14f, 0.14f, 0.1f), new Color(0.35f, 0.2f, 0.1f)); // patch
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.03f, -0.12f, 0.29f), Vector3.one * 0.03f, dark, 0.5f);
                    }
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.09f, 0.19f), new Vector3(0.27f, 0.18f, 0.2f), pink);
                    break;
                case Species.Rabbit:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.09f, 0.4f, -0.02f), new Vector3(0.09f, 0.34f, 0.05f), fur);
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.09f, 0.4f, 0.0f), new Vector3(0.05f, 0.26f, 0.03f), pink);
                    }
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.03f, 0.205f), Vector3.one * 0.06f, pink, 0.5f);
                    P(PrimitiveType.Cube, h, new Vector3(0, -0.11f, 0.2f), new Vector3(0.07f, 0.07f, 0.02f), Color.white);
                    break;
                case Species.Dog:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = P(PrimitiveType.Sphere, h, new Vector3(s * 0.2f, 0.04f, -0.02f), new Vector3(0.09f, 0.26f, 0.15f), dark);
                        ear.transform.localRotation = Quaternion.Euler(0, 0, s * 10);
                    }
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.07f, 0.22f), new Vector3(0.17f, 0.13f, 0.22f), light);
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.03f, 0.335f), Vector3.one * 0.07f, Color.black, 0.6f);
                    P(PrimitiveType.Cube, h, new Vector3(0, -0.14f, 0.27f), new Vector3(0.05f, 0.02f, 0.1f), pink);
                    break;
                case Species.Cat:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = P(PrimitiveType.Cube, h, new Vector3(s * 0.14f, 0.22f, 0f), new Vector3(0.12f, 0.12f, 0.04f), fur);
                        ear.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        var inner = P(PrimitiveType.Cube, h, new Vector3(s * 0.14f, 0.21f, 0.025f), new Vector3(0.07f, 0.07f, 0.02f), pink);
                        inner.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        for (int w = 0; w < 2; w++)
                        {
                            var wh = P(PrimitiveType.Cube, h, new Vector3(s * 0.2f, -0.06f - w * 0.03f, 0.17f), new Vector3(0.2f, 0.01f, 0.01f), Color.white);
                            wh.transform.localRotation = Quaternion.Euler(0, 0, s * (6 - w * 12));
                        }
                    }
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.04f, 0.205f), Vector3.one * 0.05f, pink, 0.5f);
                    for (int i = -1; i <= 1; i++) P(PrimitiveType.Cube, h, new Vector3(i * 0.06f, 0.17f, 0.17f), new Vector3(0.02f, 0.07f, 0.02f), dark);
                    break;
                case Species.Sheep:
                    Vector3[] wool = { new Vector3(0, 0.2f, 0), new Vector3(-0.14f, 0.16f, 0), new Vector3(0.14f, 0.16f, 0), new Vector3(-0.18f, 0.02f, -0.07f), new Vector3(0.18f, 0.02f, -0.07f), new Vector3(0, 0.08f, -0.16f), new Vector3(0, 0.22f, 0.07f) };
                    foreach (var wv in wool) P(PrimitiveType.Sphere, h, wv, Vector3.one * 0.2f, Color.white, 0.05f);
                    for (int s = -1; s <= 1; s += 2)
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.23f, -0.02f, 0f), new Vector3(0.14f, 0.06f, 0.09f), dark);
                    P(PrimitiveType.Sphere, h, new Vector3(0, -0.07f, 0.19f), new Vector3(0.14f, 0.1f, 0.12f), dark);
                    break;
                default: // Elephant
                    for (int s = -1; s <= 1; s += 2)
                    {
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.3f, 0.03f, -0.04f), new Vector3(0.06f, 0.36f, 0.3f), fur);
                        P(PrimitiveType.Sphere, h, new Vector3(s * 0.285f, 0.03f, -0.04f), new Vector3(0.05f, 0.28f, 0.23f), pink);
                        var tusk = P(PrimitiveType.Capsule, h, new Vector3(s * 0.07f, -0.2f, 0.25f), new Vector3(0.03f, 0.07f, 0.03f), Color.white);
                        tusk.transform.localRotation = Quaternion.Euler(-35, 0, 0);
                    }
                    for (int i = 0; i < 4; i++)
                        P(PrimitiveType.Sphere, h, new Vector3(0, -0.04f - i * 0.1f, 0.21f + (i == 3 ? 0.04f : 0f)), Vector3.one * (0.12f - i * 0.012f), fur);
                    break;
            }
        }
    }
}
