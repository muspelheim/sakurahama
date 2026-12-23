using UnityEngine;
using UnityEngine.Rendering;

namespace Street
{
    /// Coloured afterimages of a dash, and the flame of anger around her. Runs after her arms are posed.
    [DefaultExecutionOrder(100)] public class Aura : MonoBehaviour
    {
        class Ghost
        {
            public GameObject go;
            public MeshRenderer[] parts;
            public Mesh[] mesh;
            public float born = -9;
            public Color tint;
        }

        readonly Ghost[] ghosts = new Ghost[9];
        SkinnedMeshRenderer[] skins, flames;
        MaterialPropertyBlock block;
        int next;
        float trailUntil = -9, trailAt, heat;
        Color flameTint;
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        const float Life = 0.42f;
        static readonly Color[] Rainbow = { new Color(1, 0.35f, 0.62f), new Color(1, 0.72f, 0.25f), new Color(0.35f, 0.95f, 0.85f),
            new Color(0.45f, 0.55f, 1) };
        /// 0 = calm, 1 = burning.
        public float Burn;
        public Color BurnTint = new Color(1, 0.28f, 0.45f);

        void Start()
        {
            block = new MaterialPropertyBlock();
            skins = Player.I.skins;
            flames = new SkinnedMeshRenderer[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                var s = skins[i];
                if (s.name.StartsWith("Face")) continue;
                var g = new GameObject("Flame") { layer = Layers.Player };
                g.transform.SetParent(transform, false);
                var f = flames[i] = g.AddComponent<SkinnedMeshRenderer>();
                f.sharedMesh = s.sharedMesh;
                f.bones = s.bones;
                f.rootBone = s.rootBone;
                f.localBounds = s.localBounds;
                f.shadowCastingMode = ShadowCastingMode.Off;
                f.receiveShadows = false;
                f.sharedMaterials = Fill(Fx.I.flameMat, s.sharedMesh.subMeshCount);
                f.enabled = false;
            }
        }

        static Material[] Fill(Material m, int n)
        {
            var a = new Material[n];
            for (int i = 0; i < n; i++) a[i] = m;
            return a;
        }

        /// Leaves an afterimage every few hundredths of a second.
        public void Trail(float seconds)
        {
            trailUntil = Clock.Field + seconds;
            trailAt = Clock.Field;
        }

        void Snap()
        {
            var g = ghosts[next % ghosts.Length];
            if (g == null)
            {
                g = ghosts[next % ghosts.Length] = new Ghost { go = new GameObject("Afterimage"),
                    parts = new MeshRenderer[skins.Length], mesh = new Mesh[skins.Length] };
                for (int i = 0; i < skins.Length; i++)
                {
                    var o = new GameObject("Part") { layer = Layers.Player };
                    o.transform.SetParent(g.go.transform, false);
                    g.mesh[i] = new Mesh();
                    o.AddComponent<MeshFilter>().sharedMesh = g.mesh[i];
                    var r = g.parts[i] = o.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.sharedMaterials = Fill(Fx.I.ghostMat, skins[i].sharedMesh.subMeshCount);
                }
            }
            for (int i = 0; i < skins.Length; i++)
            {
                skins[i].BakeMesh(g.mesh[i], true);
                g.parts[i].transform.SetPositionAndRotation(skins[i].transform.position, skins[i].transform.rotation);
            }
            g.tint = Rainbow[next % Rainbow.Length];
            g.born = Clock.Field;
            g.go.SetActive(true);
            next++;
        }

        void LateUpdate()
        {
            if (Clock.Field < trailUntil && Clock.Field >= trailAt)
            {
                trailAt = Clock.Field + 0.045f;
                Snap();
            }
            foreach (var g in ghosts)
            {
                if (g == null || !g.go.activeSelf) continue;
                float t = (Clock.Field - g.born) / Life;
                if (t >= 1)
                {
                    g.go.SetActive(false);
                    continue;
                }
                var c = g.tint;
                c.a = (1 - t) * (1 - t) * 0.75f;
                block.SetColor(Tint, c);
                foreach (var r in g.parts) r.SetPropertyBlock(block);
            }
            heat = Mathf.MoveTowards(heat, Player.I.Dead ? 0 : Burn, Clock.Delta * 3);
            flameTint = BurnTint;
            flameTint.a = heat * (Player.I.Fury.On ? 0.75f : Mathf.Lerp(0.5f, 0.13f, Player.I.rig.Zoom));
            block.SetColor(Tint, flameTint);
            foreach (var f in flames)
                if (f)
                {
                    bool on = heat > 0.01f;
                    if (f.enabled != on) f.enabled = on;
                    if (on) f.SetPropertyBlock(block);
                }
        }
    }
}
