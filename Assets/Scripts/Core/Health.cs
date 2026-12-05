using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    public enum Team { Neutral, Sheru, Hyena }

    public class Health : MonoBehaviour
    {
        public static readonly List<Health> All = new List<Health>();

        public Team team;
        public float max = 100f;
        public float current = 100f;
        public float damageMultiplier = 1f;   // armor: 0.8 = takes 80% damage
        public float LastDamageTime = -999f;
        public bool noTarget;                 // riding inside a vehicle: enemies ignore this one
        public float invulnerableUntil;       // brief grace period after an ad revive

        public event Action<float, GameObject> Damaged;
        public event Action<Health, GameObject> Died;

        public bool IsDead => current <= 0f;
        public Vector3 AimPoint => transform.position + Vector3.up * 1.3f;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Init(Team t, float maxHp)
        {
            team = t; max = maxHp; current = maxHp;
        }

        public void Damage(float amount, GameObject source)
        {
            if (IsDead || Time.time < invulnerableUntil) return;
            amount *= damageMultiplier;
            current = Mathf.Max(0f, current - amount);
            LastDamageTime = Time.time;
            Damaged?.Invoke(amount, source);
            if (current <= 0f) Died?.Invoke(this, source);
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            current = Mathf.Min(max, current + amount);
        }

        public void Revive()
        {
            current = max;
            LastDamageTime = -999f;
        }
    }
}
