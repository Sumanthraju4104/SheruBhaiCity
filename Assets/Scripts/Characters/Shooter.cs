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
            // Sheru's bullets are a little "fat" (0.2 m) so near-misses on people still connect
            var hits = (isPlayerShooter ?? false)
                ? Physics.SphereCastAll(origin, 0.2f, dir, weapon.range, ~0, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, dir, weapon.range, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Vector3 end = origin + dir * weapon.range;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                var hp = h.collider.GetComponentInParent<Health>();
                if (hp != null && hp.team == team) continue;   // bullets pass through friends
                end = h.distance <= 0.001f ? origin : h.point;
                if (hp != null)
                {
                    hp.Damage(weapon.damage, gameObject);
                    Fx.Spark(h.point, new Color(0.9f, 0.1f, 0.1f), 0.22f);
                    Sfx.Hit(h.point);
                }
                else
                {
                    Fx.Spark(h.point, new Color(0.9f, 0.85f, 0.6f), 0.14f);
                }
                break;
            }
            Fx.Tracer(origin, end, tracer);
        }
    }
}
