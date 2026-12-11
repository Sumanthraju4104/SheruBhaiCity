using UnityEngine;

namespace SheruBhai
{
    /// <summary>Builds the four vehicles from primitives: gold car, diamond car, tractor and Royal Enfield bike.</summary>
    public static class VehicleBuilder
    {
        static readonly Color Tire = new Color(0.07f, 0.07f, 0.07f);

        /// <summary>AI-driven village vehicle. Bikes and tractors get a visible animal rider.</summary>
        public static Vehicle SpawnTraffic(VehicleKind kind, Color tint, Vector3 pos, float yaw)
        {
            var def = kind == VehicleKind.CivCar ? VehicleDefs.CivCar : kind == VehicleKind.CivBike ? VehicleDefs.CivBike : VehicleDefs.CivTractor;
            var v = Spawn(def, pos, yaw, tint);
            v.aiControlled = true;
            if (def.open)
            {
                var holder = new GameObject("Rider").transform;
                holder.SetParent(v.transform, false);
                holder.localPosition = def.seat - Vector3.up * 0.86f;
                var species = (Species[])System.Enum.GetValues(typeof(Species));
                var sp = species[Random.Range(0, species.Length)];
                var rig = CivilianBuilder.Build(sp, holder, tint, new Color(0.9f, 0.9f, 0.85f), false, Random.value < 0.5f, new Color(0.9f, 0.5f, 0.1f));
                var anim = holder.gameObject.AddComponent<ProcAnimator>();
                anim.rig = rig;
                anim.armed = false;
                anim.seated = true;
            }
            return v;
        }

