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
        /// <summary>Taken from its driver at gunpoint: Sheru can drive it without owning it.</summary>
        public bool stolen;
        public Vector2 aiInput;
        public Rigidbody Body => rb;

        Rigidbody rb;
        // stunt jumps: when a ramp's lip is left at speed the vehicle flies on a ballistic arc
        bool airborne;
        float vy, lastSlopeVy, pitchVis, boostUntil;
        const float Gravity = 26f;
        public bool Airborne => airborne;
        /// <summary>Speed boost (stunt park boost pads).</summary>
        public void Boost(float seconds) { boostUntil = Mathf.Max(boostUntil, Time.time + seconds); }
        float spin;
        float steerVis;

        public Vector3 SeatPos => transform.TransformPoint(def.seat - Vector3.up * 0.86f);

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Awake() { rb = GetComponent<Rigidbody>(); }

        bool traffic;

        void Start()
        {
            traffic = GetComponent<TrafficAI>() != null;
            // bullets that hit an occupied vehicle are partly absorbed, the rest reaches the driver
            health.Damaged += (amount, src) =>
            {
                if (aiControlled && src != null)
                {
                    var sh = src.GetComponent<Health>();
                    if (sh != null && sh.team == Team.Sheru) Hijack(src);
                }
                if (driver != null) driver.health.Damage(amount * def.protection, src);
            };
        }

        /// <summary>Shot at while driven by the village AI: the driver jumps out and runs, the vehicle is left for Sheru.</summary>
        void Hijack(GameObject shooter)
        {
            aiControlled = false;
            stolen = true;
            aiInput = Vector2.zero;
            var ai = GetComponent<TrafficAI>();
            if (ai != null) ai.enabled = false;
            var rider = transform.Find("Rider");
            if (rider != null) Destroy(rider.gameObject);
            Vector3 door = transform.position - transform.right * 2.0f;
            CivilianManager.SpawnFleeing(door, shooter.transform.position);
            Hud.Toast("The driver ran away! Walk up to the " + def.name.ToLower() + " and press " + (def.open ? "RIDE" : "DRIVE") + ".");
        }

        public void SetDriver(PlayerController p)
        {
            driver = p;
            health.team = p != null ? Team.Sheru : Team.Neutral;
        }

        float curSpeed;
        public float Speed => Mathf.Abs(curSpeed);

        /// <summary>
        /// Kinematic arcade driving: no physics forces, so vehicles can never float, tip over or get launched.
        /// Height follows the ground with a raycast; obstacles are detected with a sweep.
        /// </summary>
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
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

            float mul = (aiControlled && traffic) ? 1f : Balance.VehicleSpeed;
            float target = throttle * (throttle > 0f ? def.maxSpeed * mul : def.maxSpeed * mul * 0.4f);
            float rate = (Mathf.Abs(throttle) > 0.05f ? def.accel : def.accel * 1.5f) * (mul > 1f ? 1.3f : 1f);
            if (Time.time < boostUntil)
            {
                target = Mathf.Max(target, Mathf.Min(def.maxSpeed * mul * 1.3f, 52f));
                rate *= 3f;
            }
            if (!airborne) curSpeed = Mathf.MoveTowards(curSpeed, target, rate * dt);

            float yawRate = airborne ? 0f : steer * def.turn * Mathf.Clamp(curSpeed / 4f, -1f, 1f);
            float yaw = rb.rotation.eulerAngles.y + yawRate * dt;
            Quaternion yawRot = Quaternion.Euler(0, yaw, 0);
            Vector3 pos = rb.position;
            Vector3 move = yawRot * Vector3.forward * (curSpeed * dt);

            // stop against solid obstacles (walls, trees, people, other vehicles) but roll over kerbs and floor lips
            if (Mathf.Abs(curSpeed) > 0.01f)
            {
                Vector3 dir = move.normalized;
                if (rb.SweepTest(dir, out var hit, move.magnitude + 0.1f, QueryTriggerInteraction.Ignore) &&
                    hit.collider.bounds.max.y > pos.y + 0.4f && hit.normal.y < 0.6f)
                {
                    curSpeed = 0f;
                    move = Vector3.zero;
                }
            }

            Vector3 np = pos + move;
            float gy = 0f;
            if (Physics.Raycast(new Vector3(np.x, pos.y + 2f, np.z), Vector3.down, out var gh, 60f, Util.WorldMask, QueryTriggerInteraction.Ignore))
                gy = gh.point.y;

            float y;
            if (!airborne)
            {
                float slopeVy = (gy - pos.y) / dt;
                // drove off the lip of a ramp: take off with the speed the ramp was lifting us at
                if (gy < pos.y - 0.15f && lastSlopeVy > 2f && Mathf.Abs(curSpeed) > 6f)
                {
                    airborne = true; vy = lastSlopeVy;
                    y = pos.y;
                }
                else
                {
                    y = gy;
                    lastSlopeVy = Mathf.Lerp(lastSlopeVy, Mathf.Max(0f, slopeVy), 0.5f);
                }
            }
            else y = pos.y;
            if (airborne)
            {
                vy -= Gravity * dt;
                y = pos.y + vy * dt;
                if (y <= gy) { y = gy; airborne = false; vy = 0f; lastSlopeVy = 0f; }
            }
            float wantPitch = airborne ? -Mathf.Atan2(vy, Mathf.Max(1f, Mathf.Abs(curSpeed))) * Mathf.Rad2Deg
                                       : -Mathf.Atan2(lastSlopeVy, Mathf.Max(1f, Mathf.Abs(curSpeed))) * Mathf.Rad2Deg;
            pitchVis = Mathf.Lerp(pitchVis, wantPitch, 0.25f);
            Quaternion rot = Quaternion.Euler(pitchVis, yaw, 0);

            rb.MovePosition(new Vector3(np.x, y, np.z));
            rb.MoveRotation(rot);
            steerVis = Mathf.Lerp(steerVis, steer * 28f, 0.2f);

            // run people over
            if (driver != null && Mathf.Abs(curSpeed) > 3f)
            {
                var hits = Physics.OverlapSphere(transform.position + transform.forward * 1.6f * Mathf.Sign(curSpeed) + Vector3.up * 0.9f, 1.7f);
                foreach (var c in hits)
                {
                    var h = c.GetComponentInParent<Health>();
                    if (h == null || h.IsDead) continue;
                    if (h.team == Team.Hyena && Mathf.Abs(curSpeed) > 6f && Time.time - h.LastDamageTime > 0.4f)
                        h.Damage(Mathf.Abs(curSpeed) * 6f, driver.gameObject);
                    else if (h.GetComponentInParent<CivilianAI>() != null)
                        h.Damage(100000f, driver.gameObject);   // commoners hit by Sheru's vehicle die
                }
            }
            spin += curSpeed * dt / 0.4f * Mathf.Rad2Deg;
        }

        void Update()
        {
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(spin, 0, 0);
            foreach (var w in frontWheels) w.localRotation = Quaternion.Euler(0, steerVis, 0) * Quaternion.Euler(spin, 0, 0);
        }

        public void ResetTo(Vector3 pos, float yaw)
        {
            curSpeed = 0f; airborne = false; vy = 0f; lastSlopeVy = 0f; pitchVis = 0f;
            rb.position = pos;
            rb.rotation = Quaternion.Euler(0, yaw, 0);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }
    }
}
