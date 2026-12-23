using System.Collections.Generic;
using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Costumes of the bosses. Every piece is built around the bone it hangs on, for a body of 1.87 m in the T-pose, and grows with the boss.
    public static partial class Models
    {
        static List<GameObject> Lords()
        {
            var l = new List<GameObject>
            {
                Afro(),
                Shades(),
                Amp(-1),
                Amp(1),
                Mic(),
                DiscoBall(),
                Tile(),
                Parachute(),
                MechChest(),
                MechChestFrame(),
                MechHips(),
                MechCage(),
                Topper(),
                MechThigh(),
                MechThighFrame(),
                MechShin(),
                MechShinFrame(),
                MechFoot()
            };
            foreach (int s in new[] { -1, 1 })
            {
                l.Add(MechUpper(s));
                l.Add(MechUpperFrame(s));
                l.Add(MechFore(s));
                l.Add(MechForeFrame(s));
            }
            return l;
        }

        static Material Drinks => Mats.Toon("Vending", "vending", null, 0, 0.35f);

        /// A vending machine of any size, its window looking forward.
        static void Machine(Kit k, Vector3 c, Vector3 size, Color body, float round = 0.018f)
        {
            k.Soft(G, c, size, round, body);
            k.Quad(Drinks, c + V(0, 0, size.z / 2 + 0.002f), Vector3.forward, Vector3.up, size.x * 0.86f, size.y * 0.84f);
            k.Soft(P, c + V(0, size.y * 0.47f, 0), V(size.x * 1.03f, size.y * 0.06f, size.z * 1.03f), 0.006f, White, 3);
            k.Soft(P, c - V(0, size.y * 0.47f, 0), V(size.x * 1.03f, size.y * 0.06f, size.z * 1.03f), 0.006f, Dark, 3);
        }

        // ---- the legend of karaoke
        static GameObject Afro()
        {
            var k = new Kit();
            Color hair = C(0x6A2C91), shine = C(0x8F46B8);
            Vector3 mid = V(0, 0.062f, -0.038f);
            k.Ball(P, mid, V(0.150f, 0.150f, 0.135f), hair, 22, 14);
            const int n = 150;
            for (int i = 0; i < n; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.39996f, q = Mathf.Sqrt(1 - y * y);
                var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                if (d.z > 0.10f && d.y < 0.36f || d.y < -0.62f) continue;   // the face stays free
                k.Ball(P, mid + d * 0.158f, Vector3.one * (0.046f + 0.008f * (i % 3)), i % 4 == 0 ? shine : hair, 8, 6);
            }
            // The comb he lost in there in 1983.
            k.M = Matrix4x4.TRS(mid + V(0.13f, 0.13f, 0.02f), Quaternion.Euler(0, 0, -44), Vector3.one);
            k.Soft(G, V(0, 0.055f, 0), V(0.060f, 0.075f, 0.012f), 0.005f, Gold);
            for (int i = 0; i < 6; i++)
                k.Tube(G, V(-0.024f + i * 0.0096f, 0.02f, 0), V(-0.024f + i * 0.0096f, -0.06f, 0), 0.0025f, 0.0015f, 5, Gold);
            k.M = Matrix4x4.identity;
            return Done(k, "Afro");
        }

        static Vector2[] StarShape(float r)
        {
            var o = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90 + i * 36) * Mathf.Deg2Rad, q = i % 2 == 0 ? r : r * 0.5f;
                o[i] = new Vector2(Mathf.Cos(a) * q, Mathf.Sin(a) * q);
            }
            return o;
        }

        static GameObject Shades()
        {
            var k = new Kit();
            foreach (int s in new[] { -1, 1 })
            {
                k.M = Matrix4x4.TRS(V(s * 0.043f, -0.012f, 0.118f), Quaternion.Euler(0, s * 14, 0), Vector3.one);
                Slab(k, G, StarShape(0.058f), 0.005f, C(0xFF4FA8));
                Slab(k, G, StarShape(0.040f), 0.0075f, C(0x2A1030));
                k.M = Matrix4x4.identity;
                k.Tube(P, V(s * 0.085f, -0.008f, 0.102f), V(s * 0.108f, -0.006f, -0.01f), 0.0035f, 0.0035f, 5, C(0xFF4FA8));
            }
            k.Tube(P, V(-0.02f, -0.006f, 0.123f), V(0.02f, -0.006f, 0.123f), 0.004f, 0.004f, 5, C(0xFF4FA8));
            return Done(k, "Shades");
        }

        static GameObject Amp(int s)
        {
            var k = new Kit { M = Matrix4x4.TRS(V(s * 0.335f, 0.385f, -0.02f), Quaternion.Euler(0, s * 7, s * -5), Vector3.one) };
            k.Soft(G, Vector3.zero, V(0.24f, 0.36f, 0.20f), 0.02f, C(0x241B2E));
            foreach (var (y, r) in new[] { (-0.055f, 0.092f), (0.105f, 0.052f) })
            {
                k.Ring(G, V(0, y, 0.102f), Vector3.forward, r, 0.011f, C(0xFF4FA8), 24);
                k.Tube(P, V(0, y, 0.104f), V(0, y, 0.082f), r * 0.95f, r * 0.40f, 22, C(0x3C3148));
                k.Ball(G, V(0, y, 0.090f), V(r * 0.40f, r * 0.40f, 0.018f), C(0xE9D9FF), 14, 8);
            }
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 }) k.Ball(G, V(x * 0.105f, y * 0.165f, 0.095f), Vector3.one * 0.012f, Gold, 8, 5);
            k.Soft(P, V(0, -0.20f, 0.01f), V(0.10f, 0.06f, 0.12f), 0.012f, Dark);
            k.M = Matrix4x4.identity;
            return Done(k, s < 0 ? "Amp L" : "Amp R");
        }

        /// Along the hand's own axis, like the manager's sign.
        static GameObject Mic()
        {
            var k = new Kit();
            k.Tube(G, V(0, 0, -0.42f), V(0, 0, 0.98f), 0.013f, 0.013f, 10, Steel);
            k.Tube(G, V(0, 0, 0.22f), V(0, 0, 0.34f), 0.020f, 0.020f, 10, Gold);
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0, 0, i * 120) * Vector3.right;
                k.Tube(G, V(0, 0, -0.36f), d * 0.17f + V(0, 0, -0.46f), 0.012f, 0.009f, 7, Dark);
                k.Ball(P, d * 0.17f + V(0, 0, -0.46f), Vector3.one * 0.018f, C(0xFF4FA8), 8, 6);
            }
            k.Tube(G, V(0, 0, 0.94f), V(0, 0, 1.12f), 0.040f, 0.062f, 14, C(0x2A2333));
            k.Ring(G, V(0, 0, 1.12f), Vector3.forward, 0.080f, 0.014f, Gold, 24);
            k.Ball(G, V(0, 0, 1.20f), V(0.105f, 0.105f, 0.110f), Steel, 20, 14);
            for (int i = -3; i <= 3; i++)
            {
                float z = i * 0.027f;
                k.Ring(P, V(0, 0, 1.20f + z), Vector3.forward, Mathf.Sqrt(Mathf.Max(0, 0.0112f - z * z)), 0.0035f, C(0x7D8894), 22);
            }
            // Ribbons of the finalists of 1996.
            for (int i = 0; i < 2; i++)
                k.Soft(P, V(0.05f + 0.02f * i, 0.01f * i, 0.80f - 0.05f * i), V(0.012f, 0.05f, 0.26f), 0.004f, i == 0 ? C(0xFF4FA8) : Gold,
                    3);
            return Done(k, "Mic");
        }

        static GameObject DiscoBall()
        {
            var g = Root("Disco ball");
            var k = new Kit();
            const float R = 0.40f;
            k.Ball(G, Vector3.zero, Vector3.one * R * 0.96f, C(0x8C93A8), 24, 16);
            Color[] tone = { C(0xFFFFFF), C(0xDCE6F5), C(0xFFD6F0), C(0xCFF3FF), C(0xB9C2D6) };
            for (int row = 0; row < 11; row++)
            {
                float a = -75 + row * 15, q = Mathf.Cos(a * Mathf.Deg2Rad);
                int n = Mathf.Max(5, Mathf.RoundToInt(24 * q));
                for (int i = 0; i < n; i++)
                {
                    var d = Quaternion.Euler(-a, i * 360f / n, 0) * Vector3.forward;
                    k.Quad(G, d * R, d, Vector3.up, 0.092f, 0.092f, tone[(row * 7 + i * 3) % 5]);
                }
            }
            k.Tube(G, V(0, R * 0.95f, 0), V(0, R + 0.08f, 0), 0.07f, 0.05f, 12, Gold);
            k.Tube(P, V(0, R + 0.08f, 0), V(0, R + 1.6f, 0), 0.008f, 0.003f, 5, Dark);
            k.Emit("St Disco ball", g.transform, false);
            return g;
        }

        /// White: the game gives it its colour.
        static GameObject Tile()
        {
            var g = Root("Tile");
            var k = new Kit();
            const float s = 1.58f;
            k.Quad(P, V(0, 0.012f, 0), Vector3.up, Vector3.forward, s, s, C(0x9A9AA6));
            k.Quad(P, V(0, 0.018f, 0), Vector3.up, Vector3.forward, s * 0.86f, s * 0.86f, Color.white);
            k.Quad(P, V(0, 0.024f, 0), Vector3.up, Vector3.forward, s * 0.52f, s * 0.52f, C(0xD6D6E2));
            foreach (int x in new[] { -1, 1 })
            {
                k.Soft(P, V(x * s / 2, 0.02f, 0), V(0.035f, 0.05f, s), 0.01f, Color.white, 3);
                k.Soft(P, V(0, 0.02f, x * s / 2), V(s, 0.05f, 0.035f), 0.01f, Color.white, 3);
            }
            k.Emit("St Tile", g.transform, false, false);
            return g;
        }

        static GameObject Parachute()
        {
            var g = Root("Parachute");
            var k = new Kit();
            const int n = 14, m = 6;
            const float R = 1.25f, H = 0.75f, y0 = 1.35f;
            Vector3 On(float u, float v)
            {
                float a = u * Mathf.PI * 2, b = v * Mathf.PI * 0.5f,
                    puff = 1 + 0.035f * Mathf.Abs(Mathf.Sin(u * n * Mathf.PI)) * Mathf.Cos(b);
                return V(Mathf.Cos(a) * Mathf.Cos(b) * R * puff, y0 + Mathf.Sin(b) * H, Mathf.Sin(a) * Mathf.Cos(b) * R * puff);
            }
            for (int i = 0; i < n * 2; i++)
                for (int j = 0; j < m; j++)
                {
                    float u0 = i / (n * 2f), u1 = (i + 1) / (n * 2f), v0 = j / (float)m, v1 = (j + 1) / (float)m;
                    Vector3 a = On(u0, v0), b = On(u0, v1), c = On(u1, v1), d = On(u1, v0), N = (a + b + c + d) / 4 - V(0, y0, 0);
                    var col = i / 2 % 2 == 0 ? C(0xFFD040) : C(0xF2A91E);
                    k.Vert4(G, a, b, c, d, col, Vector2.zero, Vector2.one, N.normalized);
                    k.Vert4(G, d, c, b, a, col, Vector2.zero, Vector2.one, -N.normalized);
                }
            for (int i = 0; i < n; i++)
            {
                var a = On(i / (float)n, 0);
                k.Tube(P, a, V(a.x > 0 ? 0.14f : -0.14f, 0.05f, -0.05f), 0.005f, 0.005f, 4, White);
            }
            Glyph(k, G, "¥", V(0, y0 + 0.38f, 1.12f), Quaternion.Euler(-28, 0, 0), 0.6f, White, 0.03f);
            k.Emit("St Parachute", g.transform, false);
            return g;
        }

        // ---- JIHAN-9000
        static readonly Color Cola = C(0xC4201D), Soda = C(0x1F5FB8), Tea = C(0x2E8B57), Lemon = C(0xE5B021), Pipe = C(0x59616E);

        static GameObject MechChest()
        {
            var k = new Kit();
            Machine(k, V(-0.147f, 0.070f, 0.015f), V(0.285f, 0.50f, 0.28f), Cola);
            Machine(k, V(0.147f, 0.070f, 0.015f), V(0.285f, 0.50f, 0.28f), Soda);
            // The company's motto.
            k.Soft(G, V(0, 0.332f, 0.150f), V(0.40f, 0.075f, 0.05f), 0.012f, Gold);
            Glyph(k, P, "社", V(0.09f, 0.332f, 0.178f), Quaternion.identity, 0.068f, Ink, 0.006f);
            Glyph(k, P, "長", V(0.0f, 0.332f, 0.178f), Quaternion.identity, 0.068f, Ink, 0.006f);
            Glyph(k, P, "¥", V(-0.09f, 0.332f, 0.178f), Quaternion.identity, 0.068f, Red, 0.006f);
            // Behind: a compressor and two chimneys.
            k.Soft(G, V(0, 0.05f, -0.205f), V(0.38f, 0.34f, 0.16f), 0.03f, Pipe);
            for (int i = 0; i < 6; i++) k.Box(P, V(0, -0.07f + i * 0.045f, -0.288f), V(0.28f, 0.018f, 0.01f), Dark);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(G, V(s * 0.14f, 0.18f, -0.22f), V(s * 0.17f, 0.52f, -0.27f), 0.042f, 0.036f, 12, Steel);
                k.Ring(G, V(s * 0.17f, 0.52f, -0.27f), V(s * 0.09f, 1, -0.15f), 0.040f, 0.010f, Gold, 16);
                k.Tube(P, V(s * 0.17f, 0.523f, -0.27f), V(s * 0.17f, 0.518f, -0.27f), 0.034f, 0.034f, 12, Ink);
            }
            return Done(k, "Mech Chest");
        }

        /// What is behind the drinks: pipes, a fan, and the intern.
        static GameObject MechChestFrame()
        {
            var k = new Kit();
            foreach (int s in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    k.Tube(G, V(s * 0.24f, -0.16f, z * 0.10f), V(s * 0.24f, 0.28f, z * 0.10f), 0.016f, 0.016f, 8, Pipe);
                    k.Tube(G, V(-0.24f, s * 0.21f + 0.06f, z * 0.10f), V(0.24f, s * 0.21f + 0.06f, z * 0.10f), 0.016f, 0.016f, 8, Pipe);
                }
                k.Tube(G, V(s * 0.12f, 0.20f, 0.05f), V(s * 0.40f, 0.20f, 0), 0.034f, 0.034f, 10, Steel);
                for (int i = 0; i < 4; i++)
                    k.Tube(G, V(s * 0.17f, -0.10f + i * 0.085f, 0.06f), V(s * 0.17f, -0.035f + i * 0.085f, 0.06f), 0.030f, 0.030f, 10,
                        i % 2 == 0 ? Red : C(0x35A0E0));
            }
            k.Tube(G, V(0, -0.24f, 0), V(0, 0.30f, 0), 0.055f, 0.055f, 12, Pipe);
            // He applied for the marketing department.
            k.Ball(P, V(0, 0.07f, 0.10f), V(0.062f, 0.070f, 0.062f), C(0xBFD39A), 16, 11);
            k.Ball(P, V(0, 0.115f, 0.090f), V(0.066f, 0.040f, 0.062f), Ink, 14, 8);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.024f, 0.078f, 0.156f), V(0.014f, 0.017f, 0.008f), Color.white, 9, 6);
                k.Ball(P, V(s * 0.024f, 0.076f, 0.163f), V(0.005f, 0.006f, 0.004f), Ink, 7, 5);
            }
            k.Ball(P, V(0, 0.032f, 0.155f), V(0.020f, 0.013f, 0.010f), C(0x6B2030), 10, 6);
            k.Soft(P, V(0, -0.055f, 0.10f), V(0.13f, 0.13f, 0.08f), 0.02f, White);
            k.Soft(P, V(0, -0.045f, 0.145f), V(0.022f, 0.10f, 0.010f), 0.004f, Red);
            // Collar and neck.
            k.Tube(G, V(0, 0.27f, 0), V(0, 0.335f, 0), 0.155f, 0.135f, 24, Pipe);
            k.Ring(G, V(0, 0.335f, 0), Vector3.up, 0.140f, 0.016f, Gold, 26);
            return Done(k, "Mech Chest frame");
        }

        static GameObject MechHips()
        {
            var k = new Kit();
            k.Soft(G, V(0, -0.005f, 0), V(0.40f, 0.155f, 0.27f), 0.035f, Pipe);
            k.Soft(G, V(0, 0.075f, 0), V(0.43f, 0.040f, 0.29f), 0.012f, Gold);
            k.Soft(P, V(0, -0.015f, 0.137f), V(0.21f, 0.085f, 0.014f), 0.006f, Dark);
            k.Soft(P, V(0, -0.022f, 0.147f), V(0.18f, 0.050f, 0.008f), 0.004f, C(0xBFE6F5));
            k.Tube(G, V(0.07f, -0.02f, 0.16f), V(0.07f, 0.075f, 0.16f), 0.022f, 0.022f, 10, Red);
            foreach (int s in new[] { -1, 1 }) k.Ball(G, V(s * 0.175f, -0.045f, 0), Vector3.one * 0.078f, Steel, 14, 10);
            return Done(k, "Mech Hips");
        }

        static GameObject MechCage()
        {
            var k = new Kit();
            for (int i = 0; i < 9; i++)
            {
                float a = (-100 + i * 25) * Mathf.Deg2Rad;
                Vector3 d = V(Mathf.Sin(a), 0, Mathf.Cos(a)), p = d * 0.155f + V(0, -0.02f, 0);
                for (int j = 1; j <= 5; j++)
                {
                    float u = j / 5f;
                    var q = d * (0.155f + 0.045f * Mathf.Sin(u * Mathf.PI)) + V(0, -0.02f + 0.215f * u, 0);
                    k.Tube(G, p, q, 0.0075f, 0.0075f, 6, i % 2 == 0 ? Steel : Gold);
                    p = q;
                }
            }
            k.Ring(G, V(0, 0.195f, 0), Vector3.up, 0.155f, 0.012f, Gold, 26);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(G, V(s * 0.16f, 0.195f, 0), V(s * 0.16f, 0.235f, 0), 0.026f, 0.026f, 12, Dark);
                k.Ball(G, V(s * 0.16f, 0.245f, 0), V(0.026f, 0.034f, 0.026f), s < 0 ? C(0xFF3B30) : C(0xFFB020), 12, 8);
            }
            return Done(k, "Mech Cage");
        }

        static GameObject Topper()
        {
            var k = new Kit();
            k.M = Matrix4x4.TRS(V(0, 0.055f, -0.012f), Quaternion.Euler(-7, 0, 4), Vector3.one);
            k.Tube(G, V(0, 0, 0), V(0, 0.012f, 0), 0.178f, 0.178f, 28, Ink);
            k.Tube(G, V(0, 0.012f, 0), V(0, 0.205f, 0), 0.112f, 0.128f, 26, Ink);
            k.Tube(P, V(0, 0.014f, 0), V(0, 0.052f, 0), 0.1145f, 0.1165f, 26, Gold);
            k.Tube(G, V(0.02f, 0.033f, 0.114f), V(0.02f, 0.033f, 0.122f), 0.022f, 0.022f, 16, Gold);
            k.M = Matrix4x4.identity;
            k.Ring(G, V(0.042f, -0.012f, 0.118f), V(0.12f, 0, 1), 0.033f, 0.0045f, Gold, 20);
            k.Tube(G, V(0.074f, -0.02f, 0.112f), V(0.085f, -0.12f, 0.07f), 0.002f, 0.002f, 4, Gold);
            k.Tube(P, V(-0.022f, -0.088f, 0.105f), V(-0.055f, -0.098f, 0.205f), 0.011f, 0.013f, 9, C(0x7A4A2A));
            k.Ball(G, V(-0.056f, -0.0985f, 0.208f), Vector3.one * 0.0125f, C(0xFF6A2A), 9, 6);
            return Done(k, "Topper");
        }

        static GameObject MechUpper(int s)
        {
            var k = new Kit();
            Machine(k, V(s * 0.105f, 0.010f, 0), V(0.225f, 0.27f, 0.28f), s < 0 ? Tea : Lemon);
            k.Soft(G, V(s * 0.10f, 0.165f, 0), V(0.26f, 0.045f, 0.31f), 0.018f, Gold);
            for (int i = 0; i < 3; i++)
                k.Tube(G, V(s * (0.03f + i * 0.07f), 0.18f, 0), V(s * (0.03f + i * 0.07f), 0.235f, 0), 0.017f, 0.004f, 8, Steel);
            return Done(k, s < 0 ? "Mech Upper L" : "Mech Upper R");
        }

        static GameObject MechUpperFrame(int s)
        {
            var k = new Kit();
            k.Ball(G, Vector3.zero, Vector3.one * 0.078f, Steel, 16, 11);
            k.Tube(G, Vector3.zero, V(s * 0.27f, 0, 0), 0.042f, 0.042f, 12, Pipe);
            for (int i = 0; i < 3; i++)
                k.Ring(G, V(s * (0.07f + 0.05f * i), 0, 0), Vector3.right, 0.044f, 0.011f, i == 1 ? Gold : Steel, 16);
            k.Tube(P, V(s * 0.05f, 0.05f, 0.03f), V(s * 0.24f, 0.05f, 0.03f), 0.010f, 0.010f, 6, Red);
            return Done(k, s < 0 ? "Mech Upper frame L" : "Mech Upper frame R");
        }

        static GameObject MechFore(int s)
        {
            var k = new Kit();
            var c = V(s * 0.155f, 0, 0);
            var col = s < 0 ? Cola : Soda;
            k.Soft(G, c, V(0.25f, 0.23f, 0.23f), 0.02f, col);
            // A window on every side but the inner one: it is seen from anywhere.
            foreach (var n in new[] { Vector3.forward, Vector3.up, Vector3.back, Vector3.down })
                k.Quad(Drinks, c + n * 0.1165f, n, Vector3.left * s, 0.19f, 0.215f);
            k.Soft(P, V(s * 0.275f, 0, 0), V(0.022f, 0.245f, 0.245f), 0.006f, White, 3);
            k.Soft(P, V(s * 0.035f, 0, 0), V(0.022f, 0.245f, 0.245f), 0.006f, Dark, 3);
            return Done(k, s < 0 ? "Mech Fore L" : "Mech Fore R");
        }

        /// The left hand is the claw of a crane game, the right one pays the change.
        static GameObject MechForeFrame(int s)
        {
            var k = new Kit();
            k.Ball(G, Vector3.zero, Vector3.one * 0.060f, Steel, 14, 10);
            k.Tube(G, Vector3.zero, V(s * 0.29f, 0, 0), 0.045f, 0.045f, 12, Pipe);
            if (s < 0)
            {
                k.Ball(G, V(-0.315f, 0, 0), V(0.050f, 0.062f, 0.062f), Gold, 14, 10);
                for (int i = 0; i < 3; i++)
                {
                    var q = Quaternion.Euler(i * 120 + 30, 0, 0);
                    Vector3 a = V(-0.32f, 0, 0), b = V(-0.375f, 0, 0) + q * Vector3.up * 0.105f,
                        c = V(-0.475f, 0, 0) + q * Vector3.up * 0.095f, d = V(-0.525f, 0, 0) + q * Vector3.up * 0.020f;
                    k.Tube(G, a, b, 0.020f, 0.018f, 8, Steel);
                    k.Tube(G, b, c, 0.018f, 0.016f, 8, Steel);
                    k.Tube(G, c, d, 0.016f, 0.006f, 8, Steel);
                    k.Ball(G, b, Vector3.one * 0.022f, Gold, 9, 7);
                }
            }
            else
            {
                k.Tube(G, V(0.28f, 0, 0), V(0.47f, 0, 0), 0.078f, 0.066f, 18, Pipe);
                k.Ring(G, V(0.47f, 0, 0), Vector3.right, 0.062f, 0.018f, Gold, 22);
                k.Tube(P, V(0.471f, 0, 0), V(0.468f, 0, 0), 0.052f, 0.052f, 16, Ink);
                for (int i = 0; i < 6; i++)
                {
                    var q = Quaternion.Euler(i * 60, 0, 0) * Vector3.up;
                    k.Tube(G, V(0.30f, 0, 0) + q * 0.082f, V(0.44f, 0, 0) + q * 0.075f, 0.011f, 0.011f, 7, Steel);
                }
                for (int i = 0; i < 5; i++)
                    k.Tube(G, V(0.31f + i * 0.026f, 0.10f, 0), V(0.322f + i * 0.026f, 0.10f, 0), 0.036f, 0.036f, 14,
                        i % 2 == 0 ? Gold : Steel);
            }
            return Done(k, s < 0 ? "Mech Fore frame L" : "Mech Fore frame R");
        }

        static GameObject MechThigh()
        {
            var k = new Kit();
            Machine(k, V(0, -0.225f, 0), V(0.205f, 0.30f, 0.235f), Lemon);
            return Done(k, "Mech Thigh");
        }

        static GameObject MechThighFrame()
        {
            var k = new Kit();
            k.Tube(G, V(0, 0, 0), V(0, -0.47f, 0), 0.046f, 0.042f, 12, Pipe);
            k.Tube(G, V(0.05f, -0.08f, -0.03f), V(0.05f, -0.40f, -0.03f), 0.016f, 0.016f, 8, Steel);
            k.Ball(G, V(0, -0.47f, 0.01f), Vector3.one * 0.070f, Steel, 14, 10);
            k.Tube(G, V(-0.075f, -0.47f, 0.01f), V(0.075f, -0.47f, 0.01f), 0.030f, 0.030f, 12, Gold);
            return Done(k, "Mech Thigh frame");
        }

        static GameObject MechShin()
        {
            var k = new Kit();
            Machine(k, V(0, -0.245f, 0.005f), V(0.255f, 0.34f, 0.29f), Cola);
            return Done(k, "Mech Shin");
        }

        static GameObject MechShinFrame()
        {
            var k = new Kit();
            k.Tube(G, V(0, 0, 0), V(0, -0.46f, 0), 0.040f, 0.050f, 12, Pipe);
            foreach (int s in new[] { -1, 1 })
                k.Tube(P, V(s * 0.045f, -0.05f, -0.035f), V(s * 0.045f, -0.42f, -0.035f), 0.011f, 0.011f, 6, Red);
            k.Ball(G, V(0, -0.46f, 0), Vector3.one * 0.062f, Steel, 12, 9);
            return Done(k, "Mech Shin frame");
        }

        static GameObject MechFoot()
        {
            var k = new Kit();
            k.Soft(G, V(0, -0.035f, 0.055f), V(0.25f, 0.105f, 0.40f), 0.035f, Pipe);
            k.Soft(G, V(0, -0.075f, 0.055f), V(0.275f, 0.030f, 0.43f), 0.012f, Gold);
            for (int i = -1; i <= 1; i++) k.Soft(G, V(i * 0.08f, -0.045f, 0.255f), V(0.065f, 0.070f, 0.06f), 0.018f, Steel);
            return Done(k, "Mech Foot");
        }
    }
}
