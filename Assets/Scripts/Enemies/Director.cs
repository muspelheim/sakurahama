using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Street
{
    /// The head of the holding in a robot made of vending machines. Slams and leaps like the manager, and adds what a machine can do:
    /// a volley of cans from above, a stream of coins that only a cover stops, and a sale that pulls everybody closer.
    public partial class Zombie
    {
        const float VolleyWind = 0.9f, CoinWind = 1.0f, CoinTime = 2.6f, PullWind = 0.7f, PullTime = 2.1f;
        float nextVolley, nextCoins, nextPull, coinAt;
        int fired_;
        Vector3 aimWay;
        public static int Volleys, Streams, Pulls, Shells;

        /// Something of his own to do now?
        bool Machine(Player p, Vector3 to, float dist, float off, float now, bool crawl)
        {
            if (now > nextCoins && dist > 4 && dist < 22 && Hands > 0 && Sees(p) && off < 60)
            {
                nextCoins = now + (phase >= 2 ? 9 : 14);
                Begin(Move.Coins, CoinWind + CoinTime + 0.7f);
                aimWay = to.normalized;
                fired_ = 0;
                Sfx.Play(Sfx.Ting, transform.position, 1, 0.6f);
                Shout(Core + Vector3.up * 1.6f, "お釣りです！！", 2.1f);
                Manga.I?.Say(Manga.Who.Boss, Part.hurl, 0.7f);
                return true;
            }
            if (now > nextVolley && dist > 3)
            {
                nextVolley = now + (phase >= 2 ? 7 : 11);
                Begin(Move.Volley, VolleyWind + 1.5f);
                fired_ = 0;
                if (!crawl) Act("Roar");
                Sfx.Play(Sfx.Pump, transform.position, 1, 0.6f);
                Shout(Core + Vector3.up * 1.6f, "全品発射！！", 2.1f);
                return true;
            }
            if (now > nextPull && dist > 4.5f && dist < 13 && !crawl && Hands > 0)
            {
                nextPull = now + (phase >= 1 ? 12 : 18);
                Begin(Move.Pull, PullWind + PullTime);
                Sfx.Play(Sfx.Slow, transform.position, 1, 0.7f);
                Shout(Core + Vector3.up * 1.6f, "吸引セール！！", 2.1f);
                Manga.I?.Say(Manga.Who.Boss, "СКИДКА СТО ПРОЦЕНТОВ! ПОДОЙДИТЕ БЛИЖЕ!", 0.8f);
                return true;
            }
            return false;
        }

        void Volley(Player p, float t)
        {
            Still();
            int n = 5 + phase * 2;
            if (t < VolleyWind || fired_ >= n) return;
            if (t < VolleyWind + fired_ * 0.13f) return;
            Volleys += fired_ == 0 ? 1 : 0;
            Vector3 her = p.transform.position, at = fired_ == 0 ? her
                : her + p.Velocity * (0.35f * fired_ % 1.2f) + Quaternion.Euler(0, fired_ * 137,
                0) * Vector3.forward * (1.2f + 0.55f * fired_);
            Vector3 from = bone[Chest].position + Vector3.up * 1.4f - transform.forward * 0.7f;
            Lob.Go("Can", from, at, 1.25f, 3.4f + 0.3f * fired_, 1.55f, 15, 3.2f);
            Fx.I.Dust(from, 0.8f, 5, new Color(1, 0.95f, 0.9f));
            Sfx.Play(Sfx.Can, from, 0.8f, 0.9f + 0.05f * fired_);
            fired_++;
        }

        void Coins(Player p, Vector3 to, float t, float now)
        {
            Still();
            Vector3 muzzle = Muzzle, want = p.Chest - muzzle;
            float turn = t < CoinWind ? 150 : 30 + 8 * phase;
            aimWay = Vector3.RotateTowards(aimWay, want.normalized, turn * Mathf.Deg2Rad * Time.deltaTime, 0).normalized;
            Turn(Vector3.ProjectOnPlane(aimWay, Vector3.up), 200);
            if (t < CoinWind)
            {
                Lane(transform.position, Vector3.ProjectOnPlane(aimWay, Vector3.up).normalized, 18, 0.35f);
                return;
            }
            if (t > CoinWind + CoinTime || now < coinAt) return;
            if (fired_++ == 0) Streams++;
            coinAt = now + 0.075f;
            Vector3 dir = (aimWay + Random.insideUnitSphere * 0.022f).normalized;
            float len = 26;
            bool wall = Physics.Raycast(muzzle, dir, out var h, len, Layers.World, QueryTriggerInteraction.Ignore);
            if (wall) len = h.distance;
            Vector3 d = p.Chest - muzzle;
            float far = Vector3.Dot(d, dir), miss = (d - dir * far).magnitude;
            if (far > 0 && far < len + 0.3f && miss < 0.5f && !p.Dodging)
                p.Hurt(4, transform.position);
            else if (wall)
            {
                Fx.I.Sparks(h.point, h.normal);
                Cover.Of(h.collider)?.Hit(7, h.point, dir);
            }
            Fx.I.Tracer(muzzle, muzzle + dir * len);
            Fx.I.Glitter(muzzle, new Color(1, 0.86f, 0.3f), 2, 3);
            if (fired_ % 2 == 0) Sfx.Play(Sfx.Ting, muzzle, 0.45f, Random.Range(1.5f, 2.1f));
            if (fired_ % 3 == 0) Sfx.Play(Sfx.Rifle, muzzle, 0.35f, 1.5f);
            foreach (var z in Game.I.Alive)
            {
                Vector3 o = z.Core - muzzle;
                float f = Vector3.Dot(o, dir);
                if (z == this || z.Big || z.Fallen || f < 0 || f > len || (o - dir * f).magnitude > 0.4f) continue;
                z.Fall(dir * 4 + Vector3.up * 2, 0.9f);
                break;
            }
        }

        Vector3 Muzzle => gone[7] ? bone[LArm + 2].position + transform.forward * 0.4f : cannon.position + transform.forward * 0.5f;

        void Pull(Player p, Vector3 to, float dist, float t)
        {
            Still();
            Turn(to, 120);
            if (t < PullWind) return;
            if (!done)
            {
                done = true;
                Pulls++;
            }
            if (Time.frameCount % 2 == 0)
            {
                var o = Random.insideUnitCircle.normalized * Random.Range(4f, 11f);
                Vector3 far = transform.position + new Vector3(o.x, Random.Range(0.2f, 2.5f), o.y);
                Fx.I.Streak(far, (Core - far) * 1.7f, new Color(0.7f, 0.95f, 1, 0.8f));
            }
            if (dist > 2.2f && !Cover.Between(transform.position, p.transform.position, 0))
                p.Push(-to.normalized * (44 * Time.deltaTime), 5.2f);
            foreach (var z in Game.I.Alive)
                if (!z.Big && !z.Low)
                    z.Push(Vector3.ProjectOnPlane(transform.position - z.transform.position,
                        Vector3.up).normalized * (22 * Time.deltaTime), 3);
            if (dist < 3.6f && t > PullWind + 0.5f || t > PullWind + PullTime - 0.1f && dist < 5)
            {
                Begin(Move.Slam, SlamWind + 1);
                Act("Slam");
                attackAt = Time.time + SlamWind / Pace;
                reach = 3.9f;
                Sfx.Play(Sfx.Ting, transform.position, 0.9f, 0.8f);
            }
        }

        /// The casing bursts, and everybody in the queue gets a free drink.
        void Unwrap(int k, Blow b)
        {
            Shells++;
            Vector3 at = bodies[k].worldCenterOfMass;
            for (int i = 0; i < 5; i++)
            {
                var g = Stock.Make("Can", at + Random.insideUnitSphere * 0.3f, Random.rotation);
                if (!g) break;
                g.layer = Layers.Debris;
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                var r = g.AddComponent<Rigidbody>();
                g.AddComponent<BoxCollider>().size = new Vector3(0.09f, 0.09f, 0.19f);
                r.mass = 0.4f;
                r.linearVelocity = Random.insideUnitSphere * 3 + Vector3.up * 4 + b.dir * 1.5f;
                r.angularVelocity = Random.insideUnitSphere * 20;
                Destroy(g, 9);
            }
            Fx.I.Glitter(at, new Color(0.55f, 0.9f, 1), 26, 5);
            Fx.I.Dust(at, 1.6f, 10, new Color(0.95f, 0.97f, 1));
            Sfx.Play(Sfx.Can, at, 1, 0.7f);
            if (Shells % 3 == 0) Game.I.Gift(at);
        }

        /// The clause on page forty: he leaves, the money leaves with him.
        void Eject()
        {
            Vector3 at = headBone.position + Vector3.up * 1.2f;
            for (int i = 0; i < 4; i++)
                Lob.Go("Can", Core, Spot + Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward * 3, 0.9f, 4, 1.2f, 0, 3);
            Game.I.Eject(at, transform.forward);
        }
    }

    /// Goes up, comes down where the circle is, and goes off.
    public class Lob : MonoBehaviour
    {
        Vector3 from, to;
        float time, high, radius, damage, born, puff;
        LineRenderer line;

        public static Lob Go(string model, Vector3 from, Vector3 to, float time, float high, float radius, float damage, float scale = 1)
        {
            var g = Stock.Make(model, from);
            if (!g) return null;
            Bomb.Bare(g);
            g.transform.localScale *= scale;
            if (Physics.Raycast(to + Vector3.up * 4, Vector3.down, out var h, 9, Layers.World, QueryTriggerInteraction.Ignore))
                to = h.point;
            var l = g.AddComponent<Lob>();
            l.from = from;
            l.to = to;
            l.time = time;
            l.high = high;
            l.radius = radius;
            l.damage = damage;
            l.born = Time.time;
            if (damage <= 0) return l;
            var m = l.line = new GameObject("Circle").AddComponent<LineRenderer>();
            m.sharedMaterial = Player.I.melee.slashMat;
            m.loop = true;
            m.positionCount = 28;
            m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.alignment = LineAlignment.TransformZ;
            m.transform.rotation = Quaternion.Euler(90, 0, 0);
            m.widthMultiplier = 0.08f;
            m.startColor = m.endColor = new Color(1, 0.25f, 0.2f, 0.95f);
            return l;
        }

        void Update()
        {
            float u = (Time.time - born) / time;
            Vector3 was = transform.position, at = Vector3.Lerp(from, to, u) + Vector3.up * (4 * high * u * (1 - u));
            transform.position = at;
            if ((at - was).sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(at - was) * Quaternion.Euler(0, 0, Time.time * 500);
            if (Time.time > puff)
            {
                puff = Time.time + 0.03f;
                Fx.I.Glitter(at, new Color(1, 0.7f, 0.3f), 1, 0.4f);
            }
            if (line)
            {
                float r = radius * Mathf.Lerp(1.5f, 1, u);
                for (int i = 0; i < 28; i++)
                {
                    float a = i / 28f * Mathf.PI * 2;
                    line.SetPosition(i, to + new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r));
                }
            }
            if (u < 1) return;
            var p = Player.I;
            Fx.I.Dust(to, 1.6f, 9, new Color(0.6f, 0.35f, 0.2f), 0.35f);
            Fx.I.Glitter(to + Vector3.up * 0.2f, new Color(1, 0.75f, 0.35f), 14, 5);
            Fx.I.Ring(to + Vector3.up * 0.1f, 0.2f, radius, 0.25f, new Color(1, 0.6f, 0.3f));
            Sfx.Play(Sfx.Boom, to, 0.45f, 1.7f);
            if (damage > 0)
            {
                Vector3 d = p.transform.position - to;
                if (new Vector2(d.x, d.z).magnitude < radius && Mathf.Abs(d.y) < 1.3f && !Cover.Between(to, p.transform.position, 40))
                    p.Hurt(damage, to);
                foreach (var z in Game.I.Alive.ToArray())
                    if (!z.Big && !z.Fallen && (z.Spot - to).sqrMagnitude < radius * radius) z.Fall(Vector3.up * 4 + (z.Spot - to), 1);
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (line) Destroy(line.gameObject);
        }
    }

    /// A golden parachute. It is what it is called.
    public class Payoff : MonoBehaviour
    {
        Zombie z;
        GameObject dome;
        float until, spark;

        public static void On(Zombie z)
        {
            var p = z.gameObject.AddComponent<Payoff>();
            p.z = z;
            p.until = Time.time + 26;
            p.dome = Stock.Make("Parachute", z.Core, default, z.anim.transform);
            if (p.dome) p.dome.transform.localPosition = Vector3.up * 1.35f;
        }

        void Update()
        {
            if (!z || !z.Alive)
            {
                if (dome) Destroy(dome);
                Vector3 at = z ? z.Core : transform.position;
                for (int i = 0; i < 3; i++) Game.I.Gift(at + Random.insideUnitSphere * 0.4f);
                Game.I.Pay(3000);
                Fx.I.Glitter(at, new Color(1, 0.85f, 0.3f), 90, 7);
                Manga.I?.Say(Manga.Who.Mio, "Парашют оставьте. Это вещдок. И премия.", 1);
                Destroy(this);
                return;
            }
            if (dome && !z.Airborne)
            {
                Destroy(dome);
                Manga.I?.Say(Manga.Who.Boss, "ТАКСИ! НА КАЙМАНЫ!", 1);
            }
            if (Time.time > spark)
            {
                spark = Time.time + 0.2f;
                Fx.I.Glitter(z.Core, new Color(1, 0.88f, 0.35f), 4, 1.2f);
            }
            if (Time.time < until) return;
            Fx.I.Dust(z.Spot, 2.2f, 16, new Color(1, 0.9f, 0.5f));
            Game.I.Dismiss(z);
            Manga.I?.Say(Manga.Who.Voice, "Директор улетел на острова. Через год напишет книгу о лидерстве.", 1);
        }
    }
}
