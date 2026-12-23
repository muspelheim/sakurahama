using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Hand-held and small things, all modelled in code.
    public static class Props
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Point(string n, Transform p, Vector3 at)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = at;
            return t;
        }

        static Material Ink(string name, int hex, float rim = 0.3f) => Mats.Get(name, "Street/Character", null, C(hex), m =>
        {
            m.SetFloat("_Cutoff", 0);
            m.SetFloat("_Rim", rim);
            m.SetFloat("_OutlineWidth", 0.002f);
        });

        static Material Gold => Ink("ModGold", 0xF2B632, 0.8f);
        static Material Mint => Ink("ModMint", 0x58E0C0, 0.6f);
        static Material PinkInk => Ink("ModPink", 0xF283A8, 0.4f);

        static Weapon Start(string name, WeaponKind kind, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var w = g.AddComponent<Weapon>();
            w.kind = kind;
            w.mods = new GameObject[4];
            return w;
        }

        static GameObject Mod(Weapon w, PartKind p, Kit k, Transform on)
        {
            var g = k.Emit($"{w.kind} {p}", on, false);
            g.SetActive(false);
            w.mods[(int)p] = g;
            return g;
        }

        static void Flash(Weapon s, Vector3 at)
        {
            s.muzzle = Point("Muzzle", s.transform, at);
            var f = new Kit();
            var fm = Mats.Get("Flash", "Street/Decal", null, new Color(2.4f, 1.7f, 0.75f, 0.95f), m => m.SetFloat("_Lit", 0));
            for (int i = 0; i < 7; i++)
            {
                var r = Quaternion.Euler(0, 0, i * 51.4f);
                float l = i % 2 == 0 ? 0.24f : 0.15f;
                f.Vert4(fm, Vector3.zero, r * V(-0.035f, l * 0.4f, 0.03f), r * V(0, l, 0.02f), r * V(0.035f, l * 0.4f, 0.03f),
                    Color.white, Vector2.zero, Vector2.one);
            }
            for (int i = 0; i < 2; i++)
            {
                var r = Quaternion.Euler(0, 0, i * 90);
                f.Vert4(fm, Vector3.zero, r * V(-0.05f, 0, 0.12f), r * V(0, 0, 0.38f), r * V(0.05f, 0, 0.12f), Color.white,
                    Vector2.zero, Vector2.one);
            }
            s.flashMesh = f.Emit("Muzzle flash " + s.kind, s.muzzle, false, false).GetComponent<Renderer>();
            s.flashMesh.enabled = false;
            s.flash = s.muzzle.gameObject.AddComponent<Light>();
            s.flash.type = LightType.Point;
            s.flash.range = 6;
            s.flash.color = new Color(1, 0.75f, 0.4f);
            s.flash.enabled = false;
        }

        /// In WeaponKind order.
        public static Weapon[] Weapons(Transform parent) => new[] { Pistol(parent), Pump(parent), Rifle(parent), Swords(parent) };

        /// Origin = butt plate, +Z = muzzle.
        static Weapon Pump(Transform parent)
        {
            var s = Start("Shotgun", WeaponKind.Shotgun, parent);
            var g = s.gameObject;
            Material steel = Ink("GunSteel", 0x3A424E, 0.6f), wood = Ink("GunWood", 0xB4683A, 0.4f),
                black = Ink("GunBlack", 0x1E2229, 0.4f);
            var k = new Kit();
            k.Soft(wood, V(0, -0.028f, 0.075f), V(0.036f, 0.105f, 0.15f), 0.014f);
            k.Tube(wood, V(0, -0.022f, 0.13f), V(0, 0.0f, 0.23f), 0.03f, 0.021f, 10);
            k.Box(black, V(0, -0.028f, -0.004f), V(0.034f, 0.1f, 0.014f));
            k.Tube(wood, V(0, -0.012f, 0.22f), V(0, -0.072f, 0.175f), 0.021f, 0.018f, 10);
            k.Soft(steel, V(0, 0.004f, 0.295f), V(0.038f, 0.062f, 0.17f), 0.008f);
            k.Box(black, V(0.0195f, 0.01f, 0.305f), V(0.002f, 0.022f, 0.062f));
            k.Ring(steel, V(0, -0.036f, 0.255f), Vector3.right, 0.021f, 0.0035f, null, 12);
            k.Box(black, V(0, -0.032f, 0.255f), V(0.006f, 0.022f, 0.006f));
            k.Tube(steel, V(0, 0.02f, 0.37f), V(0, 0.02f, 0.80f), 0.0125f, 0.0125f, 12);
            k.Tube(black, V(0, 0.02f, 0.795f), V(0, 0.02f, 0.803f), 0.015f, 0.015f, 12);
            k.Tube(steel, V(0, -0.008f, 0.37f), V(0, -0.008f, 0.69f), 0.0115f, 0.0115f, 10);
            k.Ring(steel, V(0, 0.006f, 0.675f), Vector3.forward, 0.022f, 0.004f, null, 12);
            k.Ball(steel, V(0, 0.038f, 0.785f), V(0.004f, 0.004f, 0.004f), null, 6, 4);
            for (int i = 0; i < 4; i++)
            {
                k.Tube(Ink("ShellRed", 0xD8372B), V(-0.026f, 0.004f, 0.245f + i * 0.026f), V(-0.026f, 0.036f, 0.245f + i * 0.026f),
                    0.009f, 0.009f, 8);
                k.Tube(Ink("ShellBrass", 0xE0B050), V(-0.026f, -0.008f, 0.245f + i * 0.026f),
                    V(-0.026f, 0.005f, 0.245f + i * 0.026f), 0.0095f, 0.0095f, 8);
            }
            k.Emit("Gun body", g.transform, false);
            var pump = Point("Pump", g.transform, V(0, -0.008f, 0.46f));
            var q = new Kit();
            q.Tube(wood, V(0, 0, -0.065f), V(0, 0, 0.065f), 0.023f, 0.023f, 12);
            for (int i = 0; i < 6; i++)
                q.Tube(wood, V(0, 0, -0.052f + i * 0.02f), V(0, 0, -0.042f + i * 0.02f), 0.0255f, 0.0255f, 12);
            q.Emit("Gun pump", pump, false);
            s.slide = pump;
            s.gripL = Point("GripL", pump, V(0, -0.024f, -0.01f));
            s.gripR = Point("GripR", g.transform, V(0, -0.042f, 0.198f));
            s.port = s.loadAt = Point("Port", g.transform, V(0.022f, 0.01f, 0.305f));
            Flash(s, V(0, 0.02f, 0.81f));
            var a = new Kit();
            a.Tube(steel, V(0, 0.02f, 0.74f), V(0, 0.02f, 0.835f), 0.021f, 0.021f, 12);
            for (int i = 0; i < 4; i++)
                a.Tube(Gold, V(0, 0.02f, 0.755f + i * 0.02f), V(0, 0.02f, 0.763f + i * 0.02f), 0.0225f, 0.0225f, 12);
            Mod(s, PartKind.Power, a, g.transform);
            a = new Kit();
            foreach (float z in new[] { -0.068f, 0.062f }) a.Tube(Gold, V(0, 0, z), V(0, 0, z + 0.007f), 0.0275f, 0.0275f, 12);
            Mod(s, PartKind.Speed, a, pump);
            a = new Kit();
            a.Tube(steel, V(0, -0.008f, 0.69f), V(0, -0.008f, 0.775f), 0.0125f, 0.0125f, 10);
            a.Tube(Mint, V(0, -0.008f, 0.775f), V(0, -0.008f, 0.785f), 0.0145f, 0.0145f, 10);
            Mod(s, PartKind.Size, a, g.transform);
            a = new Kit();
            a.Soft(black, V(0, 0.048f, 0.30f), V(0.026f, 0.022f, 0.05f), 0.005f);
            a.Tube(PinkInk, V(0, 0.050f, 0.322f), V(0, 0.050f, 0.328f), 0.009f, 0.009f, 10);
            a.Soft(PinkInk, V(0, -0.028f, 0.03f), V(0.039f, 0.109f, 0.03f), 0.01f);
            Mod(s, PartKind.Control, a, g.transform);
            return s;
        }

        /// Origin = top of the grip, +Z = muzzle.
        static Weapon Pistol(Transform parent)
        {
            var s = Start("Pistol", WeaponKind.Pistol, parent);
            var g = s.transform;
            Material steel = Ink("GunSteel", 0x3A424E, 0.6f), pale = Ink("GunPale", 0xDDE3EA, 0.6f),
                black = Ink("GunBlack", 0x1E2229, 0.4f);
            var tilt = Quaternion.Euler(14, 0, 0);
            var k = new Kit();
            k.Soft(black, V(0, 0.018f, 0.055f), V(0.022f, 0.022f, 0.155f), 0.005f);
            k.M = Matrix4x4.TRS(V(0, 0.012f, 0.0f), tilt, Vector3.one);
            k.Soft(black, V(0, -0.045f, 0), V(0.027f, 0.10f, 0.042f), 0.009f);
            k.Soft(PinkInk, V(0, -0.045f, -0.001f), V(0.0295f, 0.055f, 0.030f), 0.006f);
            k.M = Matrix4x4.identity;
            k.Ring(black, V(0, -0.006f, 0.045f), Vector3.right, 0.017f, 0.003f, null, 12);
            k.Box(steel, V(0, -0.004f, 0.041f), V(0.005f, 0.018f, 0.005f));
            k.Emit("Pistol body", g, false);
            var slide = Point("Slide", g, V(0, 0.040f, 0.055f));
            var q = new Kit();
            q.Soft(pale, Vector3.zero, V(0.025f, 0.026f, 0.172f), 0.005f);
            for (int i = 0; i < 5; i++) q.Box(steel, V(0, 0, -0.074f + i * 0.007f), V(0.0262f, 0.018f, 0.003f));
            q.Box(black, V(0.0122f, 0.003f, 0.012f), V(0.002f, 0.012f, 0.032f));
            q.Tube(black, V(0, 0, 0.084f), V(0, 0, 0.090f), 0.0065f, 0.0065f, 10);
            q.Box(black, V(0, 0.016f, 0.076f), V(0.004f, 0.007f, 0.008f));
            q.Box(black, V(0, 0.016f, -0.078f), V(0.016f, 0.007f, 0.006f));
            q.Emit("Pistol slide", slide, false);
            var mag = Point("Magazine", g, V(0, 0.012f, 0));
            mag.localRotation = tilt;
            q = new Kit();
            q.Box(steel, V(0, -0.055f, 0), V(0.017f, 0.09f, 0.030f));
            q.Soft(steel, V(0, -0.099f, 0.001f), V(0.028f, 0.010f, 0.044f), 0.004f);
            q.Emit("Pistol magazine", mag, false);
            s.slide = slide;
            s.mag = mag;
            s.loadAt = Point("Well", g, V(0, -0.095f, -0.022f));
            s.port = Point("Port", g, V(0.015f, 0.048f, 0.065f));
            s.gripR = Point("GripR", g, V(0, -0.030f, -0.004f));
            s.gripL = Point("GripL", g, V(-0.012f, -0.040f, 0.012f));
            Flash(s, V(0, 0.040f, 0.148f));
            var a = new Kit();
            a.Soft(steel, V(0, 0.038f, 0.158f), V(0.027f, 0.030f, 0.038f), 0.005f);
            a.Box(Gold, V(0, 0.0545f, 0.158f), V(0.014f, 0.003f, 0.026f));
            Mod(s, PartKind.Power, a, g);
            a = new Kit();
            foreach (int i in new[] { -1, 1 }) a.Box(Gold, V(i * 0.0129f, -0.001f, 0.045f), V(0.002f, 0.006f, 0.07f));
            a.Box(Gold, V(0, 0.0135f, 0), V(0.006f, 0.002f, 0.11f));
            Mod(s, PartKind.Speed, a, slide);
            a = new Kit();
            a.Soft(steel, V(0, -0.118f, 0.001f), V(0.026f, 0.034f, 0.040f), 0.005f);
            a.Soft(Mint, V(0, -0.138f, 0.001f), V(0.030f, 0.010f, 0.046f), 0.004f);
            Mod(s, PartKind.Size, a, mag);
            a = new Kit();
            a.Soft(black, V(0, -0.002f, 0.098f), V(0.022f, 0.020f, 0.045f), 0.004f);
            a.Tube(PinkInk, V(0, -0.002f, 0.12f), V(0, -0.002f, 0.125f), 0.006f, 0.006f, 8);
            Mod(s, PartKind.Control, a, g);
            return s;
        }

        /// Origin = butt plate, +Z = muzzle.
        static Weapon Rifle(Transform parent)
        {
            var s = Start("Rifle", WeaponKind.Rifle, parent);
            var g = s.transform;
            Material steel = Ink("GunSteel", 0x3A424E, 0.6f), pale = Ink("GunPale", 0xDDE3EA, 0.6f),
                black = Ink("GunBlack", 0x1E2229, 0.4f);
            var k = new Kit();
            k.Soft(pale, V(0, -0.022f, 0.055f), V(0.032f, 0.105f, 0.11f), 0.010f);
            k.Box(black, V(0, -0.022f, -0.004f), V(0.030f, 0.1f, 0.012f));
            k.Tube(black, V(0, 0.006f, 0.09f), V(0, 0.006f, 0.20f), 0.015f, 0.015f, 10);
            k.Soft(steel, V(0, 0.004f, 0.285f), V(0.036f, 0.062f, 0.19f), 0.008f);
            k.Soft(pale, V(0, -0.016f, 0.285f), V(0.039f, 0.026f, 0.165f), 0.006f);
            k.Box(black, V(0.0185f, 0.014f, 0.295f), V(0.002f, 0.018f, 0.055f));
            k.Tube(black, V(0, -0.02f, 0.222f), V(0, -0.088f, 0.190f), 0.019f, 0.017f, 10);
            k.Ring(black, V(0, -0.038f, 0.262f), Vector3.right, 0.018f, 0.003f, null, 12);
            k.Box(black, V(0, -0.034f, 0.262f), V(0.006f, 0.020f, 0.006f));
            k.Box(black, V(0, 0.040f, 0.36f), V(0.016f, 0.009f, 0.33f));
            for (int i = 0; i < 12; i++) k.Box(steel, V(0, 0.046f, 0.215f + i * 0.026f), V(0.017f, 0.004f, 0.012f));
            k.Soft(pale, V(0, 0.004f, 0.465f), V(0.040f, 0.050f, 0.175f), 0.009f);
            for (int i = 0; i < 4; i++) k.Box(black, V(0, 0.006f, 0.405f + i * 0.04f), V(0.0415f, 0.012f, 0.022f));
            k.Box(PinkInk, V(0, -0.0215f, 0.465f), V(0.034f, 0.003f, 0.15f));
            k.Tube(steel, V(0, 0.006f, 0.55f), V(0, 0.006f, 0.705f), 0.010f, 0.010f, 12);
            k.Tube(black, V(0, 0.006f, 0.70f), V(0, 0.006f, 0.745f), 0.0145f, 0.0145f, 10);
            k.Box(black, V(0, 0.038f, 0.60f), V(0.006f, 0.040f, 0.010f));
            k.Tube(black, V(-0.012f, -0.012f, 0.14f), V(-0.030f, -0.060f, 0.13f), 0.0015f, 0.0015f, 5);
            k.Ball(PinkInk, V(-0.031f, -0.069f, 0.13f), Vector3.one * 0.011f, null, 10, 8);
            k.Emit("Rifle body", g, false);   // a small charm
            var bolt = Point("Bolt", g, V(0.021f, 0.014f, 0.315f));
            var q = new Kit();
            q.Tube(steel, Vector3.zero, V(0.014f, 0.002f, 0), 0.005f, 0.006f, 8);
            q.Emit("Rifle bolt", bolt, false);
            var mag = Point("Magazine", g, V(0, -0.022f, 0.325f));
            q = new Kit();
            for (int i = 0; i < 4; i++)
                q.Box(i % 2 == 0 ? black : steel, V(0, -0.018f - i * 0.026f, 0.003f * i * i), V(0.022f, 0.030f, 0.050f), null,
                    Quaternion.Euler(-6 * i, 0, 0));
            q.Emit("Rifle magazine", mag, false);
            s.slide = bolt;
            s.mag = mag;
            s.loadAt = Point("Well", g, V(0, -0.10f, 0.335f));
            s.port = Point("Port", g, V(0.022f, 0.014f, 0.295f));
            s.gripR = Point("GripR", g, V(0, -0.052f, 0.205f));
            s.gripL = Point("GripL", g, V(0, -0.022f, 0.455f));
            Flash(s, V(0, 0.006f, 0.75f));
            var a = new Kit();
            a.Tube(steel, V(0, 0.006f, 0.66f), V(0, 0.006f, 0.80f), 0.020f, 0.020f, 12);
            a.Tube(Gold, V(0, 0.006f, 0.79f), V(0, 0.006f, 0.80f), 0.0215f, 0.0215f, 12);
            a.Tube(Gold, V(0, 0.006f, 0.66f), V(0, 0.006f, 0.668f), 0.0215f, 0.0215f, 12);
            Mod(s, PartKind.Power, a, g);
            a = new Kit();
            a.Tube(Gold, V(0.002f, 0, 0), V(0.024f, 0.003f, 0), 0.0072f, 0.0085f, 10);
            Mod(s, PartKind.Speed, a, bolt);
            a = new Kit();
            a.Tube(steel, V(-0.026f, -0.128f, 0.032f), V(0.026f, -0.128f, 0.032f), 0.046f, 0.046f, 18);
            a.Tube(Mint, V(-0.0275f, -0.128f, 0.032f), V(0.0275f, -0.128f, 0.032f), 0.020f, 0.020f, 12);
            Mod(s, PartKind.Size, a, mag);
            a = new Kit();
            a.Soft(black, V(0, 0.070f, 0.29f), V(0.030f, 0.040f, 0.050f), 0.007f);
            a.Tube(PinkInk, V(0, 0.072f, 0.312f), V(0, 0.072f, 0.318f), 0.012f, 0.012f, 12);
            a.Tube(black, V(0, -0.02f, 0.53f), V(0, -0.066f, 0.526f), 0.012f, 0.011f, 8);
            Mod(s, PartKind.Control, a, g);
            return s;
        }

        /// Diamond section, gently curved. +Z = tip, +Y = back of the blade.
        internal static void Edge(Kit k, Material flat, Material edge, float from, float len, float w, float curve)
        {
            const int n = 14;
            Vector3 At(float t, float y, float x)
            {
                float taper = t > 0.88f ? 1 - (t - 0.88f) / 0.12f : 1;
                return V(x * Mathf.Lerp(1, 0.75f, t) * Mathf.Max(0.05f, taper),
                    y > 0 ? w * 0.5f + curve * t * t : -w * 0.5f * (2 * taper - 1) + curve * t * t, from + len * t);
            }
            Vector3 Mid(float t, float x, float up)
            {
                Vector3 a = At(t, 1, 0), b = At(t, -1, 0), m = Vector3.Lerp(b, a, up);
                return m + V(At(t, 1, x).x, 0, 0);
            }
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1f) / n;
                foreach (float s in new[] { -0.0034f, 0.0034f })
                {
                    void F(Material m, Vector3 p, Vector3 q, Vector3 r, Vector3 u)
                    {
                        if (s > 0)
                            k.Vert4(m, p, q, r, u, Color.white, Vector2.zero, Vector2.one);
                        else k.Vert4(m, u, r, q, p, Color.white, Vector2.zero, Vector2.one);
                    }
                    F(flat, Mid(a, s, 0.42f), At(a, 1, 0), At(b, 1, 0), Mid(b, s, 0.42f));
                    F(edge, At(a, -1, 0), Mid(a, s, 0.42f), Mid(b, s, 0.42f), At(b, -1, 0));
                }
            }
        }

        static Transform Sword(Weapon s, bool right)
        {
            Material steel = Mats.Toon("BladeSteel", null, C(0xC9D4DE), 0, 0.12f, 0.9f, true),
                bright = Mats.Toon("BladeEdge", null, C(0xFFFFFF), 0, 0.45f, 0.9f, true),
                wrap = Ink(right ? "WrapRed" : "WrapBlue", right ? 0xC2304A : 0x2F5D9A), dark = Ink("GunBlack", 0x1E2229, 0.4f),
                gold = Ink("Tsuba", 0xC9973B, 0.7f);
            var t = Point(right ? "Sword R" : "Sword L", s.transform, Vector3.zero);
            var k = new Kit();
            k.Tube(dark, V(0, 0, -0.085f), V(0, 0, 0.055f), 0.0125f, 0.0135f, 10);
            for (int i = 0; i < 7; i++)
                k.Tube(wrap, V(0, 0, -0.078f + i * 0.019f), V(0, 0, -0.066f + i * 0.019f), 0.0145f, 0.0145f, 10);
            k.Tube(gold, V(0, 0, -0.095f), V(0, 0, -0.083f), 0.0145f, 0.0145f, 10);
            k.Tube(gold, V(0, 0, 0.056f), V(0, 0, 0.063f), 0.034f, 0.034f, 16);
            k.Emit("Hilt " + (right ? "R" : "L"), t, false);
            var b = new Kit();
            Edge(b, steel, bright, 0, 0.60f, 0.026f, 0.030f);
            var blade = b.Emit("Blade " + (right ? "R" : "L"), t, false);
            blade.name = "Steel";
            blade.transform.localPosition = V(0, 0, 0.063f);
            return t;
        }

        static Weapon Swords(Transform parent)
        {
            var s = Start("Swords", WeaponKind.Swords, parent);
            s.bladeR = Sword(s, true);
            s.bladeL = Sword(s, false);
            var group = new GameObject[4];
            // Two swords, so a fitted part shows on both: the first carries the mod, the second mirrors it.
            for (int h = 0; h < 2; h++)
            {
                var t = h == 0 ? s.bladeR : s.bladeL;
                var steel = t.Find("Steel");
                string n = h == 0 ? " R" : " L";
                var glow = Mats.Toon("ModEdge", null, C(0xFF4B5C), 0, 1.4f, 0, true);
                void Add(PartKind p, Kit k, Transform on)
                {
                    var g = k.Emit($"Swords {p}{n}", on, false);
                    g.SetActive(false);
                    if (h == 0)
                        s.mods[(int)p] = g;
                    else s.mods[(int)p].AddComponent<Twin>().other = g;
                }
                var a = new Kit();
                const int m = 12;
                for (int i = 0; i < m; i++)
                {
                    float u = i / (float)m * 0.9f, v = (i + 1f) / m * 0.9f;
                    a.Tube(glow, V(0, -0.013f + 0.030f * u * u, 0.60f * u), V(0, -0.013f + 0.030f * v * v, 0.60f * v), 0.0028f, 0.0028f, 5);
                }
                Add(PartKind.Power, a, steel);
                a = new Kit();
                a.Ring(Gold, V(0, 0, 0.0595f), Vector3.forward, 0.037f, 0.004f, null, 18);
                a.Ring(Gold, V(0, 0, 0.0595f), Vector3.forward, 0.022f, 0.003f, null, 14);
                Add(PartKind.Speed, a, t);
                a = new Kit();
                a.Tube(Mint, V(0, 0, 0.064f), V(0, 0.001f, 0.088f), 0.012f, 0.010f, 8);
                Add(PartKind.Size, a, t);
                a = new Kit();
                Vector3 p0 = V(0, 0, -0.095f);
                for (int i = 0; i < 4; i++)
                {
                    var p1 = p0 + V(0.006f * (i % 2 == 0 ? 1 : -1), -0.024f, -0.012f);
                    a.Tube(PinkInk, p0, p1, 0.0035f, 0.0035f, 6);
                    p0 = p1;
                }
                a.Ball(PinkInk, p0, V(0.008f, 0.016f, 0.008f), null, 8, 6);
                Add(PartKind.Control, a, t);
            }
            return s;
        }

        /// The tanto and its sheath. The sheath lies across the small of her back, the hilt to her left.
        public static void Tanto(Melee m, Transform hips, Vector3 at)
        {
            Material lacquer = Ink("SheathRed", 0xA8243A, 0.8f), dark = Ink("GunBlack", 0x1E2229, 0.4f),
                gold = Ink("Tsuba", 0xC9973B, 0.7f), wrap = Ink("WrapMint", 0x2E8C80);
            m.sheath = Point("Sheath", hips, Vector3.zero);
            m.sheath.position = at;
            m.sheath.rotation = Quaternion.LookRotation(V(1, -0.22f, 0), Vector3.up);
            var k = new Kit();
            k.Tube(lacquer, V(0, 0, 0.040f), V(0, 0.004f, 0.255f), 0.0135f, 0.0115f, 12);
            k.Tube(gold, V(0, 0, 0.036f), V(0, 0, 0.046f), 0.0155f, 0.0155f, 12);
            k.Tube(gold, V(0, 0.004f, 0.25f), V(0, 0.004f, 0.262f), 0.013f, 0.012f, 12);
            foreach (float z in new[] { 0.09f, 0.105f }) k.Ring(wrap, V(0, 0, z), Vector3.forward, 0.0145f, 0.0035f, null, 10);
            k.Emit("Tanto sheath", m.sheath, false);
            m.tanto = Point("Tanto", m.sheath, Vector3.zero);
            k = new Kit();
            k.Tube(dark, V(0, 0, -0.065f), V(0, 0, 0.026f), 0.0115f, 0.0125f, 10);
            for (int i = 0; i < 5; i++)
                k.Tube(wrap, V(0, 0, -0.058f + i * 0.017f), V(0, 0, -0.047f + i * 0.017f), 0.0135f, 0.0135f, 10);
            k.Tube(gold, V(0, 0, -0.073f), V(0, 0, -0.063f), 0.0135f, 0.0135f, 10);
            k.Tube(gold, V(0, 0, 0.027f), V(0, 0, 0.033f), 0.020f, 0.020f, 12);
            Edge(k, Mats.Toon("BladeSteel", null, C(0xC9D4DE), 0, 0.12f, 0.9f, true),
                Mats.Toon("BladeEdge", null, C(0xFFFFFF), 0, 0.45f, 0.9f, true), 0.034f, 0.20f, 0.021f, 0.004f);
            k.Emit("Tanto blade", m.tanto, false);
        }

        /// Where the other weapons hang: long guns on both sides of the backpack, swords crossed behind it, the pistol on her right hip.
        public static void Holsters(Weapon[] ws, Transform pack, Transform hips, float hipSide)
        {
            var bone = pack.parent;
            Vector3 c = pack.position;
            Material leather = Ink("Leather", 0x5A3B2A, 0.35f), dark = Ink("GunBlack", 0x1E2229, 0.4f), gold = Ink("Tsuba", 0xC9973B, 0.7f);
            Transform P(string n, Transform on, Vector3 at, Vector3 forward, Vector3 up)
            {
                var t = Point(n, on, Vector3.zero);
                t.position = at;
                t.rotation = Quaternion.LookRotation(forward, up);
                return t;
            }
            ws[1].holster = P("Holster shotgun", bone, c + V(0.140f, 0.105f, -0.080f), V(0.09f, -1, -0.03f), V(0.25f, 0, 1));
            ws[2].holster = P("Holster rifle", bone, c + V(-0.140f, 0.105f, -0.080f), V(-0.09f, -1, -0.03f), V(-0.25f, 0, 1));
            for (int s = -1; s <= 1; s += 2)
            {
                var h = P(s > 0 ? "Scabbard R" : "Scabbard L", bone, c + V(s * 0.185f, 0.110f, s > 0 ? -0.208f : -0.178f),
                    V(-s * 0.86f, -1, 0), V(s, -0.86f, 0));
                var lacquer = Ink(s > 0 ? "ScabbardRed" : "ScabbardBlue", s > 0 ? 0x7E1A2C : 0x1E3B66, 0.85f);
                var k = new Kit();
                const int n = 9;
                Vector3 At(float t) => V(0, 0.030f * t * t, 0.068f + 0.61f * t);
                for (int i = 0; i < n; i++)
                    k.Tube(lacquer, At(i / (float)n), At((i + 1f) / n), 0.0185f - 0.004f * i / n, 0.0185f - 0.004f * (i + 1) / n, 10);
                k.Tube(gold, At(0), At(0.035f), 0.0205f, 0.0205f, 12);
                k.Tube(gold, At(0.965f), At(1.01f), 0.0165f, 0.015f, 12);
                k.Ring(dark, At(0.2f), Vector3.forward, 0.0205f, 0.005f, null, 12);
                k.Ring(dark, At(0.24f), Vector3.forward, 0.0205f, 0.005f, null, 12);
                k.Emit("Scabbard " + (s > 0 ? "R" : "L"), h, false);
                if (s > 0)
                    ws[3].holster = h;
                else ws[3].holsterL = h;
            }
            ws[0].holster = P("Holster pistol", hips, V(hips.position.x + hipSide + 0.020f, hips.position.y - 0.035f,
                hips.position.z + 0.01f), V(0.30f, -1, 0), V(0, 0, 1));
            {
                var k = new Kit();
                k.Soft(leather, V(0, 0.030f, 0.075f), V(0.036f, 0.050f, 0.125f), 0.010f);
                k.Box(gold, V(0.019f, 0.030f, 0.035f), V(0.003f, 0.018f, 0.010f));
                k.Emit("Pistol holster", ws[0].holster, false);
            }
        }

        /// A part lying in the street, in PartKind order.
        public static Loot Part(PartKind p)
        {
            var g = new GameObject("Part " + p);
            var l = g.AddComponent<Loot>();
            l.part = p;
            l.body = Point("Body", g.transform, Vector3.zero);
            Material steel = Ink("GunSteel", 0x3A424E, 0.6f), black = Ink("GunBlack", 0x1E2229, 0.4f);
            var c = Garage.Tints[(int)p];
            var ink = Mats.Toon("Part" + p, null, c, 0, 0.35f, 0.6f);
            var k = new Kit();
            switch (p)
            {
                case PartKind.Power:
                    k.Tube(steel, V(0, -0.15f, 0), V(0, 0.15f, 0), 0.035f, 0.035f, 14);
                    k.Tube(ink, V(0, 0.07f, 0), V(0, 0.17f, 0), 0.055f, 0.055f, 14);
                    for (int i = 0; i < 3; i++)
                        k.Tube(black, V(0, 0.085f + i * 0.028f, 0), V(0, 0.095f + i * 0.028f, 0), 0.057f, 0.057f, 14);
                    break;
                case PartKind.Speed:
                    {
                        Vector3 q = V(0.06f, -0.14f, 0);
                        for (int i = 1; i <= 54; i++)
                        {
                            float a = i * 0.62f;
                            var r = V(Mathf.Cos(a) * 0.06f, -0.14f + i * 0.0052f, Mathf.Sin(a) * 0.06f);
                            k.Tube(ink, q, r, 0.012f, 0.012f, 6, null, false);
                            q = r;
                        }
                        k.Tube(steel, V(0, -0.16f, 0), V(0, 0.16f, 0), 0.016f, 0.016f, 8);
                        break;
                    }
                case PartKind.Size:
                    for (int i = 0; i < 4; i++)
                        k.Soft(i % 2 == 0 ? ink : steel, V(0.004f * i * i, 0.10f - i * 0.065f, 0), V(0.11f, 0.075f, 0.05f), 0.010f, null,
                            3);
                    k.Tube(Ink("ShellBrass", 0xE0B050), V(-0.03f, 0.15f, 0), V(0.035f, 0.15f, 0), 0.014f, 0.006f, 8);
                    break;
                default:
                    k.M = Matrix4x4.Rotate(Quaternion.Euler(0, 0, -14));
                    k.Soft(ink, V(0, 0, 0), V(0.085f, 0.24f, 0.06f), 0.022f);
                    for (int i = 0; i < 4; i++) k.Soft(black, V(0, -0.07f + i * 0.045f, 0), V(0.092f, 0.014f, 0.066f), 0.005f, null, 3);
                    k.Soft(steel, V(0.01f, 0.13f, 0), V(0.13f, 0.03f, 0.05f), 0.008f);
                    break;
            }
            k.Emit("Part mesh " + p, l.body, false);
            var ring = c;
            ring.a = 0.95f;
            DashedRing("PartRing" + p, 0.42f, 0.04f, ring, g.transform);
            return l;
        }

        /// Raw meat, bone and eyes for Gore, plus the meat and bone that close a cut.
        public static Mesh[] Chunks(Material m)
        {
            var meshes = new Mesh[4];
            var g = new System.Random(4);
            float F(float a, float b) => a + (float)g.NextDouble() * (b - a);
            Color red = C(0xA5121F), deep = C(0x6E0A16), fat = C(0xE9A79A), bone = C(0xF3E6C8);
            for (int i = 0; i < 2; i++)
            {
                var k = new Kit();
                k.Ball(m, Vector3.zero, V(0.5f, 0.38f, 0.44f), red, 10, 7);
                for (int j = 0; j < 5; j++)
                    k.Ball(m, V(F(-0.35f, 0.35f), F(-0.25f, 0.25f), F(-0.3f, 0.3f)), V(F(0.16f, 0.3f), F(0.14f, 0.24f), F(0.16f, 0.3f)),
                        j == 0 ? fat : j % 2 == 0 ? red : deep, 8, 6);
                if (i == 1) k.Tube(m, V(-0.55f, 0.1f, 0), V(0.35f, 0, 0), 0.09f, 0.11f, 7, bone);
                meshes[i] = k.ToMesh("Meat " + i, out _);
            }
            var b = new Kit();
            b.Tube(m, V(-0.6f, 0, 0), V(0.5f, 0.05f, 0), 0.10f, 0.08f, 8, bone);
            foreach (int s in new[] { -1, 1 }) b.Ball(m, V(-0.64f, 0, s * 0.09f), Vector3.one * 0.15f, bone, 8, 6);
            b.Ball(m, V(0.52f, 0.05f, 0), V(0.12f, 0.1f, 0.1f), red, 8, 6);
            meshes[2] = b.ToMesh("Bone", out _);
            var e = new Kit();
            e.Ball(m, Vector3.zero, Vector3.one * 0.5f, C(0xFBF6EC), 14, 10);
            e.Ball(m, V(0, 0, 0.30f), V(0.27f, 0.27f, 0.235f), C(0x8FB04A), 12, 8);
            e.Ball(m, V(0, 0, 0.42f), V(0.13f, 0.13f, 0.13f), C(0x111111), 10, 6);
            e.Tube(m, V(0, 0, -0.45f), V(0.1f, -0.15f, -1.0f), 0.12f, 0.05f, 7, red);
            meshes[3] = e.ToMesh("Eye", out _);
            return meshes;
        }

        /// Radius 1, facing +Y.
        public static GameObject Stump(Material m)
        {
            Color red = C(0xA5121F), deep = C(0x6E0A16), bone = C(0xF3E6C8), fat = C(0xE58F86);
            var k = new Kit();
            k.Ball(m, Vector3.zero, V(1, 0.42f, 1), deep, 16, 8);
            k.Ball(m, V(0, 0.10f, 0), V(0.80f, 0.40f, 0.80f), red, 14, 8);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f;
                k.Ball(m, V(Mathf.Cos(a) * 0.55f, 0.36f, Mathf.Sin(a) * 0.55f), V(0.17f, 0.15f, 0.17f), i % 3 == 0 ? fat : red, 7, 5);
            }
            k.Tube(m, V(0, 0.2f, 0), V(0, 0.85f, 0), 0.26f, 0.24f, 10, bone);
            k.Tube(m, V(0, 0.852f, 0), V(0, 0.862f, 0), 0.13f, 0.13f, 8, deep);
            return k.Emit("Stump", null, false);
        }

        public static GameObject Case(Transform root)
        {
            var k = new Kit();
            k.Tube(Mats.PaintGloss, V(0, 0, -0.011f), V(0, 0, 0.011f), 0.0048f, 0.0044f, 8, C(0xE6B450));
            var g = k.Emit("Case", root, false);
            g.layer = Layers.Debris;
            var c = g.AddComponent<CapsuleCollider>();
            c.direction = 2;
            c.radius = 0.005f;
            c.height = 0.022f;
            var r = g.AddComponent<Rigidbody>();
            r.mass = 0.02f;
            r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return g;
        }

        /// Origin = between the shoulder blades, -Z = away from the back.
        public static Transform Backpack(Transform bone, float half)
        {
            Material main = Ink("PackMain", 0x2F5D73), trim = Ink("PackTrim", 0xEE8A3C), dark = Ink("PackStrap", 0x263746),
                roll = Ink("PackRoll", 0xF1E4C8);
            var k = new Kit();
            float w = half * 1.9f;
            k.Soft(main, V(0, -0.055f, -0.075f), V(w, 0.31f, 0.13f), 0.05f);
            k.Soft(main, V(0, 0.075f, -0.078f), V(w * 1.03f, 0.09f, 0.145f), 0.04f);
            k.Soft(trim, V(0, -0.115f, -0.155f), V(w * 0.72f, 0.13f, 0.055f), 0.025f);
            k.Box(dark, V(0, -0.065f, -0.184f), V(w * 0.5f, 0.008f, 0.004f));
            k.Box(trim, V(0, 0.032f, -0.148f), V(w * 1.0f, 0.012f, 0.012f));
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(dark, V(s * w * 0.3f, 0.02f, -0.150f), V(0.018f, 0.15f, 0.008f));
                k.Box(trim, V(s * w * 0.3f, -0.035f, -0.155f), V(0.024f, 0.02f, 0.008f));
                k.Soft(main, V(s * w * 0.56f, -0.11f, -0.07f), V(0.05f, 0.13f, 0.085f), 0.022f);
            }
            k.Tube(roll, V(-w * 0.6f, -0.235f, -0.08f), V(w * 0.6f, -0.235f, -0.08f), 0.045f, 0.045f, 14);
            foreach (int s in new[] { -1, 1 })
                k.Ring(dark, V(s * w * 0.33f, -0.235f, -0.08f), Vector3.right, 0.046f, 0.006f, null, 14);
            k.Ring(dark, V(0, 0.128f, -0.06f), Vector3.right, 0.02f, 0.005f, null, 10);
            foreach (int s in new[] { -1, 1 })
            {
                var pts = new[]
                {
                    V(s * half * 0.60f, 0.075f, -0.03f),
                    V(s * half * 0.62f, 0.098f, 0.025f),
                    V(s * half * 0.64f, 0.085f, 0.085f),
                    V(s * half * 0.66f, 0.02f, 0.125f),
                    V(s * half * 0.72f, -0.07f, 0.115f),
                    V(s * half * 0.80f, -0.13f, 0.045f),
                    V(s * half * 0.72f, -0.15f, -0.03f)
                };
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    k.Tube(dark, pts[i], pts[i + 1], 0.0085f, 0.0085f, 8);
                    k.Ball(dark, pts[i], Vector3.one * 0.0085f, null, 8, 6);
                }
            }
            return k.Emit("Backpack", bone, false).transform;
        }

        public static GameObject Helmet(Transform head, float r)
        {
            var y = Ink("HelmetYellow", 0xF3C22C);
            var k = new Kit();
            k.Ball(y, V(0, 0, 0), V(r, r * 0.86f, r * 1.1f), null, 20, 14);
            k.Tube(y, V(0, -0.012f, 0.012f), V(0, 0.004f, 0.012f), r * 1.16f, r * 1.1f, 24);
            k.Soft(y, V(0, -0.006f, r * 1.12f), V(r * 1.3f, 0.012f, r * 0.55f), 0.006f);
            k.Soft(y, V(0, r * 0.8f, 0), V(r * 0.3f, r * 0.2f, r * 1.7f), 0.012f);
            return k.Emit("Helmet", head, false);
        }

        public static GameObject DashedRing(string name, float R, float width, Color c, Transform parent)
        {
            var m = Mats.Get(name, "Street/Decal", null, c, x => x.SetFloat("_Lit", 0));
            var k = new Kit();
            const int dashes = 14;
            for (int i = 0; i < dashes; i++)
                for (int j = 0; j < 4; j++)
                {
                    float a = (i + j * 0.15f) / dashes * Mathf.PI * 2, b = (i + (j + 1) * 0.15f) / dashes * Mathf.PI * 2;
                    Vector3 P(float t, float r) => V(Mathf.Sin(t) * r, 0.02f, Mathf.Cos(t) * r);
                    k.Vert4(m, P(a, R - width), P(a, R), P(b, R), P(b, R - width), Color.white, Vector2.zero, Vector2.one, Vector3.up);
                }
            return k.Emit(name, parent, false, false);
        }

        public static Pickup MedKit(Transform root)
        {
            var g = new GameObject("Med kit");
            g.transform.SetParent(root, false);
            var p = g.AddComponent<Pickup>();
            p.body = Point("Body", g.transform, Vector3.zero);
            Material w = Ink("KitWhite", 0xF7F6F0), gr = Ink("KitGreen", 0x2E9E6B), d = Ink("KitDark", 0x2B3440);
            var k = new Kit();
            k.Soft(w, V(0, 0.17f, 0), V(0.46f, 0.32f, 0.2f), 0.045f);
            k.Box(gr, V(0, 0.17f, 0), V(0.468f, 0.05f, 0.208f));
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(gr, V(0, 0.175f, s * 0.102f), V(0.055f, 0.17f, 0.012f));
                k.Box(gr, V(0, 0.175f, s * 0.102f), V(0.17f, 0.055f, 0.012f));
            }
            k.Ring(d, V(0, 0.335f, 0), Vector3.forward, 0.055f, 0.01f, null, 14);
            k.Emit("Kit", p.body, false);
            DashedRing("KitRing", 0.85f, 0.055f, new Color(0.35f, 1, 0.78f, 0.95f), g.transform);
            return p;
        }

        public static GameObject Sparrow(Transform root)
        {
            var g = new GameObject("Sparrow");
            g.transform.SetParent(root, false);
            var m = Mats.Paint;
            var k = new Kit();
            Color br = C(0x8A5B3C), dk = C(0x4A3228), cr = C(0xEFE3CF);
            k.Ball(m, V(0, 0.062f, 0), V(0.034f, 0.034f, 0.052f), br, 10, 8);
            k.Ball(m, V(0, 0.054f, 0.012f), V(0.031f, 0.029f, 0.044f), cr, 10, 8);
            k.Ball(m, V(0, 0.105f, 0.04f), V(0.026f, 0.025f, 0.027f), br, 10, 8);
            k.Ball(m, V(0, 0.098f, 0.046f), V(0.0245f, 0.02f, 0.025f), cr, 10, 6);
            k.Tube(m, V(0, 0.103f, 0.062f), V(0, 0.1f, 0.082f), 0.007f, 0.001f, 6, dk);
            k.Box(m, V(0, 0.068f, -0.068f), V(0.026f, 0.006f, 0.06f), dk);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(m, V(s * 0.012f, 0.035f, 0), V(s * 0.012f, 0, 0.004f), 0.003f, 0.003f, 4, C(0xC98A5A));
                k.Ball(m, V(s * 0.021f, 0.108f, 0.052f), Vector3.one * 0.0045f, Color.black, 6, 4);
            }
            k.Emit("Sparrow body", g.transform, false);
            foreach (int s in new[] { -1, 1 })
            {
                var w = Point(s < 0 ? "WingL" : "WingR", g.transform, V(s * 0.026f, 0.078f, 0));
                var q = new Kit();
                for (int i = 0; i < 2; i++)
                {
                    float n = i == 0 ? 1 : -1;
                    Vector3 a = V(0, 0, 0.03f), b = V(0, 0, -0.03f), c = V(s * 0.09f, 0, -0.035f), d = V(s * 0.07f, 0, 0.018f);
                    if ((n > 0) == (s > 0))
                        q.Vert4(m, b, a, d, c, br, Vector2.zero, Vector2.one, V(0, n, 0));
                    else q.Vert4(m, c, d, a, b, br, Vector2.zero, Vector2.one, V(0, n, 0));
                }
                q.Emit(s < 0 ? "Sparrow wing L" : "Sparrow wing R", w, false);
            }
            return g;
        }

        public static GameObject Shell(Transform root)
        {
            var k = new Kit();
            k.Tube(Mats.PaintGloss, V(0, 0, -0.014f), V(0, 0, 0.03f), 0.009f, 0.009f, 10, C(0xD8372B));
            k.Tube(Mats.PaintGloss, V(0, 0, -0.03f), V(0, 0, -0.014f), 0.0096f, 0.0096f, 10, C(0xE0B050));
            var g = k.Emit("Shell", root, false);
            g.layer = Layers.Debris;
            var c = g.AddComponent<CapsuleCollider>();
            c.direction = 2;
            c.radius = 0.01f;
            c.height = 0.06f;
            var r = g.AddComponent<Rigidbody>();
            r.mass = 0.05f;
            r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return g;
        }
    }
}
