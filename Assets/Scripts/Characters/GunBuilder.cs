using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Builds recognisable gun shapes (pistol, revolver, SMG, shotgun, rifle, AK, sniper, minigun) from primitives.
    /// Local axes: Y is the barrel axis (muzzle at negative Y, the hand grips near Y = -0.08), Z is up, X is sideways.
    /// </summary>
    public static class GunBuilder
    {
        static readonly Color Steel = new Color(0.55f, 0.56f, 0.6f);
        static readonly Color Dark = new Color(0.09f, 0.09f, 0.11f);
        static readonly Color Wood = new Color(0.42f, 0.25f, 0.1f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.2f);

        static GameObject B(Transform p, Vector3 pos, Vector3 size, Color c, float rotX = 0f, float smooth = 0.55f, float metal = 0.6f)
        {
            var g = Prim.Make(PrimitiveType.Cube, p, pos, size, c, false, smooth, metal);
            g.transform.localRotation = Quaternion.Euler(rotX, 0, 0);
            return g;
        }

        /// <summary>Cylinder along the barrel axis, centred at pos.</summary>
        static GameObject C(Transform p, Vector3 pos, float dia, float len, Color c, float metal = 0.85f)
        {
            return Prim.Make(PrimitiveType.Cylinder, p, pos, new Vector3(dia, len * 0.5f, dia), c, false, 0.7f, metal);
        }

        public static void Build(Transform g, WeaponDef w)
        {
            float L = w.gunLength;
            Color body = w.color;
            switch (w.shape)
            {
                case "revolver":
                    B(g, new Vector3(0, -0.09f, 0.02f), new Vector3(0.04f, 0.15f, 0.07f), body, 0, 0.8f, 0.9f);
                    C(g, new Vector3(0, -0.13f, 0.03f), 0.07f, 0.1f, Steel);                          // cylinder drum
                    C(g, new Vector3(0, -0.24f, 0.045f), 0.03f, 0.2f, body, 0.9f);                    // barrel
                    B(g, new Vector3(0, -0.02f, -0.075f), new Vector3(0.04f, 0.06f, 0.15f), Wood, -20f);
                    B(g, new Vector3(0, -0.005f, 0.07f), new Vector3(0.015f, 0.03f, 0.03f), Dark);   // hammer
                    break;

                case "smg":
                    B(g, new Vector3(0, -L * 0.5f, 0.025f), new Vector3(0.055f, L * 0.75f, 0.075f), body, 0, 0.5f, 0.7f);
                    C(g, new Vector3(0, -L * 0.93f, 0.03f), 0.022f, L * 0.22f, Steel);
                    B(g, new Vector3(0, -L * 0.45f, -0.12f), new Vector3(0.035f, 0.06f, 0.17f), Dark);    // magazine
                    B(g, new Vector3(0, -0.05f, -0.09f), new Vector3(0.04f, 0.055f, 0.14f), Dark, -10f);  // grip
                    B(g, new Vector3(0, 0.08f, 0.01f), new Vector3(0.025f, 0.16f, 0.03f), Steel);        // folded stock
                    B(g, new Vector3(0, -L * 0.2f, 0.075f), new Vector3(0.015f, 0.02f, 0.025f), Dark);   // sight
                    break;

                case "shotgun":
                    B(g, new Vector3(0, -0.14f, 0.02f), new Vector3(0.055f, 0.24f, 0.085f), body, 0, 0.5f, 0.6f);
                    C(g, new Vector3(0, -L * 0.62f, 0.045f), 0.032f, L * 0.8f, Steel);               // barrel
                    C(g, new Vector3(0, -L * 0.55f, 0.0f), 0.028f, L * 0.6f, Steel);                 // magazine tube
                    B(g, new Vector3(0, -L * 0.5f, 0.012f), new Vector3(0.065f, 0.2f, 0.05f), Wood); // pump forend
                    B(g, new Vector3(0, 0.1f, -0.01f), new Vector3(0.05f, 0.26f, 0.1f), Wood, 8f);   // stock
                    C(g, new Vector3(0, -L * 0.96f, 0.065f), 0.012f, 0.02f, Gold);                   // bead sight
                    break;

                case "rifle":
                case "goldrifle":
                {
                    bool gold = w.shape == "goldrifle";
                    Color wood = gold ? Gold : Wood;
                    Color metal = gold ? Gold : Steel;
                    float mm = gold ? 1f : 0.85f;
                    B(g, new Vector3(0, -0.2f, 0.02f), new Vector3(0.055f, 0.32f, 0.08f), gold ? Gold : body, 0, gold ? 1f : 0.5f, gold ? 1f : 0.6f);
                    C(g, new Vector3(0, -L * 0.72f, 0.03f), 0.026f, L * 0.56f, metal, mm);
                    B(g, new Vector3(0, -L * 0.5f, 0.02f), new Vector3(0.06f, L * 0.34f, 0.07f), wood, 0, gold ? 1f : 0.4f, gold ? 1f : 0.1f);
                    B(g, new Vector3(0, 0.1f, -0.005f), new Vector3(0.05f, 0.3f, 0.1f), wood, 6f, gold ? 1f : 0.4f, gold ? 1f : 0.1f);
                    B(g, new Vector3(0, -0.22f, -0.11f), new Vector3(0.04f, 0.07f, 0.17f), gold ? Gold : Dark);
                    C(g, new Vector3(0, -0.2f, 0.095f), 0.04f, 0.22f, Dark);                          // scope
                    Prim.Glow(PrimitiveType.Sphere, g, new Vector3(0, -0.31f, 0.095f), Vector3.one * 0.038f, new Color(0.4f, 0.8f, 1f), 2f);
                    if (gold)
                    {
                        Gems.Diamond(g, new Vector3(0.032f, -0.2f, 0.03f), 0.035f, new Color(0.7f, 0.95f, 1f));
                        Gems.Diamond(g, new Vector3(-0.032f, -0.2f, 0.03f), 0.035f, new Color(0.7f, 0.95f, 1f));
                        Gems.Diamond(g, new Vector3(0, -0.35f, 0.055f), 0.03f, new Color(1f, 0.5f, 0.8f));
                    }
                    break;
                }

                case "ak":
                    B(g, new Vector3(0, -0.2f, 0.02f), new Vector3(0.055f, 0.34f, 0.08f), Dark, 0, 0.4f, 0.7f);
                    C(g, new Vector3(0, -L * 0.74f, 0.03f), 0.024f, L * 0.5f, Steel);
                    C(g, new Vector3(0, -L * 0.5f, 0.07f), 0.016f, L * 0.42f, Steel);                 // gas tube
                    B(g, new Vector3(0, -L * 0.47f, 0.015f), new Vector3(0.06f, L * 0.3f, 0.065f), Wood, 0, 0.4f, 0.05f);
                    B(g, new Vector3(0, 0.1f, -0.01f), new Vector3(0.05f, 0.3f, 0.1f), Wood, 8f, 0.4f, 0.05f);
                    B(g, new Vector3(0, -0.27f, -0.12f), new Vector3(0.04f, 0.075f, 0.22f), Dark, 22f); // curved magazine
                    B(g, new Vector3(0, -L * 0.93f, 0.065f), new Vector3(0.012f, 0.015f, 0.04f), Dark); // front sight
                    break;

                case "sniper":
                    B(g, new Vector3(0, -0.2f, 0.02f), new Vector3(0.05f, 0.34f, 0.075f), body, 0, 0.5f, 0.6f);
                    C(g, new Vector3(0, -L * 0.7f, 0.03f), 0.03f, L * 0.62f, Steel);
                    C(g, new Vector3(0, -L * 0.95f, 0.03f), 0.045f, 0.12f, Dark);                      // muzzle brake
                    C(g, new Vector3(0, -0.28f, 0.1f), 0.055f, 0.34f, Dark);                           // big scope
                    Prim.Glow(PrimitiveType.Sphere, g, new Vector3(0, -0.45f, 0.1f), Vector3.one * 0.05f, new Color(0.4f, 0.9f, 1f), 2.2f);
                    Prim.Glow(PrimitiveType.Sphere, g, new Vector3(0, -0.11f, 0.1f), Vector3.one * 0.045f, new Color(1f, 0.4f, 0.3f), 1.5f);
                    B(g, new Vector3(0.03f, -L * 0.78f, -0.05f), new Vector3(0.01f, 0.012f, 0.11f), Steel, 0, 0.6f, 0.8f);   // bipod
                    B(g, new Vector3(-0.03f, -L * 0.78f, -0.05f), new Vector3(0.01f, 0.012f, 0.11f), Steel, 0, 0.6f, 0.8f);
                    B(g, new Vector3(0, 0.12f, -0.015f), new Vector3(0.055f, 0.34f, 0.11f), body, 5f, 0.4f, 0.3f);           // stock
                    B(g, new Vector3(0, 0.1f, 0.05f), new Vector3(0.05f, 0.18f, 0.03f), Dark);                               // cheek rest
                    B(g, new Vector3(0, -0.2f, -0.1f), new Vector3(0.035f, 0.06f, 0.1f), Dark);
                    break;

                case "minigun":
                    C(g, new Vector3(0, -0.2f, 0f), 0.14f, 0.3f, body, 0.9f);                         // motor housing
                    C(g, new Vector3(0, -0.4f, 0f), 0.11f, 0.06f, Dark);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        C(g, new Vector3(Mathf.Cos(a) * 0.04f, -0.6f, Mathf.Sin(a) * 0.04f), 0.026f, 0.42f, Steel);
                    }
                    C(g, new Vector3(0, -0.74f, 0f), 0.13f, 0.03f, Dark);                             // front ring
                    B(g, new Vector3(0, -0.2f, 0.12f), new Vector3(0.03f, 0.22f, 0.04f), Dark);        // carry handle
                    B(g, new Vector3(0, -0.1f, -0.13f), new Vector3(0.13f, 0.2f, 0.1f), new Color(0.2f, 0.28f, 0.15f)); // ammo box
                    break;

                default: // pistol
                    B(g, new Vector3(0, -0.14f, 0.03f), new Vector3(0.045f, 0.26f, 0.055f), body, 0, 0.9f, 0.9f);
                    C(g, new Vector3(0, -0.27f, 0.03f), 0.025f, 0.05f, Steel);
                    B(g, new Vector3(0, -0.04f, -0.075f), new Vector3(0.045f, 0.06f, 0.15f), Dark, -12f);
                    B(g, new Vector3(0, -0.1f, -0.02f), new Vector3(0.02f, 0.07f, 0.015f), Dark);
                    B(g, new Vector3(0, -0.01f, 0.065f), new Vector3(0.02f, 0.02f, 0.02f), Dark);
                    break;
            }
        }
    }
}
