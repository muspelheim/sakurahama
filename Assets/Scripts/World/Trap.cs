using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// Things that wait for somebody to come close: a pot of ramen, a pufferfish with an opinion, a crate of fireworks. Shoot them, throw them or lure zombies to them.
    public class Trap : MonoBehaviour
    {
        public enum What { Ramen, Fugu, Fireworks }
        public What what;
        public Transform body;
        public static readonly List<Trap> All = new List<Trap>();
        bool held, gone;
        float puffAt = -1, armed;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Taken() => held = true;

        public void Landed()
        {
            held = false;
            armed = Time.time + 0.2f;
        }

        /// A few new ones every wave, away from her and from each other.
        public static void Restock(int want)
        {
            All.RemoveAll(t => !t);
            for (int tries = 0; All.Count < want && tries < 60; tries++)
            {
                var at = new Vector3(Random.Range(-4.6f, 4.6f), 0, Random.Range(-44f, 44f));
                if (!NavMesh.SamplePosition(at, out var h, 1, NavMesh.AllAreas)) continue;
                at = h.position;
                if ((at - Player.I.transform.position).sqrMagnitude < 36 || All.Exists(t => (t.transform.position - at).sqrMagnitude < 64)
                    || Physics.CheckSphere(at + Vector3.up * 0.6f, 0.45f, Layers.World))
                    continue;
                Put((What)Random.Range(0, 3), at);
            }
        }

        public static Trap Put(What w, Vector3 at)
        {
            var g = Stock.Make(w == What.Ramen ? "Ramen" : w == What.Fugu ? "Fugu" : "Rockets", at + Vector3.up * 0.05f,
                Quaternion.Euler(0, Random.Range(0, 360), 0));
            return g ? g.GetComponent<Trap>() : null;
        }

        public static Trap Of(Collider c) => c ? c.GetComponentInParent<Trap>() : null;

        public void Hit(float damage, Vector3 dir)
        {
            if (gone || held && damage < 500) return;
            gone = true;
            Vector3 at = transform.position + Vector3.up * 0.15f;
            Destroy(gameObject);
            switch (what)
            {
                case What.Ramen: Broth.Spill(at); break;
                case What.Fugu: Burst(at); break;
                default: Salute.Start(at); break;
            }
        }

        static void Burst(Vector3 at)
        {
            Boom.At(at, 3.2f, 22, 250, 110, null);
            for (int i = 0; i < 14; i++)
            {
                Vector3 d = Quaternion.Euler(0, i * 25.7f, 0) * Vector3.forward;
                Fx.I.Tracer(at + d * 0.3f + Vector3.up * 0.4f, at + d * 3.2f + Vector3.up * 0.6f);
            }
            Hud.I?.Shout("フグッ！！", at + Vector3.up * 0.8f, 2);
        }

        void Update()
        {
            if (held || gone || what != What.Fugu) return;
            if (puffAt < 0)
            {
                if (Time.time < armed) return;
                foreach (var z in Game.I.Alive)
                    if ((z.Spot - transform.position).sqrMagnitude < 1.5f * 1.5f)
                    {
                        puffAt = Time.time;
                        Sfx.Play(Sfx.Jump, transform.position, 1, 0.5f);
                        Hud.I?.Shout("ぷくーっ", transform.position + Vector3.up * 0.8f, 1.4f);
                        break;
                    }
                return;
            }
            float t = Time.time - puffAt;
            if (body) body.localScale = Vector3.one * (1 + 1.6f * Mathf.SmoothStep(0, 1, t / 0.35f) + 0.08f * Mathf.Sin(t * 50));
            if (t > 0.5f) Hit(999, Vector3.up);
        }
    }

    /// A lake of ramen: nobody stays on their feet in it, and she glides through.
    public class Broth : MonoBehaviour
    {
        const float R = 3, Life = 14;
        float born;
        readonly Dictionary<Zombie, float> fell = new Dictionary<Zombie, float>();

        public static void Spill(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var h, 6, Layers.World, QueryTriggerInteraction.Ignore))
                at = h.point;
            var g = Stock.Make("Broth", at + Vector3.up * 0.012f, Quaternion.Euler(0, Random.Range(0, 360), 0));
            if (!g) return;
            g.AddComponent<Broth>().born = Time.time;
            Sfx.Play(Sfx.Splat, at, 1, 0.7f);
            Sfx.Play(Sfx.Can, at, 0.7f, 0.6f);
            Fx.I.Dust(at, 2.4f, 26, new Color(1, 0.93f, 0.82f, 0.7f), 0.6f);
            Hud.I?.Shout("ジャバーッ！！", at + Vector3.up, 1.8f);
        }

        void Update()
        {
            float t = Time.time - born, s = Mathf.SmoothStep(0, 1, t / 0.4f) * Mathf.SmoothStep(0, 1, (Life - t) / 1.2f);
            if (t > Life)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = new Vector3(R * s, 1, R * s);
            if (Time.frameCount % 9 == 0)
            {
                var o = Random.insideUnitCircle * R * 0.7f;
                Fx.I.Dust(transform.position + new Vector3(o.x, 0.1f, o.y), 0.3f, 1, new Color(1, 1, 1, 0.35f), 0.5f);
            }
            foreach (var z in Game.I.Alive)
            {
                if (z.Big || z.Fallen || (z.Spot - transform.position).sqrMagnitude > R * R * 0.75f * s) continue;
                if (fell.TryGetValue(z, out float was) && Time.time < was + 2.6f) continue;
                fell[z] = Time.time;
                Vector3 v = z.transform.forward * 3.4f + Vector3.up * 1.6f;
                z.Fall(v, 1.4f, z.Spot + Vector3.up * 0.1f, z.transform.forward * 26);
                Sfx.Play(Sfx.Swing, z.Spot, 0.6f, 1.5f);
                if (Random.value < 0.5f) Hud.I?.Shout("ツルッ！", z.Spot + Vector3.up, 1.3f);
            }
        }
    }

    /// The whole crate goes up at once.
    public class Salute : MonoBehaviour
    {
        int left;
        float next;
        static readonly Color[] Colours = { new Color(1, 0.45f, 0.5f), new Color(1, 0.85f, 0.35f), new Color(0.5f, 0.9f, 1),
            new Color(0.75f, 0.6f, 1) };

        public static void Start(Vector3 at, int rockets = 14)
        {
            var s = new GameObject("Salute").AddComponent<Salute>();
            s.transform.position = at + Vector3.up * 0.3f;
            s.left = rockets;
            Hud.I?.Shout("たーまやー！！", at + Vector3.up * 1.4f, 2.2f);
            Sfx.Play(Sfx.Crackle, at, 1, 1);
            Boom.At(at, 2, 10, 120, 50, null);
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.11f;
            if (left-- <= 0)
            {
                Destroy(gameObject);
                return;
            }
            Rocket(transform.position, Quaternion.Euler(-Random.Range(20f, 60f), Random.Range(0, 360f), 0) * Vector3.forward * 12, 85);
        }

        public static Flyer Rocket(Vector3 at, Vector3 v, float damage)
        {
            var f = Flyer.Go("Rocket", at, v);
            var c = Colours[Random.Range(0, 4)];
            f.damage = 0;
            f.homing = 320;
            f.trail = c;
            f.life = 2.2f;
            f.radius = 0.3f;
            f.end = p =>
            {
                Boom.At(p, 2.1f, 0, damage * 1.3f, damage * 0.6f, null);
                Fx.I.Glitter(p, c, 46, 6);
            };
            Sfx.Play(Sfx.Jump, at, 0.7f, Random.Range(1.4f, 1.9f));
            return f;
        }
    }
}
