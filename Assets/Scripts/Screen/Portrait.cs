using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    public enum Mood { Calm, Angry, Shout, Smug, Joy, Sad, Shock }

    /// Close-ups for the cut-ins: a copy of a character stands in a studio far above the street and pulls faces for a second camera.
    public class Portrait
    {
        const int Layer = 20;
        static readonly Vector3 Studio = new Vector3(0, 540, 0);
        static readonly int Stage = Shader.PropertyToID("_StreetStage"), Key = Shader.PropertyToID("_StreetKey"),
            Hero = Shader.PropertyToID("_StreetHero");
        readonly Camera cam;
        int places;

        public class Actor
        {
            public GameObject go;
            public Transform head, neck, eyeL, eyeR;
            public SkinnedMeshRenderer face;
            public readonly Dictionary<string, int> shapes = new Dictionary<string, int>();
            internal Quaternion headRest, neckRest;
            internal float scale = 1;
            public Vector3 Eyes => eyeL && eyeR ? (eyeL.position + eyeR.position) / 2 : head.position + Vector3.up * 0.07f * scale;

            void Set(string name, float v)
            {
                foreach (var s in shapes)
                    if (s.Key.EndsWith(name))
                    {
                        face.SetBlendShapeWeight(s.Value, v);
                        return;
                    }
            }

            /// k = how far the face has already got from calm.
            public void Pull(Mood m, float k)
            {
                if (!face) return;
                foreach (var s in shapes) face.SetBlendShapeWeight(s.Value, 0);
                k *= 100;
                switch (m)
                {
                    case Mood.Angry: Set("Fcl_BRW_Angry", k); Set("Fcl_EYE_Angry", k * 0.8f); Set("Fcl_MTH_Angry", k); break;
                    case Mood.Shout:
                        Set("Fcl_BRW_Angry", k);
                        Set("Fcl_EYE_Angry", k * 0.5f);
                        Set("Fcl_EYE_Surprised", k * 0.3f);
                        Set("Fcl_MTH_A", k);
                        break;
                    case Mood.Smug:
                        Set("Fcl_BRW_Angry", k * 0.5f);
                        Set("Fcl_BRW_Fun", k * 0.4f);
                        Set("Fcl_EYE_Close", k * 0.42f);
                        Set("Fcl_MTH_Fun", k);
                        break;
                    case Mood.Joy: Set("Fcl_ALL_Joy", k); break;
                    case Mood.Sad: Set("Fcl_ALL_Sorrow", k); break;
                    case Mood.Shock: Set("Fcl_ALL_Surprised", k); break;
                }
            }
        }

        public Portrait()
        {
            cam = new GameObject("Studio camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = 1 << Layer;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 9;
            cam.allowHDR = false;
        }

        public static RenderTexture Film(int w, int h) => new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

        /// A living doll without bones to break and scripts to run.
        public Actor Cast(GameObject source)
        {
            var box = new GameObject("Studio");
            box.SetActive(false);
            var g = Object.Instantiate(source, box.transform);
            g.SetActive(true);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            var from = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var into = g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var dye = new MaterialPropertyBlock();   // colours of clothes, holes and all
            for (int i = 0; i < Mathf.Min(from.Length, into.Length); i++)
                for (int k = 0; k < from[i].sharedMaterials.Length; k++)
                {
                    from[i].GetPropertyBlock(dye, k);
                    if (!dye.isEmpty) into[i].SetPropertyBlock(dye, k);
                }
            foreach (var j in g.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(j);
            foreach (var r in g.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            for (int pass = 0; pass < 4; pass++)
                foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true))
                    if (b) Object.DestroyImmediate(b);
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            box.transform.position = Studio + Vector3.right * (places++ % 40 * 4);
            box.SetActive(true);
            var a = g.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.applyRootMotion = false;
            a.speed = 1;
            a.Rebind();
            a.Update(0);
            a.Update(0.35f);
            a.enabled = false;
            var o = new Actor { go = box, head = a.GetBoneTransform(HumanBodyBones.Head),
                neck = a.GetBoneTransform(HumanBodyBones.Neck), eyeL = a.GetBoneTransform(HumanBodyBones.LeftEye),
                eyeR = a.GetBoneTransform(HumanBodyBones.RightEye), scale = g.transform.localScale.y };
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh && r.sharedMesh.blendShapeCount > 5)
                {
                    o.face = r;
                    for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                    {
                        string n = r.sharedMesh.GetBlendShapeName(i);
                        if (!o.shapes.ContainsKey(n)) o.shapes[n] = i;
                    }
                    break;
                }
            o.headRest = Quaternion.LookRotation(Vector3.forward);
            o.neckRest = o.neck ? o.neck.rotation : Quaternion.identity;
            o.head.rotation = o.headRest;
            box.SetActive(false);
            return o;
        }

        public static void Strike(Actor a)
        {
            if (a != null && a.go) Object.Destroy(a.go);
        }

        /// yaw, nod, roll of the head; high = how many metres of face the picture is tall; shift moves the picture off the eyes.
        public void Shoot(Actor a, RenderTexture rt, Mood m, float k, float yaw, float nod, float roll, float high, Vector2 shift,
            Vector3 key)
        {
            a.go.SetActive(true);
            a.head.rotation = Quaternion.Euler(nod, yaw, roll);
            a.Pull(m, k);
            high *= a.scale;
            const float fov = 17;
            float dist = high / 2 / Mathf.Tan(fov / 2 * Mathf.Deg2Rad);
            Vector3 at = a.Eyes + new Vector3(-shift.x, shift.y, 0) * high;
            cam.targetTexture = rt;
            cam.fieldOfView = fov;
            cam.aspect = rt.width / (float)rt.height;
            cam.transform.position = at + Vector3.forward * dist;
            cam.transform.LookAt(at);
            var hero = Shader.GetGlobalVector(Hero);
            Shader.SetGlobalVector(Hero, Vector4.zero);
            Shader.SetGlobalFloat(Stage, 1);
            Shader.SetGlobalVector(Key, key.normalized);
            cam.Render();
            Shader.SetGlobalFloat(Stage, 0);
            Shader.SetGlobalVector(Hero, hero);
            a.go.SetActive(false);
        }

        /// Where an eye is in the picture just taken, 0..1.
        public Vector2 Spot(Actor a, bool left)
        {
            var e = left ? a.eyeL : a.eyeR;
            if (!e) return new Vector2(0.5f, 0.5f);
            var v = cam.WorldToViewportPoint(e.position);
            return new Vector2(v.x, v.y);
        }
    }
}
