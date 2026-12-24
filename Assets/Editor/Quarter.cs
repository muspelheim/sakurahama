using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Everything off the main street: the lanes behind the shops, the roofs with their ladders and wires, the market square and the station.
    public partial class StreetMaker
    {
        /// One shop of the two rows, remembered so that ladders, wires and links find its roof.
        class House
        {
            public int side, no, floors;
            public float z0, z1, top;
            public bool flat;
            public float Mid => (z0 + z1) / 2;
            /// Height of the roof so many metres behind the shop front.
            public float Roof(float depth) => flat ? top : top - 0.05f + Rise * (1 - Mathf.Abs(depth - 3.5f) / 4.15f);
        }

        const float Rise = 1.55f, High = 24;
        readonly List<House> houses = new List<House>();
        readonly List<(int side, float z)> alleys = new List<(int, float)>();
        readonly List<(Vector3 from, Vector3 to, float width, int area, bool both)> ways = new List<(Vector3, Vector3, float, int, bool)>();
        /// Its own dice: the main street stays the way it was.
        readonly System.Random q = new System.Random(77);
        float Q(float a, float b) => a + (float)q.NextDouble() * (b - a);
        static readonly Color Concrete = C(0xCFCBC0), Rust = C(0x8A5A44), Mint = C(0x7FB8A8);
        Material lampGlow, redLamp;
        Mesh gable;

        void Quarter()
        {
            lampGlow = Mats.Toon("LampGlow", null, C(0xFFF6DC), 0, 1.2f);
            redLamp = Mats.Toon("Lantern", null, C(0xF0502E), 0, 0.45f);
            foreach (var h in houses) Rear(h);
            foreach (int s in new[] { -1, 1 }) Lane(s);
            Ends();
            Market();
            Station();
            Ladders();
            Wires();
            Far();
        }

        // ---- roofs
        /// The solid shape of a shop: walls up to the eaves, then the roof she walks on. No floor inside for anybody to stand on.
        void Shell(House h)
        {
            float x = h.side * (Front + 3.5f), w = h.z1 - h.z0;
            Solid(V(x, h.top / 2, h.Mid), V(7, h.top, w));
            var v = colliders.GetChild(colliders.childCount - 1).gameObject.AddComponent<NavMeshModifierVolume>();
            v.center = V(0, -0.7f, 0);
            v.size = V(7, h.top + 0.4f, w);
            v.area = 1;
            if (h.flat)
            {
                foreach (float d in new[] { 0.08f, 6.92f }) Rail(V(h.side * (Front + d), h.top + 0.35f, h.Mid), V(0.16f, 0.7f, w));
                float tank = h.side > 0 ? h.z1 - w * 0.8f : h.z0 + w * 0.8f;
                Rail(V(h.side * (Front + 2), h.top + 0.75f, tank), V(1, 1.5f, 1));
                return;
            }
            if (!gable) gable = Prism();
            var g = new GameObject("Roof").transform;
            g.SetParent(colliders, false);
            g.SetPositionAndRotation(V(x, h.top - 0.05f, h.Mid), Quaternion.identity);
            g.localScale = V(8.3f, Rise, w + 0.06f);
            var c = g.gameObject.AddComponent<MeshCollider>();
            c.sharedMesh = gable;
            c.convex = true;
        }

        void Rail(Vector3 c, Vector3 s)
        {
            Solid(c, s);
            colliders.GetChild(colliders.childCount - 1).gameObject.layer = Layers.Thin;
        }

        /// A ridge along z, one metre each way.
        static Mesh Prism()
        {
            var m = new Mesh { name = "Gable" };
            m.vertices = new[] { V(-0.5f, 0, -0.5f), V(0.5f, 0, -0.5f), V(0, 1, -0.5f), V(-0.5f, 0, 0.5f), V(0.5f, 0, 0.5f),
                V(0, 1, 0.5f) };
            m.triangles = new[] { 0, 2, 1, 3, 4, 5, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 4, 0, 1, 4, 0, 4, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            const string path = "Assets/Art/Meshes/Gable.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        House Next(House h, int d) => houses.FirstOrDefault(o => o.side == h.side && o.no == h.no + d);
        static bool Apart(House a, House b) => Mathf.Abs(b.z0 - a.z1) > 1;

        void Ladders()
        {
            int n = 0;
            const float deep = 5.4f, stair = 5.0f;
            foreach (var (side, z) in alleys)
            {
                var before = houses.Last(h => h.side == side && h.z1 < z + 0.5f);
                var after = houses.First(h => h.side == side && h.z0 > z + 1);
                bool up = after.floors == 2;
                var on = up ? after : before;
                float wall = up ? after.z0 : before.z1, x = side * (Front + deep);
                Climbable(V(x, Curb, wall), on.Roof(deep), V(0, 0, up ? -1 : 1), n++);
                // Over the alley: a jump there and back, or only down when the other side is a floor higher.
                foreach (float d in new[] { 2.2f, 4.8f })
                {
                    Vector3 a = V(side * (Front + d), before.Roof(d), before.z1 - 0.75f),
                        b = V(side * (Front + d), after.Roof(d), after.z0 + 0.75f);
                    if (before.floors == after.floors)
                        ways.Add((a, b, 1.2f, Town.Hop, true));
                    else if (a.y > b.y)
                        ways.Add((a, b, 1.2f, Town.Hop, false));
                    else ways.Add((b, a, 1.2f, Town.Hop, false));
                }
            }
            // The last row before the sea has its ladder on the end wall.
            foreach (int side in new[] { -1, 1 })
            {
                var end = houses.Last(h => h.side == side);
                Climbable(V(side * (Front + deep), 0, end.z1), end.Roof(deep), V(0, 0, 1), n++);
            }
            foreach (var h in houses)
            {
                var o = Next(h, 1);
                if (o != null && !Apart(h, o))
                {
                    if (h.floors != o.floors)
                    {
                        var low = h.floors < o.floors ? h : o;
                        float wall = low == h ? h.z1 : o.z0;
                        Climbable(V(h.side * (Front + stair), low.Roof(stair), wall), (low == h ? o : h).Roof(stair),
                            V(0, 0, low == h ? -1 : 1), n++);
                        foreach (float d in new[] { 1.9f, 3.4f })
                            ways.Add((V(h.side * (Front + d), (low == h ? o : h).Roof(d), wall + (low == h ? 0.75f : -0.75f)),
                                V(h.side * (Front + d), low.Roof(d), wall + (low == h ? -1.1f : 1.1f)), 1, Town.Hop, false));
                    }
                    else if (h.flat != o.flat)
                        foreach (float d in new[] { 1.7f, 5.3f })
                            ways.Add((V(h.side * (Front + d), h.Roof(d), h.z1 - 0.7f), V(h.side * (Front + d), o.Roof(d), o.z0 + 0.7f),
                                0.8f, Town.Hop, true));
                }
                // Over the edge: nobody takes the stairs down when lunch is on the pavement.
                ways.Add((V(h.side * (Front + 0.9f), h.Roof(0.9f), h.Mid + 1), V(h.side * (Front - 1.4f), Curb, h.Mid + 1), 1.5f,
                    Town.Plunge, false));
                ways.Add((V(h.side * (Front + 6.1f), h.Roof(6.1f), h.Mid - 1), V(h.side * (Town.Back + 1.4f), 0, h.Mid - 1), 1.5f,
                    Town.Plunge, false));
            }
        }

        /// A ladder on a wall: from the foot straight up to 'top'; 'n' points away from the wall.
        void Climbable(Vector3 foot, float top, Vector3 n, int i)
        {
            var k = new Kit();
            Vector3 side = Vector3.Cross(Vector3.up, n), c = foot + n * 0.13f;
            float h = top - foot.y;
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(paint, c + side * (s * 0.23f), c + side * (s * 0.23f) + Vector3.up * (h + 0.95f), 0.026f, 0.026f, 8, Vermilion);
                k.Tube(paint, c + side * (s * 0.23f) + Vector3.up * (h + 0.95f),
                    c + side * (s * 0.23f) + Vector3.up * (h + 0.75f) - n * 0.7f, 0.026f, 0.026f, 8, Vermilion);
                for (float y = 0.6f; y < h; y += 1.6f)
                    k.Box(paint, c + side * (s * 0.23f) + Vector3.up * y - n * 0.06f, V(0.05f, 0.05f, 0.05f) + Abs(n) * 0.12f, Steel);
            }
            for (float y = 0.32f; y < h + 0.05f; y += Ladder.Rung)
                k.Tube(paint, c - side * 0.23f + Vector3.up * y, c + side * 0.23f + Vector3.up * y, 0.018f, 0.018f, 7, Yellow);
            // A small green sign: this way up.
            k.Box(paint, c + side * 0.62f + Vector3.up * 1.9f - n * 0.08f, V(0.03f, 0.42f, 0.03f) + Abs(side) * 0.42f, C(0x1F8A4C));
            var arrow = c + side * 0.62f + Vector3.up * 1.9f - n * 0.05f;
            foreach (int s in new[] { -1, 1 })
                k.Tube(paint, arrow + Vector3.up * 0.13f, arrow + side * (s * 0.12f) + Vector3.up * 0.01f, 0.022f, 0.022f, 6, Color.white);
            k.Tube(paint, arrow + Vector3.up * 0.12f, arrow - Vector3.up * 0.14f, 0.022f, 0.022f, 6, Color.white);
            var g = k.Emit("Ladder " + i, root);
            var l = g.AddComponent<Ladder>();
            l.foot = foot + n * 0.42f;
            l.head = V(foot.x, top, foot.z) - n * 0.75f;
            l.away = n;
            ways.Add((foot + n * 0.75f, V(foot.x, top, foot.z) - n * 0.8f, 0.6f, Town.Climb, true));
        }

        static Vector3 Abs(Vector3 v) => V(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        void Wires()
        {
            House H(int side, int no) => houses.First(h => h.side == side && h.no == no);
            House r5 = H(1, 5), l5 = H(-1, 5), r9 = H(1, 9), l1 = H(-1, 1);
            const float up = 2.75f;
            var over = houses.Where(h => h.side < 0 && h.floors == 2).OrderBy(h => Mathf.Abs(h.Mid - r5.Mid - 13)).First();
            Rope(V(Front + 0.7f, r5.Roof(0.7f) + up, r5.Mid), V(-Front - 2.4f, over.Roof(2.4f) + 2.2f, over.Mid), 0);
            Rope(V(-Front - 6.2f, l5.Roof(6.2f) + up, l5.Mid), V(-26.5f, 2.5f, 1.5f), 1);
            Rope(V(Front + 6.2f, r9.Roof(6.2f) + up, r9.Mid), V(27, 2.5f, 49.5f), 2);
            Rope(V(-Front - 0.7f, l1.Roof(0.7f) + up, l1.Mid), V(0.6f, 2.5f, -56), 3);
        }

        /// A steel rope with a trolley: masts at both ends, a red flag where it starts.
        void Rope(Vector3 a, Vector3 b, int i)
        {
            var k = new Kit();
            float sag = Vector3.Distance(a, b) * 0.035f;
            Vector3 p = a;
            for (int j = 1; j <= 18; j++)
            {
                var t = Zip.Point(a, b, sag, j / 18f);
                k.Tube(paint, p, t, 0.022f, 0.022f, 6, C(0xF07A24), false);
                p = t;
            }
            foreach (var (e, d) in new[] { (a, (a - b).normalized), (b, (b - a).normalized) })
            {
                float down = e == a ? 2.85f : 2.9f;
                var m = e + Vector3.ProjectOnPlane(d, Vector3.up).normalized * 0.05f;
                k.Tube(paint, m + Vector3.down * down, m + Vector3.up * 0.3f, 0.06f, 0.05f, 9, C(0x3D5C78));
                k.Tube(paint, m + Vector3.up * 0.1f, m + Vector3.ProjectOnPlane(d, Vector3.up).normalized * 1.2f
                    + Vector3.down * (down - 0.4f), 0.012f, 0.012f, 5, Dark);
                k.Ball(paint, m + Vector3.up * 0.32f, Vector3.one * 0.09f, Yellow, 10, 7);
            }
            k.Box(paint, a + V(0, 0.12f, 0) + Vector3.Cross(Vector3.up, (b - a).normalized) * 0.28f, V(0.5f, 0.3f, 0.02f),
                Vermilion, Quaternion.LookRotation(Vector3.ProjectOnPlane(b - a, Vector3.up)));
            var z = k.Emit("Zip line " + i, root).AddComponent<Zip>();
            z.a = a;
            z.b = b;
            z.sag = sag;
            var hook = new Kit();
            hook.Tube(paint, V(-0.05f, 0, 0), V(0.05f, 0, 0), 0.06f, 0.06f, 12, Steel);
            hook.Tube(paint, V(0, 0, 0), V(0, -0.24f, 0), 0.012f, 0.012f, 6, Dark);
            hook.Tube(paint, V(-0.16f, -0.25f, 0), V(0.16f, -0.25f, 0), 0.02f, 0.02f, 8, Vermilion);
            z.trolley = hook.Emit("Trolley", z.transform, false).transform;
            z.trolley.position = a;
        }

        /// Puts the prepared links on the baked NavMesh. Both ends snap to it; a link without an end is left out.
        public void Link()
        {
            var old = root.Find("Links");
            if (old) Object.DestroyImmediate(old.gameObject);
            var all = new GameObject("Links").transform;
            all.SetParent(root, false);
            int lost = 0;
            foreach (var (from, to, width, area, both) in ways)
            {
                if (!NavMesh.SamplePosition(from, out var a, 0.9f, -1) || !NavMesh.SamplePosition(to, out var b, 0.9f, -1))
                {
                    lost++;
                    Debug.Log($"[Street] no link {from} > {to} ({area})");
                    continue;
                }
                var l = new GameObject("Link").AddComponent<NavMeshLink>();
                l.transform.SetParent(all, false);
                l.startPoint = a.position;
                l.endPoint = b.position;
                l.width = width;
                l.area = area;
                l.bidirectional = both;
            }
            Debug.Log($"[Street] {ways.Count - lost} links, {lost} lost");
        }

        // ---- the back of the shops
        void Rear(House h)
        {
            float w = h.z1 - h.z0, D = 7;
            var k = new Kit { M = Matrix4x4.TRS(V(h.side * Front, 0, h.side > 0 ? h.z1 : h.z0),
                Quaternion.LookRotation(V(h.side, 0, 0)), Vector3.one) };
            float door = w * Q(0.25f, 0.4f), win = w * Q(0.66f, 0.76f);
            // Back door with a lamp, a grille window, a meter and pipes.
            k.Box(paint, V(door, 1.1f, D + 0.03f), V(1.06f, 2.2f, 0.08f), Dark);
            k.Box(paint, V(door, 1.06f, D + 0.06f), V(0.92f, 2.08f, 0.08f), C(new[] { 0x5F7D8C, 0x8C6A52, 0x6F8F72, 0xA85A48 }[q.Next(4)]));
            k.Ball(paint, V(door + 0.34f, 1.05f, D + 0.13f), Vector3.one * 0.04f, Steel, 8, 6);
            k.Box(paint, V(door, 2.42f, D + 0.32f), V(1.4f, 0.06f, 0.62f), Color.Lerp(Rust, Steel, Q(0, 1)));
            k.Box(paint, V(door - 0.75f, 2.1f, D + 0.08f), V(0.16f, 0.22f, 0.12f), Dark);
            k.Ball(lampGlow, V(door - 0.75f, 2.0f, D + 0.12f), Vector3.one * 0.075f, null, 10, 8);
            k.Quad(Mats.Toon("Window" + h.no % 2, "window" + h.no % 2, null, 0, 0, 0.3f), V(win, 1.75f, D + 0.03f), Vector3.forward,
                Vector3.up, 1.3f, 0.95f);
            for (int i = 0; i < 7; i++)
                k.Tube(paint, V(win - 0.6f + i * 0.2f, 1.26f, D + 0.09f), V(win - 0.6f + i * 0.2f, 2.24f, D + 0.09f), 0.012f, 0.012f, 5,
                    Dark);
            k.Box(paint, V(win + 1.1f, 1.2f, D + 0.08f), V(0.34f, 0.46f, 0.18f), C(0xB9C3CC));
            k.Tube(paint, V(win + 1.1f, 0, D + 0.08f), V(win + 1.1f, 1.0f, D + 0.08f), 0.022f, 0.022f, 6, Steel);
            k.Tube(paint, V(0.22f, 0, D + 0.09f), V(0.22f, h.top - 0.1f, D + 0.09f), 0.05f, 0.05f, 8, Color.Lerp(Steel, Rust, Q(0, 0.6f)));
            // The unit that hums all night.
            Vector3 ac = V(w * 0.5f, 0.42f, D + 0.32f);
            k.Box(paint, ac, V(0.86f, 0.62f, 0.34f), C(0xDDE2E4));
            k.Tube(paint, ac + V(-0.1f, 0, 0.17f), ac + V(-0.1f, 0, 0.19f), 0.23f, 0.23f, 16, C(0x7D8994));
            for (int i = 1; i < 4; i++) k.Ring(paint, ac + V(-0.1f, 0, 0.195f), Vector3.forward, i * 0.06f, 0.007f, Dark, 14);
            if (h.no % 3 == 0)
                foreach (float x in new[] { -0.24f, 0.24f })
                {
                    Vector3 b = V(win + x, 0, D + 0.34f);
                    k.Tube(paint, b, b + Vector3.up * 1.05f, 0.17f, 0.17f, 14, C(0xB4BCC4));
                    k.Ball(paint, b + Vector3.up * 1.05f, V(0.17f, 0.07f, 0.17f), C(0xB4BCC4), 14, 6);
                    k.Tube(paint, b + Vector3.up * 1.1f, b + Vector3.up * 1.2f, 0.04f, 0.04f, 8, Dark);
                }
            for (int f = 1; f < h.floors; f++)
            {
                float y = 3.2f + 2.75f * (f - 1);
                for (int i = 0; i < 2; i++)
                {
                    float x = w * (0.28f + 0.42f * i);
                    k.Quad(Mats.Toon("Window" + (h.no + i + f) % 2, "window" + (h.no + i + f) % 2, null, 0, 0, 0.3f),
                        V(x, y + 1.55f, D + 0.03f), Vector3.forward, Vector3.up, 1.5f, 1.15f);
                    k.Box(paint, V(x, y + 0.94f, D + 0.09f), V(1.7f, 0.07f, 0.2f), Cream);
                    if ((h.no + i + f) % 3 != 0) continue;
                    // Bedding out to dry.
                    k.Tube(paint, V(x - 0.8f, y + 1.0f, D + 0.45f), V(x + 0.8f, y + 1.0f, D + 0.45f), 0.02f, 0.02f, 6, Steel);
                    foreach (int d in new[] { -1, 1 })
                        k.Tube(paint, V(x + d * 0.7f, y + 1.0f, D), V(x + d * 0.7f, y + 1.0f, D + 0.47f), 0.015f, 0.015f, 5, Steel);
                    k.Box(paint, V(x, y + 0.72f, D + 0.47f), V(1.15f, 0.66f, 0.09f), C(new[] { 0xF7F3E8, 0xBFD8EA, 0xF4C9D4 }[q.Next(3)]));
                }
            }
            if (h.no % 4 == 2)
            {
                // A red lantern: somebody drinks here.
                Vector3 c = V(door + 0.85f, 2.05f, D + 0.35f);
                k.Tube(paint, c + V(0, 0.3f, -0.3f), c + V(0, 0.42f, 0), 0.012f, 0.012f, 5, Dark);
                k.Ball(redLamp, c, V(0.2f, 0.28f, 0.2f), null, 14, 10);
                foreach (float y in new[] { -0.27f, 0.27f })
                    k.Tube(paint, c + V(0, y - 0.02f, 0), c + V(0, y + 0.02f, 0), 0.1f, 0.1f, 12, Black);
                k.Quad(Mats.Toon("Noren", "noren", Color.white, 0, 0, 0, true), V(door, 1.85f, D + 0.2f), Vector3.forward, Vector3.up,
                    1.1f, 0.7f);
            }
            k.Emit($"Rear {(h.side > 0 ? "R" : "L")}{h.no:D2}", root);
        }

        // ---- lanes
        /// A strip of the outer wall: what is seen is two metres of concrete blocks, what stops her is much higher.
        void Fence(Kit k, float x, int s, float z0, float z1, bool see = true)
        {
            float len = z1 - z0, z = (z0 + z1) / 2;
            Block(V(s * (x + 0.5f), High / 2, z), V(1, High, len));
            if (!see) return;
            k.Box(plaster, V(s * (x + 0.1f), 1.05f, z), V(0.2f, 2.1f, len), Concrete);
            k.Box(paint, V(s * (x + 0.1f), 2.14f, z), V(0.3f, 0.09f, len + 0.04f), C(0x8D8F8C));
            for (float y = 0.42f; y < 2; y += 0.42f) k.Box(paint, V(s * (x - 0.002f), y, z), V(0.01f, 0.018f, len), C(0xA6A49C));
            for (float t = z0 + 1.6f; t < z1 - 0.5f; t += 3.2f)
                k.Box(paint, V(s * (x + 0.03f), 1.05f, t), V(0.3f, 2.1f, 0.24f), C(0xBDB9AE));
        }

        void Lane(int s)
        {
            var k = new Kit();
            const float X = Town.Lane, B = Town.Back;
            float mid = s * (X + B) / 2;
            k.Quad(asphalt, V(mid, 0.004f, 0.5f), Vector3.up, Vector3.forward, X - B + 0.1f, 121);
            k.Box(paint, V(s * (B + 0.28f), 0.012f, 0), V(0.34f, 0.02f, 107), C(0x9FA6A8));
            for (float z = -53; z < 53; z += 0.9f)
                k.Box(paint, V(s * (B + 0.28f), 0.024f, z), V(0.24f, 0.01f, 0.05f), C(0x5B656C));
            if (s < 0)
            {
                Fence(k, X, s, -61, -4.2f);
                Fence(k, X, s, 4.2f, 62);
                Fence(k, X, s, 62, Town.Sea, false);
            }
            else
            {
                Fence(k, X, s, -61, 43.5f);
                Fence(k, X, s, 54.5f, 57);
            }
            // Lines across with somebody's laundry, crates and bins along the far wall.
            for (float z = -46; z < 50; z += Q(8, 12))
            {
                float y = Q(3.4f, 4.4f);
                if (z > -8 && z < 8 && s < 0) continue;
                k.Tube(paint, V(s * B, y + 0.3f, z), V(s * (X + 0.2f), y, z + 0.4f), 0.01f, 0.01f, 4, C(0x1E2A3A), false);
                for (int i = 0; i < 4; i++)
                {
                    float t = 0.18f + i * 0.2f;
                    var c = V(Mathf.Lerp(s * B, s * X, t), Mathf.Lerp(y + 0.3f, y, t) - 0.38f, z + 0.4f * t);
                    k.Box(paint, c, V(0.5f, 0.72f, 0.02f), C(new[] { 0xF7F3E8, 0x9FC6E0, 0xF2B8C6, 0xF4E3A8, 0xB9D9B0 }[q.Next(5)]));
                }
            }
            foreach (float z in new[] { -47f, -27, -13, 17, 33 })
            {
                float x = s * (X - 0.42f);
                if (q.Next(2) == 0)
                    for (int i = 0; i < 3; i++)
                    {
                        k.Box(paint, V(x, 0.18f + i * 0.34f, z), V(0.5f, 0.32f, 0.72f), i % 2 == 0 ? Yellow : C(0xD4302A));
                        k.Box(paint, V(x, 0.18f + i * 0.34f, z), V(0.52f, 0.1f, 0.4f), Dark);
                    }
                else
                    foreach (float d in new[] { -0.4f, 0.4f })
                    {
                        k.Tube(paint, V(x, 0, z + d), V(x, 0.86f, z + d), 0.24f, 0.3f, 14, d < 0 ? C(0x2E6FA8) : C(0x4C8F5A));
                        k.Tube(paint, V(x, 0.86f, z + d), V(x, 0.93f, z + d), 0.32f, 0.3f, 14, Dark);
                    }
                Rail(V(x, 0.5f, z), V(0.6f, 1, 1.3f));
                k.Clump(bush, V(s * (X - 0.2f), 0.4f, z + 4), V(0.25f, 0.35f, 0.9f), 18, 0.5f, V(s * (X - 0.2f), 0, z + 4), q, 0.4f);
            }
            var old = k.M;
            k.M = Matrix4x4.TRS(V(s * (X - 0.02f), 0, 0), Quaternion.LookRotation(V(s, 0, 0)), Vector3.one);
            Bike(k, V(-s * -38f, 0, -0.45f), C(0x2E9A93));
            Bike(k, V(-s * 25f, 0, -0.45f), C(0xC94F3D));
            Vending(k, V(-s * (s < 0 ? -21.5f : 6), 0, -0.45f));
            k.M = old;
            // Poles with a lamp: the only light back here.
            for (float z = -50; z < 54; z += 17)
            {
                if (s < 0 && Mathf.Abs(z) < 6) z = 7;
                var b = V(s * (X - 0.3f), 0, z);
                k.Tube(paint, b, b + Vector3.up * 8, 0.14f, 0.1f, 10, C(0x8F9BA8));
                k.Tube(paint, b + Vector3.up * 4.7f, b + V(-s * 1.0f, 4.9f, 0), 0.03f, 0.025f, 6, C(0x3D5C78));
                k.Ball(lampGlow, b + V(-s * 1.05f, 4.82f, 0), V(0.2f, 0.1f, 0.2f), null, 12, 8);
                Solid(b + Vector3.up * 2, V(0.3f, 4, 0.3f));
            }
            k.Emit(s > 0 ? "Lane R" : "Lane L", root);
            var tree = new[] { TreeMesh("Yard tree A" + s, sakura, true, 40 + s), TreeMesh("Yard tree B" + s, leaves, false, 50 + s) };
            for (float z = -52; z < 60; z += Q(8, 13))
            {
                if (s < 0 && Mathf.Abs(z) < 15 || s > 0 && z > 34) continue;
                var t = Object.Instantiate(tree[q.Next(3) == 0 ? 1 : 0], root);
                t.name = "Yard tree";
                t.transform.position = V(s * (X + Q(1.6f, 2.8f)), 0, z);
                t.transform.rotation = Quaternion.Euler(0, Q(0, 360), 0);
                t.transform.localScale = Vector3.one * Q(0.85f, 1.1f);
                GameObjectNoBatch(t);
            }
            foreach (var t in tree) Object.DestroyImmediate(t);
            foreach (float z in new[] { -56.5f, -31, 32 }) Spawn(V(s * 15.4f, 0, z));
        }

        /// The strips that join the lanes to the street: at the shrine and by the sea, over the rails, as far as the fence.
        void Ends()
        {
            Solid(V(0, -0.5f, -2), V(44, 1, 118));   // street and lanes
            Solid(V(14, -0.5f, 64), V(66, 1, 16));   // the sea side
            Block(V(0, High / 2, -60.65f), V(40, High, 1));
            Block(V(14, High / 2, Town.Sea + 0.5f), V(68, High, 1));
            Block(V(46.5f, High / 2, 65), V(1, High, 16));
            Solid(V(14, 0.03f, Town.Track), V(64, 0.1f, 4.2f));   // ballast
            var k = new Kit();
            k.Quad(asphalt, V(45, -0.01f, 66), Vector3.up, Vector3.forward, 30, 14);
            k.Quad(asphalt, V(-24, -0.01f, 60), Vector3.up, Vector3.forward, 14, 6);
            k.Box(paint, V(60, 0.02f, 66), V(60, 0.05f, 4.4f), C(0xA79F95));
            for (float x = 30; x < 62; x += 0.75f) k.Box(paint, V(x, 0.08f, 66), V(0.24f, 0.1f, 2.5f), C(0x6B5A50));
            foreach (float z in new[] { 65.3f, 66.7f }) k.Box(paint, V(60, 0.15f, z), V(60, 0.12f, 0.08f), Steel);
            for (float x = 29.4f; x <= 60; x += 1.4f) k.Box(paint, V(x, 0.55f, 71), V(0.09f, 1.1f, 0.09f), C(0x2E4A60));
            foreach (float y in new[] { 0.35f, 0.7f, 1.08f }) k.Box(paint, V(44.3f, y, 71), V(32, 0.06f, 0.06f), C(0x2E4A60));
            k.Box(paint, V(45, -1.6f, 72), V(30, 3.1f, 0.6f), C(0xB9BDBD));
            // Where the rails leave the map: striped boards nobody should pass.
            foreach (float x in new[] { -17.7f, 45.9f })
                foreach (float z in new[] { 63f, 69.4f })
                {
                    foreach (float d in new[] { -0.9f, 0.9f }) k.Box(paint, V(x, 0.5f, z + d), V(0.08f, 1, 0.08f), Dark);
                    for (int i = 0; i < 8; i++)
                        k.Box(paint, V(x, 0.85f, z - 1.05f + i * 0.3f), V(0.05f, 0.3f, 0.3f), i % 2 == 0 ? Yellow : Black);
                }
            k.Emit("Sea side", root);
        }

        // ---- the market square
        void Row(string name, Vector3 from, Vector3 into, (float w, int s, int floors, int id)[] list)
        {
            var rot = Quaternion.LookRotation(into);
            Vector3 along = rot * Vector3.right;
            int i = 0;
            foreach (var (w, s, floors, id) in list)
            {
                var k = new Kit { M = Matrix4x4.TRS(from, rot, Vector3.one) };
                Shop(k, w, s, floors, id);
                k.Emit($"{name} {i++}", root);
                float top = 3.2f + 2.75f * (floors - 1);
                var size = Abs(along) * w + Abs(into) * 7 + Vector3.up * High;
                Block(from + along * (w / 2) + into * 3.5f + Vector3.up * (High / 2), size);
                from += along * (w + 0.04f);
            }
        }

        void Market()
        {
            var r = Town.Market;
            float x0 = r.xMin, x1 = r.xMax;
            var k = new Kit();
            k.Quad(paving, V((x0 + x1) / 2, 0.006f, 0), Vector3.up, Vector3.forward, r.width, r.height);
            Solid(V((x0 - 7 + x1 - 4) / 2, -0.5f, 0), V(x1 - x0 + 11, 1, r.height + 4));
            Row("Market north", V(x0, 0, r.yMax), Vector3.forward, new[] { (6.75f, 9, 2, 61), (6.75f, 2, 3, 65), (6.8f, 7, 2, 71) });
            Row("Market south", V(x1, 0, r.yMin), Vector3.back, new[] { (6.75f, 4, 2, 63), (6.75f, 11, 2, 70), (6.8f, 1, 3, 67) });
            // The far side: a stage in the middle, a dark passage left and right of it.
            Row("Market west A", V(x0, 0, -9.9f), Vector3.left, new[] { (5.6f, 8, 2, 73) });
            Row("Market west B", V(x0, 0, 4.3f), Vector3.left, new[] { (5.6f, 5, 2, 75) });
            foreach (int s in new[] { -1, 1 })
            {
                float z = s * 11.2f;
                k.Quad(asphalt, V(x0 - 3.5f, 0.004f, z), Vector3.up, Vector3.forward, 7, 2.6f);
                k.Box(plaster, V(x0 - 7, 3, z), V(0.2f, 6, 2.6f), C(0x8D8878));
                Block(V(x0 - 7.5f, High / 2, z), V(1, High, 2.8f));
                Block(V(x0 - 3.5f, High / 2, s * 13), V(7, High, 1));
                k.Box(plaster, V(x0 - 3.5f, 3, s * 12.55f), V(7, 6, 0.1f), C(0xB9B29E));
                Spawn(V(x0 - 4.5f, 0, z));
            }
            Stage(k, x0);
            // Gate to the lane: a painted arch, readable from both sides.
            var sign = Mats.Toon("Market", "market");
            foreach (int s in new[] { -1, 1 })
            {
                var p = V(x1 - 0.1f, 0, s * 4.05f);
                k.Tube(paint, p, p + Vector3.up * 5.4f, 0.13f, 0.12f, 12, C(0x1C5E9A));
                k.Tube(paint, p, p + Vector3.up * 0.6f, 0.2f, 0.2f, 12, Black);
                k.Ball(redLamp, p + V(0, 3.1f, -s * 0.5f), V(0.24f, 0.32f, 0.24f), null, 14, 10);
                Solid(p + Vector3.up * 2, V(0.34f, 4, 0.34f));
            }
            k.Box(paint, V(x1 - 0.1f, 5.0f, 0), V(0.18f, 1.36f, 8.4f), C(0x174C7C));
            foreach (int d in new[] { -1, 1 })
                k.Quad(sign, V(x1 - 0.1f + d * 0.095f, 5.0f, 0), V(d, 0, 0), Vector3.up, 8.2f, 1.28f);
            // A glass roof on steel legs over the stalls.
            foreach (float x in new[] { -21.5f, -26.8f, -32.1f })
            {
                foreach (int s in new[] { -1, 1 })
                {
                    var p = V(x, 0, s * 7.2f);
                    k.Tube(paint, p, p + Vector3.up * 5.6f, 0.09f, 0.08f, 10, Mint);
                    k.Tube(paint, p + Vector3.up * 4.7f, V(x, 6.0f, s * 5.4f), 0.05f, 0.05f, 7, Mint);
                    Solid(p + Vector3.up * 2, V(0.24f, 4, 0.24f));
                    k.Tube(paint, V(x, 5.6f, s * 7.6f), V(x, 7.0f, 0), 0.06f, 0.06f, 8, Mint);
                }
                k.Tube(paint, V(x, 5.6f, -7.2f), V(x, 5.6f, 7.2f), 0.045f, 0.045f, 7, Mint);
            }
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(paint, V(-20.6f, 5.62f, s * 7.55f), V(-33, 5.62f, s * 7.55f), 0.05f, 0.05f, 7, Mint);
                k.Vert4(glass, V(-20.6f, 5.66f, s * 7.6f), V(-20.6f, 7.06f, 0), V(-33, 7.06f, 0), V(-33, 5.66f, s * 7.6f),
                    Color.white, Vector2.zero, Vector2.one, V(0, 1, s * 0.2f));
            }
            k.Tube(paint, V(-20.4f, 7.06f, 0), V(-33.2f, 7.06f, 0), 0.07f, 0.07f, 8, Mint);
            for (int i = 0; i < 6; i++)
            {
                var c = V(-22 - i * 2.1f, 4.7f, i % 2 == 0 ? -2.4f : 2.4f);
                k.Tube(paint, c + Vector3.up * 0.2f, c + Vector3.up * 1.6f, 0.008f, 0.008f, 4, Dark);
                k.Ball(i % 3 == 0 ? redLamp : lampGlow, c, V(0.2f, 0.24f, 0.2f), null, 12, 9);
            }
            int n = 0;
            foreach (float x in new[] { -24.1f, -29.4f })
                foreach (int s in new[] { -1, 1 }) Stall(k, V(x, 0, s * 5.2f), s, n++);
            for (int i = 0; i < 4; i++)
            {
                var p = V(x1 - 1.3f - i % 2 * 0.9f, 0, i < 2 ? -6.1f - i : 5.1f + i);
                k.Tube(paint, p, p + Vector3.up * 3.5f, 0.03f, 0.03f, 6, Steel);
                k.Quad(Mats.Toon("Nobori" + i, "nobori" + i, null, 0, 0, 0, true), p + V(0, 2.2f, 0.36f), Vector3.right, Vector3.up,
                    0.66f, 2.5f);
            }
            k.Emit("Market square", root);
        }

        /// Fish on ice, under a striped cloth. Low enough to hide behind, too cold to stay long.
        void Stall(Kit k, Vector3 p, int s, int i)
        {
            const float W = 3.2f, D = 1.3f;
            k.Box(wood, p + V(0, 0.42f, 0), V(W, 0.84f, D));
            k.Box(paint, p + V(0, 0.9f, 0), V(W - 0.12f, 0.1f, D - 0.12f), C(0xEAF6FC));
            var cloth = Mats.Toon("Awning" + i % 5, "awning" + i % 5, null, 0, 0, 0, true);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    k.Tube(paint, p + V(x * (W / 2 - 0.05f), 0, z * (D / 2 - 0.05f)),
                        p + V(x * (W / 2 - 0.05f), 2.3f, z * (D / 2 - 0.05f)), 0.03f, 0.03f, 7, Timber);
            foreach (int z in new[] { -1, 1 })
                k.Vert4(cloth, p + V(-W / 2 - 0.2f, 2.25f, z * (D / 2 + 0.35f)), p + V(-W / 2 - 0.2f, 2.65f, 0),
                    p + V(W / 2 + 0.2f, 2.65f, 0), p + V(W / 2 + 0.2f, 2.25f, z * (D / 2 + 0.35f)), Color.white, Vector2.zero,
                    new Vector2(3, 1));
            for (int j = 0; j < 9; j++)
                for (int z = 0; z < 2; z++)
                {
                    var c = p + V(-1.35f + j * 0.34f, 1.0f, -0.26f + z * 0.52f);
                    var col = i == 1 ? C(0xE8542E) : i == 2 ? C(0xF2A0B0) : Color.Lerp(C(0x6F8FAE), C(0xC8D6E2), Q(0, 1));
                    k.Ball(gloss, c, V(0.075f, 0.055f, 0.21f), col, 9, 6);
                    k.Ball(gloss, c + V(0, 0.01f, 0.24f), V(0.07f, 0.02f, 0.05f), col, 6, 4);
                    k.Ball(paint, c + V(0.05f, 0.03f, -0.15f), Vector3.one * 0.016f, Black, 5, 4);
                }
            Rail(p + V(0, 0.5f, 0), V(W, 1, D));
        }

        void Stage(Kit k, float x)
        {
            float cx = x + 1.7f;
            k.Box(wood, V(cx, 0.24f, 0), V(3.4f, 0.48f, 8.4f));
            k.Box(wood, V(cx + 1.95f, 0.12f, 0), V(0.5f, 0.24f, 3));
            Solid(V(cx, 0.24f, 0), V(3.4f, 0.48f, 8.4f));
            Solid(V(cx + 1.95f, 0.12f, 0), V(0.5f, 0.24f, 3));
            k.Box(paint, V(x - 0.15f, 3.1f, 0), V(0.3f, 6.2f, 8.6f), C(0x3A1A4A));
            Block(V(x - 3.5f, High / 2, 0), V(7, High, 8.6f));
            k.Quad(Mats.Toon("Stage", "stage", null, 0, 0.35f), V(x + 0.02f, 3.0f, 0), Vector3.right, Vector3.up, 7.2f, 3.6f);
            for (float z = -4; z <= 4.01f; z += 0.5f) k.Ball(lampGlow, V(x + 0.12f, 5.1f, z), Vector3.one * 0.08f, null, 8, 6);
            foreach (int s in new[] { -1, 1 })
            {
                // Curtains and loudspeakers.
                for (int i = 0; i < 5; i++)
                    k.Tube(paint, V(x + 0.35f, 0.48f, s * (3.75f + i * 0.14f)), V(x + 0.35f, 5.4f, s * (3.7f + i * 0.13f)), 0.11f, 0.09f,
                        8, i % 2 == 0 ? C(0xB0182A) : C(0xD4283A));
                k.Box(paint, V(cx + 0.9f, 1.05f, s * 3.6f), V(0.6f, 1.14f, 0.7f), Black);
                foreach (float y in new[] { 0.78f, 1.3f })
                    k.Tube(paint, V(cx + 1.2f, y, s * 3.6f), V(cx + 1.215f, y, s * 3.6f), 0.22f, 0.2f, 16, C(0x4B5563));
                Rail(V(cx + 0.9f, 1.05f, s * 3.6f), V(0.6f, 1.14f, 0.7f));
            }
            k.Box(paint, V(x + 0.4f, 5.6f, 0), V(0.9f, 0.5f, 8.8f), C(0xD4283A));
        }

        // ---- the station
        void Station()
        {
            var r = Town.Station;
            float x0 = r.xMin, x1 = r.xMax, z0 = r.yMin, zp = 60.6f;
            var k = new Kit();
            k.Quad(paving, V((x0 + x1) / 2, 0.006f, (z0 + zp) / 2), Vector3.up, Vector3.forward, r.width, zp - z0);
            Solid(V((x0 + x1) / 2 + 2.4f, -0.5f, (z0 + 57) / 2 - 1), V(r.width + 6, 1, 57 - z0 + 3));
            Row("Station south", V(x1, 0, z0), Vector3.back, new[] { (7.75f, 3, 2, 81), (7.75f, 10, 3, 85), (7.8f, 6, 2, 83) });
            // The station house: a hall with an open door that leads nowhere good.
            const float gate = 2.6f;
            float cz = 49.5f;
            foreach (int s in new[] { -1, 1 })
            {
                float len = 5.2f, z = cz + s * (gate / 2 + len / 2);
                k.Box(tile, V(x1 + 2.5f, 2.3f, z), V(5, 4.6f, len), C(0xEDE4D0));
                Block(V(x1 + 2.5f, High / 2, z), V(5, High, len));
                k.Quad(Mats.Toon("Window0", "window0", null, 0, 0, 0.3f), V(x1 - 0.02f, 2.0f, z), Vector3.left, Vector3.up, 2.8f, 1.6f);
                k.Box(paint, V(x1 - 0.06f, 0.35f, z), V(0.16f, 0.7f, len), C(0x1E7F86));
                float rest0 = s < 0 ? z0 : z + len / 2, rest1 = s < 0 ? z - len / 2 : zp - 0.1f;
                if (rest1 > rest0 + 0.2f) Yard(k, x1, rest0, rest1);
            }
            k.Box(tile, V(x1 + 2.5f, 3.75f, cz), V(5, 1.7f, gate), C(0xEDE4D0));
            k.Box(paint, V(x1 + 4.6f, 1.45f, cz), V(0.2f, 2.9f, gate), C(0x2B3440));
            k.Quad(paving, V(x1 + 2.5f, 0.008f, cz), Vector3.up, Vector3.forward, 5, gate, C(0x9AA6B2));
            Solid(V(x1 + 2.5f, -0.5f, cz), V(5, 1, gate));
            Block(V(x1 + 5, High / 2, cz), V(1, High, gate + 0.4f));
            Block(V(x1 + 2.5f, High / 2 + 3, cz), V(5, High, gate));
            Spawn(V(x1 + 3, 0, cz));
            k.Vert4(roof, V(x1 - 0.9f, 4.5f, cz - 7.2f), V(x1 + 2.5f, 6.6f, cz - 7.2f), V(x1 + 2.5f, 6.6f, cz + 7.2f),
                V(x1 - 0.9f, 4.5f, cz + 7.2f), C(0xA9C4B4), Vector2.zero, new Vector2(2, 1), V(-0.5f, 1, 0));
            k.Vert4(roof, V(x1 + 6, 4.5f, cz + 7.2f), V(x1 + 2.5f, 6.6f, cz + 7.2f), V(x1 + 2.5f, 6.6f, cz - 7.2f),
                V(x1 + 6, 4.5f, cz - 7.2f), C(0xA9C4B4), Vector2.zero, new Vector2(2, 1), V(0.5f, 1, 0));
            k.Box(paint, V(x1 - 0.5f, 5.55f, cz), V(0.2f, 1.36f, 8.2f), C(0xD8D4C6));
            k.Quad(Mats.Toon("Eki", "eki"), V(x1 - 0.61f, 5.55f, cz), Vector3.left, Vector3.up, 8, 1.25f);
            // The clock stopped when the shift did not.
            k.Tube(paint, V(x1 - 0.5f, 7.1f, cz), V(x1 - 0.62f, 7.1f, cz), 0.62f, 0.62f, 26, Color.white);
            k.Ring(paint, V(x1 - 0.62f, 7.1f, cz), Vector3.right, 0.6f, 0.05f, Dark, 28);
            k.Box(paint, V(x1 - 0.64f, 7.26f, cz), V(0.02f, 0.36f, 0.05f), Dark);
            k.Box(paint, V(x1 - 0.64f, 7.1f, cz - 0.2f), V(0.02f, 0.05f, 0.44f), Dark);
            k.Quad(Mats.Toon("Timetable", "timetable", null, 0, 0.35f), V(x1 - 0.03f, 2.3f, cz - gate / 2 - 0.8f), Vector3.left,
                Vector3.up, 1.3f, 1.3f);
            Platform(k, x0 + 3.2f, 45.8f, zp);
            Plaza(k);
            k.Emit("Station square", root);
        }

        /// A plain wall with posters where there is nothing else.
        void Yard(Kit k, float x, float z0, float z1)
        {
            float z = (z0 + z1) / 2, len = z1 - z0;
            k.Box(plaster, V(x + 0.15f, 1.5f, z), V(0.3f, 3, len), C(0xDDD5C2));
            k.Box(paint, V(x + 0.15f, 3.05f, z), V(0.44f, 0.12f, len), C(0x1E7F86));
            Block(V(x + 3, High / 2, z), V(6, High, len));
            int n = 0;
            for (float t = z0 + 0.9f; t < z1 - 0.5f; t += 1.3f, n++)
                k.Quad(Mats.Toon("Poster" + n % 6, "poster" + n % 6), V(x - 0.02f, 1.5f, t), Vector3.left, Vector3.up, 0.8f, 1.1f);
        }

        /// Between the square and the rails: nearly a metre up, a ramp at the open end, two flights of steps, a roof, a bench, a name.
        void Platform(Kit k, float x0, float x1, float z0)
        {
            const float H = 0.95f, z1 = 64.25f;
            float w = x1 - x0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            k.Box(paint, V(cx, H / 2, cz), V(w, H, z1 - z0), C(0xB9BDB8));
            k.Quad(paving, V(cx, H + 0.004f, cz), Vector3.up, Vector3.forward, w, z1 - z0);
            k.Box(paint, V(cx, H + 0.012f, z1 - 0.55f), V(w, 0.016f, 0.3f), Yellow);
            k.Box(paint, V(cx, H + 0.006f, z1 - 0.1f), V(w, 0.02f, 0.2f), Color.white);
            Solid(V(cx, H / 2, cz), V(w, H, z1 - z0));
            const float run = 4.2f;
            float slope = Mathf.Atan2(H, run) * Mathf.Rad2Deg, l = Mathf.Sqrt(H * H + run * run);
            var tilt = Quaternion.Euler(0, 0, slope);
            Vector3 rc = V(x0 - run / 2, H / 2, cz) - tilt * Vector3.up * 0.1f;
            k.Box(paving, rc, V(l, 0.2f, z1 - z0 - 0.4f), null, tilt);
            var b = new GameObject("Ramp").AddComponent<BoxCollider>();
            b.transform.SetParent(colliders, false);
            b.transform.SetPositionAndRotation(rc, tilt);
            b.size = V(l, 0.2f, z1 - z0 - 0.4f);
            foreach (float x in new[] { 26f, 36f })
            {
                for (int i = 0; i < 4; i++)
                    k.Box(paint, V(x, (4 - i) * H / 5 / 2, z0 - 0.17f - i * 0.34f), V(2.8f, (4 - i) * H / 5, 0.34f), C(0xC9CDC8));
                float len = Mathf.Sqrt(H * H + 1.7f * 1.7f);
                var t = Quaternion.Euler(-Mathf.Atan2(H, 1.7f) * Mathf.Rad2Deg, 0, 0);
                var s = new GameObject("Steps").AddComponent<BoxCollider>();
                s.transform.SetParent(colliders, false);
                s.transform.SetPositionAndRotation(V(x, H / 2, z0 - 0.85f) - t * Vector3.up * 0.1f, t);
                s.size = V(2.8f, 0.2f, len);
            }
            // The roof on one row of posts, all cherry petals and pigeons on top.
            for (float x = x0 + 3; x < x1; x += 6)
            {
                var p = V(x, H, cz + 0.2f);
                k.Tube(paint, p, p + Vector3.up * 3.1f, 0.1f, 0.09f, 10, C(0x1E7F86));
                foreach (int s in new[] { -1, 1 })
                    k.Tube(paint, p + Vector3.up * 2.4f, p + V(0, 3.2f, s * 1.3f), 0.05f, 0.05f, 7, C(0x1E7F86));
                Solid(p + Vector3.up * 1.5f, V(0.26f, 3, 0.26f));
            }
            k.Box(paint, V(cx + 1.2f, H + 3.28f, cz + 0.1f), V(w - 2.6f, 0.12f, 3.5f), C(0xD9DDE0));
            k.Box(paint, V(cx + 1.2f, H + 3.2f, z1 - 0.05f), V(w - 2.5f, 0.34f, 0.08f), C(0x1E7F86));
            var name = Mats.Toon("Ekimei", "ekimei");
            foreach (float x in new[] { 28.5f, 40f })
            {
                foreach (float d in new[] { -0.95f, 0.95f }) k.Box(paint, V(x + d, H + 1.0f, cz - 1.2f), V(0.09f, 2, 0.09f), Steel);
                k.Box(paint, V(x, H + 1.45f, cz - 1.2f), V(2, 1.02f, 0.09f), Color.white);
                foreach (int d in new[] { -1, 1 })
                    k.Quad(name, V(x, H + 1.45f, cz - 1.2f + d * 0.05f), V(0, 0, d), Vector3.up, 1.94f, 0.97f);
                Rail(V(x, H + 1, cz - 1.2f), V(2, 2, 0.14f));
            }
            foreach (float x in new[] { 32.5f, 23.5f })
            {
                for (int i = 0; i < 4; i++)
                {
                    k.Box(paint, V(x - 0.9f + i * 0.6f, H + 0.42f, cz - 1.15f), V(0.5f, 0.06f, 0.46f),
                        C(new[] { 0xE8742C, 0x2E8FB8 }[i % 2]));
                    k.Box(paint, V(x - 0.9f + i * 0.6f, H + 0.7f, cz - 1.38f), V(0.5f, 0.5f, 0.05f),
                        C(new[] { 0xE8742C, 0x2E8FB8 }[i % 2]));
                }
                k.Box(paint, V(x, H + 0.2f, cz - 1.15f), V(2.2f, 0.08f, 0.1f), Dark);
                Rail(V(x, H + 0.4f, cz - 1.2f), V(2.4f, 0.8f, 0.55f));
            }
            Lever(V(x0 - run - 1.4f, 0, z0 + 0.5f));
        }

        /// The signalman went home: whoever pulls this gets an express.
        void Lever(Vector3 p)
        {
            var k = new Kit { M = Matrix4x4.TRS(p, Quaternion.Euler(0, 180, 0), Vector3.one) };
            k.Box(paint, V(0, 0.55f, 0), V(0.8f, 1.1f, 0.5f), C(0xE8E2D0));
            k.Box(paint, V(0, 1.14f, 0), V(0.92f, 0.08f, 0.62f), C(0x1E7F86));
            k.Box(paint, V(0, 0.8f, 0.26f), V(0.56f, 0.3f, 0.02f), Dark);
            foreach (int s in new[] { -1, 1 })
                k.Ball(s < 0 ? redLamp : lampGlow, V(s * 0.16f, 0.8f, 0.28f), Vector3.one * 0.05f, null, 8, 6);
            var g = k.Emit("Signal box", root, false);
            Rail(p + V(0, 0.6f, 0), V(0.8f, 1.2f, 0.5f));
            var h = new Kit();
            h.Tube(paint, V(0, 0, 0), V(0, 0.7f, 0), 0.03f, 0.025f, 8, Steel);
            h.Ball(gloss, V(0, 0.74f, 0), Vector3.one * 0.085f, C(0xD4182C), 12, 8);
            var a = h.Emit("Signal lever", g.transform, false).transform;
            a.position = p + V(-0.24f, 1.18f, 0);
            a.rotation = Quaternion.Euler(-34, 0, 0);
            var sig = g.AddComponent<SignalBox>();
            sig.lever = a;
            sig.at = p + V(0, 0.5f, -1.0f);
        }

        /// Clock pole, taxi rank, flower bed, bicycles: something to run around.
        void Plaza(Kit k)
        {
            var c = V(29, 0, 48.6f);
            k.Tube(paint, c, c + Vector3.up * 0.42f, 2.0f, 2.0f, 28, C(0xC9CDC8));
            k.Tube(paint, c + Vector3.up * 0.42f, c + Vector3.up * 0.44f, 1.75f, 1.75f, 28, C(0x6B5545));
            for (int i = 0; i < 16; i++)
            {
                float a = i * 0.3927f;
                k.Clump(i % 3 == 0 ? bush : flowers, c + V(Mathf.Cos(a) * 1.25f, 0.62f, Mathf.Sin(a) * 1.25f), V(0.35f, 0.22f, 0.35f),
                    12, 0.46f, c, q, 0.4f);
            }
            for (int i = 0; i < 4; i++) Solid(c + Vector3.up * 0.22f, V(1.55f, 0.44f, 3.7f), i * 45);
            k.Tube(paint, c, c + Vector3.up * 4.4f, 0.09f, 0.08f, 10, C(0x1E7F86));
            k.Box(paint, c + Vector3.up * 4.6f, V(0.9f, 0.9f, 0.9f), C(0x1E7F86));
            foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                k.Tube(paint, c + Vector3.up * 4.6f + d * 0.45f, c + Vector3.up * 4.6f + d * 0.47f, 0.36f, 0.36f, 22, Color.white);
                k.Tube(paint, c + Vector3.up * 4.6f + d * 0.48f, c + Vector3.up * 4.86f + d * 0.48f, 0.02f, 0.02f, 5, Dark);
            }
            Solid(c + Vector3.up * 2, V(0.3f, 4, 0.3f));
            Taxi(k, V(22.5f, 0, 42.5f), 14);
            Taxi(k, V(36.4f, 0, 43.4f), -72);
            var old = k.M;
            k.M = Matrix4x4.TRS(V(33.5f, 0, 58.4f), Quaternion.identity, Vector3.one);
            for (int i = 0; i < 3; i++)
                Bike(k, V(-1.9f + i * 1.45f - 0.4f, 0, 0.2f * i), C(new[] { 0x2E9A93, 0xC94F3D, 0xE8B82E }[i]));
            k.M = Matrix4x4.TRS(V(40.9f, 0, 55.5f), Quaternion.LookRotation(Vector3.right), Vector3.one);
            Vending(k, V(0, 0, -0.45f));
            k.M = old;
        }

        /// A crown on the roof, doors that open by themselves, no driver.
        void Taxi(Kit k, Vector3 p, float yaw)
        {
            var old = k.M;
            k.M = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
            var body = C(0xF2B81E);
            k.Box(gloss, V(0, 0.56f, 0), V(1.62f, 0.56f, 4.1f), body);
            k.Box(gloss, V(0, 1.06f, -0.15f), V(1.44f, 0.52f, 2.1f), body);
            k.Box(paint, V(0, 1.08f, -0.15f), V(1.48f, 0.36f, 1.86f), Dark);
            k.Box(paint, V(0, 1.08f, -0.15f), V(1.3f, 0.36f, 2.14f), Dark);
            k.Box(paint, V(0, 0.56f, 0), V(1.65f, 0.1f, 4.12f), C(0x2E8F5A));
            foreach (int x in new[] { -1, 1 })
            {
                foreach (float z in new[] { -1.25f, 1.25f })
                {
                    k.Tube(paint, V(x * 0.72f, 0.31f, z), V(x * 0.84f, 0.31f, z), 0.31f, 0.31f, 18, Black);
                    k.Tube(paint, V(x * 0.84f, 0.31f, z), V(x * 0.85f, 0.31f, z), 0.17f, 0.17f, 14, Steel);
                }
                k.Ball(lampGlow, V(x * 0.6f, 0.6f, 2.05f), V(0.13f, 0.09f, 0.04f), null, 10, 7);
                k.Ball(redLamp, V(x * 0.6f, 0.62f, -2.05f), V(0.13f, 0.08f, 0.04f), null, 10, 7);
            }
            k.Ball(lampGlow, V(0, 1.42f, -0.1f), V(0.24f, 0.13f, 0.13f), null, 12, 8);
            k.Box(paint, V(0, 1.335f, -0.1f), V(0.4f, 0.05f, 0.26f), C(0xD4302A));
            Solid(p + V(0, 0.66f, 0), V(1.62f, 1.32f, 4.1f), yaw);
            k.M = old;
        }

        // ---- what is seen from the roofs
        void Far()
        {
            var k = new Kit();
            k.Quad(paint, V(0, -0.06f, 0), Vector3.up, Vector3.forward, 460, 124, C(0x9DA89A));
            for (int i = 0; i < 90; i++)
            {
                int s = i % 2 * 2 - 1;
                float x = s * Q(33, 120), z = Q(-58, 56), w = Q(7, 13), d = Q(7, 12), h = Q(5, 13);
                if (s < 0 && Mathf.Abs(z) < 24) x -= 18;
                if (s > 0 && z > 24) x += 26;
                var c = Color.Lerp(C(0xDDE3E6), C(new[] { 0xC9B8A4, 0xA9BECB, 0xD8C7B0, 0xB9C9B4 }[q.Next(4)]), 0.7f);
                k.Box(plaster, V(x, h / 2, z), V(w, h, d), c);
                var rc = C(new[] { 0x6F8296, 0x9A6A58, 0x7F9A8A }[q.Next(3)]);
                if (q.Next(3) == 0)
                {
                    k.Box(paint, V(x, h + 0.2f, z), V(w + 0.3f, 0.4f, d + 0.3f), Color.Lerp(c, Dark, 0.3f));
                    continue;
                }
                foreach (int e in new[] { -1, 1 })
                    k.Vert4(roof, V(x - e * (w / 2 + 0.5f), h - 0.1f, z - e * (d / 2 + 0.5f)), V(x - e * (w / 2 + 0.5f), h + 1.8f, z),
                        V(x + e * (w / 2 + 0.5f), h + 1.8f, z), V(x + e * (w / 2 + 0.5f), h - 0.1f, z - e * (d / 2 + 0.5f)), rc,
                        Vector2.zero, Vector2.one, V(0, 1, -e * 0.4f));
                foreach (int e in new[] { -1, 1 })
                    k.Vert4(plaster, V(x + e * w / 2, h, z - d / 2), V(x + e * w / 2, h + 1.75f, z), V(x + e * w / 2, h + 1.75f, z),
                        V(x + e * w / 2, h, z + d / 2), c, Vector2.zero, Vector2.one, V(e, 0, 0));
            }
            k.Emit("Far houses", root, true, false);
        }
    }
}
