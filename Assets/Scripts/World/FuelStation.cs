using UnityEngine;

namespace SheruBhai
{
    /// <summary>The village fuel bunk: pay to fill the vehicle you are in / standing next to, or buy a fuel can to carry.</summary>
    public static partial class World
    {
        public static readonly Vector3 FuelPump = new Vector3(-236f, 0f, 0f);   // far west edge, away from the other places

        static void FuelStation()
        {
            var c = FuelPump;
            var red = new Color(0.85f, 0.12f, 0.1f);
            var white = new Color(0.95f, 0.95f, 0.95f);
            var gold = new Color(1f, 0.8f, 0.2f);
            Block(c + new Vector3(0, 0, 3f), 18f, 20f, 1f);
            Deco(c + new Vector3(0, 0.05f, 0), new Vector3(16f, 0.06f, 12f), new Color(0.38f, 0.38f, 0.4f), 0.1f);          // forecourt
            // canopy on four columns, with glowing red edge
            foreach (float x in new[] { -6.5f, 6.5f })
                foreach (float z in new[] { -3.2f, 3.2f })
                    Prim.Make(PrimitiveType.Cylinder, root, c + new Vector3(x, 2.4f, z), new Vector3(0.5f, 2.4f, 0.5f), white, true, 0.5f);
            Prim.Box(root, c + new Vector3(0, 4.95f, 0), new Vector3(15f, 0.5f, 8.4f), white, false, 0.4f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 4.95f, -4.25f), new Vector3(15.1f, 0.25f, 0.1f), red, 2.2f);
            Prim.WallText(root, "FUEL", c + new Vector3(0, 4.95f, -4.32f), 0.38f, Color.white, Vector3.back);
            // pumps
            foreach (float x in new[] { -3f, 3f })
            {
                Prim.Box(root, c + new Vector3(x, 0.9f, 2.6f), new Vector3(0.9f, 1.8f, 0.6f), red, true, 0.4f);
                Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(x, 1.45f, 2.29f), new Vector3(0.6f, 0.4f, 0.04f), new Color(0.5f, 1f, 0.6f), 1.5f);
                Deco(c + new Vector3(x + 0.55f, 0.9f, 2.6f), new Vector3(0.12f, 0.5f, 0.12f), new Color(0.1f, 0.1f, 0.1f), 0.3f);
            }
            // little shop with a fuel-can counter
            Prim.Box(root, c + new Vector3(0, 1.6f, 9f), new Vector3(9f, 3.2f, 4f), new Color(0.92f, 0.9f, 0.82f), true, 0.3f);
            Prim.Box(root, c + new Vector3(0, 3.35f, 9f), new Vector3(9.6f, 0.3f, 4.6f), red, false, 0.4f);
            Prim.Glow(PrimitiveType.Cube, root, c + new Vector3(0, 1.8f, 6.97f), new Vector3(6f, 1.3f, 0.05f), new Color(1f, 0.9f, 0.6f), 1.0f);
            Prim.Box(root, c + new Vector3(0, 0.5f, 6.5f), new Vector3(5f, 1f, 0.7f), new Color(0.4f, 0.25f, 0.12f), true, 0.4f);   // counter
            for (int i = -1; i <= 1; i++)
            {
                Prim.Box(root, c + new Vector3(i * 1.4f, 1.3f, 6.5f), new Vector3(0.7f, 0.6f, 0.4f), red, false, 0.4f);              // fuel cans on display
                Deco(c + new Vector3(i * 1.4f, 1.7f, 6.5f), new Vector3(0.25f, 0.12f, 0.15f), Color.black, 0.2f);
            }
            Prim.WallText(root, "FUEL CANS", c + new Vector3(0, 2.7f, 6.97f), 0.5f, Color.white, Vector3.back);
            // signboard facing the main road, and a pole-top glow so it is easy to find
            Prim.Board(root, c + new Vector3(-9.5f, 0f, -5.5f), Vector3.back, 3.6f, 1.2f, "FUEL STATION\nPETROL BUNK", gold, true);
            Prim.Glow(PrimitiveType.Cylinder, root, c + new Vector3(0, 12f, 0), new Vector3(0.5f, 7f, 0.5f), new Color(1f, 0.6f, 0.1f), 2f);
            PointLight(c + new Vector3(0, 4.4f, 0), new Color(1f, 0.95f, 0.85f), 14f, 2f);
            Zones.Add(new Zone { pos = c + new Vector3(0, 0, 6f), radius = 2.8f, prompt = "BUY FUEL CAN  " + Hud.Coins(GameManager.FuelCanPrice), action = GameManager.BuyFuelCan });
            Zones.Add(new Zone { pos = c, radius = 6.5f, prompt = "REFUEL VEHICLE", action = () => GameManager.RefuelVehicle(NearestFuelVehicle()) });
        }

        static Vehicle NearestFuelVehicle()
        {
            Vehicle best = null; float bd = 14f;
            foreach (var v in Vehicle.All)
            {
                if (v.aiControlled || !v.UsesFuel) continue;
                float d = Util.FlatDist(v.transform.position, FuelPump);
                if (d < bd) { bd = d; best = v; }
            }
            if (best == null) Hud.Toast("Bring your car or bike to the pumps first.");
            return best;
        }
    }
}
