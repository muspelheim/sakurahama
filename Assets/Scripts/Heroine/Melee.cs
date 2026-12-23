using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Everything with an edge: the tanto that is always on her, and the twin swords. Arms, blades and the bright arc follow one swing curve.
    public class Melee : MonoBehaviour
    {
        public Transform tanto, sheath;
        public Material slashMat;
        const float KnifeReach = 1.55f, KnifeDamage = 62, KnifeTime = 0.46f, SwordLength = 0.66f, KnifeLength = 0.26f;

        /// tilt: how much the plane of the swing leans; from, to: angle in that plane, 0 = ahead, + = her right (mirrored for the left hand).
        struct Move { public bool right, left; public float tilt, from, to, power, step, lean; }

        static readonly Move[] combo =
        {
            new Move { right = true, tilt = 34, from = 112, to = -82, power = 1, step = 2.2f, lean = 3 },
            new Move { left = true, tilt = 34, from = 112, to = -82, power = 1, step = 2.2f, lean = 3 },
            new Move { right = true, tilt = -24, from = 118, to = -88, power = 1.1f, step = 2.6f, lean = 1 },
            new Move { right = true, left = true, tilt = 48, from = 104, to = -62, power = 1.8f, step = 4.2f, lean = 8 },
        };
        static readonly Move knife = new Move { left = true, tilt = 12, from = 96, to = -74, power = 1, step = 3, lean = 5 };
        const float Wind = 0.24f, Cut = 0.56f;   // share of the swing spent winding up, and the end of the cut

        Player p;
        Move move;
        float start = -9, length = 1, comboEnd;
        int stage;
        bool struck, knifeOut, whoosh;
        Slash slashR, slashL;
        float U => (Time.time - start) / length;
        public bool Busy => U < (knifeOut ? 0.95f : 0.80f);
        public bool Knife => knifeOut && U < 1;
        /// 0 = resting pose, 1 = fully in the swing.
        public float Weight
        {
            get
            {
                float u = U;
                return u >= 1 ? 0 : Mathf.SmoothStep(0, 1, u / Wind) * Mathf.SmoothStep(0, 1, (1 - u) / 0.26f);
            }
        }
        public float Twist { get; private set; }
        public float Lean { get; private set; }

        void Start()
        {
            p = GetComponent<Player>();
            slashR = new Slash(slashMat);
            slashL = new Slash(slashMat);
        }

        public void Cancel()
        {
            start = -9;
            knifeOut = false;
        }

        public void Tanto()
        {
            if (Busy) return;
            Begin(knife, KnifeTime);
            knifeOut = true;
            Sfx.Play(Sfx.Unsheathe, transform.position, 0.35f, 1.5f);
        }

        public void Swords()
        {
            if (Busy) return;
            stage = Time.time < comboEnd ? (stage + 1) % combo.Length : 0;
            float len = p.gun.Cycle * Clock.Haste / 0.80f * (stage == 3 ? 1.35f : 1);
            Begin(combo[stage], len);
            knifeOut = false;
            comboEnd = Time.time + len + 0.45f;
        }

        void Begin(Move m, float len)
        {
            move = m;
            start = Time.time;
            length = len / Clock.Haste;
            struck = whoosh = false;
            p.Lunge(m.step);
        }

        static float Sweep(Move m, float u)
        {
            if (u < Wind) return m.from;
            float s = Mathf.Clamp01((u - Wind) / (Cut - Wind));
            s = s * s * (3 - 2 * s);
            return Mathf.Lerp(m.from, m.to, s) - Mathf.Max(0, u - Cut) * 24;
        }

        /// Hilt and blade direction of one hand at moment u.
        void Swing(bool r, float u, out Vector3 at, out Vector3 blade)
        {
            float a = Sweep(move, u), k = Mathf.InverseLerp(move.from, move.to, a), b = a + Mathf.Lerp(42, -34, k), side = r ? 1 : -1;   // the blade trails the hand, then runs ahead
            var arm = r ? p.right : p.left;
            Vector3 o = Vector3.Lerp(p.Chest, arm.up.position, 0.45f) + Vector3.down * 0.03f;
            var q = Quaternion.Euler(p.rig.pitch * 0.55f, p.rig.yaw, 0) * Quaternion.Euler(0, 0, move.tilt * side);
            at = o + q * Quaternion.Euler(0, a * side, 0) * Vector3.forward * 0.36f;
            blade = q * Quaternion.Euler(0, b * side, 0) * Vector3.forward;
        }

        /// Called before the torso is twisted: moves the strike on and lands it.
        public void Advance()
        {
            float u = U, w = Weight;
            if (u >= 1)
            {
                knifeOut = false;
                Twist = Lean = 0;
                return;
            }
            float a = Sweep(move, u), side = move.right && move.left ? 0 : move.right ? 1 : -1;
            Twist = a * 0.36f * side * w;
            Lean = move.lean * w * (u > Wind ? 1 : -0.5f);
            if (!whoosh && u > Wind * 0.8f)
            {
                whoosh = true;
                Sfx.Play(Sfx.Swing, transform.position, 0.6f, knifeOut ? 1.35f : move.power > 1.5f ? 0.8f : Random.Range(0.95f, 1.1f));
            }
            if (!struck && u > 0.38f)
            {
                struck = true;
                if (knifeOut)
                    Strike(KnifeReach, 58, KnifeDamage * Player.Might, Style.Knife);
                else Strike(p.gun.Reach, p.gun.Arc * (move.power > 1.5f ? 1.25f : 1), p.gun.Damage * move.power, Style.Blade);
            }
        }

        void Strike(float reach, float arc, float damage, Style style)
        {
            Physics.SyncTransforms();
            Vector3 o = p.Chest, f = Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward;
            bool any = false, kill = false;
            int down = 0;
            foreach (var z in new List<Zombie>(Game.I.Alive))
            {
                Vector3 d = z.Core - o;
                if (Mathf.Abs(d.y) > 1.6f) continue;
                d.y = 0;
                float m = d.magnitude;
                if (m > reach || (m > 0.55f && Vector3.Angle(f, d) > arc)) continue;
                if (Physics.Linecast(o, z.Core, Layers.Walls, QueryTriggerInteraction.Ignore)) continue;
                Vector3 to = d.normalized, along = Quaternion.Euler(0, p.rig.yaw, 0) * Quaternion.Euler(0, 0,
                    move.tilt * (move.right ? 1 : -1)) * (move.right ? Vector3.left : Vector3.right);
                bool high = p.rig.pitch < -6 || Random.value < 0.18f;
                int at = high ? 2 : 1;
                if (!z.Low && (p.rig.pitch > 20 || z.Big && p.rig.pitch > 4))
                {
                    at = Random.value < 0.5f ? 6 : 10;
                    if (z.Gone(at)) at = 16 - at;
                    if (z.Gone(at)) at = 1;
                    high = false;
                }   // looking down: at the legs
                var part = z.bodies[at].GetComponent<Collider>();
                Vector3 mid = part.bounds.center - to * 0.09f;
                bool was = z.Alive;
                z.Take(new Blow { damage = damage * (high ? 0.7f : 1), point = mid, dir = to, along = along, range = m, part = part,
                    style = style, force = style == Style.Knife ? 10 : p.gun.S.force * move.power, finisher = move.power > 1.5f });
                any = true;
                if (was && !z.Alive)
                {
                    kill = true;
                    down++;
                    p.Splash(0.07f);
                    if (Hud.I) Hud.I.Lens(m < 1.5f ? 2 : 1);
                }
            }
            foreach (var c in Cover.All.ToArray())
            {
                Vector3 q = c.box.ClosestPoint(o + Vector3.down * 0.4f), e = Vector3.ProjectOnPlane(q - o, Vector3.up);
                if (c.Whole && e.magnitude < reach * 0.7f && Vector3.Angle(f, e) < arc * 0.6f)
                    c.Hit(damage * (c.gas ? 1 : 0.1f), q, f);
            }
            Gibs(o, f, reach);
            if (style == Style.Blade) Perks.Fired(p.gun);
            if (!any) return;
            p.gun.Landed(kill);
            p.rig.Shake(kill ? 0.32f : 0.18f);
            Game.I.Stop(kill ? 0.055f : 0.03f);
            if (down > 0 && move.power > 1.5f && Hud.I) Hud.I.Lines();
        }

        /// Pieces and bodies on the way are knocked about too.
        static void Gibs(Vector3 o, Vector3 f, float reach)
        {
            foreach (var c in Physics.OverlapSphere(o + f * reach * 0.6f + Vector3.down * 0.4f, reach * 0.5f,
                1 << Layers.Ragdoll | 1 << Layers.Debris))
            {
                Trap.Of(c)?.Hit(60, f);
                if (c.attachedRigidbody) c.attachedRigidbody.AddForce(f * 3 + Vector3.up * 2, ForceMode.Impulse);
            }
        }

        /// Both swords: resting, guarding, running with the blades behind her, or in the swing.
        public void Hold(float ready, bool guard, float draw)
        {
            var g = p.gun;
            float w = knifeOut ? 0 : Weight, u = U;
            guardNow = Mathf.MoveTowards(guardNow, guard && !Busy ? 1 : 0, Time.deltaTime * 9);
            float gd = Mathf.SmoothStep(0, 1, guardNow), breath = Mathf.Sin(Time.time * 2.1f) * 0.008f;
            foreach (bool r in new[] { true, false })
            {
                var blade = r ? g.bladeR : g.bladeL;
                float side = r ? 1 : -1;
                var arm = r ? p.right : p.left;
                bool hidden = !r && (Knife || p.Toss.Busy || Cart.Ridden);
                if (blade.gameObject.activeSelf == hidden) blade.gameObject.SetActive(!hidden);
                if (hidden) continue;
                Quaternion ahead = Quaternion.Euler(0, p.rig.yaw, 0), body = Quaternion.Euler(0, p.ModelYaw, 0);
                Vector3 V(float x, float y, float z) => new Vector3(x * side, y, z);
                Vector3 at = Vector3.Lerp(body * V(0.20f, -0.20f, -0.20f), ahead * V(0.215f, -0.27f + breath, r ? 0.12f : 0.17f), ready),
                    dir = Vector3.Slerp(body * V(0.28f, 0.10f, -1), ahead * V(r ? -0.02f : -0.16f, r ? 0.30f : 0.05f, 1), ready);
                at = Vector3.Lerp(at, Quaternion.Euler(p.rig.pitch * 0.5f, p.rig.yaw, 0) * V(0.09f, -0.09f, 0.27f), gd);
                dir = Vector3.Slerp(dir, ahead * V(-0.62f, 0.8f, 0.28f), gd);
                at += p.Chest;
                Vector3 top = Vector3.up;
                float s = Mathf.SmoothStep(0, 1, draw), f = p.FitWeight;
                var rest = r ? g.holster : g.holsterL;
                // A part goes in: one blade up in front of her, the free hand runs along it.
                if (f > 0 && r)
                {
                    at = Vector3.Lerp(at, p.Chest + ahead * new Vector3(0.24f, -0.06f, 0.24f), f);
                    dir = Vector3.Slerp(dir, ahead * new Vector3(-0.10f, 0.93f, 0.36f), f);
                }
                if (w > 0 && (r ? move.right : move.left))
                {
                    Swing(r, u, out var sa, out var sd);
                    Swing(r, u + 0.02f, out _, out var sn);
                    at = Vector3.Lerp(at, sa, w);
                    dir = Vector3.Slerp(dir, sd, w);
                    if (u > Wind && u < Cut) top = (sd - sn).normalized;
                }
                dir.Normalize();
                if (f > 0 && !r)
                {
                    // Runs from the guard to the tip; the second sword waits on her back.
                    var steel = g.bladeR;
                    float k = Mathf.InverseLerp(0.30f, 0.62f, p.FitClock);
                    Vector3 spot = steel.position + steel.forward * Mathf.Lerp(0.10f, 0.56f, k * k);
                    Vector3 lp = p.FitHand(at, spot);
                    p.left.fist = false;
                    Player.Solve(p.left, lp, ahead * new Vector3(0.75f, 0.45f, 0.4f), ahead * new Vector3(0.3f, 0, 1),
                        ahead * new Vector3(-0.8f, -1, 0));
                    if (k > 0 && k < 1) Fx.I.Glint(spot);
                    blade.SetPositionAndRotation(Vector3.Lerp(at, rest.position, Mathf.Clamp01(f * 1.5f)),
                        Quaternion.Slerp(Quaternion.LookRotation(dir, top), rest.rotation, Mathf.Clamp01(f * 1.5f)));
                    continue;
                }
                if (s < 1)
                {
                    at = Vector3.Lerp(rest.position, at, s) + ahead * V(0.10f, 0.10f, 0) * Mathf.Sin(Mathf.PI * s);
                    dir = Vector3.Slerp(rest.forward, dir, s).normalized;
                }
                Vector3 hilt = Player.Grip(arm, at, dir, ahead * V(0.8f, -1, -0.25f));
                var turn = Quaternion.LookRotation(dir, top);
                if (s < 1)
                {
                    float n = Mathf.Clamp01(s * 1.7f);
                    hilt = Vector3.Lerp(rest.position, hilt, n);
                    turn = Quaternion.Slerp(rest.rotation, turn, n);
                }
                blade.SetPositionAndRotation(hilt, turn);
            }
            float len = SwordLength * (1 + 0.13f * g.level[2]);
            if (!knifeOut)
            {
                slashR.Show(this, move.right, true, u, len, SwordTint);
                slashL.Show(this, move.left, false, u, len, SwordTint);
            }
        }

        float guardNow;
        Color SwordTint => p.gun.level[0] > 0 ? new Color(1, 0.42f, 0.45f) : new Color(1, 0.86f, 0.93f);

        public void HoldKnife()
        {
            float u = U, w = Weight;
            Vector3 home = sheath.position - sheath.forward * 0.05f, dir = -sheath.forward;
            Swing(false, u, out var sa, out var sd);
            Swing(false, u + 0.02f, out _, out var sn);
            Vector3 at = Vector3.Lerp(home, sa, w);
            dir = Vector3.Slerp(dir, sd, w).normalized;
            Vector3 top = u > Wind && u < Cut ? (sd - sn).normalized : Vector3.up;
            Vector3 hilt = Player.Grip(p.left, at, dir, Quaternion.Euler(0, p.rig.yaw, 0) * new Vector3(-0.8f, -0.6f, -0.4f));
            if (tanto.parent != transform) tanto.SetParent(transform, true);
            tanto.SetPositionAndRotation(hilt, Quaternion.LookRotation(dir, top));
            slashL.Show(this, true, false, u, KnifeLength, new Color(0.62f, 1, 0.9f));
            slashR.Hide();
        }

        public void Sheathe()
        {
            if (tanto.parent != sheath)
            {
                tanto.SetParent(sheath, false);
                tanto.localPosition = Vector3.zero;
                tanto.localRotation = Quaternion.identity;
                tanto.localScale = Vector3.one;
                if (slashL != null) slashL.Hide();
            }
            if (!p.gun.Blade && slashL != null)
            {
                slashL.Hide();
                slashR.Hide();
            }
        }

        /// The bright crescent behind a blade: sampled from the swing itself, so it is smooth at any frame rate.
        class Slash
        {
            const int N = 26;
            readonly Mesh mesh = new Mesh();
            readonly GameObject go;
            readonly Vector3[] v = new Vector3[N * 2];
            readonly Color[] c = new Color[N * 2];

            public Slash(Material m)
            {
                go = new GameObject("Slash");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mesh.MarkDynamic();
                var t = new int[(N - 1) * 6];
                for (int i = 0; i + 1 < N; i++)
                {
                    int q = i * 2, k = i * 6;
                    t[k] = q;
                    t[k + 1] = q + 1;
                    t[k + 2] = q + 3;
                    t[k + 3] = q;
                    t[k + 4] = q + 3;
                    t[k + 5] = q + 2;
                }
                mesh.vertices = v;
                mesh.uv = new Vector2[N * 2];
                mesh.triangles = t;
                go.SetActive(false);
            }

            public void Hide()
            {
                if (go && go.activeSelf) go.SetActive(false);
            }

            public void Show(Melee m, bool on, bool r, float u, float len, Color tint)
            {
                float fade = Mathf.InverseLerp(Cut + 0.24f, Cut, u);
                if (!on || u < Wind || fade <= 0)
                {
                    Hide();
                    return;
                }
                float head = Mathf.Min(u, Cut), tail = Mathf.Max(Wind, head - 0.30f);
                tail = Mathf.Lerp(head, tail, Mathf.Sqrt(fade));
                for (int i = 0; i < N; i++)
                {
                    float k = i / (N - 1f);
                    m.Swing(r, Mathf.Lerp(tail, head, k), out var at, out var d);
                    v[i * 2] = at + d * (len * Mathf.Lerp(0.80f, 0.34f, k));
                    v[i * 2 + 1] = at + d * (len * 1.12f);
                    var a = tint;
                    a.a = k * k * 0.85f * fade;
                    c[i * 2 + 1] = a;
                    a.a *= 0.25f;
                    c[i * 2] = a;
                }
                mesh.vertices = v;
                mesh.colors = c;
                mesh.bounds = new Bounds(m.transform.position, Vector3.one * 8);
                if (!go.activeSelf) go.SetActive(true);
            }
        }
    }
}
