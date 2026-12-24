using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// Whoever walks with her: a shiba by day, a soda machine by night. Nobody eats a dog, and nobody can eat a machine.
    public abstract class Buddy : MonoBehaviour
    {
        public static Buddy I { get; private set; }
        public static int Fetched, Tripped, Served;

        protected NavMeshAgent nav;
        protected Player P => Player.I;
        protected Vector3 Her => Player.I.transform.position;
        protected float Far => Vector3.ProjectOnPlane(Her - transform.position, Vector3.up).magnitude;
        protected float speed;
        float nextPath;

        public static Buddy Call(bool night)
        {
            var g = Stock.Make(night ? "Jihan" : "Shiba", Player.I.transform.position - Player.I.rig.Forward * 1.6f);
            if (!g) return null;
            I = night ? (Buddy)g.AddComponent<Jihan>() : g.AddComponent<Shiba>();
            Fetched = Tripped = Served = 0;
            return I;
        }

        protected virtual void Awake()
        {
            if (NavMesh.SamplePosition(transform.position, out var h, 4, -1)) transform.position = h.position;
            nav = gameObject.AddComponent<NavMeshAgent>();
            nav.radius = 0.25f;
            nav.height = 0.6f;
            nav.angularSpeed = 620;
            nav.acceleration = 26;
            nav.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            nav.areaMask = Town.Ground;   // ladders are for people
        }

        protected void Go(Vector3 to, float v)
        {
            nav.speed = v;
            if (Time.time < nextPath || !nav.isOnNavMesh) return;
            nextPath = Time.time + 0.15f;
            nav.SetDestination(to);
        }

        protected void Halt()
        {
            nav.speed = 0;
            nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 20 * Time.deltaTime);
        }

        protected void Face(Vector3 at, float rate = 300)
        {
            Vector3 d = Vector3.ProjectOnPlane(at - transform.position, Vector3.up);
            if (d.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), rate * Time.deltaTime);
        }

        /// Lost her: appears behind her back, as good companions do.
        protected void Keep(float within)
        {
            bool lost = Far > within || Mathf.Abs(Her.y - transform.position.y) > 2.2f && P.Grounded && Far < 4;
            if (!lost) return;
            Vector3 at = Her - Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.forward * 5;
            if (!NavMesh.SamplePosition(at, out var h, 3, -1) && !NavMesh.SamplePosition(Her, out h, 2, -1)) return;
            nav.Warp(h.position);
            Fx.I.Dust(h.position, 0.5f, 6, new Color(1, 0.97f, 0.92f), 0.25f);
        }

        protected virtual void OnDestroy()
        {
            if (I == this) I = null;
        }
    }

    /// Fetches parts, trips zombies, barks at whoever sneaks up, digs up lunch.
    public class Shiba : Buddy
    {
        Transform trunk, head, tail, mouth;
        readonly Transform[] leg = new Transform[4];
        readonly Quaternion[] rest = new Quaternion[4];
        float phase, sit, dig, digEnd = -9, nextDig, nextTrip, nextBark, nextLook, happy = -9, petAt = -99, wantSit;
        Component prize;
        bool holds;
        Zombie victim;
        Vector3 trunkAt;

        protected override void Awake()
        {
            base.Awake();
            trunk = transform.Find("Trunk");
            head = trunk.Find("Head");
            tail = trunk.Find("Tail");
            mouth = head.Find("Mouth");
            trunkAt = trunk.localPosition;
            string[] names = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 0; i < 4; i++) leg[i] = trunk.Find(names[i]);
            nextDig = Time.time + 25;
            nextTrip = Time.time + 8;
            Handle.On(gameObject, 1.3f, Vector3.up * 0.4f, () => Time.time > petAt + 25 && !victim && !holds && Calm ? "PET" : null, Pet);
        }

        static bool Calm
        {
            get
            {
                foreach (var z in Game.I.Alive)
                    if ((z.Spot - Player.I.transform.position).sqrMagnitude < 49) return false;
                return true;
            }
        }

        void Pet()
        {
            petAt = happy = Time.time;
            P.Heal(12);
            P.Fury.Add(0.08f);
            Fx.I.Glitter(head.position + Vector3.up * 0.2f, new Color(1, 0.55f, 0.7f), 16, 1.6f);
            Bark(1.25f);
            Hud.I?.Shout("よしよし", head.position + Vector3.up * 0.35f, 1.2f);
            Manga.I?.Say(Manga.Who.Mio, Lines.Pick(Lines.Pet), 0.7f);
        }

        void Bark(float pitch)
        {
            Sfx.Play(Sfx.Bark, transform.position, 0.8f, pitch);
            head.localRotation *= Quaternion.Euler(-22, 0, 0);
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            if (dt <= 0 || P.Dead) return;
            Keep(28);
            bool busy = Trip(now) || Fetch(now) || Dig(now);
            if (!busy)
            {
                Vector3 heel = Her + Quaternion.Euler(0, P.rig.yaw, 0) * new Vector3(-1.25f, 0, -0.7f);
                float d = Vector3.Distance(heel, transform.position);
                bool still = now < happy + 1.6f || d < 0.7f || Far < 1.9f && P.Velocity.magnitude < 0.6f;
                if (still)
                {
                    Halt();
                    Face(now < happy + 1.6f ? Her : Her + Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.forward * 6, 240);
                    wantSit += dt;
                }
                else
                {
                    wantSit = 0;
                    Go(heel, Mathf.Clamp(d * 2.6f, 2, 8.6f));
                }
                Warn(now);
            }
            else wantSit = 0;
            Animate(dt, now);
        }

        /// Between the legs of the nearest one, at full speed.
        bool Trip(float now)
        {
            if (!victim)
            {
                if (now < nextTrip || holds || now < digEnd) return false;
                nextTrip = now + 0.4f;
                float best = 6.5f;
                foreach (var z in Game.I.Alive)
                {
                    if (z.Low || z.Big || z.Riding || z.Golden || z.Fallen) continue;
                    float d = Vector3.Distance(z.transform.position, Her);
                    if (d >= best || d < 1.2f) continue;
                    best = d;
                    victim = z;
                }
                if (!victim) return false;
                Bark(1.5f);
            }
            if (!victim.Alive || victim.Low || Vector3.Distance(victim.transform.position, Her) > 12)
            {
                victim = null;
                nextTrip = now + 2;
                return false;
            }
            Go(victim.transform.position, 9.5f);
            Vector3 to = victim.transform.position - transform.position;
            if (to.magnitude > 0.75f) return true;
            Tripped++;
            victim.Fall(to.normalized * 2.4f + Vector3.up * 2.4f, 1.3f);
            Hud.I?.Shout("ワンッ！！", victim.Core, 1.5f);
            Bark(1.1f);
            Sfx.Play(Sfx.Land, transform.position, 0.6f, 1.2f);
            victim = null;
            nextTrip = now + Random.Range(6f, 9f);
            return true;
        }

        /// Weapon parts and lunch that lie too far away.
        bool Fetch(float now)
        {
            if (!prize)
            {
                holds = false;
                if (now < nextLook) return false;
                nextLook = now + 0.7f;
                float best = 32;
                foreach (var l in FindObjectsByType<Loot>(FindObjectsSortMode.None)) Consider(l, ref best);
                foreach (var l in FindObjectsByType<Snack>(FindObjectsSortMode.None)) Consider(l, ref best);
                if (!prize) return false;
            }
            Vector3 at = prize.transform.position;
            if (!holds)
            {
                if (Vector3.Distance(at, Her) < 2.4f)
                {
                    prize = null;
                    return false;
                }
                Go(at, 8.6f);
                if (Vector3.ProjectOnPlane(at - transform.position, Vector3.up).magnitude > 0.7f) return true;
                holds = true;
                Carry(mouth);
                Hud.I?.Shout("パクッ", mouth.position + Vector3.up * 0.3f, 1);
                Sfx.Play(Sfx.Pick, at, 0.4f, 0.9f);
                return true;
            }
            Go(Her, 7.8f);
            if (Far > 1.7f) return true;
            Carry(null);
            holds = false;
            prize = null;
            Fetched++;
            happy = now;
            Bark(1.3f);
            nextLook = now + 1.5f;
            return true;
        }

        void Consider(Component c, ref float best)
        {
            float mine = Vector3.Distance(c.transform.position, transform.position), her = Vector3.Distance(c.transform.position, Her);
            if (her < 4.5f || mine > best || c.transform.position.y > transform.position.y + 1) return;
            if (!NavMesh.SamplePosition(c.transform.position, out _, 0.8f, -1)) return;
            best = mine;
            prize = c;
        }

        void Carry(Transform by)
        {
            if (prize is Loot l) l.carrier = by;
            if (prize is Snack s) s.carrier = by;
        }

        /// ここ掘れワンワン: the old tale promises gold. This street has rice.
        bool Dig(float now)
        {
            if (now < digEnd)
            {
                Halt();
                if (now > dig)
                {
                    dig = now + 0.12f;
                    Fx.I.Dust(transform.position + transform.forward * 0.3f, 0.35f, 2, new Color(0.62f, 0.48f, 0.36f), 0.2f);
                }
                if (now + Time.deltaTime < digEnd) return true;
                Snack.Drop(transform.position + transform.forward * 0.4f + Vector3.up * 0.2f, -1, 4.5f);
                if (Random.value < 0.4f)
                {
                    Game.I.Pay(200);
                    Hud.I?.Toast("+ ¥ 200");
                }
                Fetched++;
                Bark(1.4f);
                return true;
            }
            if (now < nextDig || Far > 5 || !Calm) return false;
            nextDig = now + Random.Range(38f, 60f);
            digEnd = now + 1.7f;
            Hud.I?.Shout("ここ掘れワンワン！", head.position + Vector3.up * 0.5f, 1.3f);
            return true;
        }

        void Warn(float now)
        {
            if (now < nextBark || Game.I.Resting) return;
            var z = Game.I.Threat(P.rig.yaw, out _, out float d);
            if (!z || d > 7) return;
            nextBark = now + 4.5f;
            Face(z.Spot, 9999);
            Bark(1);
            Hud.I?.Shout("ワン！ワン！", head.position + Vector3.up * 0.4f, 1.3f);
        }

        void Animate(float dt, float now)
        {
            float v = Vector3.ProjectOnPlane(nav.velocity, Vector3.up).magnitude;
            speed = Mathf.Lerp(speed, v, 1 - Mathf.Exp(-12 * dt));
            phase += speed * dt * (speed > 5 ? 3.4f : 6.2f);
            sit = Mathf.MoveTowards(sit, wantSit > 1.2f && speed < 0.3f ? 1 : 0, dt * 4);
            float s = Mathf.SmoothStep(0, 1, sit), run = Mathf.InverseLerp(4, 6.5f, speed),
                swing = Mathf.Clamp01(speed / 2) * Mathf.Lerp(30, 52, run);
            bool digs = now < digEnd;
            // Trot: diagonal pairs. Gallop: the front pair against the back pair.
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float trot = i == 0 || i == 3 ? 0 : Mathf.PI, gallop = (front ? 0 : Mathf.PI * 0.85f) + (i % 2) * 0.5f,
                    a = Mathf.Sin(phase + Mathf.Lerp(trot, gallop, run)) * swing;
                if (digs && front) a = 40 * Mathf.Sin(now * 38 + i * Mathf.PI) - 25;
                a = Mathf.Lerp(a, front ? -28 : 68, s);
                leg[i].localRotation = Quaternion.Euler(-a, 0, 0);
            }
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.03f * Mathf.Clamp01(speed / 2) + run * 0.05f * Mathf.Sin(phase * 1 + 1);
            trunk.localPosition = trunkAt + Vector3.up * (bob - 0.09f * s - (digs ? 0.05f : 0));
            trunk.localRotation = Quaternion.Euler(-28 * s + (digs ? 20 : 0) + run * 9 * Mathf.Sin(phase + 0.6f), 0, 0);
            bool glad = now < happy + 3 || holds;
            tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * (glad ? 26 : 9)) * (glad ? 34 : 12));
            Vector3 look = victim ? victim.transform.position + Vector3.up : digs ? transform.position + transform.forward * 0.6f
                : Far < 3.5f && speed < 1 ? P.Chest : head.position + transform.forward * 4;
            var q = Quaternion.LookRotation(look - head.position);
            q = Quaternion.RotateTowards(transform.rotation, q, 55);
            if (glad && speed < 1) q *= Quaternion.Euler(0, 0, 9 * Mathf.Sin(now * 3));
            head.rotation = Quaternion.Slerp(head.rotation, q, 1 - Mathf.Exp(-9 * dt));
        }
    }

    /// A soda machine that has decided to walk. Throws hot coffee at zombies, melon soda at her, and is open between the waves.
    public class Jihan : Buddy
    {
        Transform body, armR;
        readonly Transform[] leg = new Transform[2];
        float phase, nextCan, nextTreat, cast = -9, nextWord;
        Vector3 bodyAt;

        protected override void Awake()
        {
            base.Awake();
            nav.radius = 0.4f;
            nav.angularSpeed = 300;
            nav.acceleration = 12;
            body = transform.Find("Body");
            armR = body.Find("ArmR");
            leg[0] = transform.Find("LegL");
            leg[1] = transform.Find("LegR");
            bodyAt = body.localPosition;
            nextCan = Time.time + 4;
            nextTreat = Time.time + 12;
            nextWord = Time.time + 20;
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            if (dt <= 0 || P.Dead) return;
            Keep(30);
            var prey = Prey();
            bool rest = Game.I.Resting;
            float want = rest ? 1.5f : 3;
            if (!rest && InTheWay(now))
                Go(aside, 5.6f);
            else if (Far > want + (nav.speed > 0 ? 0 : 1.2f))
                Go(Her - (Her - transform.position).normalized * want * 0.8f, Mathf.Clamp(Far * 1.5f, 1.6f, 6.4f));
            else
            {
                Halt();
                Face(rest || !prey ? Her : prey.Core, 260);
            }
            if (prey && now > nextCan)
            {
                nextCan = now + 2.4f;
                cast = now;
                Vector3 at = body.position + transform.forward * 0.5f + Vector3.up * 0.5f, to = prey.Core - at;
                var f = Flyer.Go("Can", at, to.normalized * 17);
                f.damage = 34 + 3 * Game.I.Wave;
                f.radius = 0.3f;
                f.homing = 90;
                f.spin = 900;
                f.life = 2;
                f.trail = new Color(1, 0.75f, 0.45f, 1);
                f.end = p =>
                {
                    Fx.I.Dust(p, 0.4f, 5, new Color(0.5f, 0.32f, 0.2f), 0.2f);
                    Hud.I?.Shout("ガコン！", p + Vector3.up * 0.3f, 1);
                };
                Sfx.Play(Sfx.Can, at, 0.5f, 0.8f);
            }
            if (now > nextTreat && P.Hp < P.maxHp * 0.6f && Far < 7)
            {
                nextTreat = now + 24;
                cast = now;
                Served++;
                P.Heal(22);
                Fx.I.Glitter(P.Chest, new Color(0.45f, 1, 0.6f), 22, 2);
                Sfx.Play(Sfx.Can, transform.position, 0.8f, 1.1f);
                Hud.I?.Toast("MELON SODA   +22 HP");
                Manga.I?.Say(Manga.Who.Machine, Lines.Pick(Lines.Treat), 0.9f);
            }
            if (now > nextWord)
            {
                nextWord = now + Random.Range(35f, 60f);
                Manga.I?.Say(Manga.Who.Machine, Lines.Pick(Lines.Machine), 0.4f);
            }
            float v = Vector3.ProjectOnPlane(nav.velocity, Vector3.up).magnitude;
            speed = Mathf.Lerp(speed, v, 1 - Mathf.Exp(-10 * dt));
            phase += speed * dt * 3.1f;
            float k = Mathf.Clamp01(speed / 1.5f);
            for (int i = 0; i < 2; i++) leg[i].localRotation = Quaternion.Euler(-Mathf.Sin(phase + i * Mathf.PI) * 42 * k, 0, 0);
            body.localPosition = bodyAt + Vector3.up * (0.05f * Mathf.Abs(Mathf.Cos(phase)) * k + 0.012f * Mathf.Sin(now * 3));
            float throwing = Mathf.Clamp01(1 - (now - cast) * 3);
            body.localRotation = Quaternion.Euler(-10 * throwing + 4 * k, 0, Mathf.Sin(phase) * 9 * k);
            armR.localRotation = Quaternion.Euler(-150 * Mathf.Sin(Mathf.PI * Mathf.Clamp01((now - cast) * 2.5f)), 0, 0);
        }

        Vector3 aside;
        float asideAt = -9;

        /// A machine two metres tall must not stand in front of the gun, nor in front of the camera. It steps aside, or goes behind her.
        bool InTheWay(float now)
        {
            Vector3 f = Vector3.ProjectOnPlane(P.rig.Forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, f);
            Vector3 d = transform.position - P.rig.cam.transform.position;
            float along = Vector3.Dot(d, f), side = Vector3.Dot(d, right);
            if (along < -0.6f || along > 9 || Mathf.Abs(side) > 1.5f + 0.12f * along) return now < asideAt + 0.8f;
            if (now < asideAt + 0.5f) return true;
            asideAt = now;
            aside = Her - f * 5.2f;
            foreach (float s in new[] { Mathf.Sign(side), -Mathf.Sign(side) })
            {
                Vector3 to = Her + right * (s * 3) + f * 0.4f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var h, 0.6f, Town.Ground)
                    || Mathf.Abs(Vector3.Dot(h.position - P.rig.cam.transform.position, right)) < 2.1f) continue;
                aside = h.position;
                break;
            }
            return true;
        }

        Zombie Prey()
        {
            Zombie best = null;
            float near = 11;
            foreach (var z in Game.I.Alive)
            {
                float d = Vector3.Distance(z.Core, transform.position);
                if (d >= near || z.Fallen || !Free(z.Core)) continue;
                near = d;
                best = z;
            }
            return best;
        }

        bool Free(Vector3 to) => !Physics.Linecast(body.position + Vector3.up * 0.4f, to, Layers.Walls, QueryTriggerInteraction.Ignore);
    }
}
