using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Bodyguards (Panther, Cheetah, Bear) and Chota Sheru. They follow Sheru in formation,
    /// and the bodyguards engage hyenas that come near. Chota Sheru only follows.
    /// </summary>
    public class CompanionAI : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<CompanionAI> All = new System.Collections.Generic.List<CompanionAI>();
        public Vehicle ridingIn;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>Climb into a vehicle seat (visible on open vehicles, hidden inside closed ones).</summary>
        public void Board(Vehicle v, Vector3 seatLocal, bool visible)
        {
            ridingIn = v;
            cc.enabled = false;
            health.noTarget = true;
            transform.SetParent(v.transform, false);
            transform.localPosition = seatLocal - Vector3.up * 0.86f;
            transform.localRotation = Quaternion.identity;
            anim.seated = true; anim.aiming = false; anim.speed = 0f;
            anim.rig.root.gameObject.SetActive(visible);
        }

        /// <summary>Called when the player adds this companion to his team: appear next to Sheru, healthy.</summary>
        public void Summon()
        {
            var p = GameManager.Player;
            if (p == null) return;
            Teleport(BehindPos(p.transform));
            if (health.IsDead) { health.Revive(); anim.dead = false; if (shooter.weapon != null) shooter.SetWeapon(shooter.weapon); }
        }

        public void Leave(Vector3 pos)
        {
            transform.SetParent(null);
            transform.position = new Vector3(pos.x, 0.05f, pos.z);
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            anim.seated = false;
            anim.rig.root.gameObject.SetActive(true);
            cc.enabled = true;
            health.noTarget = false;
            ridingIn = null;
        }

        public Health health;
        public Shooter shooter;
        public ProcAnimator anim;
        public bool fights = true;
        public float slotAngle = 150f;     // kept for compatibility (guards now trail loosely)
        public float slotDist = 3f;
        public float trailDist, sideOff;    // personal loose spot behind Sheru (no fixed formation)
        public bool beside;                 // Chota Sheru walks level with Sheru, on his right
        bool catchingUp;
        public float runSpeed = 6f;

        CharacterController cc;
        Health enemy;
        float nextSearch, respawnAt;

        public void Setup()
        {
            cc = GetComponent<CharacterController>();
            if (trailDist <= 0f) { trailDist = Random.Range(2.2f, 3.6f); sideOff = Random.Range(-2f, 2f); }
            health = GetComponent<Health>();
            shooter = GetComponent<Shooter>();
            anim = GetComponent<ProcAnimator>();
            health.Died += (h, k) =>
            {
                anim.dead = true; anim.aiming = false; cc.enabled = false;
                respawnAt = Time.time + Balance.GuardRespawn;
                Hud.Toast(gameObject.name + " is down! He will recover shortly.");
            };
        }

        void Update()
        {
            var p = GameManager.Player;
            if (p == null || ridingIn != null) return;

            if (health.IsDead)
            {
                if (Time.time >= respawnAt && !GameManager.IsDead) Respawn(p);
                return;
            }
            if (GameManager.MenuOpen) return;
            if (p.vehicle != null || p.sleeping)  // Sheru is in a vehicle or asleep: the team stays where it is on foot
            {
                cc.SimpleMove(Vector3.zero);
                anim.speed = 0f; anim.aiming = false;
                return;
            }

            Vector3 sheru = p.transform.position;
            float dSheru = Util.FlatDist(transform.position, sheru);
            if (dSheru > 150f) { Teleport(BehindPos(p.transform)); return; }   // far away (e.g. after a car ride): they run back instead

            if (fights && Time.time >= nextSearch) { enemy = FindEnemy(); nextSearch = Time.time + 0.3f; }
            if (enemy != null && enemy.IsDead) enemy = null;

            Vector3 move = Vector3.zero;
            bool shooting = false;

            if (fights && enemy != null && dSheru < 28f)
            {
                Vector3 toE = enemy.transform.position - transform.position;
                toE.y = 0;
                float d = toE.magnitude;
                Nav.FaceFlat(transform, toE, 12f);
                float stand = shooter.weapon.pellets > 1 ? 7f : 13f;
                if (d > stand) move = toE.normalized;
                else if (d < stand * 0.5f) move = -toE.normalized;
                if (Util.HasLineOfSight(transform.position + Vector3.up * 1.4f, enemy.AimPoint))
                {
                    shooting = true;
                    shooter.TryFire(enemy.AimPoint, Balance.GuardAimErrorDeg);
                }
            }
            else
            {
                // trail behind Sheru loosely: only move when too far, or when standing in front of / beside him
                Vector3 fwd = p.transform.forward; fwd.y = 0; fwd.Normalize();
                Vector3 rel = transform.position - sheru; rel.y = 0;
                float ahead = Vector3.Dot(rel, fwd);
                if (ahead > (beside ? 0.9f : -0.8f) && rel.magnitude < 14f) catchingUp = true;          // guards never get ahead of Sheru
                if (rel.magnitude > trailDist + 2.0f) catchingUp = true;
                Vector3 spot = BehindPos(p.transform);
                Vector3 to = spot - transform.position; to.y = 0;
                float d = to.magnitude;
                if (catchingUp)
                {
                    if (d < 0.7f) catchingUp = false;
                    else move = to.normalized * Mathf.Clamp01(d / 2.5f + 0.35f);
                }
                if (move.sqrMagnitude > 0.01f) Nav.FaceFlat(transform, move, 10f);
                else Nav.FaceFlat(transform, p.transform.forward, 3f);
            }

            float sp = runSpeed * (dSheru > 12f ? 1.5f : 1f);
            if (move.sqrMagnitude > 0.0001f) cc.SimpleMove(Nav.Steer(transform, move) * sp);
            else cc.SimpleMove(Vector3.zero);
            anim.speed = Mathf.Clamp01(move.magnitude);
            anim.aiming = shooting;

            if (shooter.weapon != null && shooter.ammo <= 0) shooter.Reload();
            if (!health.IsDead && Time.time - health.LastDamageTime > 8f) health.Heal(2f * Time.deltaTime);
        }

        Health FindEnemy()
        {
            Health best = null;
            float bd = 30f;
            foreach (var h in Health.All)
            {
                if (h.team != Team.Hyena || h.IsDead) continue;
                float d = Util.FlatDist(transform.position, h.transform.position);
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        Vector3 BehindPos(Transform sheru)
        {
            Vector3 fwd = sheru.forward; fwd.y = 0; fwd.Normalize();
            return sheru.position - fwd * trailDist + sheru.right * sideOff;
        }

        void Teleport(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = new Vector3(pos.x, 0.05f, pos.z);
            cc.enabled = true;
        }

        void Respawn(PlayerController p)
        {
            Teleport(BehindPos(p.transform));
            health.Revive();
            anim.dead = false;
            if (shooter.weapon != null) shooter.SetWeapon(shooter.weapon);
        }
    }
}
