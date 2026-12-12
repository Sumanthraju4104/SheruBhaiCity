using UnityEngine;

namespace SheruBhai
{
    /// <summary>A round road around the plaza for vehicles, and a low solid fence that keeps cars and people out of the plaza itself.</summary>
    public static partial class World
    {
        const float PlazaRoadR = 27f, PlazaRoadW = 12f, PlazaFenceR = 20.2f;

        /// <summary>Puts a piece on the circle of radius r, with its long side along the tangent.</summary>
        static void OnCircle(Transform parent, float r, float angleDeg, Vector3 size, Color col, bool collider, float smooth, float yPos)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Cos(a) * r, yPos, Mathf.Sin(a) * r);
            var g = Prim.Box(parent, pos, size, col, collider, smooth);
            g.transform.rotation = Quaternion.Euler(0f, -(angleDeg + 90f), 0f);
        }

        static void PlazaRing()
        {
            var asphalt = new Color(0.24f, 0.24f, 0.26f);
            var yellow = new Color(1f, 0.85f, 0.2f);
            const int roadSegs = 48, fenceSegs = 72;
            float roadLen = 2f * Mathf.PI * PlazaRoadR / roadSegs + 0.3f;
            for (int i = 0; i < roadSegs; i++)
            {
                float ang = i * 360f / roadSegs;
                OnCircle(root, PlazaRoadR, ang, new Vector3(roadLen, 0.06f, PlazaRoadW), asphalt, false, 0.05f, 0.031f);
                if (i % 3 == 0) OnCircle(root, PlazaRoadR, ang, new Vector3(1.6f, 0.02f, 0.2f), yellow, false, 0.3f, 0.07f);   // dashed centre line
            }

            // solid fence round the plaza (too high for cars to drive over, too high for Sheru to step over)
            var stone = new Color(0.84f, 0.8f, 0.7f);
            var gold = new Color(1f, 0.8f, 0.2f);
            float fenceLen = 2f * Mathf.PI * PlazaFenceR / fenceSegs + 0.2f;
            for (int i = 0; i < fenceSegs; i++)
            {
                float ang = i * 360f / fenceSegs;
                OnCircle(root, PlazaFenceR, ang, new Vector3(fenceLen, 0.9f, 0.4f), stone, true, 0.2f, 0.45f);
                OnCircle(root, PlazaFenceR, ang, new Vector3(fenceLen, 0.07f, 0.5f), gold, false, 0.9f, 0.93f);       // gold cap
            }
        }
    }
}
