using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// One kind of rice ball that should not be eaten.
    public class Rice
    {
        public string model, jp, name, tip;
        public Color tint;
        public static readonly Rice[] All =
        {
            new Rice { model = "Onigiri", jp = "ツナマヨ爆弾", name = "TUNA MAYO", tip = "взрывается", tint = new Color(1, 0.62f, 0.35f) },
            new Rice { model = "Wasabi", jp = "わさび", name = "WASABI", tip = "все плачут и бегут вслепую",
                tint = new Color(0.62f, 0.95f, 0.36f) },
            new Rice { model = "Mochi", jp = "もち", name = "MOCHI", tip = "приклеивает к земле", tint = new Color(1, 0.80f, 0.88f) },
            new Rice { model = "Cat", jp = "招き猫", name = "LUCKY CAT", tip = "все идут гладить кота", tint = new Color(1, 0.86f, 0.35f) },
        };
    }

    /// Her left hand: rice grenades, and everything in the street that is not nailed down. Hold G to see the arc, T to pick up and throw.
    public class Toss : MonoBehaviour
    {
        public readonly int[] Rice_ = new int[4];
        public int Kind { get; private set; }
        public int Total => Rice_[0] + Rice_[1] + Rice_[2] + Rice_[3];
        public float FoundAt { get; private set; } = -9;
        /// What she carries over her head.
        public Transform Held { get; private set; }
        public bool Aiming => winding || Held;
        public bool Busy => Weight > 0.02f;
        /// How much the left arm belongs to the throw.
        public float Weight { get; private set; }
        /// Something worth throwing lies within reach.
        public Transform Handy { get; private set; }

        Player p;
        bool winding, heavy;
        float swing = -9, lookAt, wound;
        GameObject shown;
        int shownKind = -1;
        LineRenderer arc, ring;
        const float Swing = 0.30f, G = 14, Speed = 14.5f;
        float U => (Time.time - swing) / Swing;

        void Start() => p = GetComponent<Player>();

        public void Found(int kind, int n)
        {
            Rice_[kind] = Mathf.Clamp(Rice_[kind] + n, 0, 9);
            FoundAt = Time.time;
            if (Rice_[Kind] == 0) Kind = kind;
        }

        /// The next kind she still has.
        public void Next(int step)
        {
            for (int i = 1; i <= 4; i++)
            {
                int k = (Kind + step * i + 8) % 4;
                if (Rice_[k] == 0) continue;
                Kind = k;
                break;
            }
        }

        public void Cancel()
        {
            winding = false;
            if (Held) Release(Vector3.up);
        }

        /// From the player's Update while she may act.
        public void Step(bool free)
        {
            if (Time.time > lookAt)
            {
                lookAt = Time.time + 0.12f;
                Handy = Held || !free ? null : Find();
            }
            if (!free)
            {
                winding = false;
                return;
            }
            if (Held)
            {
                if (Controls.Grab || Controls.Fire || Controls.Pin) Hurl();
                return;
            }
            if (Controls.Grab && Handy)
            {
                Lift(Handy);
                return;
            }
            if (winding && Controls.Cycle != 0) Next(Controls.Cycle);
            if (Controls.Pin && !winding && U > 1)
            {
                if (Total == 0)
                {
                    if (Controls.PinDown) Hud.I?.Toast("NO ONIGIRI LEFT     zombies drop them");
                    return;
                }
                if (Rice_[Kind] == 0) Next(1);
                winding = true;
                wound = Time.time;
            }
            else if (winding && !Controls.Pin)
            {
                winding = false;
                Throw();
            }
        }

        Vector3 Hand => p.left.hand.position;

        /// Where the throw goes: a little above the crosshair, like a girl who has seen baseball on TV.
        Vector3 Aim(float speed)
        {
            var q = Quaternion.Euler(p.rig.pitch - 13, p.rig.yaw, 0);
            return q * Vector3.forward * speed + Vector3.ProjectOnPlane(p.Velocity, Vector3.up) * 0.35f;
        }

        Vector3 From => p.Chest + Quaternion.Euler(0, p.rig.yaw, 0) * new Vector3(-0.12f, 0.22f, 0.30f);

        void Throw()
        {
            if (Rice_[Kind] == 0) return;
            Rice_[Kind]--;
            Bomb.Throw(Kind, From, Aim(Speed));
            swing = Time.time;
            Sfx.Play(Sfx.Swing, transform.position, 0.6f, 1.2f);
            if (Rice_[Kind] == 0) Next(1);
        }

        static readonly Collider[] near = new Collider[48];

        /// Cones, crates, bins, traps, and arms and legs that nobody needs any more.
        Transform Find()
        {
            Vector3 me = transform.position + Vector3.up * 0.4f, f = Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward;
            Transform best = null;
            float score = 9;
            void Try(Transform t, Vector3 at)
            {
                Vector3 d = at - me;
                float y = d.y;
                d.y = 0;
                float m = d.magnitude;
                if (m > 1.9f || Mathf.Abs(y) > 1.2f) return;
                float s = m - (m > 0.3f ? 0.9f * Vector3.Dot(d / m, f) : 0.9f);
                if (s >= score) return;
                score = s;
                best = t;
            }
            int n = Physics.OverlapSphereNonAlloc(me, 2, near, 1 << Layers.Debris, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var b = near[i].attachedRigidbody;
                if (b && b.mass >= 0.5f && b.mass <= 20 && !b.isKinematic) Try(b.transform, b.worldCenterOfMass);
            }
            foreach (var g in Gib.All)
                if (g && g.Root) Try(g.transform, g.Root.position);
            return best;
        }

        float size;
        Gib limb;
        Vector3 offset;

        void Lift(Transform t)
        {
            Held = t;
            Handy = null;
            limb = t.GetComponent<Gib>();
            if (limb) limb.Hold(true);
            Vector3 mid = Vector3.zero;
            int n = 0;
            foreach (var b in t.GetComponentsInChildren<Rigidbody>())
            {
                if (!b.isKinematic) b.linearVelocity = b.angularVelocity = Vector3.zero;
                b.isKinematic = true;
                b.interpolation = RigidbodyInterpolation.None;
                mid += b.worldCenterOfMass;
                n++;
            }
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
            var body = t.GetComponent<Rigidbody>();
            size = limb ? 0.22f : body ? Mathf.Clamp(t.GetComponentInChildren<Renderer>().bounds.extents.magnitude, 0.2f, 0.6f) : 0.3f;
            offset = limb ? t.InverseTransformPoint(mid / Mathf.Max(1, n)) : body ? body.centerOfMass : Vector3.zero;
            t.GetComponent<Trap>()?.Taken();
            Sfx.Play(Sfx.Pick, transform.position, 0.5f, 0.8f);
            Hud.I?.Toast(limb ? "THROW IT BACK     T  or  LMB" : "THROW     T  or  LMB");
        }

        void Release(Vector3 v)
        {
            var t = Held;
            Held = null;
            if (!t) return;
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var b in t.GetComponentsInChildren<Rigidbody>())
            {
                b.isKinematic = false;
                b.linearVelocity = v;
            }
            if (limb) limb.Hold(false);
        }

        void Hurl()
        {
            var t = Held;
            Held = null;
            swing = Time.time;
            Sfx.Play(Sfx.Swing, transform.position, 0.9f, 0.8f);
            Vector3 v = Aim(19);
            // Straight at what is under the crosshair, if there is something.
            Vector3 to = p.rig.AimPoint - From;
            if (to.magnitude < 24 && Vector3.Dot(to, p.rig.Forward) > 0)
            {
                float time = Mathf.Max(0.12f, to.magnitude / 19);
                v = to / time + Vector3.up * (0.5f * Missile.G * time);
            }
            Missile.Launch(t, limb, offset, From, v, size);
            limb = null;
        }

        /// The left arm, after everything else has been posed. True = the arm is taken.
        public void Pose()
        {
            float u = U, want = winding || Held || u < 1 ? 1 : 0;
            Weight = Mathf.MoveTowards(Weight, want, Time.deltaTime * Clock.Haste * (want > 0 ? 9 : 6));
            Show();
            if (Weight <= 0) return;
            Quaternion yaw = Quaternion.Euler(0, p.rig.yaw, 0);
            Vector3 up = p.Chest + yaw * (Held ? new Vector3(-0.24f, 0.44f, 0.02f) : new Vector3(-0.27f, 0.26f, -0.16f)),
                fwd = p.Chest + yaw * new Vector3(-0.02f, 0.10f, 0.46f), low = p.Chest + yaw * new Vector3(0.10f, -0.26f, 0.24f);
            float k = u < 1 ? Mathf.SmoothStep(0, 1, u / 0.45f) : 0, l = u < 1 ? Mathf.SmoothStep(0, 1, (u - 0.45f) / 0.55f) : 0;
            Vector3 at = Vector3.Lerp(Vector3.Lerp(up, fwd, k), low, l),
                fingers = yaw * Vector3.Slerp(new Vector3(0, 1, -0.35f), new Vector3(0.1f, -0.25f, 1), k).normalized,
                palm = yaw * Vector3.Slerp(new Vector3(0, 0.35f, 1), new Vector3(0.1f, -1, -0.25f), k).normalized;
            at = Vector3.Lerp(Hand, at, Mathf.SmoothStep(0, 1, Weight));
            p.left.fist = false;
            Player.Solve(p.left, at, fingers, palm, yaw * new Vector3(-1, -0.2f, -0.4f));
            if (shown)
                shown.transform.SetPositionAndRotation(Hand + fingers * 0.09f + palm * 0.05f, yaw * Quaternion.Euler(-20, 200, 0));
            if (Held)
            {
                var q = limb ? yaw * Quaternion.Euler(0, 0, 80 + 6 * Mathf.Sin(Time.time * 7)) : yaw * Quaternion.Euler(8, 25, 6);
                Held.rotation = Quaternion.Slerp(Held.rotation, q, 1 - Mathf.Exp(-12 * Time.deltaTime));
                Vector3 goal = Hand + Vector3.up * (size * 0.55f + 0.03f) - Held.rotation * offset;
                Held.position = Vector3.Lerp(Held.position, goal, 1 - Mathf.Exp(-26 * Time.deltaTime));
            }
        }

        /// The rice ball in her hand and the arc in front of her.
        void Show()
        {
            bool on = winding && p && !p.Dead;
            if (on && shownKind != Kind || !on && shown)
            {
                if (shown) Destroy(shown);
                shown = null;
                shownKind = -1;
                if (on)
                {
                    shownKind = Kind;
                    shown = Stock.Make(Rice.All[Kind].model, Hand);
                    Bomb.Bare(shown);
                }
            }
            bool draw = on && Time.time > wound + 0.12f;
            if (draw && !arc)
            {
                arc = Line("Arc", 26);
                ring = Line("Landing", 32);
                ring.loop = true;
                ring.alignment = LineAlignment.TransformZ;
                ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            if (arc && arc.enabled != draw) arc.enabled = ring.enabled = draw;
            if (!draw) return;
            Vector3 at = From, v = Aim(Speed), end = at;
            int n = 0;
            for (; n < 26; n++)
            {
                arc.SetPosition(n, at);
                Vector3 to = at + v * 0.055f;
                v += Vector3.down * (G * 0.055f);
                end = to;
                if (Physics.Linecast(at, to, out var h, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    end = h.point;
                    break;
                }
                at = to;
            }
            for (int i = n; i < 26; i++) arc.SetPosition(i, end);
            var c = Rice.All[Kind].tint;
            arc.startColor = new Color(c.r, c.g, c.b, 0.15f);
            arc.endColor = ring.startColor = ring.endColor = new Color(c.r, c.g, c.b, 0.95f);
            float r = 0.55f + 0.06f * Mathf.Sin(Time.time * 9);
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * 6.2832f;
                ring.SetPosition(i, end + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r));
            }
        }

        LineRenderer Line(string n, int count)
        {
            var l = new GameObject(n).AddComponent<LineRenderer>();
            l.sharedMaterial = p.melee.slashMat;
            l.positionCount = count;
            l.widthMultiplier = 0.045f;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }
    }

    /// Whatever she threw: a cone, a crate, a pufferfish or somebody's own leg.
    public class Missile : MonoBehaviour
    {
        public const float G = 11;
        Vector3 vel, spin, offset;
        float size, mass, born;
        Gib limb;
        int hits;
        readonly List<Zombie> done = new List<Zombie>();

        public static void Launch(Transform t, Gib limb, Vector3 offset, Vector3 from, Vector3 v, float size)
        {
            if (!t) return;
            var m = t.gameObject.AddComponent<Missile>();
            m.vel = v;
            m.limb = limb;
            m.offset = offset;
            m.size = size;
            m.born = Time.time;
            var b = t.GetComponent<Rigidbody>();
            m.mass = limb ? 5 : b ? b.mass : 4;
            m.spin = Vector3.Cross(Vector3.up, v.normalized) * 620 + Random.insideUnitSphere * 120;
            t.position = from - t.rotation * offset;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            vel += Vector3.down * (G * dt);
            Vector3 a = transform.TransformPoint(offset), b = a + vel * dt;
            transform.position += b - a;
            transform.RotateAround(b, spin.normalized, spin.magnitude * dt);
            foreach (var z in new List<Zombie>(Game.I.Alive))
            {
                if (done.Contains(z)) continue;
                Vector3 d = z.Core - b;
                float r = size + (z.Big ? 0.9f : 0.42f);
                if (d.sqrMagnitude > r * r && (z.headBone.position - b).sqrMagnitude > (size + 0.2f) * (size + 0.2f)) continue;
                done.Add(z);
                Hit(z, b);
                if (++hits > 1 || z.Big)
                {
                    Land(-vel * 0.2f + Vector3.up * 2.4f);
                    return;
                }
                vel *= 0.7f;
            }
            if (Physics.Linecast(a, b, out var h, Layers.World, QueryTriggerInteraction.Ignore))
            {
                Cover.Of(h.collider)?.Hit(40, h.point, vel.normalized);
                Sfx.Play(Sfx.Land, h.point, 0.7f, 1);
                transform.position += h.point + h.normal * 0.2f - b;
                Land(Vector3.Reflect(vel, h.normal) * 0.35f);
            }
            else if (Time.time > born + 4) Land(vel);
        }

        void Hit(Zombie z, Vector3 at)
        {
            Vector3 dir = vel.normalized;
            bool own = limb && limb.owner == z;
            float dmg = (45 + mass * 5 + vel.magnitude * 1.5f) * Player.Might * (own ? 5 : 1);
            var trap = GetComponent<Trap>();
            Sfx.Play(limb ? Sfx.Splat : Sfx.Clang, at, 0.9f, 0.9f);
            Fx.I.Sparks(at, -dir);
            z.Take(new Blow { damage = dmg, point = z.Core, dir = dir, along = Vector3.right, range = 5,
                part = z.bodies[own ? 2 : 1].GetComponent<Collider>(), style = Style.Shot, hole = 0.01f, force = 30 + mass * 4 });
            if (z.Alive && !z.Big)
                z.Fall(Vector3.ProjectOnPlane(dir, Vector3.up) * (4 + mass * 0.25f) + Vector3.up * 2.4f, 1.2f);
            if (own)
            {
                Hud.I?.Shout("返品！！", at + Vector3.up * 0.5f, 2);
                Manga.I?.Say(Manga.Who.Mio, "Вы обронили. Чек не нужен.", 1);
                Player.I.Fury.Add(0.12f);
            }
            else Hud.I?.Shout(limb ? "ペチン！！" : "ゴンッ！！", at + Vector3.up * 0.4f, 1.6f);
            trap?.Hit(999, dir);
        }

        void Land(Vector3 v)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var r in GetComponentsInChildren<Rigidbody>())
            {
                r.isKinematic = false;
                r.linearVelocity = v;
                r.angularVelocity = Random.insideUnitSphere * 8;
            }
            if (limb) limb.Hold(false);
            GetComponent<Trap>()?.Landed();
            Destroy(this);
        }
    }
}
