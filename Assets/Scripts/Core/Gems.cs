using UnityEngine;

namespace SheruBhai
{
    /// <summary>Cut-diamond shaped mesh (crown, girdle, pavilion) with a glowing glossy material.</summary>
    public static class Gems
    {
        static Mesh mesh;

        public static Mesh DiamondMesh()
        {
            if (mesh != null) return mesh;
            const int N = 8;
            Vector3[] table = new Vector3[N], girdle = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                table[i] = new Vector3(Mathf.Cos(a) * 0.28f, 0.22f, Mathf.Sin(a) * 0.28f);
                girdle[i] = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            }
            var top = new Vector3(0, 0.22f, 0);
            var culet = new Vector3(0, -0.5f, 0);

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                // flat shaded: unique vertices per face, wound so the face points away from the centre
                var n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, (a + b + c) / 3f) < 0) { var t = b; b = c; c = t; }
                int s = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            }
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                Tri(top, table[i], table[j]);                 // table
                Tri(table[i], table[j], girdle[j]);           // crown
                Tri(table[i], girdle[j], girdle[i]);
                Tri(girdle[i], girdle[j], culet);             // pavilion
            }
            mesh = new Mesh { name = "Diamond" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A shiny diamond of the given size (about 1 unit wide at size 1).</summary>
        public static GameObject Diamond(Transform parent, Vector3 pos, float size, Color tint, bool spin = false)
        {
            var g = new GameObject("Diamond");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = Vector3.one * size;
            g.AddComponent<MeshFilter>().sharedMesh = DiamondMesh();
            g.AddComponent<MeshRenderer>().sharedMaterial = Mat.Glow(tint, 1.1f, 1f, 0.3f);
            if (spin) g.AddComponent<GemSpin>();
            return g;
        }
    }

    public static class GemCluster
    {
        /// <summary>Many diamonds merged into ONE mesh (one draw call): used to cover a whole car in gems.</summary>
        public static GameObject Make(Transform parent, System.Collections.Generic.List<Vector4> gems, Color tint)
        {
            var dm = Gems.DiamondMesh();
            var ci = new CombineInstance[gems.Count];
            for (int i = 0; i < gems.Count; i++)
            {
                var g = gems[i];
                ci[i].mesh = dm;
                ci[i].transform = Matrix4x4.TRS(new Vector3(g.x, g.y, g.z), Quaternion.Euler(0, (i * 37) % 90, 0), Vector3.one * g.w);
            }
            var mesh = new Mesh { name = "DiamondCluster" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(ci, true, true);
            var go = new GameObject("Diamonds");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Glow(tint, 1.1f, 1f, 0.3f);
            return go;
        }
    }

    /// <summary>Slowly turns and bobs a gem.</summary>
    public class GemSpin : MonoBehaviour
    {
        float speed, bob, phase, baseY;
        void Start()
        {
            speed = Random.Range(35f, 80f);
            bob = Random.Range(0.05f, 0.15f);
            phase = Random.value * 6f;
            baseY = transform.localPosition.y;
        }
        void Update()
        {
            transform.Rotate(0, speed * Time.deltaTime, 0, Space.Self);
            var p = transform.localPosition;
            p.y = baseY + Mathf.Sin(Time.time * 1.5f + phase) * bob;
            transform.localPosition = p;
        }
    }
}
