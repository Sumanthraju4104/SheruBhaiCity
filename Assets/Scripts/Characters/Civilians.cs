using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Pedestrian walking network: sidewalks along both roads (with crossings) plus points of interest.</summary>
    public static class Sidewalk
    {
        public class Node
        {
            public Vector3 pos;
            public readonly List<Node> links = new List<Node>();
            public bool enter;      // villagers walk in here and disappear for a while (the Mall door)
            public float wait;      // villagers pause here (garage, mansion gate)
        }

        public static readonly List<Node> Nodes = new List<Node>();
        static readonly Dictionary<(int, int), Node> byKey = new Dictionary<(int, int), Node>();
        public const float S = 7.2f;   // sidewalk offset from road centre line

        static Node Get(float x, float z)
        {
            var key = (Mathf.RoundToInt(x * 10f), Mathf.RoundToInt(z * 10f));
            if (!byKey.TryGetValue(key, out var n))
            {
                n = new Node { pos = new Vector3(x, 0.05f, z) };
                byKey[key] = n;
                Nodes.Add(n);
            }
            return n;
        }

        static void Link(Node a, Node b)
        {
            if (a == b) return;
            if (!a.links.Contains(b)) a.links.Add(b);
            if (!b.links.Contains(a)) b.links.Add(a);
        }

        static Node Nearest(Vector3 p, Node except = null)
        {
            Node best = null; float bd = float.MaxValue;
            foreach (var n in Nodes)
            {
                if (n == except) continue;
                float d = Util.FlatDist(n.pos, p);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        public static Node Poi(Vector3 p, bool enter, float wait)
        {
            var n = Get(p.x, p.z);
            n.enter = enter; n.wait = wait;
            Link(n, Nearest(p, n));
            return n;
        }

        public static void Build()
        {
            Nodes.Clear(); byKey.Clear();
            var coords = new List<float>();
            for (float v = -140f; v <= 140.01f; v += 12f)
                if (Mathf.Abs(Mathf.Abs(v) - S) > 3f) coords.Add(v);
            coords.Add(-S); coords.Add(S);
            coords.Sort();

            foreach (float line in new[] { S, -S })
            {
                Node prevEw = null, prevNs = null;
                foreach (float c in coords)
                {
                    var ew = Get(c, line);      // runs along the east-west road
                    var ns = Get(line, c);      // runs along the north-south road
                    if (prevEw != null) Link(prevEw, ew);
                    if (prevNs != null) Link(prevNs, ns);
                    prevEw = ew; prevNs = ns;
                }
            }
            // close the ends so nobody gets stranded
            float first = coords[0], last = coords[coords.Count - 1];
            Link(Get(first, S), Get(first, -S)); Link(Get(last, S), Get(last, -S));
            Link(Get(S, first), Get(-S, first)); Link(Get(S, last), Get(-S, last));

            // points of interest
            Poi(new Vector3(World.Mall.x, 0.05f, World.Mall.z - 13f), true, 0f);        // go shopping
            Poi(new Vector3(World.Garage.x + 4f, 0.05f, World.Garage.z - 17f), false, 7f);  // look at the cars
            Poi(new Vector3(World.Gate.x - 12f, 0.05f, World.Gate.z + 2.5f), false, 6f);     // admire Sheru's mansion
        }
    }

    public class CivilianAI : MonoBehaviour
    {
        public static readonly List<CivilianAI> All = new List<CivilianAI>();

        public Health health;
        ProcAnimator anim;
        CharacterController cc;
        CharRig rig;
        bool stationary;
        Vector3 home; float homeYaw;

        Sidewalk.Node cur, next, prev;
        float waitUntil, hiddenUntil, panicUntil, respawnAt;
        bool hidden, panic;
        public bool devotee;     // kneels and salutes when Sheru comes close
        bool kneeling;
        Vector3 fleeFrom;
        const float WalkSpeed = 2.0f, RunSpeed = 5.2f;

        void OnEnable() { All.Add(this); Shooter.ShotFired += OnShot; }
        void OnDisable() { All.Remove(this); Shooter.ShotFired -= OnShot; }

        public void Setup(CharRig r, bool isStationary, Sidewalk.Node start, float yaw)
        {
            rig = r; stationary = isStationary;
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            anim = GetComponent<ProcAnimator>();
            home = transform.position; homeYaw = yaw;
            if (!stationary && start != null) { cur = start; next = Choose(cur, null); }
            health.Died += OnDied;
            health.Damaged += (a, src) =>
            {
                if (src != null && src.GetComponentInParent<PlayerController>() != null) Dialogue.Say(Dialogue.DontDoThat);   // shot or run over by Sheru
                if (stationary) return;
                panic = true; panicUntil = Time.time + Random.Range(4f, 7f);
                fleeFrom = src != null ? src.transform.position : transform.position - transform.forward;
            };
        }

        /// <summary>Run away from a point for a few seconds (used by hijacked drivers).</summary>
        public void Flee(Vector3 from, float seconds)
        {
            panic = true; panicUntil = Time.time + seconds; fleeFrom = from;
        }

        void OnShot(Vector3 pos, Team team)
        {
            if (stationary || hidden || health.IsDead) return;
            if ((pos - transform.position).sqrMagnitude < 22f * 22f)
            {
                panic = true; panicUntil = Time.time + Random.Range(4f, 7f); fleeFrom = pos;
            }
        }

        void OnDied(Health h, GameObject src)
        {
            anim.dead = true; anim.speed = 0f; anim.kneel = false; kneeling = false;
            cc.enabled = false;
            respawnAt = Time.time + 45f;
            if (src != null && GameManager.Player != null && src == GameManager.Player.gameObject)
                GameManager.OnCivilianKilledByPlayer();
        }

        Sidewalk.Node Choose(Sidewalk.Node from, Sidewalk.Node back)
        {
            var opts = new List<Sidewalk.Node>();
            foreach (var n in from.links) if (n != back) opts.Add(n);
            if (opts.Count == 0) return back ?? from.links[0];
            if (opts.Count == 1) return opts[0];
            if (back != null && Random.value < 0.65f)
            {
                Vector3 d = (from.pos - back.pos).normalized;
                Sidewalk.Node straight = opts[0]; float best = -2f;
                foreach (var n in opts)
                {
                    float dot = Vector3.Dot(d, (n.pos - from.pos).normalized);
                    if (dot > best) { best = dot; straight = n; }
                }
                return straight;
            }
            return opts[Random.Range(0, opts.Count)];
        }

        void Update()
        {
            if (health.IsDead)
            {
                if (Time.time >= respawnAt) TryRespawn();
                return;
            }
            if (hidden)
            {
                if (Time.time >= hiddenUntil) Appear();
                return;
            }
            if (devotee && !panic)
            {
                var pl = GameManager.Player;
                if (pl != null && !GameManager.IsDead)
                {
                    float pd = Util.FlatDist(transform.position, pl.transform.position);
                    if (pd < 7f) kneeling = true;
                    else if (pd > 10f) kneeling = false;
                }
                else kneeling = false;
                if (kneeling)
                {
                    Vector3 face = pl.transform.position - transform.position; face.y = 0;
                    Nav.FaceFlat(transform, face, 8f);
                    anim.speed = 0f; anim.kneel = true;
                    return;
                }
            }
            anim.kneel = false;
            if (stationary) { anim.speed = 0f; return; }

            if (panic)
            {
                Vector3 away = transform.position - fleeFrom; away.y = 0;
                if (away.sqrMagnitude < 0.1f) away = new Vector3(Random.value - 0.5f, 0, Random.value - 0.5f);
                Vector3 dir = Nav.Steer(transform, away);
                cc.SimpleMove(dir * RunSpeed);
                Nav.FaceFlat(transform, dir, 12f);
                anim.speed = 1f;
                if (Time.time > panicUntil) { panic = false; cur = Sidewalk.Nodes.Count > 0 ? NearestNode() : null; if (cur != null) next = Choose(cur, null); }
                return;
            }

            if (cur == null || next == null) { anim.speed = 0f; return; }
            if (Time.time < waitUntil) { anim.speed = 0f; return; }

            Vector3 to = next.pos - transform.position; to.y = 0;
            if (to.magnitude < 1.3f) { Arrive(); return; }
            Vector3 d2 = Nav.Steer(transform, to);
            cc.SimpleMove(d2 * WalkSpeed);
            Nav.FaceFlat(transform, d2, 8f);
            anim.speed = 0.45f;
        }

        Sidewalk.Node NearestNode()
        {
            Sidewalk.Node best = null; float bd = float.MaxValue;
            foreach (var n in Sidewalk.Nodes)
            {
                float d = Util.FlatDist(n.pos, transform.position);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        void Arrive()
        {
            prev = cur; cur = next;
            if (cur.enter) { Hide(Random.Range(10f, 25f)); next = Choose(cur, prev); return; }
            if (cur.wait > 0f && Random.value < 0.8f) waitUntil = Time.time + cur.wait * Random.Range(0.6f, 1.4f);
            else if (Random.value < 0.1f) waitUntil = Time.time + Random.Range(2f, 5f);
            next = Choose(cur, prev);
        }

        void Hide(float seconds)
        {
            hidden = true; hiddenUntil = Time.time + seconds;
            rig.root.gameObject.SetActive(false);
            cc.enabled = false;
        }

        void Appear()
        {
            hidden = false;
            cc.enabled = false;
            transform.position = cur.pos;
            cc.enabled = true;
            rig.root.gameObject.SetActive(true);
        }

        void TryRespawn()
        {
            var p = GameManager.Player;
            Vector3 pp = p != null ? p.transform.position : Vector3.zero;
            Vector3 pos = home; Sidewalk.Node node = null;
            if (!stationary)
            {
                for (int i = 0; i < 25; i++)
                {
                    var n = Sidewalk.Nodes[Random.Range(0, Sidewalk.Nodes.Count)];
                    if (Util.FlatDist(n.pos, pp) > 35f && !n.enter) { node = n; break; }
                }
                if (node == null) { respawnAt = Time.time + 5f; return; }
                pos = node.pos;
            }
            else if (Util.FlatDist(pos, pp) < 20f) { respawnAt = Time.time + 5f; return; }

            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, stationary ? homeYaw : 0f, 0);
            cc.enabled = true;
            health.Revive();
            anim.dead = false;
            panic = false; hidden = false;
            rig.root.gameObject.SetActive(true);
            if (node != null) { cur = node; prev = null; next = Choose(cur, null); }
        }
    }

    /// <summary>Spawns the animal villagers: walkers, market vendors and the Mall shopkeeper.</summary>
    public static class CivilianManager
    {
        static readonly Color[] Shirts =
        {
            new Color(0.95f,0.9f,0.75f), new Color(0.85f,0.3f,0.2f), new Color(0.25f,0.5f,0.8f), new Color(0.3f,0.65f,0.35f),
            new Color(0.95f,0.7f,0.2f), new Color(0.6f,0.3f,0.65f), new Color(0.9f,0.5f,0.65f), new Color(0.2f,0.6f,0.6f)
        };
        static readonly Color[] Pants =
        {
            new Color(0.95f,0.95f,0.9f), new Color(0.35f,0.25f,0.2f), new Color(0.2f,0.25f,0.45f), new Color(0.5f,0.45f,0.3f)
        };
        static readonly Color[] Saris =
        {
            new Color(0.8f,0.15f,0.3f), new Color(0.9f,0.55f,0.1f), new Color(0.2f,0.45f,0.75f), new Color(0.3f,0.6f,0.3f), new Color(0.65f,0.2f,0.65f)
        };

        public static void Spawn(int walkers = 18)
        {
            var parent = new GameObject("Villagers").transform;
            var species = (Species[])System.Enum.GetValues(typeof(Species));
            var player = World.Spawn;

            int placed = 0;
            for (int i = 0; i < 200 && placed < walkers; i++)
            {
                var node = Sidewalk.Nodes[Random.Range(0, Sidewalk.Nodes.Count)];
                if (node.enter || Util.FlatDist(node.pos, player) < 12f) continue;
                Make(species[Random.Range(0, species.Length)], node.pos, false, 0f, node, parent, "Villager");
                placed++;
            }
            string[] goods = { "Fruit seller", "Spice seller", "Sweet seller", "Chai wala" };
            for (int i = 0; i < World.Stalls.Count; i++)
                Make(species[(i * 2 + 1) % species.Length], World.Stalls[i].pos, true, World.Stalls[i].yaw, null, parent, goods[i % goods.Length]);

            // shopkeeper standing behind the Mall counter
            Make(Species.Goat, World.ShopkeeperPos, true, 180f, null, parent, "Mall shopkeeper", true);
        }

        /// <summary>A driver who has just been thrown out of a shot-at vehicle.</summary>
        public static void SpawnFleeing(Vector3 pos, Vector3 from)
        {
            var species = (Species[])System.Enum.GetValues(typeof(Species));
            var sp = species[Random.Range(0, species.Length)];
            var go = Spawner.CreateCivilian(sp, new Vector3(pos.x, 0.1f, pos.z), Shirts[Random.Range(0, Shirts.Length)], Pants[Random.Range(0, Pants.Length)], false, Random.value < 0.5f, Saris[Random.Range(0, Saris.Length)], out var rig);
            go.name = "Driver (" + sp + ")";
            var parent = GameObject.Find("Villagers");
            if (parent != null) go.transform.SetParent(parent.transform, true);
            var ai = go.AddComponent<CivilianAI>();
            ai.Setup(rig, false, null, 0f);
            ai.Flee(from, 9f);
        }

        static void Make(Species sp, Vector3 pos, bool stationary, float yaw, Sidewalk.Node node, Transform parent, string label, bool forceFemale = false)
        {
            bool female = forceFemale || Random.value < 0.4f;
            Color shirt = female ? Color.Lerp(Saris[Random.Range(0, Saris.Length)], Color.white, 0.2f) : Shirts[Random.Range(0, Shirts.Length)];
            Color pants = female ? Saris[Random.Range(0, Saris.Length)] : Pants[Random.Range(0, Pants.Length)];
            bool turban = !female && Random.value < 0.5f;
            Color tc = Saris[Random.Range(0, Saris.Length)];
            var go = Spawner.CreateCivilian(sp, new Vector3(pos.x, 0.1f, pos.z), shirt, pants, female, turban, tc, out var rig);
            go.name = label + " (" + sp + ")";
            go.transform.SetParent(parent, true);
            go.transform.rotation = Quaternion.Euler(0, stationary ? yaw : Random.Range(0f, 360f), 0);
            var ai = go.AddComponent<CivilianAI>();
            ai.devotee = !stationary && Random.value < 0.4f;   // the rest just keep walking
            ai.Setup(rig, stationary, node, yaw);
        }
    }
}
