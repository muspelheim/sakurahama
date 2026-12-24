using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// What makes a crowd out of zombies: they come from several sides, take turns, dash, pounce, climb over covers, throw things, stumble over the dead.
    public partial class Zombie
    {
        /// The employee of the month: made of gold, wants to go home, pays well.
        public bool Golden { get; private set; }
        int side = 1, role;
        bool quick, thrower, engaged, climber;
        float nextAsk, nextBurst, burstUntil, nextLook, nextStep, aimed, nextThrow, throwAt = -1, pounceAt = -1, nextPounce, nextTrip,
            fleeAt;
        Vector3 flee;
        Junk held;
        Zombie tripped;
        static float Rush => Trouble.Frenzy;

        void Temper()
        {
            role = Random.value < Breed.straight ? 0 : Random.value < 0.5f ? -1 : 1;
            quick = Random.value < Breed.quick;
            keen = Random.value < 0.72f;
            thrower = Random.value < Breed.thrower;
            climber = quick || Random.value < Breed.climber;
            nextBurst = Time.time + Random.Range(2f, 7f);
            nextThrow = Time.time + Random.Range(2f, 6f);
            nextPounce = Time.time + Random.Range(1f, 3f);
            nextStep = Time.time + Random.Range(0.5f, 2f);
        }

        /// On strike: stands with a sign and does nothing. The law protects it from work, not from her.
        public bool Striking { get; private set; }

        void Picket()
        {
            Striking = true;
            if (sign && !gone[7])
            {
                sign.SetActive(true);
                carry = 1;
                anim.SetLayerWeight(1, 1);
            }
        }

        void Protest(Player p, float now)
        {
            if (now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + 0.5f;
                nav.SetDestination(p.transform.position);
            }
            float d = Vector3.Distance(p.transform.position, transform.position);
            nav.speed = 1.4f;
            nav.isStopped = d < 5.5f || now < stunned;
            Shoved();
            anim.SetFloat("Speed", nav.velocity.magnitude, 0.12f, Time.deltaTime);
            if (d > 5.5f || now < groan) return;
            groan = now + Random.Range(5f, 9f);
            Hud.I?.Shout(Random.value < 0.5f ? "賃上げ！" : "スト決行中", headBone.position + Vector3.up * 0.5f, 1);
        }

        /// Late for the train.
        public void Hurry()
        {
            speed = Mathf.Max(speed, Random.Range(3.1f, 3.8f));
            role = Random.Range(-1, 2);
            quick = false;
        }

        public void Gild()
        {
            Golden = true;
            for (int i = 0; i < tinted.Length; i++) Flesh.Tint(tinted[i], tintedSlot[i], new Color(1.6f, 1.15f, 0.25f));
            Flesh.Flush();
            Hp = MaxHp = 170 + 12 * Game.I.Wave;
            legHp = 46;
            speed = 4.5f;
        }

        /// Where it walks: around her when far away, in a ring when others are already at work, straight in otherwise.
        Vector3 Goal(Player p, Vector3 to, float dist, float now)
        {
            Vector3 her = p.transform.position;
            if (Golden) return Escape(p);
            if (dist < 0.1f || to == Vector3.zero) return her;
            Vector3 from = -to.normalized, want;
            // Straight at the thing she hides behind: over it is shorter than around it.
            if (dist > 1.4f && dist < 13 && !Limping && kind != ZombieKind.Bomber && kind != ZombieKind.Spitter && (climber || dist < 4)
                && Physics.Linecast(transform.position + Vector3.up * 0.4f, her + Vector3.up * 0.4f, out var wall,
                1 << Layers.Thin, QueryTriggerInteraction.Ignore))
            {
                var c = Cover.Of(wall.collider);
                if (c && c.low && !c.gas && NavMesh.SamplePosition(wall.point - to / dist * 0.55f, out var front, 0.6f, -1))
                    return front.position;
            }
            if (!engaged && dist < 4.2f && kind != ZombieKind.Bomber)
                want = her + Quaternion.Euler(0, side * 34, 0) * from * 2.7f;
            else if (role != 0 && dist > 6 && dist < 36)
                want = her + Quaternion.Euler(0, role * Mathf.Lerp(18, 78, (dist - 6) / 12), 0) * from * Mathf.Min(dist * 0.6f, 8);
            else return her;
            return NavMesh.SamplePosition(want, out var h, 1.2f, -1) ? h.position : her;
        }

        /// At most a few bite at the same time; the rest circle and look for a gap.
        void Queue(float dist, float now)
        {
            if (dist > 4.6f)
            {
                engaged = false;
                return;
            }
            if (engaged || dist > 3.4f || now < nextAsk) return;
            nextAsk = now + 0.15f;
            int n = 0;
            foreach (var z in Game.I.Alive)
                if (z != this && z.engaged && !z.Low) n++;
            engaged = n < (Game.I.Wave >= 4 ? 4 : 3);
            if (!engaged && Random.value < 0.06f) side = -side;
        }

        void Relieved(float now)
        {
            if (Random.value < 0.35f && Game.I.Alive.Count > 4)
            {
                engaged = false;
                nextAsk = now + Random.Range(0.8f, 1.8f);
            }
        }

        /// Tempo: a shuffle that suddenly turns into a run.
        float Tempo(float dist, float now)
        {
            if (Golden) return speed;
            float v = speed * Rush;
            if (kind == ZombieKind.Walker && !Limping)
            {
                if (now > nextBurst && dist > 3.5f && dist < 15)
                {
                    burstUntil = now + Random.Range(1.1f, 2.3f);
                    nextBurst = now + Random.Range(4f, 10f);
                    Sfx.Play(Sfx.Groan, transform.position, 0.8f, 1.5f);
                }
                if (now < burstUntil) v = Mathf.Max(v, 3.6f * Rush);
            }
            return v * (1 - 0.55f * Mathf.Max(Lame(0), Lame(1)));
        }

        Vector3 Escape(Player p)
        {
            if (Time.time < fleeAt && (flee - transform.position).sqrMagnitude > 4) return flee;
            fleeAt = Time.time + 1.1f;
            float best = -999;
            Vector3 me = transform.position, her = p.transform.position;
            foreach (var s in Game.I.spawns)
            {
                float far = Vector3.Distance(s.position, her), way = Vector3.Distance(s.position, me),
                    v = Mathf.Min(far, 34) - way * 0.35f - (Vector3.Dot((s.position - me).normalized, (her - me).normalized) > 0.5f ? 30
                    : 0) + Random.value * 4;
                if (way > 5 && v > best)
                {
                    best = v;
                    flee = s.position;
                }
            }
            return flee;
        }

        // ---- in the air
        bool flying, pouncing;
        public bool Airborne => flying;
        float flyAt, flyFor, flyHigh;
        Vector3 flyFrom, flyTo, flyVel;

        void Leave(Vector3 to, float high, float time, bool pounce)
        {
            if (pounce)
                Pounces++;
            else Vaults++;
            flyFrom = transform.position;
            flyTo = to;
            flyHigh = high;
            flyAt = Time.time;
            flyFor = time;
            flyVel = (to - flyFrom) / time;
            flying = true;
            pouncing = pounce;
            struck = false;
            nav.enabled = false;
        }

        /// Down on a parachute.
        public void Glide(Vector3 from, Vector3 to, float time)
        {
            transform.position = from;
            Leave(to, 1.2f, time, false);
            quick = true;
        }

        bool Fly(Player p, float now)
        {
            if (!flying) return false;
            float u = Mathf.Clamp01((now - flyAt) / flyFor);
            transform.position = Vector3.Lerp(flyFrom, flyTo, u) + Vector3.up * (4 * flyHigh * u * (1 - u));
            Vector3 d = p.transform.position - transform.position;
            float y = d.y;
            d.y = 0;
            if (pouncing && !struck && u > 0.25f && d.magnitude < 0.85f && y < 0.7f && !p.Dead)
            {
                struck = true;
                bool safe = p.Dodging;
                p.Hurt(16, transform.position - flyVel * 0.2f);
                if (safe)
                    struck = false;
                else if (Hud.I) Hud.I.Shout("ガブッ！", p.Chest + Vector3.up * 0.2f, 1.3f);
            }
            if (u < 1) return true;
            if (tumbling)
            {
                tumbling = false;
                Fall(Vector3.zero, 0.9f);
                return true;
            }
            flying = false;
            attackAt = -1;
            transform.position = flyTo;
            nav.enabled = true;
            nav.Warp(flyTo);
            nav.velocity = Vector3.ClampMagnitude(flyVel, 3);
            if (pouncing && !struck)
            {
                Fall(flyVel * 0.55f + Vector3.up * 0.5f, 1.0f);
                if (Hud.I) Hud.I.Shout("ズザーッ！", flyTo + Vector3.up * 0.5f, 1.2f);
            }
            else if (!pouncing && !quick && !neat && Random.value < 0.4f)
            {
                Fall(flyVel * 0.8f + Vector3.up * 0.4f, 0.7f);
                if (Hud.I) Hud.I.Shout("ドテッ！", flyTo + Vector3.up * 0.5f, 1.1f);
            }
            neat = false;
            return true;
        }

        /// Runners do not wait until they are close: a crouch, then a jump at her throat. Whoever misses lies on the road.
        bool Pounce(Player p, Vector3 to, float dist, float now)
        {
            if (pounceAt > 0)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 240 * Time.deltaTime);
                if (now < pounceAt) return true;
                pounceAt = -1;
                Vector3 goal = p.transform.position + Vector3.ProjectOnPlane(p.Velocity, Vector3.up) * 0.22f;
                goal = transform.position + Vector3.ClampMagnitude(goal - transform.position, 5.8f);
                if (NavMesh.SamplePosition(goal, out var h, 1.4f, -1))
                {
                    Leave(h.position, 0.45f, 0.40f, true);
                    attackAt = now + 0.34f;
                    reach = 5;
                    Sfx.Play(Sfx.Dash, transform.position, 0.7f, 0.9f);
                    Sfx.Play(Sfx.Groan, transform.position, 1, 1.7f);
                }
                return true;
            }
            if (kind != ZombieKind.Runner || Golden || now < nextPounce || dist < 2.8f || dist > 5.6f || !p.Grounded || Limping || p.Dead
                || !Sees(p))
                return false;
            nextPounce = now + Random.Range(3.5f, 6.5f);
            pounceAt = now + 0.40f;
            attackEnd = now + 1.0f;
            Act("Pounce");
            if (Hud.I) Hud.I.Shout("ギャッ！", headBone.position + Vector3.up * 0.3f, 0.9f);
            return true;
        }

        /// A cover between it and her: over it, or through it.
        bool Climb(Player p, Vector3 to, float dist, float now)
        {
            if (now < nextLook || dist < 0.9f || dist > 14 || Limping) return false;
            nextLook = now + 0.18f;
            Vector3 dir = to / dist, foot = transform.position + Vector3.up * 0.4f;
            if (!Physics.Raycast(foot, dir, out var h, 1.45f, 1 << Layers.Thin, QueryTriggerInteraction.Ignore)) return false;
            var c = Cover.Of(h.collider);
            if (!c || !c.low) return false;
            if (kind == ZombieKind.Worker || c.gas)
            {
                if (c.gas || now < attackEnd) return false;
                attackEnd = now + 1.25f;
                Act("Attack");
                c.Hit(70, h.point, dir);
                transform.rotation = Quaternion.LookRotation(dir);
                return true;
            }
            Vector3 land = transform.position + dir * (h.distance + c.Deep(h.point, dir) + 0.55f);
            if (!NavMesh.SamplePosition(land, out var g, 0.7f, -1) || Vector3.Dot(g.position - h.point, dir) < 0.2f)
                return false;
            transform.rotation = Quaternion.LookRotation(dir);
            Act("Vault");
            Leave(g.position, 0.80f, quick ? 0.50f : 0.68f, false);
            Sfx.Play(Sfx.Jump, transform.position, 0.6f, 0.8f);
            return true;
        }

        /// Under the crosshair for a moment too long: a quick step out of the line.
        void Wary(Player p, float dist, float now)
        {
            if (!quick || now < nextStep) return;
            nextStep = now + 0.1f;
            if (dist < 4 || dist > 22 || p.gun.Blade || Limping || Golden) return;
            Vector3 d = Core - p.rig.transform.position;
            if (Vector3.Angle(d, p.rig.Forward) > 1.2f + 34 / Mathf.Max(d.magnitude, 1) * 0.6f || !Sees(p))
            {
                aimed = 0;
                return;
            }
            aimed += 0.1f;
            if (aimed < (kind == ZombieKind.Samurai ? 0.25f : 0.38f)) return;
            aimed = 0;
            nextStep = now + Random.Range(1.5f, 3.4f);
            Vector3 s = Vector3.Cross(Vector3.up, d).normalized * (Random.value < 0.5f ? -1 : 1);
            if (NavMesh.Raycast(transform.position, transform.position + s * 1.7f, out _, -1)) s = -s;
            knock = s * (kind == ZombieKind.Samurai ? 7.2f : 6.2f);
            joltVel += Vector3.Cross(Vector3.up, s) * 330;
            Fx.I.Dust(transform.position, 0.8f, 4, new Color(0.95f, 0.92f, 0.9f), 0.2f);
            if (kind == ZombieKind.Samurai && Hud.I) Hud.I.Shout("見切った", headBone.position + Vector3.up * 0.35f, 1);
        }

        /// Whatever stands around flies at her.
        bool Hurl(Player p, Vector3 to, float dist, float now)
        {
            if (throwAt > 0)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 260 * Time.deltaTime);
                if (now < throwAt) return true;
                throwAt = -1;
                if (held)
                {
                    Throws++;
                    held.Fly(p.Chest + Vector3.ProjectOnPlane(p.Velocity, Vector3.up) * 0.3f + Vector3.down * 0.2f, 13.5f, 14);
                    held = null;
                    Sfx.Play(Sfx.Swing, transform.position, 0.8f, 0.8f);
                }
                return true;
            }
            if (!thrower || now < nextThrow || dist < 5 || dist > 15 || p.Dead || gone[7] || !Sees(p) || Junk.Flying > 1)
                return false;
            nextThrow = now + Random.Range(5f, 9f);
            held = Junk.Take(bone[RArm + 2], kind == ZombieKind.Worker ? 0 : Random.Range(1, 3));
            if (!held) return false;
            throwAt = now + 0.50f;
            attackEnd = now + 1.35f;
            Act("Throw");
            if (Hud.I) Hud.I.Shout("おりゃっ！", headBone.position + Vector3.up * 0.35f, 1);
            return true;
        }

        /// The dead lie where they please, and somebody always stumbles.
        void Stumble(float now)
        {
            if (now < nextTrip) return;
            nextTrip = now + 0.12f;
            if (nav.velocity.sqrMagnitude < 4) return;
            foreach (var c in Game.I.Corpses)
                if (c && c != tripped && (c.bodies[0].position - transform.position).sqrMagnitude < 0.5f)
                {
                    tripped = c;
                    if (Random.value > 0.28f) return;
                    Trips++;
                    Vector3 v = nav.velocity;
                    Fall(v * 0.35f + Vector3.up * 1.3f, 0.8f);
                    if (Hud.I) Hud.I.Shout("あっ…", transform.position + Vector3.up * 1.2f, 1.1f);
                    return;
                }
        }

        void Act(string trigger)
        {
            if (anim.enabled) anim.SetTrigger(trigger);
        }

        void Shoved()
        {
            if (knock.sqrMagnitude > 0.01f && nav.enabled)
            {
                nav.Move(knock * Time.deltaTime);
                knock = Vector3.MoveTowards(knock, Vector3.zero, 14 * Time.deltaTime);
            }
        }

        /// Is there a cover between this one and her? Then the cover pays for it.
        bool Behind(Player p, float damage) => Cover.Between(transform.position, p.transform.position, damage);

        /// Falls into the scene from a roof.
        public void DropIn(float height, Vector3 drift)
        {
            anim.transform.localPosition = Vector3.up * (height / Mathf.Max(0.01f, transform.lossyScale.y));
            Fall(drift, 1.0f);
            foreach (var b in bodies)
                if (!b.isKinematic) b.angularVelocity = Random.insideUnitSphere * 3;
            Sfx.Play(Sfx.Slow, transform.position + Vector3.up * height, 0.5f, 1.8f);
            if (Hud.I) Hud.I.Shout("ヒュー…", transform.position + Vector3.up * height, 1.4f);
        }

        /// A blast tears off what is weakest.
        public void Rip(Vector3 from)
        {
            int s = Random.value < 0.5f ? 0 : 1;
            if (gone[s == 0 ? 5 : 9]) return;
            var b = bodies[s == 0 ? 6 : 10];
            Vector3 d = (b.position - from).normalized;
            LoseLeg(s, new Blow { damage = 50, point = b.position, dir = d, along = Vector3.right, part = b.GetComponent<Collider>(),
                style = Style.Shot, force = 40 });
        }

        void DropHeld()
        {
            if (held)
            {
                held.Drop(Vector3.up);
                held = null;
            }
        }
    }
}
