using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Arcade vehicle (cars, tractor, bike). Driven by the same joystick: up/down = throttle, left/right = steer.</summary>
    public class Vehicle : MonoBehaviour
    {
        public static readonly List<Vehicle> All = new List<Vehicle>();
        public static readonly List<Vehicle> SpecialAll = new List<Vehicle>();   // boats and helicopters, even when hidden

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

        // customisation (see Tuning), nitro, helicopter / boat
        public readonly List<Renderer> body = new List<Renderer>(), rims = new List<Renderer>();
        public Material[] bodyOrig, rimOrig;
        public Transform rotor, tailRotor;
        public float nitro = 1f;
        /// <summary>Fuel tank 0..1. Full tank = about 5 minutes of constant driving. Cars, bikes and the tractor use fuel (not the boat or helicopter).</summary>
        public float fuel = 1f;
        public bool UsesFuel { get { return !IsHeli && !IsBoat; } }
        int fuelWarn;
        public bool IsHeli { get { return def.kind == VehicleKind.Helicopter; } }
        public bool IsBoat { get { return def.kind == VehicleKind.SpeedBoat; } }
        public float Agl { get { return agl; } }
        public float SteerVis { get { return steerVis; } }
        public float RotorSpeed { get { return rotorSpeed; } }
        float agl, rotorSpeed, hover, rollVis, nextHonk, nextSeaToast;
        Transform vis;

        Rigidbody rb;
        // stunt jumps: when a ramp's lip is left at speed the vehicle flies on a ballistic arc
        bool airborne;
        float airTime;
        float vy, lastSlopeVy, pitchVis, boostUntil;
        const float Gravity = 26f;
        public bool Airborne => airborne;
        public bool AtHome => Vector3.Distance(transform.position, homePos) < 4f;
        /// <summary>Raw throttle input this frame (-1..1), used for the engine sound.</summary>
        public float ThrottleInput { get; private set; }
        /// <summary>Speed boost (stunt park boost pads).</summary>
        public void Boost(float seconds) { boostUntil = Mathf.Max(boostUntil, Time.time + seconds); }
        float spin;
        float steerVis;

        public Vector3 SeatPos => transform.TransformPoint(def.seat - Vector3.up * 0.86f);

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Awake() { rb = GetComponent<Rigidbody>(); }

        bool traffic;
        // a boat that Sheru climbs out of sails back to where it started (its dock) after a moment
        Vector3 homePos; float homeYaw; float returnHomeAt = -1f;
        public void ReturnHomeSoon(float seconds) { returnHomeAt = Time.time + seconds; }

        void Start()
        {
            traffic = GetComponent<TrafficAI>() != null;
            homePos = transform.position; homeYaw = transform.eulerAngles.y;
            if (VehicleDefs.IsSpecial(def.kind) && !SpecialAll.Contains(this)) SpecialAll.Add(this);
            vis = transform.Find("Visual");
            gameObject.AddComponent<VehicleAudio>();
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
            enabled = true;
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
            if (p != null) returnHomeAt = -1f;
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
            ThrottleInput = throttle;

            if (IsHeli) { HeliStep(dt, throttle, steer); return; }

            // fuel: burns while the player drives with the pedal down; an empty tank means no power until refilled
            if (!aiControlled && driver != null && UsesFuel)
            {
                if (fuel <= 0f) throttle = 0f;
                else if (Mathf.Abs(throttle) > 0.05f)
                {
                    fuel = Mathf.Max(0f, fuel - dt / 300f * (GameInput.Nitro ? 2f : 1f));
                    if (fuel <= 0f) { fuelWarn = 3; Hud.Toast("OUT OF FUEL! You can buy fuel right here - press the button on screen, no need to tow it to the station. Fuel Station: " + GameManager.FuelDirections(transform), 7f); }
                    else if (fuel < 0.08f && fuelWarn < 2) { fuelWarn = 2; Hud.Toast("Fuel almost empty! Fuel Station: " + GameManager.FuelDirections(transform), 5f); }
                    else if (fuel < 0.2f && fuelWarn < 1) { fuelWarn = 1; Hud.Toast("Fuel is low. Fuel Station: " + GameManager.FuelDirections(transform), 5f); }
                }
                if (fuel > 0.25f) fuelWarn = 0;
            }

            // nitro: hold the NITRO button to burn the meter for a burst of speed; it refills slowly
            bool nitroOn = !aiControlled && driver != null && !GameManager.MenuOpen && GameInput.Nitro && nitro > 0.02f && throttle > -0.1f && (!UsesFuel || fuel > 0f);
            if (nitroOn) { nitro = Mathf.Max(0f, nitro - dt * 0.25f); boostUntil = Mathf.Max(boostUntil, Time.time + 0.12f); }
            else if (driver != null) nitro = Mathf.Min(1f, nitro + dt * 0.06f);

            float mul = (aiControlled && traffic) ? 1f : Balance.VehicleSpeed;
            float target = throttle * (throttle > 0f ? def.maxSpeed * mul : def.maxSpeed * mul * 0.4f);
            float rate = (Mathf.Abs(throttle) > 0.05f ? def.accel : def.accel * 1.5f) * (mul > 1f ? 1.3f : 1f);
            if (Time.time < boostUntil)
            {
                target = Mathf.Max(target, Mathf.Min(def.maxSpeed * mul * 1.3f, 52f));
                rate *= 3f;
            }
            if (!aiControlled && driver != null && GameInput.Brake) { target = 0f; rate = Mathf.Max(rate, def.accel * 4f); }   // BRAKE button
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
                    hit.collider.bounds.max.y > pos.y + 0.4f && hit.normal.y < 0.6f && !PassThrough(hit.collider))
                {
                    curSpeed = 0f;
                    move = Vector3.zero;
                }
            }

            Vector3 np = pos + move;
            if (IsBoat)
            {
                // the speedboat stays inside the pond
                // boats stay on the water: the pond, or the open sea around the village (up to the sea limit)
                if (!(World.InPond(np, 3f) || World.InSea(np) || World.InCanal(np, 1f)))
                {
                    np = pos; curSpeed *= -0.25f;
                    if (driver != null && Time.time > nextSeaToast) { nextSeaToast = Time.time + 4f; Hud.Toast("Stay on the water - turn back!", 2f); }
                }
            }
            else if ((World.InPond(np, -1f) && !World.InPond(pos, -1f)) || (World.InCanal(np, -1f) && !World.OnBridge(np) && !World.InCanal(pos, -1f)) || (World.InPlaza(np, 0f) && !World.InPlaza(pos, 0f)))
            {
                np = pos; curSpeed = 0f;   // road vehicles never drive into the pond or canal, or into the plaza
                // the speedboat message is only for water; the plaza is blocked silently
                bool water = World.InPond(np, -1f) || World.InCanal(np, -1f);
                if (water && driver != null && Time.time > nextSeaToast) { nextSeaToast = Time.time + 4f; Hud.Toast("That is water - use the speedboat!", 2f); }
            }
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
                    airborne = true; vy = lastSlopeVy; airTime = 0f;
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
                airTime += dt;
                if (y <= gy)
                {
                    y = gy; airborne = false; vy = 0f; lastSlopeVy = 0f;
                    if (airTime > 1.2f && driver != null) Dialogue.Say(Dialogue.Fun);   // a big jump that lands
                    airTime = 0f;
                }
            }
            float wantPitch = airborne ? -Mathf.Atan2(vy, Mathf.Max(1f, Mathf.Abs(curSpeed))) * Mathf.Rad2Deg
                                       : -Mathf.Atan2(lastSlopeVy, Mathf.Max(1f, Mathf.Abs(curSpeed))) * Mathf.Rad2Deg;
            pitchVis = Mathf.Lerp(pitchVis, wantPitch, 0.25f);
            Quaternion rot = Quaternion.Euler(pitchVis, yaw, 0);

            rb.MovePosition(new Vector3(np.x, y, np.z));
            rb.MoveRotation(rot);
            steerVis = Mathf.Lerp(steerVis, steer * 28f, 0.2f);

            // run people over
            if (driver != null && Mathf.Abs(curSpeed) > 3f && !IsBoat)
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

        /// <summary>Sheru's own escort cars are never an obstacle for him (and he is never one for them).</summary>
        bool PassThrough(Collider c)
        {
            if (c.GetComponent<WaterWall>() != null) return IsBoat || IsHeli;   // the edge of the island only stops land vehicles
            // a bridge ramp is a slope to drive up, not a wall: the car's height follows the ground under it
            if (c.gameObject.name == "BridgeRamp") return true;
            var o = c.GetComponentInParent<Vehicle>();
            if (o == null || o == this) return false;
            return GetComponent<ConvoyAI>() != null || o.GetComponent<ConvoyAI>() != null;
        }

        /// <summary>Horn: villagers run aside and village traffic pulls over.</summary>
        public void Honk()
        {
            if (IsHeli || Time.time < nextHonk) return;      // helicopters have no horn
            nextHonk = Time.time + 0.6f;
            Sfx.Horn(transform.position);
            Vector3 p = transform.position;
            foreach (var c in CivilianAI.All) if (c != null && Util.FlatDist(c.transform.position, p) < 32f) c.Flee(p, 5f);
            foreach (var t in TrafficAI.All) if (t != null && t.gameObject != gameObject && Util.FlatDist(t.transform.position, p) < 45f) t.MoveAside(p);
        }

        /// <summary>Helicopter flight: UP / DOWN climb, steering turns it, GAS / REVERSE fly forward / back. It settles down when nobody flies it.</summary>
        void HeliStep(float dt, float throttle, float steer)
        {
            bool pilot = driver != null && !GameManager.MenuOpen && !GameManager.IsDead;
            rotorSpeed = Mathf.MoveTowards(rotorSpeed, pilot ? 1f : 0f, dt * (pilot ? 0.6f : 0.25f));
            float up = pilot ? ((GameInput.FlyUp ? 1f : 0f) - (GameInput.FlyDown ? 1f : 0f)) : 0f;
            Vector3 pos = rb.position;
            float gy = 0f;
            if (Physics.Raycast(new Vector3(pos.x, pos.y + 1f, pos.z), Vector3.down, out var gh, 400f, Util.WorldMask, QueryTriggerInteraction.Ignore))
                gy = gh.point.y;
            agl = pos.y - gy;

            float vyTarget = up * 9f * Mathf.Clamp01((rotorSpeed - 0.5f) * 3f);      // the rotor must spin up before it can lift
            if (agl > 0.15f && (!pilot || (up == 0f && rotorSpeed < 0.5f))) vyTarget = -6f;   // nobody flying it: settle down
            hover = Mathf.MoveTowards(hover, vyTarget, 14f * dt);
            bool overWater = World.InSea(pos) || World.InPond(pos, 0f) || World.InCanal(pos, 0f);
            float floorY = overWater ? 4f : gy;          // no landing on water: it hovers above the surface
            if (overWater && pilot && up < 0f && pos.y < floorY + 0.6f && Time.time > nextSeaToast)
            { nextSeaToast = Time.time + 4f; Hud.Toast("You can't land on water - fly over land to land.", 3f); }
            float y = Mathf.Clamp(pos.y + hover * dt, floorY, 160f);
            if (y <= floorY + 0.001f) hover = Mathf.Max(0f, hover);

            float mul = Balance.VehicleSpeed;
            float target = agl > 2.5f ? throttle * (throttle > 0f ? def.maxSpeed * mul * 0.8f : def.maxSpeed * mul * 0.3f) : 0f;   // no taxiing on the ground
            curSpeed = Mathf.MoveTowards(curSpeed, target, def.accel * 1.2f * dt);
            float yawRate = agl > 0.8f ? steer * def.turn * 0.8f : 0f;
            float yaw = rb.rotation.eulerAngles.y + yawRate * dt;
            Vector3 move = Quaternion.Euler(0, yaw, 0) * Vector3.forward * (curSpeed * dt);
            if (Mathf.Abs(curSpeed) > 0.1f && rb.SweepTest(move.normalized, out var hit, move.magnitude + 0.1f, QueryTriggerInteraction.Ignore) &&
                hit.normal.y < 0.6f && !PassThrough(hit.collider))
            { curSpeed = 0f; move = Vector3.zero; }

            Vector3 np = pos + move;
            np.x = Mathf.Clamp(np.x, -World.SeaLimit + 3f, World.SeaLimit - 3f);
            np.z = Mathf.Clamp(np.z, -World.SeaLimit + 3f, World.SeaLimit - 3f);
            float wantPitch = Mathf.Clamp(curSpeed / Mathf.Max(1f, def.maxSpeed * mul) * 14f, -8f, 14f);
            float wantRoll = -steer * 12f * Mathf.Clamp01(agl / 3f);
            pitchVis = Mathf.Lerp(pitchVis, wantPitch, 0.1f);
            rollVis = Mathf.Lerp(rollVis, wantRoll, 0.1f);
            rb.MovePosition(new Vector3(np.x, y, np.z));
            rb.MoveRotation(Quaternion.Euler(pitchVis, yaw, rollVis));
        }

        void Update()
        {
            if (returnHomeAt > 0f && Time.time >= returnHomeAt)
            {
                returnHomeAt = -1f;
                if (driver == null) ResetTo(homePos, homeYaw);
            }
            if (rotor != null) rotor.Rotate(0, rotorSpeed * 1500f * Time.deltaTime, 0, Space.Self);
            if (tailRotor != null) tailRotor.Rotate(rotorSpeed * 2200f * Time.deltaTime, 0, 0, Space.Self);
            if (IsBoat && vis != null)
            {
                float tt = Time.time;
                vis.localPosition = new Vector3(0, 0.04f + Mathf.Sin(tt * 2.1f) * 0.05f, 0);
                vis.localRotation = Quaternion.Euler(Mathf.Sin(tt * 1.7f) * 1.5f - Mathf.Clamp(curSpeed * 0.25f, 0f, 6f), 0, Mathf.Sin(tt * 1.3f) * 2f);
            }
            if (driver != null && GameInput.HornPressed) Honk();
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(spin, 0, 0);
            foreach (var w in frontWheels) w.localRotation = Quaternion.Euler(0, steerVis, 0) * Quaternion.Euler(spin, 0, 0);
        }

        public void ResetTo(Vector3 pos, float yaw)
        {
            curSpeed = 0f; airborne = false; vy = 0f; lastSlopeVy = 0f; pitchVis = 0f; hover = 0f;
            rb.position = pos;
            rb.rotation = Quaternion.Euler(0, yaw, 0);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }
    }

    /// <summary>Engine sound: a looping tone whose pitch and volume follow the speed (rotor for the helicopter). Quiet village traffic is heard only nearby.</summary>
    public class VehicleAudio : MonoBehaviour
    {
        Vehicle v;
        AudioSource src;
        float rpm;          // smoothed engine revs (0..1), kept even when the car is stopped
        int gear;           // current gear (0 = first)
        float shiftTimer;   // > 0 while the gear is changing (revs dip)
        float prevSpeed;

        const float ShiftTime = 0.25f;
        const float IdleRpm = 0.12f;

        /// <summary>Each family has its own gearbox, rev response and pitch range (diesel is slow and heavy, race is high-revving).</summary>
        static void Profile(VehicleKind k, out int gears, out float revRate, out float pitchSpan)
        {
            switch (k)
            {
                case VehicleKind.Tractor: case VehicleKind.CivTractor:
                    gears = 4; revRate = 1.2f; pitchSpan = 0.9f; return;
                case VehicleKind.RoyalEnfield: case VehicleKind.CruiserBike: case VehicleKind.SheruBike:
                case VehicleKind.SportBike: case VehicleKind.CivBike:
                    gears = 5; revRate = 3.2f; pitchSpan = 1.45f; return;
                case VehicleKind.GoldCar: case VehicleKind.DiamondCar:
                case VehicleKind.RareMaharaja: case VehicleKind.RareBlackPearl: case VehicleKind.RareEmerald:
                case VehicleKind.RareVega: case VehicleKind.RarePlatinum:
                    gears = 6; revRate = 3.0f; pitchSpan = 1.3f; return;
                default:
                    gears = 5; revRate = 2.4f; pitchSpan = 1.25f; return;
            }
        }

        void Start()
        {
            v = GetComponent<Vehicle>();
            src = gameObject.AddComponent<AudioSource>();
            src.clip = Sfx.EngineLoop(v.def.kind);
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.minDistance = 5f;
            src.maxDistance = 70f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.dopplerLevel = 0f;
            src.volume = 0f;
        }

        void Update()
        {
            if (v == null || src == null) return;
            bool player = v.driver != null;
            float sp01 = Mathf.Clamp01(v.Speed / Mathf.Max(1f, v.def.maxSpeed * Balance.VehicleSpeed));
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            float speedNow = v.Speed;
            float decel = (prevSpeed - speedNow) / dt;      // how fast it is slowing (m/s^2)
            prevSpeed = speedNow;
            bool braking = (player && GameInput.Brake) || decel > 6f;   // BRAKE button, or a hard slowdown
            bool throttle = Mathf.Abs(v.ThrottleInput) > 0.05f;
            float thr = Mathf.Abs(v.ThrottleInput);
            float vol, pitch;
            float pitchRate = braking ? 0.6f : throttle ? 0.4f : 0.15f;   // response: snappy on throttle, quick drop on brakes
            if (v.IsHeli) { vol = v.RotorSpeed * (player ? 0.5f : 0.3f); pitch = 0.5f + v.RotorSpeed * 0.6f + sp01 * 0.2f; }
            else if (v.IsBoat) { vol = player ? 0.3f + 0.3f * sp01 : 0f; pitch = 0.5f + sp01; }
            else
            {
                Profile(v.def.kind, out int gears, out float revRate, out float pitchSpan);
                // 1) gear comes from road speed: upshift as each gear's top is passed, downshift on throttle or braking
                shiftTimer = Mathf.Max(0f, shiftTimer - dt);
                int gearWanted = Mathf.Min(gears - 1, (int)(sp01 * gears));
                if (gearWanted > gear) { gear = gearWanted; shiftTimer = ShiftTime; }
                else if (gearWanted < gear && (throttle || braking)) { gear = gearWanted; shiftTimer = ShiftTime; }
                // 2) revs: speed sets them inside the gear; the throttle lifts them, even when the car is stopped
                float span = 1f / gears;
                float inGear = Mathf.Clamp01((sp01 - gear * span) / span);
                float speedRpm = Mathf.Lerp(0.2f, 0.95f, inGear);
                float target = throttle ? Mathf.Max(speedRpm, 0.35f + 0.6f * thr) : Mathf.Max(IdleRpm, speedRpm * 0.9f);
                if (target > rpm) rpm = Mathf.MoveTowards(rpm, target, dt * revRate);                  // climbs at the family's rate
                else rpm = Mathf.MoveTowards(rpm, target, dt * revRate * (braking ? 4f : 1.5f));    // falls faster on the brakes
                float shown = rpm * (shiftTimer > 0f ? 0.8f : 1f);   // the dip while the gear changes
                // village traffic keeps the quiet level it had before (0.036)
                vol = player ? 0.5f + 0.4f * shown : (v.aiControlled && speedNow > 0.5f ? 0.036f : 0f);
                if (player && shiftTimer > 0f) vol *= 0.8f;
                if (braking && player) vol *= 0.75f;
                pitch = 0.55f + shown * pitchSpan;
            }
            if (GameManager.MenuOpen) vol = 0f;
            src.volume = Mathf.Lerp(src.volume, vol, 0.25f);
            src.pitch = Mathf.Lerp(src.pitch, pitch, pitchRate);
            bool want = vol > 0.01f || src.volume > 0.01f;
            if (want && !src.isPlaying) src.Play();
            else if (!want && src.isPlaying) src.Stop();
        }
    }
}