        public static Vehicle Spawn(VehicleDef def, Vector3 pos, float yaw, Color? tint = null)
        {
            var go = new GameObject(def.name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = (def.kind == VehicleKind.Tractor || def.kind == VehicleKind.CivTractor || def.kind == VehicleKind.Suv) ? 1800f : (def.kind == VehicleKind.RoyalEnfield || def.kind == VehicleKind.SportBike || def.kind == VehicleKind.CruiserBike || def.kind == VehicleKind.SheruBike || def.kind == VehicleKind.CivBike) ? 250f : 1300f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.useGravity = false;
            rb.isKinematic = true;   // driven by Vehicle.FixedUpdate (arcade), not by physics forces

            var v = go.AddComponent<Vehicle>();
            v.def = def;
            var vis = new GameObject("Visual").transform;
            vis.SetParent(go.transform, false);

            var box = go.AddComponent<BoxCollider>();
            switch (def.kind)
            {
                case VehicleKind.GoldCar:
                    Car(v, vis, new Color(1f, 0.78f, 0.15f), new Color(1f, 0.9f, 0.4f), false);
                    box.size = new Vector3(2.0f, 1.2f, 4.2f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.DiamondCar:
                    Car(v, vis, new Color(0.65f, 0.93f, 1f), new Color(1f, 1f, 1f), true);
                    box.size = new Vector3(2.0f, 1.1f, 4.2f); box.center = new Vector3(0, 0.6f, 0);
                    break;
                case VehicleKind.Limo:
                    Limo(v, vis);
                    box.size = new Vector3(2.0f, 1.2f, 5.8f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.Suv:
                    Suv(v, vis);
                    box.size = new Vector3(2.1f, 1.6f, 4.5f); box.center = new Vector3(0, 0.9f, 0);
                    break;
                case VehicleKind.RareBlackPearl:
                    Super(v, vis, new Color(0.03f, 0.03f, 0.05f), new Color(1f, 0.8f, 0.2f), new Color(0.6f, 0.2f, 1f), new Color(0.8f, 0.5f, 1f), 6, 1f, true, false);
                    box.size = new Vector3(2.0f, 1.2f, 4.4f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.RareMaharaja:
                    Super(v, vis, new Color(1f, 0.72f, 0.08f), new Color(1f, 0.95f, 0.7f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.15f, 0.2f), 10, 1.15f, false, false);
                    box.size = new Vector3(2.0f, 1.25f, 5.0f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.RareEmerald:
                    Super(v, vis, new Color(0.03f, 0.55f, 0.28f), new Color(1f, 0.82f, 0.25f), new Color(0.1f, 1f, 0.5f), new Color(0.75f, 1f, 0.9f), 12, 1.05f, true, false);
                    box.size = new Vector3(2.0f, 1.2f, 4.6f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.RareVega:
                    Super(v, vis, new Color(0.7f, 0.95f, 1f), Color.white, new Color(0.3f, 0.9f, 1f), new Color(0.9f, 1f, 1f), 18, 1f, true, true);
                    box.size = new Vector3(2.0f, 1.0f, 4.4f); box.center = new Vector3(0, 0.55f, 0);
                    break;
                case VehicleKind.RarePlatinum:
                    Super(v, vis, new Color(0.86f, 0.88f, 0.95f), new Color(1f, 0.85f, 0.3f), new Color(0.9f, 0.95f, 1f), new Color(0.85f, 0.97f, 1f), 40, 1.2f, true, false);
                    box.size = new Vector3(2.0f, 1.25f, 5.2f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.SpeedBoat:
                    Boat(v, vis);
                    box.size = new Vector3(2.0f, 1.0f, 5.2f); box.center = new Vector3(0, 0.55f, 0);
                    break;
                case VehicleKind.Helicopter:
                    Heli(v, vis);
                    box.size = new Vector3(2.4f, 2.2f, 6.2f); box.center = new Vector3(0, 1.2f, -0.6f);
                    break;
                case VehicleKind.CivCar:
                    Car(v, vis, tint ?? Color.red, new Color(0.85f, 0.85f, 0.9f), false);
                    box.size = new Vector3(2.0f, 1.2f, 4.2f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.Tractor:
                case VehicleKind.CivTractor:
                    Tractor(v, vis);
                    box.size = new Vector3(2.4f, 1.9f, 3.4f); box.center = new Vector3(0, 1.0f, 0);
                    break;
                case VehicleKind.SportBike:
                    Bike(v, vis, 1);
                    box.size = new Vector3(0.7f, 1.1f, 2.1f); box.center = new Vector3(0, 0.6f, 0);
                    break;
                case VehicleKind.SheruBike:
                    Bike(v, vis, 3);
                    box.size = new Vector3(0.75f, 1.1f, 2.2f); box.center = new Vector3(0, 0.6f, 0);
                    break;
                case VehicleKind.CruiserBike:
                    Bike(v, vis, 2);
                    box.size = new Vector3(0.8f, 1.1f, 2.3f); box.center = new Vector3(0, 0.6f, 0);
                    break;
                default:
                    Bike(v, vis, 0);
                    box.size = new Vector3(0.7f, 1.1f, 2.0f); box.center = new Vector3(0, 0.6f, 0);
                    break;
            }

            var h = go.AddComponent<Health>();
            h.Init(Team.Neutral, 1e9f);
            v.health = h;

            Tuning.Apply(v);   // saved paint / neon / wheels / spoiler
            Util.SetLayer(go, Layers.Characters);
            return v;
        }

        /// <summary>Seat positions (local) for bodyguards / Chota Sheru. Visible only on open vehicles.</summary>
        public static Vector3[] PassengerSeats(VehicleDef def)
        {
            var seats = new Vector3[def.passengers];
            for (int i = 0; i < seats.Length; i++)
            {
                switch (def.kind)
                {
                    case VehicleKind.Tractor:
                    case VehicleKind.CivTractor:
                        seats[i] = new Vector3(i == 0 ? -0.85f : 0.85f, 1.3f, -1.0f); break;
                    case VehicleKind.RoyalEnfield:
                    case VehicleKind.SportBike:
                    case VehicleKind.CruiserBike:
                    case VehicleKind.SheruBike:
                    case VehicleKind.CivBike:
                        seats[i] = new Vector3(0, 1.0f, -0.75f); break;
                    default:
                        seats[i] = new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.9f, -0.7f - (i / 2) * 0.6f); break;
                }
            }
            return seats;
        }

        /// <summary>
        /// Rare collection car: low wide body, glass canopy, glowing lights and underglow, optional wing,
        /// and a scatter of real cut diamonds / gems on the bonnet, roof and sides.
        /// </summary>
        static void Super(Vehicle v, Transform t, Color body, Color trim, Color glow, Color gem, int gems, float len, bool wing, bool crystal)
        {
            var glass = new Color(0.04f, 0.07f, 0.12f);
            float L = 4.3f * len;
            // main body
            var low = Prim.Box(t, new Vector3(0, 0.55f, 0), new Vector3(1.95f, 0.48f, L), body, false, 1f, 0.9f);
            Body(v, low);
            if (crystal) low.GetComponent<Renderer>().sharedMaterial = Mat.Glow(body, 0.5f, 1f, 0.4f);
            var hood = Prim.Box(t, new Vector3(0, 0.84f, L * 0.28f), new Vector3(1.75f, 0.14f, L * 0.36f), body, false, 1f, 0.9f);
            hood.transform.localRotation = Quaternion.Euler(6, 0, 0);
            Body(v, hood);
            Prim.Box(t, new Vector3(0, 0.82f, -L * 0.3f), new Vector3(1.8f, 0.2f, L * 0.3f), body, false, 1f, 0.9f);         // rear deck
            // canopy
            Prim.Box(t, new Vector3(0, 1.08f, -0.15f * len), new Vector3(1.6f, 0.4f, 1.9f * len), glass, false, 1f, 0.6f);
            var wind = Prim.Box(t, new Vector3(0, 1.05f, 0.85f * len), new Vector3(1.55f, 0.05f, 0.85f), glass, false, 1f, 0.6f);
            wind.transform.localRotation = Quaternion.Euler(-32, 0, 0);
            Body(v, Prim.Box(t, new Vector3(0, 1.3f, -0.2f * len), new Vector3(1.55f, 0.06f, 1.6f * len), body, false, 1f, 0.9f));   // roof
            // side stripes and skirts
            foreach (float x in new[] { -0.99f, 0.99f })
            {
                Prim.Box(t, new Vector3(x, 0.6f, 0), new Vector3(0.03f, 0.07f, L * 0.9f), trim, false, 1f, 1f);
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(x * 0.96f, 0.36f, 0), new Vector3(0.04f, 0.04f, L * 0.7f), glow, 2.2f);
            }
            // lights
            foreach (float x in new[] { -0.62f, 0.62f })
            {
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(x, 0.72f, L * 0.5f), new Vector3(0.4f, 0.1f, 0.06f), Color.white, 3f);
                Prim.Glow(PrimitiveType.Sphere, t, new Vector3(x, 0.72f, -L * 0.5f), new Vector3(0.18f, 0.1f, 0.1f), Color.red, 3f);
            }
            Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.74f, -L * 0.5f - 0.01f), new Vector3(1.2f, 0.05f, 0.04f), Color.red, 2.5f);
            Prim.Box(t, new Vector3(0, 0.45f, L * 0.5f + 0.02f), new Vector3(1.9f, 0.16f, 0.12f), trim, false, 1f, 1f);       // front splitter / grille bar
            // underglow slab (shines on the road)
            Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.1f, 0), new Vector3(1.7f, 0.02f, L * 0.85f), glow, 2f);
            if (wing)
            {
                foreach (float x in new[] { -0.6f, 0.6f }) Prim.Box(t, new Vector3(x, 1.02f, -L * 0.45f), new Vector3(0.07f, 0.35f, 0.1f), trim, false, 1f, 1f);
                Prim.Box(t, new Vector3(0, 1.22f, -L * 0.47f), new Vector3(1.95f, 0.06f, 0.55f), body, false, 1f, 0.9f);
                Prim.Box(t, new Vector3(0, 1.255f, -L * 0.47f), new Vector3(1.95f, 0.012f, 0.1f), trim, false, 1f, 1f);
            }
            // diamonds / gems
            int n = 0;
            for (int i = 0; i < gems && n < gems; i++, n++)
            {
                Vector3 p;
                switch (i % 4)
                {
                    case 0: p = new Vector3(((i / 4) % 5 - 2) * 0.33f, 0.99f, L * 0.18f + (i / 20) * 0.35f); break;      // bonnet
                    case 1: p = new Vector3(((i / 4) % 4 - 1.5f) * 0.36f, 1.37f, -0.2f * len + ((i / 16) - 0.5f) * 0.5f); break; // roof
                    case 2: p = new Vector3(0.99f, 0.74f, ((i / 4) % 6 - 2.5f) * L * 0.14f); break;                     // right side
                    default: p = new Vector3(-0.99f, 0.74f, ((i / 4) % 6 - 2.5f) * L * 0.14f); break;                    // left side
                }
                Gems.Diamond(t, p, i % 4 == 1 ? 0.2f : 0.15f, gem);
            }
            Gems.Diamond(t, new Vector3(0, 0.98f, L * 0.5f - 0.1f), 0.28f, gem);                                         // hood ornament
            float wr = 0.4f;
            Wheel(v, t, new Vector3(-1.0f, wr, L * 0.3f), wr, 0.32f, trim, true);
            Wheel(v, t, new Vector3(1.0f, wr, L * 0.3f), wr, 0.32f, trim, true);
            Wheel(v, t, new Vector3(-1.0f, wr, -L * 0.3f), wr, 0.34f, trim, false);
            Wheel(v, t, new Vector3(1.0f, wr, -L * 0.3f), wr, 0.34f, trim, false);
        }

        static void Limo(Vehicle v, Transform t)
        {
            var white = new Color(0.97f, 0.97f, 0.98f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var glass = new Color(0.06f, 0.09f, 0.14f);
            Body(v, Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.95f, 0.6f, 5.6f), white, false, 0.95f, 0.6f));
            Prim.Box(t, new Vector3(0, 1.15f, -0.4f), new Vector3(1.75f, 0.5f, 3.7f), glass, false, 1f, 0.5f);
            Body(v, Prim.Box(t, new Vector3(0, 1.43f, -0.4f), new Vector3(1.8f, 0.08f, 3.8f), white, false, 0.95f, 0.6f));
            foreach (float x in new[] { -0.98f, 0.98f }) Prim.Box(t, new Vector3(x, 0.72f, 0), new Vector3(0.03f, 0.1f, 5.6f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, 2.82f), new Vector3(1.98f, 0.22f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, -2.82f), new Vector3(1.98f, 0.22f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.0f, 2.1f), new Vector3(0.22f, 0.22f, 0.3f), gold, false, 1f, 1f);   // bonnet ornament
            foreach (float x in new[] { -0.65f, 0.65f })
            {
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.7f, 2.8f), Vector3.one * 0.28f, Color.white, false, 1f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.7f, -2.8f), Vector3.one * 0.22f, Color.red, false, 1f);
            }
            // diamonds along the roof, bonnet and sides + gold glow underneath
            var ice = new Color(0.8f, 0.95f, 1f);
            for (int i = 0; i < 6; i++) Gems.Diamond(t, new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 1.5f, -2.0f + i * 0.7f), 0.17f, ice);
            for (int i = 0; i < 5; i++) Gems.Diamond(t, new Vector3((i - 2) * 0.32f, 1.0f, 1.6f), 0.14f, ice);
            Gems.Diamond(t, new Vector3(0, 1.28f, 2.35f), 0.26f, Color.white);
            Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0), new Vector3(1.7f, 0.02f, 5.0f), gold, 2f);
            Wheel(v, t, new Vector3(-1.0f, 0.38f, 1.9f), 0.38f, 0.3f, gold, true);
            Wheel(v, t, new Vector3(1.0f, 0.38f, 1.9f), 0.38f, 0.3f, gold, true);
            Wheel(v, t, new Vector3(-1.0f, 0.38f, -1.9f), 0.38f, 0.3f, gold, false);
            Wheel(v, t, new Vector3(1.0f, 0.38f, -1.9f), 0.38f, 0.3f, gold, false);
        }

        static void Suv(Vehicle v, Transform t)
        {
            var black = new Color(0.08f, 0.08f, 0.1f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var chrome = new Color(0.85f, 0.85f, 0.9f);
            var glass = new Color(0.1f, 0.14f, 0.2f);
            Body(v, Prim.Box(t, new Vector3(0, 0.8f, 0), new Vector3(2.0f, 0.8f, 4.4f), black, false, 0.9f, 0.6f));
            Prim.Box(t, new Vector3(0, 1.5f, -0.3f), new Vector3(1.85f, 0.7f, 2.9f), glass, false, 1f, 0.5f);
            Body(v, Prim.Box(t, new Vector3(0, 1.9f, -0.3f), new Vector3(1.9f, 0.08f, 3.0f), black, false, 0.9f, 0.6f));
            foreach (float x in new[] { -0.75f, 0.75f }) Prim.Box(t, new Vector3(x, 2.0f, -0.3f), new Vector3(0.06f, 0.06f, 2.8f), chrome, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.55f, 2.22f), new Vector3(2.05f, 0.25f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.55f, -2.22f), new Vector3(2.05f, 0.25f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.95f, 2.21f), new Vector3(1.0f, 0.3f, 0.05f), chrome, false, 0.9f, 1f);   // grille
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.95f, 2.2f), Vector3.one * 0.26f, Color.white, false, 1f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.95f, -2.2f), Vector3.one * 0.22f, Color.red, false, 1f);
            }
            // diamond grille studs and roof rail gems, gold glow underneath
            var ice = new Color(0.8f, 0.95f, 1f);
            for (int i = 0; i < 5; i++) Gems.Diamond(t, new Vector3((i - 2) * 0.22f, 0.95f, 2.27f), 0.11f, ice);
            for (int i = 0; i < 4; i++) { Gems.Diamond(t, new Vector3(-0.75f, 2.1f, -1.2f + i * 0.8f), 0.12f, ice); Gems.Diamond(t, new Vector3(0.75f, 2.1f, -1.2f + i * 0.8f), 0.12f, ice); }
            Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0), new Vector3(1.7f, 0.02f, 4.2f), gold, 2f);
            Wheel(v, t, new Vector3(-1.05f, 0.45f, 1.4f), 0.45f, 0.32f, chrome, true);
            Wheel(v, t, new Vector3(1.05f, 0.45f, 1.4f), 0.45f, 0.32f, chrome, true);
            Wheel(v, t, new Vector3(-1.05f, 0.45f, -1.4f), 0.45f, 0.32f, chrome, false);
            Wheel(v, t, new Vector3(1.05f, 0.45f, -1.4f), 0.45f, 0.32f, chrome, false);
        }

        static void Body(Vehicle v, GameObject g) { v.body.Add(g.GetComponent<Renderer>()); }

        static Transform Wheel(Vehicle v, Transform parent, Vector3 pos, float radius, float width, Color rim, bool front)
        {
            var pivot = new GameObject("Wheel").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            Prim.Make(PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), Tire, false, 0.1f).transform.localRotation = Quaternion.Euler(0, 0, 90);
            var r = Prim.Make(PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(radius * 1.2f, width * 0.55f, radius * 1.2f), rim, false, 0.8f, 0.9f);
            r.transform.localRotation = Quaternion.Euler(0, 0, 90);
            v.rims.Add(r.GetComponent<Renderer>());
            if (front) v.frontWheels.Add(pivot); else v.wheels.Add(pivot);
            return pivot;
        }

        static void Car(Vehicle v, Transform t, Color body, Color trim, bool diamond)
        {
            float metal = diamond ? 0.6f : 0.95f;
            float smooth = diamond ? 1f : 0.85f;
            var glass = new Color(0.08f, 0.12f, 0.18f);
            Body(v, Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.55f, 4.2f), body, false, smooth, metal));
            Prim.Box(t, new Vector3(0, 1.12f, -0.25f), new Vector3(1.7f, 0.5f, 2.1f), glass, false, 1f, 0.5f);
            Body(v, Prim.Box(t, new Vector3(0, 1.4f, -0.25f), new Vector3(1.75f, 0.08f, 2.15f), body, false, smooth, metal));
            Prim.Box(t, new Vector3(0, 0.45f, 2.12f), new Vector3(1.95f, 0.22f, 0.2f), trim, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, -2.12f), new Vector3(1.95f, 0.22f, 0.2f), trim, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(-0.65f, 0.7f, 2.1f), Vector3.one * 0.28f, Color.white, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.65f, 0.7f, 2.1f), Vector3.one * 0.28f, Color.white, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(-0.65f, 0.7f, -2.1f), Vector3.one * 0.22f, Color.red, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.65f, 0.7f, -2.1f), Vector3.one * 0.22f, Color.red, false, 1f);
            if (diamond)
            {
                // the whole car is covered in diamonds: bonnet, boot, roof, doors, windows, nose and tail
                var ice = new Color(0.75f, 0.95f, 1f);
                var A = new System.Collections.Generic.List<Vector4>();
                var B = new System.Collections.Generic.List<Vector4>();
                int n = 0;
                System.Action<float, float, float, float> add = (x, y, z, sz) => { (n++ % 2 == 0 ? A : B).Add(new Vector4(x, y, z, sz)); };
                for (float x = -0.8f; x <= 0.81f; x += 0.2f)
                {
                    for (float z = 0.9f; z <= 2.0f; z += 0.2f) add(x, 0.93f, z, 0.2f);          // bonnet
                    for (float z = -2.0f; z <= -1.35f; z += 0.2f) add(x, 0.93f, z, 0.2f);       // boot
                    for (float y = 0.42f; y <= 0.86f; y += 0.15f) { add(x, y, 2.13f, 0.18f); add(x, y, -2.13f, 0.18f); }   // nose and tail
                }
                for (float x = -0.72f; x <= 0.73f; x += 0.2f)
                    for (float z = -1.2f; z <= 0.7f; z += 0.2f) add(x, 1.46f, z, 0.2f);          // roof
                foreach (float x in new[] { -0.98f, 0.98f })
                {
                    for (float z = -2.0f; z <= 2.0f; z += 0.2f)
                        for (float y = 0.5f; y <= 0.82f; y += 0.16f) add(x, y, z, 0.17f);        // doors and wings
                    for (float z = -1.2f; z <= 0.7f; z += 0.2f)
                        for (float y = 0.98f; y <= 1.3f; y += 0.16f) add(x * 0.9f, y, z, 0.16f); // side windows
                }
                GemCluster.Make(t, A, ice);
                GemCluster.Make(t, B, Color.white);
                Gems.Diamond(t, new Vector3(0, 1.75f, -0.25f), 0.4f, Color.white, true);
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.02f, 3.6f), new Color(0.4f, 0.9f, 1f), 2f);   // underglow
            }
            else
            {
                Prim.Box(t, new Vector3(0, 0.93f, 1.3f), new Vector3(0.12f, 0.02f, 1.4f), new Color(0.8f, 0.05f, 0.1f), false, 0.9f); // red stripe
                if (body.r > 0.9f && body.g > 0.7f && body.b < 0.3f)
                {
                    // the gold car: gold glow underneath and a few rubies
                    Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.02f, 3.6f), new Color(1f, 0.7f, 0.1f), 2f);
                    for (int i = 0; i < 3; i++) Gems.Diamond(t, new Vector3((i - 1) * 0.45f, 0.98f, 1.5f), 0.14f, new Color(1f, 0.2f, 0.3f));
                }
            }
            Wheel(v, t, new Vector3(-1.0f, 0.38f, 1.35f), 0.38f, 0.3f, trim, true);
            Wheel(v, t, new Vector3(1.0f, 0.38f, 1.35f), 0.38f, 0.3f, trim, true);
            Wheel(v, t, new Vector3(-1.0f, 0.38f, -1.35f), 0.38f, 0.3f, trim, false);
            Wheel(v, t, new Vector3(1.0f, 0.38f, -1.35f), 0.38f, 0.3f, trim, false);
        }

        static void Tractor(Vehicle v, Transform t)
        {
            var green = new Color(0.1f, 0.55f, 0.15f);
            var yellow = new Color(0.95f, 0.8f, 0.1f);
            Prim.Box(t, new Vector3(0, 1.05f, 0.5f), new Vector3(1.2f, 0.9f, 2.2f), green, false, 0.4f, 0.2f);         // engine hood
            Prim.Box(t, new Vector3(0, 0.95f, -0.8f), new Vector3(1.5f, 0.5f, 1.4f), green, false, 0.4f, 0.2f);          // rear body
            Prim.Box(t, new Vector3(0, 1.3f, -0.55f), new Vector3(0.6f, 0.15f, 0.6f), new Color(0.15f, 0.1f, 0.08f));  // seat
            Prim.Box(t, new Vector3(0, 1.55f, -0.8f), new Vector3(0.6f, 0.5f, 0.1f), new Color(0.15f, 0.1f, 0.08f));
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.35f, 1.9f, 1.2f), new Vector3(0.12f, 0.5f, 0.12f), new Color(0.15f, 0.15f, 0.15f), false, 0.8f, 0.8f); // exhaust
            Prim.Box(t, new Vector3(0, 1.4f, 1.55f), new Vector3(1.0f, 0.3f, 0.1f), yellow, false, 0.4f);              // grille
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f, 0.2f), new Vector3(0.25f, 0.05f, 0.25f), Color.black, false, 0.5f).transform.localRotation = Quaternion.Euler(60, 0, 0); // steering wheel
            // canopy
            foreach (var x in new[] { -0.7f, 0.7f })
                foreach (var z in new[] { -1.4f, -0.1f })
                    Prim.Box(t, new Vector3(x, 2.0f, z), new Vector3(0.08f, 1.3f, 0.08f), yellow, false, 0.4f);
            Prim.Box(t, new Vector3(0, 2.65f, -0.75f), new Vector3(1.7f, 0.08f, 1.6f), yellow, false, 0.4f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(-0.4f, 1.0f, 1.62f), Vector3.one * 0.22f, Color.white, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.4f, 1.0f, 1.62f), Vector3.one * 0.22f, Color.white, false, 1f);
            Wheel(v, t, new Vector3(-0.95f, 0.9f, -0.9f), 0.9f, 0.5f, yellow, false);
            Wheel(v, t, new Vector3(0.95f, 0.9f, -0.9f), 0.9f, 0.5f, yellow, false);
            Wheel(v, t, new Vector3(-0.65f, 0.45f, 1.2f), 0.45f, 0.3f, yellow, true);
            Wheel(v, t, new Vector3(0.65f, 0.45f, 1.2f), 0.45f, 0.3f, yellow, true);
        }

        static void Boat(Vehicle v, Transform t)
        {
            var white = new Color(0.96f, 0.97f, 1f);
            var blue = new Color(0.08f, 0.3f, 0.75f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var glass = new Color(0.1f, 0.2f, 0.3f);
            Prim.Box(t, new Vector3(0, 0.45f, 0), new Vector3(1.9f, 0.55f, 4.4f), white, false, 0.95f, 0.4f);                       // hull
            Prim.Box(t, new Vector3(0, 0.12f, -0.2f), new Vector3(1.5f, 0.3f, 4.0f), blue, false, 0.9f, 0.4f);                        // keel
            var bow = Prim.Box(t, new Vector3(0, 0.55f, 2.55f), new Vector3(1.5f, 0.4f, 1.8f), white, false, 0.95f, 0.4f);           // pointed bow
            bow.transform.localRotation = Quaternion.Euler(-14, 0, 0);
            Prim.Box(t, new Vector3(0, 0.76f, 0.9f), new Vector3(1.7f, 0.06f, 1.9f), blue, false, 0.9f, 0.4f);                       // foredeck
            var wind = Prim.Box(t, new Vector3(0, 1.05f, 0.75f), new Vector3(1.5f, 0.55f, 0.06f), glass, false, 1f, 0.5f);            // windscreen
            wind.transform.localRotation = Quaternion.Euler(-28, 0, 0);
            Prim.Box(t, new Vector3(-0.45f, 0.95f, -0.5f), new Vector3(0.5f, 0.35f, 0.5f), new Color(0.15f, 0.1f, 0.08f), false, 0.4f); // seats
            Prim.Box(t, new Vector3(0.45f, 0.95f, -0.5f), new Vector3(0.5f, 0.35f, 0.5f), new Color(0.15f, 0.1f, 0.08f), false, 0.4f);
            Prim.Box(t, new Vector3(0, 0.95f, -1.4f), new Vector3(1.4f, 0.4f, 0.5f), new Color(0.15f, 0.1f, 0.08f), false, 0.4f);      // rear bench
            foreach (float x in new[] { -0.96f, 0.96f }) Prim.Box(t, new Vector3(x, 0.62f, 0), new Vector3(0.04f, 0.08f, 4.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.55f, -2.3f), new Vector3(0.45f, 0.8f, 0.45f), new Color(0.06f, 0.06f, 0.07f), false, 0.7f, 0.5f);   // outboard engine
            Prim.Box(t, new Vector3(0, 0.1f, -2.55f), new Vector3(0.12f, 0.4f, 0.3f), new Color(0.5f, 0.5f, 0.55f), false, 0.8f, 0.9f);
            foreach (float x in new[] { -0.95f, 0.95f }) Prim.Glow(PrimitiveType.Cube, t, new Vector3(x, 0.3f, 0), new Vector3(0.04f, 0.04f, 4.0f), new Color(0.2f, 0.9f, 1f), 2.5f);
            Prim.Glow(PrimitiveType.Sphere, t, new Vector3(0, 0.85f, 3.2f), Vector3.one * 0.2f, Color.white, 2.5f);                 // bow light
            Gems.Diamond(t, new Vector3(0, 0.95f, 2.2f), 0.2f, new Color(0.75f, 0.95f, 1f));
        }

        static void Heli(Vehicle v, Transform t)
        {
            var body = new Color(0.07f, 0.07f, 0.1f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var glass = new Color(0.25f, 0.45f, 0.65f);
            var steel = new Color(0.55f, 0.55f, 0.6f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.25f, 0.1f), new Vector3(1.9f, 1.7f, 3.4f), body, false, 0.9f, 0.5f);       // fuselage
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.3f, 1.05f), new Vector3(1.6f, 1.3f, 1.7f), glass, false, 1f, 0.5f);        // cockpit glass
            Prim.Box(t, new Vector3(0, 1.45f, -2.9f), new Vector3(0.38f, 0.38f, 3.3f), body, false, 0.9f, 0.5f);                          // tail boom
            Prim.Box(t, new Vector3(0, 1.85f, -4.4f), new Vector3(0.1f, 0.95f, 0.8f), gold, false, 0.9f, 1f);                              // tail fin
            Prim.Box(t, new Vector3(0, 1.45f, -4.3f), new Vector3(1.2f, 0.07f, 0.45f), body, false, 0.9f, 0.5f);                           // tail plane
            Prim.Box(t, new Vector3(0, 1.28f, 0.1f), new Vector3(1.95f, 0.06f, 3.3f), gold, false, 0.9f, 1f);                              // gold belt line
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 2.25f, 0.1f), new Vector3(0.18f, 0.25f, 0.18f), steel, false, 0.8f, 0.9f); // mast
            // main rotor (spins in Vehicle.Update)
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(t, false);
            rotor.localPosition = new Vector3(0, 2.55f, 0.1f);
            Prim.Box(rotor, Vector3.zero, new Vector3(6.4f, 0.05f, 0.28f), new Color(0.12f, 0.12f, 0.14f), false, 0.7f, 0.5f);
            var cross = Prim.Box(rotor, Vector3.zero, new Vector3(6.4f, 0.05f, 0.28f), new Color(0.12f, 0.12f, 0.14f), false, 0.7f, 0.5f);
            cross.transform.localRotation = Quaternion.Euler(0, 90, 0);
            Prim.Make(PrimitiveType.Sphere, rotor, Vector3.zero, Vector3.one * 0.3f, gold, false, 0.9f, 1f);
            v.rotor = rotor;
            // tail rotor
            var tail = new GameObject("TailRotor").transform;
            tail.SetParent(t, false);
            tail.localPosition = new Vector3(0.18f, 1.9f, -4.5f);
            Prim.Box(tail, Vector3.zero, new Vector3(0.04f, 1.2f, 0.1f), new Color(0.12f, 0.12f, 0.14f), false, 0.7f, 0.5f);
            v.tailRotor = tail;
            // skids
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                Prim.Box(t, new Vector3(x, 0.08f, 0.1f), new Vector3(0.1f, 0.08f, 3.2f), steel, false, 0.8f, 0.9f);
                Prim.Box(t, new Vector3(x * 0.9f, 0.45f, 0.9f), new Vector3(0.07f, 0.8f, 0.07f), steel, false, 0.8f, 0.9f);
                Prim.Box(t, new Vector3(x * 0.9f, 0.45f, -0.7f), new Vector3(0.07f, 0.8f, 0.07f), steel, false, 0.8f, 0.9f);
            }
            Prim.Glow(PrimitiveType.Sphere, t, new Vector3(0, 0.9f, 1.95f), Vector3.one * 0.25f, Color.white, 2.5f);                     // landing light
            Prim.Glow(PrimitiveType.Sphere, t, new Vector3(0, 2.1f, -4.6f), Vector3.one * 0.14f, Color.red, 3f);                          // beacon
        }

        /// <summary>style 0 = classic Royal Enfield, 1 = Thunder sport bike (fairing, red/black), 2 = gold cruiser (wide bars, saddlebags).</summary>
        static void Bike(Vehicle v, Transform t, int style)
        {
            var body = style == 3 ? new Color(0.04f, 0.04f, 0.07f) : style == 1 ? new Color(0.85f, 0.05f, 0.08f) : style == 2 ? new Color(1f, 0.78f, 0.15f) : new Color(0.08f, 0.2f, 0.12f);
            var chrome = style == 3 ? new Color(1f, 0.8f, 0.2f) : new Color(0.85f, 0.85f, 0.9f);
            Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(0.22f, 0.3f, 1.3f), Color.black, false, 0.6f, 0.5f);          // frame/engine
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 0.55f, 0.1f), new Vector3(0.45f, 0.14f, 0.45f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(0, 0, 90); // engine block
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 0.98f, 0.25f), new Vector3(0.42f, 0.34f, 0.7f), body, false, 0.9f, 0.7f);  // teardrop tank
            Prim.Box(t, new Vector3(0, 0.88f, -0.45f), new Vector3(0.3f, 0.12f, 0.6f), new Color(0.2f, 0.12f, 0.08f), false, 0.4f);        // seat
            Prim.Box(t, new Vector3(0, 0.55f, 0.75f), new Vector3(0.08f, 0.9f, 0.08f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(-18, 0, 0); // fork
            Prim.Box(t, new Vector3(0, 1.2f, 0.58f), new Vector3(style == 2 ? 1.15f : 0.75f, 0.05f, 0.05f), chrome, false, 0.9f, 1f);            // handlebar
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.05f, 0.88f), Vector3.one * 0.22f, Color.white, false, 1f, 0.3f); // headlight
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.22f, 0.4f, -0.5f), new Vector3(0.1f, 0.5f, 0.1f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(90, 0, 0); // exhaust
            Prim.Box(t, new Vector3(0, 0.88f, -0.95f), new Vector3(0.3f, 0.04f, 0.3f), body, false, 0.9f, 0.6f);          // rear fender
            if (style == 1)
            {
                var dark = new Color(0.05f, 0.05f, 0.07f);
                Prim.Box(t, new Vector3(0, 0.95f, 0.72f), new Vector3(0.5f, 0.42f, 0.5f), body, false, 0.95f, 0.8f).transform.localRotation = Quaternion.Euler(-25, 0, 0);   // front fairing
                Prim.Box(t, new Vector3(0, 1.3f, 0.62f), new Vector3(0.4f, 0.3f, 0.04f), new Color(0.15f, 0.25f, 0.35f), false, 1f, 0.4f).transform.localRotation = Quaternion.Euler(-40, 0, 0); // screen
                Prim.Box(t, new Vector3(0, 0.98f, -0.8f), new Vector3(0.28f, 0.22f, 0.55f), body, false, 0.95f, 0.8f);       // tail cowl
                Prim.Box(t, new Vector3(0, 0.78f, 0.15f), new Vector3(0.36f, 0.2f, 0.9f), dark, false, 0.6f, 0.5f);        // belly pan
                Prim.Box(t, new Vector3(0, 0.99f, 0.02f), new Vector3(0.12f, 0.02f, 1.5f), Color.white, false, 0.9f);        // racing stripe
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.02f, 1.5f), new Color(1f, 0.2f, 0.2f), 2f);   // red underglow
            }
            else if (style == 3)
            {
                // Sheru's royal bike: gloss black with gold everything
                Prim.Box(t, new Vector3(0, 1.16f, 0.25f), new Vector3(0.1f, 0.03f, 0.6f), chrome, false, 0.95f, 1f);         // gold tank stripe
                Prim.Box(t, new Vector3(0, 1.1f, -0.95f), new Vector3(0.34f, 0.22f, 0.36f), body, false, 0.95f, 0.8f);         // top box
                Prim.Box(t, new Vector3(0, 1.22f, -0.95f), new Vector3(0.36f, 0.03f, 0.38f), chrome, false, 0.95f, 1f);
                Prim.Box(t, new Vector3(0, 0.62f, 0.85f), new Vector3(0.28f, 0.06f, 0.6f), body, false, 0.95f, 0.8f);         // front fender
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.02f, 1.5f), new Color(1f, 0.8f, 0.2f), 2f);   // gold underglow
                Gems.Diamond(t, new Vector3(0, 1.2f, 0.4f), 0.16f, new Color(0.75f, 0.95f, 1f));
            }
            else if (style == 2)
            {
                foreach (float sx in new[] { -0.28f, 0.28f })
                    Prim.Box(t, new Vector3(sx, 0.62f, -0.95f), new Vector3(0.18f, 0.35f, 0.55f), new Color(0.35f, 0.2f, 0.1f), false, 0.4f);   // saddlebags
                Prim.Box(t, new Vector3(0, 0.62f, 0.85f), new Vector3(0.3f, 0.06f, 0.6f), body, false, 0.9f, 0.9f);             // wide front fender
                Prim.Box(t, new Vector3(0, 1.12f, -0.72f), new Vector3(0.08f, 0.5f, 0.06f), chrome, false, 0.9f, 1f);            // sissy bar
                Prim.Glow(PrimitiveType.Cube, t, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.02f, 1.5f), new Color(1f, 0.75f, 0.1f), 2f);  // gold underglow
                Gems.Diamond(t, new Vector3(0, 1.17f, 0.25f), 0.14f, new Color(1f, 0.2f, 0.3f));
            }
            Wheel(v, t, new Vector3(0, 0.35f, 0.85f), 0.35f, style == 2 ? 0.18f : 0.14f, chrome, true);
            Wheel(v, t, new Vector3(0, 0.35f, -0.85f), 0.35f, style == 2 ? 0.2f : 0.14f, chrome, false);
        }
    }
}
