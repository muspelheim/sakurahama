using System.Collections.Generic;
using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Builds the whole shopping street: x = across, z = along. Harbour at +z, shrine at -z.
    public class StreetMaker
    {
        public const float Road = 3.6f, Front = 6.3f, Curb = 0.12f;
        public readonly List<Transform> spawns = new List<Transform>();
        readonly Transform root;
        readonly System.Random g = new System.Random(20);
        Material paint, gloss, asphalt, paving, plaster, tile, wood, roof, glass, sakura, leaves, bush, flowers, stripe;
        Transform colliders;
        float F(float a, float b) => a + (float)g.NextDouble() * (b - a);
        int N(int n) => g.Next(n);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static readonly Color Dark = C(0x2B3440), Steel = C(0x9AA6B2), Cream = C(0xEFE8D8), Vermilion = C(0xD9502F),
            Timber = C(0x6B4631), Yellow = C(0xF0BE2E), Black = C(0x23262E);

        public StreetMaker(Transform r) { root = r; }

        public void Build()
        {
            paint = Mats.Paint;
            gloss = Mats.PaintGloss;
            asphalt = Mats.Toon("Asphalt", "asphalt", C(0xE6EAF2), 0.12f);
            paving = Mats.Toon("Paving", "paving", null, 0.42f);
            plaster = Mats.Toon("Plaster", "plaster", null, 0.3f);
            tile = Mats.Toon("Tile", "tile", null, 0.55f);
            wood = Mats.Toon("Wood", "wood", null, 0.5f);
            roof = Mats.Toon("Roof", "roof", null, 0.5f);
            glass = Mats.Get("Glass", "Street/Decal", null, new Color(0.62f, 0.86f, 1, 0.17f));
            sakura = Mats.Leaf("Sakura", "sakura", C(0xFFFFFF), C(0xD9B8E0), 0.07f);
            leaves = Mats.Leaf("Leaves", "leaves", C(0xEFFFE0), C(0x5E9AA0), 0.07f);
            bush = Mats.Leaf("Bush", "bush", Color.white, C(0x6A9DA8), 0.03f);
            flowers = Mats.Leaf("Flowers", "flowers", Color.white, C(0xA0A0C0), 0.03f);
            colliders = new GameObject("Colliders").transform;
            colliders.SetParent(root, false);
            Ground();
            Shops();
            Poles();
            Trees();
            Harbour();
            Shrine();
            Backdrop();
        }

        void Solid(Vector3 c, Vector3 s, float yaw = 0)
        {
            var b = new GameObject("Box").AddComponent<BoxCollider>();
            b.transform.SetParent(colliders, false);
            b.transform.position = c;
            b.transform.rotation = Quaternion.Euler(0, yaw, 0);
            b.size = s;
            if (Mathf.Max(s.x, s.z) < 3) b.gameObject.layer = Layers.Thin;
        }

        /// Buildings: solid, and closed to the NavMesh inside (it would otherwise bake a floor within the box).
        void Block(Vector3 c, Vector3 s)
        {
            Solid(c, s);
            var v = colliders.GetChild(colliders.childCount - 1).gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
            v.center = Vector3.zero;
            v.size = s + new Vector3(0, 2, 0);
            v.area = 1;
        }

        void Spawn(Vector3 p)
        {
            var t = new GameObject("Spawn").transform;
            t.SetParent(root, false);
            t.position = p;
            spawns.Add(t);
        }

        void Ground()
        {
            var k = new Kit();
            k.Quad(asphalt, V(0, 0, 0), Vector3.up, Vector3.forward, Road * 2, 126);
            Solid(V(0, -0.5f, 0), V(60, 1, 150));
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(paving, V(s * (Road + 2.2f), Curb / 2, 0), V(4.4f, Curb, 116));
                k.Box(paint, V(s * (Road + 0.07f), Curb / 2 + 0.006f, 0), V(0.16f, Curb + 0.012f, 116), C(0xD9DAD6));
                Solid(V(s * (Road + 2.5f), Curb / 2, 0), V(5, Curb, 116));
                for (float z = -56; z < 56; z += 7)
                    k.Quad(paint, V(s * 3.2f, 0.006f, z + F(-.1f, .1f)), Vector3.up, Vector3.forward, 0.13f, 6.75f, C(0xF4F5F2));
                for (float z = -50; z < 54; z += 13)
                {
                    k.Box(paint, V(s * 3.42f, 0.008f, z), V(0.3f, 0.016f, 0.9f), C(0x4B5563));
                    for (int i = 0; i < 6; i++) k.Box(paint, V(s * 3.42f, 0.014f, z - 0.36f + i * 0.145f), V(0.24f, 0.01f, 0.05f), Dark);
                }
            }
            foreach (float z in new[] { -51f, 16f })
                for (int i = 0; i < 7; i++)
                    k.Quad(paint, V(-2.85f + i * 0.95f, 0.008f, z), Vector3.up, Vector3.forward, 0.5f, 3, C(0xF4F5F2));
            foreach (var p in new[] { V(1.3f, 0, -34), V(-1.1f, 0, -12), V(1.5f, 0, 6), V(-1.4f, 0, 27), V(0.9f, 0, 45) })
            {
                k.Tube(paint, p, p + Vector3.up * 0.012f, 0.42f, 0.42f, 24, C(0x3E4754));
                for (int i = 0; i < 5; i++)
                    k.Ring(paint, p + Vector3.up * 0.014f, Vector3.up, 0.08f + i * 0.075f, 0.012f, C(0x5E6A78), 20);
            }
            foreach (int e in new[] { -1, 1 }) k.Quad(paving, V(0, -0.012f, e * 58), Vector3.up, Vector3.forward, 34, 9);
            k.Emit("Ground", root);
            var pm = Mats.Get("PetalGround", "Street/Decal", null, C(0xF6B9D2));
            var d = new Kit();
            for (int i = 0; i < 1500; i++)
            {
                bool edge = g.NextDouble() < 0.75;
                float x = edge ? (N(2) * 2 - 1) * F(2.6f, 5.9f) : F(-3.4f, 3.4f);
                float y = Mathf.Abs(x) > Road ? Curb : 0;
                d.Quad(pm, V(x, y + 0.012f, F(-55, 55)), Vector3.up, Quaternion.Euler(0, F(0, 360), 0) * Vector3.forward, F(0.035f, 0.07f),
                    F(0.05f, 0.09f), Color.Lerp(Color.white, C(0xFFD9E6), F(0, 1)));
            }
            d.Emit("Petals on ground", root, true, false);
        }

        void Shops()
        {
            int[] orderR = { 4, 10, 5, 8, 0, 9, 3, 6, 2, 7, 1, 11 }, orderL = { 7, 2, 6, 1, 3, 11, 0, 5, 9, 4, 8, 10 };
            foreach (int side in new[] { 1, -1 })
            {
                float z = -54;
                int made = 0;
                var ord = side > 0 ? orderR : orderL;
                while (z < 50 && made < 12)
                {
                    float w = Mathf.Min(F(7.6f, 9.2f), 54 - z);
                    if (w < 5) break;
                    var fwd = V(side, 0, 0);
                    var rot = Quaternion.LookRotation(fwd);
                    var o = V(side * Front, 0, side > 0 ? z + w : z);
                    var k = new Kit { M = Matrix4x4.TRS(o, rot, Vector3.one) };
                    int floors = made % 4 == 1 ? 3 : 2;
                    Shop(k, w, ord[made], floors, made + (side > 0 ? 0 : 50));
                    k.Emit($"Shop {(side > 0 ? "R" : "L")}{made:D2}", root);
                    Block(V(side * (Front + 3.5f), 5, z + w / 2), V(7, 10, w));
                    z += w;
                    made++;
                    if (made % 3 == 0 && z < 44)
                    {
                        Alley(side, z);
                        z += 2.6f;
                    }
                    else z += 0.06f;
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Block(V(s * (Front + 7), 5, 0), V(1, 10, 130));
            }
        }

        void Alley(int side, float z)
        {
            var k = new Kit();
            float x = side * (Front + 4);
            k.Quad(asphalt, V(side * (Front + 3.5f), Curb + 0.002f, z + 1.3f), Vector3.up, Vector3.forward, 7, 2.6f);
            k.Box(wood, V(side * (Front + 6.4f), 1.1f, z + 1.3f), V(0.1f, 2.2f, 2.6f));
            k.Clump(leaves, V(side * (Front + 6.8f), 2.9f, z + 1.3f), V(0.9f, 1.3f, 1.5f), 46, 1.1f, V(x, 2, z), g);
            k.Tube(paint, V(side * (Front + 0.4f), 0, z + 0.25f), V(side * (Front + 0.4f), 5.5f, z + 0.25f), 0.05f, 0.05f, 8, Steel);
            k.Box(paint, V(side * (Front + 1.4f), 0.5f, z + 0.35f), V(0.7f, 0.75f, 0.45f), C(0x4C7F8F));
            k.Emit($"Alley {side}{z:F0}", root);
            Solid(V(side * (Front + 3.5f), Curb / 2, z + 1.3f), V(7, Curb, 2.6f));
            Spawn(V(side * (Front + 3), Curb, z + 1.5f));
        }

        static readonly int[] WallCol = { 0xE9DFC9, 0xD98E5F, 0xDDE5DA, 0x8A6A52, 0xE8DCCB, 0x5B4A4E, 0xEFF3F2, 0xF5F5F0, 0xE7E2D6,
            0x7FA0B8, 0xC9D5DC, 0xE8C9A0 }, TrimCol = { 0x1F4A40, 0x6B4326, 0x2C6B4A, 0x3E2A20, 0x5A1F1A, 0x3A1A28, 0x1E7F86,
            0x1F3F78, 0x23364F, 0x1C4870, 0x24486B, 0x8C4A2A };
        static readonly int[] Goods = { 2, 1, 3, 0, 2, 1, 2, 2, 0, 2, 2, 0 }, Awn = { 1, 0, 1, 4, 3, 3, 2, 2, 4, 2, 0, 4 };

        void Shop(Kit k, float w, int s, int floors, int id)
        {
            Color wall = C(WallCol[s]), trim = C(TrimCol[s]);
            var body = s == 6 || s == 7 || s == 9 ? tile : s == 3 || s == 5 ? wood : plaster;
            const float H = 3.2f, U = 2.75f, D = 7;
            float top = H + U * (floors - 1);
            // shell: open shopfront, solid upper floors
            k.Box(body, V(w / 2, H + (top - H) / 2, D / 2), V(w, top - H, D), wall);
            foreach (float x in new[] { 0.16f, w - 0.16f }) k.Box(body, V(x, H / 2, D / 2), V(0.32f, H, D), wall);
            k.Box(body, V(w / 2, H / 2, D - 0.1f), V(w, H, 0.2f), wall);
            var goods = Mats.Toon("Goods" + Goods[s], "goods" + Goods[s], C(0xFFF1D8), 0, 0.5f);
            k.Quad(goods, V(w / 2, 1.55f, 1.55f), Vector3.back, Vector3.up, w, 2.9f, null, Mathf.Round(w / 3.2f));
            k.Quad(paint, V(w / 2, Curb + 0.02f, 0.8f), Vector3.up, Vector3.forward, w, 1.6f, C(0xB08A62));
            k.Quad(paint, V(w / 2, H - 0.05f, 0.8f), Vector3.down, Vector3.forward, w, 1.6f, C(0xE8D6B4));
            // counters inside
            for (int i = 0; i < 3; i++)
            {
                float x = w * (0.2f + 0.3f * i);
                k.Box(wood, V(x, 0.5f, 0.95f), V(1.5f, 0.8f, 0.5f));
                for (int j = 0; j < 5; j++)
                {
                    var c = Color.HSVToRGB(F(0, 1), F(0.35f, 0.75f), F(0.7f, 0.98f));
                    if (N(2) == 0)
                        k.Box(paint, V(x - 0.6f + j * 0.3f, 1.02f, 0.92f), V(0.2f, F(0.14f, 0.34f), 0.2f), c);
                    else k.Ball(paint, V(x - 0.6f + j * 0.3f, 1.0f, 0.92f), V(0.12f, 0.1f, 0.12f), c, 8, 6);
                }
            }
            // front frame, door and glass
            float door = N(2) == 0 ? w * 0.27f : w * 0.72f;
            k.Box(paint, V(w / 2, H - 0.12f, 0.05f), V(w - 0.6f, 0.24f, 0.14f), trim);
            float left = 0.32f, right = w - 0.32f;
            void Bay(float a, float b)
            {
                if (b - a < 0.4f) return;
                k.Box(body == tile ? tile : wood, V((a + b) / 2, 0.38f, 0.04f), V(b - a, 0.55f, 0.18f),
                    Color.Lerp(trim, Color.white, 0.15f));
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.25f));
                for (int i = 0; i <= n; i++)
                    k.Box(paint, V(Mathf.Lerp(a, b, i / (float)n), 1.8f, 0.05f), V(0.07f, 2.5f, 0.1f), trim);
                k.Box(paint, V((a + b) / 2, 2.4f, 0.05f), V(b - a, 0.06f, 0.09f), trim);
                k.Box(paint, V((a + b) / 2, 0.68f, 0.0f), V(b - a, 0.07f, 0.2f), trim);
                k.Quad(glass, V((a + b) / 2, 1.85f, 0.03f), Vector3.back, Vector3.up, b - a, 2.35f);
            }
            Bay(left, door - 0.85f);
            Bay(door + 0.85f, right);
            foreach (float dx in new[] { -0.82f, 0, 0.82f })
                k.Box(paint, V(door + dx, 1.55f, 0.12f), V(0.08f, 2.9f, 0.08f), trim);
            k.Box(paint, V(door, 0.28f, 0.12f), V(1.6f, 0.3f, 0.05f), trim);
            k.Quad(glass, V(door, 1.7f, 0.1f), Vector3.back, Vector3.up, 1.6f, 2.6f);
            foreach (float dx in new[] { -0.12f, 0.12f }) k.Box(paint, V(door + dx, 1.3f, 0.05f), V(0.03f, 0.4f, 0.05f), Steel);
            if (s == 7 || s == 4)
                k.Quad(Mats.Toon("Noren", "noren", s == 4 ? C(0xFFB0A0) : Color.white, 0, 0, 0, true), V(door, 2.35f, -0.06f),
                    Vector3.back, Vector3.up, 1.7f, 0.85f);
            // signboard and awning
            k.Box(paint, V(w / 2, H + 0.24f, -0.09f), V(w - 0.1f, 0.78f, 0.22f), trim);
            k.Quad(Mats.Toon("SignH" + s, "sign_h" + s), V(w / 2, H + 0.24f, -0.21f), Vector3.back, Vector3.up, 3.75f, 0.70f);
            foreach (float dx in new[] { -1.4f, 0, 1.4f })
            {
                k.Tube(paint, V(w / 2 + dx, H + 0.75f, -0.1f), V(w / 2 + dx, H + 0.8f, -0.5f), 0.018f, 0.018f, 5, Dark);
                k.Tube(paint, V(w / 2 + dx, H + 0.82f, -0.48f), V(w / 2 + dx, H + 0.7f, -0.56f), 0.03f, 0.08f, 8, Dark);
            }
            if (s != 7 && s != 9 || id % 2 == 0)
            {
                var aw = Mats.Toon("Awning" + Awn[s], "awning" + Awn[s], null, 0, 0, 0, true);
                float y0 = H - 0.17f, y1 = H - 0.72f, z1 = -1.35f, a = 0.25f, b = w - 0.25f, r = Mathf.Round((b - a) / 1.6f);
                k.Vert4(aw, V(a, y1, z1), V(a, y0, -0.05f), V(b, y0, -0.05f), V(b, y1, z1), Color.white, Vector2.zero, new Vector2(r, 1));
                k.Quad(aw, V((a + b) / 2, y1 - 0.12f, z1), Vector3.back, Vector3.up, b - a, 0.24f, C(0xF2ECE0), r);
                foreach (float x in new[] { a, b }) k.Tube(paint, V(x, y0 - 0.45f, 0), V(x, y1, z1), 0.018f, 0.018f, 5, Steel);
            }
            // upper floors
            for (int f = 1; f < floors; f++)
            {
                float y = H + U * (f - 1);
                int n = w > 8.2f ? 3 : 2;
                k.Box(paint, V(w / 2, y + U, -0.05f), V(w + 0.02f, 0.14f, 0.16f), Color.Lerp(wall, Dark, 0.25f));
                bool balcony = (id + f) % 3 == 0;
                for (int i = 0; i < n; i++)
                {
                    float x = w * (i + 0.75f) / (n + 0.5f);
                    k.Quad(Mats.Toon("Window" + (id + i) % 2, "window" + (id + i) % 2, null, 0, 0, 0.3f), V(x, y + 1.72f, -0.03f),
                        Vector3.back, Vector3.up, 1.65f, 1.35f);
                    k.Box(paint, V(x, y + 1.01f, -0.09f), V(1.85f, 0.08f, 0.22f), Cream);
                    k.Box(paint, V(x, y + 2.44f, -0.12f), V(1.9f, 0.06f, 0.3f), trim);
                    if (!balcony && (id + i) % 2 == 0)
                    {
                        k.Box(wood, V(x, y + 1.12f, -0.24f), V(1.5f, 0.2f, 0.26f));
                        k.Clump(N(2) == 0 ? flowers : bush, V(x, y + 1.32f, -0.26f), V(0.7f, 0.14f, 0.16f), 13, 0.42f, V(x, y, 0.4f), g,
                            0.4f);
                    }
                }
                if (balcony)
                {
                    k.Box(paint, V(w / 2, y + 0.62f, -0.5f), V(w - 0.8f, 0.12f, 1.0f), Cream);
                    for (float x = 0.5f; x <= w - 0.45f; x += 0.17f) k.Box(paint, V(x, y + 1.08f, -0.96f), V(0.03f, 0.85f, 0.03f), Dark);
                    k.Box(paint, V(w / 2, y + 1.52f, -0.96f), V(w - 0.8f, 0.06f, 0.07f), Dark);
                    k.Clump(bush, V(w * 0.3f, y + 0.9f, -1.0f), V(1.2f, 0.45f, 0.25f), 26, 0.6f, V(w * .3f, y, 0), g, 0.6f);
                    k.Clump(flowers, V(w * 0.75f, y + 1.0f, -0.9f), V(0.6f, 0.2f, 0.2f), 9, 0.42f, V(w * .7f, y, 0), g, 0.4f);
                }
                else
                {
                    float x = w - 0.62f;
                    k.Box(paint, V(x, y + 0.72f, -0.28f), V(0.85f, 0.62f, 0.4f), C(0xE4E8EA));
                    k.Tube(paint, V(x - 0.1f, y + 0.72f, -0.48f), V(x - 0.1f, y + 0.72f, -0.5f), 0.24f, 0.24f, 18, C(0x8794A0));
                    for (int i = 1; i < 4; i++)
                        k.Ring(paint, V(x - 0.1f, y + 0.72f, -0.505f), Vector3.forward, i * 0.065f, 0.008f, Dark, 14);
                    k.Box(paint, V(x, y + 0.38f, -0.26f), V(0.9f, 0.05f, 0.46f), Steel);
                }
            }
            k.Tube(paint, V(w - 0.1f, 0, -0.08f), V(w - 0.1f, top, -0.08f), 0.045f, 0.045f, 7, Color.Lerp(wall, Steel, 0.6f));
            // projecting vertical sign
            float vy = H + 1.9f;
            var vm = Mats.Toon("SignV" + s, "sign_v" + s);
            k.Box(paint, V(0.42f, vy, -0.72f), V(0.13f, 2.3f, 0.62f), Dark);
            k.Quad(vm, V(0.35f, vy, -0.72f), Vector3.left, Vector3.up, 0.55f, 2.2f);
            k.Quad(vm, V(0.49f, vy, -0.72f), Vector3.right, Vector3.up, 0.55f, 2.2f);
            foreach (float y in new[] { -0.8f, 0.8f })
                k.Tube(paint, V(0.42f, vy + y, 0), V(0.42f, vy + y, -0.45f), 0.025f, 0.025f, 5, Dark);
            // roof
            if (s % 3 != 0)
            {
                var rc = C(new[] { 0xBFD0DE, 0xC98F78, 0xA9C4B4 }[id % 3]);
                float ry = 1.5f, e = 0.65f, mid = D / 2;
                k.Vert4(roof, V(-0.1f, top - 0.05f, -e), V(-0.1f, top + ry, mid), V(w + 0.1f, top + ry, mid),
                    V(w + 0.1f, top - 0.05f, -e), rc, Vector2.zero, Vector2.one);
                k.Vert4(roof, V(w + 0.1f, top - 0.05f, D + e), V(w + 0.1f, top + ry, mid), V(-0.1f, top + ry, mid),
                    V(-0.1f, top - 0.05f, D + e), rc, Vector2.zero, Vector2.one);
                k.Box(paint, V(w / 2, top - 0.1f, -e + 0.04f), V(w + 0.2f, 0.12f, 0.1f), Dark);
                k.Tube(paint, V(-0.12f, top + ry, mid), V(w + 0.12f, top + ry, mid), 0.12f, 0.12f, 8, C(0x3A4656));
                k.Vert4(paint, V(w + 0.1f, top - 0.12f, -e), V(w + 0.1f, top - 0.12f, 0.1f), V(-0.1f, top - 0.12f, 0.1f),
                    V(-0.1f, top - 0.12f, -e), Timber, Vector2.zero, Vector2.one, Vector3.down);
                foreach (float x in new[] { 0f, w })
                {
                    k.Vert4(body, V(x, top, 0), V(x, top + ry, mid), V(x, top + ry, mid), V(x, top, D), wall, Vector2.zero, Vector2.one,
                        x == 0 ? Vector3.left : Vector3.right);
                    k.Vert4(body, V(x, top, D), V(x, top + ry, mid), V(x, top + ry, mid), V(x, top, 0), wall, Vector2.zero, Vector2.one,
                        x == 0 ? Vector3.left : Vector3.right);
                }
            }
            else
            {
                foreach (float z in new[] { 0.08f, D - 0.08f }) k.Box(body, V(w / 2, top + 0.35f, z), V(w, 0.7f, 0.16f), wall);
                foreach (float x in new[] { 0.08f, w - 0.08f }) k.Box(body, V(x, top + 0.35f, D / 2), V(0.16f, 0.7f, D), wall);
                k.Clump(leaves, V(w * 0.4f, top + 0.8f, 0.7f), V(w * 0.3f, 0.45f, 0.5f), 44, 0.9f, V(w * .4f, top - 1, 1.5f), g);
                k.Tube(paint, V(w * 0.8f, top, 2), V(w * 0.8f, top + 1.5f, 2), 0.55f, 0.55f, 16, C(0xB8C6CF));
            }
            Frontage(k, w, s, door, id);
        }

        void Frontage(Kit k, float w, int s, float door, int id)
        {
            void Pot(float x, float z, bool fl, float sc = 1)
            {
                k.Tube(paint, V(x, Curb, z), V(x, Curb + 0.32f * sc, z), 0.13f * sc, 0.19f * sc, 10,
                    C(new[] { 0xB5623A, 0xE4DDCB, 0x4C6F86 }[N(3)]));
                k.Clump(fl ? flowers : bush, V(x, Curb + 0.56f * sc, z), V(0.26f, 0.24f, 0.26f) * sc, 11, 0.44f * sc, V(x, Curb, z), g,
                    0.4f);
            }
            float free = door > w / 2 ? w * 0.25f : w * 0.72f;
            for (int i = 0; i < 4; i++) Pot(free - 1.1f + i * 0.55f, -0.34f + F(-.06f, .06f), N(5) < 2, F(0.8f, 1.15f));
            Pot(door - 1.05f, -0.3f, true);
            Pot(door + 1.05f, -0.3f, false, 1.2f);
            if (s == 2)
                for (int r = 0; r < 3; r++)
                {
                    k.Box(wood, V(free, Curb + 0.2f + r * 0.26f, -0.95f + r * 0.27f), V(2.6f, 0.05f, 0.3f));
                    k.Clump(flowers, V(free, Curb + 0.42f + r * 0.26f, -0.95f + r * 0.27f), V(1.2f, 0.12f, 0.12f), 22, 0.4f, V(free, 0, 0),
                        g, 0.3f);
                }
            if (s == 0 || s == 1 || s == 2 || s == 7)
            {
                int b = s == 7 ? 3 : s;
                var bm = Mats.Toon("Board" + b, "board" + b);
                var old = k.M;
                k.M = old * Matrix4x4.TRS(V(door + (door > w / 2 ? -1.5f : 1.5f), Curb, -1.35f), Quaternion.Euler(0, 38, 0), Vector3.one);
                foreach (int d in new[] { -1, 1 })
                {
                    var q = Quaternion.Euler(-d * 12, 0, 0);
                    k.Box(paint, V(0, 0.45f, d * 0.12f), V(0.6f, 0.92f, 0.03f), Timber, q);
                    k.Quad(bm, V(0, 0.47f, d * 0.145f), q * Vector3.forward * d, q * Vector3.up, 0.54f, 0.8f);
                }
                k.M = old;
            }
            if (s == 4 || s == 5 || s == 10)
                for (int i = 0; i < 3; i++)
                {
                    float x = w * (0.18f + 0.32f * i);
                    k.Tube(paint, V(x, 2.5f, -1.34f), V(x, 2.42f, -1.6f), 0.01f, 0.01f, 4, Dark);
                    k.Ball(Mats.Toon("Lantern", null, C(0xF0502E), 0, 0.45f), V(x, 2.14f, -1.6f), V(0.21f, 0.28f, 0.21f), null, 14, 10);
                    foreach (float y in new[] { 2.4f, 1.88f })
                        k.Tube(paint, V(x, y - 0.025f, -1.6f), V(x, y + 0.025f, -1.6f), 0.1f, 0.1f, 12, Black);
                }
            if (s == 0 || s == 10)
            {
                float x = free;
                k.Tube(wood, V(x, Curb + 0.68f, -1.15f), V(x, Curb + 0.72f, -1.15f), 0.4f, 0.4f, 18);
                k.Tube(paint, V(x, Curb, -1.15f), V(x, Curb + 0.68f, -1.15f), 0.035f, 0.035f, 6, Dark);
                foreach (float d in new[] { -0.7f, 0.7f })
                {
                    k.Tube(wood, V(x + d, Curb + 0.4f, -1.15f), V(x + d, Curb + 0.45f, -1.15f), 0.18f, 0.18f, 12);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f;
                        k.Tube(paint, V(x + d + Mathf.Cos(a) * .15f, Curb, -1.15f + Mathf.Sin(a) * .15f),
                            V(x + d, Curb + 0.42f, -1.15f), 0.015f, 0.015f, 5, Dark);
                    }
                }
            }
            if (s == 3 || s == 9 || s == 11)
            {
                var c = s == 9 ? C(0x8FC7E0) : C(0xC69058);
                for (int i = 0; i < 5; i++)
                {
                    var p = V(free - 0.6f + i % 3 * 0.6f, Curb + 0.17f + i / 3 * 0.33f, -1.0f);
                    k.Box(wood, p, V(0.54f, 0.3f, 0.4f), c);
                    for (int j = 0; j < 3; j++)
                        k.Ball(paint, p + V(-0.16f + j * 0.16f, 0.16f, 0), V(0.085f, 0.07f, 0.09f),
                            Color.HSVToRGB(s == 9 ? 0.55f : F(0.02f, 0.13f), s == 9 ? 0.25f : 0.8f, 0.92f), 7, 5);
                }
            }
            if (id % 3 == 1) Bike(k, V(free + 0.2f, Curb, -1.75f), N(2) == 0 ? C(0x2E9A93) : C(0xC94F3D));
            if (id % 4 == 2)
                Vending(k, V(door > w / 2 ? 0.85f : w - 0.85f, Curb, -0.55f));
            else if (id % 4 == 0) Notice(k, V(door > w / 2 ? 0.95f : w - 0.95f, Curb, -1.95f), id);
        }

        void SolidLocal(Kit k, Vector3 c, Vector3 s)
        {
            var p = k.M.MultiplyPoint3x4(c);
            var q = k.M.rotation;
            Solid(p, s, q.eulerAngles.y);
        }

        void Vending(Kit k, Vector3 p)
        {
            k.Box(gloss, p + V(0, 0.95f, 0), V(1.05f, 1.86f, 0.75f), C(0xC4201D));
            k.Quad(Mats.Toon("Vending", "vending", null, 0, 0.35f), p + V(0, 0.95f, -0.38f), Vector3.back, Vector3.up, 1.0f, 1.8f);
            foreach (int s in new[] { -1, 1 })
            {
                int a = s < 0 ? 0 : 4;
                k.Quad(Mats.Toon("Poster" + a, "poster" + a), p + V(s * 0.53f, 1.15f, 0), V(s, 0, 0), Vector3.up, 0.5f, 0.68f);
            }
            k.Box(paint, p + V(0, 0.03f, 0), V(1.0f, 0.08f, 0.7f), Black);
            SolidLocal(k, p + V(0, 0.95f, 0), V(1.05f, 1.9f, 0.75f));
            var v = new GameObject("Vendor").AddComponent<Vendor>();
            v.transform.SetParent(root, false);
            v.transform.SetPositionAndRotation(k.M.MultiplyPoint3x4(p), k.M.rotation * Quaternion.Euler(0, 180, 0));
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(v.transform, false);
            l.transform.localPosition = V(0, 1.3f, 0.9f);
            l.type = LightType.Point;
            l.range = 4;
            l.color = new Color(1, 0.55f, 0.75f);
            l.enabled = false;
            v.lamp = l;
        }

        /// The night festival on top of the finished street: lanterns over the kerbs, stalls on the road, an arch at both ends. Every mesh gets a name of its own.
        public void Festival()
        {
            var lamp = Mats.Toon("Lantern", null, C(0xF0502E), 0, 0.45f);
            var white = Mats.Toon("LanternPale", null, C(0xFFE3B0), 0, 0.45f);
            var k = new Kit();
            int n = 0;
            for (float z = -56; z <= 56; z += 7, n++)
            {
                Vector3 Hang(float t) => V(Mathf.Lerp(-Front, Front, t), 5.0f - 1.35f * 4 * t * (1 - t), z);
                for (int i = 0; i < 14; i++)
                    k.Tube(paint, Hang(i / 14f), Hang((i + 1) / 14f), 0.012f, 0.012f, 4, C(0x1E2A3A), false);
                foreach (float x in new[] { -3.1f, -1.05f, 1.05f, 3.1f })
                {
                    bool main = Mathf.Abs(x) > 2;
                    float y = Hang(x / (2 * Front) + 0.5f).y, s = main ? 1.15f : 0.8f;
                    var c = V(x, main ? 3.3f : y - 0.42f, z);
                    var m = (n + (x > 0 ? 1 : 0)) % 2 == 0 ? lamp : white;
                    k.Tube(paint, V(x, y, z), c + V(0, 0.3f * s, 0), 0.008f, 0.008f, 4, Dark);
                    k.Ball(m, c, V(0.23f, 0.30f, 0.23f) * s, null, 14, 10);
                    foreach (float d in new[] { -0.28f, 0.28f })
                        k.Tube(paint, c + V(0, (d - 0.02f) * s, 0), c + V(0, (d + 0.02f) * s, 0), 0.115f * s, 0.115f * s, 12, Black);
                }
            }
            k.Emit("Festival lanterns", root, true, false);

            Physics.SyncTransforms();
            int made = 0;
            foreach (int side in new[] { 1, -1 })
            {
                float last = -99;
                for (float z = side > 0 ? -45 : -39; z < 46; z += 0.5f)
                {
                    if (z - last < 11.5f || made > 13) continue;
                    if (Physics.CheckBox(V(side * 3.55f, 1.2f, z), V(0.95f, 0.8f, 1.75f), Quaternion.identity, ~0,
                        QueryTriggerInteraction.Ignore))
                        continue;
                    bool near = false;
                    foreach (var s in spawns) near |= Mathf.Sign(s.position.x) == side && Mathf.Abs(s.position.z - z) < 3.4f;
                    foreach (var v in root.GetComponentsInChildren<Vendor>())
                        near |= Mathf.Sign(v.transform.position.x) == side && Mathf.Abs(v.transform.position.z - z) < 2.9f;
                    if (near) continue;
                    last = z;
                    Yatai(side, z, made++);
                }
            }
            Debug.Log("[Street] stalls " + made);
            var a = new Kit();
            var arch = Mats.Toon("Arch", "arch");
            foreach (float z in new[] { -47.5f, 50f })
            {
                foreach (int s in new[] { -1, 1 })
                {
                    var p = V(s * 3.95f, Curb, z);
                    a.Tube(paint, p, p + Vector3.up * 5.2f, 0.09f, 0.08f, 10, Vermilion);
                    a.Tube(paint, p, p + Vector3.up * 0.5f, 0.16f, 0.16f, 10, Black);
                    Solid(p + Vector3.up, V(0.24f, 2, 0.24f));
                }
                a.Box(paint, V(0, 5.0f, z), V(8.4f, 1.38f, 0.16f), Timber);
                foreach (int d in new[] { -1, 1 }) a.Quad(arch, V(0, 5.0f, z + d * 0.085f), V(0, 0, d), Vector3.up, 8.2f, 1.28f);
            }
            a.Emit("Festival arch", root);
        }

        /// A stall: posts, striped roof, a banner nobody proofread, and something round on the counter.
        void Yatai(int side, float z, int i)
        {
            int s = i % 6;
            var k = new Kit { M = Matrix4x4.TRS(V(side * 3.55f, 0, z), Quaternion.Euler(0, side > 0 ? 90 : -90, 0), Vector3.one) };
            var cloth = Mats.Toon("StallCloth" + new[] { 3, 1, 2, 3, 4, 0 }[s], "awning" + new[] { 3, 1, 2, 3, 4, 0 }[s], null, 0, 0, 0,
                true);
            var sign = Mats.Toon("Yatai" + s, "yatai" + s, null, 0, 0, 0, true);
            const float W = 2.7f, D = 1.35f;
            foreach (int x in new[] { -1, 1 })
                foreach (int d in new[] { -1, 1 })
                    k.Tube(paint, V(x * (W / 2 - 0.05f), 0, d * (D / 2 - 0.05f)), V(x * (W / 2 - 0.05f), 2.45f, d * (D / 2 - 0.05f)),
                        0.03f, 0.03f, 7, Timber);
            k.Box(wood, V(0, 0.45f, -D / 2 + 0.28f), V(W - 0.1f, 0.9f, 0.5f));
            k.Quad(cloth, V(0, 0.50f, -D / 2 + 0.02f), Vector3.back, Vector3.up, W - 0.05f, 0.72f, null, 3);
            k.Box(paint, V(0, 0.92f, -D / 2 + 0.28f), V(W, 0.05f, 0.58f), C(0xD9B07A));
            float y0 = 2.72f, y1 = 2.36f;
            k.Vert4(cloth, V(-W / 2 - 0.15f, y1, -D / 2 - 0.42f), V(-W / 2 - 0.15f, y0, 0.1f), V(W / 2 + 0.15f, y0, 0.1f),
                V(W / 2 + 0.15f, y1, -D / 2 - 0.42f), Color.white, Vector2.zero, new Vector2(2, 1));
            k.Vert4(cloth, V(W / 2 + 0.15f, y1, D / 2 + 0.2f), V(W / 2 + 0.15f, y0, 0.1f), V(-W / 2 - 0.15f, y0, 0.1f),
                V(-W / 2 - 0.15f, y1, D / 2 + 0.2f), Color.white, Vector2.zero, new Vector2(2, 1));
            k.Quad(sign, V(0, 2.06f, -D / 2 - 0.40f), Vector3.back, Vector3.up, W + 0.1f, 0.62f);
            k.Quad(Mats.Toon("StallBack", null, C(0xFFE0B0), 0, 0.15f), V(0, 1.6f, D / 2 - 0.06f), Vector3.back, Vector3.up, W - 0.1f,
                1.5f);
            k.Quad(cloth, V(0, 1.2f, D / 2 - 0.04f), Vector3.forward, Vector3.up, W - 0.1f, 2.3f, null, 2);
            foreach (int x in new[] { -1, 1 })
            {
                var c = V(x * (W / 2 - 0.02f), 1.94f, -D / 2 - 0.50f);
                k.Ball(Mats.Toon("LanternStall", null, C(0xF6452E), 0, 0.5f), c, V(0.13f, 0.17f, 0.13f), null, 12, 8);
                foreach (float d in new[] { -0.16f, 0.16f })
                    k.Tube(paint, c + V(0, d - 0.012f, 0), c + V(0, d + 0.012f, 0), 0.065f, 0.065f, 10, Black);
            }
            for (int j = 0; j < 11; j++)
            {
                float x = -1.15f + j * 0.23f, z0 = -D / 2 + 0.20f;
                switch (s)
                {
                    case 0:
                        for (int q = 0; q < 2; q++) k.Ball(paint, V(x, 0.99f, z0 + q * 0.17f), Vector3.one * 0.062f, C(0xB9742F), 8, 6);
                        break;
                    case 1:
                        if (j % 3 == 0)
                        {
                            k.Box(paint, V(x + 0.15f, 0.97f, z0 + 0.08f), V(0.34f, 0.05f, 0.26f), C(0xF7F6F0));
                            k.Clump(leaves, V(x + 0.15f, 1.02f, z0 + 0.08f), V(0.13f, 0.03f, 0.1f), 3, 0.12f, V(x, 0, 0), g, 0);
                        }
                        break;
                    case 2:
                        k.Ball(gloss, V(x, 1.10f, z0 + 0.08f), Vector3.one * 0.09f, C(0x9ED8EE), 10, 8);
                        k.Ball(paint, V(x, 1.09f, z0 + 0.0f), V(0.035f, 0.02f, 0.02f), C(0xF0502E), 7, 5);
                        break;
                    case 3:
                        k.Tube(paint, V(x, 0.94f, z0 + 0.08f), V(x, 1.10f, z0 + 0.08f), 0.007f, 0.007f, 5, Cream);
                        k.Ball(gloss, V(x, 1.15f, z0 + 0.08f), Vector3.one * 0.068f, C(0xD4182C), 10, 8);
                        break;
                    case 4:
                        k.Tube(paint, V(x, 0.94f, z0 + 0.08f), V(x, 1.15f, z0 + 0.08f), 0.007f, 0.007f, 5, Cream);
                        k.Ball(paint, V(x, 1.27f, z0 + 0.08f), V(0.10f, 0.14f, 0.10f), C(new[] { 0xFFC4DC, 0xC8E8FF, 0xFFF3C8 }[j % 3]), 9,
                            7);
                        break;
                    default: k.Box(paint, V(x, 1.04f, z0 + 0.1f), V(0.12f, 0.2f, 0.09f), Color.HSVToRGB(j / 11f, 0.6f, 0.95f)); break;
                }
            }
            k.Emit("Yatai " + i, root);
            Solid(V(side * 3.55f, 1.2f, z), V(D, 2.4f, W));
        }

        void Notice(Kit k, Vector3 p, int id)
        {
            foreach (float x in new[] { -0.72f, 0.72f })
            {
                k.Box(paint, p + V(x, 0.95f, 0), V(0.09f, 1.9f, 0.09f), C(0x28506E));
                k.Box(paint, p + V(x, 0.08f, 0), V(0.22f, 0.16f, 0.22f), C(0xC9CDD2));
            }
            k.Box(paint, p + V(0, 1.38f, 0), V(1.42f, 1.12f, 0.08f), C(0x28506E));
            k.Box(paint, p + V(0, 2.02f, 0), V(1.75f, 0.07f, 0.5f), C(0xC9502F));
            for (int i = 0; i < 2; i++)
            {
                int a = (id + i) % 6;
                k.Quad(Mats.Toon("Poster" + a, "poster" + a), p + V(-0.34f + i * 0.68f, 1.38f, -0.05f), Vector3.back, Vector3.up, 0.6f,
                    0.8f + 0.1f * i);
                a = (a + 3) % 6;
                k.Quad(Mats.Toon("Poster" + a, "poster" + a), p + V(-0.34f + i * 0.68f, 1.38f, 0.05f), Vector3.forward, Vector3.up,
                    0.6f, 0.85f);
            }
            SolidLocal(k, p + V(0, 1, 0), V(1.6f, 2, 0.2f));
        }

        void Bike(Kit k, Vector3 p, Color c)
        {
            Vector3 a = p + V(-0.52f, 0.32f, 0), b = p + V(0.52f, 0.32f, 0), seat = p + V(-0.2f, 0.82f, 0.02f),
                head = p + V(0.36f, 0.86f, 0), crank = p + V(-0.06f, 0.32f, 0);
            foreach (var w in new[] { a, b })
            {
                k.Ring(paint, w, Vector3.forward, 0.3f, 0.018f, Black, 22);
                k.Ring(paint, w, Vector3.forward, 0.27f, 0.008f, Steel, 22);
                for (int i = 0; i < 8; i++)
                {
                    var d = Quaternion.Euler(0, 0, i * 45) * Vector3.right * 0.27f;
                    k.Tube(paint, w, w + d, 0.003f, 0.003f, 3, Steel, false);
                }
            }
            void T(Vector3 x, Vector3 y, float r, Color q) => k.Tube(paint, x, y, r, r, 6, q);
            T(a, crank, 0.014f, c);
            T(a, seat, 0.012f, c);
            T(crank, seat, 0.018f, c);
            T(crank, head - V(0.02f, 0.2f, 0), 0.02f, c);
            T(seat - V(0, 0.08f, 0), head - V(0, 0.1f, 0), 0.018f, c);
            T(head, b, 0.017f, c);
            T(head, head + V(-0.03f, 0.14f, 0), 0.014f, Steel);
            T(head + V(-0.03f, 0.14f, -0.26f), head + V(-0.03f, 0.14f, 0.26f), 0.013f, Steel);
            k.Ball(paint, seat + V(0, 0.05f, 0), V(0.13f, 0.035f, 0.08f), Timber, 10, 6);
            k.Box(wood, head + V(0.2f, -0.06f, 0), V(0.28f, 0.2f, 0.32f), C(0xD9B07A));
            k.Box(paint, a + V(0, 0.36f, 0), V(0.34f, 0.02f, 0.16f), Steel);
            T(crank, p + V(-0.1f, 0.0f, -0.16f), 0.01f, Steel);
        }

        void Poles()
        {
            var k = new Kit();
            var wires = new Kit();
            var tops = new List<Vector3>[] { new List<Vector3>(), new List<Vector3>() };
            string[] names = { "dir0", "dir1", "dir2", "dir3", "dir4" };
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 7; i++)
                {
                    int s = side * 2 - 1;
                    float z = -49 + i * 16.3f + side * 6.5f;
                    if (z > 55) continue;
                    var b = V(s * (Road + 0.62f), Curb, z);
                    const float H = 9.2f;
                    k.Tube(paint, b, b + Vector3.up * H, 0.17f, 0.11f, 12, C(0x8F9BA8));
                    for (int q = 0; q < 6; q++)
                        k.Tube(paint, b + Vector3.up * (0.45f + q * 0.2f), b + Vector3.up * (0.65f + q * 0.2f), 0.178f, 0.177f, 12,
                            q % 2 == 0 ? Yellow : C(0x26395A), false);
                    k.Box(paint, b + V(0, 2.35f, 0) - V(s * 0.17f, 0, 0), V(0.03f, 0.6f, 0.3f), C(0x24486B));
                    foreach (float y in new[] { 7.6f, 8.5f })
                    {
                        k.Box(paint, b + V(0, y, 0), V(1.7f, 0.09f, 0.09f), C(0x6F7B88));
                        foreach (float x in new[] { -0.75f, -0.35f, 0.35f, 0.75f })
                            k.Tube(paint, b + V(x, y + 0.05f, 0), b + V(x, y + 0.2f, 0), 0.035f, 0.05f, 7, Cream);
                    }
                    if (i % 2 == 0)
                    {
                        k.Tube(paint, b + V(-s * 0.35f, 6.2f, 0), b + V(-s * 0.35f, 7.1f, 0), 0.27f, 0.27f, 14, C(0xB9C3CC));
                        k.Box(paint, b + V(-s * 0.2f, 6.65f, 0), V(0.3f, 0.1f, 0.1f), Dark);
                    }
                    k.Tube(paint, b + V(0, 5.3f, 0), b + V(-s * 1.7f, 5.55f, 0), 0.035f, 0.03f, 7, C(0x3D5C78));
                    k.Box(paint, b + V(-s * 1.8f, 5.52f, 0), V(0.95f, 0.1f, 0.26f), C(0x3D5C78));
                    k.Quad(Mats.Toon("LampGlow", null, C(0xFFF6DC), 0, 1.2f), b + V(-s * 1.8f, 5.465f, 0), Vector3.down,
                        Vector3.forward, 0.85f, 0.2f);
                    int d0 = (i + side * 2) % 5;
                    for (int q = 0; q < 2; q++)
                    {
                        var dm = Mats.Toon("Dir" + (d0 + q) % 5, names[(d0 + q) % 5]);
                        var c = b + V(-s * 0.72f, 3.35f + q * 0.42f, 0);
                        k.Box(paint, c, V(1.14f, 0.4f, 0.09f), C(0x1B4E9B));
                        k.Quad(dm, c + V(0, 0, -0.05f), Vector3.back, Vector3.up, 1.1f, 0.367f);
                        k.Quad(dm, c + V(0, 0, 0.05f), Vector3.forward, Vector3.up, 1.1f, 0.367f);
                    }
                    Solid(b + Vector3.up * 2, V(0.36f, 4, 0.36f));
                    tops[side].Add(b);
                }
            void Wire(Vector3 a, Vector3 b, float sag, float r = 0.014f)
            {
                Vector3 p = a;
                for (int i = 1; i <= 10; i++)
                {
                    float t = i / 10f;
                    var q = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t));
                    wires.Tube(paint, p, q, r, r, 4, C(0x1E2A3A), false);
                    p = q;
                }
            }
            foreach (var l in tops)
                for (int i = 0; i + 1 < l.Count; i++)
                {
                    foreach (float y in new[] { 7.8f, 8.7f })
                        foreach (float x in new[] { -0.75f, -0.35f, 0.35f, 0.75f })
                            Wire(l[i] + V(x, y, 0), l[i + 1] + V(x, y, 0), F(0.35f, 0.6f));
                    Wire(l[i] + V(0, 6.3f, 0), l[i + 1] + V(0, 6.3f, 0), 0.7f, 0.028f);
                }
            for (int i = 0; i < Mathf.Min(tops[0].Count, tops[1].Count); i++)
            {
                Wire(tops[0][i] + V(0, 7.2f, 0), tops[1][i] + V(0, 7.0f, 0), 0.5f);
                Wire(tops[0][i] + V(0, 6.5f, 0), V(-Front, 5.4f, tops[0][i].z + 5), 0.2f);
                Wire(tops[1][i] + V(0, 6.5f, 0), V(Front, 5.4f, tops[1][i].z - 5), 0.2f);
            }
            foreach (float z in new[] { -30f, 13f })
            {
                var p = V(Road + 0.5f, Curb, z);
                k.Tube(gloss, p, p + Vector3.up * 0.35f, 0.24f, 0.24f, 18, Black);
                k.Tube(gloss, p + Vector3.up * 0.35f, p + Vector3.up * 1.2f, 0.225f, 0.225f, 18, C(0xD4302A));
                k.Tube(gloss, p + Vector3.up * 1.2f, p + Vector3.up * 1.27f, 0.28f, 0.28f, 18, C(0xD4302A));
                k.Ball(gloss, p + Vector3.up * 1.27f, V(0.26f, 0.1f, 0.26f), C(0xD4302A), 18, 8);
                k.Box(paint, p + V(-0.22f, 1.02f, 0), V(0.05f, 0.05f, 0.24f), Black);
                k.Box(paint, p + V(-0.22f, 0.78f, 0), V(0.03f, 0.2f, 0.2f), Color.white);
                Solid(p + Vector3.up * 0.65f, V(0.5f, 1.4f, 0.5f));
            }
            var hb = V(Road + 0.6f, Curb, 24);
            k.Tube(paint, hb, hb + Vector3.up * 4.6f, 0.06f, 0.06f, 8, C(0x3D5C78));
            k.Box(paint, hb + V(-0.95f, 4.1f, 0), V(1.9f, 0.98f, 0.1f), C(0x23586B));
            k.Quad(Mats.Toon("Harbor", "harbor"), hb + V(-0.95f, 4.1f, -0.055f), Vector3.back, Vector3.up, 1.82f, 0.91f);
            k.Quad(Mats.Toon("Harbor", "harbor"), hb + V(-0.95f, 4.1f, 0.055f), Vector3.forward, Vector3.up, 1.82f, 0.91f);
            k.Emit("Poles and signs", root);
            wires.Emit("Wires", root);
        }

        GameObject TreeMesh(string name, Material leaf, bool cherry, int seed)
        {
            var r = new System.Random(seed);
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var k = new Kit();
            var bark = cherry ? C(0x6B5560) : C(0x75665C);
            var crown = V(0, 4.9f, 0);
            void Grow(Vector3 p, Vector3 d, float len, float rad, int depth)
            {
                for (int i = 0; i < 3; i++)
                {
                    var q = p + d * (len / 3);
                    float r1 = rad * 0.86f;
                    k.Tube(paint, p, q, rad, r1, depth > 1 ? 9 : 6, Color.Lerp(bark, Color.white, R(0, 0.08f)), false);
                    if (depth > 1) k.Ball(paint, q, Vector3.one * r1, bark, 10, 7);
                    p = q;
                    rad = r1;
                    d = (d + V(R(-.18f, .18f), R(-.05f, .14f), R(-.18f, .18f))).normalized;
                }
                if (depth == 0)
                {
                    k.Clump(leaf, p, V(1, 0.8f, 1) * R(0.7f, 1.15f), cherry ? 34 : 24, cherry ? 0.95f : 1.0f, crown, r);
                    return;
                }
                int n = depth == 3 ? 4 : 3;
                float a0 = R(0, 6.28f);
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + i * 6.283f / n + R(-.35f, .35f);
                    var o = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Grow(p, (d * R(0.45f, 0.75f) + o * R(0.65f, 0.95f) + Vector3.up * 0.22f).normalized, len * R(0.56f, 0.72f),
                        rad * 0.66f, depth - 1);
                }
            }
            Grow(V(0, -0.1f, 0), V(R(-.1f, .1f), 1, R(-.1f, .1f)).normalized, 3.0f, 0.22f, 3);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f;
                k.Tube(paint, V(0, 0.28f, 0), V(Mathf.Cos(a) * 0.42f, -0.05f, Mathf.Sin(a) * 0.42f), 0.13f, 0.05f, 6, bark);
            }
            return k.Emit(name, root);
        }

        void Trees()
        {
            var cherry = new[]
            {
                TreeMesh("Cherry A", sakura, true, 3),
                TreeMesh("Cherry B", sakura, true, 11),
                TreeMesh("Cherry C", sakura, true, 27)
            };
            var green = new[] { TreeMesh("Green A", leaves, false, 5), TreeMesh("Green B", leaves, false, 14) };
            var beds = new Kit();
            int n = 0;
            foreach (int s in new[] { -1, 1 })
                for (float z = -46 + (s > 0 ? 5 : 0); z < 53; z += F(9.5f, 12f))
                {
                    bool pink = n % 5 != 3;
                    var src = pink ? cherry[n % 3] : green[n % 2];
                    n++;
                    var p = V(s * (Road + 0.95f), Curb, z);
                    var t = Object.Instantiate(src, root);
                    t.name = src.name;
                    t.transform.position = p;
                    t.transform.rotation = Quaternion.Euler(0, F(0, 360), 0);
                    t.transform.localScale = Vector3.one * F(0.9f, 1.12f);
                    GameObjectNoBatch(t);
                    foreach (var (c, q) in new[]
                    {
                        (V(0, 0.09f, -0.6f), V(1.3f, 0.18f, 0.12f)),
                        (V(0, 0.09f, 0.6f), V(1.3f, 0.18f, 0.12f)),
                        (V(-0.6f, 0.09f, 0), V(0.12f, 0.18f, 1.3f)),
                        (V(0.6f, 0.09f, 0), V(0.12f, 0.18f, 1.3f))
                    })
                        beds.Box(paint, p + c, q, C(0xC3C3BD));
                    beds.Quad(paint, p + V(0, 0.08f, 0), Vector3.up, Vector3.forward, 1.1f, 1.1f, C(0x6B5545));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.05f;
                        beds.Clump(i % 3 == 0 ? flowers : bush, p + V(Mathf.Cos(a) * 0.4f, 0.26f, Mathf.Sin(a) * 0.4f),
                            V(0.24f, 0.2f, 0.24f), 9, 0.46f, p, g, 0.4f);
                    }
                    Solid(p + Vector3.up * 1.4f, V(0.5f, 2.8f, 0.5f));
                }
            beds.Emit("Tree beds", root);
            foreach (var t in cherry) Object.DestroyImmediate(t);
            foreach (var t in green) Object.DestroyImmediate(t);
        }

        static void GameObjectNoBatch(GameObject t) => UnityEditor.GameObjectUtility.SetStaticEditorFlags(t,
            UnityEditor.StaticEditorFlags.OccludeeStatic);

        public static void Torii(Kit k, Vector3 p, float w, float h, Color c)
        {
            var m = Mats.Paint;
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(m, p + V(s * w / 2, 0, 0), p + V(s * w / 2 * 0.96f, h, 0), 0.27f, 0.23f, 16, c);
                k.Tube(m, p + V(s * w / 2, 0, 0), p + V(s * w / 2, 0.5f, 0), 0.33f, 0.33f, 16, Black);
            }
            k.Box(m, p + V(0, h * 0.8f, 0), V(w + 1.0f, 0.36f, 0.26f), c);
            k.Box(m, p + V(0, h + 0.02f, 0), V(w + 1.9f, 0.4f, 0.42f), c);
            k.Box(m, p + V(0, h + 0.34f, 0), V(w + 2.5f, 0.24f, 0.62f), Black);
            k.Box(m, p + V(0, h * 0.9f, 0), V(0.62f, 0.72f, 0.2f), C(0x3A2A24));
        }

        void Harbour()
        {
            var k = new Kit();
            Torii(k, V(0, 0, 56.5f), 9.4f, 7.2f, Vermilion);
            foreach (int s in new[] { -1, 1 }) Solid(V(s * 4.7f, 2, 56.5f), V(0.6f, 4, 0.6f));
            k.Quad(asphalt, V(0, -0.01f, 66), Vector3.up, Vector3.forward, 60, 14);
            k.Box(paint, V(0, 0.02f, 66), V(60, 0.05f, 4.4f), C(0xA79F95));
            for (float x = -29; x < 29; x += 0.75f)
                if (Mathf.Abs(x) > 4) k.Box(paint, V(x, 0.08f, 66), V(0.24f, 0.1f, 2.5f), C(0x6B5A50));
            foreach (float z in new[] { 65.3f, 66.7f }) k.Box(paint, V(0, 0.15f, z), V(60, 0.12f, 0.08f), Steel);
            k.Box(paint, V(0, 0.09f, 66), V(7.6f, 0.1f, 4.2f), C(0x8E97A3));
            for (float x = -28; x <= 28; x += 1.4f) k.Box(paint, V(x, 0.55f, 71), V(0.09f, 1.1f, 0.09f), C(0x2E4A60));
            foreach (float y in new[] { 0.35f, 0.7f, 1.08f }) k.Box(paint, V(0, y, 71), V(57, 0.06f, 0.06f), C(0x2E4A60));
            k.Box(paint, V(0, -1.6f, 72), V(60, 3.1f, 0.6f), C(0xB9BDBD));
            k.Emit("Harbour", root);
            Solid(V(0, 2, 61.4f), V(30, 6, 0.5f));
            foreach (int s in new[] { -1, 1 }) Spawn(V(s * 10.5f, 0, 57.4f));   // round the corner, out of sight

            var sea = new GameObject("Sea");
            sea.transform.SetParent(root, false);
            var sm = Mats.Get("Sea", "Street/Sea");
            var q = new Kit();
            q.Quad(sm, V(0, -1.9f, 470), Vector3.up, Vector3.forward, 1600, 800);
            q.Emit("Sea surface", sea.transform, true, false);
            var hills = new Kit();
            var r = new System.Random(4);
            for (int i = 0; i < 15; i++)
            {
                float x = -420 + i * 60 + (float)r.NextDouble() * 30;
                hills.Ball(paint, V(x, -6, 560 + r.Next(80)), V(70 + r.Next(50), 26 + r.Next(34), 40),
                    i % 2 == 0 ? C(0x6FAE8C) : C(0x7DB8A8), 18, 10);
            }
            hills.Emit("Islands", root, true, false);

            var cr = new GameObject("Crossing").AddComponent<Crossing>();
            cr.transform.SetParent(root, false);
            var la = new List<Renderer>();
            var lb = new List<Renderer>();
            var arms = new List<Transform>();
            cr.lampOn = Mats.Toon("LampOn", null, C(0xFF3A2A), 0, 2.2f);
            cr.lampOff = Mats.Toon("LampOff", null, C(0x5E1A18));
            foreach (int s in new[] { -1, 1 })
            {
                var c = new Kit();
                var b = V(s * 4.35f, 0, 60.4f);
                for (int i = 0; i < 9; i++)
                    c.Tube(paint, b + Vector3.up * (i * 0.36f), b + Vector3.up * ((i + 1) * 0.36f), 0.075f, 0.075f, 10,
                        i % 2 == 0 ? Yellow : Black, i == 8);
                foreach (int d in new[] { -1, 1 })
                    for (int i = 0; i < 6; i++)
                    {
                        var rot = Quaternion.Euler(0, 0, d * 42);
                        c.Box(paint, b + V(0, 3.05f, -0.1f - d * 0.015f) + rot * V(-0.6f + i * 0.24f, 0, 0), V(0.24f, 0.19f, 0.03f),
                            i % 2 == 0 ? Yellow : Black, rot);
                    }
                c.Box(paint, b + V(0, 2.25f, -0.06f), V(1.02f, 0.1f, 0.08f), Black);
                foreach (int d in new[] { -1, 1 })
                    c.Tube(paint, b + V(d * 0.38f, 2.25f, -0.06f), b + V(d * 0.38f, 2.25f, -0.14f), 0.21f, 0.21f, 18, Black);
                c.Box(paint, b + V(0, 0.75f, 0), V(0.42f, 0.7f, 0.36f), C(0xE8E2D0));
                c.Emit("Signal " + s, cr.transform, false);
                Solid(b + Vector3.up, V(0.4f, 2, 0.4f));
                foreach (int d in new[] { -1, 1 })
                {
                    var l = new Kit();
                    l.Tube(cr.lampOff, V(0, 0, 0), V(0, 0, -0.05f), 0.15f, 0.13f, 18);
                    var o = l.Emit($"Lamp {s}{d}", cr.transform, false, false);
                    o.transform.position = b + V(d * 0.38f, 2.25f, -0.15f);
                    (d < 0 ? la : lb).Add(o.GetComponent<Renderer>());
                }
                var arm = new Kit();
                for (int i = 0; i < 9; i++)
                    arm.Tube(paint, V(i * 0.46f, 0, 0), V((i + 1) * 0.46f, 0, 0), 0.04f, 0.037f, 8, i % 2 == 0 ? Yellow : Black, i == 8);
                var pivot = new GameObject("Arm " + s).transform;
                pivot.SetParent(cr.transform, false);
                pivot.position = b + V(-s * 0.1f, 1.0f, 0.1f);
                pivot.rotation = Quaternion.Euler(0, s > 0 ? 180 : 0, 0);
                var hinge = new GameObject("Hinge").transform;
                hinge.SetParent(pivot, false);
                arm.Emit("Bar " + s, hinge, false);
                arms.Add(hinge);
            }
            cr.arms = arms.ToArray();
            cr.lampsA = la.ToArray();
            cr.lampsB = lb.ToArray();
            var tr = new Kit();
            var tm = Mats.Toon("Train", "train", null, 0, 0, 0.15f);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 17.6f;
                tr.Box(paint, V(x, 2.25f, 0), V(17.2f, 3.1f, 2.7f), C(0xF1EFE4));
                foreach (int s in new[] { -1, 1 }) tr.Quad(tm, V(x, 2.25f, s * 1.36f), V(0, 0, s), Vector3.up, 17.2f, 3.1f);
                tr.Box(paint, V(x, 3.95f, 0), V(16.6f, 0.35f, 2.3f), C(0xB9C3CC));
                tr.Box(paint, V(x, 0.45f, 0), V(15, 0.6f, 2.2f), Dark);
                tr.Box(paint, V(x + 8.8f, 1.6f, 0), V(0.5f, 1.8f, 1.6f), Dark);
            }
            var tg = tr.Emit("Train", cr.transform, false);
            tg.transform.position = V(0, 0.2f, 66);
            cr.train = tg.transform;
        }

        void Shrine()
        {
            var k = new Kit();
            Torii(k, V(0, 0, -57.5f), 7.6f, 6.2f, Vermilion);
            foreach (int s in new[] { -1, 1 }) Solid(V(s * 3.8f, 2, -57.5f), V(0.6f, 4, 0.6f));
            const int steps = 44;
            const float rise = 0.17f, run = 0.36f, z0 = -60;
            k.Quad(paving, V(0, 0.006f, -59), Vector3.up, Vector3.forward, 14, 6);
            for (int i = 0; i < steps; i++)
                k.Box(paving, V(0, (i + 0.5f) * rise, z0 - (i + 0.5f) * run), V(6.4f, rise, run + 0.02f),
                    i % 11 == 10 ? C(0xE0E4EA) : C(0xC8D0DA));
            float ty = steps * rise, tz = z0 - steps * run;
            var turf = C(0x7FB063);
            k.Quad(paint, V(0, -0.03f, -112), Vector3.up, Vector3.forward, 120, 100, turf);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(paint, V(s * 14.2f, -0.5f, -72), V(9.6f, 7.4f, 11.5f), turf, 28, 14);
                k.Ball(paint, V(s * 27, -0.5f, -84), V(17, 12, 18), C(0x74A95F), 24, 12);
            }
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f, y = t * ty, z = z0 - t * steps * run + 0.4f;
                    if (y > 0.05f) k.Box(paving, V(s * 4.15f, y / 2, z - 0.9f), V(1.1f, y, 3.15f), C(0xAEB8C2));
                }
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(paving, V(s * 3.4f, ty / 2 - 0.1f, (z0 + tz) / 2), V(0.4f, 0.5f, Mathf.Sqrt(ty * ty + steps * run * steps * run)),
                    C(0xB9C2CC), Quaternion.LookRotation(V(0, -ty, steps * run)));
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f;
                    var p = V(s * 4.1f, t * ty, z0 - t * steps * run + 0.4f);
                    k.Box(paint, p + V(0, 0.45f, 0), V(0.28f, 0.95f, 0.28f), C(0xA9B2BA));
                    k.Box(Mats.Toon("StoneLamp", null, C(0xFFE7A8), 0, 0.9f), p + V(0, 1.12f, 0), V(0.34f, 0.36f, 0.34f));
                    k.Box(paint, p + V(0, 1.36f, 0), V(0.62f, 0.12f, 0.62f), C(0x7F8A95));
                    k.Box(paint, p + V(0, 1.47f, 0), V(0.34f, 0.12f, 0.34f), C(0x7F8A95));
                }
                for (int i = 0; i < 3; i++)
                {
                    var p = V(s * (5.1f + i * 0.1f), 0, -56.4f + i * 1.7f - i * 1.7f * 2);
                    k.Tube(paint, p, p + Vector3.up * 4.2f, 0.035f, 0.035f, 6, Timber);
                    k.Quad(Mats.Toon("SignV" + (4 + i), "sign_v" + (4 + i)), p + V(-s * 0.36f, 2.9f, 0.02f), Vector3.forward,
                        Vector3.up, 0.6f, 2.3f);
                }
                for (int i = 0; i < 22; i++)
                {
                    float t = F(0, 1);
                    k.Clump(i % 3 == 0 ? bush : leaves, V(s * F(5.4f, 13), t * ty + F(0.2f, 1.6f), z0 - t * steps * run - F(-1, 1)),
                        V(1.7f, 1.3f, 1.6f), 34, 1.5f, V(s * 9, t * ty - 3, z0 - t * steps * run), g);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f;
                k.Tube(paint, V(0, t * ty, z0 - t * steps * run), V(0, t * ty + 0.95f, z0 - t * steps * run), 0.03f, 0.03f, 6, C(0xD9A33A));
            }
            k.Tube(paint, V(0, 0.95f, z0), V(0, ty + 0.95f, tz), 0.04f, 0.04f, 8, C(0xE3B04B));
            Torii(k, V(0, ty, tz - 1.2f), 5.4f, 4.4f, Vermilion);
            k.Box(paving, V(0, ty - 0.5f, tz - 8), V(22, 1, 16));
            var h = V(0, ty, tz - 10);
            k.Box(wood, h + V(0, 1.7f, 0), V(9, 3.4f, 5));
            k.Box(paint, h + V(0, 1.5f, 2.52f), V(4.4f, 2.6f, 0.1f), C(0xF1E6CF));
            for (int i = 0; i < 5; i++)
                k.Tube(paint, h + V(-4.4f + i * 2.2f, 0, 3.2f), h + V(-4.4f + i * 2.2f, 3.5f, 3.2f), 0.16f, 0.16f, 10, Vermilion);
            foreach (int s in new[] { -1, 1 })
                k.Vert4(roof, h + V(s > 0 ? 6.4f : -6.4f, 3.1f, s * 5), h + V(s > 0 ? 5 : -5, 6.6f, 0), h + V(s > 0 ? -5 : 5, 6.6f, 0),
                    h + V(s > 0 ? -6.4f : 6.4f, 3.1f, s * 5), C(0x9FC0B4), Vector2.zero, Vector2.one);
            k.Box(paint, h + V(0, 6.7f, 0), V(10.6f, 0.4f, 0.5f), Dark);
            for (int i = 0; i < 46; i++)
            {
                float x = F(-38, 38), z = tz - F(12, 34);
                k.Clump(i % 7 == 0 ? sakura : leaves, V(x, ty + F(1, 9) - Mathf.Abs(x) * 0.08f, z), V(4, 3, 3.4f), 40, 3.4f,
                    V(x, ty - 6, z), g);
            }
            k.Emit("Shrine", root);
            Solid(V(0, 2, -60.4f), V(30, 6, 0.5f));
            foreach (int s in new[] { -1, 1 }) Spawn(V(s * 10.5f, 0, -57));
        }

        void Backdrop()
        {
            var k = new Kit();
            foreach (int s in new[] { -1, 1 })
                for (float z = -56; z < 58; z += F(10, 14))
                {
                    float w = F(8, 12), h = F(9, 17), x = s * F(19, 25);
                    var c = Color.Lerp(C(0xDDE3E6), C(new[] { 0xC9B8A4, 0xA9BECB, 0xD8C7B0 }[N(3)]), 0.7f);
                    k.Box(plaster, V(x, h / 2, z), V(8, h, w), c);
                    for (float y = 5.5f; y < h - 1; y += 2.7f)
                        for (float q = -w / 2 + 1.3f; q < w / 2 - 0.8f; q += 2.3f)
                            k.Quad(Mats.Toon("Window" + N(2), "window" + N(2), null, 0, 0, 0.3f), V(x - s * 4.03f, y, z + q),
                                V(-s, 0, 0), Vector3.up, 1.3f, 1.3f);
                    k.Box(paint, V(x, h + 0.2f, z), V(8.3f, 0.4f, w + 0.3f), Color.Lerp(c, Dark, 0.3f));
                    k.Clump(leaves, V(s * 15.6f, F(4.5f, 7.5f), z), V(2, 2.2f, 4), 46, 2.4f, V(s * 16, 2, z), g);
                }
            k.Emit("Backdrop", root);
        }
    }
}
