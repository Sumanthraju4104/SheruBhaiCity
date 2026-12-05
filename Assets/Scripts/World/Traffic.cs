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

        Vehicle v;
        float stoppedFor, ignoreUntil, stuckFor;

        void Start() { v = GetComponent<Vehicle>(); }

        void Update()
        {
            if (v == null || path == null) return;

            Vector3 target = path[idx];
            Vector3 to = target - transform.position; to.y = 0;
            if (to.magnitude < 6f) { idx = (idx + 1) % path.Length; target = path[idx]; to = target - transform.position; to.y = 0; }

            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            float throttle = cruise * (Mathf.Abs(angle) > 40f ? 0.5f : 1f);

            float speed = v.Body != null ? v.Body.linearVelocity.magnitude : 0f;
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

            v.aiInput = new Vector2(steer, throttle);
        }
    }

    public static class TrafficManager
    {
        static readonly Vector3[] EW =
        {
            new Vector3(-130, 0, 2.5f), new Vector3(130, 0, 2.5f), new Vector3(146, 0, 2.5f), new Vector3(146, 0, -2.5f),
            new Vector3(130, 0, -2.5f), new Vector3(-130, 0, -2.5f), new Vector3(-146, 0, -2.5f), new Vector3(-146, 0, 2.5f)
        };
        static readonly Vector3[] NS =
        {
            new Vector3(-2.5f, 0, -130), new Vector3(-2.5f, 0, 130), new Vector3(-2.5f, 0, 146), new Vector3(2.5f, 0, 146),
            new Vector3(2.5f, 0, 130), new Vector3(2.5f, 0, -130), new Vector3(2.5f, 0, -146), new Vector3(-2.5f, 0, -146)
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
