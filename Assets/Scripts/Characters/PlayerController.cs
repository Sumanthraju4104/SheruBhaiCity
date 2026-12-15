using UnityEngine;

namespace SheruBhai
{
    /// <summary>Sheru: movement, auto-aim shooting, vehicle driving.</summary>
    public class PlayerController : MonoBehaviour
    {
        public Health health;
        public Shooter shooter;
        public ProcAnimator anim;
        public CharRig rig;
        public Vehicle vehicle;

        CharacterController cc;
        Health target;
        float aimUntil;
        float nextTargetSearch;

        public void Setup(CharRig r)
        {
            rig = r;
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            shooter = GetComponent<Shooter>();
            anim = GetComponent<ProcAnimator>();
        }

        // ---- water is deadly: Sheru drowns if he ends up in the pond or the sea (he then watches an ad to get back to the start) ----
        bool swimming;                 // kept for the animators (never true now)
        string drownReason;

        bool InWater(Vector3 p) { return World.InSea(p) || ((World.InPond(p, 0f) || World.InCanal(p, 0f)) && !World.OnDock(p) && !World.OnPier(p) && !World.OnBridge(p)); }

        bool UpdateSwim()
        {
            Vector3 p = transform.position;
            if (health.IsDead || (!InWater(p) && drownReason == null)) return false;
            Drown(drownReason ?? "Sheru fell in the water and drowned!");
            return true;
        }

        void Drown(string msg)
        {
            drownReason = null;
            GameManager.DrownDeath = true;
            Hud.Toast(msg, 4f);
            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, -0.7f, p.z);    // he sinks below the surface
            health.invulnerableUntil = 0f;
            health.Damage(1e9f, gameObject);
        }

        /// <summary>Nearest dry spot to a boat on the water, and how far it is.</summary>
        static float ShoreDistance(Vector3 boat, out Vector3 shore)
        {
            if (World.InCanal(boat, -1f) && !World.InSea(boat) && !World.InPond(boat, -2f))
            {
                // in the canal: step out onto the nearest bank
                float side = boat.z >= World.CanalZ ? 1f : -1f;
                shore = new Vector3(boat.x, 0.05f, World.CanalZ + side * (World.CanalHalf + 1.8f));
            }
            else if (World.InSea(boat) || !World.InPond(boat, -2f))
            {
                float lim = World.Bound - 2f;
                shore = new Vector3(Mathf.Clamp(boat.x, -lim, lim), 0.05f, Mathf.Clamp(boat.z, -lim, lim));
            }
            else
            {
                Vector3 c = World.PondCenter; var r = World.PondRadius;
                float qx = (boat.x - c.x) / r.x, qz = (boat.z - c.z) / r.y;
                float q = Mathf.Max(0.05f, Mathf.Sqrt(qx * qx + qz * qz));
                Vector3 d = boat - c; d.y = 0;
                shore = c + d / q * 1.0f + d.normalized * 3f;      // just past the edge of the water
                shore.y = 0.05f;
            }
            return Util.FlatDist(boat, shore);
        }

        float latchedYaw, nextHint, vy, airTime;
        bool stickWasActive;

        void Update()
        {
            if (GameManager.IsDead) return;
            if (GameManager.MenuOpen) { anim.speed = 0; return; }
            if (sleeping) { anim.speed = 0; anim.aiming = false; return; }

            // slow health regeneration when out of combat
            if (Time.time - health.LastDamageTime > Balance.RegenDelay && health.current < health.max)
                health.Heal(Balance.RegenPerSec * Time.deltaTime);

            if (vehicle != null)
            {
                anim.speed = 0; anim.seated = true; anim.aiming = false; anim.airborne = false; vy = 0f;
                return;
            }
            anim.seated = false;
            if (UpdateSwim()) return;

            Vector2 mv = GameInput.Move;
            Quaternion camRot = Quaternion.Euler(0, CameraRig.Yaw, 0);
            // the joystick direction is fixed relative to the view at the moment you start pushing it, so the
            // camera can swing round to follow Sheru without the controls flipping back and forth
            bool stickActive = mv.sqrMagnitude > 0.04f;
            // the direction is re-locked to the view when you start pushing the stick, and again whenever you turn the view
            // while moving, so Sheru turns with the view (PUBG / Free Fire style)
            if (stickActive && (!stickWasActive || GameInput.LookDelta.sqrMagnitude > 0.01f)) latchedYaw = CameraRig.Yaw;
            stickWasActive = stickActive;
            Quaternion moveRot = Quaternion.Euler(0, stickActive ? latchedYaw : CameraRig.Yaw, 0);
            Vector3 dir = moveRot * new Vector3(mv.x, 0, mv.y);
            // sprint mode runs forward by itself; the joystick only steers (or takes over the direction) when you touch it
            if (GameInput.SprintOn && !stickActive && !GameManager.MenuOpen && !GameManager.IsDead)
            {
                dir = Util.Flat(transform.forward).normalized;
                mv = Vector2.up;
            }
            // gravity + jump (CharacterController.Move so he can leave the ground)
            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f) vy = -2f;
            if (grounded) airTime = 0f; else airTime += Time.deltaTime;
            if (GameInput.JumpPressed && grounded && !sleeping) { vy = 8.5f; }
            vy -= 24f * Time.deltaTime;
            float sprint = GameInput.Sprint && mv.magnitude > 0.3f ? Balance.SprintMultiplier : 1f;
            Vector3 step = dir * Balance.PlayerSpeed * sprint * Time.deltaTime;
            Vector3 here = transform.position;
            if (World.WalkBlocked(here + step))           // water is off limits on foot: slide along the shore instead
            {
                Vector3 sx = new Vector3(step.x, 0, 0), sz = new Vector3(0, 0, step.z);
                if (!World.WalkBlocked(here + sx)) step = sx;
                else if (!World.WalkBlocked(here + sz)) step = sz;
                else step = Vector3.zero;
            }
            cc.Move(step + Vector3.up * vy * Time.deltaTime);
            anim.airborne = airTime > 0.12f;
            anim.speed = mv.magnitude * (sprint > 1f ? 1f : 1f);

