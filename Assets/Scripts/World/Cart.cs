using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// A supermarket cart: one wheel squeaks, no brakes, eleven metres a second. Everybody in front of it learns to fly.
    public class Cart : MonoBehaviour
    {
        public static readonly List<Cart> All = new List<Cart>();
        public static Cart Ridden { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Zero() => Ridden = null;
        public Transform[] wheels;
        public Transform grip;   // the middle of the handlebar
        public const float Top = 11.5f;
        const float Ahead = 0.86f;
        public float Speed { get; private set; }
        public float Yaw { get; private set; }
        Vector3 loose;
        float spin, squeak, tilt, crashed = -9;
        readonly Dictionary<Zombie, float> hit = new Dictionary<Zombie, float>();

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            if (Ridden == this) Ridden = null;
        }

        void Start() => Handle.On(gameObject, 1.7f, new Vector3(0, 0.5f, 0), () => Ridden ? null : "RIDE", () => Take());

        public static void Restock(int want)
        {
            All.RemoveAll(c => !c);
            for (int tries = 0; All.Count < want && tries < 40; tries++)
            {
                var at = new Vector3(Random.Range(-4.4f, 4.4f), 0,
                    Mathf.Clamp(Player.I.transform.position.z + Random.Range(-22f, 22f), -44, 44));
                if (!NavMesh.SamplePosition(at, out var h, 1, NavMesh.AllAreas)) continue;
                if (Physics.CheckSphere(h.position + Vector3.up * 0.8f, 0.6f, Layers.World)
                    || (h.position - Player.I.transform.position).magnitude < 5
                    || All.Exists(c => (c.transform.position - h.position).sqrMagnitude < 100))
                    continue;
                Stock.Make("Cart", h.position, Quaternion.Euler(0, Random.Range(0, 360), 0));
            }
        }

        public void Take()
        {
            if (Ridden || Time.time < crashed + 0.6f) return;
            Ridden = this;
            Speed = 1;
            loose = Vector3.zero;
            Yaw = Player.I.rig.yaw;
            Sfx.Play(Sfx.Clang, transform.position, 0.5f, 1.3f);
            Hud.I?.Toast("W  faster     MOUSE  steer     E  let it go into the crowd");
        }

        /// She hops off, the cart does not stop.
        public void Off()
        {
            if (Ridden != this) return;
            Ridden = null;
            loose = Quaternion.Euler(0, Yaw, 0) * Vector3.forward * (Speed > 2.5f ? Speed + 2.5f : 0);
            if (Speed > 5) Hud.I?.Shout("いってらっしゃい！", transform.position + Vector3.up * 1.2f, 1.5f);
        }

        /// The player's velocity while she rides.
        public Vector3 Drive(Vector2 mv, float dt)
        {
            var p = Player.I;
            float ease = Speed / Top;
            Yaw = Mathf.MoveTowardsAngle(Yaw, p.rig.yaw, Mathf.Lerp(260, 105, ease) * dt);
            Speed = mv.y > 0.1f ? Mathf.MoveTowards(Speed, Top * Perks.Now.walk, Mathf.Lerp(7, 3.4f, ease) * dt)
                : Mathf.MoveTowards(Speed, 0, (mv.y < -0.1f ? 13 : 2.2f) * dt);
            Vector3 f = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, me = p.transform.position;
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(Mathf.DeltaAngle(Yaw, p.rig.yaw) * 0.16f * ease, -9, 9), 1 - Mathf.Exp(-6 * dt));
            if (Physics.SphereCast(me + Vector3.up * 0.55f, 0.32f, f, out var h, Ahead + 0.35f + Speed * dt,
                Layers.World, QueryTriggerInteraction.Ignore))
            {
                var c = Cover.Of(h.collider);
                if (c && Speed > 5)
                {
                    Cover.Smash(h.point, 0.9f, 999);
                    Speed *= 0.8f;
                    p.rig.Shake(0.4f);
                }
                else if (Speed > 6)
                {
                    Crash(h.point, h.normal);
                    return Vector3.zero;
                }
                else Speed = Mathf.Min(Speed, Mathf.Max(0, (h.distance - 0.75f) * 6));
            }
            Ram(me + f * Ahead, f, Speed);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, me + f * Ahead, 1 - Mathf.Exp(-40 * dt)),
                Quaternion.Euler(0, Yaw, -tilt));
            Roll(Speed, dt);
            return f * Speed;
        }

        void Crash(Vector3 at, Vector3 normal)
        {
            Ridden = null;
            crashed = Time.time;
            loose = Vector3.Reflect(Quaternion.Euler(0, Yaw, 0) * Vector3.forward, normal) * Speed * 0.35f;
            Player.I.rig.Shake(0.8f);
            Sfx.Play(Sfx.Clang, at, 1, 0.6f);
            Sfx.Play(Sfx.Boom, at, 0.4f, 1.8f);
            Fx.I.Sparks(at, normal);
            Fx.I.Dust(at, 1.6f, 14, new Color(1, 0.97f, 0.93f));
            Loose.Push(at, 3, Vector3.up * 3, 3);
            Hud.I?.Shout("ガッシャーン！！", at + Vector3.up * 0.6f, 2.2f);
            Speed = 0;
        }

        /// Everybody in the way.
        void Ram(Vector3 at, Vector3 f, float v)
        {
            if (v < 2.6f) return;
            var all = Game.I.Alive;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue;
                var z = all[i];
                Vector3 d = z.Spot - at;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0;
                if (d.magnitude > (z.Big ? 1.5f : 0.95f) || Vector3.Dot(d, f) < -0.5f) continue;
                if (hit.TryGetValue(z, out float was) && Time.time < was + 0.8f) continue;
                hit[z] = Time.time;
                Vector3 side = Vector3.Cross(Vector3.up, f) * Mathf.Sign(Vector3.Dot(d, Vector3.Cross(Vector3.up, f)) + 0.01f);
                bool was2 = z.Alive;
                z.Take(new Blow { damage = v * 13 * Player.Might * Perks.Now.damage, point = z.Core, dir = f, along = Vector3.right,
                    range = 3, part = z.bodies[1].GetComponent<Collider>(), style = Style.Shot, hole = 0.01f, force = 20 + v * 3 });
                if (z.Alive && !z.Big) z.Fall(f * v * 0.85f + side * 2 + Vector3.up * (2.4f + v * 0.25f), 1.5f);
                Sfx.Play(Sfx.Clang, z.Core, 0.8f, Random.Range(0.8f, 1.1f));
                Hud.I?.Shout(Random.value < 0.5f ? "ドガッ！！" : "お会計！！", z.Core + Vector3.up * 0.5f, 1.6f);
                if (Ridden == this)
                {
                    Player.I.rig.Shake(0.25f);
                    Player.I.gun.Landed(was2 && !z.Alive);
                }
                Speed *= z.Big ? 0.2f : 0.95f;
            }
            foreach (var t in Trap.All.ToArray())
                if (t && (t.transform.position - at).sqrMagnitude < 0.8f) t.Hit(999, f);
        }

        void Roll(float v, float dt)
        {
            spin += v / 0.06f * Mathf.Rad2Deg * dt;
            foreach (var w in wheels)
                if (w) w.localRotation = Quaternion.Euler(spin, 0, 0);
            if (v < 0.6f || Time.time < squeak) return;
            squeak = Time.time + Mathf.Lerp(0.5f, 0.16f, v / Top);
            Sfx.Play(Sfx.Step, transform.position, 0.35f, 2.2f + 0.3f * Random.value);
            if (v > 7) Fx.I.Dust(transform.position, 0.5f, 2, new Color(1, 0.97f, 0.93f, 0.7f), 0.25f);
        }

        void Update()
        {
            if (Ridden == this || loose.sqrMagnitude < 0.04f) return;
            float dt = Time.deltaTime, v = loose.magnitude;
            Vector3 f = loose / v, at = transform.position;
            if (Physics.SphereCast(at + Vector3.up * 0.55f, 0.3f, f, out var h, 0.35f + v * dt, Layers.World,
                QueryTriggerInteraction.Ignore))
            {
                var c = Cover.Of(h.collider);
                if (c && v > 5)
                    Cover.Smash(h.point, 0.9f, 999);
                else
                {
                    Sfx.Play(Sfx.Clang, at, 0.7f, 0.8f);
                    loose = Vector3.ProjectOnPlane(Vector3.Reflect(loose, h.normal), Vector3.up) * 0.35f;
                    return;
                }
            }
            at += loose * dt;
            if (Physics.Raycast(at + Vector3.up, Vector3.down, out var g, 3, Layers.World, QueryTriggerInteraction.Ignore))
                at.y = g.point.y;
            transform.position = at;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(f), 300 * dt);
            Ram(at, f, v);
            Roll(v, dt);
            loose = f * Mathf.MoveTowards(v, 0, 1.6f * dt);
        }
    }
}
