using UnityEngine;

namespace SheruBhai
{
    /// <summary>Cash dropped by hyenas and health packs around the village.</summary>
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Cash, Health }

        public Kind kind;
        public int amount;
        public bool permanent;     // health packs placed in the world come back after a while

        float age, readyAt;
        Vector3 basePos;
        GameObject visual;

        public static void SpawnCash(Vector3 pos, int amount)
        {
            var g = new GameObject("Cash");
            g.transform.position = new Vector3(pos.x, 0.8f, pos.z);
            var p = g.AddComponent<Pickup>();
            p.kind = Kind.Cash; p.amount = amount;
            p.visual = Prim.Box(g.transform, Vector3.zero, new Vector3(0.5f, 0.12f, 0.3f), new Color(0.2f, 0.75f, 0.3f), false, 0.4f);
            Prim.Label(g.transform, amount + " Ghop Ghop Bit Coins", new Vector3(0, 0.6f, 0), 0.6f, new Color(0.7f, 1f, 0.7f)).AddComponent<Billboard>();
            p.basePos = g.transform.position;
        }

        public static void SpawnHealth(Vector3 pos, bool permanent)
        {
            var g = new GameObject("HealthPack");
            g.transform.position = new Vector3(pos.x, 0.9f, pos.z);
            var p = g.AddComponent<Pickup>();
            p.kind = Kind.Health; p.amount = 50; p.permanent = permanent;
            var root = new GameObject("Vis").transform;
            root.SetParent(g.transform, false);
            p.visual = root.gameObject;
            Prim.Box(root, Vector3.zero, new Vector3(0.6f, 0.6f, 0.6f), Color.white, false, 0.5f);
            Prim.Box(root, new Vector3(0, 0, 0.31f), new Vector3(0.45f, 0.14f, 0.02f), Color.red, false, 0.5f);
            Prim.Box(root, new Vector3(0, 0, 0.31f), new Vector3(0.14f, 0.45f, 0.02f), Color.red, false, 0.5f);
            Prim.Box(root, new Vector3(0, 0, -0.31f), new Vector3(0.45f, 0.14f, 0.02f), Color.red, false, 0.5f);
            Prim.Box(root, new Vector3(0, 0, -0.31f), new Vector3(0.14f, 0.45f, 0.02f), Color.red, false, 0.5f);
            Blip.Add(g.transform, new Color(0.3f, 1f, 0.3f), 4f);
            p.basePos = g.transform.position;
        }

        void Update()
        {
            if (visual == null) return;
            visual.transform.Rotate(0, 120f * Time.deltaTime, 0, Space.World);
            visual.transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.1f;

            if (!visual.activeSelf)
            {
                if (Time.time >= readyAt) visual.SetActive(true);
                return;
            }
            if (kind == Kind.Cash) { age += Time.deltaTime; if (age > 90f) { Destroy(gameObject); return; } }

            var pl = GameManager.Player;
            if (pl == null || GameManager.IsDead) return;
            if ((pl.transform.position - basePos).sqrMagnitude > 2.6f * 2.6f) return;

            if (kind == Kind.Cash)
            {
                GameManager.AddMoney(amount);
                Sfx.Cash(basePos);
                Hud.Toast("+" + amount.ToString("N0") + " Ghop Ghop Bit Coins");
                Destroy(gameObject);
            }
            else if (pl.health.current < pl.health.max)
            {
                pl.health.Heal(amount);
                Sfx.Cash(basePos);
                Hud.Toast("Health pack +" + amount);
                if (permanent) { visual.SetActive(false); readyAt = Time.time + 60f; }
                else Destroy(gameObject);
            }
        }
    }
}

namespace SheruBhai
{
    /// <summary>Keeps world-space text facing the camera.</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var c = Camera.main;
            if (c != null) transform.rotation = c.transform.rotation;
        }
    }
}
