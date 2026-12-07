using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SheruBhai
{
    /// <summary>Top-down orthographic camera rendered into a RenderTexture shown in the HUD. Blips live on the Minimap layer.</summary>
    public class Minimap : MonoBehaviour
    {
        public RenderTexture texture;
        Camera cam;
        Transform target;
        RenderTexture bigTexture;
        bool big;

        public RenderTexture BigTexture
        {
            get
            {
                if (bigTexture == null) bigTexture = new RenderTexture(1024, 1024, 16);
                return bigTexture;
            }
        }

        /// <summary>Full-screen map: whole village, north up. Normal mode: small map that rotates with the camera.</summary>
        public void SetBig(bool on)
        {
            big = on;
            cam.targetTexture = on ? BigTexture : texture;
            cam.orthographicSize = on ? 275f : 45f;
        }

        public static Minimap Create(Transform target)
        {
            var go = new GameObject("MinimapCamera");
            var m = go.AddComponent<Minimap>();
            m.target = target;
            m.texture = new RenderTexture(256, 256, 16);
            m.cam = go.AddComponent<Camera>();
            m.cam.orthographic = true;
            m.cam.orthographicSize = 45f;
            m.cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            m.cam.targetTexture = m.texture;
            m.cam.clearFlags = CameraClearFlags.SolidColor;
            m.cam.backgroundColor = new Color(0.1f, 0.2f, 0.1f);
            m.cam.farClipPlane = 120f;
            m.cam.depth = -10;
            m.cam.allowHDR = false;
            m.cam.allowMSAA = false;
            var data = m.cam.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            return m;
        }

        void LateUpdate()
        {
            if (target == null) return;
            if (big)
            {
                transform.position = new Vector3(0, 70f, 0);
                transform.rotation = Quaternion.Euler(90, 0, 0);
                return;
            }
            Vector3 p = target.position;
            transform.position = new Vector3(p.x, 70f, p.z);
            transform.rotation = Quaternion.Euler(90, CameraRig.Yaw, 0); // rotates with the camera, forward is up
        }
    }
}
