using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Holes and cuts of one body, handed to the character shader.
    /// They are stored in rest-pose space (baked into the mesh), so they stay in place while the body moves.
    public class Flesh
    {
        const int Holes = 16, Cuts = 6;
        static readonly int IdHoles = Shader.PropertyToID("_Holes"), IdCuts = Shader.PropertyToID("_Cuts"),
            IdCount = Shader.PropertyToID("_GoreCount"), IdTint = Shader.PropertyToID("_BaseColor");
        readonly SkinnedMeshRenderer[] skins;
        readonly Dictionary<(int, int), Color> tints = new Dictionary<(int, int), Color>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] holes = new Vector4[Holes * 2], cuts = new Vector4[Cuts * 2];
        int n, next, c, keep;
        bool dirty = true;

        public Flesh(SkinnedMeshRenderer[] s) { skins = s; }

        /// The same wounds on a copy of the body, which then keeps only one region.
        public Flesh(SkinnedMeshRenderer[] s, Flesh from, Vector4 a, Vector4 b) : this(s)
        {
            from.holes.CopyTo(holes, 0);
            from.cuts.CopyTo(cuts, 0);
            n = from.n;
            next = from.next;
            c = from.c;
            foreach (var t in from.tints) tints[t.Key] = t.Value;
            Cut(a, b);
            keep = c;
        }

        public void Tint(Renderer r, int slot, Color col)
        {
            int i = System.Array.IndexOf(skins, r);
            if (i >= 0)
            {
                tints[(i, slot)] = col;
                dirty = true;
            }
        }

        public void Hole(Vector3 at, Vector3 dir, float radius, float depth)
        {
            holes[next * 2] = new Vector4(at.x, at.y, at.z, radius);
            holes[next * 2 + 1] = new Vector4(dir.x, dir.y, dir.z, depth);
            next = (next + 1) % Holes;
            n = Mathf.Min(n + 1, Holes);
            dirty = true;
        }

        /// Removes everything with dot(p, a.xyz) > a.w and dot(p, b.xyz) > b.w.
        /// What lies on the ground casts next to no shadow, yet drawing it costs as much as the body itself.
        public static void NoShadow(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Cut(Vector4 a, Vector4 b)
        {
            if (c == Cuts) return;
            cuts[c * 2] = a;
            cuts[c * 2 + 1] = b;
            c++;
            dirty = true;
        }

        public void Flush()
        {
            if (!dirty) return;
            dirty = false;
            for (int i = 0; i < skins.Length; i++)
                for (int s = 0; s < skins[i].sharedMaterials.Length; s++)
                {
                    block.Clear();
                    if (tints.TryGetValue((i, s), out var col)) block.SetColor(IdTint, col);
                    block.SetVectorArray(IdHoles, holes);
                    block.SetVectorArray(IdCuts, cuts);
                    block.SetVector(IdCount, new Vector4(n, c, keep, 0));
                    skins[i].SetPropertyBlock(block, s);
                }
        }
    }

    /// A piece cut off a zombie: a copy of the whole body that draws and simulates only that piece.
    public class Gib : MonoBehaviour
    {
        /// Pieces that still lie about.
        public static readonly List<Gib> All = new List<Gib>();
        /// Whose it was.
        public Zombie owner;
        Rigidbody[] own;
        float born;
        bool hold;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// In her hand, or thrown: it does not freeze meanwhile.
        public void Hold(bool on)
        {
            hold = on;
            born = Time.time;
            foreach (var r in own)
                if (r) r.detectCollisions = !on;
        }

        public static Gib Make(Zombie z, int[] parts, Vector4 a, Vector4 b, Vector3 velocity, float spin)
        {
            var src = z.anim.transform;
            var g = Instantiate(z.anim.gameObject, src.position, src.rotation);
            g.name = "Gib";
            DestroyImmediate(g.GetComponent<Animator>());
            Rigidbody[] was = src.GetComponentsInChildren<Rigidbody>(true), now = g.GetComponentsInChildren<Rigidbody>(true);
            var map = new Rigidbody[z.bodies.Length];
            var mine = new bool[map.Length];
            for (int i = 0; i < map.Length; i++)
            {
                map[i] = now[System.Array.IndexOf(was, z.bodies[i])];
                mine[i] = System.Array.IndexOf(parts, i) >= 0 && !z.Gone(i);
            }
            for (int i = 0; i < map.Length; i++)
            {
                var j = map[i].GetComponent<Joint>();
                if (j && (!mine[i] || i == parts[0])) DestroyImmediate(j);
            }
            var keep = new List<Rigidbody>();
            for (int i = 0; i < map.Length; i++)
            {
                if (mine[i])
                {
                    keep.Add(map[i]);
                    continue;
                }
                foreach (var c in map[i].GetComponents<Collider>()) DestroyImmediate(c);
                DestroyImmediate(map[i]);
            }
            // All the other bones follow the piece, so no triangle at the cut stretches back to where the body stood.
            var top = map[parts[0]].transform;
            var up = top.parent;
            while (up != g.transform && up.parent != g.transform) up = up.parent;
            top.SetParent(g.transform, true);
            if (up != g.transform) up.SetParent(top, true);
            foreach (var (gear, on) in z.Gear)
                if (gear && (System.Array.IndexOf(parts, on) < 0 || gear == z.blade))
                    foreach (var t in g.GetComponentsInChildren<Transform>(true))
                        if (t && t.name == gear.name)
                        {
                            DestroyImmediate(t.gameObject);
                            break;
                        }
            // Only a piece with the head on it needs the face and the hair: these are half of the drawing cost.
            if (System.Array.IndexOf(parts, 2) < 0)
                foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (!s.name.StartsWith("Body")) DestroyImmediate(s.gameObject);
            foreach (var r in keep)
            {
                r.isKinematic = false;
                r.gameObject.layer = Layers.Ragdoll;
                r.maxDepenetrationVelocity = 3;
                r.linearVelocity = velocity + Random.insideUnitSphere * 0.5f;
            }
            keep[0].angularVelocity = Random.onUnitSphere * spin;
            new Flesh(g.GetComponentsInChildren<SkinnedMeshRenderer>(true), z.Flesh, a, b).Flush();
            var gib = g.AddComponent<Gib>();
            gib.own = keep.ToArray();
            gib.born = Time.time;
            gib.owner = z;
            Gore.I.Keep(g);
            return gib;
        }

        public Transform Root => own[0].transform;
        bool flat, still;

        void Update()
        {
            if (hold || still && Time.time > born + 6.5f) return;
            still = false;
            if (!flat && Time.time > born + 2.5f)
            {
                flat = true;
                Flesh.NoShadow(gameObject);
            }
            if (Time.time < born + 6) return;
            foreach (var r in own)
            {
                r.isKinematic = true;
                r.detectCollisions = false;
            }
            still = true;
        }
    }
}
