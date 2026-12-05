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

            rig.root.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.05f * s, 0);
        }
    }
}
