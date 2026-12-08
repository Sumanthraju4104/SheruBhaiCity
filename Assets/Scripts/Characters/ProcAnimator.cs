using UnityEngine;

namespace SheruBhai
{
    /// <summary>Simple procedural walk / aim / sit / death animation for primitive characters.</summary>
    public class ProcAnimator : MonoBehaviour
    {
        public CharRig rig;
        public float speed;       // 0..1
        public bool aiming;
        public bool seated;
        public bool dead;
        public bool armed = true;
        public bool airborne;     // jumping / falling
        public bool swimming;     // front crawl in water
        float swimPhase;
        bool wasSwimming;
        float airBlend;

        public bool kneel;        // villagers saluting Sheru
        float kneelBlend;
        float phase;
        float deadBlend;

        void Update()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;

            if (dead)
            {
                deadBlend = Mathf.MoveTowards(deadBlend, 1f, dt * 3f);
                rig.root.localRotation = Quaternion.Euler(-88f * deadBlend, 0, 0);
                rig.root.localPosition = new Vector3(0, 0.12f * deadBlend, 0);
                return;
            }
            if (deadBlend > 0f)
            {
                deadBlend = 0f;
                rig.root.localRotation = Quaternion.identity;
                rig.root.localPosition = Vector3.zero;
            }

            if (swimming && !seated)
            {
                // front crawl: body tilted face-down, arms alternately reaching forward, legs fluttering
                wasSwimming = true;
                swimPhase += dt * (4f + Mathf.Clamp01(speed) * 5f);
                rig.root.localRotation = Quaternion.Slerp(rig.root.localRotation, Quaternion.Euler(72f, 0, 0), 1f - Mathf.Exp(-10f * dt));
                float st = Mathf.Sin(swimPhase) * 80f;
                rig.armL.localRotation = Quaternion.Euler(-100f - st, 0, 0);
                rig.armR.localRotation = Quaternion.Euler(-100f + st, 0, 0);
                float kick = Mathf.Sin(swimPhase * 2.5f) * 22f;
                rig.legL.localRotation = Quaternion.Euler(kick, 0, 0);
                rig.legR.localRotation = Quaternion.Euler(-kick, 0, 0);
                rig.root.localPosition = new Vector3(0, 0.55f, 0);
                return;
            }
            if (wasSwimming)
            {
                wasSwimming = false;
                rig.root.localRotation = Quaternion.identity;
                rig.root.localPosition = Vector3.zero;
            }

            if (seated)
            {
                rig.legL.localRotation = Quaternion.Euler(-80f, 0, 0);
                rig.legR.localRotation = Quaternion.Euler(-80f, 0, 0);
                rig.armL.localRotation = Quaternion.Euler(-60f, 0, 0);
                rig.armR.localRotation = Quaternion.Euler(-60f, 0, 0);
                rig.root.localPosition = Vector3.zero;
                return;
            }

            float s = Mathf.Clamp01(speed);
            phase += dt * (5f + s * 6f) * (s > 0.02f ? 1f : 0f);
            float swing = Mathf.Sin(phase) * 50f * s;

            rig.legL.localRotation = Quaternion.Euler(swing, 0, 0);
            rig.legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            rig.armL.localRotation = Quaternion.Euler(-swing * 0.9f, 0, 0);

            Quaternion target;
            if (aiming && armed) target = Quaternion.Euler(-90f, 0, 0);
            else if (armed) target = Quaternion.Euler(-35f + swing * 0.15f, 0, 0);
            else target = Quaternion.Euler(swing * 0.9f, 0, 0);
            rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, target, 1f - Mathf.Exp(-16f * dt));

            airBlend = Mathf.MoveTowards(airBlend, airborne ? 1f : 0f, dt * 9f);
            if (airBlend > 0.01f)
            {
                // jump pose: knees tucked, one leg forward, arms thrown up
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-70f, 0, 0), airBlend);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(20f, 0, 0), airBlend);
                rig.armL.localRotation = Quaternion.Slerp(rig.armL.localRotation, Quaternion.Euler(-150f, 0, 12f), airBlend);
                if (!aiming) rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, Quaternion.Euler(-150f, 0, -12f), airBlend);
            }

            kneelBlend = Mathf.MoveTowards(kneelBlend, kneel ? 1f : 0f, dt * 3f);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * s;
            if (kneelBlend > 0f)
            {
                // kneel on one knee, right hand raised to the forehead in a salute, head bowed
                float k = 1f - Mathf.Exp(-14f * dt);
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-95f, 0, 0), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(70f, 0, 0), k);
                rig.armL.localRotation = Quaternion.Slerp(rig.armL.localRotation, Quaternion.Euler(-20f, 0, 8f), k);
                rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, Quaternion.Euler(-150f, 0, -25f), k);
                if (rig.head != null) rig.head.localRotation = Quaternion.Euler(18f * kneelBlend, 0, 0);
                bob = Mathf.Lerp(bob, -0.43f, kneelBlend);
            }
            else if (rig.head != null) rig.head.localRotation = Quaternion.identity;
            rig.root.localPosition = new Vector3(0, bob, 0);
        }
    }
}
