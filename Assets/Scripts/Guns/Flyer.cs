using System;
using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Whatever flies by itself: hungry carps, fireworks, a very small express train, a blade of ice, a stamp from the head office.
    public class Flyer : MonoBehaviour
    {
        public Vector3 v;
        public float damage = 50, radius = 0.45f, life = 3, blast, homing, wiggle, spin, force = 30;
        /// How many it goes through before it is used up.
        public int pierce = 1;
        public Style style = Style.Bullet;
        public Color trail = Color.clear;
        /// Every zombie touched; the end of the flight.
        public Action<Zombie> touch;
        public Action<Vector3> end;
        public bool ghost;   // goes through walls
        float born, puff;
        Zombie prey;
        readonly List<Zombie> done = new List<Zombie>();

        public static Flyer Go(string model, Vector3 at, Vector3 v, float scale = 1)
        {
            var rot = v.sqrMagnitude > 0.01f ? Quaternion.LookRotation(v, Mathf.Abs(v.normalized.y) > 0.95f ? Vector3.forward : Vector3.up)
                : Quaternion.identity;
            var g = model == null ? new GameObject("Flyer") : Stock.Make(model, at, rot);
            if (!g) g = new GameObject("Flyer");
            Bomb.Bare(g);
            g.transform.SetPositionAndRotation(at, rot);
            g.transform.localScale *= scale;
            var f = g.AddComponent<Flyer>();
            f.v = v;
            f.born = Time.time;
            return f;
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time - born;
            if (dt <= 0) return;
            Vector3 at = transform.position;
            if (homing > 0)
            {
                if (!prey || !prey.Alive || done.Contains(prey)) prey = Seek(at);
                if (prey) v = Vector3.RotateTowards(v, (prey.Core - at).normalized * v.magnitude, homing * Mathf.Deg2Rad * dt, 0);
            }
            Vector3 step = v * dt;
            if (!ghost && Physics.Raycast(at, v.normalized, out var h, step.magnitude + 0.05f, Layers.World,
                QueryTriggerInteraction.Ignore))
            {
                Cover.Of(h.collider)?.Hit(damage * 0.3f, h.point, v.normalized);
                End(h.point + h.normal * 0.1f);
                return;
            }
            at += step;
            transform.position = at;
            var face = Quaternion.LookRotation(v, Mathf.Abs(v.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
            transform.rotation = face * Quaternion.Euler(0, wiggle * Mathf.Sin(t * 22), spin * t);
            if (trail.a > 0 && Time.time > puff)
            {
                puff = Time.time + 0.02f;
                Fx.I.Glitter(at - v.normalized * 0.15f, trail, 2, 0.5f);
            }
            var all = Game.I.Alive;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue;
                var z = all[i];
                if (done.Contains(z)) continue;
                float r = radius + (z.Big ? 0.8f : 0.28f);
                Vector3 d = z.Core - at;
                if (new Vector2(d.x, d.z).sqrMagnitude > r * r || Mathf.Abs(d.y) > 0.8f + radius + (z.Big ? 1.2f : 0)) continue;
                done.Add(z);
                if (damage > 0) Perks.Echo(z, damage, at - v * 0.05f, style, force);
                touch?.Invoke(z);
                if (--pierce > 0) continue;
                End(at);
                return;
            }
            if (t > life) End(at);
        }

        Zombie Seek(Vector3 at)
        {
            Zombie best = null;
            float score = 1e9f;
            foreach (var z in Game.I.Alive)
            {
                Vector3 d = z.Core - at;
                float s = d.magnitude * (1.6f - Vector3.Dot(d.normalized, v.normalized));
                if (s >= score || d.magnitude > 26 || done.Contains(z)) continue;
                score = s;
                best = z;
            }
            return best;
        }

        void End(Vector3 at)
        {
            Destroy(gameObject);
            if (blast > 0) Boom.At(at, blast, 0, damage * 1.4f, damage * 0.6f, null);
            end?.Invoke(at);
        }
    }
}
