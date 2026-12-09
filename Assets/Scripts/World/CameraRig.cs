using UnityEngine;

namespace SheruBhai
{
    /// <summary>Third-person follow camera. Drag the right side of the screen (or hold right mouse) to look around.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static float Yaw;
        public static float Pitch = 18f;
        /// <summary>Camera swings round to where Sheru is heading, so the view turns with him.</summary>
        public static bool AutoFollow = true;
        /// <summary>Shop outfit preview: the camera comes in close so Sheru fills the screen.</summary>
        public static bool PreviewMode;
        /// <summary>While driving: true = first-person (camera at the driver's seat), false = third-person.</summary>
        public static bool FirstPerson;

        public Transform followPlayer;
        float lastLookTime, moveTime;
        static float Exp3(float dt) { return Mathf.Exp(-3.5f * dt); }
        float dist = 6f;

        public void Init(Transform player)
        {
            followPlayer = player;
            AutoFollow = PlayerPrefs.GetInt("sb_autoview", 1) == 1;
            Yaw = player.eulerAngles.y;
            var cam = GetComponent<Camera>();
            cam.cullingMask &= ~(1 << Layers.Minimap);
            cam.farClipPlane = 800f;
            cam.fieldOfView = 62f;
        }

        void LateUpdate()
        {
            if (followPlayer == null) return;
            var pc = GameManager.Player;
            var veh = pc != null ? pc.vehicle : null;

            Vector2 look = GameInput.LookDelta;
            if (look.sqrMagnitude > 0.01f)
            {
                Yaw += look.x * 0.15f;
                Pitch = Mathf.Clamp(Pitch - look.y * 0.12f, -8f, 60f);
                lastLookTime = Time.unscaledTime;
            }
            bool walking = GameInput.Move.sqrMagnitude > 0.06f && !GameInput.Fire;
            moveTime = walking ? moveTime + Time.unscaledDeltaTime : 0f;
            // swing the view round to wherever Sheru is heading (any direction, including back towards the camera)
            if (veh == null && AutoFollow && pc != null && !GameManager.MenuOpen && !GameManager.IsDead
                && moveTime > 0.25f && Time.unscaledTime - lastLookTime > 0.8f)
                Yaw = Mathf.LerpAngle(Yaw, pc.transform.eulerAngles.y, 1f - Exp3(Time.deltaTime));
            if (veh != null && Time.unscaledTime - lastLookTime > 1.2f)
                Yaw = Mathf.LerpAngle(Yaw, veh.transform.eulerAngles.y, 1f - Mathf.Exp(-2f * Time.deltaTime));

            bool fpp = FirstPerson && veh != null && !PreviewMode;
            var gcam = GetComponent<Camera>();
            gcam.fieldOfView = Mathf.Lerp(gcam.fieldOfView, fpp ? 78f : 62f, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            if (veh != null && veh.def.open && pc.rig != null && pc.rig.root != null && pc.rig.root.gameObject.activeSelf == fpp)
                pc.rig.root.gameObject.SetActive(!fpp);       // hide his body so it doesn't block the view
            if (fpp)
            {
                bool heli = veh.IsHeli;
                Yaw = Mathf.LerpAngle(Yaw, veh.transform.eulerAngles.y, 1f - Mathf.Exp(-(Time.unscaledTime - lastLookTime > 0.6f ? 6f : 1f) * Time.deltaTime));
                Pitch = Mathf.Clamp(Pitch, -15f, 40f);
                float fppPitch = Pitch - 18f;
                Vector3 eye = veh.transform.position + veh.transform.up * (heli ? 1.5f : veh.def.open ? 1.45f : 1.25f)
                              + veh.transform.forward * (heli ? 1.4f : veh.def.open ? 0.1f : 0.25f);
                transform.position = eye;
                transform.rotation = Quaternion.Euler(fppPitch, Yaw, 0f);
                return;
            }
            float wantDist = PreviewMode ? 3.6f : veh != null ? (veh.def.open ? 8f : 10f) : 6f;
            float cdt = PreviewMode ? Time.unscaledDeltaTime : Time.deltaTime;   // the game is paused in the shop
            dist = Mathf.Lerp(dist, wantDist, 1f - Mathf.Exp(-(PreviewMode ? 5f : 3f) * cdt));

            // while previewing, look at his middle and a little low so he sits above the price bar
            Vector3 focus = (veh != null ? veh.transform.position : followPlayer.position) + Vector3.up * (PreviewMode ? 0.75f : veh != null ? 1.6f : 1.7f);
            Quaternion rot = Quaternion.Euler(PreviewMode ? 8f : Pitch, Yaw, 0);
            Vector3 desired = focus - rot * Vector3.forward * dist;

            // stop the camera going through walls
            Vector3 dir = desired - focus;
            float len = dir.magnitude;
            if (Physics.SphereCast(focus, 0.25f, dir / len, out var hit, len, Util.WorldMask, QueryTriggerInteraction.Ignore))
                desired = focus + dir / len * Mathf.Max(0.8f, hit.distance - 0.1f);
            desired.y = Mathf.Max(desired.y, 0.4f);

            transform.position = desired;
            transform.rotation = Quaternion.LookRotation(focus - desired);
        }
    }
}
