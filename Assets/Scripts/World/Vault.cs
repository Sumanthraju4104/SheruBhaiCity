using UnityEngine;

namespace SheruBhai
{
    /// <summary>A swinging vault door: the interaction zone toggles it open and closed.</summary>
    public class VaultDoor : MonoBehaviour
    {
        public Transform pivot;
        public bool open;
        float angle;

        public void Toggle() { open = !open; }

        void Update()
        {
            if (pivot == null) return;
            float target = open ? -100f : 0f;
            angle = Mathf.MoveTowards(angle, target, 110f * Time.deltaTime);
            pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }

    public static partial class World
    {
        /// <summary>Sheru's gold vault in the estate's west garden: a walled room with a door, full of gold and money.</summary>
        static void Vault()
        {
            Vector3 V = new Vector3(48f, 0f, -46f);
            const float half = 3.5f, H = 4f, t = 0.5f;
            var white = new Color(0.97f, 0.96f, 0.92f);
            var gold = new Color(1f, 0.8f, 0.2f);
            var money = new Color(0.25f, 0.6f, 0.3f);
            var floor = new Color(0.55f, 0.5f, 0.45f);

            // floor and walls (the east wall has a doorway)
            Prim.Box(root, V + new Vector3(0, 0.05f, 0), new Vector3(2 * half, 0.1f, 2 * half), floor, true, 0.5f);
            Prim.Box(root, V + new Vector3(0, H / 2f, -half), new Vector3(2 * half + t, H, t), white, true, 0.3f);      // south
            Prim.Box(root, V + new Vector3(0, H / 2f, half), new Vector3(2 * half + t, H, t), white, true, 0.3f);       // north
            Prim.Box(root, V + new Vector3(-half, H / 2f, 0), new Vector3(t, H, 2 * half), white, true, 0.3f);          // west
            Prim.Box(root, V + new Vector3(half, H / 2f, -2.35f), new Vector3(t, H, 2.3f), white, true, 0.3f);    // east wall, south of the doorway (z -3.5..-1.2)
            Prim.Box(root, V + new Vector3(half, H / 2f, 2.35f), new Vector3(t, H, 2.3f), white, true, 0.3f);     // east wall, north of the doorway (z 1.2..3.5)
            Prim.Box(root, V + new Vector3(half, 3.5f, 0), new Vector3(t, 1f, 2.4f), white, true, 0.3f);                // lintel over the doorway (y 3..4)
            Prim.Box(root, V + new Vector3(0, H + 0.2f, 0), new Vector3(2 * half + 0.6f, 0.4f, 2 * half + 0.6f), gold, true, 0.5f);   // roof trim
            Prim.WallText(root, "SHERU'S GOLD VAULT", V + new Vector3(half + 0.1f, 3.9f, 0), 0.45f, gold, Vector3.right);

            // the door: hinged on the north side of the doorway, opens outward
            var doorGo = new GameObject("VaultDoor");
            doorGo.transform.SetParent(root, false);
            doorGo.transform.position = V + new Vector3(half, 0f, 1.2f);
            var door = doorGo.AddComponent<VaultDoor>();
            var pivot = new GameObject("Hinge").transform;
            pivot.SetParent(doorGo.transform, false);
            door.pivot = pivot;
            var panel = Prim.Box(pivot, new Vector3(0, 1.5f, -1.15f), new Vector3(0.14f, 3.0f, 2.3f), new Color(0.5f, 0.32f, 0.15f), true, 0.5f, 0.5f);
            Prim.Box(pivot, new Vector3(0.1f, 1.5f, -1.15f), new Vector3(0.05f, 0.8f, 0.4f), gold, false, 0.9f, 1f);   // gold handle

            // the treasure
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                {
                    float x = -2.8f + i * 1.4f, z = -2.8f + j * 1.4f;
                    if (i == 2 && j == 2) continue;      // leave a little path to the middle
                    float s = 0.8f + ((i * 7 + j * 3) % 4) * 0.12f;
                    Prim.Make(PrimitiveType.Sphere, root, V + new Vector3(x, 0.2f, z), new Vector3(s, 0.45f, s), gold, false, 0.9f, 1f);
                    Prim.Make(PrimitiveType.Sphere, root, V + new Vector3(x + 0.3f, 0.12f, z - 0.2f), new Vector3(0.5f, 0.3f, 0.5f), gold, false, 0.9f, 1f);
                    Prim.Make(PrimitiveType.Cylinder, root, V + new Vector3(x - 0.25f, 0.06f, z + 0.3f), new Vector3(0.45f, 0.05f, 0.45f), new Color(1f, 0.9f, 0.45f), false, 0.9f, 1f);
                }
            // gold bar stacks against the walls
            foreach (float sz in new[] { -2.8f, -1.6f, 1.6f, 2.8f })
                for (int k = 0; k < 4; k++)
                    Prim.Box(root, V + new Vector3(-2.9f, 0.2f + k * 0.22f, sz), new Vector3(0.9f, 0.2f, 0.5f), gold, false, 0.9f, 1f);
            // money: stacks of bundles on the floor and on the north wall
            foreach (float mx in new[] { -2.6f, 2.6f })
                for (int k = 0; k < 8; k++)
                    Prim.Box(root, V + new Vector3(mx, 0.12f + k * 0.12f, -0.5f), new Vector3(0.8f, 0.1f, 0.4f), money, false, 0.3f);
            for (int k = 0; k < 6; k++)
                Prim.Box(root, V + new Vector3(-1.2f + k * 0.5f, 0.6f, half - 0.4f), new Vector3(0.45f, 0.1f, 0.25f), money, false, 0.3f);
            PointLight(V + new Vector3(0, 3.2f, 0), new Color(1f, 0.9f, 0.6f), 12f, 2f);
            PointLight(V + new Vector3(0, 3.2f, 2.5f), new Color(1f, 0.9f, 0.6f), 8f, 1.5f);

            // the interaction zone just outside the doorway
            Zones.Add(new Zone { pos = V + new Vector3(half + 2.2f, 0, 0), radius = 3f, prompt = "OPEN / CLOSE VAULT DOOR", action = () => door.Toggle() });
        }
    }
}
