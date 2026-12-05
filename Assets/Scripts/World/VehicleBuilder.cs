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
            rb.mass = (def.kind == VehicleKind.Tractor || def.kind == VehicleKind.CivTractor || def.kind == VehicleKind.Suv) ? 1800f : (def.kind == VehicleKind.RoyalEnfield || def.kind == VehicleKind.CivBike) ? 250f : 1300f;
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
                case VehicleKind.CivCar:
                    Car(v, vis, tint ?? Color.red, new Color(0.85f, 0.85f, 0.9f), false);
                    box.size = new Vector3(2.0f, 1.2f, 4.2f); box.center = new Vector3(0, 0.65f, 0);
                    break;
                case VehicleKind.Tractor:
                case VehicleKind.CivTractor:
                    Tractor(v, vis);
                    box.size = new Vector3(2.4f, 1.9f, 3.4f); box.center = new Vector3(0, 1.0f, 0);
                    break;
                default:
                    Bike(v, vis);
                    box.size = new Vector3(0.7f, 1.1f, 2.0f); box.center = new Vector3(0, 0.6f, 0);
                    break;
            }

            var h = go.AddComponent<Health>();
            h.Init(Team.Neutral, 1e9f);
            v.health = h;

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
                    case VehicleKind.CivBike:
                        seats[i] = new Vector3(0, 1.0f, -0.75f); break;
                    default:
                        seats[i] = new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.9f, -0.7f - (i / 2) * 0.6f); break;
                }
            }
            return seats;
        }

        static void Limo(Vehicle v, Transform t)
        {
            var white = new Color(0.97f, 0.97f, 0.98f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var glass = new Color(0.06f, 0.09f, 0.14f);
            Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.95f, 0.6f, 5.6f), white, false, 0.95f, 0.6f);
            Prim.Box(t, new Vector3(0, 1.15f, -0.4f), new Vector3(1.75f, 0.5f, 3.7f), glass, false, 1f, 0.5f);
            Prim.Box(t, new Vector3(0, 1.43f, -0.4f), new Vector3(1.8f, 0.08f, 3.8f), white, false, 0.95f, 0.6f);
            foreach (float x in new[] { -0.98f, 0.98f }) Prim.Box(t, new Vector3(x, 0.72f, 0), new Vector3(0.03f, 0.1f, 5.6f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, 2.82f), new Vector3(1.98f, 0.22f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, -2.82f), new Vector3(1.98f, 0.22f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.0f, 2.1f), new Vector3(0.22f, 0.22f, 0.3f), gold, false, 1f, 1f);   // bonnet ornament
            foreach (float x in new[] { -0.65f, 0.65f })
            {
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.7f, 2.8f), Vector3.one * 0.28f, Color.white, false, 1f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.7f, -2.8f), Vector3.one * 0.22f, Color.red, false, 1f);
            }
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
            Prim.Box(t, new Vector3(0, 0.8f, 0), new Vector3(2.0f, 0.8f, 4.4f), black, false, 0.9f, 0.6f);
            Prim.Box(t, new Vector3(0, 1.5f, -0.3f), new Vector3(1.85f, 0.7f, 2.9f), glass, false, 1f, 0.5f);
            Prim.Box(t, new Vector3(0, 1.9f, -0.3f), new Vector3(1.9f, 0.08f, 3.0f), black, false, 0.9f, 0.6f);
            foreach (float x in new[] { -0.75f, 0.75f }) Prim.Box(t, new Vector3(x, 2.0f, -0.3f), new Vector3(0.06f, 0.06f, 2.8f), chrome, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.55f, 2.22f), new Vector3(2.05f, 0.25f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.55f, -2.22f), new Vector3(2.05f, 0.25f, 0.2f), gold, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.95f, 2.21f), new Vector3(1.0f, 0.3f, 0.05f), chrome, false, 0.9f, 1f);   // grille
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.95f, 2.2f), Vector3.one * 0.26f, Color.white, false, 1f);
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(x, 0.95f, -2.2f), Vector3.one * 0.22f, Color.red, false, 1f);
            }
            Wheel(v, t, new Vector3(-1.05f, 0.45f, 1.4f), 0.45f, 0.32f, chrome, true);
            Wheel(v, t, new Vector3(1.05f, 0.45f, 1.4f), 0.45f, 0.32f, chrome, true);
            Wheel(v, t, new Vector3(-1.05f, 0.45f, -1.4f), 0.45f, 0.32f, chrome, false);
            Wheel(v, t, new Vector3(1.05f, 0.45f, -1.4f), 0.45f, 0.32f, chrome, false);
        }

        static Transform Wheel(Vehicle v, Transform parent, Vector3 pos, float radius, float width, Color rim, bool front)
        {
            var pivot = new GameObject("Wheel").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            Prim.Make(PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), Tire, false, 0.1f).transform.localRotation = Quaternion.Euler(0, 0, 90);
            var r = Prim.Make(PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(radius * 1.2f, width * 0.55f, radius * 1.2f), rim, false, 0.8f, 0.9f);
            r.transform.localRotation = Quaternion.Euler(0, 0, 90);
            if (front) v.frontWheels.Add(pivot); else v.wheels.Add(pivot);
            return pivot;
        }

        static void Car(Vehicle v, Transform t, Color body, Color trim, bool diamond)
        {
            float metal = diamond ? 0.6f : 0.95f;
            float smooth = diamond ? 1f : 0.85f;
            var glass = new Color(0.08f, 0.12f, 0.18f);
            Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.55f, 4.2f), body, false, smooth, metal);
            Prim.Box(t, new Vector3(0, 1.12f, -0.25f), new Vector3(1.7f, 0.5f, 2.1f), glass, false, 1f, 0.5f);
            Prim.Box(t, new Vector3(0, 1.4f, -0.25f), new Vector3(1.75f, 0.08f, 2.15f), body, false, smooth, metal);
            Prim.Box(t, new Vector3(0, 0.45f, 2.12f), new Vector3(1.95f, 0.22f, 0.2f), trim, false, 0.9f, 1f);
            Prim.Box(t, new Vector3(0, 0.45f, -2.12f), new Vector3(1.95f, 0.22f, 0.2f), trim, false, 0.9f, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(-0.65f, 0.7f, 2.1f), Vector3.one * 0.28f, Color.white, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.65f, 0.7f, 2.1f), Vector3.one * 0.28f, Color.white, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(-0.65f, 0.7f, -2.1f), Vector3.one * 0.22f, Color.red, false, 1f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.65f, 0.7f, -2.1f), Vector3.one * 0.22f, Color.red, false, 1f);
            if (diamond)
            {
                // diamond studs on bonnet and roof
                for (int i = 0; i < 5; i++)
                {
                    var d = Prim.Box(t, new Vector3((i - 2) * 0.32f, 0.93f, 1.3f), new Vector3(0.16f, 0.16f, 0.16f), Color.white, false, 1f, 0.2f);
                    d.transform.localRotation = Quaternion.Euler(45, 45, 0);
                }
                var big = Prim.Box(t, new Vector3(0, 1.62f, -0.25f), Vector3.one * 0.3f, Color.white, false, 1f, 0.2f);
                big.transform.localRotation = Quaternion.Euler(45, 45, 0);
            }
            else
            {
                Prim.Box(t, new Vector3(0, 0.93f, 1.3f), new Vector3(0.12f, 0.02f, 1.4f), new Color(0.8f, 0.05f, 0.1f), false, 0.9f); // red stripe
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

        static void Bike(Vehicle v, Transform t)
        {
            var body = new Color(0.08f, 0.2f, 0.12f);
            var chrome = new Color(0.85f, 0.85f, 0.9f);
            Prim.Box(t, new Vector3(0, 0.62f, 0), new Vector3(0.22f, 0.3f, 1.3f), Color.black, false, 0.6f, 0.5f);          // frame/engine
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0, 0.55f, 0.1f), new Vector3(0.45f, 0.14f, 0.45f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(0, 0, 90); // engine block
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 0.98f, 0.25f), new Vector3(0.42f, 0.34f, 0.7f), body, false, 0.9f, 0.7f);  // teardrop tank
            Prim.Box(t, new Vector3(0, 0.88f, -0.45f), new Vector3(0.3f, 0.12f, 0.6f), new Color(0.2f, 0.12f, 0.08f), false, 0.4f);        // seat
            Prim.Box(t, new Vector3(0, 0.55f, 0.75f), new Vector3(0.08f, 0.9f, 0.08f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(-18, 0, 0); // fork
            Prim.Box(t, new Vector3(0, 1.2f, 0.58f), new Vector3(0.75f, 0.05f, 0.05f), chrome, false, 0.9f, 1f);            // handlebar
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0, 1.05f, 0.88f), Vector3.one * 0.22f, Color.white, false, 1f, 0.3f); // headlight
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.22f, 0.4f, -0.5f), new Vector3(0.1f, 0.5f, 0.1f), chrome, false, 0.9f, 1f).transform.localRotation = Quaternion.Euler(90, 0, 0); // exhaust
            Prim.Box(t, new Vector3(0, 0.88f, -0.95f), new Vector3(0.3f, 0.04f, 0.3f), body, false, 0.9f, 0.6f);          // rear fender
            Wheel(v, t, new Vector3(0, 0.35f, 0.85f), 0.35f, 0.14f, chrome, true);
            Wheel(v, t, new Vector3(0, 0.35f, -0.85f), 0.35f, 0.14f, chrome, false);
        }
    }
}
