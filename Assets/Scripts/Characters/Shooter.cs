using System;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Hitscan weapon handling shared by Sheru, bodyguards and hyenas.</summary>
    public class Shooter : MonoBehaviour
    {
        public Team team;
        public CharRig rig;
        public WeaponDef weapon;
        public int ammo;

        /// <summary>Raised on every shot so villagers can panic.</summary>
        public static event Action<Vector3, Team> ShotFired;

        float nextFire;
        float reloadEnd;
        bool reloading;

        public bool IsReloading => reloading;
        public Vector3 MuzzlePos => rig.muzzle.position;

        /// <summary>Empty hands: no gun shown, nothing fires.</summary>
        public bool unarmed;

        public void SetUnarmed(bool u)
        {
            unarmed = u;
            reloading = false;
            if (rig != null && rig.gun != null) rig.gun.SetActive(!u);
        }

        public void SetWeapon(WeaponDef w)
        {
            weapon = w;
            ammo = w.mag;
            reloading = false;
            rig.SetGun(w);
            if (unarmed && rig.gun != null) rig.gun.SetActive(false);
        }

        public void Reload()
        {
            if (weapon == null || reloading || ammo >= weapon.mag) return;
            reloading = true;
            reloadEnd = Time.time + weapon.reload;
        }

        void Update()
        {
            if (reloading && Time.time >= reloadEnd)
            {
                reloading = false;
                ammo = weapon.mag;
            }
        }

        /// <summary>Fire towards aimPoint. extraSpread (degrees) is added to the weapon's own spread.</summary>
        bool? isPlayerShooter;

        public bool TryFire(Vector3 aimPoint, float extraSpread = 0f)
        {
            if (weapon == null || reloading || unarmed) return false;
            if (ammo <= 0) { Reload(); return false; }
            if (Time.time < nextFire) return false;
            nextFire = Time.time + 1f / weapon.fireRate;
            ammo--;

            Vector3 origin = rig.muzzle.position;
            Vector3 dir = aimPoint - origin;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();

            if (isPlayerShooter == null) isPlayerShooter = GetComponent<PlayerController>() != null;
            float spread = (isPlayerShooter.Value ? weapon.spread * 0.3f : weapon.spread) + extraSpread;   // Sheru shoots much tighter than the gangs
            Color tracer = team == Team.Hyena ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.95f, 0.4f);
            for (int i = 0; i < weapon.pellets; i++)
            {
                Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0);
                FireRay(origin, rot * Vector3.forward, tracer);
            }
            Fx.Flash(origin);
            Sfx.Shot(origin, weapon.pellets > 1);
            ShotFired?.Invoke(origin, team);
            return true;
        }

        void FireRay(Vector3 origin, Vector3 dir, Color tracer)
        {
            // 1) thin ray: finds the first solid thing in the way (walls, trees, poles, boards, vehicles, people)
            var hits = Physics.RaycastAll(origin, dir, weapon.range, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Vector3 end = origin + dir * weapon.range;
            float limit = weapon.range;
            RaycastHit best = default(RaycastHit);
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                var hp0 = h.collider.GetComponentInParent<Health>();
                if (hp0 != null && hp0.team == team) continue;   // bullets pass through friends
                best = h; found = true; limit = h.distance;
                break;
            }
            // 2) Sheru's bullets are a little "fat": a person just beside the line still gets hit - but only if
            //    nothing solid is in front of them (the sweep is cut off at the wall, so bullets never pass through walls)
            if ((isPlayerShooter ?? false) && limit > 0.3f)
            {
                var sweep = Physics.SphereCastAll(origin + dir * 0.25f, 0.2f, dir, limit - 0.25f, ~0, QueryTriggerInteraction.Ignore);
                float bd = float.MaxValue;
                foreach (var h in sweep)
                {
                    if (h.collider.transform.IsChildOf(transform)) continue;
                    var hp1 = h.collider.GetComponentInParent<Health>();
                    if (hp1 == null || hp1.team == team) continue;
                    if (h.distance <= 0.001f) continue;
                    if (h.distance + 0.25f < bd && h.distance + 0.25f < limit + 0.01f) { bd = h.distance + 0.25f; best = h; found = true; }
                }
            }
            if (found)
            {
                end = best.distance <= 0.001f ? origin : best.point;
                var hp = best.collider.GetComponentInParent<Health>();
                if (hp != null)
                {
                    hp.Damage(weapon.damage, gameObject);
                    Fx.Spark(end, new Color(0.9f, 0.1f, 0.1f), 0.22f);
                    Sfx.Hit(end);
                }
                else
                {
                    Fx.Spark(end, new Color(0.9f, 0.85f, 0.6f), 0.14f);
                }
            }
            Fx.Tracer(origin, end, tracer);
        }
    }
}
