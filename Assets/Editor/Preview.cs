using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Street.EditorTools
{
    /// Contact sheets of animation clips on a zombie, with the moment the right hand moves fastest: how strikes get their timing.
    public static class Preview
    {
        static readonly string[] Names = { "LayToIdle", "Swim_Fwd_Loop", "Swim_Idle_Loop", "ClimbUp_1m", "OverhandThrow",
            "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Sword_Block", "Sword_Dash", "Shield_Dash", "Hit_Knockback", "Roll",
            "Slide_Start", "Slide_Loop", "Slide_Exit", "NinjaJump_Start", "NinjaJump_Land", "Fixing_Kneeling", "Death01", "Punch_Cross" };
        static readonly System.Collections.Generic.List<GameObject> baked = new System.Collections.Generic.List<GameObject>();

        /// Skinning runs once a frame in the editor, so every pose becomes a plain mesh.
        static void Bake(GameObject g)
        {
            foreach (var o in baked) Object.DestroyImmediate(o);
            baked.Clear();
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                s.BakeMesh(m, true);
                var o = new GameObject("Pose");
                o.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
                o.AddComponent<MeshFilter>().sharedMesh = m;
                o.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                s.forceRenderingOff = true;
                baked.Add(o);
            }
            var hand = g.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.localScale = new Vector3(0.02f, 0.05f, 0.8f);
            b.transform.position = hand.position + g.GetComponentInChildren<Zombie>().rest[8].inverse.MultiplyVector(Vector3.zero);
            b.transform.rotation = Stick(g);
            b.transform.position += b.transform.forward * 0.35f;
            baked.Add(b);
        }

        /// A stick in the fist: along the thumb, edge towards the knuckles.
        static Quaternion Stick(GameObject g)
        {
            var a = g.GetComponentInChildren<Animator>();
            Transform h = a.GetBoneTransform(HumanBodyBones.RightHand), thumb = a.GetBoneTransform(HumanBodyBones.RightIndexProximal),
                little = a.GetBoneTransform(HumanBodyBones.RightLittleProximal),
                mid = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            return Quaternion.LookRotation(thumb.position - little.position, h.position - mid.position);
        }

        public static void Run()
        {
            var clips = new[] { "UAL1_Standard", "UAL2_Standard" }.SelectMany(f =>
                AssetDatabase.LoadAllAssetsAtPath($"Assets/Animations/{f}.fbx").OfType<AnimationClip>()).Where(c =>
                !c.name.StartsWith("__")).GroupBy(c => c.name).ToDictionary(c => c.Key, c => c.First());
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Zombie 0.prefab"));
            var a = g.GetComponentInChildren<Animator>();
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var hips = a.GetBoneTransform(HumanBodyBones.Hips);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40, 160, 0);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.7f, 0.8f, 0.9f);
            cam.fieldOfView = 30;
            cam.transform.position = new Vector3(2.6f, 1.3f, 3.6f);
            cam.transform.LookAt(new Vector3(0, 0.95f, 0));
            Directory.CreateDirectory("Stills");
            const int W = 200, H = 260, N = 9;
            var sheet = new Texture2D(W * N, H * Names.Length, TextureFormat.RGB24, false);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            for (int r = 0; r < Names.Length; r++)
            {
                if (!clips.TryGetValue(Names[r], out var c))
                {
                    Debug.Log("[Clip] missing " + Names[r]);
                    continue;
                }
                float best = 0, at = 0;
                Vector3 old = Vector3.zero;
                const int S = 90;
                for (int i = 0; i <= S; i++)
                {
                    c.SampleAnimation(a.gameObject, c.length * i / S);
                    var q = hand.position - hips.position;
                    float v = i == 0 ? 0 : (q - old).magnitude / (c.length / S);
                    old = q;
                    if (v > best)
                    {
                        best = v;
                        at = c.length * i / S;
                    }
                }
                Debug.Log($"[Clip] row {r} {Names[r]}: {c.length:F2} s, hand fastest at {at:F2} s ({best:F1} m/s)");
                for (int k = 0; k < N; k++)
                {
                    c.SampleAnimation(a.gameObject, c.length * k / (N - 1));
                    a.transform.localPosition = Vector3.zero;
                    a.transform.localRotation = Quaternion.identity;
                    Bake(g);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, W, H), k * W, (Names.Length - 1 - r) * H);
                }
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            sheet.Apply();
            File.WriteAllBytes("Stills/clips.png", sheet.EncodeToPNG());
        }
    }
}
