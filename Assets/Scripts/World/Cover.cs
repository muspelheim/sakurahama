using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// Something to hide behind: stops spit, flying cones, shock waves and claws until it falls apart. The gas bottles do the opposite.
    public class Cover : MonoBehaviour
    {
        public static readonly List<Cover> All = new List<Cover>();
        public float toughness = 150;
        public bool low = true, gas;
        public BoxCollider box;
        public NavMeshObstacle carve;
        public Rigidbody[] pieces;
        public static int Broken;
        Renderer[] looks;
        Vector3[] at;
        Quaternion[] rot;
        float hp, fuse = -1, wobble, hiss;
        bool broken;
        Vector3 lean;

        public bool Whole => !broken;
        public Vector3 Middle => box.transform.TransformPoint(box.center);

        void Awake()
        {
            at = new Vector3[pieces.Length];
            rot = new Quaternion[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                at[i] = pieces[i].transform.localPosition;
                rot[i] = pieces[i].transform.localRotation;
            }
            hp = toughness;
            looks = GetComponentsInChildren<Renderer>(true);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Cover Of(Collider c) => c ? c.GetComponentInParent<Cover>() : null;
        /// How thick it is along 'dir' from a point on its face.
        public float Deep(Vector3 face, Vector3 dir) => box.Raycast(new Ray(face + dir * 4, -dir), out var h, 4) ? 4 - h.distance : 0.6f;

        /// Is one of them in the way at knee height? It takes the damage instead of her.
        public static bool Between(Vector3 from, Vector3 to, float damage)
        {
            from += Vector3.up * 0.42f;
            to += Vector3.up * 0.42f;
            if (!Physics.Linecast(from, to, out var h, Layers.World, QueryTriggerInteraction.Ignore)) return false;
            if (h.collider.gameObject.layer != Layers.Thin) return true;
            var c = Of(h.collider);
            if (!c || c.gas) return false;
            c.Hit(damage, h.point, (to - from).normalized);
            return true;
        }

        /// The one she could duck behind, within reach.
        public static Cover Near(Vector3 me, float within)
        {
            Cover best = null;
            foreach (var c in All)
            {
                if (c.broken || c.gas) continue;
                float d = Vector3.Distance(c.box.ClosestPoint(me + Vector3.up * 0.4f), me + Vector3.up * 0.4f);
                if (d < within)
                {
                    within = d;
                    best = c;
                }
            }
            return best;
        }

        /// Everything that is not nailed down within a circle breaks.
        public static void Smash(Vector3 at, float r, float damage)
        {
            foreach (var c in All.ToArray())
                if (!c.broken)
                {
                    Vector3 q = c.box.ClosestPoint(at);
                    if ((q - at).sqrMagnitude < r * r) c.Hit(damage, q, (c.Middle - at).normalized);
                }
        }

        public void Hit(float damage, Vector3 point, Vector3 dir)
        {
            if (broken) return;
            hp -= damage;
            wobble = 1;
            lean = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(dir, Vector3.up).normalized);
            if (hp > 0)
            {
                if (damage > 10) Sfx.Play(Sfx.Land, point, 0.5f, Random.Range(1.2f, 1.6f));
                return;
            }
            if (gas)
            {
                if (fuse < 0) Light(0.45f);
                return;
            }
            Break(dir * Mathf.Clamp(damage * 0.03f, 1.5f, 6) + Vector3.up * 2.5f);
        }

        public void Light(float seconds)
        {
            if (broken || fuse > 0) return;
            fuse = Time.time + seconds;
            Sfx.Play(Sfx.Crackle, Middle, 1, 1.4f);
            if (Hud.I) Hud.I.Shout("シューッ…", Middle + Vector3.up * 0.8f, 1);
        }

        public void Break(Vector3 v)
        {
            if (broken) return;
            broken = true;
            Broken++;
            box.enabled = false;
            if (carve) carve.enabled = false;
            Pose(0);
            Vector3 m = Middle;
            Sfx.Play(Sfx.Clang, m, 0.7f, 0.6f);
            Sfx.Play(Sfx.Land, m, 1, 0.7f);
            Fx.I.Dust(m + Vector3.down * 0.3f, 1.8f, 12, new Color(0.93f, 0.88f, 0.80f), 0.35f);
            if (!gas && Hud.I) Hud.I.Shout("ガシャーン！", m + Vector3.up * 0.6f, 1.5f);
            foreach (var p in pieces)
            {
                foreach (var c in p.GetComponents<Collider>()) c.enabled = true;
                p.isKinematic = false;
                p.linearVelocity = v * Random.Range(0.5f, 1.2f) + (p.worldCenterOfMass - m) * 3 + Random.insideUnitSphere * 1.2f;
                p.angularVelocity = Random.insideUnitSphere * 8;
            }
        }

        /// The city service works at night and never sleeps.
        public void Restore()
        {
            fuse = -1;
            hp = toughness;
            if (!broken) return;
            broken = false;
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                p.isKinematic = true;
                foreach (var c in p.GetComponents<Collider>()) c.enabled = false;
                p.gameObject.SetActive(true);
                p.transform.localPosition = at[i];
                p.transform.localRotation = rot[i];
            }
            box.enabled = true;
            if (carve) carve.enabled = true;
            Fx.I.Dust(Middle, 1.2f, 6, Color.white, 0.25f);
        }

        void Pose(float a)
        {
            var q = Quaternion.AngleAxis(a, transform.InverseTransformDirection(lean));
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].transform.localRotation = q * rot[i];
                pieces[i].transform.localPosition = q * at[i];
            }
        }

        /// A table right in front of the lens is not a cover, it is a wall: whatever is that near is not drawn.
        void LateUpdate()
        {
            var p = Player.I;
            if (!p || !p.rig) return;
            Vector3 eye = p.rig.transform.position;
            foreach (var r in looks)
            {
                bool hide = low && r.bounds.SqrDistance(eye) < 0.9f * 0.9f;
                if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
            }
        }

        void Update()
        {
            if (broken) return;
            if (fuse > 0)
            {
                if (Time.time > hiss)
                {
                    hiss = Time.time + 0.05f;
                    Fx.I.Sparks(Middle + Vector3.up * 0.5f, Vector3.up);
                }
                if (Time.time > fuse)
                {
                    Vector3 m = Middle;
                    Break(Vector3.up * 9);
                    foreach (var p in pieces) p.gameObject.SetActive(false);
                    Boom.At(m, 4.3f, 38, 260, 110, null);
                    return;
                }
            }
            if (wobble > 0)
            {
                wobble = Mathf.Max(0, wobble - Time.deltaTime * 2.6f);
                Pose(wobble > 0 ? 4.5f * wobble * Mathf.Sin(Time.time * 38) + 3 * wobble : 0);
            }
        }
    }

    /// One explosion for everybody: gas bottles, bellies, the boss's deliveries.
    public static class Boom
    {
        public static void At(Vector3 at, float r, float her, float near, float far, Zombie self)
        {
            var p = Player.I;
            Fx.I.Blast(at, r * 1.05f);
            if (Hud.I)
            {
                Hud.I.Shout("ドカーン！！", at + Vector3.up * 0.8f, 2.1f);
                Hud.I.Lines();
            }
            float d = Vector3.Distance(p.transform.position + Vector3.up * 0.6f, at);
            p.rig.Shake(Mathf.Clamp01(1.1f - d / 16) * 0.8f);
            if (her > 0 && d < r && !Physics.Linecast(at + Vector3.up * 0.15f, p.Chest, Layers.World, QueryTriggerInteraction.Ignore))
            {
                if (p.Dodging) Manga.I?.Cool();
                p.Hurt(Mathf.Lerp(her, her * 0.3f, d / r), at);
            }
            foreach (var z in new List<Zombie>(Game.I.Alive))
            {
                if (z == self || !z) continue;
                Vector3 o = z.Core - at;
                float m = o.magnitude;
                if (m > r + z.Girth) continue;
                Vector3 dir = (o.normalized + Vector3.up * 0.4f).normalized;
                float u = Mathf.Clamp01(m / r);
                bool close = m < r * 0.55f;
                z.Take(new Blow { damage = Mathf.Lerp(near, far, u) * (z.Big ? 1.4f : 1) * Perks.Now.blast,
                    point = z.Core - o.normalized * 0.1f, dir = dir, along = Vector3.right, range = m,
                    part = z.bodies[1].GetComponent<Collider>(), style = Style.Shot, hole = 0.03f, force = 90 });
                if (!z.Alive || z.Big) continue;
                if (close) z.Rip(at);
                z.Fall(Vector3.ProjectOnPlane(dir, Vector3.up).normalized * Mathf.Lerp(8, 3, u)
                    + Vector3.up * Mathf.Lerp(5.5f, 2.5f, u), 1.2f);
            }
            foreach (var c in Cover.All.ToArray())
            {
                if (!c.Whole) continue;
                float m = Vector3.Distance(c.Middle, at);
                if (m > r + 0.4f) continue;
                if (c.gas)
                    c.Light(Random.Range(0.12f, 0.35f));
                else c.Hit(Mathf.Lerp(320, 90, m / r), c.Middle, (c.Middle - at).normalized);
            }
            Loose.Push(at, r * 1.2f, Vector3.up * 5, 6);
        }
    }

    /// Things that only lie about: cones, bins, bodies, shells. They fly when something heavy happens.
    public static class Loose
    {
        static readonly Collider[] near = new Collider[96];

        public static void Push(Vector3 at, float r, Vector3 lift, float outward)
        {
            int n = Physics.OverlapSphereNonAlloc(at, r, near, 1 << Layers.Debris | 1 << Layers.Ragdoll, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var b = near[i].attachedRigidbody;
                if (!b || b.isKinematic) continue;
                Vector3 d = b.worldCenterOfMass - at;
                float k = Mathf.Clamp01(1.15f - d.magnitude / r);
                b.AddForce((d.normalized * outward + lift) * k, ForceMode.VelocityChange);
                b.AddTorque(Random.insideUnitSphere * (6 * k), ForceMode.VelocityChange);
            }
        }

        /// Feet in a hurry.
        public static void Kick(Vector3 at, Vector3 v)
        {
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.25f, 0.42f, near, 1 << Layers.Debris, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var b = near[i].attachedRigidbody;
                if (!b || b.isKinematic || b.mass < 0.3f || b.linearVelocity.sqrMagnitude > v.sqrMagnitude * 0.8f) continue;
                b.AddForce(v * 1.15f + Vector3.up * 1.3f, ForceMode.VelocityChange);
                b.AddTorque(Random.insideUnitSphere * 5, ForceMode.VelocityChange);
                Sfx.Play(Sfx.Land, at, 0.4f, Random.Range(1.4f, 1.9f));
            }
        }
    }

    /// A cone, a crate, a bin or a whole vending machine on its way to her.
    public class Junk : MonoBehaviour
    {
        public static int Flying { get; private set; }
        const float G = 12;
        Vector3 vel, spin;
        float hurt, born, size;
        bool air, big;
        Rigidbody rb;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Zero() => Flying = 0;

        public static Junk Take(Transform hand, int which)
        {
            var list = Game.I.junk;
            if (list == null || which >= list.Length || !list[which]) return null;
            var g = Instantiate(list[which], hand.position, hand.rotation);
            g.SetActive(true);
            var j = g.AddComponent<Junk>();
            j.rb = g.GetComponent<Rigidbody>();
            j.rb.isKinematic = true;
            j.big = which == 3;
            foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            j.size = j.big ? 0.95f : 0.30f;
            j.hand = hand;
            j.born = Time.time;
            return j;
        }

        Transform hand;

        public void Fly(Vector3 to, float speed, float damage)
        {
            hand = null;
            air = true;
            Flying++;
            hurt = damage;
            born = Time.time;
            Vector3 d = to - transform.position;
            float t = Mathf.Clamp(new Vector2(d.x, d.z).magnitude / speed, 0.25f, 1.6f);
            vel = new Vector3(d.x / t, d.y / t + 0.5f * G * t, d.z / t);
            spin = Random.onUnitSphere * (big ? 240 : 620);
        }

        public void Drop(Vector3 v)
        {
            hand = null;
            if (air)
            {
                air = false;
                Flying--;
            }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            rb.isKinematic = false;
            rb.linearVelocity = v;
            rb.angularVelocity = Random.insideUnitSphere * 9;
            Destroy(gameObject, 9);
            enabled = false;
        }

        void OnDestroy()
        {
            if (air) Flying--;
        }

        void LateUpdate()
        {
            if (hand)
            {
                transform.position = hand.position + Vector3.up * (big ? 1.1f : 0.12f);
                if (!big) transform.rotation = hand.rotation;
                return;
            }
            if (!air)
            {
                if (Time.time > born + 5) Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            vel += Vector3.down * (G * dt);
            Vector3 a = transform.position, b = a + vel * dt;
            transform.position = b;
            transform.Rotate(spin * dt, Space.World);
            var p = Player.I;
            if (big)
            {
                if (Physics.SphereCast(a, 0.5f, vel.normalized, out var w, vel.magnitude * dt + 0.1f, Layers.Walls,
                    QueryTriggerInteraction.Ignore) || b.y < 0.6f)
                {
                    Crash(new Vector3(b.x, 0, b.z));
                    return;
                }
            }
            else if (Physics.Linecast(a, b, out var h, Layers.World, QueryTriggerInteraction.Ignore))
            {
                var c = Cover.Of(h.collider);
                if (c)
                {
                    c.Hit(30, h.point, vel.normalized);
                    if (Hud.I) Hud.I.Shout("ガンッ！", h.point + Vector3.up * 0.3f, 1.1f);
                }
                Sfx.Play(Sfx.Clang, h.point, 0.5f, 1.3f);
                transform.position = h.point + h.normal * 0.15f;
                Drop(Vector3.Reflect(vel, h.normal) * 0.35f);
                return;
            }
            if (!p.Dead && (Vector3.Distance(b, p.Chest) < size + 0.22f
                || Vector3.Distance(b, p.transform.position + Vector3.up * 0.6f) < size + 0.2f))
            {
                bool safe = p.Dodging;
                p.Hurt(hurt, a - vel.normalized);
                if (!safe)
                {
                    if (big)
                    {
                        Crash(b);
                        return;
                    }
                    if (Hud.I) Hud.I.Shout("ゴンッ！", b + Vector3.up * 0.3f, 1.4f);
                    Drop(-vel * 0.25f + Vector3.up * 2);
                }
            }
        }

        /// The delivery has arrived.
        void Crash(Vector3 at)
        {
            var p = Player.I;
            Fx.I.Dust(at, 3.2f, 22, new Color(0.92f, 0.88f, 0.82f), 0.5f);
            Fx.I.Glitter(at + Vector3.up * 0.7f, new Color(0.6f, 0.9f, 1), 40, 5);
            Sfx.Play(Sfx.Boom, at, 0.9f, 1.15f);
            Sfx.Play(Sfx.Can, at, 1, 0.8f);
            if (Hud.I) Hud.I.Shout("ガッシャーン！！", at + Vector3.up * 1.2f, 2.2f);
            p.rig.Shake(Mathf.Clamp01(0.8f - Vector3.Distance(at, p.transform.position) / 14));
            if (Vector3.Distance(at, p.transform.position) < 2.1f && !p.Dodging && !Cover.Between(at, p.transform.position, 400))
                p.Hurt(hurt * 0.6f, at);
            Cover.Smash(at + Vector3.up * 0.4f, 1.9f, 999);
            foreach (var z in Game.I.Alive)
                if (!z.Big && (z.Spot - at).sqrMagnitude < 4) z.Fall((z.Spot - at).normalized * 4 + Vector3.up * 3, 1);
            Loose.Push(at, 3, Vector3.up * 4, 3);
            transform.position = at + Vector3.up * 0.7f;
            Drop(new Vector3(vel.x, 0, vel.z) * 0.25f + Vector3.up * 2.5f);
        }
    }
}
