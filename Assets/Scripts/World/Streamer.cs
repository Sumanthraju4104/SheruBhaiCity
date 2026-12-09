using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// Keeps the village alive only around Sheru: villagers and village traffic that are far away are switched
    /// off completely (no drawing, no AI, no physics) and come back when he gets near again.
    /// </summary>
    public class Streamer : MonoBehaviour
    {
        class Item { public GameObject go; public float showR, hideR; public Func<bool> managed; }

        static Streamer I;
        readonly List<Item> items = new List<Item>();
        float next;

        /// <summary>Manage this object: off beyond hideR metres from Sheru, back on inside showR. managed() = false hands it back for good.</summary>
        public static void Add(GameObject go, float showR, float hideR, Func<bool> managed = null)
        {
            if (I == null) I = new GameObject("Streamer").AddComponent<Streamer>();
            I.items.Add(new Item { go = go, showR = showR, hideR = hideR, managed = managed });
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.4f;
            var pc = GameManager.Player;
            if (pc == null) return;
            Vector3 focus = pc.vehicle != null ? pc.vehicle.transform.position : pc.transform.position;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                if (it.go == null) { items.RemoveAt(i); continue; }
                if (it.managed != null && !it.managed())
                {
                    if (!it.go.activeSelf) it.go.SetActive(true);
                    items.RemoveAt(i);
                    continue;
                }
                float d = Util.FlatDist(it.go.transform.position, focus);
                bool on = it.go.activeSelf;
                if (on && d > it.hideR) it.go.SetActive(false);
                else if (!on && d < it.showR) it.go.SetActive(true);
            }
        }
    }
}
