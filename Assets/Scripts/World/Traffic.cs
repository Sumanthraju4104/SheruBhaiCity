using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Village traffic. Vehicles follow a rectangular lane loop (left-hand driving), slow down behind anything
    /// in front of them (cars, tractors, villagers, Sheru) and break deadlocks at the crossing.
    /// </summary>
    public class TrafficAI : MonoBehaviour
    {
        public Vector3[] path;
        public int idx;
        public float cruise = 0.8f;
        public float sensorOffset = 2.5f;

        public static readonly System.Collections.Generic.List<TrafficAI> All = new System.Collections.Generic.List<TrafficAI>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Vector3 aside;
        float asideUntil;

        /// <summary>Sheru honked: pull over to the side away from him for a few seconds.</summary>
        public void MoveAside(Vector3 from)
        {
            Vector3 off = transform.position - from; off.y = 0;
            float sign = Vector3.Dot(off, transform.right) >= 0f ? 1f : -1f;
            aside = transform.right * sign * 4.5f;
            asideUntil = Time.time + 4f;
        }

        Vehicle v;
        float stoppedFor, ignoreUntil, stuckFor;

        void Start() { v = GetComponent<Vehicle>(); }

        void Update()
        {
            if (v == null || path == null) return;

            Vector3 target = path[idx];
            if (Time.time < asideUntil) target += aside;
            Vector3 to = target - transform.position; to.y = 0;
            if (to.magnitude < 6f) { idx = (idx + 1) % path.Length; target = path[idx]; to = target - transform.position; to.y = 0; }

            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            float throttle = cruise * (Mathf.Abs(angle) > 40f ? 0.5f : 1f);
            if (Time.time < asideUntil) throttle *= 0.45f;

            float speed = v.Speed;
            bool blocked = false;
            if (Time.time >= ignoreUntil)
            {
                Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * sensorOffset;
                float dist = 4f + speed * 0.8f;
                if (Physics.BoxCast(origin, new Vector3(0.9f, 0.5f, 0.3f), transform.forward, out var hit, transform.rotation, dist, ~(1 << Layers.Minimap), QueryTriggerInteraction.Ignore))
                {
                    blocked = true;
                    throttle *= Mathf.Clamp01((hit.distance - 1.5f) / 5f);
                }
            }

            stoppedFor = (blocked && speed < 0.5f) ? stoppedFor + Time.deltaTime : 0f;
            if (stoppedFor > 3.5f) { ignoreUntil = Time.time + 2.5f; stoppedFor = 0f; }   // honk and push through

            // really stuck (not blocked by a sensor hit): hop to the lane ahead
            stuckFor = (!blocked && speed < 0.3f && throttle > 0.1f) ? stuckFor + Time.deltaTime : 0f;
            if (stuckFor > 5f)
            {
                stuckFor = 0f;
                Vector3 p = path[(idx + path.Length - 1) % path.Length];
                v.ResetTo(new Vector3(p.x, 0.3f, p.z), Quaternion.LookRotation(target - p).eulerAngles.y);
            }

            // never crowd Sheru's vehicle: stop about a turning distance away whenever it is ahead of us
            var pc = GameManager.Player;
            if (pc != null && pc.vehicle != null && pc.vehicle != v)
            {
                Vector3 d = pc.vehicle.transform.position - transform.position; d.y = 0;
                float dd = d.magnitude;
                float keep = 13f + speed * 0.6f;
                if (dd < keep && dd > 0.01f && Vector3.Dot(transform.forward, d / dd) > 0.1f)
                    throttle *= Mathf.Clamp01((dd - 7f) / (keep - 7f));
            }

            v.aiInput = new Vector2(steer, throttle);
        }
    }

    public static class TrafficManager
    {
        static readonly Vector3[] EW =
        {
            new Vector3(-230, 0, 2.5f), new Vector3(230, 0, 2.5f), new Vector3(246, 0, 2.5f), new Vector3(246, 0, -2.5f),
            new Vector3(230, 0, -2.5f), new Vector3(-230, 0, -2.5f), new Vector3(-246, 0, -2.5f), new Vector3(-246, 0, 2.5f)
        };
        static readonly Vector3[] NS =
        {
            new Vector3(-2.5f, 0, -230), new Vector3(-2.5f, 0, 230), new Vector3(-2.5f, 0, 246), new Vector3(2.5f, 0, 246),
            new Vector3(2.5f, 0, 230), new Vector3(2.5f, 0, -230), new Vector3(2.5f, 0, -246), new Vector3(-2.5f, 0, -246)
        };

        public static void Spawn()
        {
            var parent = new GameObject("Traffic").transform;
            Color red = new Color(0.8f, 0.12f, 0.12f), blue = new Color(0.15f, 0.35f, 0.8f), white = new Color(0.92f, 0.92f, 0.92f),
                  green = new Color(0.15f, 0.6f, 0.3f), orange = new Color(0.95f, 0.55f, 0.1f), purple = new Color(0.5f, 0.2f, 0.65f);

            Color yellow = new Color(0.95f, 0.8f, 0.15f), teal = new Color(0.1f, 0.6f, 0.6f);
            // kind, tint, east-west road?, forward direction?, position along the road
            One(parent, VehicleKind.CivCar, red, true, true, -105f);
            One(parent, VehicleKind.CivCar, orange, true, true, 80f);
            One(parent, VehicleKind.CivCar, teal, true, true, 115f);
            One(parent, VehicleKind.CivCar, white, true, true, -45f);
            One(parent, VehicleKind.CivBike, orange, true, true, 35f);
            One(parent, VehicleKind.CivCar, blue, true, false, 60f);
            One(parent, VehicleKind.CivCar, purple, true, false, -100f);
            One(parent, VehicleKind.CivCar, yellow, true, false, -30f);
            One(parent, VehicleKind.CivBike, green, true, false, 105f);
            One(parent, VehicleKind.CivTractor, white, true, false, -65f);
            One(parent, VehicleKind.CivCar, white, false, true, -70f);
            One(parent, VehicleKind.CivCar, red, false, true, 95f);
            One(parent, VehicleKind.CivBike, blue, false, true, -110f);
            One(parent, VehicleKind.CivTractor, white, false, true, 45f);
            One(parent, VehicleKind.CivCar, green, false, false, 85f);
            One(parent, VehicleKind.CivCar, orange, false, false, -40f);
            One(parent, VehicleKind.CivCar, blue, false, false, 115f);
            One(parent, VehicleKind.CivBike, purple, false, false, 50f);
            One(parent, VehicleKind.CivBike, orange, false, false, -90f);
            One(parent, VehicleKind.CivCar, teal, false, true, 30f);

            // the colony ring roads
            Ring(parent, VehicleKind.CivCar, orange, 125f, -60f);
            Ring(parent, VehicleKind.CivCar, blue, 125f, 70f);
            Ring(parent, VehicleKind.CivBike, red, 125f, 0f);
            Ring(parent, VehicleKind.CivCar, green, 125f, 118f);
            Ring(parent, VehicleKind.CivCar, white, 215f, -120f);
            Ring(parent, VehicleKind.CivTractor, yellow, 215f, 40f);
            Ring(parent, VehicleKind.CivCar, purple, 215f, 150f);
        }

        /// <summary>A vehicle driving round a square ring road (counter-clockwise, inner lane), starting on its south side.</summary>
        static void Ring(Transform parent, VehicleKind kind, Color tint, float half, float x)
        {
            float r = half - 2.5f;
            var path = new[] { new Vector3(-r, 0, -r), new Vector3(r, 0, -r), new Vector3(r, 0, r), new Vector3(-r, 0, r) };
            var v = VehicleBuilder.SpawnTraffic(kind, tint, new Vector3(x, 0.3f, -r), 90f);
            v.transform.SetParent(parent, true);
            var ai = v.gameObject.AddComponent<TrafficAI>();
            ai.path = path; ai.idx = 1;
            ai.sensorOffset = kind == VehicleKind.CivBike ? 1.6f : kind == VehicleKind.CivTractor ? 2.4f : 2.5f;
            ai.cruise = kind == VehicleKind.CivCar ? 0.8f : 0.9f;
        }

        static void One(Transform parent, VehicleKind kind, Color tint, bool eastWest, bool forward, float along)
        {
            Vector3[] path = eastWest ? EW : NS;
            Vector3 pos; float yaw; int wp;
            if (eastWest)
            {
                if (forward) { pos = new Vector3(along, 0.3f, 2.5f); yaw = 90f; wp = 1; }
                else { pos = new Vector3(along, 0.3f, -2.5f); yaw = 270f; wp = 5; }
            }
            else
            {
                if (forward) { pos = new Vector3(-2.5f, 0.3f, along); yaw = 0f; wp = 1; }
                else { pos = new Vector3(2.5f, 0.3f, along); yaw = 180f; wp = 5; }
            }
            var v = VehicleBuilder.SpawnTraffic(kind, tint, pos, yaw);
            v.transform.SetParent(parent, true);
            var ai = v.gameObject.AddComponent<TrafficAI>();
            ai.path = path;
            ai.idx = wp;
            ai.sensorOffset = kind == VehicleKind.CivBike ? 1.6f : kind == VehicleKind.CivTractor ? 2.4f : 2.5f;
            ai.cruise = kind == VehicleKind.CivCar ? 0.8f : 0.9f;
        }
    }
}
