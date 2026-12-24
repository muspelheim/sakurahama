using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    public enum ZombieKind { Walker, Runner, Worker, Bomber, Spitter, Samurai, Boss }
    public enum Style { Bullet, Shot, Blade, Knife }
    public enum Limb { Head, Upper, ArmL, ArmR, LegL, LegR }

    public struct Blow
    {
        public float damage, range, hole, force;
        public Vector3 point, dir;
        public Vector3 along;   // way the blade travels
        public Collider part;
        public Style style;
        public bool finisher;
        public bool fate;   // the rage strike: no armour, no argument
        public bool spent;   // bled out: nobody's merit
        public bool echo;   // set off by a perk: sets off nothing itself
    }

    /// Chases on the NavMesh, claws at close range, comes apart where it is hit.
    [RequireComponent(typeof(NavMeshAgent))] public partial class Zombie : MonoBehaviour
    {
        public ZombieKind kind;
        public Animator anim;
        public Transform headBone;
        public Rigidbody[] bodies;   // hips, chest, head, then left and right: upper arm, lower arm, upper leg, lower leg
        public Matrix4x4[] rest;   // bone space -> rest pose, one per body
        public SkinnedMeshRenderer[] skins;
        public float neckY, waistY, armX, armY, legY;
        public Renderer[] tinted;   // clothes that vary per zombie...
        public int[] tintedSlot;   // ...and which material slot of each renderer
        public RuntimeAnimatorController bossMoves;
        public Collider skirt;   // the skirt only counts while it stands
        public GameObject helmet, band, kabuto, cuirass, padL, padR, blade, belly, sign;   // what tells the kinds apart; the rest is switched off

        public bool Alive { get; private set; } = true;
        public float Hp { get; private set; }
        public Flesh Flesh { get; private set; }
        public Vector3 Core => bodies[1].transform.position + Vector3.up * 0.06f;
        public bool Gone(int body) => gone[body];

        static readonly int[][] Owns = { new[] { 2 }, new[] { 1, 2, 3, 4, 7, 8 }, new[] { 3, 4 }, new[] { 7, 8 }, new[] { 5, 6 },
            new[] { 9, 10 } };
        const float ClawStart = 1.15f, ClawReach = 1.35f;

        /// Its row in the table.
        public Breed Breed { get; private set; }
        NavMeshAgent nav;
        float speed, nextPath, attackAt = -1, reach = ClawReach, hurts = 12, attackEnd, stunned, groan, deadAt, torn;
        bool struck, frozen, spilled;
        Vector3 knock;
        readonly bool[] gone = new bool[11];
        readonly float[] taken = new float[11];

        public void Spawn(ZombieKind k, int wave)
        {
            kind = k;
            nav = GetComponent<NavMeshAgent>();
            var b0 = Breed = Breed.Of(k);
            if (Big) Lord = Casting;
            var tune = Perks.Now;
            speed = (Random.Range(b0.slow, b0.fast) + Mathf.Min(wave, 12) * 0.06f) * tune.foeSpeed;
            Hp = MaxHp = (b0.hp + wave * b0.more) * tune.foeHp * (Big ? Part.hp : 1);
            nav.speed = speed;
            nav.autoTraverseOffMeshLink = false;
            nav.areaMask = Big ? Town.Ground : UnityEngine.AI.NavMesh.AllAreas;   // he does not queue for ladders, he leaps
            nav.acceleration = 14;
            nav.angularSpeed = 260;
            nav.stoppingDistance = 0.75f;
            nav.avoidancePriority = Random.Range(20, 80);
            float s = Random.Range(b0.small, b0.tall) * (Big ? 1 : tune.foeSize);
            anim.transform.localScale = Vector3.one * s;
            Equip(k);
            var c = Big ? Part.coat : b0.Coloured;
            Flesh = new Flesh(skins);
            for (int i = 0; i < tinted.Length; i++) Flesh.Tint(tinted[i], tintedSlot[i], c);
            Flesh.Flush();
            foreach (var b in bodies)
            {
                b.isKinematic = true;
                b.gameObject.layer = Layers.Enemy;
            }
            anim.SetFloat("Offset", Random.value);
            groan = Time.time + Random.Range(1f, 7f);
            Skeleton();
            if (Big) Dress();
            Temper();
            if (tune.foeHead != 1 && !Big) headBone.localScale = Vector3.one * tune.foeHead;
            if (tune.strike > 0 && !Big && Random.value < tune.strike) Picket();
        }

        void LateUpdate()
        {
            Flesh?.Flush();
            Hold();
            Shape();
            Cling();
            Gleaming();
            Update_Mark();
        }

        void Update()
        {
            if (fuse > 0 && Time.time > fuse)
            {
                Explode();
                return;
            }
            if (fuse > 0) Swell(Time.time);
            if (!Alive)
            {
                if (!flat && Time.time > deadAt + 2.5f)
                {
                    flat = true;
                    Flesh.NoShadow(gameObject);
                }
                if (!frozen && Time.time > deadAt + 6) Freeze();
                return;
            }
            if (Doomed)
            {
                if (nav.enabled && nav.isOnNavMesh)
                {
                    nav.isStopped = true;
                    nav.velocity = Vector3.zero;
                }
                return;
            }
            var p = Player.I;
            float now = Time.time;
            if (pose == Pose.Down)
            {
                if (Big) Ripple(p, now);
                Lying(p, now);
                return;
            }
            if (Big)
            {
                Manage();
                return;
            }
            if (pose == Pose.Rise)
            {
                if (now < riseEnd) return;
                pose = Pose.Up;
            }
            if (pose == Pose.Crawl)
            {
                Creep(p, now);
                return;
            }
            if (pose == Pose.Ride)
            {
                Ride(p, now);
                return;
            }
            if (Fly(p, now) || Travel(now)) return;
            if (Mood(p, now) || Covet(p, now)) return;
            Vector3 to = p.transform.position - transform.position;
            float above = to.y;
            to.y = 0;
            float dist = to.magnitude;
            if (Mathf.Abs(above) > 2.2f) dist = Mathf.Max(dist, 6) + Mathf.Abs(above);   // another floor
            Queue(dist, now);
            bool busy = now < stunned || now < attackEnd || p.Dead || !Game.Playing || Stuck;

            if (now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + Mathf.Lerp(0.12f, 0.6f, dist / 30);
                nav.SetDestination(Goal(p, to, dist, now));
            }
            float top = Tempo(dist, now);
            nav.speed = fuse > 0 ? 3.9f : !Golden && Game.I.Left <= 3 && dist > 16 ? Mathf.Max(top, 3.8f) : top;
            if (Special(p, to, dist, now)) busy = true;   // stragglers hurry so a wave does not drag
            if ((!busy || pounceAt > 0) && Pounce(p, to, dist, now))
            {
                if (flying) return;
                busy = true;
            }
            if ((!busy || throwAt > 0) && Hurl(p, to, dist, now)) busy = true;
            if (!busy && !Golden)
            {
                if (Climb(p, to, dist, now))
                {
                    if (flying) return;
                    busy = true;
                }
                Wary(p, dist, now);
                Stumble(now);
                if (pose != Pose.Up) return;
            }
            nav.isStopped = busy;
            if (busy) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 18 * Time.deltaTime);
            Shoved();

            // Standing on something low does not save her, a jump does. What is between them takes the blow.
            float extra = above > 0.25f && p.Grounded ? 0.45f : 0;
            bool level = above < (p.Grounded ? 1.3f : 0.45f), near = engaged || dist < 0.95f;
            if (!busy && near && !Golden && kind == ZombieKind.Samurai && dist < 1.85f + extra && blade && blade.activeSelf)
            {
                attackEnd = now + 1.75f;
                attackAt = now + 0.72f;
                struck = false;
                reach = 2.25f;
                hurts = 24;
                Act("Slash");
                Sfx.Play(Sfx.Unsheathe, transform.position, 0.8f, 0.8f);
                Gleam();
            }
            else if (!busy && near && !Golden && kind != ZombieKind.Bomber && dist < ClawStart + extra)
            {
                bool bites = Hands == 0;
                attackEnd = now + (bites ? 1.0f : 1.25f);
                attackAt = now + (bites ? 0.4f : 0.5f);
                struck = false;
                reach = bites ? 1.2f : ClawReach;
                hurts = bites ? 8 : Breed.claws;
                Act("Attack");
                Sfx.Play(Sfx.Groan, transform.position, 0.8f, 1.25f);
            }
            if (attackAt > 0 && now >= attackAt && !struck)
            {
                struck = true;
                attackAt = -1;
                if (reach > 2)
                {
                    Sfx.Play(Sfx.Swing, transform.position, 0.8f, 0.9f);
                    Fx.I.Crescent(Core, Quaternion.LookRotation(transform.forward) * Quaternion.Euler(0, 0, -28), 0.6f, reach, 0.22f,
                        new Color(0.8f, 0.9f, 1, 0.8f));
                }
                if (level && dist < reach + extra && Vector3.Dot(transform.forward, to.normalized) > 0.5f && !Behind(p, hurts * 2))
                    p.Hurt(hurts, transform.position);
                Relieved(now);
            }
            if (dist < 3 && dist > 0.05f && now > stunned)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Golden ? -to : to),
                    240 * Time.deltaTime);

            float v = nav.velocity.magnitude;
            if (v > 2.4f && (Time.frameCount + role + (int)(tilt * 3)) % 7 == 0) Loose.Kick(transform.position, nav.velocity);
            anim.SetFloat("Speed", v, 0.12f, Time.deltaTime);
            anim.SetFloat("Pace", v > 3 ? Mathf.Clamp(v / 4.8f, 0.6f, 1.2f) : Mathf.Clamp(v / 1.25f, 0.7f, 1.7f));
            if (now > groan)
            {
                groan = now + Random.Range(4f, 11f);
                Sfx.Play(Sfx.Groan, transform.position, 0.55f, Random.Range(0.75f, 1.05f));
            }
        }

        /// Harder or easier to kill: a guest boss in the middle of a shift is not at full strength.
        public void Toughen(float k)
        {
            Hp *= k;
            MaxHp *= k;
        }

        int Body(Collider c)
        {
            for (int i = 0; i < bodies.Length; i++)
                if (c && bodies[i].transform == c.transform) return i;
            return 1;
        }

        Vector3 ToRest(int i, Vector3 world) => rest[i].MultiplyPoint3x4(bodies[i].transform.InverseTransformPoint(world));
        Vector3 FromRest(int i, Vector3 r) => bodies[i].transform.TransformPoint(rest[i].inverse.MultiplyPoint3x4(r));
        Vector3 DirToRest(int i, Vector3 world) => rest[i].MultiplyVector(bodies[i].transform.InverseTransformDirection(world)).normalized;
        Vector3 DirFromRest(int i, Vector3 r) => bodies[i].transform.TransformDirection(rest[i].inverse.MultiplyVector(r)).normalized;

        void Wound(Blow b, int i)
        {
            Vector3 at = ToRest(i, b.point), d = DirToRest(i, b.dir);
            if (b.style == Style.Bullet || b.style == Style.Shot)
            {
                Flesh.Hole(at, d, b.hole * (i == 2 ? 0.85f : 1), b.damage > 45 || b.range < 3.5f ? 0.45f : 0.075f);
                return;
            }
            Vector3 s = DirToRest(i, b.along);
            float len = b.style == Style.Knife ? 0.03f : 0.05f;   // a gash: a row of shallow holes along the blade's way
            for (int k = -2; k <= 2; k++) Flesh.Hole(at + s * (k * len), d, 0.021f - 0.003f * Mathf.Abs(k), 0.09f);
        }

        public void Take(Blow b)
        {
            int i = Body(b.part);
            if (gone[i]) return;
            bool head = i == 2, edge = b.style == Style.Blade || b.style == Style.Knife;
            if (Alive && !b.fate && Deflect(b, i)) return;
            if (Alive && Open) b.damage *= 1.5f;
            if (Alive) Beat(ref b);
            if (Alive) Perks.Struck(this, ref b, i);
            if (Alive && !b.fate && Guarded(ref b, i))
            {
                Jolt(b.point, b.dir, 0.6f, head);
                Hp -= b.damage;
                if (Hp <= 0) Die(b, i);
                return;
            }
            Wound(b, i);
            if (!b.echo) grudge = Time.time + 4;
            if (edge)
                Gore.I.Slash(b.point, b.along, b.dir);
            else
            {
                Gore.I.Burst(b.point + b.dir * 0.12f, b.dir, head ? 9 : 4);
                if (Random.value < 0.5f) Gore.I.Burst(b.point, -b.dir * 0.5f, 2);
                Gore.I.Spatter(b.point, b.dir);
            }
            taken[i] += b.damage;
            if (!Alive)
            {
                if (frozen) return;
                bodies[i].AddForceAtPosition((b.dir + Vector3.up * 0.3f) * (b.force * 0.35f), b.point, ForceMode.Impulse);
                if (i >= 2 && taken[i] > 60 && !Big && (edge || b.style == Style.Shot))
                    Sever(i == 2 ? Limb.Head : i < 5 ? Limb.ArmL : i < 7 ? Limb.LegL : i < 9 ? Limb.ArmR : Limb.LegR,
                        b.dir * 2.5f + Vector3.up * 2.5f, true);
                return;
            }
            Hp -= b.damage * (head ? (Big ? 1.5f : 2.3f) * Perks.Now.head : i >= 3 ? Big ? 0.9f : 0.8f : 1);
            if (Hp <= 0)
            {
                Die(b, i);
                return;
            }

            if (Big ? Random.value < 0.25f : Time.time > stunned)
                Sfx.Play(edge ? Sfx.Slice : Sfx.Splat, b.point, edge && !Big ? 0.8f : 0.5f, Big ? 0.7f : Random.Range(0.9f, 1.15f));
            // Legs give way and come off, arms too, and enough of a push takes it off its feet. The belly can open.
            if (Harm(b, i, edge) || Big) return;
            if (i < 2 && !spilled)
            {
                torn += b.damage;
                if (torn > 55)
                {
                    spilled = true;
                    Vector3 belly = bodies[0].transform.InverseTransformPoint(FromRest(0,
                        new Vector3(Random.Range(-0.05f, 0.05f), waistY - 0.03f, 0.075f)));
                    Flesh.Hole(new Vector3(0, waistY, 0.1f), Vector3.back, 0.042f, 0.12f);
                    Gore.I.Guts(bodies[0].transform, belly, null, Vector3.zero, transform.forward + b.dir, 9);
                }
            }
            if (Rungs && (edge || b.style == Style.Shot || Random.value < 0.4f))
            {
                Fall(b.dir * 2 + Rungs.away * 2.2f + Vector3.up, 1.2f, b.point);
                return;
            }
            if (pose != Pose.Up)
            {
                if (pose == Pose.Crawl || pose == Pose.Ride)
                {
                    stunned = Mathf.Max(stunned, Time.time + 0.3f);
                    attackAt = -1;
                }
                return;
            }
            if (edge) knock = Vector3.ProjectOnPlane(b.dir, Vector3.up).normalized * 3.2f;
            if (flying) return;
            if (Time.time > stunned) Act("Hit");
            if (kind != ZombieKind.Worker || head || edge)
            {
                stunned = Time.time + (edge ? 0.5f : 0.4f);
                attackAt = pounceAt = throwAt = -1;
                DropHeld();
            }
        }

        /// Most of a shotgun blast in one body: a hole you can look through.
        public void Blast(Vector3 at, Vector3 dir)
        {
            if (frozen || Big && Alive || plate[1] > 0) return;
            int i = 1;
            float best = 9;
            for (int k = 0; k < 2; k++)
            {
                float d = Vector3.Distance(bodies[k].worldCenterOfMass, at);
                if (d < best)
                {
                    best = d;
                    i = k;
                }
            }
            if (best > 0.4f) return;
            Flesh.Hole(ToRest(i, at), DirToRest(i, dir), 0.055f, 0.45f);
            Gore.I.Chunks(at + dir * 0.2f, dir * 3.5f, 5);
            Gore.I.Burst(at + dir * 0.2f, dir * 1.5f, 14);
            if (!Alive)
                Gore.I.Guts(bodies[i].transform, bodies[i].transform.InverseTransformPoint(at + dir * 0.1f), null, Vector3.zero,
                    dir * 3 + Vector3.up, 11);
        }

        void Die(Blow b, int i)
        {
            Alive = false;
            deadAt = Time.time;
            Unhitch(b.dir * 2);
            Doom(false, 0);
            if (skirt) skirt.enabled = false;
            if (kind == ZombieKind.Bomber && fuse <= 0)
                Light(b.fate ? 0.02f : b.style == Style.Blade || b.style == Style.Knife ? 0.75f : 0.35f);
            Vector3 v = flying ? flyVel : nav.enabled ? nav.velocity : Vector3.zero;
            bool loose = pose == Pose.Down;
            flying = tumbling = false;
            Rungs = null;
            DropHeld();
            nav.enabled = false;
            anim.enabled = false;
            Gore.I.Pool(Spot);
            float power = Mathf.Lerp(1, 0.35f, b.range / 22);
            foreach (var r in bodies)
            {
                if (gone[System.Array.IndexOf(bodies, r)]) continue;
                r.gameObject.layer = Layers.Ragdoll;
                r.isKinematic = false;
                r.linearVelocity = (loose ? r.linearVelocity : v * 0.8f) + b.dir * (b.force * 0.05f * power);
                r.maxDepenetrationVelocity = 3;
            }
            bodies[i].AddForceAtPosition((b.dir + Vector3.up * 0.28f).normalized * (b.force * power), b.point, ForceMode.Impulse);
            if (kind == ZombieKind.Boss)
                Resign(b);
            else if (!b.spent) Finish(b, i);
            Game.I.Killed(this, b);
        }

        /// The way it dies depends on what killed it and where.
        void Finish(Blow b, int i)
        {
            Vector3 up = Vector3.up;
            bool close = b.range < 5;
            float r = Random.value;
            Gore.I.Burst(b.point, b.dir, 12);
            switch (b.style)
            {
                case Style.Blade:
                    if (b.finisher || r < 0.42f)
                    {
                        Half(b, b.along * 0.6f + b.dir * 0.8f + up * 2.6f);
                        Say("\u65ac\uff01\uff01", b, 1.5f);
                    }
                    else if (r < 0.85f)
                    {
                        Sever(Limb.Head, b.along * 1.6f + b.dir * 1.2f + up * 3.6f, true);
                        Say("\u30ba\u30d0\u30c3\uff01", b, 1.2f);
                    }
                    else
                    {
                        Sever(b.along.x > 0 == transform.forward.z < 0 ? Limb.ArmR : Limb.ArmL, b.along * 2 + up * 3, true);
                        Say("\u30b6\u30b7\u30e5\u30c3\uff01", b, 1);
                    }
                    Sfx.Play(Sfx.Slice, b.point, 1, 0.8f);
                    Sfx.Play(Sfx.Gush, b.point, 0.6f, 1);
                    return;
                case Style.Knife:
                    Fountain(Limb.Head, 1.6f, 0.8f, false);
                    Flesh.Hole(new Vector3(0, neckY - 0.03f, 0.06f), Vector3.back, 0.03f, 0.08f);
                    Say("\u30b0\u30b5\u30c3\uff01", b, 1.1f);
                    Sfx.Play(Sfx.Slice, b.point, 1, 1.1f);
                    Sfx.Play(Sfx.Gush, b.point, 0.5f, 1.2f);
                    return;
                default:
                    bool shot = b.style == Style.Shot;
                    if (i == 2 && (shot || r < 0.65f))
                    {
                        Pop(b);
                        Say(shot ? "\u30c9\u30ab\u30f3\uff01" : "\u30d1\u30fc\u30f3\uff01", b, 1.3f);
                    }
                    else if (i > 2 && shot)
                    {
                        Sever(i < 5 ? Limb.ArmL : i < 7 ? Limb.LegL : i < 9 ? Limb.ArmR : Limb.LegR, b.dir * 3 + up * 3, true);
                    }
                    else if (shot && close && r < 0.5f)
                    {
                        Half(b, b.dir * 2.6f + up * 3);
                        Say("\u30c9\u30b4\u30a9\u30f3\uff01", b, 1.5f);
                    }
                    else if (i < 2 && (shot || r < 0.35f))
                    {
                        Gore.I.Chunks(b.point, b.dir * 2 + up, 3);
                        Gore.I.Guts(bodies[0].transform, bodies[0].transform.InverseTransformPoint(FromRest(0,
                            new Vector3(0, waistY - 0.02f, 0.07f))), null, Vector3.zero, b.dir * 2 + up * 1.5f, 13);
                        if (shot) Say("\u30b0\u30c1\u30e3\u30c3\uff01", b, 1);
                    }
                    Sfx.Play(Sfx.Splat, b.point, 0.9f, 0.85f);
                    return;
            }
        }

        static void Say(string s, Blow b, float size)
        {
            if (Hud.I) Hud.I.Shout(s, b.point + Vector3.up * 0.35f, size);
        }

        /// The head bursts: no piece to throw, only what was in it.
        void Pop(Blow b)
        {
            Vector3 at = bodies[2].worldCenterOfMass;
            Sever(Limb.Head, Vector3.zero, false);
            Gore.I.Burst(at, b.dir * 1.4f + Vector3.up * 0.6f, 34);
            Gore.I.Chunks(at, b.dir * 2.4f + Vector3.up * 2.4f, 7);
            Gore.I.Eyes(at, b.dir * 1.8f + Vector3.up * 2.6f);
            Sfx.Play(Sfx.Gush, at, 0.8f, 1);
        }

        /// Two halves joined by what is inside.
        void Half(Blow b, Vector3 fling)
        {
            Vector3 at = FromRest(0, new Vector3(0, waistY, 0));
            float tilt = b.style == Style.Blade ? Random.Range(8f, 20f) * (Random.value < 0.5f ? -1 : 1) : 0;
            var top = Sever(Limb.Upper, fling, true, tilt);
            if (!top) return;
            for (int k = 0; k < 3; k++)
            {
                var o = new Vector3(Random.Range(-0.06f, 0.06f), 0, Random.Range(-0.03f, 0.05f));
                Gore.I.Guts(bodies[0].transform, bodies[0].transform.InverseTransformPoint(at + o), top.Root,
                    top.Root.InverseTransformPoint(at + o), fling * 0.3f, 15);
            }
            Gore.I.Burst(at, Vector3.up * 0.7f, 40);
            Gore.I.Chunks(at, Vector3.up * 2.4f + b.dir, 7);
        }

        Gib Sever(Limb l, Vector3 fling, bool fly, float tilt = 0)
        {
            var own = Owns[(int)l];
            if (gone[own[0]]) return null;
            var none = new Vector4(0, 0, 0, -1);
            Vector4 a, b = none;
            float t = tilt * Mathf.Deg2Rad;
            switch (l)
            {
                case Limb.Head: a = new Vector4(0, 1, 0, neckY); break;
                case Limb.Upper: a = new Vector4(Mathf.Sin(t), Mathf.Cos(t), 0, Mathf.Cos(t) * waistY); break;
                case Limb.ArmR: a = new Vector4(1, 0, 0, armX); b = new Vector4(0, 1, 0, armY); break;
                case Limb.ArmL: a = new Vector4(-1, 0, 0, armX); b = new Vector4(0, 1, 0, armY); break;
                case Limb.LegR: a = new Vector4(0, -1, 0, -legY); b = new Vector4(1, 0, 0, 0); break;
                default: a = new Vector4(0, -1, 0, -legY); b = new Vector4(-1, 0, 0, 0); break;
            }
            Gib gib = fly ? Gib.Make(this, own, a, b, fling, l == Limb.Upper ? 5 : 14) : null;
            Flesh.Cut(a, b);
            foreach (var (g, on) in Gear)
                if (g && g.activeSelf && System.Array.IndexOf(own, on) >= 0)
                {
                    if (fly && g != blade)
                        g.SetActive(false);
                    else Toss(g, Vector3.up * 5 + Random.insideUnitSphere * 2);
                }
            foreach (int i in own)
            {
                gone[i] = true;
                var j = bodies[i].GetComponent<Joint>();
                if (j) DestroyImmediate(j);
                foreach (var c in bodies[i].GetComponents<Collider>()) c.enabled = false;
                bodies[i].isKinematic = true;
                bodies[i].detectCollisions = false;
            }
            Fountain(l, l == Limb.Head ? 2.6f : l == Limb.Upper ? 1.3f : 1.8f, l == Limb.Head ? 1.25f : 0.7f, true);
            if (gib) Stump(l, gib.Root, own[0], true);
            return gib;
        }

        /// Where a limb is cut, in the rest pose: which body carries the stump, the middle of the cut and the way it faces.
        void Place(Limb l, out int body, out Vector3 at, out Vector3 dir, out Vector2 size)
        {
            float x = Mathf.Abs(rest[7].m03);
            float hipX = Mathf.Abs(rest[9].m03), arm = rest[7].m13;
            switch (l)   // the stub of an arm or leg moves with that limb's own bone
            {
                case Limb.Head:
                    body = 1;
                    at = new Vector3(0, neckY, rest[2].m23 - 0.005f);
                    dir = Vector3.up;
                    size = new Vector2(0.036f, 0.036f);
                    break;
                case Limb.Upper:
                    body = 0;
                    at = new Vector3(0, waistY, rest[1].m23);
                    dir = Vector3.up;
                    size = new Vector2(x * 0.92f, 0.062f);
                    break;
                case Limb.ArmR:
                    body = 7;
                    at = new Vector3(armX, arm, rest[7].m23);
                    dir = Vector3.right;
                    size = Vector2.one * 0.027f;
                    break;
                case Limb.ArmL:
                    body = 3;
                    at = new Vector3(-armX, arm, rest[3].m23);
                    dir = Vector3.left;
                    size = Vector2.one * 0.027f;
                    break;
                case Limb.LegR:
                    body = 9;
                    at = new Vector3(hipX, legY, rest[9].m23);
                    dir = Vector3.down;
                    size = Vector2.one * 0.045f;
                    break;
                default:
                    body = 5;
                    at = new Vector3(-hipX, legY, rest[5].m23);
                    dir = Vector3.down;
                    size = Vector2.one * 0.045f;
                    break;
            }
        }

        void Fountain(Limb l, float time, float power, bool stump)
        {
            Place(l, out int on, out var at, out var dir, out _);
            var t = bodies[on].transform;
            Gore.I.Fountain(t, t.InverseTransformPoint(FromRest(on, at)), t.InverseTransformDirection(DirFromRest(on, dir)), time, power);
            if (stump) Stump(l, t, on, false);
        }

        void Stump(Limb l, Transform bone, int on, bool other)
        {
            Place(l, out _, out var at, out var dir, out var size);
            if (other) dir = -dir;
            var inv = rest[on].inverse;
            var s = Instantiate(Gore.I.stump, bone);
            s.transform.localPosition = inv.MultiplyPoint3x4(at);
            s.transform.localRotation = Quaternion.LookRotation(inv.MultiplyVector(Vector3.forward), inv.MultiplyVector(dir));
            s.transform.localScale = new Vector3(size.x, Mathf.Min(size.x, size.y), size.y);
        }

        bool flat;

        void Freeze()
        {
            frozen = true;
            foreach (var b in bodies)
            {
                b.isKinematic = true;
                b.detectCollisions = false;
            }
        }
    }
}
