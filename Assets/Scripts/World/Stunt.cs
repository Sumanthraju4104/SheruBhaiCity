using UnityEngine;

namespace SheruBhai
{
    /// <summary>Glowing boost strip at the start of a stunt lane: any vehicle that drives over it gets a burst of speed.</summary>
    public class BoostPad : MonoBehaviour
    {
        void OnTriggerStay(Collider other)
        {
            var v = other.GetComponentInParent<Vehicle>();
            if (v != null && v.driver != null) v.Boost(0.5f);
        }
    }

    /// <summary>Ring of fire above the landing zone: fly through it in the air for a coin bonus.</summary>
    public class StuntHoop : MonoBehaviour
    {
        public int reward = 500;
        float nextAt;

        void OnTriggerEnter(Collider other)
        {
            var v = other.GetComponentInParent<Vehicle>();
            if (v == null || v.driver == null || !v.Airborne || Time.time < nextAt) return;
            nextAt = Time.time + 3f;
            GameManager.AddMoney(reward);
            GameManager.Save();
            Sfx.Cash(transform.position);
            Hud.Toast("STUNT BONUS!  Through the ring of fire  +" + reward + " Ghop Ghop Bit Coins", 3f);
            Dialogue.Say(Dialogue.Fun);
        }
    }

    /// <summary>Makes a point light flicker like a fire.</summary>
    public class Flicker : MonoBehaviour
    {
        Light l;
        float baseI, seed;
        void Start() { l = GetComponent<Light>(); if (l != null) baseI = l.intensity; seed = Random.value * 100f; }
        void Update()
        {
            if (l == null) return;
            l.intensity = baseI * (0.65f + 0.5f * Mathf.PerlinNoise(Time.time * 7f, seed));
        }
    }
}