            if (Time.time >= nextTargetSearch) { target = FindTarget(); nextTargetSearch = Time.time + 0.15f; }
            if (target != null && target.IsDead) target = null;

            if (GameInput.ReloadPressed) shooter.Reload();
            if (GameInput.SwitchPressed) GameManager.CycleWeapon();

            if (GameInput.Fire && shooter.unarmed && Time.time > nextHint)
            {
                nextHint = Time.time + 3f;
                Hud.Toast("Your hands are empty - tap the GUN button to take out a weapon");
            }
            if (GameInput.Fire && !shooter.unarmed)
            {
                bool onT;
                Vector3 aim = ComputeAim(out onT);
                Vector3 face = Util.Flat(aim - transform.position);
                if (face.sqrMagnitude < 0.01f) face = camRot * Vector3.forward;
                // turn to the aim point almost instantly so the shot leaves exactly where the crosshair is
                Quaternion look = Quaternion.LookRotation(face, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 1100f * Time.deltaTime);
                aimUntil = Time.time + 0.5f;
                if (Quaternion.Angle(transform.rotation, look) < 4f)
                    shooter.TryFire(aim);
            }
            else if (dir.sqrMagnitude > 0.01f)
            {
                Nav.FaceFlat(transform, dir, 12f);
            }
            anim.aiming = Time.time < aimUntil;
        }

        /// <summary>
        /// The point the bullets are sent to: a locked hyena, otherwise whatever is under the middle of the screen
        /// (so aiming up, down and at distant targets works, not just straight ahead).
        /// </summary>
        Vector3 ComputeAim(out bool onTarget)
        {
            onTarget = false;
            if (target != null && !target.IsDead) { onTarget = true; return target.AimPoint; }
            Vector3 origin = shooter.MuzzlePos;
            // shoot straight out in front of Sheru; dragging the camera up or down tilts the aim up or down a little
            float pitch = 12f;
            var c = Camera.main;
            if (c != null)
            {
                pitch = c.transform.eulerAngles.x;
                if (pitch > 180f) pitch -= 360f;      // positive = camera looking down
            }
            float aimPitch = Mathf.Clamp((pitch - 12f) * 0.8f, -25f, 20f);
            Vector3 dir = Quaternion.Euler(aimPitch, CameraRig.Yaw, 0) * Vector3.forward;
            // gentle aim assist: if a villager (or any non-friend) is close to the line of fire, snap onto them
            Health pick = null; float bestAng = 7f;
            foreach (var h in Health.All)
            {
                if (h == null || h.IsDead || h.team == Team.Sheru || h.transform.IsChildOf(transform)) continue;
                Vector3 to = h.AimPoint - origin;
                float d = to.magnitude;
                if (d < 1.5f || d > 40f) continue;
                float ang = Vector3.Angle(dir, to);
                if (ang < bestAng && Util.HasLineOfSight(origin, h.AimPoint)) { bestAng = ang; pick = h; }
            }
            if (pick != null) { onTarget = true; return pick.AimPoint; }
            return origin + dir * 40f;
        }

        /// <summary>Where a shot fired right now would land (the first thing in the line of fire), for the on-screen crosshair.</summary>
        public bool AimInfo(out Vector3 point, out bool onTarget)
        {
            point = Vector3.zero; onTarget = false;
            if (vehicle != null || sleeping || shooter == null || shooter.unarmed || shooter.weapon == null || rig == null || rig.muzzle == null) return false;
            Vector3 origin = shooter.MuzzlePos;
            Vector3 aim = ComputeAim(out onTarget);
            Vector3 dir = aim - origin;
            if (dir.sqrMagnitude < 0.01f) return false;
            dir.Normalize();
            float range = Mathf.Min(shooter.weapon.range, 60f);
            float best = range;
            var hits = Physics.RaycastAll(origin, dir, range, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                var hp = h.collider.GetComponentInParent<Health>();
                if (hp != null && hp.team == health.team) continue;
                if (h.distance < best) best = h.distance;
            }
            point = origin + dir * best;
            return true;
        }

        void LateUpdate()
        {
            // while driving, Sheru rides along with the vehicle (enemies keep targeting him there)
            if (vehicle != null && !GameManager.IsDead)
            {
                transform.position = vehicle.SeatPos;
                transform.rotation = vehicle.transform.rotation;
            }
        }

        /// <summary>Nearest living hyena in front of the camera within range (auto-aim for touch controls).</summary>
        Health FindTarget()
        {
            float range = Mathf.Min(shooter.weapon.range, 45f);
            Vector3 camFwd = Quaternion.Euler(0, CameraRig.Yaw, 0) * Vector3.forward;
            Health best = null;
            float bestScore = float.MaxValue;
            foreach (var h in Health.All)
            {
                if (h.team != Team.Hyena || h.IsDead) continue;
                Vector3 to = h.transform.position - transform.position;
                float d = Util.Flat(to).magnitude;
                if (d > range) continue;
                float ang = Vector3.Angle(camFwd, Util.Flat(to));
                if (ang > 75f && d > 4f) continue;
                if (!Util.HasLineOfSight(transform.position + Vector3.up * 1.3f, h.AimPoint)) continue;
                float score = d + ang * 0.15f;
                if (score < bestScore) { bestScore = score; best = h; }
            }
            return best;
        }

        public void EnterVehicle(Vehicle v)
        {
            vehicle = v;
            swimming = false; anim.swimming = false;
            GameManager.NoteTakenOut(v);
            v.SetDriver(this);
            cc.enabled = false;
            rig.root.gameObject.SetActive(v.def.open);
            anim.seated = true;
            anim.aiming = false;
            Convoy.OnPlayerEnter(v);
            if (!VehicleDefs.IsSpecial(v.def.kind)) Hud.Toast("Try FPP mode for best experience", 4f);
            if (v.IsHeli || v.IsBoat) Dialogue.Say(Dialogue.Fun);      // (the boat/helicopter line takes priority over "Lets go")
            else Dialogue.Say(Dialogue.Go);
        }

        public void ExitVehicle()
        {
            if (vehicle == null) return;
            var v = vehicle;
            vehicle = null;
            v.SetDriver(null);
            Vector3 p = v.transform.position + v.transform.right * (v.def.open ? 1.6f : 2.3f);
            p.y = 0.05f;
            if (v.IsBoat)
            {
                Vector3 shore;
                if (ShoreDistance(v.transform.position, out shore) <= 12f) p = shore;          // close enough: step onto the land
                else drownReason = "You have to go near the shore to get out of the boat!";    // otherwise he sinks
                v.ReturnHomeSoon(3f);
            }
            transform.position = p;
            transform.rotation = Quaternion.Euler(0, v.transform.eulerAngles.y, 0);
            rig.root.gameObject.SetActive(true);
            anim.seated = false;
            cc.enabled = true;
            Convoy.OnPlayerExit(v);
        }

        public bool sleeping;

        /// <summary>Put Sheru on the bed (input and physics off) while the sleep animation plays.</summary>
        public void BeginSleep(Vector3 pos, float yaw)
        {
            sleeping = true;
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            anim.speed = 0; anim.aiming = false;
        }

        /// <summary>He has got up: stand him next to the bed again.</summary>
        public void EndSleep(Vector3 pos)
        {
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, 90f, 0);
            cc.enabled = true;
            sleeping = false;
        }

        public void OnDeath()
        {
            if (vehicle != null) ExitVehicle();
            anim.dead = true;
            anim.aiming = false;
            cc.enabled = false;
        }

        public void Respawn(Vector3 pos, float graceSeconds = 0f)
        {
            if (vehicle != null) ExitVehicle();
            swimming = false; anim.swimming = false;
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.identity;
            cc.enabled = true;
            anim.dead = false;
            health.Revive();
            health.invulnerableUntil = Time.time + graceSeconds;
            shooter.SetWeapon(shooter.weapon);
        }
    }
}
