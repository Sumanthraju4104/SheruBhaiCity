using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Enemy hyena. Patrols its territory; when Sheru (or a bodyguard) gets close - or they get shot -
    /// the whole nearby pack opens fire. They keep their distance, strafe, fire in bursts and miss a fair amount,
    /// so fights are close rather than one-sided.
    /// </summary>
    public class HyenaAI : MonoBehaviour
    {
        public static readonly List<HyenaAI> All = new List<HyenaAI>();

        public Health health;
        public Shooter shooter;
        public ProcAnimator anim;
        public int bounty = Balance.HyenaBounty;
        public bool isBoss;

        CharacterController cc;
        Vector3 home;
        bool combat;
        Health target;
        float nextTargetPick, reactionEnd, burstEnd, pauseEnd, strafeChange, strafeDir = 1f, nextWander, respawnAt;
        Vector3 wanderTarget;
        float desiredMin = 6f, desiredMax = 14f;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Setup()
        {
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            shooter = GetComponent<Shooter>();
            anim = GetComponent<ProcAnimator>();
            home = transform.position;
            wanderTarget = home;
            health.Died += OnDied;
            health.Damaged += OnDamaged;
            if (shooter.weapon != null && shooter.weapon.pellets > 1) { desiredMin = 4f; desiredMax = 10f; }
        }

        void OnDamaged(float a, GameObject src)
        {
            if (!combat) Alert();
        }

        public void Alert()
        {
            if (combat || health.IsDead) return;
            combat = true;
            if (GameManager.Player != null && Util.FlatDist(transform.position, GameManager.Player.transform.position) < 40f)
                Dialogue.Say(Dialogue.FinishHyena);
            reactionEnd = Time.time + Balance.HyenaReaction + Random.Range(0f, 0.4f);
            pauseEnd = reactionEnd;
            burstEnd = pauseEnd + Random.Range(0.6f, 1.2f);
            // the pack reacts together
            foreach (var other in All)
                if (other != this && !other.combat && Vector3.Distance(other.transform.position, transform.position) < 20f)
                    other.Alert();
        }

        void OnDied(Health h, GameObject killer)
        {
            anim.dead = true;
            anim.aiming = false;
            cc.enabled = false;
            combat = false;
            respawnAt = Time.time + Balance.HyenaRespawnDelay;
            Pickup.SpawnCash(transform.position, bounty);
            if (Random.value < (isBoss ? 1f : 0.12f)) Pickup.SpawnHealth(transform.position + Vector3.right, false);
            GameManager.OnHyenaKilled(isBoss);
            // Sheru won the fight: no other live hyena close by
            if (killer != null && killer.GetComponentInParent<PlayerController>() != null)
            {
                bool more = false;
                foreach (var o in All) if (o != this && !o.health.IsDead && Util.FlatDist(o.transform.position, transform.position) < 25f) { more = true; break; }
                if (!more) Dialogue.Say(Dialogue.Fun);
            }
        }

        void Update()
        {
            if (health.IsDead)
            {
                if (Balance.HyenasRespawn && Time.time >= respawnAt && !GameManager.IsDead) TryRespawn();
                return;
            }
            if (GameManager.IsDead && combat) { combat = false; }

            if (Time.time >= nextTargetPick) { target = PickTarget(); nextTargetPick = Time.time + 0.4f; }

            if (!combat)
            {
                Patrol();
                if (target != null)
                {
                    float d = Util.FlatDist(transform.position, target.transform.position);
                    if (d < Balance.HyenaAggroRadius && (d < 10f || Util.HasLineOfSight(transform.position + Vector3.up * 1.4f, target.AimPoint)))
                        Alert();
                }
                return;
            }

            if (target == null || target.IsDead || Util.FlatDist(transform.position, target.transform.position) > Balance.HyenaLoseRadius)
            {
                combat = false;
                return;
            }
            Fight();
        }

        Health PickTarget()
        {
            Health best = null;
            float bd = float.MaxValue;
            foreach (var h in Health.All)
            {
                if (h.team != Team.Sheru || h.IsDead || h.noTarget) continue;
                float d = Util.FlatDist(transform.position, h.transform.position);
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        void Patrol()
        {
            anim.aiming = false;
            if (Time.time >= nextWander)
            {
                Vector2 r = Random.insideUnitCircle * 6f;
                wanderTarget = home + new Vector3(r.x, 0, r.y);
                nextWander = Time.time + Random.Range(3f, 7f);
            }
            Vector3 to = wanderTarget - transform.position;
            to.y = 0;
            if (to.magnitude > 1f)
            {
                Vector3 d = Nav.Steer(transform, to);
                cc.SimpleMove(d * Balance.HyenaSpeed * 0.45f);
                Nav.FaceFlat(transform, d, 6f);
                anim.speed = 0.4f;
            }
            else anim.speed = 0f;
        }

        void Fight()
        {
            Vector3 toT = target.transform.position - transform.position;
            toT.y = 0;
            float d = toT.magnitude;
            Vector3 dirT = toT.normalized;
            Vector3 eye = transform.position + Vector3.up * 1.4f;
            bool los = Util.HasLineOfSight(eye, target.AimPoint);

            Nav.FaceFlat(transform, dirT, 12f);

            Vector3 move;
            if (!los) move = dirT;                                   // close in to regain a line of sight
            else if (d > desiredMax) move = dirT;
            else if (d < desiredMin) move = -dirT;
            else
            {
                if (Time.time > strafeChange) { strafeDir = Random.value < 0.5f ? -1f : 1f; strafeChange = Time.time + Random.Range(1.2f, 2.8f); }
                move = Vector3.Cross(Vector3.up, dirT) * strafeDir * 0.7f;
            }
            Vector3 steer = Nav.Steer(transform, move);
            cc.SimpleMove(steer * Balance.HyenaSpeed * (isBoss ? 0.8f : 1f));
            anim.speed = move.sqrMagnitude > 0.01f ? 1f : 0f;

            bool ready = Time.time >= reactionEnd;
            anim.aiming = ready && los;
            if (!ready || !los || d > shooter.weapon.range) return;

            // fire in bursts with pauses in between
            if (Time.time >= burstEnd)
            {
                pauseEnd = Time.time + Random.Range(0.5f, 1.3f);
                burstEnd = pauseEnd + Random.Range(0.7f, 1.4f);
            }
            if (Time.time >= pauseEnd)
                shooter.TryFire(target.AimPoint, Balance.HyenaAimErrorDeg);
        }

        static float lastReinforceToast;

        /// <summary>GTA-style gang refill: reappear at the den spawn point farthest from Sheru (never within view distance).</summary>
        void TryRespawn()
        {
            var p = GameManager.Player;
            Vector3 pp = p != null ? p.transform.position : new Vector3(9999f, 0, 9999f);
            Vector3 best = home; float bd = Util.FlatDist(home, pp);
            foreach (var sp in World.DenSpawnPoints)
            {
                float d = Util.FlatDist(sp, pp);
                if (d > bd) { bd = d; best = sp; }
            }
            if (bd < Balance.HyenaRespawnMinDistance) { respawnAt = Time.time + 3f; return; }
            Vector2 j = Random.insideUnitCircle * 2.5f;
            home = best + new Vector3(j.x, 0, j.y);
            wanderTarget = home;
            Respawn();
            if (Time.time - lastReinforceToast > 60f && Util.FlatDist(World.Den, pp) < 90f)
            {
                lastReinforceToast = Time.time;
                Hud.Toast("More hyenas are back in the Den!");
            }
        }

        void Respawn()
        {
            cc.enabled = false;
            transform.position = home;
            cc.enabled = true;
            health.Revive();
            anim.dead = false;
            combat = false;
            shooter.SetWeapon(shooter.weapon);
        }
    }
}
