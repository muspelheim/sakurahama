using UnityEngine;

namespace Street
{
    /// Teamwork: whoever has no legs climbs onto the shoulders of whoever has no arms. Together they are one complete employee, and a tall one.
    public partial class Zombie
    {
        Zombie mount, rider;
        float seekAt;
        bool mate;
        /// Sits on somebody's shoulders.
        public bool Riding => pose == Pose.Ride;
        public bool Carrying => rider;
        public static int Tandems;

        static bool Bears(Zombie z) => z.Alive && !z.Big && !z.Golden && !z.Doomed && !z.flying && !z.rider && !z.chilled
            && z.pose == Pose.Up && z.fuse <= 0;

        /// A crawler looks for a pair of legs. True = it is on its way there.
        bool Hitch(float now)
        {
            if (Hands == 0 || Golden || Big || kind == ZombieKind.Bomber || now < stunned || now < attackEnd || now < seekAt && !mate)
                return false;
            mate = false;
            Zombie best = null;
            float near = 10;
            foreach (var z in Game.I.Alive)
            {
                if (z == this || !Bears(z) || z.Hands > 0 && z.kind != ZombieKind.Worker) continue;
                float d = Vector3.Distance(z.transform.position, transform.position);
                if (d >= near) continue;
                near = d;
                best = z;
            }
            if (!best || (Player.I.transform.position - transform.position).sqrMagnitude < 2.6f) return false;
            // The one with the legs waits for its colleague.
            if (near < 5) best.stunned = Mathf.Max(best.stunned, now + 0.35f);
            if (near < 1.15f)
            {
                Board(best, true);
                return true;
            }
            if (now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + 0.3f;
                nav.SetDestination(best.transform.position);
            }
            return mate = true;
        }

        public void Board(Zombie z, bool climb)
        {
            mount = z;
            z.rider = this;
            if (climb) Keep(0.55f);
            pose = Pose.Ride;
            nav.enabled = false;
            anim.enabled = true;
            anim.speed = 1;
            anim.Play("Move", 0, Random.value);
            anim.SetFloat("Speed", 0);
            attackAt = -1;
            attackEnd = Time.time + 0.8f;
            Tandems++;
            if (!climb) return;
            Hud.I?.Shout("合体！！", z.headBone.position + Vector3.up * 0.7f, 2);
            Sfx.Play(Sfx.Taiko, z.Core, 0.8f, 1.2f);
            Fx.I.Glitter(z.Core + Vector3.up * 0.5f, new Color(1, 0.85f, 0.4f), 24, 3);
            Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(Lines.Tandem), 0.8f);
        }

        /// Came to work without it.
        public void Shed(Limb l) => Sever(l, Vector3.zero, false);

        /// One without arms, one without legs, both hired on the same day.
        public static void Pair(Zombie below, Zombie above)
        {
            below.Sever(Limb.ArmL, Vector3.zero, false);
            below.Sever(Limb.ArmR, Vector3.zero, false);
            above.Sever(Limb.LegL, Vector3.zero, false);
            above.Sever(Limb.LegR, Vector3.zero, false);
            if (above.skirt) above.skirt.enabled = false;
            above.Board(below, false);
        }

        /// Rides: claws from above, over every cover.
        void Ride(Player p, float now)
        {
            if (!mount || !mount.Alive || mount.pose != Pose.Up)
            {
                if (mount) mount.rider = null;
                mount = null;
                Tumble(Vector3.up * 2);
                return;
            }
            Vector3 to = p.transform.position - transform.position;
            to.y = 0;
            float dist = to.magnitude;
            if (now > attackEnd && now > stunned && !p.Dead && Game.Playing && !Blinded && dist < 1.55f)
            {
                attackEnd = now + 1.3f;
                attackAt = now + 0.5f;
                struck = false;
                Act("Attack");
                Sfx.Play(Sfx.Groan, transform.position, 0.8f, 1.4f);
            }
            if (attackAt > 0 && now >= attackAt && !struck)
            {
                struck = true;
                attackAt = -1;
                if (dist < 1.75f && p.transform.position.y < transform.position.y + 1.4f)
                    p.Hurt(Breed.claws * 1.1f, transform.position);
            }
            if (now > groan)
            {
                groan = now + Random.Range(3f, 8f);
                Sfx.Play(Sfx.Groan, transform.position, 0.6f, Random.Range(1f, 1.3f));
            }
        }

        /// After the animators of both, called by whoever is below: hips on the shoulders, whatever is left of the legs over the chest.
        void Saddle(float dt)
        {
            if (!Alive || !mount || !mount.bone[Neck]) return;
            Settle(dt);
            transform.rotation = mount.transform.rotation;
            Vector3 f = transform.forward, r = transform.right,
                seat = mount.bone[Neck].position - f * (0.09f * Size) + Vector3.up * (0.07f * Size);
            // Upright, like on a horse that is late for work. Only the arms keep what the animator says.
            var look = Quaternion.LookRotation(f);
            var sway = Quaternion.AngleAxis(9 + 5 * Mathf.Sin(Time.time * 3.1f + tilt),
                r) * Quaternion.AngleAxis(7 * Mathf.Sin(Time.time * 2.3f + tilt), f) * Turn(jolt * 0.7f);
            void Put(int b, Quaternion q)
            {
                if (bone[b]) bone[b].rotation = q * look * tpose[b];
            }
            Put(Hip, Quaternion.identity);
            transform.position += seat - bone[Hip].position;
            for (int i = 0; i < 2; i++)
            {
                int g = i == 0 ? LLeg : RLeg;
                float side = i == 0 ? -1 : 1;
                Put(g, Quaternion.AngleAxis(side * 16, Vector3.up) * Quaternion.AngleAxis(-78, r));
                Put(g + 1, Quaternion.AngleAxis(-8 + 9 * Mathf.Sin(Time.time * 4 + i * 2), r));
            }
            Put(Spine, Quaternion.Slerp(Quaternion.identity, sway, 0.5f));
            Put(Chest, sway);
            Put(Upper, sway);
            Put(Neck, sway);
            Vector3 see = Player.I.Chest - bone[Head].position;
            Put(Head, Quaternion.identity);
            if (see.sqrMagnitude > 0.01f)
                bone[Head].rotation = Turn(nod) * Quaternion.RotateTowards(look, Quaternion.LookRotation(see), 50) * Quaternion.Euler(0,
                    0, tilt) * tpose[Head];
            Ease();
        }

        /// The partnership is dissolved. Whoever sat on top falls off.
        void Unhitch(Vector3 v)
        {
            if (mount)
            {
                mount.rider = null;
                mount = null;
                if (pose == Pose.Ride) pose = Pose.Up;
                seekAt = Time.time + 3;
            }
            if (!rider) return;
            var r = rider;
            rider = null;
            r.mount = null;
            r.Tumble(v);
        }

        void Tumble(Vector3 v)
        {
            pose = Pose.Up;
            seekAt = Time.time + 3;
            if (Alive) Fall(v * 0.6f + Vector3.up * 1.8f + transform.forward * 1.2f, 0.8f);
        }
    }
}
