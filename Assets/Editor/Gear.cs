using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// What makes a special zombie special: helmets, plates, a very full stomach, a katana and the manager's bargain sign. Built in the T-pose.
    public static class Gear
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material Ink(string name, int hex, float rim = 0.3f) => Mats.Get(name, "Street/Character", null, C(hex), m =>
        {
            m.SetFloat("_Cutoff", 0);
            m.SetFloat("_Rim", rim);
            m.SetFloat("_OutlineWidth", 0.002f);
        });

        static GameObject Put(Kit k, string name, Transform bone, Vector3 at, Quaternion rot)
        {
            var g = k.Emit(name, bone, false);
            g.transform.SetPositionAndRotation(at, rot);
            g.SetActive(false);
            return g;
        }

        /// 'hc' = middle of the skull, 'r' = its radius.
        public static void Dress(Zombie z, string who, Animator a, Vector3 hc, float r)
        {
            Transform T(HumanBodyBones b) => a.GetBoneTransform(b);
            Transform head = z.headBone, chest = T(HumanBodyBones.Chest), hips = T(HumanBodyBones.Hips), hand = T(HumanBodyBones.RightHand);
            float sh = Mathf.Abs(T(HumanBodyBones.RightUpperArm).position.x), up = T(HumanBodyBones.Neck).position.y - chest.position.y;
            Material iron = Ink("ArmorIron", 0x2A2C3A, 0.7f), red = Ink("ArmorRed", 0xB32036, 0.5f),
                gold = Ink("ArmorGold", 0xE2AE3C, 0.8f), lace = Ink("ArmorLace", 0xE7DCC4, 0.2f), black = Ink("GunBlack", 0x1E2229, 0.4f);

            // Necktie round the head: the third party of the evening.
            var tie = Ink("TieRed", 0xD23A4A, 0.2f);
            var stripe = Ink("TieGold", 0xF0C64A, 0.2f);
            var k = new Kit();
            foreach (float y in new[] { -0.012f, 0, 0.012f })
                k.Ring(y == 0 ? stripe : tie, V(0, y, 0), Vector3.up, r * 1.10f, 0.0085f, null, 26);
            k.Soft(tie, V(r * 1.12f, 0, 0), V(0.034f, 0.044f, 0.040f), 0.01f);
            for (int i = 0; i < 2; i++)
            {
                var old = k.M;
                k.M = Matrix4x4.TRS(V(r * 1.14f, -0.01f, i * 0.028f - 0.014f), Quaternion.Euler(i * -26 + 8, 0, 14 + i * 9), Vector3.one);
                float len = i == 0 ? 0.24f : 0.17f;
                k.Soft(tie, V(0, -len / 2, 0), V(0.008f, len, 0.040f), 0.004f);
                for (int j = 1; j < 5; j++)
                    k.Box(stripe, V(0, -len * j / 5, 0), V(0.0095f, 0.012f, 0.041f), null, Quaternion.Euler(24, 0, 0));
                k.M = old;
            }
            z.band = Put(k, who + " Band", head, hc + V(0, r * 0.12f, 0), Quaternion.Euler(-9, 0, -7));

            // Kabuto: bowl, neck guard in three rows, horns and a rising sun.
            k = new Kit();
            k.Ball(iron, V(0, 0, -0.004f), V(r * 1.09f, r * 0.98f, r * 1.18f), null, 22, 14);
            for (int i = 0; i < 8; i++)
            {
                float t = i * Mathf.PI / 4;
                Vector3 p = V(0, r * 0.985f, 0);
                for (int j = 1; j <= 5; j++)
                {
                    float e = j * 0.30f;
                    var q = V(Mathf.Sin(e) * Mathf.Cos(t) * r * 1.10f, Mathf.Cos(e) * r * 0.99f, Mathf.Sin(e) * Mathf.Sin(t) * r * 1.19f);
                    k.Tube(gold, p, q, 0.0035f, 0.0035f, 5);
                    p = q;
                }
            }
            k.Ball(gold, V(0, r * 1.0f, 0), V(0.018f, 0.012f, 0.018f), null, 10, 6);
            k.Tube(iron, V(0, -0.015f, 0.01f), V(0, 0.006f, 0.01f), r * 1.21f, r * 1.14f, 24);
            k.Soft(iron, V(0, -0.004f, r * 1.16f), V(r * 1.4f, 0.012f, r * 0.55f), 0.006f);
            k.Soft(gold, V(0, 0.004f, r * 1.42f), V(r * 1.36f, 0.007f, 0.010f), 0.003f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 13; i++)
                {
                    float t = Mathf.Lerp(-128, 128, i / 12f);
                    var q = Quaternion.Euler(0, 180 + t, 0);
                    float R = r * (1.20f + 0.13f * row);
                    k.Box(row == 1 ? red : iron, q * V(0, -0.030f - row * 0.030f, R), V(R * 0.40f, 0.031f, 0.007f), null,
                        q * Quaternion.Euler(-24, 0, 0));
                    k.Box(lace, q * V(0, -0.044f - row * 0.030f, R + 0.007f), V(R * 0.40f, 0.004f, 0.007f), null,
                        q * Quaternion.Euler(-24, 0, 0));
                }
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = V(s * 0.012f, r * 0.30f, r * 1.13f);
                for (int i = 1; i <= 9; i++)
                {
                    float t = i / 9f;
                    var q = V(s * (0.012f + 0.115f * Mathf.Sin(t * 1.9f)), r * 0.30f + 0.235f * t * t + 0.035f * t, r * 1.13f + 0.018f * t);
                    k.Tube(gold, p, q, Mathf.Lerp(0.0125f, 0.003f, (i - 1) / 9f), Mathf.Lerp(0.0125f, 0.003f, t), 7);
                    p = q;
                }
            }
            k.Tube(gold, V(0, r * 0.38f, r * 1.10f), V(0, r * 0.38f, r * 1.16f), 0.034f, 0.034f, 20);
            k.Tube(red, V(0, r * 0.38f, r * 1.16f), V(0, r * 0.38f, r * 1.175f), 0.024f, 0.024f, 18);
            z.kabuto = Put(k, who + " Kabuto", head, hc, Quaternion.Euler(-5, 0, 0));

            // Cuirass: laced plates, a hem of five panels.
            k = new Kit();
            float w = sh * 2.02f, top = up + 0.015f, low = -0.135f;
            k.Soft(iron, V(0, (top + low) / 2, 0.004f), V(w, top - low, 0.262f), 0.055f);
            for (int i = 0; i < 5; i++)
            {
                float y = Mathf.Lerp(low + 0.02f, top - 0.05f, i / 4f);
                k.Soft(i % 2 == 0 ? red : lace, V(0, y, 0.004f), V(w * 1.018f, 0.013f, 0.270f), 0.006f, null, 5);
            }
            k.Soft(gold, V(0, top - 0.004f, 0.004f), V(w * 0.86f, 0.014f, 0.235f), 0.006f, null, 4);
            k.Tube(gold, V(0, top - 0.075f, 0.132f), V(0, top - 0.075f, 0.142f), 0.033f, 0.033f, 18);
            k.Tube(red, V(0, top - 0.075f, 0.142f), V(0, top - 0.075f, 0.145f), 0.022f, 0.022f, 16);
            foreach (int s in new[] { -1, 1 })
                k.Soft(iron, V(s * w * 0.34f, top + 0.008f, 0), V(0.052f, 0.030f, 0.215f), 0.012f);
            foreach (var (x, zz, yaw) in new[]
            {
                (-0.055f, 0.120f, 0f),
                (0.055f, 0.120f, 0f),
                (-0.052f, -0.115f, 180f),
                (0.052f, -0.115f, 180f),
                (-w * 0.52f, 0.0f, -90f),
                (w * 0.52f, 0.0f, 90f)
            })
            {
                var old = k.M;
                k.M = Matrix4x4.TRS(V(x, low, zz), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-17, 0, 0), Vector3.one);
                for (int i = 0; i < 4; i++)
                {
                    k.Box(i % 2 == 0 ? iron : red, V(0, -0.018f - i * 0.031f, 0), V(0.100f, 0.029f, 0.009f));
                    k.Box(lace, V(0, -0.032f - i * 0.031f, 0.001f), V(0.100f, 0.004f, 0.010f));
                }
                k.M = old;
            }
            z.cuirass = Put(k, who + " Cuirass", chest, chest.position, Quaternion.identity);

            foreach (int s in new[] { -1, 1 })
            {
                var arm = T(s > 0 ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                k = new Kit();
                for (int i = 0; i < 5; i++)
                {
                    k.Soft(i % 2 == 0 ? iron : red, V(s * (0.012f + i * 0.030f), 0.055f + 0.004f * i, 0), V(0.034f, 0.012f, 0.150f),
                        0.005f, null, 3);
                    k.Box(lace, V(s * (0.027f + i * 0.030f), 0.060f + 0.004f * i, 0), V(0.004f, 0.012f, 0.150f));
                }
                k.Soft(gold, V(s * -0.006f, 0.057f, 0), V(0.010f, 0.017f, 0.154f), 0.004f, null, 3);
                var g = Put(k, who + (s > 0 ? " Pad R" : " Pad L"), arm, arm.position, Quaternion.identity);
                if (s > 0)
                    z.padR = g;
                else z.padL = g;
            }

            // In the fist: the thumb's side is forward, the knuckles are where the edge goes.
            Transform index = T(HumanBodyBones.RightIndexProximal), little = T(HumanBodyBones.RightLittleProximal),
                mid = T(HumanBodyBones.RightMiddleProximal);
            var grip = Quaternion.LookRotation(index.position - little.position, hand.position - mid.position);
            Vector3 fist = Vector3.Lerp(hand.position, mid.position, 0.88f) + Vector3.down * 0.022f;
            k = new Kit();
            k.Tube(black, V(0, 0, -0.13f), V(0, 0, 0.075f), 0.0125f, 0.0135f, 10);
            for (int i = 0; i < 9; i++)
                k.Tube(red, V(0, 0, -0.122f + i * 0.021f), V(0, 0, -0.109f + i * 0.021f), 0.0145f, 0.0145f, 8);
            k.Tube(gold, V(0, 0, 0.076f), V(0, 0, 0.083f), 0.036f, 0.036f, 16);
            Props.Edge(k, Mats.Toon("BladeSteel", null, C(0xC9D4DE), 0, 0.12f, 0.9f, true),
                Mats.Toon("BladeEdge", null, C(0xFFFFFF), 0, 0.45f, 0.9f, true), 0.083f, 0.70f, 0.028f, 0.036f);
            z.blade = Put(k, who + " Katana", hand, fist, grip);
            var wood = Mats.Toon("SignPole", null, C(0xB98A55));
            var face = Mats.Toon("Sale", "sale", null, 0, 0.12f);
            k = new Kit();
            k.Tube(wood, V(0, 0, -0.34f), V(0, 0, 1.30f), 0.017f, 0.017f, 10);
            k.Tube(gold, V(0, 0, 1.30f), V(0, 0, 1.32f), 0.022f, 0.022f, 10);
            k.Box(wood, V(0, 0, 0.96f), V(0.50f, 0.026f, 0.66f));
            foreach (int s in new[] { -1, 1 }) k.Quad(face, V(0, s * 0.0145f, 0.96f), V(0, s, 0), Vector3.forward, 0.48f, 0.64f);
            for (int i = 0; i < 9; i++)
                k.Ball(Mats.Toon("Meat"), V(-0.2f + 0.05f * i, 0.016f, 0.66f + 0.03f * (i * 7 % 5)), V(0.03f, 0.004f, 0.022f), C(0xA5121F),
                    8, 5);
            z.sign = Put(k, who + " Sign", hand, fist, grip);

            // The stomach: a shirt about to give up, and a bib.
            k = new Kit();
            var shirt = Mats.Toon("BellyShirt", null, C(0xF3EFE4));
            var bib = Mats.Toon("Bib", "bib");
            const float B = 0.235f;
            var size = V(B * 1.05f, B, B * 1.02f);
            k.Ball(shirt, Vector3.zero, size, null, 28, 18);
            k.Ring(Mats.Toon("BellyBelt", null, C(0x3A2A24)), V(0, -B * 0.60f, 0), V(0, 1, 0.12f), B * 0.86f, 0.016f, null, 28);
            Vector3 On(float u, float v)
            {
                float yaw = Mathf.Lerp(-40, 40, u), pitch = Mathf.Lerp(34, -40, v);
                return Vector3.Scale(Quaternion.Euler(pitch, yaw, 0) * Vector3.forward, size * 1.018f);
            }
            const int N = 10;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u0 = x / (float)N, u1 = (x + 1f) / N, v0 = y / (float)N, v1 = (y + 1f) / N;
                    Vector3 c0 = On((u0 + u1) / 2, (v0 + v1) / 2).normalized;
                    k.Vert4(bib, On(u1, v0), On(u1, v1), On(u0, v1), On(u0, v0), Color.white, new Vector2(1 - u1, v0),
                        new Vector2(1 - u0, v1), c0);
                }
            z.belly = Put(k, who + " Belly", hips, hips.position + V(0, 0.115f, 0.075f), Quaternion.identity);
            z.belly.layer = Layers.Enemy;
            var ball = z.belly.AddComponent<SphereCollider>();
            ball.radius = B * 0.94f;
        }
    }
}
