using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Arcade vehicle (cars, tractor, bike). Driven by the same joystick: up/down = throttle, left/right = steer.</summary>
    public class Vehicle : MonoBehaviour
    {
        public static readonly List<Vehicle> All = new List<Vehicle>();

        public VehicleDef def;
        public Health health;
        public PlayerController driver;
        public readonly List<Transform> wheels = new List<Transform>();
        public readonly List<Transform> frontWheels = new List<Transform>();

        /// <summary>Village traffic: driven by TrafficAI through aiInput (x = steer, y = throttle).</summary>
        public bool aiControlled;
        public Vector2 aiInput;
        public Rigidbody Body => rb;

        Rigidbody rb;
        float spin;
        float steerVis;

        public Vector3 SeatPos => transform.TransformPoint(def.seat - Vector3.up * 0.86f);

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Awake() { rb = GetComponent<Rigidbody>(); }

        void Start()
        {
            // bullets that hit an occupied vehicle are partly absorbed, the rest reaches the driver
            health.Damaged += (amount, src) =>
            {
                if (driver != null) driver.health.Damage(amount * def.protection, src);
            };
        }

        public void SetDriver(PlayerController p)
        {
            driver = p;
            health.team = p != null ? Team.Sheru : Team.Neutral;
        }

        void FixedUpdate()
        {
            float throttle = 0f, steer = 0f;
            if (aiControlled)
            {
                throttle = aiInput.y;
                steer = aiInput.x;
            }
            else if (driver != null && !GameManager.MenuOpen && !GameManager.IsDead)
            {
                throttle = GameInput.Move.y;
                steer = GameInput.Move.x;
            }

            // keep wheels on the ground: extra gravity plus a snap-down if anything ever lifts the vehicle
            rb.AddForce(Vector3.down * 20f, ForceMode.Acceleration);
            if (Physics.Raycast(rb.position + Vector3.up * 1f, Vector3.down, out var gh, 4f, Util.WorldMask, QueryTriggerInteraction.Ignore))
            {
                if (rb.position.y - gh.point.y > 0.25f)
                {
                    var pp = rb.position;
                    pp.y = Mathf.MoveTowards(pp.y, gh.point.y, 15f * Time.fixedDeltaTime);
                    rb.position = pp;
                }
            }

            float fwd = Vector3.Dot(rb.linearVelocity, transform.forward);
            float target = throttle * (throttle > 0f ? def.maxSpeed : def.maxSpeed * 0.4f);
            float rate = Mathf.Abs(throttle) > 0.05f ? def.accel : def.accel * 1.5f;
            float speed = Mathf.MoveTowards(fwd, target, rate * Time.fixedDeltaTime);

            Vector3 v = transform.forward * speed;
            v.y = rb.linearVelocity.y;
            rb.linearVelocity = v;

            float turn = steer * def.turn * Mathf.Clamp(speed / 4f, -1f, 1f);
            rb.angularVelocity = new Vector3(0, turn * Mathf.Deg2Rad, 0);
            steerVis = Mathf.Lerp(steerVis, steer * 28f, 0.2f);

            // run people over
            if (driver != null && Mathf.Abs(speed) > 6f)
            {
                var hits = Physics.OverlapSphere(transform.position + transform.forward * 1.6f * Mathf.Sign(speed) + Vector3.up * 0.9f, 1.5f);
                foreach (var c in hits)
                {
                    var h = c.GetComponentInParent<Health>();
                    if (h != null && h.team == Team.Hyena && !h.IsDead && Time.time - h.LastDamageTime > 0.4f)
                        h.Damage(Mathf.Abs(speed) * 6f, driver.gameObject);
                }
            }
            spin += speed * Time.fixedDeltaTime / 0.4f * Mathf.Rad2Deg;
        }

        void Update()
        {
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(spin, 0, 0);
            foreach (var w in frontWheels) w.localRotation = Quaternion.Euler(0, steerVis, 0) * Quaternion.Euler(spin, 0, 0);
        }

        public void ResetTo(Vector3 pos, float yaw)
        {
            rb.position = pos;
            rb.rotation = Quaternion.Euler(0, yaw, 0);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }
    }
}
