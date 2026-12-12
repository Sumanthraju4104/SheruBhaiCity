using UnityEngine;

namespace SheruBhai
{
    /// <summary>The round road around the plaza (cars use it), and the plaza itself: open to people, closed to vehicles.</summary>
    public static partial class World
    {
        const float PlazaRoadR = 27f, PlazaRoadW = 12f;
        const float PlazaRadius = 19.8f;      // the plaza is a disc of this radius (vehicles may not enter it)

        public static bool InPlaza(Vector3 p, float margin)
        {
            return new Vector2(p.x, p.z).magnitude < PlazaRadius - margin;
        }

        /// <summary>True on the round road (and a little beside it), so no street lamp is put there.</summary>
        public static bool OnPlazaRing(Vector3 p)
        {
            float r = new Vector2(p.x, p.z).magnitude;
            return Mathf.Abs(r - PlazaRoadR) < PlazaRoadW / 2f + 1.5f;
        }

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
            var gold = new Color(1f, 0.8f, 0.2f);
            const int roadSegs = 48, goldSegs = 72;
            float roadLen = 2f * Mathf.PI * PlazaRoadR / roadSegs + 0.3f;
            for (int i = 0; i < roadSegs; i++)
            {
                float ang = i * 360f / roadSegs;
                OnCircle(root, PlazaRoadR, ang, new Vector3(roadLen, 0.06f, PlazaRoadW), asphalt, false, 0.05f, 0.031f);
                if (i % 3 == 0) OnCircle(root, PlazaRoadR, ang, new Vector3(1.6f, 0.02f, 0.2f), yellow, false, 0.3f, 0.07f);   // dashed centre line
            }

            // a flush gold border painted on the ground round the plaza: no walls, so people walk straight in
            float goldLen = 2f * Mathf.PI * 19.9f / goldSegs + 0.2f;
            for (int i = 0; i < goldSegs; i++)
                OnCircle(root, 19.9f, i * 360f / goldSegs, new Vector3(goldLen, 0.02f, 1.2f), gold, false, 0.9f, 0.08f);
        }
    }
}
