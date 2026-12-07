using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SheruBhai
{
    /// <summary>
    /// Swaps the primitive body of a character for an imported (e.g. Mixamo-rigged) model stored in
    /// Assets/Resources/Models/{name}.fbx. If the file is missing nothing changes (primitives stay).
    /// The embedded animation clip in the FBX is used as the walk cycle.
    /// </summary>
    public static class ModelLoader
    {
        /// <summary>Sheru's total height in metres (doors are ~2.4 m, a normal person ~1.75 m). Change this one number to resize him.</summary>
        public const float SheruHeight = 1.75f;

        public static bool TryReplace(CharRig rig, string modelName, float targetHeight)
        {
            var prefab = Resources.Load<GameObject>("Models/" + modelName);
            if (prefab == null) return false;

            // hide the primitive body (keep the gun visible)
            foreach (var r in rig.root.GetComponentsInChildren<Renderer>(true))
                if (rig.gun == null || r.gameObject != rig.gun) r.enabled = false;

            var model = Object.Instantiate(prefab, rig.root);
            model.name = "ImportedModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            int layer = rig.root.gameObject.layer;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            // the FBX can carry a camera / lights from Blender (huge intensity = whole screen white). Remove them.
            foreach (var l in model.GetComponentsInChildren<Light>(true)) { Debug.Log("ModelLoader: removed light '" + l.name + "' intensity " + l.intensity); Object.Destroy(l.gameObject); }
            foreach (var cam in model.GetComponentsInChildren<Camera>(true)) { Debug.Log("ModelLoader: removed camera '" + cam.name + "'"); Object.Destroy(cam.gameObject); }
            foreach (var al in model.GetComponentsInChildren<AudioListener>(true)) Object.Destroy(al);
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.updateWhenOffscreen = true;

            // find hips before anything moves (bind pose)
            Transform hips = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLowerInvariant().Contains("hips")) { hips = t; break; }
            Transform hand = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLowerInvariant().EndsWith("righthand")) { hand = t; break; }

            // scale to the wanted height and put the feet on the ground
            float minY, maxY;
            BoneRange(model, out minY, out maxY);
            float h = Mathf.Max(0.01f, (maxY - minY) * 1.04f);
            Debug.Log("ModelLoader: imported model measured " + h.ToString("F3") + " m tall (from bones) before scaling to " + targetHeight + " m");
            model.transform.localScale *= targetHeight / h;
            BoneRange(model, out minY, out maxY);
            float feet = minY - 0.02f * targetHeight;
            model.transform.position += Vector3.up * (rig.root.parent.position.y - feet);
            BoneRange(model, out minY, out maxY);
            Debug.Log("ModelLoader: final bone height " + (maxY - minY).ToString("F2") + " m, feet y " + minY.ToString("F2"));

            // pick the walk clip
            AnimationClip clip = null;
            foreach (var c in Resources.LoadAll<AnimationClip>("Models/" + modelName))
            {
                if (c.name.StartsWith("__preview")) continue;
                if (clip == null || c.length > clip.length) clip = c;
            }

            // Mixamo strips textures from the FBX: put the original colour map next to it as Models/{name}_basecolor.jpg
            var tex = Resources.Load<Texture2D>("Models/" + modelName + "_basecolor");
            if (tex != null)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.materials)
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    }
            }
            else Debug.LogWarning("ModelLoader: no Resources/Models/" + modelName + "_basecolor texture found, the model will be plain white.");

            var driver = model.AddComponent<ModelAnimator>();
            driver.Init(rig, model.transform, hips, hand, clip);
            driver.targetHeight = targetHeight;
            return true;
        }

        /// <summary>Lowest and highest world Y of the skeleton bones (reliable even when mesh bounds are not).</summary>
        static void BoneRange(GameObject go, out float minY, out float maxY)
        {
            minY = float.MaxValue; maxY = float.MinValue;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var bone in smr.bones)
                {
                    if (bone == null) continue;
                    float y = bone.position.y;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            if (minY > maxY) { var b = Bounds(go); minY = b.min.y; maxY = b.max.y; }
        }

        static Bounds Bounds(GameObject go)
        {
            // measure the real vertices (Renderer.bounds of a skinned mesh is unreliable before the first render)
            bool any = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                Mesh m = null;
                if (r is SkinnedMeshRenderer smr)
                {
                    m = new Mesh();
                    smr.BakeMesh(m, true);
                }
                else if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null) m = mf.sharedMesh;
                }
                if (m == null) continue;
                var lb = m.bounds;
                var mat = r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = mat.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; }
                    else b.Encapsulate(w);
                }
                if (r is SkinnedMeshRenderer) Object.Destroy(m);
            }
            if (!any) b = new Bounds(go.transform.position, Vector3.one * 1.75f);
            return b;
        }
    }

    /// <summary>Plays the model's clip as a walk cycle (speed driven by ProcAnimator) and holds the gun in the right hand.</summary>
    public class ModelAnimator : MonoBehaviour
    {
        CharRig rig;
        Transform modelRoot, hips, hand, holder;
        Vector3 hipsBindLocal;
        PlayableGraph graph;
        AnimationClipPlayable playable;
        AnimationClip clip;
        ProcAnimator proc;
        float time;
        bool hasGraph;

        public void Init(CharRig r, Transform root, Transform hipsBone, Transform handBone, AnimationClip walk)
        {
            rig = r; modelRoot = root; hips = hipsBone; hand = handBone; clip = walk;
            if (hips != null) hipsBindLocal = modelRoot.InverseTransformPoint(hips.position);

            // remember every bone's bind scale: some Mixamo/Blender clips carry scale curves (100x) that blow the mesh up
            bones = modelRoot.GetComponentsInChildren<Transform>(true);
            bindScales = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) bindScales[i] = bones[i].localScale;

            // gun follows the right hand instead of the (hidden) primitive arm
            if (rig.gun != null && rig.muzzle != null)
            {
                holder = new GameObject("GunHolder").transform;
                holder.SetParent(rig.root, false);
                rig.gun.transform.SetParent(holder, false);
                rig.muzzle.SetParent(holder, false);
                rig.SetGun(new Color(0.2f, 0.2f, 0.2f), 0.3f);
            }

            var anim = GetComponent<Animator>();
            if (anim == null) anim = gameObject.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (clip != null)
            {
                graph = PlayableGraph.Create("SheruModel");
                graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output = AnimationPlayableOutput.Create(graph, "anim", anim);
                playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetSpeed(0);
                output.SetSourcePlayable(playable);
                graph.Play();
                hasGraph = true;
            }
            else Debug.LogWarning("ModelLoader: no animation clip found inside the FBX; the model will stay in its bind pose.");
        }

        void OnDestroy() { if (hasGraph && graph.IsValid()) graph.Destroy(); }

        public float targetHeight = 1.75f;
        int frames;
        Transform[] bones;
        Vector3[] bindScales;

        /// <summary>After the animation has run a few frames, measure the real skinned mesh and correct the size if it is off.</summary>
        void Refit()
        {
            bool any = false; Bounds b = new Bounds();
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!any) { b = s.bounds; any = true; } else b.Encapsulate(s.bounds);
            }
            if (!any) return;
            float h = b.size.y;
            Debug.Log("ModelAnimator: skinned mesh height now " + h.ToString("F2") + " m, width " + b.size.x.ToString("F2") + ", scale " + modelRoot.localScale.x.ToString("F4"));
            if (h > 0.05f && Mathf.Abs(h - targetHeight) / targetHeight > 0.12f)
            {
                modelRoot.localScale *= targetHeight / h;
                Debug.Log("ModelAnimator: corrected scale to " + modelRoot.localScale.x.ToString("F4"));
                frames = 0; // measure again
            }
            else
            {
                float groundY = rig.root.parent.position.y;
                modelRoot.position += Vector3.up * (groundY - b.min.y);
                frames = -1000000; // done
            }
        }

        // on-screen diagnostics for the first 25 seconds (so no Console is needed)
        void OnGUI()
        {
            if (Time.timeSinceLevelLoad > 300f) return;
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds b = new Bounds(); bool any = false;
            foreach (var s in smrs) { if (!any) { b = s.bounds; any = true; } else b.Encapsulate(s.bounds); }
            var cam = Camera.main;
            float camDist = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : -1f;
            string txt = "MODEL DEBUG v3\n" +
                "skinned meshes: " + smrs.Length + "  clip: " + (clip != null ? clip.name + " " + clip.length.ToString("F2") + "s" : "NONE") + "\n" +
                "model scale: " + modelRoot.localScale.x.ToString("F4") + "  lossy: " + modelRoot.lossyScale.x.ToString("F4") + "\n" +
                "mesh size (m): " + b.size.x.ToString("F2") + " x " + b.size.y.ToString("F2") + " x " + b.size.z.ToString("F2") + "\n" +
                "mesh centre y: " + b.center.y.ToString("F2") + "  camera distance: " + camDist.ToString("F2") + "\n" +
                "refit frames: " + frames + "  layer: " + gameObject.layer;
            GUI.color = Color.black;
            GUI.Label(new Rect(11, 101, 900, 160), txt);
            GUI.color = Color.yellow;
            GUI.Label(new Rect(10, 100, 900, 160), txt);
            GUI.color = Color.white;
            // test switches: click them to find what breaks the view
            float y = 190;
            if (GUI.Button(new Rect(10, y, 220, 28), "ANIMATION: " + (animOn ? "ON" : "OFF"))) { animOn = !animOn; if (hasGraph) { if (animOn) graph.Play(); else graph.Stop(); } }
            if (GUI.Button(new Rect(10, y + 32, 220, 28), "SCALE LOCK: " + (scaleLock ? "ON" : "OFF"))) scaleLock = !scaleLock;
            if (GUI.Button(new Rect(10, y + 64, 220, 28), "HIPS FIX: " + (hipsFix ? "ON" : "OFF"))) hipsFix = !hipsFix;
            if (GUI.Button(new Rect(10, y + 96, 220, 28), "SKINNED MESH: " + (meshOn ? "SHOWN" : "HIDDEN")))
            {
                meshOn = !meshOn;
                foreach (var s in smrs) s.enabled = meshOn;
            }
            if (GUI.Button(new Rect(10, y + 128, 220, 28), "GUN: " + (gunOn ? "SHOWN" : "HIDDEN")))
            {
                gunOn = !gunOn;
                if (rig.gun != null) rig.gun.SetActive(gunOn);
            }
        }
        bool animOn = true, scaleLock = true, hipsFix = true, meshOn = true, gunOn = true;

        void Update()
        {
            if (frames >= 0 && ++frames == 4) Refit();
            if (proc == null) proc = GetComponentInParent<ProcAnimator>();
            if (!hasGraph) return;
            float sp = proc != null ? proc.speed : 0f;
            if (sp > 0.05f && clip.length > 0.01f)
                time = (time + Time.deltaTime * Mathf.Lerp(0.6f, 1.15f, Mathf.Clamp01(sp))) % clip.length;
            else
                time = Mathf.MoveTowards(time, 0f, Time.deltaTime * 4f);
            playable.SetTime(time);
        }

        void LateUpdate()
        {
            // ignore any scale animation in the clip (keeps the bind-pose bone scales; the model root itself is not touched)
            if (bones != null && scaleLock)
                for (int i = 1; i < bones.Length; i++) // index 0 is the model root
                    if (bones[i] != null) bones[i].localScale = bindScales[i];

            // cancel the forward travel baked into the clip: keep the hips over the character
            if (hips != null && hipsFix)
            {
                Vector3 p = modelRoot.InverseTransformPoint(hips.position);
                p.x = hipsBindLocal.x; p.z = hipsBindLocal.z;
                hips.position = modelRoot.TransformPoint(p);
            }
            if (holder != null)
            {
                bool aim = proc != null && proc.aiming;
                Quaternion q = Quaternion.Euler(aim ? -90f : -35f, 0, 0);
                Vector3 handPos = hand != null ? rig.root.InverseTransformPoint(hand.position)
                                               : new Vector3(0.45f, 1.0f, 0.05f);
                holder.localRotation = q;
                holder.localPosition = handPos + q * new Vector3(0, 0.62f, 0);
            }
        }
    }
}
