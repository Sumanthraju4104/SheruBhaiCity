using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Hyena levels: wave 1 is a small gang; each time Sheru clears every hyena the next wave arrives with more of them
    /// (and a Hyena Boss every 5th wave). Hyenas no longer respawn on their own - only the next wave brings them back.
    /// </summary>
    public class HyenaWaves : MonoBehaviour
    {
        public static int Wave;
        public static string Status = "";
        const float FirstDelay = 10f, BetweenWaves = 12f;

        readonly List<HyenaAI> alive = new List<HyenaAI>();
        float nextWaveAt;
        bool waveRunning;

        /// <summary>Wave messages only matter while Sheru is in or close to the Hyena Den.</summary>
        public static bool NearDen(Vector3 p) { return Util.FlatDist(p, World.Den) < World.DenHalf + 35f; }

        static void Say(string msg)
        {
            var pl = GameManager.Player;
            if (pl != null && NearDen(pl.transform.position)) Hud.Toast(msg, 5f);
        }

        public static int CountFor(int wave) { return Mathf.Min(3 + (wave - 1) * 2, 26); }

        void Awake() { Wave = 0; Status = ""; nextWaveAt = Time.time + FirstDelay; }

        void Update()
        {
            if (GameManager.Player == null) return;
            if (!waveRunning)
            {
                if (Time.time < nextWaveAt || GameManager.IsDead || GameManager.MenuOpen) { Status = Wave == 0 ? "" : Status; return; }
                StartWave();
                return;
            }
            int left = 0;
            foreach (var h in alive) if (h != null && !h.health.IsDead) left++;
            Status = "HYENA WAVE " + Wave + "   -   " + left + " LEFT";
            if (left == 0)
            {
                waveRunning = false;
                int reward = 500 * Wave;
                GameManager.AddMoney(reward);
                Say("WAVE " + Wave + " CLEARED!  +" + Hud.Coins(reward) + " Ghop Ghop Bit Coins.   Next wave: " + CountFor(Wave + 1) + " hyenas" + ((Wave + 1) % 5 == 0 ? " + BOSS" : "") + "...");
                nextWaveAt = Time.time + BetweenWaves;
                Status = "NEXT WAVE COMING...";
            }
        }

        void StartWave()
        {
            // clear the previous wave's bodies
            foreach (var h in alive) if (h != null) Destroy(h.gameObject);
            alive.Clear();

            Wave++;
            int n = CountFor(Wave);
            float hp = Balance.HyenaHealth * Mathf.Min(1f + 0.08f * (Wave - 1), 2.5f);
            var pp = GameManager.Player.transform.position;
            for (int i = 0; i < n; i++)
            {
                WeaponDef wp = i % 3 == 2 ? Weapons.HyenaSmg : Weapons.HyenaPistol;
                if (Wave >= 4 && i % 4 == 3) wp = Weapons.HyenaShotgun;
                var go = Spawner.Create(CharType.Hyena, DenPoint(pp), Team.Hyena, hp, wp, out _);
                var ai = go.AddComponent<HyenaAI>();
                ai.bounty = Balance.HyenaBounty + 20 * Wave;
                ai.Setup();
                alive.Add(ai);
            }
            if (Wave % 5 == 0)
            {
                var boss = Spawner.Create(CharType.HyenaBoss, DenPoint(pp), Team.Hyena, Balance.HyenaBossHealth * (1f + 0.15f * (Wave / 5 - 1)), Weapons.HyenaShotgun, out _);
                var bai = boss.AddComponent<HyenaAI>();
                bai.bounty = Balance.BossBounty;
                bai.isBoss = true;
                bai.Setup();
                boss.name = "Hyena Boss";
                alive.Add(bai);
            }
            waveRunning = true;
            Say("HYENA WAVE " + Wave + "!   " + n + " hyenas" + (Wave % 5 == 0 ? " and the BOSS" : "") + " in the Den");
        }

        /// <summary>A random spot inside the den, not at the entrance corner and not next to Sheru.</summary>
        static Vector3 DenPoint(Vector3 playerPos)
        {
            Vector3 best = World.Den;
            for (int t = 0; t < 30; t++)
            {
                float x = Random.Range(-World.DenHalf + 5f, World.DenHalf - 5f), z = Random.Range(-World.DenHalf + 5f, World.DenHalf - 5f);
                if (x > 8f && z > 8f) continue;
                best = World.Den + new Vector3(x, 0.1f, z);
                if (Util.FlatDist(best, playerPos) > 16f) break;
            }
            return best;
        }
    }
}
