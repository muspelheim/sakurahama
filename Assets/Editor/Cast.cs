using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Street.EditorTools
{
    /// VRoid characters: own shader, merged submeshes, animator, backpack / helmet, ragdoll.
    public static class Cast
    {
        const string Out = "Assets/Prefabs", Anim = "Assets/Animations/";
        static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

        public static void ImportClips()
        {
            foreach (var f in new[] { "UAL1_Standard", "UAL2_Standard" })
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(Anim + f + ".fbx");
                i.animationType = ModelImporterAnimationType.Human;
                i.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                i.bakeAxisConversion = true;
                i.materialImportMode = ModelImporterMaterialImportMode.None;
                i.importAnimation = true;
                i.SaveAndReimport();
                i = (ModelImporter)AssetImporter.GetAtPath(Anim + f + ".fbx");
                var cs = i.defaultClipAnimations;
                foreach (var c in cs)
                {
                    c.name = c.name.Split('|').Last();
                    c.loopTime = c.name.EndsWith("_Loop");
                    c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                }
                i.clipAnimations = cs;
                i.SaveAndReimport();
            }
            clips.Clear();
            foreach (var f in new[] { "UAL1_Standard", "UAL2_Standard" })
            {
                var av = AssetDatabase.LoadAllAssetsAtPath(Anim + f + ".fbx").OfType<Avatar>().FirstOrDefault();
                Debug.Log($"[Cast] {f}: avatar {(av ? $"valid={av.isValid} human={av.isHuman}" : "missing")}");
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(Anim + f + ".fbx").OfType<AnimationClip>())
                    if (!c.name.StartsWith("__")) clips[c.name] = c;
            }
            Debug.Log("[Cast] clips: " + string.Join(", ", clips.Keys));
        }

        static AnimationClip Clip(string n)
        {
            if (clips.TryGetValue(n, out var c)) return c;
            Debug.LogError("[Cast] missing clip " + n);
            return null;
        }

        /// Ground speed a looped clip implies on this body: how fast the planted foot slides back.
        static float Pace(GameObject body, AnimationClip c)
        {
            var g = Object.Instantiate(body);
            g.transform.position = Vector3.zero;
            var a = g.GetComponentInChildren<Animator>();
            var foot = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            const int n = 60;
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                c.SampleAnimation(a.gameObject, c.length * i / n);
                p[i] = a.transform.InverseTransformPoint(foot.position);
            }
            Object.DestroyImmediate(g);
            float low = p.Min(q => q.y), high = p.Max(q => q.y), sum = 0;
            int m = 0;
            for (int i = 0; i < n; i++)
                if (p[i].y < low + (high - low) * 0.18f && p[i + 1].z < p[i].z)
                {
                    sum += (p[i].z - p[i + 1].z) / (c.length / n);
                    m++;
                }
            return m == 0 ? 0 : sum / m;
        }

        static AnimatorController Controller(string name, GameObject body, (string clip, float speed)[] moves, string rate, string offset,
            (string trigger, string clip, float speed, bool back)[] acts)
        {
            string path = $"{Out}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter(new AnimatorControllerParameter { name = rate, type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            if (offset != null) c.AddParameter(offset, AnimatorControllerParameterType.Float);
            var sm = c.layers[0].stateMachine;
            var st = c.CreateBlendTreeInController("Move", out BlendTree t);
            t.blendType = BlendTreeType.Simple1D;
            t.blendParameter = "Speed";
            t.useAutomaticThresholds = false;
            foreach (var (cl, sp) in moves) t.AddChild(Clip(cl), sp);
            var ch = t.children;
            for (int i = 0; i < ch.Length; i++)
            {
                float pace = moves[i].speed > 0 ? Pace(body, Clip(moves[i].clip)) : 0;
                ch[i].timeScale = pace > 0.1f ? Mathf.Clamp(moves[i].speed / pace, 0.5f, 2.2f) : 1;
                Debug.Log($"[Cast] {name} {moves[i].clip}: {pace:F2} m/s, wanted {moves[i].speed:F2}, x{ch[i].timeScale:F2}");
            }
            t.children = ch;
            st.speedParameterActive = true;
            st.speedParameter = rate;
            if (offset != null)
            {
                st.cycleOffsetParameterActive = true;
                st.cycleOffsetParameter = offset;
            }
            sm.defaultState = st;
            foreach (var (trig, cl, sp, back) in acts)
            {
                c.AddParameter(trig, AnimatorControllerParameterType.Trigger);
                var s = sm.AddState(trig);
                s.motion = Clip(cl);
                s.speed = sp;
                var tr = sm.AddAnyStateTransition(s);
                tr.AddCondition(AnimatorConditionMode.If, 0, trig);
                tr.duration = 0.1f;
                tr.hasExitTime = false;
                tr.canTransitionToSelf = trig == "Hit";
                if (back)
                {
                    var e = s.AddTransition(st);
                    e.hasExitTime = true;
                    e.exitTime = 0.82f;
                    e.duration = 0.15f;
                    if (trig == "Kneel")
                    {
                        e.exitTime = 0.30f / Clip(cl).length;
                        e.hasFixedDuration = true;
                        e.duration = 0.42f;
                    }
                }
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        /// A second layer that only holds the right arm: whoever carries a katana or a sign does not let it dangle.
        static void Carry(AnimatorController c)
        {
            const string p = Out + "/RightArm.mask";
            AssetDatabase.DeleteAsset(p);
            var mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, i == (int)AvatarMaskBodyPart.RightArm
                    || i == (int)AvatarMaskBodyPart.RightFingers);
            AssetDatabase.CreateAsset(mask, p);
            c.AddLayer("Carry");
            var ls = c.layers;
            ls[1].avatarMask = mask;
            ls[1].defaultWeight = 0;
            c.layers = ls;
            var s = c.layers[1].stateMachine.AddState("Hold");
            s.motion = Clip("Sword_Idle");
            EditorUtility.SetDirty(c);
        }

        /// Shot from the side and the front, clothes count too: a box as wide as the skirt, where there is one.
        static Collider Skirt(GameObject g, Animator a, string who)
        {
            Transform hips = a.GetBoneTransform(HumanBodyBones.Hips);
            float top = hips.position.y - 0.02f, low = a.GetBoneTransform(HumanBodyBones.RightLowerLeg).position.y + 0.06f;
            var xs = new List<float>();
            var zs = new List<float>();
            float hem = top;
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!s.name.StartsWith("Body")) continue;
                var m = new Mesh();
                s.BakeMesh(m, true);
                foreach (var v in m.vertices)
                {
                    var p = s.transform.TransformPoint(v) - g.transform.position;
                    if (p.y > top || p.y < low) continue;
                    xs.Add(Mathf.Abs(p.x));
                    zs.Add(Mathf.Abs(p.z - hips.position.z));
                    if (Mathf.Abs(p.z - hips.position.z) > 0.115f) hem = Mathf.Min(hem, p.y);
                }
                Object.DestroyImmediate(m);
            }
            if (xs.Count == 0) return null;
            xs.Sort();
            zs.Sort();
            float x = xs[(int)(xs.Count * 0.93f)], z = zs[(int)(zs.Count * 0.93f)];
            Debug.Log($"[Cast] {who} skirt: half width {x:F3}, half depth {z:F3}, hem at {hem:F2} of {low:F2}..{top:F2}");
            if (z < 0.115f || top - hem < 0.05f) return null;
            var c = hips.gameObject.AddComponent<BoxCollider>();
            c.size = new Vector3(2 * x * 0.90f, top - hem, 2 * z * 0.90f);
            c.center = hips.InverseTransformPoint(new Vector3(0, (top + hem) / 2, hips.position.z));
            return c;
        }

        /// Jump: the loop while she is off the ground, then a short landing.
        static void Air(AnimatorController c)
        {
            c.AddParameter("Air", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;
            var move = sm.defaultState;
            var fly = sm.AddState("Air");
            fly.motion = Clip("Jump_Loop");
            var land = sm.AddState("Land");
            land.motion = Clip("Jump_Land");
            land.speed = 1.6f;
            var t = move.AddTransition(fly);
            t.AddCondition(AnimatorConditionMode.If, 0, "Air");
            t.hasExitTime = false;
            t.duration = 0.09f;
            t = land.AddTransition(fly);
            t.AddCondition(AnimatorConditionMode.If, 0, "Air");
            t.hasExitTime = false;
            t.duration = 0.09f;
            t = fly.AddTransition(land);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Air");
            t.AddCondition(AnimatorConditionMode.Less, 1, "Speed");
            t.hasExitTime = false;
            t.duration = 0.06f;
            t = fly.AddTransition(move);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Air");
            t.AddCondition(AnimatorConditionMode.Greater, 1, "Speed");
            t.hasExitTime = false;
            t.duration = 0.12f;
            t = land.AddTransition(move);
            t.AddCondition(AnimatorConditionMode.Greater, 1, "Speed");
            t.hasExitTime = false;
            t.duration = 0.12f;
            t = land.AddTransition(move);
            t.hasExitTime = true;
            t.exitTime = 0.6f;
            t.duration = 0.15f;
            EditorUtility.SetDirty(c);
        }

        /// Low behind a cover: standing still and creeping.
        static void Crouch(AnimatorController c, GameObject body)
        {
            c.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;
            var move = sm.defaultState;
            var fly = sm.states.First(s => s.state.name == "Air").state;
            var st = c.CreateBlendTreeInController("Low", out BlendTree t);
            t.blendType = BlendTreeType.Simple1D;
            t.blendParameter = "Speed";
            t.useAutomaticThresholds = false;
            t.AddChild(Clip("Crouch_Idle_Loop"), 0);
            t.AddChild(Clip("Crouch_Fwd_Loop"), 1.9f);
            var ch = t.children;
            float pace = Pace(body, Clip("Crouch_Fwd_Loop"));
            ch[1].timeScale = pace > 0.1f ? Mathf.Clamp(1.9f / pace, 0.6f, 2.2f) : 1;
            t.children = ch;
            st.speedParameterActive = true;
            st.speedParameter = "Dir";
            sm.defaultState = move;
            Debug.Log($"[Cast] crouch {pace:F2} m/s");
            void Go(AnimatorState a, AnimatorState b, AnimatorConditionMode m, string p, float d)
            {
                var q = a.AddTransition(b);
                q.AddCondition(m, 0, p);
                q.hasExitTime = false;
                q.hasFixedDuration = true;
                q.duration = d;
            }
            c.AddParameter("Slide", AnimatorControllerParameterType.Bool);
            var slide = sm.AddState("Slide");
            slide.motion = Clip("Slide_Loop");
            Go(move, slide, AnimatorConditionMode.If, "Slide", 0.10f);
            Go(st, slide, AnimatorConditionMode.If, "Slide", 0.10f);
            Go(slide, fly, AnimatorConditionMode.If, "Air", 0.09f);
            Go(slide, move, AnimatorConditionMode.IfNot, "Slide", 0.22f);
            Go(st, fly, AnimatorConditionMode.If, "Air", 0.09f);
            Go(st, move, AnimatorConditionMode.IfNot, "Crouch", 0.16f);
            Go(move, st, AnimatorConditionMode.If, "Crouch", 0.16f);
            EditorUtility.SetDirty(c);
        }

        /// Short sports trousers under every skirt, and cloth that ignores how fast the whole body moves.
        static void Decent(GameObject g, Animator a)
        {
            float Y(HumanBodyBones b) => a.GetBoneTransform(b).position.y - g.transform.position.y;
            float top = Mathf.Lerp(Y(HumanBodyBones.Hips), Y(HumanBodyBones.Spine), 0.9f) + 0.02f;
            top = Mathf.Min(top, Y(HumanBodyBones.Hips) + 0.10f);
            float low = Mathf.Lerp(Y(HumanBodyBones.RightUpperLeg), Y(HumanBodyBones.RightLowerLeg), 0.46f);
            int n = 0, k = 0;
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && m.name.Contains("Body") && m.name.Contains("SKIN"))
                    {
                        m.SetVector("_Shorts", new Vector4(top, low, 0, 0));
                        EditorUtility.SetDirty(m);
                        n++;
                    }
            foreach (var v in g.GetComponentsInChildren<UniVRM10.Vrm10Instance>(true))
                foreach (var s in v.SpringBone.Springs)
                    if (s.Joints.Any(j => j && (j.name.Contains("Skirt") || j.name.Contains("Coat"))))
                    {
                        s.Center = g.transform;
                        k++;
                    }
            Debug.Log($"[Cast] {g.name} shorts {low:F2}..{top:F2} on {n} materials, {k} skirt springs");
        }

        /// Copies of the meshes that remember the rest pose: xyz = place in the T-pose, w = how much the vertex belongs to the head.
        static SkinnedMeshRenderer[] Remember(GameObject g, string who, Transform head)
        {
            var list = g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in list)
            {
                var m = Object.Instantiate(r.sharedMesh);
                m.name = $"{who}_{r.name.Replace('.', '_')}_rest";
                var v = m.vertices;
                var w = m.boneWeights;
                var own = r.bones.Select(b => b && (b == head || b.IsChildOf(head))).ToArray();
                var at = new List<Vector4>(v.Length);
                for (int i = 0; i < v.Length; i++)
                {
                    var p = g.transform.InverseTransformPoint(r.transform.TransformPoint(v[i]));
                    float k = w.Length == 0 ? 0 : (own[w[i].boneIndex0] ? w[i].weight0 : 0) + (own[w[i].boneIndex1] ? w[i].weight1 : 0)
                        + (own[w[i].boneIndex2] ? w[i].weight2 : 0) + (own[w[i].boneIndex3] ? w[i].weight3 : 0);
                    at.Add(new Vector4(p.x, p.y, p.z, k));
                }
                m.SetUVs(2, at);
                System.IO.Directory.CreateDirectory("Assets/Art/Meshes");
                string f = $"Assets/Art/Meshes/{m.name}.asset";
                AssetDatabase.DeleteAsset(f);
                AssetDatabase.CreateAsset(m, f);
                r.sharedMesh = m;
            }
            return list;
        }

        static GameObject Load(string file)
        {
            string p = $"Assets/Characters/{file}.vrm";
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (!a)
            {
                Debug.LogError("[Cast] not imported: " + p);
                return null;
            }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(a);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = file;
            return g;
        }

        static void Dress(GameObject g, string who, System.Action<Material, string> tune)
        {
            var made = new Dictionary<Material, Material>();
            var hips = g.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var smr = r as SkinnedMeshRenderer;
                var mesh = smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh) continue;
                var uniq = src.Distinct().ToList();
                if (uniq.Count < src.Length)
                {
                    var m = Object.Instantiate(mesh);
                    m.name = $"{who}_{r.name.Replace('.', '_')}";
                    m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    m.subMeshCount = uniq.Count;
                    for (int u = 0; u < uniq.Count; u++)
                    {
                        var idx = new List<int>();
                        for (int i = 0; i < Mathf.Min(src.Length, mesh.subMeshCount); i++)
                            if (src[i] == uniq[u]) idx.AddRange(mesh.GetTriangles(i));
                        m.SetTriangles(idx, u);
                    }
                    System.IO.Directory.CreateDirectory("Assets/Art/Meshes");
                    string p = $"Assets/Art/Meshes/{m.name}.asset";
                    AssetDatabase.DeleteAsset(p);
                    AssetDatabase.CreateAsset(m, p);
                    if (smr)
                        smr.sharedMesh = m;
                    else r.GetComponent<MeshFilter>().sharedMesh = m;
                }
                r.sharedMaterials = uniq.Select(s =>
                {
                    if (made.TryGetValue(s, out var o)) return o;
                    string n = s.name.Replace(" (Instance)", "");
                    var tex = s.HasProperty("_MainTex") ? s.GetTexture("_MainTex") : s.HasProperty("_BaseMap") ? s.GetTexture("_BaseMap")
                        : null;
                    float mode = s.HasProperty("_AlphaMode") ? s.GetFloat("_AlphaMode") : 0,
                        cut = s.HasProperty("_Cutoff") ? s.GetFloat("_Cutoff") : 0.5f;
                    var c = s.HasProperty("_Color") ? s.GetColor("_Color") : Color.white;
                    c.a = 1;
                    o = Mats.Get($"{who}_{n}", "Street/Character", null, c, m =>
                    {
                        m.SetTexture("_BaseMap", tex);
                        m.SetFloat("_Cutoff", mode < 0.5f ? 0 : mode < 1.5f ? cut : 0.35f);
                        bool face = n.Contains("_EYE") || n.Contains("_FACE");
                        m.SetFloat("_OutlineWidth", face ? 0 : n.Contains("HAIR") ? 0.0024f : 0.0028f);
                        if (face) m.SetFloat("_Rim", 0);
                        m.SetFloat("_Zombie", 0);
                        m.SetFloat("_Blood", 0);
                        m.SetFloat("_Desat", 0);
                        m.SetFloat("_Gore", who.StartsWith("Z") ? 1 : 0);
                        tune(m, n);
                    });
                    return made[s] = o;
                }).ToArray();
                if (smr)
                {
                    smr.rootBone = hips;
                    smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
                    smr.skinnedMotionVectors = false;
                }
            }
        }

        static GameObject Save(GameObject g, string name)
        {
            System.IO.Directory.CreateDirectory(Out);
            var p = PrefabUtility.SaveAsPrefabAsset(g, $"{Out}/{name}.prefab");
            Object.DestroyImmediate(g);
            return p;
        }

        static void SetLayer(GameObject g, int l)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l;
        }

        public static GameObject Heroine()
        {
            System.IO.Directory.CreateDirectory(Out);
            var g = Load("Vivi");
            if (!g) return null;
            var a = g.GetComponentInChildren<Animator>();
            Dress(g, "Mio", (m, n) =>
            {
                if (n.Contains("HAIR"))
                    m.SetColor("_BaseColor", new Color(0.50f, 0.36f, 0.42f));
                else if (n.Contains("Tops")) m.SetColor("_BaseColor", new Color(1, 0.86f, 0.74f));
                if (n.Contains("SKIN") || n.Contains("HAIR")) m.SetColor("_OutlineColor", new Color(0.32f, 0.14f, 0.14f));
            });
            a.runtimeAnimatorController = Controller("Player", g,
                new[] { ("Idle_Loop", 0f), ("Walk_Loop", 1.3f), ("Jog_Fwd_Loop", 3.9f), ("Sprint_Loop", 6f) }, "Dir", null,
                new[] { ("Die", "Death01", 1f, false) });
            Air((AnimatorController)a.runtimeAnimatorController);
            Crouch((AnimatorController)a.runtimeAnimatorController, g);
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var chest = a.GetBoneTransform(HumanBodyBones.UpperChest) ?? a.GetBoneTransform(HumanBodyBones.Chest);
            var arm = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var pack = Props.Backpack(chest, Mathf.Abs(arm.position.x));
            pack.position = new Vector3(0, arm.position.y - 0.035f, BackSurface(g, arm.position.y - 0.08f) + 0.012f);
            pack.rotation = Quaternion.identity;
            pack.localScale = Vector3.one * 0.86f;
            Remember(g, "Mio", a.GetBoneTransform(HumanBodyBones.Head));
            Decent(g, a);
            foreach (var b in new[]
            {
                HumanBodyBones.Hips,
                HumanBodyBones.Head,
                HumanBodyBones.RightUpperArm,
                HumanBodyBones.RightLowerArm,
                HumanBodyBones.RightHand
            })
                Debug.Log($"[Cast] Mio {b} {a.GetBoneTransform(b).position}");
            SetLayer(g, Layers.Player);
            return Save(g, "Mio");
        }

        /// How far her clothes reach to the right at height y.
        public static float SideSurface(GameObject g, float y)
        {
            float x = 0;
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!s.name.StartsWith("Body")) continue;
                var m = new Mesh();
                s.BakeMesh(m, true);
                foreach (var v in m.vertices)
                {
                    var p = s.transform.TransformPoint(v) - g.transform.position;
                    if (Mathf.Abs(p.y - y) < 0.03f && Mathf.Abs(p.z) < 0.05f) x = Mathf.Max(x, p.x);
                }
                Object.DestroyImmediate(m);
            }
            return x;
        }

        public static float BackSurface(GameObject g, float y)
        {
            float z = 0;
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!s.name.StartsWith("Body")) continue;
                var m = new Mesh();
                s.BakeMesh(m, true);
                foreach (var v in m.vertices)
                {
                    var p = s.transform.TransformPoint(v);
                    if (Mathf.Abs(p.y - y) < 0.05f && Mathf.Abs(p.x) < 0.05f) z = Mathf.Min(z, p.z);
                }
                Object.DestroyImmediate(m);
            }
            return z;
        }

        public static Zombie[] Zombies()
        {
            string[] files = { "Sendagaya_Shino", "Sendagaya_Shibu", "Sakurada_Fumiriya", "Darkness_Shibu", "Victoria_Rubin" };
            var list = new List<Zombie>();
            AnimatorController ctl = null, boss = null;
            for (int z = 0; z < files.Length; z++)
            {
                var g = Load(files[z]);
                if (!g) continue;
                string who = "Z" + z;
                var a = g.GetComponentInChildren<Animator>();
                for (int pass = 0; pass < 4; pass++)
                    foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true))
                        if (c && c.GetType().Namespace != null && (c.GetType().Namespace.StartsWith("Uni")
                            || c.GetType().Namespace.StartsWith("Vrm")))
                            Object.DestroyImmediate(c);
                float dark = 0.55f + 0.1f * z;
                Dress(g, who, (m, n) =>
                {
                    m.SetColor("_OutlineColor", new Color(0.09f, 0.06f, 0.09f));
                    if (n.Contains("SKIN"))
                    {
                        m.SetFloat("_Zombie", 0.92f);
                        m.SetFloat("_Blood", 0.3f);
                    }
                    else if (n.Contains("Mouth"))
                    {
                        m.SetFloat("_Zombie", 0.4f);
                        m.SetFloat("_Blood", 1);
                    }
                    else if (n.Contains("EyeWhite"))
                        m.SetColor("_BaseColor", new Color(0.95f, 0.86f, 0.62f));
                    else if (n.Contains("Iris"))
                    {
                        m.SetFloat("_Desat", 1);
                        m.SetColor("_BaseColor", new Color(1.5f, 1.45f, 1.2f));
                    }
                    else if (n.Contains("HAIR"))
                    {
                        m.SetFloat("_Desat", 0.75f);
                        m.SetColor("_BaseColor", new Color(dark, dark * 0.95f, dark));
                        m.SetFloat("_Blood", 0.08f);
                    }
                    else if (n.Contains("CLOTH"))
                    {
                        m.SetFloat("_Desat", n.Contains("Tops") ? 0.85f : 0.45f);
                        m.SetFloat("_Blood", n.Contains("Tops") ? 0.42f : 0.22f);
                    }
                });
                if (!ctl)
                    ctl = Controller("Zombie", g, new[] { ("Zombie_Idle_Loop", 0f), ("Zombie_Walk_Fwd_Loop", 1.25f),
                        ("Sprint_Loop", 4.8f) }, "Pace", "Offset", new[]
                    {
                        ("Attack", "Zombie_Scratch", 1.4f, true),
                        ("Hit", "Hit_Chest", 1.2f, true),
                        ("Slash", "Sword_Attack", 0.58f, true),
                        ("Spit", "Chest_Open", 1.0f, true),
                        ("Pounce", "NinjaJump_Start", 1.15f, true),
                        ("Vault", "ClimbUp_1m", 1.0f, true),
                        ("Throw", "OverhandThrow", 0.85f, true),
                        ("Block", "Sword_Block", 1.5f, true),
                        ("Rise", "LayToIdle", 1.25f, true),
                        ("Kneel", "Crouch_Idle_Loop", 1, true),
                        ("Dance", "Dance_Loop", 1, false)
                    });
                if (!boss)
                {
                    Carry(ctl);
                    boss = Controller("Boss", g, new[] { ("Sword_Idle", 0f), ("Walk_Formal_Loop", 0.85f), ("Jog_Fwd_Loop", 2.4f) },
                        "Pace", "Offset", new[]
                    {
                        ("Slam", "Sword_Attack", 0.40f, true),
                        ("Sweep", "Sword_Regular_B", 0.33f, true),
                        ("Leap", "NinjaJump_Start", 0.60f, true),
                        ("Roar", "Idle_Rail_Call", 1.5f, true),
                        ("Thumb", "Yes", 1.5f, true),
                        ("Stagger", "Fixing_Kneeling", 1, false),
                        ("Toss", "OverhandThrow", 0.36f, true)
                    });
                    Carry(boss);
                }
                a.runtimeAnimatorController = ctl;
                a.applyRootMotion = false;
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var root = new GameObject("Zombie " + files[z]);
                g.transform.SetParent(root.transform, false);
                var nav = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
                nav.radius = 0.32f;
                nav.height = 1.6f;
                var zz = root.AddComponent<Zombie>();
                zz.anim = a;
                zz.headBone = a.GetBoneTransform(HumanBodyBones.Head);
                var tr = new List<Renderer>();
                var ts = new List<int>();
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                    for (int i = 0; i < r.sharedMaterials.Length; i++)
                        if (r.sharedMaterials[i].name.Contains("Tops"))
                        {
                            tr.Add(r);
                            ts.Add(i);
                        }
                zz.tinted = tr.ToArray();
                zz.tintedSlot = ts.ToArray();
                float top = 0;
                foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (s.name.StartsWith("Face"))
                        foreach (var v in s.sharedMesh.vertices) top = Mathf.Max(top, s.transform.TransformPoint(v).y);
                var hp = zz.headBone.position;
                float hr = Mathf.Clamp((top - hp.y) * 0.62f, 0.1f, 0.16f);
                zz.helmet = Props.Helmet(zz.headBone, hr);
                zz.helmet.transform.position = new Vector3(hp.x, hp.y + (top - hp.y) * 0.62f, hp.z + 0.01f);
                zz.helmet.transform.rotation = Quaternion.Euler(-6, 0, 0);
                zz.helmet.SetActive(false);
                zz.bossMoves = boss;
                Gear.Dress(zz, who, a, new Vector3(hp.x, hp.y + (top - hp.y) * 0.62f, hp.z + 0.01f), hr);
                zz.bodies = Ragdoll(a);
                zz.skirt = Skirt(g, a, who);
                zz.skins = Remember(g, who, zz.headBone);
                Decent(g, a);
                var inv = g.transform.worldToLocalMatrix;
                zz.rest = zz.bodies.Select(b => inv * b.transform.localToWorldMatrix).ToArray();
                float Y(HumanBodyBones b) => a.GetBoneTransform(b).position.y;
                float X(HumanBodyBones b) => Mathf.Abs(a.GetBoneTransform(b).position.x);
                zz.neckY = Mathf.Lerp(Y(HumanBodyBones.Neck), Y(HumanBodyBones.Head), 0.45f);
                zz.waistY = Mathf.Lerp(Y(HumanBodyBones.Spine), Y(HumanBodyBones.Chest), 0.55f);
                zz.armX = Mathf.Lerp(X(HumanBodyBones.RightUpperArm), X(HumanBodyBones.RightLowerArm), 0.35f);
                zz.armY = Y(HumanBodyBones.RightUpperArm) - 0.13f;
                zz.legY = Mathf.Lerp(Y(HumanBodyBones.RightUpperLeg), Y(HumanBodyBones.RightLowerLeg), 0.62f);
                Debug.Log($"[Cast] {who} neck {zz.neckY:F2} waist {zz.waistY:F2} arm {zz.armX:F2} leg {zz.legY:F2} top {top:F2} head {hp.y:F2}");
                foreach (var b in zz.bodies) b.gameObject.layer = Layers.Enemy;
                Save(root, "Zombie " + z);
                list.Add(AssetDatabase.LoadAssetAtPath<GameObject>($"{Out}/Zombie {z}.prefab").GetComponent<Zombie>());
            }
            return list.ToArray();
        }

        static Rigidbody[] Ragdoll(Animator a)
        {
            Transform T(HumanBodyBones b) => a.GetBoneTransform(b);
            var made = new List<Rigidbody>();
            Rigidbody Body(Transform t, float mass, Rigidbody parent, Vector3 axis, Vector3 swing, float lo, float hi, float sw)
            {
                var r = t.gameObject.AddComponent<Rigidbody>();
                r.mass = mass;
                r.isKinematic = true;
                r.linearDamping = 0.15f;
                r.angularDamping = 1.2f;
                r.interpolation = RigidbodyInterpolation.None;
                made.Add(r);
                if (!parent) return r;
                var j = t.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = parent;
                j.axis = t.InverseTransformDirection(axis);
                j.swingAxis = t.InverseTransformDirection(swing);
                j.enableProjection = true;
                j.enablePreprocessing = false;
                j.lowTwistLimit = new SoftJointLimit { limit = lo };
                j.highTwistLimit = new SoftJointLimit { limit = hi };
                j.swing1Limit = new SoftJointLimit { limit = sw };
                j.swing2Limit = new SoftJointLimit { limit = 8 };
                return r;
            }
            void Caps(Transform t, Transform to, float r, float extra = 0)
            {
                var c = t.gameObject.AddComponent<CapsuleCollider>();
                var d = t.InverseTransformPoint(to.position);
                int ax = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 0 : 2 : Mathf.Abs(d.y) > Mathf.Abs(d.z) ? 1
                    : 2;
                c.direction = ax;
                c.radius = r;
                c.height = d.magnitude + r + extra;
                c.center = d * 0.5f * (1 + extra / Mathf.Max(0.01f, d.magnitude));
            }
            // Wide enough for clothes and hair, narrow enough that a miss is a miss.
            Transform hips = T(HumanBodyBones.Hips), chest = T(HumanBodyBones.Chest), neck = T(HumanBodyBones.Neck),
                head = T(HumanBodyBones.Head);
            float sh = Mathf.Abs(T(HumanBodyBones.LeftUpperArm).position.x);
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            var h = Body(hips, 12, null, X, Z, 0, 0, 0);
            var hb = hips.gameObject.AddComponent<BoxCollider>();
            hb.size = new Vector3(sh * 2.1f, 0.2f, 0.2f);
            hb.center = new Vector3(0, 0.02f, 0);
            var c0 = Body(chest, 14, h, X, Z, -20, 20, 12);
            var cb = chest.gameObject.AddComponent<BoxCollider>();
            float up = neck.position.y - chest.position.y;
            cb.size = new Vector3(sh * 2.2f, up + 0.08f, 0.21f);
            cb.center = new Vector3(0, up * 0.5f - 0.02f, 0);
            Body(head, 4, c0, X, Z, -35, 25, 25);
            var hs = head.gameObject.AddComponent<SphereCollider>();
            hs.radius = 0.14f;
            hs.center = new Vector3(0, 0.095f, 0.005f);
            foreach (bool r in new[] { false, true })
            {
                float s = r ? 1 : -1;
                Transform ua = T(r ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm),
                    la = T(r ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm),
                    ha = T(r ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand),
                    ul = T(r ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg),
                    ll = T(r ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg),
                    ft = T(r ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                var u = Body(ua, 2.2f, c0, Y * s, Z, -80, 30, 60);
                Caps(ua, la, 0.05f);
                Body(la, 1.6f, u, Y * s, Z, -110, 5, 5);
                Caps(la, ha, 0.045f, 0.08f);
                var l = Body(ul, 6, h, X, Z, -25, 75, 25);
                Caps(ul, ll, 0.082f);
                Body(ll, 3.5f, l, X, Z, -95, 2, 5);
                Caps(ll, ft, 0.065f, 0.06f);
            }
            return made.ToArray();
        }
    }
}
