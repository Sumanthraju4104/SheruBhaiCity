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
        public const float SheruHeight = 2.5f;

        /// <summary>Chota Sheru (the son) uses the same model, just smaller.</summary>
        public const float ChotaHeight = 1.4f;

        /// <param name="fullAnims">false = only walking (Chota Sheru); true = idle, jog, shoot and sleep too (Sheru).</param>
        public static bool TryReplace(CharRig rig, string modelName, float targetHeight, bool fullAnims = true)
        {
            var prefab = Resources.Load<GameObject>("Models/" + modelName);
            if (prefab == null) return false;

            // hide the primitive body (keep the gun visible)
            foreach (var r in rig.root.GetComponentsInChildren<Renderer>(true))
                if (rig.gun == null || !r.transform.IsChildOf(rig.gun.transform)) r.enabled = false;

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
            Transform hips = null, hand = null, headBone = null, chestBone = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (headBone == null && n.EndsWith("head")) headBone = t;
                if (n.EndsWith("spine2")) chestBone = t;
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

            // bling: gold chain and gold sunglasses (Sheru only), fixed to the skeleton so they follow every animation
            if (fullAnims) AddBling(rig.root, model.transform, headBone, chestBone, targetHeight, rig.root.parent.position.y);

            // Mixamo strips textures from the FBX: put the original colour map next to it as Models/{name}_basecolor.jpg
            var tex = Resources.Load<Texture2D>("Models/" + modelName + "_basecolor");
            var mats = new System.Collections.Generic.List<Material>();
            if (tex != null)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.materials)
                    {
                        mats.Add(m);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    }
            }

            // animation clips
            var idle = fullAnims ? FindClip(modelName + "_Idle") : null;
            var walk = FindClip(modelName + "_Walk") ?? FindClip(modelName);
            var jog = fullAnims ? FindClip(modelName + "_Jog") : null;
            var shoot = fullAnims ? FindClip(modelName + "_Shoot") : null;
            var sleep = fullAnims ? FindClip(modelName + "_Sleep") : null;

            var driver = model.AddComponent<ModelAnimator>();
            driver.targetHeight = targetHeight;
            driver.SetTintTargets(tex, mats);
            if (tex == null)
            {
                // no colour map available: paint the model procedurally (fur, mane, face, suit, trousers, shoes)
                var paint = model.AddComponent<ProceduralPaint>();
                paint.Build(model.transform, targetHeight);
                paint.SetOutfit(rig.lastJacket, rig.lastPants, rig.lastAccent, rig.lastStyle);
                driver.paint = paint;
            }
            driver.Init(rig, model.transform, hips, hand, idle, walk, jog, shoot, sleep);
            rig.modelAnim = driver;
            return true;
        }

        // Positions below are percent of body height measured from Sheru.fbx (eyes y~91, chest front z~5). Tune here if needed.
        static void AddBling(Transform rootT, Transform model, Transform head, Transform chest, float T, float groundY)
        {
            if (head == null)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    if (t.name.ToLowerInvariant().Contains("head") && !t.name.ToLowerInvariant().Contains("top") && !t.name.ToLowerInvariant().Contains("end")) { head = t; break; }
            }
            if (head == null) { Debug.LogWarning("AddBling: no head bone found, no glasses/chain added"); return; }
            Debug.Log("AddBling: head bone = " + head.name + ", chest bone = " + (chest != null ? chest.name : "none"));
            if (chest == null) chest = head.parent != null ? head.parent : head;
            Vector3 org = model.position;
            Vector3 fw = rootT.forward, rt = rootT.right;
            float u = T / 100f;
            int layer = rootT.gameObject.layer;
            Color gold = new Color(1f, 0.78f, 0.2f);
            var goldMat = Mat.Get(gold, 0.92f, 1f);
            var lensMat = Mat.Get(new Color(0.95f, 0.62f, 0.12f), 0.98f, 0.95f);

            System.Func<float, float, float, Vector3> W = (x, y, z) => org + rt * (x * u) + fw * (z * u) + new Vector3(0f, groundY - org.y + y * u, 0f);

            System.Action<PrimitiveType, Vector3, Vector3, Quaternion, Material, Transform, string> Part = (type, pos, size, rot, mat, bone, nm) =>
            {
                var g = GameObject.CreatePrimitive(type);
                g.name = nm;
                var c = g.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
                g.GetComponent<Renderer>().sharedMaterial = mat;
                g.transform.position = pos;
                g.transform.rotation = rot;
                g.transform.localScale = size * u;
                g.layer = layer;
                g.transform.SetParent(bone, true);
            };

            // ---- gold chain: a U of links on the chest with a big pendant ----
            const int links = 19;
            for (int i = 0; i < links; i++)
            {
                float t = (i / (float)(links - 1)) * 2f - 1f;        // -1..1
                float x = -0.4f + 7.4f * t;
                float y = 69.5f + 9.5f * t * t;
                float surf = y > 77f ? 3.5f : (y > 74f ? 4.6f : (y > 70f ? 5.4f : 5.8f));
                Part(PrimitiveType.Sphere, W(x, y, surf + 0.7f), new Vector3(1.5f, 1.5f, 1.2f), rootT.rotation, goldMat, chest, "ChainLink");
            }
            Part(PrimitiveType.Cube, W(-0.4f, 68.2f, 6.4f), new Vector3(2.8f, 2.8f, 0.9f), rootT.rotation * Quaternion.Euler(0, 0, 45), goldMat, chest, "ChainPendant");
            Part(PrimitiveType.Sphere, W(-0.4f, 68.2f, 6.9f), new Vector3(0.9f, 0.9f, 0.6f), rootT.rotation, lensMat, chest, "ChainGem");

            // ---- sunglasses ----
            float ey = 91.2f, front = 6.6f;
            foreach (float sd in new[] { -1f, 1f })
            {
                float ex = -0.4f + sd * 3.5f;
                Part(PrimitiveType.Sphere, W(ex, ey, front), new Vector3(5.4f, 3.9f, 1.0f), rootT.rotation, lensMat, head, "Lens");
                // frame rim
                Part(PrimitiveType.Cube, W(ex, ey + 1.85f, front - 0.05f), new Vector3(5.4f, 0.4f, 0.8f), rootT.rotation, goldMat, head, "RimTop");
                Part(PrimitiveType.Cube, W(ex, ey - 1.85f, front - 0.05f), new Vector3(5.0f, 0.3f, 0.8f), rootT.rotation, goldMat, head, "RimBottom");
                Part(PrimitiveType.Cube, W(ex + sd * 2.65f, ey, front - 0.1f), new Vector3(0.35f, 3.6f, 0.8f), rootT.rotation, goldMat, head, "RimSide");
                // temple arm back to the ear
                Part(PrimitiveType.Cube, W(-0.4f + sd * 8.0f, ey + 0.8f, front - 3.2f), new Vector3(0.4f, 0.5f, 6.4f), rootT.rotation * Quaternion.Euler(0, sd * 18f, 0), goldMat, head, "Temple");
            }
            Part(PrimitiveType.Cube, W(-0.4f, ey + 0.6f, front), new Vector3(2.2f, 0.45f, 0.8f), rootT.rotation, goldMat, head, "Bridge");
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
        // 0 = awake, 1 = lying down (clip plays forward), 2 = asleep (holds the last pose), 3 = getting up (clip plays backwards)
        int sleepPhase;

        /// <summary>
        /// true: play the sleep clip forward once (lie down) and hold the last pose.
        /// false: play it backwards (get up); afterwards he returns to normal animations.
        /// </summary>
        // ---- suit recolouring: the white suit pixels of the colour map are multiplied by the outfit colour ----
        Texture2D baseTex;
        System.Collections.Generic.List<Material> tintMats;
        Color32[] basePixels;
        readonly System.Collections.Generic.Dictionary<string, Texture2D> tintCache = new System.Collections.Generic.Dictionary<string, Texture2D>();
        Color pendingSuit = Color.white;
        bool hasPendingSuit;

        public void SetTintTargets(Texture2D tex, System.Collections.Generic.List<Material> mats)
        {
            baseTex = tex; tintMats = mats;
            if (hasPendingSuit) SetSuitColor(pendingSuit);
        }

        /// <summary>Recolours the white suit (not the fur, face or hands). Needs the colour map to be readable (set by the editor tool).</summary>
        public void SetSuitColor(Color c)
        {
            pendingSuit = c; hasPendingSuit = true;
            if (baseTex == null || tintMats == null) return;
            Texture2D use = baseTex;
            bool isWhite = c.r > 0.93f && c.g > 0.93f && c.b > 0.93f;
            if (!isWhite)
            {
                string key = ColorUtility.ToHtmlStringRGB(c);
                if (!tintCache.TryGetValue(key, out use) || use == null)
                {
                    try
                    {
                        if (basePixels == null) basePixels = baseTex.GetPixels32();
                        var dst = new Color32[basePixels.Length];
                        for (int i = 0; i < dst.Length; i++)
                        {
                            Color32 p = basePixels[i];
                            int mx = Mathf.Max(p.r, Mathf.Max(p.g, p.b)), mn = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                            float v = mx / 255f, s = mx == 0 ? 0f : (mx - mn) / (float)mx;
                            // white / light-grey pixels = the suit; coloured pixels (fur, skin, mane) are left alone
                            float k = Mathf.Clamp01((0.30f - s) / 0.14f) * Mathf.Clamp01((v - 0.45f) / 0.15f);
                            if (k <= 0f) { dst[i] = p; continue; }
                            float r = Mathf.Lerp(p.r, p.r * c.r, k), g = Mathf.Lerp(p.g, p.g * c.g, k), b = Mathf.Lerp(p.b, p.b * c.b, k);
                            dst[i] = new Color32((byte)r, (byte)g, (byte)b, p.a);
                        }
                        use = new Texture2D(baseTex.width, baseTex.height, TextureFormat.RGBA32, true);
                        use.SetPixels32(dst);
                        use.Apply(true, true);
                        tintCache[key] = use;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("Suit recolour needs a readable texture (run the Sheru Bhai > Fix Model Textures menu): " + e.Message);
                        return;
                    }
                }
            }
            foreach (var m in tintMats)
            {
                if (m == null) continue;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", use);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", use);
            }
        }

        public ProceduralPaint paint;

        /// <summary>Applies a bought outfit: re-bakes the procedural paint, or tints the colour map when one exists.</summary>
        public void SetOutfitColors(Color jacket, Color pants, Color accent, int style = 0)
        {
            if (paint != null) paint.SetOutfit(jacket, pants, accent, style);
            else SetSuitColor(jacket);
        }

        public void SetSleeping(bool on)
        {
            if (!CanSleep) return;
            if (on) { sleepPhase = 1; slots[(int)S.Sleep].time = 0f; }
            else if (sleepPhase != 0) sleepPhase = 3;
        }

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
                frames = -1000000; // done
            }
        }

        S Wanted(float sp, bool aiming)
        {
            if (sleepPhase != 0 && slots[(int)S.Sleep] != null) return S.Sleep;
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

            // sleep clip: forward once, hold, then backwards to get up
            if (sleepPhase != 0)
            {
                var sl = slots[(int)S.Sleep];
                float end = Mathf.Max(0.05f, sl.clip.length - 0.02f);
                if (sleepPhase == 1) { sl.time += dt; if (sl.time >= end) { sl.time = end; sleepPhase = 2; } }
                else if (sleepPhase == 3) { sl.time -= dt; if (sl.time <= 0f) { sl.time = 0f; sleepPhase = 0; } }
            }
            S want = Wanted(sp, aiming);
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
                if (!s.frozen && i != (int)S.Sleep && (s.weight > 0.001f || i == (int)want))
                {
                    float rate = 1f;
                    if (i == (int)S.Walk) rate = Mathf.Lerp(0.8f, 1.15f, Mathf.Clamp01(sp));
                    s.time = (s.time + dt * rate) % len;
                }
                s.playable.SetTime(s.frozen ? 0f : s.time);
                mixer.SetInputWeight(s.input, s.weight / total);
            }
        }

        Transform[] skel;
        float soleBelow = -1f, sleepBlend;

        // sitting in a vehicle: no sit clip is needed, the legs and arms are bent after the animation each frame
        Transform lUp, rUp, lLeg, rLeg, lArm, rArm, lFore, rFore;
        float seatBlend, jumpBlend, swimBlend, swimPhase;
        Quaternion baseRot; bool baseSaved, tilted;

        /// <summary>Swimming: body tipped face-down on the water, arms reaching alternately forward, legs fluttering.</summary>
        void SwimPose()
        {
            if (lUp == null && rUp == null) FindSeatBones();
            if (!baseSaved) { baseRot = modelRoot.localRotation; baseSaved = true; }
            tilted = true;
            float w = swimBlend;
            modelRoot.localRotation = baseRot * Quaternion.Euler(72f * w, 0, 0);
            swimPhase += Time.deltaTime * (4f + (proc != null ? Mathf.Clamp01(proc.speed) : 0f) * 5f);
            Vector3 right = modelRoot.right;
            float st = Mathf.Sin(swimPhase) * 80f;
            Bend(lArm, -100f - st, right, w); Bend(rArm, -100f + st, right, w);
            Bend(lFore, -15f, right, w); Bend(rFore, -15f, right, w);
            float kick = Mathf.Sin(swimPhase * 2.5f) * 22f;
            Bend(lUp, kick, right, w); Bend(rUp, -kick, right, w);
            Bend(lLeg, 12f, right, w); Bend(rLeg, 12f, right, w);
            if (hips != null)
            {
                float target = rig.root.parent.position.y + 0.85f * rig.root.localScale.y;
                modelRoot.position += Vector3.up * (target - hips.position.y) * Mathf.Clamp01(0.3f + w * 0.6f);
            }
        }

        /// <summary>Jump: knees tucked up, shins kicked back, arms swung forward (no clip needed).</summary>
        void JumpPose()
        {
            if (lUp == null && rUp == null) FindSeatBones();
            Vector3 right = modelRoot.right;
            float w = jumpBlend;
            Bend(lUp, -75f, right, w); Bend(rUp, -25f, right, w);
            Bend(lLeg, 85f, right, w); Bend(rLeg, 40f, right, w);
            Bend(lArm, -55f, right, w); Bend(rArm, -55f, right, w);
            Bend(lFore, -50f, right, w); Bend(rFore, -50f, right, w);
        }

        void FindSeatBones()
        {
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                int c = n.LastIndexOf(':'); if (c >= 0) n = n.Substring(c + 1);
                switch (n)
                {
                    case "leftupleg": lUp = t; break;
                    case "rightupleg": rUp = t; break;
                    case "leftleg": lLeg = t; break;
                    case "rightleg": rLeg = t; break;
                    case "leftarm": lArm = t; break;
                    case "rightarm": rArm = t; break;
                    case "leftforearm": lFore = t; break;
                    case "rightforearm": rFore = t; break;
                }
            }
        }

        static void Bend(Transform t, float deg, Vector3 axis, float w)
        {
            if (t == null) return;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.AngleAxis(deg, axis) * t.rotation, w);
        }

        /// <summary>Thighs forward, shins down, hands on the wheel; pelvis at seat height.</summary>
        void SeatPose()
        {
            if (lUp == null && rUp == null) FindSeatBones();
            Vector3 right = modelRoot.right;
            float w = seatBlend;
            Bend(lUp, -88f, right, w); Bend(rUp, -88f, right, w);
            Bend(lLeg, 86f, right, w); Bend(rLeg, 86f, right, w);
            Bend(lArm, -50f, right, w); Bend(rArm, -50f, right, w);
            Bend(lFore, -30f, right, w); Bend(rFore, -30f, right, w);
            if (hips != null)
            {
                float target = rig.root.parent.position.y + 0.86f * rig.root.localScale.y;
                modelRoot.position += Vector3.up * (target - hips.position.y) * Mathf.Clamp01(0.3f + w * 0.6f);
            }
        }

        void MeasureSoles()
        {
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var b in smr.bones) if (b != null) list.Add(b);
            skel = list.ToArray();
            soleBelow = 0.02f * targetHeight;   // the lowest bone (toe tip) sits about 2% of the height above the sole
        }

        /// <summary>Every frame: put the lowest part of the body exactly on the floor (feet when standing, back when lying on the bed).</summary>
        void KeepOnGround()
        {
            if (soleBelow < 0f) MeasureSoles();
            if (skel == null || skel.Length == 0 || rig == null || rig.root.parent == null) return;
            float lowest = float.MaxValue;
            for (int i = 0; i < skel.Length; i++) if (skel[i] != null && skel[i].position.y < lowest) lowest = skel[i].position.y;
            sleepBlend = Mathf.MoveTowards(sleepBlend, sleepPhase != 0 ? 1f : 0f, Time.deltaTime * 3f);
            float margin = Mathf.Lerp(soleBelow, 0.05f * targetHeight, sleepBlend);
            float err = rig.root.parent.position.y - (lowest - margin);
            if (Mathf.Abs(err) < 0.002f) return;
            modelRoot.position += Vector3.up * Mathf.Clamp(err, -0.5f, 0.5f) * 0.6f;
        }

        void LateUpdate()
        {
            // ignore any scale animation in the clip (keeps the bind-pose bone scales; the model root itself is not touched)
            if (bones != null)
                for (int i = 1; i < bones.Length; i++) // index 0 is the model root
                    if (bones[i] != null) bones[i].localScale = bindScales[i];

            bool seated = proc != null && proc.seated && sleepPhase == 0;
            seatBlend = Mathf.MoveTowards(seatBlend, seated ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            jumpBlend = Mathf.MoveTowards(jumpBlend, (proc != null && proc.airborne && seatBlend < 0.01f) ? 1f : 0f, Time.deltaTime * 9f);
            swimBlend = Mathf.MoveTowards(swimBlend, (proc != null && proc.swimming && seatBlend < 0.01f) ? 1f : 0f, Time.deltaTime * 5f);
            if (swimBlend <= 0.001f && tilted) { modelRoot.localRotation = baseRot; tilted = false; }
            if (seatBlend > 0.01f) SeatPose();
            else if (swimBlend > 0.001f) SwimPose();
            else
            {
                if (jumpBlend > 0.01f) JumpPose();
                if (jumpBlend < 0.5f) KeepOnGround();      // while tucked in the air the model must not be pushed down
            }

            // cancel the forward travel baked into the clip: keep the hips over the character
            if (hips != null)
            {
                Vector3 p = modelRoot.InverseTransformPoint(hips.position);
                p.x = hipsBindLocal.x; p.z = hipsBindLocal.z;
                hips.position = modelRoot.TransformPoint(p);
            }
            if (holder != null)
            {
                holder.gameObject.SetActive(seatBlend < 0.5f && swimBlend < 0.5f);   // no gun in hand while driving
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
