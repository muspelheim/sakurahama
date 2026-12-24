using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Things to hide behind, made of loose pieces, and things that lie about to be kicked, thrown and blown away.
    /// Every kind is built once as a prefab; both maps place copies of it.
    public static class Barricades
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static readonly Color Black = C(0x23262E), Steel = C(0x9AA6B2), White = C(0xF4F2EA), Orange = C(0xF07A24), Yellow = C(0xF2C230),
            Red = C(0xD4302A), Green = C(0x63B04A), Timber = C(0x8A5A38), Sand = C(0xCDB98A);
        static Material Paint => Mats.Paint;
        static Material Gloss => Mats.PaintGloss;

        class Draft
        {
            public readonly GameObject go;
            public readonly Cover cover;
            readonly List<Rigidbody> pieces = new List<Rigidbody>();
            readonly string name;

            public Draft(string n, Vector3 middle, Vector3 size, float tough, bool low = true, bool gas = false)
            {
                name = n;
                go = new GameObject(n) { layer = low ? Layers.Thin : 0 };
                var b = go.AddComponent<BoxCollider>();
                b.center = middle;
                b.size = size;
                var o = go.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = middle;
                o.size = size;
                o.carving = true;
                o.carveOnlyStationary = false;
                cover = go.AddComponent<Cover>();
                cover.box = b;
                cover.carve = o;
                cover.toughness = tough;
                cover.low = low;
                cover.gas = gas;
            }

            /// A loose piece, drawn around its own middle.
            public void Piece(Kit k, Vector3 at, Quaternion rot, float mass, string mesh)
            {
                var g = k.Emit($"{name} {mesh}", go.transform, false);
                Put(g, at, rot, mass);
            }

            /// The same mesh once more.
            public void Again(string mesh, Vector3 at, Quaternion rot, float mass)
            {
                Transform t = null;
                foreach (Transform c in go.transform)
                    if (c.name == $"{name} {mesh}")
                    {
                        t = c;
                        break;
                    }
                var g = new GameObject(t.name);
                g.transform.SetParent(go.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = t.GetComponent<MeshRenderer>().sharedMaterials;
                Put(g, at, rot, mass);
            }

            void Put(GameObject g, Vector3 at, Quaternion rot, float mass)
            {
                g.layer = Layers.Debris;
                g.transform.localPosition = at;
                g.transform.localRotation = rot;
                var m = g.GetComponent<MeshFilter>().sharedMesh.bounds;
                var b = g.AddComponent<BoxCollider>();
                b.center = m.center;
                b.size = m.size * 0.94f;
                b.enabled = false;
                var r = g.AddComponent<Rigidbody>();
                r.mass = mass;
                r.isKinematic = true;
                r.angularDamping = 0.4f;
                pieces.Add(r);
            }

            public Cover Save()
            {
                cover.pieces = pieces.ToArray();
                return Keep(go, name).GetComponent<Cover>();
            }
        }

        static GameObject Keep(GameObject g, string n)
        {
            System.IO.Directory.CreateDirectory("Assets/Prefabs");
            var p = PrefabUtility.SaveAsPrefabAsset(g, $"Assets/Prefabs/{n}.prefab");
            Object.DestroyImmediate(g);
            return p;
        }

        // ---- beer crates, three by three
        static void Crate(Kit k, Color c, bool bottles)
        {
            const float w = 0.47f, h = 0.31f, d = 0.38f;
            k.Box(Paint, V(0, -h / 2 + 0.02f, 0), V(w, 0.04f, d), c);
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(Paint, V(0, -0.055f, s * (d / 2 - 0.015f)), V(w, h - 0.13f, 0.03f), c);
                k.Box(Paint, V(0, h / 2 - 0.025f, s * (d / 2 - 0.015f)), V(w, 0.05f, 0.036f), Color.Lerp(c, Color.white, 0.15f));
                foreach (float x in new[] { -0.19f, 0.19f })
                    k.Box(Paint, V(x, h / 2 - 0.08f, s * (d / 2 - 0.015f)), V(0.08f, 0.08f, 0.032f), c);
                k.Quad(Paint, V(0, -0.055f, s * (d / 2 + 0.002f)), V(0, 0, s), Vector3.up, 0.24f, 0.12f, White);
                k.Quad(Paint, V(0, -0.055f, s * (d / 2 + 0.004f)), V(0, 0, s), Vector3.up, 0.09f, 0.09f, Red);
                k.Box(Paint, V(s * (w / 2 - 0.015f), -0.03f, 0), V(0.03f, h - 0.06f, d - 0.04f), c);
                k.Box(Paint, V(s * (w / 2 - 0.015f), h / 2 - 0.02f, 0), V(0.036f, 0.04f, d), Color.Lerp(c, Color.white, 0.15f));
            }
            if (bottles)
                for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 3; z++)
                    {
                        var p = V(-0.155f + x * 0.103f, 0, -0.115f + z * 0.115f);
                        k.Tube(Gloss, p + V(0, -0.12f, 0), p + V(0, 0.06f, 0), 0.040f, 0.040f, 8, C(0x5A3618));
                        k.Tube(Gloss, p + V(0, 0.06f, 0), p + V(0, 0.14f, 0), 0.036f, 0.016f, 8, C(0x5A3618));
                        k.Tube(Paint, p + V(0, 0.14f, 0), p + V(0, 0.165f, 0), 0.019f, 0.019f, 8, Yellow);
                    }
            else k.Box(Paint, V(0, 0.02f, 0), V(w - 0.05f, 0.02f, d - 0.05f), Color.Lerp(c, Black, 0.5f));
        }

        static Cover Beer()
        {
            var d = new Draft("Beer crates", V(0, 0.48f, 0), V(1.50f, 0.96f, 0.44f), 190);
            var full = new Kit();
            Crate(full, Yellow, true);
            var bare = new Kit();
            Crate(bare, Yellow, false);
            var red = new Kit();
            Crate(red, Red, true);
            int n = 0;
            float[] turn = { 3, -4, 2, -5, 4, -2, 6, -3, 5 };
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++, n++)
                {
                    var at = V((x - 1) * 0.495f, 0.16f + y * 0.315f, 0.01f * (n % 3 - 1));
                    var q = Quaternion.Euler(0, turn[n], 0);
                    bool top = y == 2;
                    string kind = top ? (x == 1 ? "red" : "full") : "bare";
                    bool first = n == 0 || n == 6 || n == 7;
                    if (first)
                        d.Piece(kind == "bare" ? bare : kind == "red" ? red : full, at, q, 6, kind);
                    else d.Again(kind, at, q, 6);
                }
            return d.Save();
        }

        // ---- road works: two frogs hold striped boards, sandbags below
        static Cover Works()
        {
            var d = new Draft("Road works", V(0, 0.48f, 0), V(1.95f, 0.96f, 0.46f), 260);
            var f = new Kit();
            var pale = C(0xE9F2C8);
            f.Ball(Gloss, V(0, -0.20f, 0), V(0.20f, 0.27f, 0.17f), Green, 14, 10);
            f.Ball(Gloss, V(0, -0.22f, -0.05f), V(0.14f, 0.21f, 0.135f), pale, 12, 8);
            f.Ball(Gloss, V(0, 0.15f, 0), V(0.23f, 0.17f, 0.18f), Green, 14, 10);
            f.Ball(Gloss, V(0, 0.10f, -0.05f), V(0.18f, 0.10f, 0.142f), pale, 12, 8);
            foreach (int s in new[] { -1, 1 })
            {
                f.Ball(Gloss, V(s * 0.115f, 0.31f, -0.02f), V(0.085f, 0.085f, 0.08f), Green, 10, 8);
                f.Ball(Gloss, V(s * 0.115f, 0.315f, -0.055f), V(0.062f, 0.062f, 0.055f), Color.white, 10, 8);
                f.Ball(Gloss, V(s * 0.108f, 0.312f, -0.092f), V(0.028f, 0.032f, 0.022f), Black, 8, 6);
                f.Ball(Paint, V(s * 0.16f, 0.13f, -0.13f), V(0.035f, 0.022f, 0.02f), C(0xF29AA0), 8, 6);
                f.Ball(Gloss, V(s * 0.16f, -0.40f, -0.05f), V(0.11f, 0.055f, 0.15f), Green, 10, 6);
            }
            f.Tube(Paint, V(-0.09f, 0.055f, -0.182f), V(0.09f, 0.055f, -0.182f), 0.007f, 0.007f, 5, C(0x2C5A22));
            d.Piece(f, V(-0.80f, 0.47f, 0), Quaternion.Euler(0, 6, 0), 9, "frog");
            d.Again("frog", V(0.80f, 0.47f, 0), Quaternion.Euler(0, -6, 0), 9);
            var b = new Kit();
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float w = 1.36f / n, x = -0.68f + (i + 0.5f) * w;
                b.Box(Paint, V(x, 0, 0), V(w, 0.24f, 0.05f), i % 2 == 0 ? Yellow : Black);
            }
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                b.Ball(Gloss, V(x, 0.15f, 0), V(0.05f, 0.06f, 0.05f), Red, 10, 8);
                b.Tube(Paint, V(x, 0.10f, 0), V(x, 0.125f, 0), 0.055f, 0.055f, 10, Black);
            }
            d.Piece(b, V(0, 0.76f, 0), Quaternion.identity, 5, "board");
            d.Again("board", V(0, 0.44f, 0), Quaternion.identity, 5);
            var s0 = new Kit();
            s0.Ball(Paint, Vector3.zero, V(0.27f, 0.115f, 0.17f), Sand, 12, 8);
            s0.Tube(Paint, V(0.24f, 0.02f, 0), V(0.31f, 0.05f, 0), 0.035f, 0.055f, 8, C(0xB8A272));
            d.Piece(s0, V(-0.40f, 0.10f, 0.02f), Quaternion.Euler(0, 5, 0), 14, "sandbag");
            d.Again("sandbag", V(0.05f, 0.10f, -0.03f), Quaternion.Euler(0, -8, 0), 14);
            d.Again("sandbag", V(0.46f, 0.10f, 0.02f), Quaternion.Euler(0, 172, 0), 14);
            d.Again("sandbag", V(-0.18f, 0.25f, 0), Quaternion.Euler(0, 12, 0), 14);
            d.Again("sandbag", V(0.26f, 0.25f, 0), Quaternion.Euler(0, -5, 0), 14);
            return d.Save();
        }

        // ---- a ramen table thrown on its side in the first panic
        static Cover Table()
        {
            var d = new Draft("Ramen table", V(0, 0.47f, 0.05f), V(1.60f, 0.94f, 0.50f), 110);
            var wood = Mats.Toon("Wood", "wood", null, 0.5f);
            var t = new Kit();
            t.Box(wood, V(0, 0, -0.03f), V(1.56f, 0.92f, 0.05f), C(0xE0A468));
            t.Box(Paint, V(0, 0, 0.0f), V(1.60f, 0.96f, 0.02f), Timber);
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 }) t.Box(Paint, V(x * 0.68f, y * 0.36f, 0.26f), V(0.06f, 0.06f, 0.5f), Timber);
            foreach (int y in new[] { -1, 1 }) t.Box(Paint, V(0, y * 0.36f, 0.05f), V(1.36f, 0.05f, 0.07f), Timber);
            d.Piece(t, V(0, 0.48f, -0.08f), Quaternion.Euler(-4, 0, 0), 11, "table");
            var s = new Kit();
            s.Tube(Gloss, V(0, 0.14f, 0), V(0, 0.21f, 0), 0.17f, 0.17f, 16, Red);
            s.Tube(Paint, V(0, 0.115f, 0), V(0, 0.14f, 0), 0.175f, 0.175f, 16, Steel);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.571f + 0.785f;
                s.Tube(Paint, V(Mathf.Cos(a) * 0.17f, -0.21f, Mathf.Sin(a) * 0.17f),
                    V(Mathf.Cos(a) * 0.10f, 0.12f, Mathf.Sin(a) * 0.10f), 0.013f, 0.013f, 6, Steel);
            }
            d.Piece(s, V(-0.42f, 0.22f, 0.24f), Quaternion.Euler(0, 20, 0), 3, "stool");
            d.Again("stool", V(0.38f, 0.19f, 0.26f), Quaternion.Euler(0, 40, 88), 3);
            var b = new Kit();
            b.Tube(Gloss, V(0, -0.05f, 0), V(0, 0.05f, 0), 0.055f, 0.11f, 16, White, false);
            b.Tube(Gloss, V(0, -0.055f, 0), V(0, -0.045f, 0), 0.055f, 0.055f, 14, White);
            b.Ring(Gloss, V(0, 0.05f, 0), Vector3.up, 0.11f, 0.008f, Red, 18);
            b.Tube(Paint, V(0, 0.028f, 0), V(0, 0.030f, 0), 0.098f, 0.098f, 16, C(0xC98A3A));
            for (int i = 0; i < 6; i++)
                b.Tube(Paint, V(-0.07f + i * 0.026f, 0.036f, -0.06f), V(-0.06f + i * 0.022f, 0.036f, 0.06f), 0.007f, 0.007f, 5,
                    C(0xF6E2A0));
            b.Tube(Paint, V(0.03f, 0.036f, 0.03f), V(0.03f, 0.048f, 0.03f), 0.028f, 0.028f, 10, White);
            b.Tube(Paint, V(0.03f, 0.0485f, 0.03f), V(0.03f, 0.0495f, 0.03f), 0.012f, 0.012f, 8, C(0xF08AA0));
            d.Piece(b, V(0.02f, 0.05f, 0.22f), Quaternion.identity, 1, "bowl");
            d.Again("bowl", V(0.62f, 0.05f, -0.24f), Quaternion.Euler(0, 50, 0), 1);
            return d.Save();
        }

        // ---- gas bottles: whoever hides here has not read the sticker
        static Cover Gas()
        {
            var d = new Draft("Gas bottles", V(0, 0.55f, 0), V(0.98f, 1.10f, 0.40f), 45, true, true);
            var k = new Kit();
            k.Tube(Gloss, V(0, -0.46f, 0), V(0, 0.34f, 0), 0.150f, 0.150f, 18, C(0xBFC5CB));
            k.Ball(Gloss, V(0, 0.34f, 0), V(0.150f, 0.11f, 0.150f), C(0xBFC5CB), 18, 8);
            k.Tube(Paint, V(0, -0.52f, 0), V(0, -0.44f, 0), 0.128f, 0.128f, 16, Black);
            k.Tube(Gloss, V(0, 0.42f, 0), V(0, 0.55f, 0), 0.09f, 0.09f, 14, C(0xBFC5CB), false);
            k.Tube(Paint, V(0, 0.43f, 0), V(0, 0.52f, 0), 0.035f, 0.03f, 8, C(0xC9A24A));
            k.Tube(Gloss, V(0, 0.02f, 0), V(0, 0.22f, 0), 0.1515f, 0.1515f, 18, Red, false);
            k.Tube(Gloss, V(0, -0.04f, 0), V(0, 0.0f, 0), 0.1515f, 0.1515f, 18, Yellow, false);
            d.Piece(k, V(-0.32f, 0.53f, 0), Quaternion.Euler(0, 10, 0), 12, "bottle");
            d.Again("bottle", V(0, 0.53f, 0.03f), Quaternion.Euler(0, 130, 0), 12);
            d.Again("bottle", V(0.32f, 0.53f, 0), Quaternion.Euler(0, 250, 0), 12);
            return d.Save();
        }

        // ---- the little white lorry every shopping street has: nothing breaks it
        static Cover Truck()
        {
            var d = new Draft("Kei truck", V(0, 0.9f, 0), V(1.42f, 1.78f, 3.20f), 1e9f, false);
            var k = new Kit();
            var body = White;
            var glass = C(0x34485A);
            var dark = C(0x3A4048);
            k.Box(Paint, V(0, 0.40f, 0), V(1.10f, 0.16f, 3.0f), dark);
            k.Soft(Gloss, V(0, 0.80f, 1.12f), V(1.40f, 0.74f, 0.94f), 0.08f, body);
            k.Soft(Gloss, V(0, 1.40f, 1.02f), V(1.30f, 0.72f, 0.80f), 0.11f, body);
            k.Box(Gloss, V(0, 1.42f, 1.41f), V(1.12f, 0.46f, 0.04f), glass, Quaternion.Euler(-8, 0, 0));
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(Gloss, V(s * 0.645f, 1.42f, 1.04f), V(0.03f, 0.40f, 0.56f), glass);
                k.Tube(Gloss, V(s * 0.50f, 0.78f, 1.585f), V(s * 0.50f, 0.78f, 1.61f), 0.10f, 0.10f, 16, C(0xFFF4CC));
                k.Box(Gloss, V(s * 0.50f, 0.62f, 1.60f), V(0.16f, 0.05f, 0.02f), Orange);
                k.Tube(Paint, V(s * 0.66f, 1.28f, 1.32f), V(s * 0.80f, 1.36f, 1.40f), 0.012f, 0.012f, 5, dark);
                k.Box(Paint, V(s * 0.80f, 1.38f, 1.40f), V(0.10f, 0.17f, 0.04f), dark);
            }
            k.Box(Paint, V(0, 0.50f, 1.60f), V(1.34f, 0.12f, 0.06f), dark);
            k.Box(Paint, V(0, 0.50f, 1.635f), V(0.34f, 0.16f, 0.01f), Yellow);
            k.Box(Paint, V(0, 0.72f, -0.52f), V(1.40f, 0.06f, 2.12f), C(0xD8DCDD));
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(Gloss, V(s * 0.69f, 0.88f, -0.52f), V(0.04f, 0.30f, 2.12f), body);
                k.Box(Paint, V(s * 0.715f, 0.88f, -0.52f), V(0.01f, 0.05f, 2.08f), C(0x2E7FA8));
            }
            k.Box(Gloss, V(0, 0.88f, -1.57f), V(1.40f, 0.30f, 0.04f), body);
            foreach (int s in new[] { -1, 1 }) k.Box(Gloss, V(s * 0.55f, 0.55f, -1.59f), V(0.20f, 0.10f, 0.03f), Red);
            foreach (float z in new[] { 1.02f, -1.02f })
                foreach (int s in new[] { -1, 1 })
                {
                    k.Tube(Paint, V(s * 0.50f, 0.27f, z), V(s * 0.68f, 0.27f, z), 0.27f, 0.27f, 20, Black);
                    k.Tube(Gloss, V(s * 0.675f, 0.27f, z), V(s * 0.69f, 0.27f, z), 0.15f, 0.14f, 14, Steel);
                }
            // the load: cabbages, crates and a tarpaulin
            k.Box(Paint, V(-0.32f, 0.97f, 0.12f), V(0.62f, 0.42f, 0.70f), C(0xC69058));
            k.Box(Paint, V(0.34f, 0.95f, 0.10f), V(0.60f, 0.38f, 0.72f), C(0xB57E48));
            k.Box(Paint, V(-0.05f, 1.32f, 0.12f), V(0.80f, 0.30f, 0.62f), C(0xD6A468));
            k.Soft(Paint, V(0, 1.16f, -0.92f), V(1.26f, 0.78f, 1.14f), 0.16f, C(0x3C7FC0));
            for (int i = 0; i < 9; i++)
                k.Ball(Paint, V(-0.36f + i % 3 * 0.32f, 1.50f + i / 6 * 0.09f, -0.02f + i / 3 % 2 * 0.26f), V(0.15f, 0.13f, 0.15f),
                    i % 2 == 0 ? C(0x9CCB6A) : C(0x7FB852), 10, 7);
            foreach (float z in new[] { -1.25f, -0.6f })
                k.Tube(Paint, V(-0.68f, 1.0f, z), V(0, 1.57f, z), 0.012f, 0.012f, 5, White);
            var g = k.Emit("Kei truck body", d.go.transform, false);
            g.layer = 0;
            return d.Save();
        }

        // ---- loose things: cone, crate, bin, soda machine, parcel
        static GameObject Thing(string n, Kit k, float mass)
        {
            var g = k.Emit(n, null, false);
            g.layer = Layers.Debris;
            var m = g.GetComponent<MeshFilter>().sharedMesh.bounds;
            var b = g.AddComponent<BoxCollider>();
            b.center = m.center;
            b.size = m.size * 0.96f;
            var r = g.AddComponent<Rigidbody>();
            r.mass = mass;
            r.angularDamping = 0.5f;
            r.interpolation = RigidbodyInterpolation.Interpolate;
            return Keep(g, n);
        }

        public static GameObject[] Things()
        {
            var cone = new Kit();
            cone.Box(Paint, V(0, 0.02f, 0), V(0.36f, 0.04f, 0.36f), Orange);
            cone.Tube(Gloss, V(0, 0.04f, 0), V(0, 0.24f, 0), 0.135f, 0.095f, 14, Orange, false);
            cone.Tube(Gloss, V(0, 0.24f, 0), V(0, 0.40f, 0), 0.095f, 0.063f, 14, White, false);
            cone.Tube(Gloss, V(0, 0.40f, 0), V(0, 0.62f, 0), 0.063f, 0.022f, 14, Orange);
            var crate = new Kit();
            Crate(crate, Red, true);
            var bin = new Kit();
            bin.Tube(Gloss, V(0, 0, 0), V(0, 0.52f, 0), 0.17f, 0.22f, 18, C(0x3F8FBF));
            bin.Tube(Gloss, V(0, 0.52f, 0), V(0, 0.58f, 0), 0.24f, 0.22f, 18, C(0x2C6E98));
            bin.Box(Paint, V(0, 0.60f, 0), V(0.14f, 0.03f, 0.04f), Black);
            bin.Quad(Paint, V(0, 0.30f, -0.205f), Vector3.back, Vector3.up, 0.14f, 0.14f, White);
            var soda = new Kit();
            soda.Box(Gloss, V(0, 0, 0), V(1.05f, 1.86f, 0.75f), C(0xC4201D));
            soda.Quad(Mats.Toon("Vending", "vending", null, 0, 0.35f), V(0, 0, -0.38f), Vector3.back, Vector3.up, 1.0f, 1.8f);
            soda.Box(Paint, V(0, -0.92f, 0), V(1.0f, 0.08f, 0.7f), Black);
            var parcel = new Kit();
            parcel.Box(Paint, V(0, 0.28f, 0), V(0.62f, 0.56f, 0.46f), C(0xC99A62));
            parcel.Box(Paint, V(0, 0.28f, 0), V(0.09f, 0.566f, 0.466f), C(0xE7D3A8));
            parcel.Quad(Paint, V(0.18f, 0.40f, -0.234f), Vector3.back, Vector3.up, 0.18f, 0.12f, White);
            parcel.Quad(Paint, V(-0.18f, 0.20f, -0.234f), Vector3.back, Vector3.up, 0.12f, 0.12f, Red);
            return new[]
            {
                Thing("Cone", cone, 1.5f),
                Thing("Crate", crate, 5),
                Thing("Bin", bin, 3),
                Thing("Soda machine", soda, 60),
                Thing("Parcel", parcel, 9)
            };
        }

        static Cover[] kinds;
        static GameObject[] things;
        static readonly List<GameObject> placed = new List<GameObject>();
        // kind: 0 crates, 1 road works, 2 table, 3 lorry, 4 gas
        static readonly (int kind, float x, float z, float yaw)[] Day =
        {
            (0, -1.7f, -7.5f, 8),
            (1, 1.8f, -2.5f, -6),
            (4, -2.5f, 1.5f, 12),
            (2, 0.3f, 7.0f, 4),
            (3, -2.3f, 12.5f, 3),
            (0, 1.9f, 19.5f, -9),
            (1, -1.6f, 25.5f, 7),
            (4, 2.6f, 30.0f, 0),
            (2, -0.4f, 35.0f, -6),
            (0, 1.6f, 41.5f, 5),
            (2, 1.9f, -20.0f, -8),
            (0, -0.9f, -25.5f, 6),
            (3, 2.4f, -31.0f, 182),
            (1, -1.5f, -36.5f, -7),
            (4, 2.5f, -41.0f, 8),
            (0, -2.0f, -45.5f, 12),
            (1, 1.9f, -48.0f, -10),
            // the lanes, the market, the station
            (0, 15.2f, -38, 84),
            (2, 15.6f, -8, 88),
            (4, 14.6f, 12, 0),
            (0, 15.8f, 26, 95),
            (2, -15.2f, -34, 92),
            (0, -15.9f, -18, 86),
            (4, -14.7f, 16, 0),
            (1, -15.4f, 40, 90),
            (0, -21.5f, 1.2f, 80),
            (2, -27.2f, -1.0f, 12),
            (0, -32.0f, 2.2f, -20),
            (4, -26.6f, 9.0f, 0),
            (0, 24.0f, 53.5f, 6),
            (1, 34.5f, 50.5f, 70),
            (2, 21.0f, 47.0f, 90),
            (0, 30.0f, 41.0f, -4)
        };
        static readonly (int kind, float x, float z, float yaw)[] Night =
        {
            (2, -1.1f, -8.0f, 6),
            (0, 1.2f, -2.0f, -8),
            (4, -1.9f, 3.0f, 0),
            (1, 0.9f, 9.0f, 5),
            (0, -1.2f, 15.0f, 7),
            (2, 1.1f, 21.0f, -5),
            (4, 1.9f, 26.0f, 10),
            (1, -0.9f, 31.0f, -6),
            (0, 1.0f, 37.0f, 4),
            (1, 1.0f, -19.5f, 6),
            (0, -1.1f, -25.0f, -7),
            (4, 1.9f, -30.0f, 0),
            (2, -0.8f, -35.0f, 8),
            (0, 1.6f, -41.0f, -5),
            (1, -1.9f, -46.0f, 9),
            (2, 15.2f, -38, 84),
            (0, 15.6f, -8, 88),
            (4, 14.6f, 12, 0),
            (2, 15.8f, 26, 95),
            (0, -15.2f, -34, 92),
            (2, -15.9f, -18, 86),
            (4, -14.7f, 16, 0),
            (0, -15.4f, 40, 90),
            (2, -21.5f, 1.2f, 80),
            (0, -27.2f, -1.0f, 12),
            (2, -32.0f, 2.2f, -20),
            (4, -26.6f, 9.0f, 0),
            (2, 24.0f, 53.5f, 6),
            (0, 34.5f, 50.5f, 70),
            (0, 21.0f, 47.0f, 90),
            (2, 30.0f, 41.0f, -4)
        };

        public static GameObject[] Make()
        {
            kinds = new[] { Beer(), Works(), Table(), Truck(), Gas() };
            return things = Things();
        }

        /// Covers down the middle of the road, cones and bins along the kerbs. Not part of the baked NavMesh: they cut their own holes and give them back.
        public static void Place(bool night)
        {
            foreach (var g in placed)
                if (g) Object.DestroyImmediate(g);
            placed.Clear();
            var root = new GameObject("Covers").transform;
            placed.Add(root.gameObject);
            var rnd = new System.Random(night ? 5 : 11);
            float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int n = 0;
            foreach (var (k, x, z, yaw) in night ? Night : Day)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(kinds[k].gameObject);
                c.transform.SetParent(root, false);
                c.transform.SetPositionAndRotation(V(x, 0, z), Quaternion.Euler(0, yaw, 0));
                n++;
                if (k != 1) continue;
                foreach (int s in new[] { -1, 1 }) Lay(0, V(x + s * F(1.3f, 1.6f), 0.01f, z + F(-0.5f, 0.5f)));
            }
            for (float z = -46; z < 48; z += F(4.5f, 8))
            {
                float s = rnd.Next(2) * 2 - 1, x = s * (night ? F(1.9f, 2.5f) : F(2.7f, 3.3f));
                int what = rnd.Next(5);
                if (Mathf.Abs(z + 14) < 2.5f) continue;
                Physics.SyncTransforms();
                if (Physics.CheckSphere(V(x, 0.4f, z), 0.36f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (what < 2)
                    for (int i = 0; i < 1 + rnd.Next(3); i++) Lay(0, V(x + F(-0.2f, 0.2f), 0.01f, z + i * 0.6f));
                else if (what == 2)
                    Lay(1, V(x, 0.165f, z));
                else Lay(2, V(x, 0.01f, z));
            }
            Debug.Log($"[Street] {n} covers, {root.childCount - n} loose things");
            void Lay(int i, Vector3 at)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(things[i]);
                g.transform.SetParent(root, false);
                g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, F(0, 360), 0));
            }
        }
    }
}
