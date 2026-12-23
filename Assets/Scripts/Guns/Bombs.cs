using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// A rice ball on its way.
    public class Bomb : MonoBehaviour
    {
        const float G = 14;
        Vector3 vel, spin;
        int kind, bounces;
        float born;

        /// Only the looks: a model without bodies and colliders.
        public static void Bare(GameObject g)
        {
            if (!g) return;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in g.GetComponentsInChildren<Rigidbody>()) Destroy(r);
        }

        public static void Throw(int kind, Vector3 from, Vector3 v)
        {
            var g = Stock.Make(Rice.All[kind].model, from);
            if (!g) return;
            Bare(g);
            var b = g.AddComponent<Bomb>();
            b.kind = kind;
            b.vel = v;
            b.born = Time.time;
            b.spin = new Vector3(Random.Range(300f, 600f), Random.Range(-200f, 200f), 0);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            vel += Vector3.down * (G * dt);
            Vector3 a = transform.position, b = a + vel * dt;
            transform.Rotate(spin * dt, Space.Self);
            if (Time.frameCount % 3 == 0) Fx.I.Glitter(b, Rice.All[kind].tint, 1, 0.4f);
            foreach (var z in Game.I.Alive)
                if ((z.Core - b).sqrMagnitude < (z.Big ? 1.2f : 0.36f) || (z.headBone.position - b).sqrMagnitude < 0.12f)
                {
                    transform.position = b;
                    if (kind == 0)
                        Go(b, Vector3.up);
                    else
                    {
                        // The rest slides down the front of whoever it hit.
                        Vector3 foot = z.Spot;
                        Hud.I?.Shout("ペチャ！", b + Vector3.up * 0.3f, 1.2f);
                        Go(foot, Vector3.up);
                    }
                    return;
                }
            if (Physics.Linecast(a, b, out var h, Layers.World, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y < 0.5f && bounces++ < 3)
                {
                    transform.position = h.point + h.normal * 0.08f;
                    vel = Vector3.Reflect(vel, h.normal) * 0.42f;
                    Sfx.Play(Sfx.Land, h.point, 0.4f, 1.7f);
                    return;
                }
                Go(h.point, h.normal);
                return;
            }
            transform.position = b;
            if (Time.time > born + 5) Destroy(gameObject);
        }

        void Go(Vector3 at, Vector3 normal)
        {
            Destroy(gameObject);
            switch (kind)
            {
                case 0:
                    Boom.At(at + Vector3.up * 0.25f, 3.7f, 20, 240, 95, null);
                    for (int i = 0; i < 26; i++) Fx.I.Dust(at + Vector3.up * 0.4f, 2.4f, 1, new Color(1, 1, 0.97f), 0.10f);
                    break;
                case 1: Fumes.Open(at); break;
                case 2: Goo.Spread(at); break;
                default: Decoy.Sit(at); break;
            }
        }
    }

    /// Wasabi in the air: everybody cries, runs blindly and into each other.
    public class Fumes : MonoBehaviour
    {
        const float R = 3.9f, Life = 6;
        float born, puff;

        public static void Open(Vector3 at)
        {
            var f = new GameObject("Wasabi").AddComponent<Fumes>();
            f.transform.position = at;
            f.born = Time.time;
            Fx.I.Dust(at, R, 40, new Color(0.60f, 0.92f, 0.32f), 0.8f);
            Fx.I.Ring(at + Vector3.up * 0.1f, 0.3f, R, 0.4f, new Color(0.65f, 1, 0.35f), true);
            Sfx.Play(Sfx.Spit, at, 1, 0.6f);
            Hud.I?.Shout("ツーン！！", at + Vector3.up * 1.4f, 2);
        }

        void Update()
        {
            float t = Time.time - born;
            if (t > Life)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 at = transform.position;
            if (Time.time > puff)
            {
                puff = Time.time + 0.09f;
                var o = Random.insideUnitCircle * R * 0.75f;
                Fx.I.Dust(at + new Vector3(o.x, Random.Range(0.1f, 1.1f), o.y), 0.8f, 2, new Color(0.62f, 0.90f, 0.34f, 0.8f), 0.75f);
            }
            foreach (var z in Game.I.Alive)
                if (!z.Big && (z.Spot - at).sqrMagnitude < R * R) z.Blind(3.4f);
        }
    }

    /// Mochi: whoever steps in stays in.
    public class Goo : MonoBehaviour
    {
        const float R = 2.5f, Life = 9;
        float born;
        readonly Dictionary<Zombie, LineRenderer[]> strings = new Dictionary<Zombie, LineRenderer[]>();
        static readonly Color White = new Color(1, 0.96f, 0.93f);

        public static void Spread(Vector3 at)
        {
            var g = Stock.Make("Puddle", at + Vector3.up * 0.01f);
            if (!g) return;
            g.name = "Mochi puddle";
            g.AddComponent<Goo>().born = Time.time;
            Fx.I.Dust(at, 2.6f, 20, White, 0.3f);
            Sfx.Play(Sfx.Splat, at, 1, 0.6f);
            Hud.I?.Shout("ベチョ！！", at + Vector3.up * 0.8f, 1.8f);
        }

        void Update()
        {
            float t = Time.time - born, s = Mathf.SmoothStep(0, 1, t / 0.25f) * Mathf.SmoothStep(0, 1, (Life - t) / 0.7f);
            if (t > Life)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = new Vector3(R * s, 1, R * s * (1 + 0.02f * Mathf.Sin(Time.time * 4)));
            Vector3 at = transform.position;
            foreach (var z in Game.I.Alive)
            {
                if (z.Big || (z.Spot - at).sqrMagnitude > R * R * 0.85f) continue;
                if (!strings.ContainsKey(z))
                {
                    strings[z] = new[] { Thread(), Thread(), Thread() };
                    Sfx.Play(Sfx.Splat, z.Spot, 0.6f, 1.5f);
                    if (Random.value < 0.4f) Hud.I?.Shout("ネバァ…", z.Core + Vector3.up * 0.4f, 1.1f);
                }
                z.Stick(0.35f);
            }
            foreach (var (z, l) in strings)
                for (int i = 0; i < 3; i++)
                {
                    bool on = z && z.Alive && s > 0.4f && z.Stuck;
                    l[i].enabled = on;
                    if (!on) continue;
                    Vector3 a = z.bodies[i == 0 ? 6 : i == 1 ? 10 : 0].position + Vector3.down * 0.06f,
                        b = z.Spot + new Vector3(Mathf.Sin(i * 2.4f) * 0.32f, 0.02f, Mathf.Cos(i * 2.4f) * 0.32f), m = (a + b) / 2;
                    m.y = b.y + (a.y - b.y) * 0.3f;
                    l[i].SetPosition(0, a);
                    l[i].SetPosition(1, m);
                    l[i].SetPosition(2, b);
                }
        }

        static readonly AnimationCurve Waist = new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.5f, 0.25f), new Keyframe(1, 1.6f));

        LineRenderer Thread()
        {
            var l = new GameObject("Thread").AddComponent<LineRenderer>();
            l.transform.SetParent(transform);
            l.sharedMaterial = Fx.I.puffMat;
            l.positionCount = 3;
            l.numCornerVertices = 3;
            l.widthCurve = Waist;
            l.widthMultiplier = 0.09f;
            l.startColor = l.endColor = White;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
            return l;
        }
    }

    /// The lucky cat waves, and nobody who is dead inside can walk past.
    public class Decoy : MonoBehaviour
    {
        public static Decoy Now { get; private set; }
        const float Life = 7.5f;
        float born, meow;
        Transform paw;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Zero() => Now = null;

        public static void Sit(Vector3 at)
        {
            var g = Stock.Make("Cat", at, Quaternion.Euler(0, Player.I.rig.yaw + 180, 0));
            if (!g) return;
            Bomb.Bare(g);
            var d = g.AddComponent<Decoy>();
            d.born = Time.time;
            d.paw = g.transform.Find("Paw");
            g.transform.localScale = Vector3.one * 3;
            if (Now) Destroy(Now.gameObject);
            Now = d;
            Fx.I.Glitter(at + Vector3.up * 0.4f, new Color(1, 0.86f, 0.35f), 36, 3);
            Sfx.Play(Sfx.Bell, at, 0.8f, 1.8f);
            Hud.I?.Shout("にゃーん♪", at + Vector3.up * 1.1f, 1.9f);
        }

        void Update()
        {
            float t = Time.time - born;
            if (paw) paw.localRotation = Quaternion.Euler(38 * Mathf.Sin(t * 8), 0, 0);
            transform.localScale = Vector3.one * (3 + (t > Life - 1.2f ? 0.35f * Mathf.Abs(Mathf.Sin(t * 16)) : 0));
            if (Time.time > meow)
            {
                meow = Time.time + 1.1f;
                Sfx.Play(Sfx.Meow, transform.position, 0.8f, Random.Range(0.9f, 1.15f));
                Fx.I.Glitter(transform.position + Vector3.up * 0.7f, new Color(1, 0.6f, 0.75f), 8, 1.6f);
            }
            if (t < Life) return;
            Boom.At(transform.position + Vector3.up * 0.3f, 4, 20, 260, 110, null);
            Fx.I.Glitter(transform.position + Vector3.up * 0.5f, new Color(1, 0.86f, 0.3f), 90, 8);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }

    /// A rice ball somebody had for lunch.
    public class Snack : MonoBehaviour
    {
        int kind;
        float born, floor;
        Vector3 vel;
        bool air = true;
        public Transform carrier;

        /// The simple kind is common, the cat is not.
        public static int Luck()
        {
            float r = Random.value;
            return r < 0.40f ? 0 : r < 0.62f ? 1 : r < 0.84f ? 2 : 3;
        }

        public static void Drop(Vector3 at, int kind = -1, float high = 4)
        {
            if (kind < 0) kind = Luck();
            var g = Stock.Make(Rice.All[kind].model, at);
            if (!g) return;
            Bomb.Bare(g);
            g.transform.localScale = Vector3.one * 1.5f;
            var s = g.AddComponent<Snack>();
            s.kind = kind;
            s.born = Time.time;
            s.floor = 0.02f;
            if (Physics.Raycast(at, Vector3.down, out var h, 40, Layers.World, QueryTriggerInteraction.Ignore))
                s.floor = h.point.y;
            s.vel = Random.insideUnitSphere * 1.2f + Vector3.up * high;
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time - born;
            var p = Player.I;
            Vector3 at = transform.position;
            if (carrier)
            {
                transform.position = carrier.position;
                floor = p.transform.position.y;
                return;
            }
            if (air)
            {
                vel += Vector3.down * (13 * dt);
                at += vel * dt;
                if (at.y < floor + 0.25f && vel.y < 0)
                {
                    air = false;
                    at.y = floor + 0.25f;
                }
            }
            else at.y = floor + 0.25f + 0.05f * Mathf.Sin(t * 3);
            float d = Vector3.Distance(p.transform.position + Vector3.up * 0.4f, at);
            if (!air && d < 2.2f && !p.Dead)
                at = Vector3.MoveTowards(at, p.transform.position + Vector3.up * 0.4f, (2.6f - d) * 5 * dt);
            transform.position = at;
            transform.rotation = Quaternion.Euler(0, t * 110, 0);
            if (t > 40) Destroy(gameObject);
            if (t < 0.35f || d > 0.75f || p.Dead) return;
            p.Toss.Found(kind, 1);
            var r = Rice.All[kind];
            Hud.I?.Toast($"+1  {r.jp}  {r.name}     G  hold and let go");
            Fx.I.Glitter(at, r.tint, 14, 2);
            Sfx.Play(Sfx.Pick, at, 0.6f, 1.3f);
            Destroy(gameObject);
        }
    }
}
