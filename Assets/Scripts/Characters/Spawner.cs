using UnityEngine;

namespace SheruBhai
{
    /// <summary>Creates fully-equipped character GameObjects (body, physics, health, animator, shooter, minimap blip).</summary>
    public static class Spawner
    {
        public static GameObject Create(CharType type, Vector3 pos, Team team, float hp, WeaponDef weapon, out CharRig rig)
        {
            var go = new GameObject(type.ToString());
            go.transform.position = pos;

            // physics body sized to the visual scale of the model
            float sc = type == CharType.ChotaSheru ? 0.62f : type == CharType.Bear ? 1.07f : type == CharType.HyenaBoss ? 1.2f : type == CharType.Sheru ? 1.2f : type == CharType.Bull ? 1.12f : type == CharType.Panther ? 0.92f : type == CharType.Cheetah ? 0.89f : 1f;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.95f * sc;
            cc.radius = 0.34f * sc;
            cc.center = new Vector3(0, 0.98f * sc, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;

            rig = CharacterBuilder.Build(type, go.transform);

            var health = go.AddComponent<Health>();
            health.Init(team, hp);

            var anim = go.AddComponent<ProcAnimator>();
            anim.rig = rig;

            var shooter = go.AddComponent<Shooter>();
            shooter.team = team;
            shooter.rig = rig;
            if (weapon != null) shooter.SetWeapon(weapon);
            else anim.armed = false;

            Util.SetLayer(go, Layers.Characters);

            Color blip = team == Team.Hyena ? new Color(1f, 0.15f, 0.15f) : type == CharType.Sheru ? new Color(1f, 0.9f, 0.1f) : new Color(0.2f, 0.9f, 1f);
            Blip.Add(go.transform, blip, type == CharType.Sheru ? 7f : 5f);
            return go;
        }

        /// <summary>Unarmed animal-faced villager (Team.Neutral).</summary>
        public static GameObject CreateCivilian(Species sp, Vector3 pos, Color shirt, Color pants, bool female, bool turban, Color turbanCol, out CharRig rig)
        {
            var go = new GameObject("Villager");
            go.transform.position = pos;
            float sc = CivilianBuilder.Scale(sp);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.95f * sc;
            cc.radius = 0.34f * sc;
            cc.center = new Vector3(0, 0.98f * sc, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;

            rig = CivilianBuilder.Build(sp, go.transform, shirt, pants, female, turban, turbanCol);

            var health = go.AddComponent<Health>();
            health.Init(Team.Neutral, 40f);

            var anim = go.AddComponent<ProcAnimator>();
            anim.rig = rig;
            anim.armed = false;

            Util.SetLayer(go, Layers.Characters);
            return go;
        }
    }
}
