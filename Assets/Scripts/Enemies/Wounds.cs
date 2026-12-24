using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What a wound does to a body that is still "alive": it jerks, limps, is thrown off its feet as a real ragdoll,
    /// gets up again, and once a leg is gone it crawls on its hands.
    public partial class Zombie
    {
        enum Pose { Up, Down, Rise, Crawl, Ride }
        Pose pose = Pose.Up;
        /// Lies or crawls: hard to see over a crowd, easy to step on.
        public bool Low => pose == Pose.Down || pose == Pose.Crawl;
        public bool Crawling => pose == Pose.Crawl;
        public bool Fallen => pose == Pose.Down;
        /// Where it really is: the root stays behind while the body flies.
        public Vector3 Spot => pose == Pose.Down ? new Vector3(bodies[0].position.x, lastGood.y, bodies[0].position.z) : transform.position;
        /// The middle of what is in her way.
        public Vector3 Bulk => pose == Pose.Crawl ? new Vector3((bodies[0].position.x + Core.x) / 2, transform.position.y,
            (bodies[0].position.z + Core.z) / 2) : transform.position;
        public static int Legs, Arms, Falls, Pounces, Vaults, Throws, Trips, Crawls;
        int Hands => (gone[3] ? 0 : 1) + (gone[7] ? 0 : 1);
        bool Legless => gone[5] || gone[9];
        float Size => anim.transform.localScale.x;

        static readonly HumanBodyBones[] Set =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Chest,
            HumanBodyBones.UpperChest,
            HumanBodyBones.Neck,
            HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot
        };
        const int Hip = 0, Spine = 1, Chest = 2, Upper = 3, Neck = 4, Head = 5, LArm = 7, RArm = 11, LLeg = 14, RLeg = 17;
        readonly Transform[] bone = new Transform[20];
        readonly Quaternion[] tpose = new Quaternion[20], was = new Quaternion[20];
        readonly Vector3[] home = new Vector3[20], wasAt = new Vector3[20];
        Vector3 wasHip;
        Quaternion wasHipRot;
        float reachArm;

        /// The prefab stands in the T-pose: remember every bone once.
        void Skeleton()
        {
            var inv = Quaternion.Inverse(anim.transform.rotation);
            for (int i = 0; i < Set.Length; i++)
            {
                var t = bone[i] = anim.GetBoneTransform(Set[i]);
                if (!t) continue;
                tpose[i] = inv * t.rotation;
                home[i] = t.localPosition;
            }
            reachArm = (Vector3.Distance(bone[RArm].position, bone[RArm + 1].position)
                + Vector3.Distance(bone[RArm + 1].position, bone[RArm + 2].position)) / Mathf.Max(0.01f, anim.transform.lossyScale.x);
            lean = Random.Range(2f, 16f);
            tilt = Random.Range(-20f, 20f);
            sway = Random.Range(2f, 7f);
            legHp = MaxHp * Breed.leg;
            armHp = MaxHp * Breed.arm;
            poise = 0;
            side = Random.value < 0.5f ? -1 : 1;
        }

        float lean, tilt, sway, legHp, armHp, poise;
        readonly float[] legs = new float[2], arms = new float[2];
        /// 0 = walks well, 1 = the leg hardly carries it.
        float Lame(int s) => Mathf.InverseLerp(0.38f, 0.95f, legs[s] / legHp);
        public bool Limping => pose == Pose.Up && (Lame(0) > 0 || Lame(1) > 0);

        // ---- jerks: every hit pushes the torso the way the bullet went, a hit at the shoulder turns it
        Vector3 jolt, joltVel, nod, nodVel;

        void Jolt(Vector3 at, Vector3 dir, float power, bool head)
        {
            Vector3 arm = at - bone[Spine].position + Vector3.up * (0.12f * Size), twist = Vector3.Cross(arm / Size, dir);
            float k = power * (Big ? 0.34f : 1);
            joltVel += twist * (k * 62);
            nodVel += Vector3.Cross(Vector3.up, dir) * (k * (head ? 46 : -14));
        }

        void Settle(float dt)
        {
            dt = Mathf.Min(dt, 1 / 30f);
            joltVel += (-jolt * 130 - joltVel * 13) * dt;
            jolt = Vector3.ClampMagnitude(jolt + joltVel * dt, 48);
            nodVel += (-nod * 170 - nodVel * 14) * dt;
            nod = Vector3.ClampMagnitude(nod + nodVel * dt, 50);
        }

        static Quaternion Turn(Vector3 v)
        {
            float a = v.magnitude;
            return a < 0.05f ? Quaternion.identity : Quaternion.AngleAxis(a, v / a);
        }

        void Twist(int b, Quaternion q)
        {
            if (bone[b]) bone[b].rotation = q * bone[b].rotation;
        }

        /// After the animator: habits, limp, jerks, and what is left of the last pose.
        void Shape()
        {
            if (!Alive || !anim || pose == Pose.Ride) return;
            float dt = Time.deltaTime;
            if (!Doomed) Settle(dt);
            if (pose == Pose.Down) return;
            if (pose == Pose.Crawl)
                Drag(dt);
            else
            {
                Vector3 f = transform.forward, r = transform.right;
                float stoop = 0, roll = 0;
                if (Big && butt && act == Move.Slam)
                {
                    float t = (Time.time - actAt) * Pace;
                    stoop = t < SlamWind * 0.75f ? -24 * Mathf.SmoothStep(0, 1, t / (SlamWind * 0.75f)) : t < SlamWind
                        ? Mathf.Lerp(-24, 74, (t - SlamWind * 0.75f) / (SlamWind * 0.25f))
                        : 74 * Mathf.SmoothStep(1, 0, (t - SlamWind) / 0.9f);
                }
                if (!Big && pose == Pose.Up && !flying)
                {
                    bool strike = Time.time < attackEnd;
                    stoop = strike ? 0 : lean * (kind == ZombieKind.Samurai ? 0.4f : 1);
                    if (rider) stoop = -16;
                    roll = strike ? 0 : sway * Mathf.Sin(Time.time * 2.3f + tilt);
                    Twist(Head, Quaternion.AngleAxis(tilt * (strike ? 0.4f : 1), f));
                }
                // The lame leg is stiff and the body falls onto it at every step.
                for (int s = 0; s < 2; s++)
                {
                    float l = Lame(s);
                    if (l <= 0 || pose != Pose.Up || flying) continue;
                    int g = s == 0 ? LLeg : RLeg, o = s == 0 ? RLeg : LLeg;
                    float step = Mathf.Clamp01((bone[o + 2].position.y - bone[g + 2].position.y) / (0.10f * Size) + 0.35f),
                        way = s == 0 ? 1 : -1;
                    var knee = bone[g + 1];
                    knee.localRotation = Quaternion.Slerp(knee.localRotation, Quaternion.identity * Straight(g + 1), 0.75f * l);
                    roll += way * (6 + 17 * step) * l;
                    stoop += 9 * step * l;
                    Twist(g, Quaternion.AngleAxis(-way * 7 * l, f));
                }
                var q = Quaternion.AngleAxis(stoop * 0.5f, r) * Quaternion.AngleAxis(roll * 0.5f, f) * Turn(jolt * 0.5f);
                Twist(Spine, q);
                Twist(Chest, q);
                Twist(Head, Turn(nod) * Quaternion.AngleAxis(-stoop * 0.7f, r) * Quaternion.AngleAxis(-roll * 0.5f, f));
            }
            if (pose == Pose.Up && Star && act == Move.Walk) Groove();
            if (pose == Pose.Up && Robot && act == Move.Coins && !gone[7]) Point(RArm, aimWay);
            if (pose == Pose.Up && Robot && act == Move.Pull)
                foreach (int a in new[] { LArm, RArm })
                    if (!gone[a == LArm ? 3 : 7])
                        Point(a, transform.forward * 2 + transform.right * (a == LArm ? -0.9f : 0.9f) + Vector3.up * 0.3f);
            if (dancing && !Big && pose == Pose.Up && !Striking) Stretch();
            Ease();
            if (rider) rider.Saddle(dt);
        }

        /// Local rotation of a joint that is not bent at all.
        Quaternion Straight(int b)
        {
            int up = b - 1;
            return Quaternion.Inverse(tpose[up]) * tpose[b];
        }

        // ---- from one pose into the next
        float easeAt, easeFor;

        void Keep(float seconds)
        {
            wasHip = bone[Hip].position;
            wasHipRot = bone[Hip].rotation;
            for (int i = 1; i < bone.Length; i++)
                if (bone[i])
                {
                    was[i] = bone[i].localRotation;
                    wasAt[i] = bone[i].localPosition;
                }
            easeAt = Time.time;
            easeFor = seconds;
        }

        void Ease()
        {
            if (easeFor <= 0) return;
            float u = Mathf.SmoothStep(0, 1, (Time.time - easeAt) / easeFor);
            bone[Hip].SetPositionAndRotation(Vector3.Lerp(wasHip, bone[Hip].position, u),
                Quaternion.Slerp(wasHipRot, bone[Hip].rotation, u));
            for (int i = 1; i < bone.Length; i++)
                if (bone[i])
                {
                    bone[i].localRotation = Quaternion.Slerp(was[i], bone[i].localRotation, u);
                    bone[i].localPosition = Vector3.Lerp(wasAt[i], home[i], u);
                }
            if (u >= 1) easeFor = 0;
        }

        // ---- off its feet
        float downAt, downFor, riseEnd, landed;
        bool feigned, feigning;
        Vector3 lastGood;

        /// Knocked down for a while: the body is handed over to physics, its speed goes along.
        public void Fall(Vector3 v, float seconds, Vector3 at = default, Vector3 push = default)
        {
            if (!Alive || Doomed) return;
            float now = Time.time;
            Unhitch(v);
            if (pose == Pose.Down)
            {
                downFor = Mathf.Max(downFor, now - downAt + seconds * 0.6f);
                foreach (var b in bodies)
                    if (!b.isKinematic) b.linearVelocity += v * 0.6f;
                return;
            }
            DropHeld();
            Falls++;
            Vector3 run = flying ? flyVel : nav.enabled ? nav.velocity : Vector3.zero;
            lastGood = Ground(transform.position);
            flying = tumbling = false;
            Rungs = null;
            pose = Pose.Down;
            downAt = now;
            downFor = seconds;
            landed = 0;
            feigning = false;
            attackAt = spitAt = throwAt = pounceAt = -1;
            attackEnd = stunned = 0;
            knock = Vector3.zero;
            jolt = nod = joltVel = nodVel = Vector3.zero;
            easeFor = 0;
            nav.enabled = false;
            anim.enabled = false;
            if (skirt) skirt.enabled = false;
            if (Big) anim.speed = 1;
            for (int i = 0; i < bodies.Length; i++)
            {
                if (gone[i]) continue;
                var r = bodies[i];
                r.gameObject.layer = Layers.Fallen;
                r.isKinematic = false;
                r.interpolation = RigidbodyInterpolation.Interpolate;
                r.maxDepenetrationVelocity = 3;
                r.linearVelocity = run * 0.9f + v * (i == 1 || i == 2 ? 1.2f : i > 4 && i != 7 && i != 8 ? 0.8f : 1);
                r.angularVelocity = Vector3.zero;
            }
            if (push != Vector3.zero) bodies[1].AddForceAtPosition(push, at == default ? Core : at, ForceMode.Impulse);
            if (belly) belly.layer = Layers.Fallen;
        }

        static Vector3 Ground(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out var d, 14, Layers.Walls, QueryTriggerInteraction.Ignore))
                at = d.point;
            return UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 2.5f, -1) ? h.position : at;
        }

        /// While physics has the body: it takes others down with it, thuds, and after a while gets up.
        void Lying(Player p, float now)
        {
            float t = now - downAt;
            Vector3 v = bodies[0].linearVelocity, at = bodies[0].position;
            float fast = v.magnitude;
            if (at.y < lastGood.y - 0.9f && landed == 0) lastGood = Ground(at);   // off a roof
            if (landed == 0 && t > 0.12f && at.y < lastGood.y + 0.42f * Size + (t > 1.4f ? 9 : 0)) Thud(v, now);
            if (t < 1.3f && fast > (Big ? 1.5f : 3.4f) && Time.frameCount % 3 == 0)
                foreach (var z in Game.I.Alive)
                    if (z != this && !z.Big && z.pose != Pose.Down && (z.Core - bodies[1].position).sqrMagnitude < (Big ? 4 : 0.6f))
                    {
                        z.Fall(Vector3.ClampMagnitude(v, 6) * 0.7f + Vector3.up * 1.6f, 1.0f);
                        if (Hud.I) Hud.I.Shout(Big ? "ストライク！！" : "ドミノ！", z.Core + Vector3.up * 0.4f, 1.3f);
                        break;
                    }
            if (at.y < -4 || (at - lastGood).sqrMagnitude > 60 * 60)
            {
                foreach (var b in bodies)
                    if (!b.isKinematic)
                    {
                        b.position = lastGood + Vector3.up;
                        b.linearVelocity = Vector3.zero;
                    }
            }
            if (Legless && !Big) Bleed();
            if (!Alive) return;
            if (feigning)
            {
                float d = Vector3.Distance(Spot, p.transform.position);
                if (d < 1.7f && !p.Dead)
                {
                    feigning = false;
                    downFor = 0;
                    if (Hands > 0)
                    {
                        p.Snare(1.0f);
                        p.Hurt(6, Spot);
                        if (Hud.I) Hud.I.Shout("ガシッ！！", at + Vector3.up * 0.5f, 1.6f);
                    }
                    Sfx.Play(Sfx.Groan, at, 1, 1.5f);
                    Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(Lines.Feigned), 1);
                }
                else if (t < downFor + 7)
                    return;
                else feigning = false;
            }
            if (t < downFor || fast > 0.9f && t < downFor + 2.2f) return;
            if (!feigned && !Big && !Legless && (kind == ZombieKind.Walker || kind == ZombieKind.Worker) && Game.I.Left > 3
                && Random.value < 0.3f)
            {
                feigned = feigning = true;
                return;
            }
            GetUp();
        }

        void Thud(Vector3 v, float now)
        {
            landed = now;
            Vector3 at = Spot;
            float hard = Mathf.Abs(v.y) + 0.4f * v.magnitude;
            if (Big)
            {
                Shock(at);
                if (Hud.I) Hud.I.Shout("ズドーン！！", at + Vector3.up * 1.5f, 2.6f);
                Loose.Push(at, 4, Vector3.up * 5, 1.4f);
                return;
            }
            Sfx.Play(Sfx.Land, at, Mathf.Clamp(hard * 0.12f, 0.3f, 1), Random.Range(0.6f, 0.8f));
            if (hard > 2) Fx.I.Dust(at, 1.0f + 0.12f * hard, 7, new Color(0.92f, 0.88f, 0.84f), 0.26f);
            if (hard > 6)
            {
                Gore.I.Burst(at + Vector3.up * 0.2f, Vector3.up * 0.8f, 10);
                Loose.Push(at, 1.6f, Vector3.up * 2.5f, 0.8f);
            }
        }

        void GetUp()
        {
            Vector3 h = bodies[0].position, dir = Vector3.ProjectOnPlane(bodies[1].position - h, Vector3.up);
            if (dir.sqrMagnitude < 0.003f) dir = transform.forward;
            dir.Normalize();
            bool back = DirFromRest(0, Vector3.forward).y > 0;
            Keep(0.4f);
            foreach (var b in bodies)
                if (!b.isKinematic)
                {
                    b.linearVelocity = b.angularVelocity = Vector3.zero;
                    b.isKinematic = true;
                    b.interpolation = RigidbodyInterpolation.None;
                    b.gameObject.layer = Layers.Enemy;
                }
            if (belly) belly.layer = Layers.Enemy;
            Vector3 spot = UnityEngine.AI.NavMesh.SamplePosition(Ground(h), out var hit, 3, -1) ? hit.position : lastGood;
            bool stand = !Legless;
            if (stand && back) dir = -dir;
            transform.SetPositionAndRotation(spot, Quaternion.LookRotation(dir));
            anim.transform.localPosition = Vector3.zero;
            anim.transform.localRotation = Quaternion.identity;
            nav.enabled = true;
            nav.Warp(spot);
            nav.isStopped = true;
            nav.velocity = Vector3.zero;
            if (stand)
            {
                pose = Pose.Rise;
                anim.enabled = true;
                anim.speed = 1;
                anim.Play(back ? "Rise" : "Kneel", 0, back ? 0.1f : 0);
                riseEnd = Time.time + (back ? 1.05f : 0.75f);
                easeFor = back ? 0.35f : 0.5f;
                if (skirt) skirt.enabled = true;
            }
            else
            {
                pose = Pose.Crawl;
                Crawls++;
                crept = spot;
                easeFor = 0.5f;
                stunned = Time.time + 0.45f;
                nav.speed = 1;
                if (!Big) nav.areaMask = Town.Ground | 1 << Town.Plunge;   // no legs, no ladders; down is always possible
                nav.radius = Big ? 0.8f : 0.4f;
                nav.avoidancePriority = Random.Range(60, 90);
            }
        }

        // ---- on its hands
        float stroke, bite, bled, smeared;
        Vector3 crept;

        /// Pose of a crawler, built from nothing but the T-pose: chest up, hands pull in turn, what is left of the legs drags behind.
        void Drag(float dt)
        {
            float s = Size;
            Vector3 f = transform.forward, r = transform.right, up = Vector3.up, o = transform.position;
            float moved = Vector3.ProjectOnPlane(o - crept, up).magnitude;
            crept = o;
            if (moved < 1)
            {
                stroke += moved / (0.95f * s);
                smeared += moved;
            }
            if (smeared > 0.24f * s)
            {
                smeared = 0;
                for (int i = 5; i < 10; i += 4)
                    if (gone[i]) Gore.I.Smear(bodies[i].position, f, (Big ? 1.1f : 0.42f) * Random.Range(0.8f, 1.2f));
            }
            float a = stroke * Mathf.PI * 2, wave = Mathf.Sin(a), want = Time.time < attackEnd && Time.time < strikeAt + 0.18f ? 1 : 0;
            bite = Mathf.MoveTowards(bite, want, dt * (want > 0 ? 5 : 2.6f));
            float b = Mathf.SmoothStep(0, 1, bite), worm = Hands == 0 ? Mathf.Abs(wave) : 0;
            Quaternion flat = Quaternion.LookRotation(f) * Quaternion.Euler(90, 0, 0),
                hip = Quaternion.AngleAxis(wave * 11, up) * Quaternion.AngleAxis(wave * 7, f) * Quaternion.AngleAxis(worm * 24 - b * 8,
                r) * flat;
            bone[Hip].SetPositionAndRotation(o + up * ((0.135f + 0.10f * worm) * s) + r * (0.025f * s * wave), hip * tpose[Hip]);
            float lift = 20 + 26 * b - 14 * worm;
            Quaternion Up(float k) => Quaternion.AngleAxis(-lift * k, r) * Quaternion.AngleAxis(-wave * 8 * k, up);
            var j = Turn(jolt * 0.6f);
            void Put(int i, Quaternion q)
            {
                if (bone[i]) bone[i].rotation = q * tpose[i];
            }
            Put(Spine, Up(0.7f) * hip);
            var chest = j * Up(1.5f) * hip;
            Put(Chest, chest);
            Put(Upper, Up(0.4f) * chest);
            Put(Neck, Up(0.9f) * chest);
            Put(6, chest);
            Put(10, chest);
            Vector3 see = Player.I.Chest - bone[Head].position;
            var ahead = Quaternion.LookRotation(f);
            Put(Head, Turn(nod) * Quaternion.RotateTowards(ahead, Quaternion.LookRotation(see.sqrMagnitude > 0.01f ? see : f),
                52) * Quaternion.Euler(-6, 0, tilt + 8 * wave));
            for (int i = 0; i < 2; i++)
            {
                int k = i == 0 ? LArm : RArm;
                if (gone[i == 0 ? 3 : 7])
                {
                    Put(k, chest * Quaternion.AngleAxis(25 * Mathf.Sin(Time.time * 9 + i), Vector3.up));
                    continue;
                }
                float side = i == 0 ? -1 : 1, u = Mathf.Repeat(stroke + (i == 0 ? 0.5f : 0), 1), z, h;
                if (u < 0.5f)
                {
                    z = Mathf.Lerp(0.88f, 0.05f, u * 2);
                    h = 0.02f;
                }
                else
                {
                    float q = u * 2 - 1;
                    z = Mathf.Lerp(0.05f, 0.88f, Mathf.SmoothStep(0, 1, q));
                    h = 0.02f + 0.16f * Mathf.Sin(q * Mathf.PI);
                }
                Vector3 root = bone[k].position, t = new Vector3(root.x, o.y, root.z) + r * (side * 0.05f * s) + f * (z * reachArm * s)
                    + up * (h * s), grab = root + (Player.I.transform.position + up * 0.35f * s - root).normalized * (reachArm * s * 0.97f)
                    + up * (0.12f * s * (1 - want));
                t = Vector3.Lerp(t, grab, b);
                Reach(k, chest, t, (r * side + up * 0.55f - f * 0.3f).normalized);
                Put(k + 2, Quaternion.LookRotation(r * -side, up));
            }
            for (int i = 0; i < 2; i++)
            {
                int k = i == 0 ? LLeg : RLeg;
                bool off = gone[i == 0 ? 5 : 9];
                float side = i == 0 ? -1 : 1, push = off ? 0 : Mathf.Max(0, i == 0 ? wave : -wave),
                    wag = off ? 16 * Mathf.Sin(Time.time * 7 + i * 2) : 0;
                var thigh = Quaternion.AngleAxis(-side * (6 + 34 * push) + wag, up) * Quaternion.AngleAxis(off ? 10 : 0,
                    r) * Quaternion.AngleAxis(-wave * 6, up) * flat;
                Put(k, thigh);
                Put(k + 1, Quaternion.AngleAxis(side * 62 * push, up) * Quaternion.AngleAxis(6, r) * thigh);
                Put(k + 2, Quaternion.AngleAxis(38, r) * Quaternion.AngleAxis(side * 40 * push, up) * thigh);
            }
        }

        /// Two-bone reach from the T-pose, so nothing adds up over time.
        void Reach(int k, Quaternion body, Vector3 at, Vector3 pole)
        {
            Transform u = bone[k], l = bone[k + 1], h = bone[k + 2];
            u.rotation = body * tpose[k];
            l.rotation = body * tpose[k + 1];
            float ab = Vector3.Distance(u.position, l.position), bc = Vector3.Distance(l.position, h.position);
            Vector3 to = at - u.position;
            float d = Mathf.Clamp(to.magnitude, 0.03f, (ab + bc) * 0.995f);
            Vector3 dir = to.normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2 * ab * d), -1, 1);
            Vector3 elbow = u.position + dir * (ab * cos) + Vector3.ProjectOnPlane(pole, dir).normalized * (ab * Mathf.Sqrt(1 - cos * cos));
            u.rotation = Quaternion.FromToRotation(l.position - u.position, elbow - u.position) * u.rotation;
            l.rotation = Quaternion.FromToRotation(h.position - l.position, u.position + dir * d - l.position) * l.rotation;
        }

        float strikeAt;
        bool limpTold;

        /// Pulls itself along in jerks, snaps at the ankles and holds on to them.
        void Creep(Player p, float now)
        {
            Vector3 to = p.transform.position - transform.position;
            float above = to.y;
            to.y = 0;
            float dist = to.magnitude;
            bool busy = now < stunned || now < attackEnd || p.Dead || !Game.Playing || Stuck || Blinded || Dancing;
            if (nav.enabled && nav.isOnOffMeshLink)
            {
                Plunges++;
                Fall(Vector3.ProjectOnPlane(nav.currentOffMeshLinkData.endPos - transform.position, Vector3.up).normalized * 3.2f
                    + Vector3.up * 3.2f, 0.8f);
                return;
            }
            if (Mathf.Abs(above) > 2.2f) dist = Mathf.Max(dist, 6);
            if (Special(p, to, dist, now)) busy = true;
            Bleed();
            if (!Alive) return;
            bool mate = !busy && Hitch(now);
            if (pose == Pose.Ride) return;
            if (!mate && now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + Mathf.Lerp(0.12f, 0.6f, dist / 30);
                nav.SetDestination(Golden ? Escape(p) : Decoy.Now ? Decoy.Now.transform.position : p.transform.position);
            }
            float top = (Hands == 2 ? 1.35f : Hands == 1 ? 0.95f : 0.45f) * (kind == ZombieKind.Runner ? 1.6f : 1) * Rush;
            if (dist > 12) top *= 1.5f;
            nav.speed = top * (0.35f + 1.15f * Mathf.Abs(Mathf.Sin(stroke * Mathf.PI * 2)));
            nav.acceleration = 9;
            nav.isStopped = busy;
            if (busy) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 9 * Time.deltaTime);
            Shoved();
            if (!busy && !Golden && kind != ZombieKind.Bomber && dist < 1.15f)
            {
                attackEnd = now + 1.5f;
                attackAt = strikeAt = now + 0.5f;
                struck = false;
                reach = 1.15f;
                hurts = Hands > 0 ? 8 : 6;
                Sfx.Play(Sfx.Groan, transform.position, 0.8f, 1.35f);
            }
            if (attackAt > 0 && now >= attackAt && !struck)
            {
                struck = true;
                attackAt = -1;
                if (dist < 1.25f && above < 0.45f && !Behind(p, 14))
                {
                    p.Hurt(hurts, transform.position);
                    if (Hands > 0 && !p.Dodging)
                    {
                        p.Snare(1.1f);
                        if (Hud.I) Hud.I.Shout("ガシッ！", p.transform.position + Vector3.up * 0.5f, 1.1f);
                    }
                }
            }
            if (dist < 3 && dist > 0.05f && now > stunned)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Golden ? -to : to),
                    150 * Time.deltaTime);
            if (now > groan)
            {
                groan = now + Random.Range(3f, 8f);
                Sfx.Play(Sfx.Groan, transform.position, 0.6f, Random.Range(0.85f, 1.2f));
            }
        }

        /// It runs dry: a crawler does not last for ever, so a wave does not drag.
        void Bleed()
        {
            if (Golden || Time.time < bled) return;
            bled = Time.time + 0.5f;
            Hp -= MaxHp * 0.011f;
            if (Hp > 0) return;
            Hp = 0;
            Die(new Blow { damage = 1, point = Core, dir = Vector3.down, along = Vector3.right, range = 20,
                part = bodies[1].GetComponent<Collider>(), style = Style.Bullet, force = 2, spent = true }, 1);
        }

        // ---- what a hit does besides costing health
        /// True when it changed the way the zombie stands, so that the ordinary flinch is not needed.
        bool Harm(Blow b, int i, bool edge)
        {
            bool shot = b.style == Style.Shot;
            Jolt(b.point, b.dir, Mathf.Clamp(b.damage / 30, 0.4f, 1.5f), i == 2);
            int s = i == 5 || i == 6 ? 0 : i == 9 || i == 10 ? 1 : -1;
            if (s >= 0)
            {
                bool fine = Lame(s) <= 0;
                legs[s] += b.damage;
                if (legs[s] >= legHp)
                {
                    LoseLeg(s, b);
                    return true;
                }
                if (fine && Lame(s) > 0)
                {
                    if (Big)
                    {
                        Kneel();
                        return true;
                    }
                    if (!limpTold)
                    {
                        limpTold = true;
                        Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(Lines.Limp), 0.35f);
                    }
                }
                if (pose == Pose.Up && !Big && nav.enabled && nav.velocity.magnitude > 2.8f)
                {
                    Fall(Vector3.up * 1.2f + b.dir * 0.6f, 0.9f);
                    if (Hud.I) Hud.I.Shout("ズコッ！", b.point + Vector3.up * 0.7f, 1.2f);
                    return true;
                }   // a runner trips over its own leg
            }
            int arm = i == 3 || i == 4 ? 0 : i == 7 || i == 8 ? 1 : -1;
            if (arm >= 0)
            {
                arms[arm] += b.damage;
                if (arms[arm] >= armHp)
                {
                    LoseArm(arm, b);
                    if (Big) return true;
                }
            }
            if (Big) return false;
            poise += b.damage * (shot ? 1.15f : edge ? 0.9f : 0.55f) * (i == 2 ? 0.6f : 1);
            if (b.finisher || poise > Breed.hold)
            {
                poise = 0;
                Knock(b, shot ? 4.4f : edge ? 3.2f : 2.2f);
                return true;
            }
            return false;
        }

        void Knock(Blow b, float speed)
        {
            Vector3 d = Vector3.ProjectOnPlane(b.dir, Vector3.up).normalized;
            Fall(d * speed + Vector3.up * (speed * 0.55f), Random.Range(0.7f, 1.2f), b.point, b.dir * b.force * 0.8f);
            if (Hud.I) Hud.I.Shout(speed > 4 ? "ドガッ！！" : "ドサッ！", b.point + Vector3.up * 0.3f, speed > 4 ? 1.4f : 1);
        }

        void LoseLeg(int s, Blow b)
        {
            Limb l = s == 0 ? Limb.LegL : Limb.LegR;
            int second = Legless ? 1 : 0;
            if (!Sever(l, b.dir * 3.2f * Size + Vector3.up * 3.4f, true) && !gone[s == 0 ? 5 : 9]) return;
            Gore.I.Burst(b.point, b.dir * 1.2f, Big ? 60 : 22);
            Gore.I.Chunks(b.point, b.dir * 2 + Vector3.up * 2, Big ? 9 : 3);
            Sfx.Play(Sfx.Gush, b.point, 0.9f, Big ? 0.7f : 1);
            Player.I.Fury.Add(Big ? 0.12f : 0.02f);
            if (Hud.I)
                Hud.I.Shout(Big ? "脚が…！！" : second > 0 ? "ズルッ！" : "ブチッ！！", b.point + Vector3.up * 0.5f, Big ? 2.6f : 1.5f);
            Legs++;
            if (Big)
            {
                Topple(second > 0, b);
                return;
            }
            Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(second > 0 ? Lines.NoLegs : Lines.OneLeg), 0.45f);
            if (pose == Pose.Up || pose == Pose.Rise)
                Fall(Vector3.ProjectOnPlane(b.dir, Vector3.up).normalized * 0.9f + Vector3.up * 0.8f
                    + transform.right * (s == 0 ? -0.8f : 0.8f), 0.85f);
            else stunned = Mathf.Max(stunned, Time.time + 0.5f);
        }

        /// Comes into the fight without a leg already.
        public void Maim()
        {
            int s = Random.value < 0.5f ? 0 : 1;
            Sever(s == 0 ? Limb.LegL : Limb.LegR, Vector3.zero, false);
            if (Random.value < 0.3f) Sever(s == 0 ? Limb.LegR : Limb.LegL, Vector3.zero, false);
            pose = Pose.Crawl;
            anim.enabled = false;
            if (skirt) skirt.enabled = false;
            Crawls++;
            crept = transform.position;
            nav.radius = 0.4f;
        }

        void LoseArm(int s, Blow b)
        {
            if (gone[s == 0 ? 3 : 7]) return;
            Arms++;
            Limb l = s == 0 ? Limb.ArmL : Limb.ArmR;
            if (Big && s == 1 && sign && sign.activeSelf) Toss(sign, b.dir * 3 + Vector3.up * 7);
            Sever(l, b.dir * 2.4f * Size + Vector3.up * 2.8f, true);
            if (Big)
            {
                Gore.I.Burst(b.point, b.dir * 1.2f, 50);
                Disarmed(s);
                if (Hud.I) Hud.I.Shout("腕が…！！", b.point + Vector3.up * 0.5f, 2.4f);
            }
            else if (Hands == 0) Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(Lines.NoArms), 0.7f);
        }
    }
}
