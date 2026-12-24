using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// The store manager: four metres of armour and customer service. Slams, sweeps, leaps, throws vending machines and calls the staff.
    /// A leg that is shot gives way, then comes off: from there on he crawls, and the fight becomes a different one.
    public partial class Zombie
    {
        enum Move { Asleep, Walk, Slam, Sweep, Leap, Call, Rest, Stagger, Hurl, Swat, Dive, Volley, Coins, Pull }
        Move act = Move.Asleep;
        float actAt, actEnd, nextLeap, nextCall, nextHurl, nextDive, smashAt;
        bool done, kneel, butt;
        int phase;
        Vector3 leapFrom, leapTo;

        /// Shock waves on their way.
        class Wave { public Vector3 from; public float at; }

        readonly List<Wave> waves = new List<Wave>();
        /// Has the fight with him begun?
        public bool Awake_ => act != Move.Asleep;
        /// On one knee, or flat on his face after a dive: now it hurts more.
        public bool Open => Big && (act == Move.Stagger || pose == Pose.Down || act == Move.Rest && pose == Pose.Crawl);
        float Pace => phase >= 2 ? 1.35f : phase == 1 ? 1.12f : 1;
        const float SlamWind = 1.05f, SweepWind = 0.85f, LeapWind = 0.75f, LeapFly = 0.85f, HurlWind = 1.25f, SwatWind = 0.80f,
            DiveWind = 0.90f, DiveTime = 0.85f, DiveSpeed = 12.5f, RingSpeed = 9, RingEnd = 11;

        public void Wake()
        {
            if (act != Move.Asleep) return;
            act = Move.Rest;
            actAt = Time.time;
            actEnd = Time.time + 1.2f;
            nextLeap = Time.time + 9;
            nextCall = Time.time + 14;
            nextHurl = Time.time + 5;
            nextDive = 0;
            nextCoins = Time.time + 7;
            nextVolley = Time.time + 3.5f;
            nextPull = Time.time + 12;
            Role.Enter(Lord);
            nav.radius = 0.6f;
            nav.avoidancePriority = 5;
            Sfx.Play(Sfx.Roar, transform.position, 1, 1);
            Act("Roar");
            Manga.I?.Boss(this);
            Birds.Scare(transform.position, 60);
        }

        void Manage()
        {
            var p = Player.I;
            float now = Time.time, dt = Time.deltaTime, t = (now - actAt) * Pace;
            Vector3 to = p.transform.position - transform.position;
            to.y = 0;
            float dist = to.magnitude;
            bool crawl = pose == Pose.Crawl;
            Ripple(p, now);
            if (act == Move.Asleep)
            {
                nav.isStopped = true;
                if (dist < 23 && Sees(p) || Hp < MaxHp)
                    Wake();
                else return;
            }
            int want = Hp < MaxHp * 0.34f ? 2 : Hp < MaxHp * 0.67f ? 1 : 0;
            if (want > phase)
            {
                phase = want;
                Manga.I?.BossLine(phase);
                Sfx.Play(Sfx.Roar, transform.position, 1, 0.9f + 0.1f * phase);
                Fx.I.Ring(transform.position + Vector3.up * 0.1f, 0.5f, 7, 0.6f, new Color(1, 0.35f, 0.3f));
                nextCall = now + 0.4f;
            }
            if (p.Dead || !Game.Playing)
            {
                if (nav.enabled) nav.isStopped = true;
                anim.SetFloat("Speed", 0, 0.12f, dt);
                return;
            }
            if (now > smashAt && nav.enabled && (act == Move.Walk || act == Move.Dive))
            {
                smashAt = now + 0.2f;
                Cover.Smash(transform.position + transform.forward * 1.2f + Vector3.up * 0.4f, 1.3f, act == Move.Dive ? 999 : 80);
                Loose.Kick(transform.position + transform.forward * 0.8f, transform.forward * 4);
            }
            switch (act)
            {
                case Move.Walk:
                    if (Star)
                    {
                        Concert(p, to, dist, now, crawl);
                        break;
                    }
                    nav.isStopped = false;
                    nav.speed = crawl ? (dist > 12 ? 4.4f : 2.8f) * Pace * (0.35f
                        + 0.95f * Mathf.Abs(Mathf.Sin(stroke * Mathf.PI * 2))) * (Hands == 0 ? 0.6f : 1) : (dist > 14 ? 5.2f
                        : speed) * Pace * (1 - 0.45f * Mathf.Max(Lame(0), Lame(1)));
                    if (now > nextPath)
                    {
                        nextPath = now + 0.2f;
                        nav.SetDestination(p.transform.position);
                    }
                    if (dist > 0.1f && dist < 9) Turn(to, crawl ? 110 : 170);
                    float off = Vector3.Angle(transform.forward, to);
                    bool hurl = !Robot && now > nextHurl && dist > 6.5f && dist < 21 && Hands > 0 && Sees(p) && Junk.Flying == 0;
                    if (now > nextCall && Game.I.Alive.Count < 6)
                        Begin(Move.Call, 1.7f);
                    else if (Robot && Machine(p, to, dist, off, now, crawl))
                    {
                    }
                    else if (crawl)
                    {
                        if (dist < 3.5f && off < 60)
                        {
                            Begin(Move.Swat, SwatWind + 0.9f);
                            attackAt = strikeAt = now + SwatWind / Pace;
                            attackEnd = strikeAt + 0.4f;
                            reach = 3.9f;
                            Fx.I.Glitter(headBone.position + Vector3.up, new Color(1, 0.9f, 0.5f), 16, 2.4f);
                            Sfx.Play(Sfx.Ting, transform.position, 0.9f, 0.8f);
                        }
                        else if (now > nextDive && dist > 4 && dist < 12 && off < 50 && Sees(p))
                        {
                            Begin(Move.Dive, DiveWind + DiveTime + 0.05f);
                            Sfx.Play(Sfx.Roar, transform.position, 1, 1.2f);
                            if (Hud.I) Hud.I.Shout("出張サービス！！", Core + Vector3.up * 1.2f, 2);
                        }
                        else if (hurl) Throw_();
                    }
                    else if (now > nextLeap - (Aloft(p) ? 4 : 0) && !Limping && (dist > 5 || Aloft(p)) && dist < 17
                        && UnityEngine.AI.NavMesh.SamplePosition(p.transform.position, out var h, 1.5f, -1))
                    {
                        Begin(Move.Leap, LeapWind + LeapFly + 0.9f);
                        leapFrom = transform.position;
                        leapTo = h.position;
                        Act("Leap");
                        if (Hud.I) Hud.I.Shout("本日限り！！", Core + Vector3.up * 1.4f, 1.9f);
                    }
                    else if (hurl)
                        Throw_();
                    else if (dist < 3.6f && off < 38)
                    {
                        bool wide = !gone[7] && Random.value < 0.45f;
                        butt = gone[7];
                        Begin(wide ? Move.Sweep : Move.Slam, (wide ? SweepWind : SlamWind) + 1.0f);
                        Act(wide ? "Sweep" : "Slam");
                        attackAt = now + (wide ? SweepWind : SlamWind) / Pace;
                        reach = wide ? 4.4f : 3.9f;
                        Fx.I.Glitter((sign ? sign.transform.position : Core) + Vector3.up, new Color(1, 0.9f, 0.5f), 22, 2.4f);
                        Sfx.Play(Sfx.Ting, transform.position, 0.9f, 0.8f);
                    }
                    break;
                case Move.Slam:
                    Still();
                    if (t < SlamWind * 0.8f) Turn(to, 120);
                    if (!done && t >= SlamWind)
                    {
                        done = true;
                        attackAt = -1;
                        Vector3 at = transform.position + transform.forward * (butt ? 1.9f : 2.3f);
                        Strike(p, at, 2.3f, 34, 1.4f);
                        Shock(at);
                        if (Hud.I) Hud.I.Shout(butt ? "頭突き割引！！" : "大安売り！！", at + Vector3.up * 1.6f, 2.2f);
                    }
                    break;
                case Move.Sweep:
                    Still();
                    if (t < SweepWind * 0.7f) Turn(to, 150);
                    if (!done && t >= SweepWind)
                    {
                        done = true;
                        attackAt = -1;
                        Fx.I.Crescent(transform.position + Vector3.up * 1.0f,
                            Quaternion.LookRotation(transform.forward) * Quaternion.Euler(0, 0, 6), 1.5f, 4.8f, 0.3f,
                            new Color(1, 0.75f, 0.35f, 1));
                        Sfx.Play(Sfx.Swing, transform.position, 1, 0.55f);
                        if (dist < 4.4f && Vector3.Angle(transform.forward, to) < 105
                            && p.transform.position.y < transform.position.y + 1.1f && !Behind(p, 400))
                            p.Hurt(26, transform.position);
                        Cover.Smash(transform.position + transform.forward * 2 + Vector3.up * 0.5f, 2.2f, 400);
                        Loose.Push(transform.position + transform.forward * 2, 3, Vector3.up * 2, 6);
                    }
                    break;
                case Move.Leap:
                    Still();
                    if (t < LeapWind)
                    {
                        Turn(to, 200);
                        if (UnityEngine.AI.NavMesh.SamplePosition(p.transform.position + p.Velocity * 0.4f, out var g, 1.5f, -1))
                            leapTo = Vector3.MoveTowards(leapTo, g.position, 9 * dt);
                        Mark(leapTo, t / LeapWind);
                    }
                    else if (t < LeapWind + LeapFly)
                    {
                        float u = (t - LeapWind) / LeapFly;
                        if (nav.enabled)
                        {
                            nav.enabled = false;
                            Sfx.Play(Sfx.Dash, transform.position, 1, 0.5f);
                            Fx.I.Dust(transform.position, 4, 18, new Color(0.9f, 0.87f, 0.8f));
                        }
                        transform.position = Vector3.Lerp(leapFrom, leapTo, u) + Vector3.up * (4 * 5.5f * u * (1 - u));
                        Mark(leapTo, 1);
                        if (attackAt < 0 && u > 0.55f)
                        {
                            attackAt = now + (1 - u) * LeapFly / Pace;
                            reach = 3.6f;
                        }
                    }
                    else if (!done)
                    {
                        done = true;
                        attackAt = -1;
                        transform.position = leapTo;
                        nav.enabled = true;
                        nav.Warp(leapTo);
                        Strike(p, leapTo, 3.0f, 38, 1.4f);
                        Shock(leapTo);
                        nextLeap = now + (phase >= 2 ? 6 : 10);
                        if (Hud.I) Hud.I.Shout("ドドーン！！", leapTo + Vector3.up * 2, 2.4f);
                        if (kneel)
                        {
                            kneel = false;
                            Kneel();
                            return;
                        }
                    }
                    break;
                case Move.Call:
                    Still();
                    if (!done && t > 0.7f)
                    {
                        done = true;
                        nextCall = now + (phase >= 2 ? 13 : 19);
                        Sfx.Play(Sfx.Bell, transform.position, 1, 0.8f);
                        if (Hud.I) Hud.I.Shout("いらっしゃいませ！！", Core + Vector3.up * 1.4f, 2);
                        Manga.I?.Say(Manga.Who.Boss, crawl ? Part.crawlCall : phase == 0 ? Part.call : Part.moreCall, 1);
                        Game.I.Reinforce(3 + phase, transform.position);
                    }
                    break;
                case Move.Hurl:
                    Still();
                    Turn(to, 160);
                    Vector3 aim = p.transform.position + Vector3.ProjectOnPlane(p.Velocity, Vector3.up) * 0.55f;
                    if (!done) Mark(aim, t / HurlWind);
                    if (!done && t >= HurlWind)
                    {
                        done = true;
                        if (held)
                        {
                            held.Fly(aim + Vector3.up * 0.7f, 12.5f, 30);
                            held = null;
                        }
                        Sfx.Play(Sfx.Swing, transform.position, 1, 0.5f);
                    }
                    break;
                case Move.Swat:
                    Still();
                    if (t < SwatWind * 0.75f) Turn(to, 130);
                    if (!done && t >= SwatWind)
                    {
                        done = true;
                        attackAt = -1;
                        Vector3 at = transform.position + transform.forward * 2.5f;
                        Strike(p, at, 2.2f, 28, 0.9f);
                        if (phase > 0 || Hands < 2)
                            Shock(at);
                        else
                        {
                            Fx.I.Dust(at, 3, 20, new Color(0.92f, 0.88f, 0.80f), 0.5f);
                            Sfx.Play(Sfx.Boom, at, 0.8f, 1.2f);
                            p.rig.Shake(0.35f);
                            Loose.Push(at, 3, Vector3.up * 4, 2);
                        }
                        if (Hud.I) Hud.I.Shout(Hands > 0 ? "ペシャン！！" : "ガブリ！！", at + Vector3.up * 1.2f, 2.1f);
                    }
                    break;
                case Move.Dive:
                    if (t < DiveWind)
                    {
                        Still();
                        Turn(to, 95);
                        Lane(transform.position + transform.forward * 1.2f, transform.forward, DiveSpeed * DiveTime * 0.74f, 1.15f);
                        if (t > DiveWind * 0.6f && attackAt < 0)
                        {
                            attackAt = now + (DiveWind - t) / Pace + dist / DiveSpeed;
                            reach = 12;
                        }
                    }
                    else
                    {
                        float u = Mathf.Clamp01((t - DiveWind) / DiveTime);
                        if (!done)
                        {
                            done = true;
                            struck = false;
                            Sfx.Play(Sfx.Dash, transform.position, 1, 0.5f);
                            Fx.I.Dust(transform.position, 3, 16, new Color(0.9f, 0.87f, 0.8f));
                        }
                        nav.isStopped = true;
                        nav.Move(transform.forward * (DiveSpeed * (1 - 0.55f * u * u) * Pace * dt));
                        if (Time.frameCount % 3 == 0)
                        {
                            Fx.I.Dust(transform.position, 1.6f, 3, new Color(0.9f, 0.87f, 0.8f));
                            Fx.I.Sparks(transform.position + transform.forward * 1.2f + Vector3.up * 0.1f, -transform.forward + Vector3.up);
                        }
                        Vector3 nose = Vector3.ProjectOnPlane(p.transform.position - transform.position, Vector3.up),
                            near = nose - transform.forward * Mathf.Clamp(Vector3.Dot(nose, transform.forward), -0.5f, 1.7f);
                        if (!struck && near.magnitude < 1.15f && p.transform.position.y < transform.position.y + 0.75f)
                        {
                            struck = true;
                            attackAt = -1;
                            p.Hurt(30, transform.position - transform.forward);
                        }
                        foreach (var z in Game.I.Alive)
                            if (!z.Big && !z.Fallen && (z.transform.position - transform.position - transform.forward).sqrMagnitude < 2.2f)
                            {
                                z.Fall(transform.forward * 6 + Vector3.up * 4 + Random.insideUnitSphere * 2, 1);
                                if (Hud.I) Hud.I.Shout("ストライク！！", z.Core + Vector3.up, 1.8f);
                                break;
                            }
                    }
                    break;
                case Move.Volley: Volley(p, t); break;
                case Move.Coins: Coins(p, to, t, now); break;
                case Move.Pull: Pull(p, to, dist, t); break;
                case Move.Stagger: case Move.Rest: Still(); break;
            }
            if (act != Move.Walk && now > actEnd)
            {
                if (act == Move.Stagger && anim.enabled) anim.CrossFadeInFixedTime("Move", 0.4f);
                if (act == Move.Dive)
                {
                    act = Move.Rest;
                    actAt = now;
                    actEnd = now + 1.5f;
                    nextDive = now + (phase >= 2 ? 4.5f : 7);
                    attackAt = -1;
                }
                else
                {
                    act = Move.Walk;
                    attackAt = -1;
                    butt = false;
                    if (!nav.enabled) nav.enabled = true;
                }
            }
            if (anim.enabled)
            {
                anim.SetFloat("Speed", nav.enabled ? nav.velocity.magnitude / BossScale : 0, 0.12f, dt);
                anim.SetFloat("Pace", 1);
                anim.speed = act == Move.Stagger ? 1 : Pace;
            }
            if (now > groan)
            {
                groan = now + Random.Range(5f, 9f);
                Sfx.Play(Sfx.Groan, transform.position, 0.9f, 0.55f);
            }
            void Throw_()
            {
                held = Junk.Take(bone[(gone[7] ? LArm : RArm) + 2], 3);
                if (!held)
                {
                    nextHurl = now + 20;
                    return;
                }
                Begin(Move.Hurl, HurlWind + 0.8f);
                nextHurl = now + (phase >= 2 ? 7 : 11);
                if (crawl)
                {
                    strikeAt = now + HurlWind / Pace;
                    attackEnd = strikeAt + 0.4f;
                }
                else Act("Toss");
                Sfx.Play(Sfx.Clang, transform.position, 1, 0.5f);
                if (Hud.I) Hud.I.Shout("配達でーす！！", Core + Vector3.up * 1.6f, 2);
                Manga.I?.Say(Manga.Who.Boss, Part.hurl, 0.6f);
            }
        }

        void Begin(Move m, float len)
        {
            act = m;
            actAt = Time.time;
            actEnd = actAt + len / Pace;
            done = false;
            attackAt = -1;
            if (m != Move.Call) return;
            Act("Thumb");
            Sfx.Play(Sfx.Roar, transform.position, 1, 1.1f);
        }

        void Still()
        {
            if (!nav.enabled) return;
            nav.isStopped = true;
            nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 20 * Time.deltaTime);
        }

        void Turn(Vector3 to, float speed)
        {
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to),
                    speed * Pace * Time.deltaTime);
        }

        /// What stands between him and her takes the blow instead, once.
        void Strike(Player p, Vector3 at, float r, float dmg, float high)
        {
            Vector3 d = p.transform.position - at;
            float y = d.y;
            d.y = 0;
            if (d.magnitude < r && y < high && !Behind(p, 999)) p.Hurt(dmg, transform.position);
            Cover.Smash(at + Vector3.up * 0.4f, r * 0.8f, 500);
        }

        /// Half of what the leg can take: down on one knee, open for a few seconds.
        void Kneel()
        {
            if (act == Move.Asleep) Wake();
            if (pose != Pose.Up) return;
            if (act == Move.Leap && !nav.enabled)
            {
                kneel = true;
                return;
            }
            DropHeld();
            attackAt = -1;
            act = Move.Stagger;
            actAt = Time.time;
            actEnd = Time.time + 3.2f;
            if (mark) mark.enabled = false;
            anim.speed = 1;
            anim.CrossFadeInFixedTime("Stagger", 0.18f);
            Fx.I.Dust(transform.position, 2.6f, 16, new Color(0.92f, 0.88f, 0.80f), 0.5f);
            Sfx.Play(Sfx.Land, transform.position, 1, 0.5f);
            Sfx.Play(Sfx.Roar, transform.position, 1, 1.35f);
            if (Hud.I) Hud.I.Shout("ガクッ！！", Core + Vector3.up * 1.2f, 2.2f);
            Manga.I?.Say(Manga.Who.Boss, Part.kneel, 1);
            Hud.I?.Toast("HE IS OPEN     hit him now");
        }

        /// The leg is gone. Four metres of manager come down.
        void Topple(bool second, Blow b)
        {
            if (act == Move.Asleep) Wake();
            DropHeld();
            attackAt = -1;
            kneel = butt = false;
            if (mark) mark.enabled = false;
            float now = Time.time;
            Game.I.Slow(0.3f, 1.1f);
            Sfx.Play(Sfx.Roar, transform.position, 1, 1.3f);
            act = Move.Rest;
            actAt = now;
            actEnd = now + (second ? 2.4f : 3.6f);
            nextDive = now + 6;
            nextHurl = now + 9;
            nextCall = Mathf.Max(nextCall, now + 7);
            Manga.I?.Say(Manga.Who.Boss, second ? Part.legsOff : Part.legOff, 1);
            if (pose != Pose.Down && pose != Pose.Crawl)
                Fall(Vector3.ProjectOnPlane(b.dir, Vector3.up).normalized * 1.6f + Vector3.up * 1.2f, 1.5f);
        }

        void Disarmed(int s)
        {
            bool last = Hands == 0;
            Manga.I?.Say(Manga.Who.Boss, last ? Part.armsOff : s == 1 ? Part.rightOff : Part.leftOff, 1);
            Sfx.Play(Sfx.Roar, transform.position, 1, 1.25f);
            if (held) DropHeld();
            if (act == Move.Slam || act == Move.Sweep || act == Move.Hurl || act == Move.Swat || act == Move.Coins || act == Move.Pull)
            {
                act = Move.Rest;
                actAt = Time.time;
                actEnd = Time.time + 1.3f;
                attackAt = -1;
                attackEnd = 0;
                Act("Roar");
            }
        }

        /// The street jumps, and a ring runs outwards: hop over it, or let a cover break it.
        /// She is on another floor: the only way there is a leap.
        bool Aloft(Player p) => Mathf.Abs(p.transform.position.y - transform.position.y) > 2.5f;

        void Shock(Vector3 at)
        {
            Sfx.Play(Sfx.Boom, at, 1, 0.85f);
            Fx.I.Dust(at, 4.5f, 34, new Color(0.92f, 0.88f, 0.80f), 0.6f);
            Fx.I.Ring(at + Vector3.up * 0.12f, 0.5f, RingEnd, RingEnd / RingSpeed, new Color(1, 0.78f, 0.35f, 1), true);
            Fx.I.Flash(new Color(0.35f, 0.25f, 0.15f));
            waves.Add(new Wave { from = at, at = Time.time });
            Loose.Push(at, 5, Vector3.up * 5, 1.5f);
            float d = Vector3.Distance(Player.I.transform.position, at);
            Player.I.rig.Shake(Mathf.Lerp(0.8f, 0.15f, d / 14));
        }

        void Ripple(Player p, float now)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                float r = (now - waves[i].at) * RingSpeed;
                if (r > RingEnd)
                {
                    waves.RemoveAt(i);
                    continue;
                }
                Vector3 from = waves[i].from, d = p.transform.position - from;
                float y = d.y;
                d.y = 0;
                if (Mathf.Abs(d.magnitude - r) > 0.45f || r < 1.2f || y > 0.34f) continue;
                waves.RemoveAt(i);
                if (!Cover.Between(from, p.transform.position, 70)) p.Hurt(16, from);
            }
        }

        LineRenderer mark;

        void Ready()
        {
            if (!mark)
            {
                mark = new GameObject("Landing").AddComponent<LineRenderer>();
                mark.sharedMaterial = Player.I.melee.slashMat;
                mark.loop = true;
                mark.positionCount = 48;
                mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mark.alignment = LineAlignment.TransformZ;
                mark.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            markAt = Time.time;
            mark.enabled = true;
            mark.widthMultiplier = 0.10f + 0.05f * Mathf.Sin(Clock.Field * 22);
            mark.startColor = mark.endColor = new Color(1, 0.22f, 0.2f, 0.95f);
        }

        /// Where he, or what he throws, is going to land.
        void Mark(Vector3 at, float u)
        {
            Ready();
            float r = Mathf.Lerp(4.5f, 3.0f, Mathf.SmoothStep(0, 1, u)) * (act == Move.Hurl ? 0.65f : 1);
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * 6.2832f;
                mark.SetPosition(i, at + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r));
            }
        }

        /// The way he is going to slide.
        void Lane(Vector3 from, Vector3 dir, float len, float half)
        {
            Ready();
            Vector3 r = Vector3.Cross(Vector3.up, dir) * half;
            for (int i = 0; i < 48; i++)
            {
                float u = i / 48f * 2;
                mark.SetPosition(i, (u < 1 ? from - r + dir * (len * u) : from + r + dir * (len * (2 - u))) + Vector3.up * 0.05f);
            }
        }

        float markAt = -9;

        void Update_Mark()
        {
            if (mark && mark.enabled && Time.time > markAt + 0.05f) mark.enabled = false;
        }

        void OnDestroy()
        {
            if (mark) Destroy(mark.gameObject);
            if (cutLine) Destroy(cutLine.gameObject);
            if (held) Destroy(held.gameObject);
        }

        /// His last working day. The staff goes with him.
        void Resign(Blow b)
        {
            if (mark) mark.enabled = false;
            Fountain(Limb.Head, 3.5f, 1.8f, false);
            Lyrics.Off();
            if (Robot) Eject();
            foreach (var (g, _) in Gear)
                if (g && g.activeSelf) Toss(g, Random.insideUnitSphere * 3 + Vector3.up * 7);
            Vector3 at = Core;
            Fx.I.Blast(at, 5);
            Fx.I.Petals(at, 260, 8);
            Gore.I.Burst(at, Vector3.up * 1.6f, 160);
            Gore.I.Chunks(at, Vector3.up * 7, 26);
            Gore.I.Guts(bodies[0].transform, Vector3.zero, null, Vector3.zero, Vector3.up * 3, 15);
            Game.I.Closing(this);
        }
    }
}
