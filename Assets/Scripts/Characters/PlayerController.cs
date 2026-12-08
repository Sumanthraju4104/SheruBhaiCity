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

        // ---- swimming: in the pond or the sea Sheru floats at the surface and paddles instead of sinking ----
        bool swimming;
        float swimBob;
        const float SwimSpeed = 3.6f;

        bool InWater(Vector3 p) { return World.InSea(p) || World.InPond(p, 0f); }

        /// <summary>Returns true while Sheru is swimming (and handles getting in and climbing out).</summary>
        bool UpdateSwim()
        {
            Vector3 p = transform.position;
            if (!swimming)
            {
                if (!InWater(p)) return false;
                swimming = true;
                anim.swimming = true;
                cc.enabled = false;
                vy = 0f;
                Hud.Toast("Sheru is swimming! Head for the shore.", 3f);
            }
            else if (!World.InSea(p) && !World.InPond(p, -0.4f))
            {
                // reached the shore: stand up on the land
                swimming = false;
                anim.swimming = false;
                p.x = Mathf.Clamp(p.x, -World.Bound + 2f, World.Bound - 2f);
                p.z = Mathf.Clamp(p.z, -World.Bound + 2f, World.Bound - 2f);
                p.y = 0.05f;
                transform.position = p;
                cc.enabled = true;
                anim.airborne = false;
                return false;
            }

            Vector2 mv = GameInput.Move;
            Vector3 dir = Quaternion.Euler(0, CameraRig.Yaw, 0) * new Vector3(mv.x, 0, mv.y);
            p += dir * SwimSpeed * Time.deltaTime;
            float lim = World.Bound + 40f;                       // a short way out to sea only
            p.x = Mathf.Clamp(p.x, -lim, lim);
            p.z = Mathf.Clamp(p.z, -lim, lim);
            swimBob += Time.deltaTime * 2.2f;
            float surface = World.InSea(p) ? -0.05f : 0.08f;
            p.y = surface - 1.05f + Mathf.Sin(swimBob) * 0.05f;   // chest-deep: head and shoulders above the water
            transform.position = p;
            if (dir.sqrMagnitude > 0.01f) Nav.FaceFlat(transform, dir, 8f);
            anim.speed = Mathf.Clamp01(mv.magnitude) * 0.55f;      // slow paddling strokes
            anim.airborne = false;
            anim.aiming = false;
            return true;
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
            if (stickActive && !stickWasActive) latchedYaw = CameraRig.Yaw;
            stickWasActive = stickActive;
            Quaternion moveRot = Quaternion.Euler(0, stickActive ? latchedYaw : CameraRig.Yaw, 0);
            Vector3 dir = moveRot * new Vector3(mv.x, 0, mv.y);
            // gravity + jump (CharacterController.Move so he can leave the ground)
            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f) vy = -2f;
            if (grounded) airTime = 0f; else airTime += Time.deltaTime;
            if (GameInput.JumpPressed && grounded && !sleeping) { vy = 8.5f; }
            vy -= 24f * Time.deltaTime;
            cc.Move((dir * Balance.PlayerSpeed + Vector3.up * vy) * Time.deltaTime);
            anim.airborne = airTime > 0.12f;
            anim.speed = mv.magnitude;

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
        }

        public void ExitVehicle()
        {
            if (vehicle == null) return;
            var v = vehicle;
            vehicle = null;
            v.SetDriver(null);
            Vector3 p = v.transform.position + v.transform.right * (v.def.open ? 1.6f : 2.3f);
            p.y = 0.05f;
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
