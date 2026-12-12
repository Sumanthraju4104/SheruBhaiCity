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
            // closed cars and the tractor get the bonnet + steering wheel view (the tractor body would block the view)
            UpdateCockpit(fpp && veh != null && (!veh.def.open || veh.def.kind == VehicleKind.Tractor) && !veh.IsHeli && !veh.IsBoat ? veh : null);
            var gcam = GetComponent<Camera>();
            gcam.fieldOfView = Mathf.Lerp(gcam.fieldOfView, fpp ? 78f : 62f, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            if (veh != null && veh.def.open && pc.rig != null && pc.rig.root != null && pc.rig.root.gameObject.activeSelf == fpp)
                pc.rig.root.gameObject.SetActive(!fpp);       // hide his body so it doesn't block the view
            if (fpp)
            {
                bool heli = veh.IsHeli;
                // driving in FPP: the view is locked to where the vehicle faces (no manual screen turning)
                Yaw = veh.transform.eulerAngles.y;
                Pitch = 0f;
                float fppPitch = -4f;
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

        // ---- first person in a closed car: hide the car's own body (no tyres / big bonnet in the way) and
        //      show just a small bonnet sliver and a steering wheel, so the whole road ahead stays visible ----
        Vehicle cockpitVeh;
        readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
        Transform cockpit, wheelPivot;

        void UpdateCockpit(Vehicle v)
        {
            if (v != cockpitVeh)
            {
                foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;     // give the previous car its body back
                hiddenRenderers.Clear();
                cockpitVeh = v;
                if (v != null)
                {
                    foreach (var r in v.GetComponentsInChildren<Renderer>())
                        if (r.enabled) { hiddenRenderers.Add(r); r.enabled = false; }
                    if (cockpit == null) BuildCockpit();
                    var paint = v.body.Count > 0 && v.body[0] != null && v.body[0].sharedMaterial != null ? v.body[0].sharedMaterial.color : new Color(0.3f, 0.3f, 0.35f);
                    foreach (var r in cockpit.GetComponentsInChildren<Renderer>(true))
                        if (r.name == "Bonnet") r.material.color = paint;
                }
            }
            if (cockpit != null)
            {
                cockpit.gameObject.SetActive(v != null);
                if (v != null && wheelPivot != null)
                    wheelPivot.localRotation = Quaternion.Euler(25f, 0f, 0f) * Quaternion.Euler(0f, 0f, -v.SteerVis * 1.8f);
            }
        }

        void BuildCockpit()
        {
            var dark = new Color(0.07f, 0.07f, 0.09f);
            cockpit = new GameObject("FppCockpit").transform;
            cockpit.SetParent(transform, false);
            // small bonnet sliver at the very bottom of the view
            var bonnet = Prim.Box(cockpit, new Vector3(0, -0.8f, 1.9f), new Vector3(1.5f, 0.06f, 1.2f), Color.gray, false, 0.9f, 0.6f);
            bonnet.name = "Bonnet";
            bonnet.transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            // low dashboard edge
            Prim.Box(cockpit, new Vector3(0, -0.66f, 0.9f), new Vector3(1.9f, 0.18f, 0.35f), dark, false, 0.4f);
            // steering wheel: a ring of small blocks with a hub and spokes
            wheelPivot = new GameObject("Wheel").transform;
            wheelPivot.SetParent(cockpit, false);
            wheelPivot.localPosition = new Vector3(0, -0.34f, 0.7f);
            const float R = 0.16f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                var seg = Prim.Box(wheelPivot, new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0), new Vector3(0.07f, 0.04f, 0.04f), dark, false, 0.3f);
                seg.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
            }
            Prim.Box(wheelPivot, Vector3.zero, new Vector3(0.09f, 0.09f, 0.05f), new Color(0.75f, 0.75f, 0.8f), false, 0.9f, 1f);
            for (int i = 0; i < 3; i++)
            {
                var sp = Prim.Box(wheelPivot, Vector3.zero, new Vector3(R * 2f, 0.025f, 0.025f), dark, false, 0.3f);
                sp.transform.localRotation = Quaternion.Euler(0, 0, i * 60f + 30f);
            }
            // never block shots or the camera's own sweeps
            foreach (var c in cockpit.GetComponentsInChildren<Collider>()) Destroy(c);
            cockpit.gameObject.SetActive(false);
        }
    }
}
