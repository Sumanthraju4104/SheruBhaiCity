using UnityEngine;

namespace SheruBhai
{
    /// <summary>
    /// A text label that is only drawn while the camera is on its reading side (so it is never seen mirrored, and
    /// never shows through a wall from behind) and while it is reasonably close.
    /// </summary>
    public class LabelFace : MonoBehaviour
    {
        public float maxDist = 90f;
        MeshRenderer mr;
        float next;

        void Awake() { mr = GetComponent<MeshRenderer>(); next = Random.value * 0.2f; }

        void Update()
        {
            if (mr == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.15f;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 to = cam.transform.position - transform.position;
            bool show = to.sqrMagnitude < maxDist * maxDist && Vector3.Dot(-transform.forward, to) > 0f;
            if (mr.enabled != show) mr.enabled = show;
        }
    }
}
