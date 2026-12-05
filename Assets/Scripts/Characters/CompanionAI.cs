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
            Teleport(p.transform.position - p.transform.forward * 3f + p.transform.right * slotDist * 0.3f);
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
        public float slotAngle = 150f;     // position relative to Sheru's back
        public float slotDist = 3f;
        public float runSpeed = 6f;

        CharacterController cc;
        Health enemy;
        float nextSearch, respawnAt;

        public void Setup()
        {
            cc = GetComponent<CharacterController>();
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

            Vector3 sheru = p.transform.position;
            float dSheru = Util.FlatDist(transform.position, sheru);
            if (dSheru > 45f) { Teleport(sheru + Quaternion.Euler(0, slotAngle, 0) * Vector3.back * slotDist); return; }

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
                // follow Sheru in formation
                Vector3 behind = Quaternion.Euler(0, slotAngle, 0) * Vector3.back * slotDist;
                Vector3 slot = sheru + Quaternion.Euler(0, p.transform.eulerAngles.y, 0) * behind;
                Vector3 to = slot - transform.position;
                to.y = 0;
                float d = to.magnitude;
                if (d > 1.2f) move = to.normalized * Mathf.Clamp01(d / 3f);
                if (move.sqrMagnitude > 0.01f) Nav.FaceFlat(transform, move, 10f);
                else Nav.FaceFlat(transform, p.transform.forward, 4f);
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

        void Teleport(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = new Vector3(pos.x, 0.05f, pos.z);
            cc.enabled = true;
        }

        void Respawn(PlayerController p)
        {
            Teleport(p.transform.position + Quaternion.Euler(0, slotAngle, 0) * Vector3.back * slotDist);
            health.Revive();
            anim.dead = false;
            if (shooter.weapon != null) shooter.SetWeapon(shooter.weapon);
        }
    }
}
