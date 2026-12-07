using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SheruBhai
{
    /// <summary>
    /// Swaps the primitive body of a character for an imported (e.g. Mixamo-rigged) model stored in
    /// Assets/Resources/Models/{name}.fbx. If the file is missing nothing changes (primitives stay).
    ///
    /// Animations (all optional, each is a Mixamo FBX of the SAME character/skeleton, put in Assets/Resources/Models):
    ///   {name}_Idle.fbx   standing still
    ///   {name}_Walk.fbx   walking   (falls back to the clip inside {name}.fbx)
    ///   {name}_Jog.fbx    jogging / running (used when the stick is pushed far)
    ///   {name}_Shoot.fbx  aiming / shooting while standing
    ///   {name}_Sleep.fbx  sleeping in bed
    /// </summary>
    public static class ModelLoader
    {
        /// <summary>Sheru's total height in metres (Panther/Cheetah bodyguards are ~2.0 m, Bear ~2.3 m, doors ~2.4 m). Change this one number to resize him.</summary>
        public const float SheruHeight = 2.2f;

        /// <summary>Chota Sheru (the son) uses the same model, just smaller.</summary>
        public const float ChotaHeight = 1.4f;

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
            foreach (var l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
            foreach (var cam in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(cam.gameObject);
            foreach (var al in model.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(al);
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.updateWhenOffscreen = true;

            // find hips and right hand before anything moves (bind pose)
            Transform hips = null, hand = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (hips == null && n.Contains("hips")) hips = t;
                if (hand == null && n.EndsWith("righthand")) hand = t;
            }

            // scale to the wanted height and put the feet on the ground
            float minY, maxY;
            BoneRange(model, out minY, out maxY);
            float h = Mathf.Max(0.01f, (maxY - minY) * 1.04f);
            model.transform.localScale *= targetHeight / h;
            BoneRange(model, out minY, out maxY);
            float feet = minY - 0.02f * targetHeight;
            model.transform.position += Vector3.up * (rig.root.parent.position.y - feet);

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

            // animation clips
            var idle = FindClip(modelName + "_Idle");
            var walk = FindClip(modelName + "_Walk") ?? FindClip(modelName);
            var jog = FindClip(modelName + "_Jog");
            var shoot = FindClip(modelName + "_Shoot");
            var sleep = FindClip(modelName + "_Sleep");

            var driver = model.AddComponent<ModelAnimator>();
            driver.targetHeight = targetHeight;
            driver.Init(rig, model.transform, hips, hand, idle, walk, jog, shoot, sleep);
            rig.modelAnim = driver;
            return true;
        }

        /// <summary>Longest real clip inside Resources/Models/{file} (Unity also adds a '__preview__' clip in the editor).</summary>
        static AnimationClip FindClip(string file)
        {
            AnimationClip best = null;
            foreach (var c in Resources.LoadAll<AnimationClip>("Models/" + file))
            {
                if (c.name.StartsWith("__preview")) continue;
                if (best == null || c.length > best.length) best = c;
            }
            return best;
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
            if (minY > maxY) { minY = go.transform.position.y; maxY = minY + 1.75f; }
        }
    }

    /// <summary>
    /// Blends the model's animation clips by what the character is doing (stand / walk / jog / shoot / sleep)
    /// and holds the gun in the right hand.
    /// </summary>
    public class ModelAnimator : MonoBehaviour
    {
        enum S { Idle, Walk, Jog, Shoot, Sleep }

        class Slot
        {
            public AnimationClip clip;
            public bool frozen;   // used as a still pose (idle fallback)
            public float time, weight;
            public int input = -1;
            public AnimationClipPlayable playable;
        }

        public float targetHeight = 1.75f;

        CharRig rig;
        Transform modelRoot, hips, hand, holder;
        Vector3 hipsBindLocal;
        Transform[] bones;
        Vector3[] bindScales;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        Slot[] slots = new Slot[5];
        bool hasGraph;
        ProcAnimator proc;
        bool sleepMode;
        S prev = S.Idle;
        int frames;

        /// <summary>True when a sleeping clip is available.</summary>
        public bool CanSleep { get { return slots[(int)S.Sleep] != null; } }
        /// <summary>Length of the sleep clip (0 if none).</summary>
        public float SleepClipLength { get { return CanSleep ? slots[(int)S.Sleep].clip.length : 0f; } }
        /// <summary>A long sleep clip (lie down + sleep + get up in one) plays once; a short one loops while he sleeps.</summary>
        public bool SleepIsSequence { get { return SleepClipLength > 8f; } }

        public void SetSleeping(bool on) { sleepMode = on; }

        public void Init(CharRig r, Transform root, Transform hipsBone, Transform handBone,
                         AnimationClip idle, AnimationClip walk, AnimationClip jog, AnimationClip shoot, AnimationClip sleep)
        {
            rig = r; modelRoot = root; hips = hipsBone; hand = handBone;
            if (hips != null) hipsBindLocal = modelRoot.InverseTransformPoint(hips.position);

            // remember every bone's bind scale: some Mixamo/Blender clips carry scale curves that blow the mesh up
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

            if (walk == null && idle == null) { Debug.LogWarning("ModelLoader: no animation clips found, the model stays in its bind pose."); return; }

            graph = PlayableGraph.Create("SheruModel");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "anim", anim);

            AnimationClip still = idle ?? walk;
            Make(S.Idle, still, idle == null);
            if (walk != null) Make(S.Walk, walk, false);
            if (jog != null) Make(S.Jog, jog, false);
            if (shoot != null) Make(S.Shoot, shoot, false);
            if (sleep != null) Make(S.Sleep, sleep, false);

            int count = 0;
            foreach (var s in slots) if (s != null) count++;
            mixer = AnimationMixerPlayable.Create(graph, count);
            int idx = 0;
            foreach (var s in slots)
            {
                if (s == null) continue;
                s.input = idx++;
                s.playable = AnimationClipPlayable.Create(graph, s.clip);
                s.playable.SetSpeed(0);
                graph.Connect(s.playable, 0, mixer, s.input);
                mixer.SetInputWeight(s.input, s == slots[(int)S.Idle] ? 1f : 0f);
            }
            slots[(int)S.Idle].weight = 1f;
            output.SetSourcePlayable(mixer);
            graph.Play();
            hasGraph = true;
        }

        void Make(S state, AnimationClip clip, bool frozen)
        {
            slots[(int)state] = new Slot { clip = clip, frozen = frozen };
        }

        void OnDestroy() { if (hasGraph && graph.IsValid()) graph.Destroy(); }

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
            if (h > 0.05f && Mathf.Abs(h - targetHeight) / targetHeight > 0.12f)
            {
                modelRoot.localScale *= targetHeight / h;
                frames = 0; // measure again
            }
            else
            {
                modelRoot.position += Vector3.up * (rig.root.parent.position.y - b.min.y);
                frames = -1000000; // done
            }
        }

        S Wanted(float sp, bool aiming)
        {
            if (sleepMode && slots[(int)S.Sleep] != null) return S.Sleep;
            if (aiming && sp < 0.1f && slots[(int)S.Shoot] != null) return S.Shoot;
            if (sp > 0.65f && slots[(int)S.Jog] != null) return S.Jog;
            if (sp > 0.05f && slots[(int)S.Walk] != null) return S.Walk;
            return S.Idle;
        }

        void Update()
        {
            if (frames >= 0 && ++frames == 4) Refit();
            if (!hasGraph) return;
            if (proc == null) proc = GetComponentInParent<ProcAnimator>();
            float sp = proc != null ? proc.speed : 0f;
            bool aiming = proc != null && proc.aiming;
            float dt = Time.deltaTime;

            S want = Wanted(sp, aiming);
            if (want == S.Sleep && prev != S.Sleep) slots[(int)S.Sleep].time = 0f;
            prev = want;

            float total = 0f;
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                s.weight = Mathf.MoveTowards(s.weight, i == (int)want ? 1f : 0f, dt * 4f);
                total += s.weight;
            }
            if (total < 0.001f) { slots[(int)S.Idle].weight = 1f; total = 1f; }

            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                float len = Mathf.Max(0.01f, s.clip.length);
                if (!s.frozen && (s.weight > 0.001f || i == (int)want))
                {
                    float rate = 1f;
                    if (i == (int)S.Walk) rate = Mathf.Lerp(0.8f, 1.15f, Mathf.Clamp01(sp));
                    s.time += dt * rate;
                    bool sequence = i == (int)S.Sleep && SleepIsSequence;
                    if (sequence) s.time = Mathf.Min(s.time, len - 0.02f);
                    else s.time %= len;
                }
                s.playable.SetTime(s.frozen ? 0f : s.time);
                mixer.SetInputWeight(s.input, s.weight / total);
            }
        }

        void LateUpdate()
        {
            // ignore any scale animation in the clip (keeps the bind-pose bone scales; the model root itself is not touched)
            if (bones != null)
                for (int i = 1; i < bones.Length; i++) // index 0 is the model root
                    if (bones[i] != null) bones[i].localScale = bindScales[i];

            // cancel the forward travel baked into the clip: keep the hips over the character
            if (hips != null)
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
