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
            const int roadSegs = 48;
            // the asphalt is ONE smooth ring mesh (no joints, so no stretched or cracked pieces)
            Annulus(PlazaRoadR - PlazaRoadW / 2f, PlazaRoadR + PlazaRoadW / 2f, 0.061f, asphalt, 128, 0.05f);
            for (int i = 0; i < roadSegs; i++)
            {
                float ang = i * 360f / roadSegs;
                if (i % 3 == 0) OnCircle(root, PlazaRoadR, ang, new Vector3(1.6f, 0.02f, 0.2f), yellow, false, 0.3f, 0.07f);   // dashed centre line
            }
            PlazaZebras();

            // a flush gold border painted on the ground round the plaza: no walls, so people walk straight in
            Annulus(19.3f, 20.5f, 0.09f, gold, 128, 0.9f);
        }

        /// <summary>A flat ring mesh centred on the plaza, so the curve is one clean shape.</summary>
        static void Annulus(float rIn, float rOut, float y, Color col, int segs, float smooth)
        {
            var verts = new Vector3[(segs + 1) * 2];
            var norms = new Vector3[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0f, s * rOut);
                norms[i * 2] = norms[i * 2 + 1] = Vector3.up;
            }
            int k = 0;
            for (int i = 0; i < segs; i++)
            {
                int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                tris[k++] = a0; tris[k++] = b0; tris[k++] = a1;
                tris[k++] = a1; tris[k++] = b0; tris[k++] = b1;
            }
            var mesh = new Mesh { name = "PlazaRingMesh", vertices = verts, normals = norms, triangles = tris };
            var go = new GameObject("PlazaRingMesh");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Get(col, smooth);
        }

        /// <summary>Zebra crossings where the pavements meet the round road (8 points, one per pavement end).</summary>
        static void PlazaZebras()
        {
            var white = new Color(0.95f, 0.95f, 0.95f);
            // pavements are 7.2 from the axes, so they reach the ring at this angle from each axis
            float ang0 = Mathf.Atan2(7.2f, Mathf.Sqrt(PlazaRoadR * PlazaRoadR - 7.2f * 7.2f)) * Mathf.Rad2Deg;
            for (int q = 0; q < 4; q++)
                foreach (float a in new[] { ang0, 90f - ang0 })
                {
                    float angle = q * 90f + a;
                    for (float rr = PlazaRoadR - PlazaRoadW / 2f + 0.6f; rr < PlazaRoadR + PlazaRoadW / 2f - 0.5f; rr += 1.2f)
                        OnCircle(root, rr, angle, new Vector3(4.0f, 0.02f, 0.6f), white, false, 0.3f, 0.07f);
                }
        }
    }
}
