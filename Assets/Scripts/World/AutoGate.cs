using UnityEngine;

namespace SheruBhai
{
    /// <summary>A solid gate leaf: closed it blocks walkers and vehicles; it swings open when Sheru comes near and closes again after he leaves.</summary>
    public class AutoGate : MonoBehaviour
    {
        Transform pivot;
        float side;
        float angle;
        bool open;
        float half, radius;   // half the opening; the trigger distance is one full gate length from the gate's centre

        /// <summary>Builds one gate leaf hinged at the post on side s (-1 or +1) of the gate opening, with its gold bars.</summary>
        public static void Make(Transform parent, Vector3 gate, float s, float halfOpening, Color leafCol, Color gold)
        {
            var pivot = new GameObject("GateLeaf").transform;
            pivot.SetParent(parent, false);
            pivot.position = gate + new Vector3(s * halfOpening, 0f, 0f);
            var g = pivot.gameObject.AddComponent<AutoGate>();
            g.pivot = pivot;
            g.side = s;
            g.half = halfOpening;
            g.radius = 2f * halfOpening;   // the gate's full length: the leaves are open before Sheru is that close
            // the closed leaf reaches from the hinge to the middle of the opening
            Prim.Box(pivot, new Vector3(-s * halfOpening / 2f, 1.8f, 0f), new Vector3(halfOpening, 3.6f, 0.18f), leafCol, true, 0.7f, 0.6f);
            for (int k = 0; k < 5; k++)
                Prim.Box(pivot, new Vector3(-s * (0.5f + k * 0.9f), 1.8f, 0.14f), new Vector3(0.08f, 3.4f, 0.1f), gold, false, 0.9f, 1f);
        }

        void Update()
        {
            if (pivot == null) return;
            var p = GameManager.Player;
            if (p != null)
            {
                Vector3 centre = pivot.position - new Vector3(side * half, 0f, 0f);
                float d = Util.FlatDist(centre, p.transform.position);
                if (d < radius) open = true;          // Sheru is one gate-length away and coming: swing open first
                else if (d > radius + 2f) open = false;   // he has gone: close again (solid)
            }
            float target = open ? -side * 90f : 0f;     // the leaves swing inside the estate
            angle = Mathf.MoveTowards(angle, target, 100f * Time.deltaTime);
            pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
