using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// When Sheru gets into a vehicle, Chota Sheru and the bodyguards climb in with him. If the vehicle
    /// does not have enough seats, the rest follow in a second (third...) vehicle of the same type.
    /// </summary>
    public static class Convoy
    {
        static readonly List<CompanionAI> boarded = new List<CompanionAI>();
        static readonly List<Vehicle> escorts = new List<Vehicle>();

        public static void OnPlayerEnter(Vehicle v)
        {
            Clear(v);
            var crew = new List<CompanionAI>();
            foreach (var c in CompanionAI.All) if (!c.health.IsDead) crew.Add(c);
            crew.Sort((a, b) => (a.fights ? 1 : 0).CompareTo(b.fights ? 1 : 0));   // Chota Sheru sits with his father first

            var seats = VehicleBuilder.PassengerSeats(v.def);
            int i = 0;
            for (; i < crew.Count && i < seats.Length; i++)
            {
                crew[i].Board(v, seats[i], v.def.open);
                boarded.Add(crew[i]);
            }

            int slot = 0;
            while (i < crew.Count && !VehicleDefs.IsSpecial(v.def.kind))   // no escort cars for boats and helicopters
            {
                var ev = SpawnEscort(v, slot);
                var es = VehicleBuilder.PassengerSeats(ev.def);
                // first rider drives, the rest take the passenger seats
                crew[i].Board(ev, ev.def.seat, ev.def.open); boarded.Add(crew[i]); i++;
                for (int k = 0; k < es.Length && i < crew.Count; k++, i++)
                {
                    crew[i].Board(ev, es[k], ev.def.open);
                    boarded.Add(crew[i]);
                }
                slot++;
            }
        }

        public static void OnPlayerExit(Vehicle v)
        {
            Clear(v);
        }

        static void Clear(Vehicle v)
        {
            int n = 0;
            foreach (var c in boarded)
            {
                if (c == null) continue;
                Vector3 side = v != null ? v.transform.right : Vector3.right;
                Vector3 back = v != null ? -v.transform.forward : Vector3.back;
                Vector3 basePos = v != null ? v.transform.position : c.transform.position;
                Vector3 pos = basePos + side * (2.8f + (n % 2) * 1.2f) + back * (n * 0.8f);
                var p = GameManager.Player;
                if (p != null) pos = p.transform.position + Quaternion.Euler(0, 60f * (n + 1), 0) * Vector3.forward * 2.5f;
                c.Leave(pos);
                n++;
            }
            boarded.Clear();
            foreach (var e in escorts) if (e != null) Object.Destroy(e.gameObject);
            escorts.Clear();
        }

        static Vehicle SpawnEscort(Vehicle leader, int slot)
        {
            Vector3 back = -leader.transform.forward;
            Vector3 pos = leader.transform.position + back * (15f + slot * 8f) + leader.transform.right * (slot % 2 == 0 ? 1.5f : -1.5f);
            pos.x = Mathf.Clamp(pos.x, -World.Bound + 4f, World.Bound - 4f);
            pos.z = Mathf.Clamp(pos.z, -World.Bound + 4f, World.Bound - 4f);
            pos.y = 0.3f;
            var ev = VehicleBuilder.Spawn(leader.def, pos, leader.transform.eulerAngles.y);
            ev.aiControlled = true;
            var ai = ev.gameObject.AddComponent<ConvoyAI>();
            ai.leader = leader; ai.slot = slot;
            escorts.Add(ev);
            return ev;
        }
    }

    /// <summary>Escort vehicle: follows the leader at a fixed gap behind it.</summary>
    public class ConvoyAI : MonoBehaviour
    {
        public Vehicle leader;
        public int slot;
        Vehicle me;
        float stuck;

        void Start() { me = GetComponent<Vehicle>(); }

        void Update()
        {
            if (me == null || leader == null) return;
            Vector3 target = leader.transform.position - leader.transform.forward * (15f + slot * 8f);
            Vector3 to = target - transform.position; to.y = 0;
            float d = to.magnitude;

            if (d > 55f) { Reset(); return; }

            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            if (d < 3f) angle = Vector3.SignedAngle(transform.forward, leader.transform.forward, Vector3.up);
            float steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            float throttle = Mathf.Clamp01((d - 3f) / 8f);
            if (Mathf.Abs(angle) > 100f && d > 3f) throttle *= 0.4f;
            me.aiInput = new Vector2(steer, throttle);

            float speed = me.Speed;
            stuck = (speed < 0.3f && d > 10f) ? stuck + Time.deltaTime : 0f;
            if (stuck > 3.5f) { stuck = 0f; Reset(); }
        }

        void Reset()
        {
            Vector3 p = leader.transform.position - leader.transform.forward * (15f + slot * 8f);
            p.x = Mathf.Clamp(p.x, -World.Bound + 4f, World.Bound - 4f);
            p.z = Mathf.Clamp(p.z, -World.Bound + 4f, World.Bound - 4f);
            me.ResetTo(new Vector3(p.x, 0.3f, p.z), leader.transform.eulerAngles.y);
        }
    }
}
