using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// The village road network as a graph: a node at every crossing, an edge along every road piece between two
    /// crossings. Vehicles pick a new road at each crossing, so they wander all over the village instead of circling.
    /// </summary>
    public static class RoadGraph
    {
        public static Vector3[] Nodes;
        public static List<int>[] Adj;

        struct Line { public bool horizontal; public float fixedCoord, from, to; }

        public static void Build()
        {
            if (Nodes != null) return;
            var lines = new List<Line>();
            // horizontal roads (z fixed, x from..to)
            H(lines, 0, -215, 215);
            H(lines, 125, -125, 125); H(lines, -125, -125, 125);
            H(lines, 215, -215, 215); H(lines, -215, -215, 215);
            H(lines, 80, -125, 125);
            // vertical roads (x fixed, z from..to)
            V(lines, 0, -215, 215);
            V(lines, 125, -125, 125); V(lines, -125, -125, 125);
            V(lines, 215, -215, 215); V(lines, -215, -215, 215);
            V(lines, 80, 0, 125); V(lines, -80, 0, 125);

            var nodes = new List<Vector3>();
            var lookup = new Dictionary<Vector2Int, int>();
            foreach (var h in lines)
            {
                if (!h.horizontal) continue;
                foreach (var v in lines)
                {
                    if (v.horizontal) continue;
                    if (v.fixedCoord < h.from || v.fixedCoord > h.to) continue;
                    if (h.fixedCoord < v.from || h.fixedCoord > v.to) continue;
                    var key = new Vector2Int(Mathf.RoundToInt(v.fixedCoord), Mathf.RoundToInt(h.fixedCoord));
                    if (!lookup.ContainsKey(key)) { lookup[key] = nodes.Count; nodes.Add(new Vector3(v.fixedCoord, 0, h.fixedCoord)); }
                }
            }
            var adj = new List<int>[nodes.Count];
            for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            foreach (var l in lines)
            {
                // the crossings that lie on this road, in order along it
                var on = new List<int>();
                for (int i = 0; i < nodes.Count; i++)
                {
                    float fixedC = l.horizontal ? nodes[i].z : nodes[i].x;
                    float along = l.horizontal ? nodes[i].x : nodes[i].z;
                    if (Mathf.Abs(fixedC - l.fixedCoord) < 0.1f && along >= l.from - 0.1f && along <= l.to + 0.1f) on.Add(i);
                }
                on.Sort((a, b) => (l.horizontal ? nodes[a].x : nodes[a].z).CompareTo(l.horizontal ? nodes[b].x : nodes[b].z));
                for (int i = 0; i + 1 < on.Count; i++)
                {
                    if (!adj[on[i]].Contains(on[i + 1])) adj[on[i]].Add(on[i + 1]);
                    if (!adj[on[i + 1]].Contains(on[i])) adj[on[i + 1]].Add(on[i]);
                }
            }
            Nodes = nodes.ToArray();
            Adj = adj;
        }

        static void H(List<Line> l, float z, float x0, float x1) { l.Add(new Line { horizontal = true, fixedCoord = z, from = x0, to = x1 }); }
        static void V(List<Line> l, float x, float z0, float z1) { l.Add(new Line { horizontal = false, fixedCoord = x, from = z0, to = z1 }); }

        /// <summary>Left-hand driving: the lane is 2.5 m to the left of the direction of travel.</summary>
        public static Vector3 Lane(Vector3 node, Vector3 dir)
        {
            return node + Vector3.Cross(dir, Vector3.up) * 2.5f;
        }
    }

    /// <summary>
    /// Village traffic. Vehicles drive along the road network, choosing a new road at every crossing (left-hand
    /// driving), slow down behind anything in front of them (cars, tractors, villagers, Sheru) and break deadlocks.
    /// Vehicles far from Sheru are switched off by the Streamer; the ones nearby sense obstacles a few times a second.
    /// </summary>
    public class TrafficAI : MonoBehaviour
    {
        public Vector3[] path;
        public int idx;
        public float cruise = 0.8f;
        public float sensorOffset = 2.5f;
        public bool roam;
        public int fromNode, toNode;
        public VehicleKind kind;
        public Color tint;

        public static readonly List<TrafficAI> All = new List<TrafficAI>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Vector3 aside;
        float asideUntil;

        /// <summary>Sheru honked: pull over to the side away from him for a few seconds.</summary>
        public void MoveAside(Vector3 from)
        {
            Vector3 off = transform.position - from; off.y = 0;
            float sign = Vector3.Dot(off, transform.right) >= 0f ? 1f : -1f;
            aside = transform.right * sign * 4.5f;
            asideUntil = Time.time + 4f;
        }

        Vehicle v;
        float stoppedFor, ignoreUntil, stuckFor;
        float nextSense, jamFor;
        TrafficAI blocker;                  // the traffic vehicle directly in front of us, if that is what is blocking us
        bool senseBlocked;
        float senseFactor = 1f;

        void Start() { v = GetComponent<Vehicle>(); nextSense = Time.time + Random.value * 0.2f; }

        /// <summary>At a crossing: pick one of the roads leading on (never straight back unless it is a dead end).</summary>
        void PickNext()
        {
            RoadGraph.Build();
            int n = toNode;
            var options = RoadGraph.Adj[n];
            int pick = -1;
            for (int tries = 0; tries < 8; tries++)
            {
                int c = options[Random.Range(0, options.Count)];
                if (c != fromNode || options.Count == 1) { pick = c; break; }
            }
            if (pick < 0) pick = options[0];
            fromNode = n; toNode = pick;
            Vector3 d = (RoadGraph.Nodes[pick] - RoadGraph.Nodes[n]).normalized;
            path = new[] { RoadGraph.Lane(RoadGraph.Nodes[n], d), RoadGraph.Lane(RoadGraph.Nodes[pick], d) };
            idx = 0;
        }

        void Update()
        {
            if (v == null || path == null) return;

            var pc = GameManager.Player;

            Vector3 target = path[idx];
            if (Time.time < asideUntil) target += aside;
            Vector3 to = target - transform.position; to.y = 0;
            if (to.magnitude < 6f)
            {
                if (roam && idx >= path.Length - 1) PickNext();
                else idx = (idx + 1) % path.Length;
                target = path[idx];
                to = target - transform.position; to.y = 0;
            }

            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            float throttle = cruise * (Mathf.Abs(angle) > 40f ? 0.5f : 1f);
            if (Time.time < asideUntil) throttle *= 0.45f;

            float speed = v.Speed;
            bool blocked = false;
            if (Time.time >= ignoreUntil)
            {
                // look ahead only a few times a second (not every frame)
                if (Time.time >= nextSense)
                {
                    nextSense = Time.time + 0.1f + Random.value * 0.05f;
                    senseBlocked = false; senseFactor = 1f; blocker = null;
                    Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * sensorOffset;
                    float dist = 4f + speed * 0.8f;
                    if (Physics.BoxCast(origin, new Vector3(0.9f, 0.5f, 0.3f), transform.forward, out var hit, transform.rotation, dist, ~(1 << Layers.Minimap), QueryTriggerInteraction.Ignore))
                    {
                        senseBlocked = true;
                        senseFactor = Mathf.Clamp01((hit.distance - 1.5f) / 5f);
                        blocker = hit.collider.GetComponentInParent<TrafficAI>();
                    }
                }
                blocked = senseBlocked;
                if (blocked) throttle *= senseFactor;
            }

            stoppedFor = (blocked && speed < 0.5f) ? stoppedFor + Time.deltaTime : 0f;
            if (stoppedFor > 3.5f) { ignoreUntil = Time.time + 2.5f; stoppedFor = 0f; senseBlocked = false; }   // honk and push through

            // traffic jam: waiting for 5 seconds -> the vehicle at the head of the queue is removed (and replaced later, far away)
            if (speed < 0.5f)
            {
                if (blocked || Time.time < ignoreUntil) jamFor += Time.deltaTime;
            }
            else jamFor = 0f;
            if (jamFor > 5f)
            {
                jamFor = 0f;
                var head = this;
                for (int i = 0; i < 12 && head.blocker != null && head.blocker != head && head.blocker.gameObject.activeInHierarchy; i++) head = head.blocker;
                TrafficManager.Remove(head);
                return;
            }

            // really stuck (not blocked by a sensor hit): hop to the lane ahead
            stuckFor = (!blocked && speed < 0.3f && throttle > 0.1f) ? stuckFor + Time.deltaTime : 0f;
            if (stuckFor > 5f)
            {
                stuckFor = 0f;
                Vector3 p = path[roam ? Mathf.Max(0, idx - 1) : (idx + path.Length - 1) % path.Length];
                if (roam && idx == 0) p = RoadGraph.Nodes[fromNode];
                Vector3 look = target - p; look.y = 0;
                if (look.sqrMagnitude < 0.01f) look = transform.forward;
                v.ResetTo(new Vector3(p.x, 0.3f, p.z), Quaternion.LookRotation(look).eulerAngles.y);
            }

            // never crowd Sheru's vehicle: stop about a turning distance away whenever it is ahead of us
            if (pc != null && pc.vehicle != null && pc.vehicle != v)
            {
                Vector3 d = pc.vehicle.transform.position - transform.position; d.y = 0;
                float dd = d.magnitude;
                float keep = 13f + speed * 0.6f;
                if (dd < keep && dd > 0.01f && Vector3.Dot(transform.forward, d / dd) > 0.1f)
                    throttle *= Mathf.Clamp01((dd - 7f) / (keep - 7f));
            }

            v.aiInput = new Vector2(steer, throttle);
        }
    }

    public static class TrafficManager
    {
        struct Spec { public VehicleKind kind; public Color tint; public Spec(VehicleKind k, Color c) { kind = k; tint = c; } }
        static Transform trafficParent;
        static readonly List<KeyValuePair<float, Spec>> pending = new List<KeyValuePair<float, Spec>>();
        static TrafficRespawner respawner;

        /// <summary>Takes a jammed vehicle off the road; a new one of the same kind turns up later, well away from Sheru.</summary>
        public static void Remove(TrafficAI ai)
        {
            if (ai == null) return;
            pending.Add(new KeyValuePair<float, Spec>(Time.time + 20f, new Spec(ai.kind, ai.tint)));
            if (respawner == null) respawner = new GameObject("TrafficRespawner").AddComponent<TrafficRespawner>();
            Object.Destroy(ai.gameObject);
        }

        class TrafficRespawner : MonoBehaviour
        {
            float nextTry;
            void Update()
            {
                if (pending.Count == 0 || Time.time < nextTry || trafficParent == null) return;
                if (Time.time < pending[0].Key) return;
                nextTry = Time.time + 2f;
                var pc = GameManager.Player;
                if (pc == null) return;
                Vector3 focus = pc.vehicle != null ? pc.vehicle.transform.position : pc.transform.position;
                for (int tries = 0; tries < 40; tries++)
                {
                    int a = Random.Range(0, RoadGraph.Nodes.Length);
                    var adj = RoadGraph.Adj[a];
                    int b = adj[Random.Range(0, adj.Count)];
                    if (Vector3.Distance(RoadGraph.Nodes[a], RoadGraph.Nodes[b]) < 40f) continue;
                    float f = Random.Range(0.2f, 0.8f);
                    Vector3 mid = Vector3.Lerp(RoadGraph.Nodes[a], RoadGraph.Nodes[b], f);
                    if (Util.FlatDist(mid, focus) < 160f) continue;           // never appears in front of Sheru
                    Place(trafficParent, pending[0].Value, a, b, f);
                    pending.RemoveAt(0);
                    break;
                }
            }
        }

        public static void Spawn()
        {
            RoadGraph.Build();
            var parent = new GameObject("Traffic").transform;
            trafficParent = parent;
            Color red = new Color(0.8f, 0.12f, 0.12f), blue = new Color(0.15f, 0.35f, 0.8f), white = new Color(0.92f, 0.92f, 0.92f),
                  green = new Color(0.15f, 0.6f, 0.3f), orange = new Color(0.95f, 0.55f, 0.1f), purple = new Color(0.5f, 0.2f, 0.65f),
                  yellow = new Color(0.95f, 0.8f, 0.15f), teal = new Color(0.1f, 0.6f, 0.6f);
            var specs = new[]
            {
                new Spec(VehicleKind.CivCar, red), new Spec(VehicleKind.CivCar, orange), new Spec(VehicleKind.CivCar, teal), new Spec(VehicleKind.CivCar, white),
                new Spec(VehicleKind.CivBike, orange), new Spec(VehicleKind.CivCar, blue), new Spec(VehicleKind.CivCar, purple), new Spec(VehicleKind.CivCar, yellow),
                new Spec(VehicleKind.CivBike, green), new Spec(VehicleKind.CivTractor, white), new Spec(VehicleKind.CivCar, white), new Spec(VehicleKind.CivCar, red),
                new Spec(VehicleKind.CivBike, blue), new Spec(VehicleKind.CivTractor, white), new Spec(VehicleKind.CivCar, green), new Spec(VehicleKind.CivCar, orange),
                new Spec(VehicleKind.CivCar, blue), new Spec(VehicleKind.CivBike, purple), new Spec(VehicleKind.CivBike, orange), new Spec(VehicleKind.CivCar, teal),
                new Spec(VehicleKind.CivCar, orange), new Spec(VehicleKind.CivCar, blue), new Spec(VehicleKind.CivBike, red), new Spec(VehicleKind.CivCar, green),
                new Spec(VehicleKind.CivCar, white), new Spec(VehicleKind.CivTractor, yellow), new Spec(VehicleKind.CivCar, purple),
            };

            // every road piece, each used by at most one vehicle at the start, so they begin in different parts of the village
            var edges = new List<int[]>();
            for (int a = 0; a < RoadGraph.Nodes.Length; a++)
                foreach (int b in RoadGraph.Adj[a])
                    if (a < b && Vector3.Distance(RoadGraph.Nodes[a], RoadGraph.Nodes[b]) >= 40f) edges.Add(new[] { a, b });
            var rng = new System.Random(11);
            for (int i = edges.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = edges[i]; edges[i] = edges[j]; edges[j] = t; }

            int e = 0;
            foreach (var spec in specs)
            {
                for (int tries = 0; tries < edges.Count; tries++)
                {
                    var edge = edges[e++ % edges.Count];
                    int a = edge[0], b = edge[1];
                    if (rng.Next(2) == 0) { int t = a; a = b; b = t; }          // either direction
                    float f = 0.2f + (float)rng.NextDouble() * 0.6f;
                    Vector3 pa = RoadGraph.Nodes[a], pb = RoadGraph.Nodes[b];
                    Vector3 mid = Vector3.Lerp(pa, pb, f);
                    if (new Vector2(mid.x, mid.z).magnitude < 28f) continue;     // keep the plaza and Sheru's start clear
                    Place(parent, spec, a, b, f);
                    break;
                }
            }
        }

        static void Place(Transform parent, Spec spec, int a, int b, float f)
        {
            Vector3 pa = RoadGraph.Nodes[a], pb = RoadGraph.Nodes[b];
            Vector3 d = (pb - pa).normalized;
            Vector3 pos = Vector3.Lerp(pa, pb, f) + Vector3.Cross(d, Vector3.up) * 2.5f;
            pos.y = 0.3f;
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            var v = VehicleBuilder.SpawnTraffic(spec.kind, spec.tint, pos, yaw);
            v.transform.SetParent(parent, true);
            var ai = v.gameObject.AddComponent<TrafficAI>();
            Vector3 end = RoadGraph.Lane(pb, d);
            ai.path = new[] { end, end };
            ai.idx = 1;
            ai.roam = true; ai.fromNode = a; ai.toNode = b;
            ai.kind = spec.kind; ai.tint = spec.tint;
            ai.sensorOffset = spec.kind == VehicleKind.CivBike ? 1.6f : spec.kind == VehicleKind.CivTractor ? 2.4f : 2.5f;
            ai.cruise = spec.kind == VehicleKind.CivCar ? 0.8f : 0.9f;
            // only the vehicles around Sheru exist; once one is stolen it is left alone
            Streamer.Add(v.gameObject, 150f, 175f, () => v != null && v.aiControlled);
        }
    }
}
