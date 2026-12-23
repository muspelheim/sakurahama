using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// What can come between a zombie and its work: tears, glue, a cat, morning exercises, a strike.
    public partial class Zombie
    {
        float blindUntil = -9, stuckUntil = -9, danceUntil = -9, nextRoam;
        Vector3 roam;
        public bool Stuck => Time.time < stuckUntil;
        public bool Blinded => Time.time < blindUntil;
        public bool Dancing => Time.time < danceUntil;

        /// Wasabi: it runs, but not where it wants to.
        public void Blind(float seconds)
        {
            if (Big || !Alive) return;
            if (!Blinded)
            {
                Sfx.Play(Sfx.Groan, transform.position, 0.9f, 1.8f);
                if (Random.value < 0.35f) Hud.I?.Shout("目がぁぁ！", headBone.position + Vector3.up * 0.3f, 1.1f);
                if (Random.value < 0.25f) Manga.I?.Say(Manga.Who.Zombie, Lines.Pick(Lines.Wasabi), 0.5f);
                attackAt = spitAt = pounceAt = throwAt = -1;
                DropHeld();
            }
            blindUntil = Time.time + seconds;
        }

        /// Has no idea where she is: strolls about, quietly.
        public void Grope(float seconds)
        {
            if (Big || !Alive || pounceAt > 0 || Time.time < attackEnd) return;
            lostUntil = Time.time + seconds;
        }

        float lostUntil = -9;

        /// Wind and the like: speeds up to 'most', and no further.
        public void Push(Vector3 v, float most = 2.6f)
        {
            if (Alive && pose != Pose.Down && knock.magnitude < most) knock = Vector3.ClampMagnitude(knock + v, most);
        }

        public void Stick(float seconds)
        {
            if (!Big) stuckUntil = Mathf.Max(stuckUntil, Time.time + seconds);
        }

        /// Radio gymnastics are compulsory.
        public void Exercise(float seconds)
        {
            if (Big || !Alive) return;
            danceUntil = Time.time + seconds;
            attackAt = spitAt = pounceAt = throwAt = -1;
            DropHeld();
        }

        float chillUntil = -9;
        bool chilled;

        /// Frozen fish does this to people.
        public void Chill(float seconds)
        {
            if (Big || !Alive || pose != Pose.Up) return;
            if (Time.time > chillUntil)
            {
                Fx.I.Glitter(Core, new Color(0.7f, 0.95f, 1), 30, 2);
                Sfx.Play(Sfx.Ting, Core, 0.6f, 1.4f);
                Hud.I?.Shout("カチーン！", headBone.position + Vector3.up * 0.3f, 1.3f);
            }
            chillUntil = Time.time + seconds;
            attackAt = spitAt = pounceAt = throwAt = -1;
        }

        /// Somebody is about to do something to it: it stays down.
        public void Stay(float seconds)
        {
            if (pose == Pose.Down) downFor = Mathf.Max(downFor, Time.time - downAt + seconds);
            stunned = Mathf.Max(stunned, Time.time + seconds);
        }

        public bool Kneeling => Big && Alive && act == Move.Stagger;
        public Gib Behead(Vector3 fling) => Sever(Limb.Head, fling, true);

        /// True = it has other things to do than to eat her.
        bool Mood(Player p, float now)
        {
            if (now < chillUntil != chilled)
            {
                chilled = !chilled;
                anim.speed = chilled ? 0 : 1;
            }
            if (chilled)
            {
                nav.isStopped = true;
                nav.velocity = Vector3.zero;
                if ((Time.frameCount + role) % 7 == 0) Fx.I.Glitter(Core, new Color(0.75f, 0.95f, 1), 1, 0.4f);
                return true;
            }
            if (Striking)
            {
                Protest(p, now);
                return true;
            }
            if (Dancing)
            {
                nav.isStopped = true;
                nav.velocity = Vector3.zero;
                if (!dancing)
                {
                    dancing = true;
                    anim.CrossFadeInFixedTime("Dance", 0.2f);
                }
                return true;
            }
            if (dancing)
            {
                dancing = false;
                anim.CrossFadeInFixedTime("Move", 0.25f);
            }
            if (Blinded)
            {
                Cry(now);
                return true;
            }
            if (now < lostUntil)
            {
                Cry(now, true);
                return true;
            }
            var cat = Decoy.Now;
            if (cat && !Golden && fuse <= 0 && (cat.transform.position - transform.position).sqrMagnitude < 19 * 19
                && (p.transform.position - transform.position).sqrMagnitude > 1.2f)
            {
                Adore(cat.transform.position, now);
                return true;
            }
            return false;
        }

        bool dancing;

        /// Arms up, arms down, bend to the left, bend to the right. Everybody at the same moment, or it does not count.
        void Stretch()
        {
            float beat = Time.time / 1.1f, bar = Mathf.Repeat(beat / 4, 1);
            float lift = 0.5f - 0.5f * Mathf.Cos(beat * Mathf.PI * 2), swing = Mathf.Sin(beat * Mathf.PI);
            Vector3 f = transform.forward, r = transform.right;
            var look = Quaternion.LookRotation(f);
            bool bend = bar > 0.5f;
            var body = bend ? Quaternion.AngleAxis(swing * 34, f) : Quaternion.AngleAxis(-10 * lift, r);
            Twist(Spine, bend ? Quaternion.AngleAxis(swing * 17, f) : Quaternion.identity);
            Twist(Chest, bend ? Quaternion.AngleAxis(swing * 17, f) : Quaternion.identity);
            for (int i = 0; i < 2; i++)
            {
                int k = i == 0 ? LArm : RArm;
                float s = i == 0 ? -1 : 1, up = bend ? s * swing > 0 ? -62 : 118 : Mathf.Lerp(-72, 84, lift);
                for (int j = 0; j < 3; j++)
                    if (bone[k + j]) bone[k + j].rotation = body * Quaternion.AngleAxis(s * up, f) * look * tpose[k + j];
            }
        }

        void Cry(float now, bool calm = false)
        {
            if (now > nextRoam || (roam - transform.position).sqrMagnitude < 0.5f)
            {
                nextRoam = now + Random.Range(0.5f, 1.1f);
                var o = Random.insideUnitCircle.normalized * Random.Range(2f, 5f);
                roam = NavMesh.SamplePosition(transform.position + new Vector3(o.x, 0, o.y), out var h, 2, -1) ? h.position
                    : transform.position;
                if (nav.isOnNavMesh) nav.SetDestination(roam);
            }
            nav.speed = calm ? 0.8f : Limping ? 1.5f : 3.9f;
            nav.isStopped = now < stunned || Stuck;
            Shoved();
            float v = nav.velocity.magnitude;
            anim.SetFloat("Speed", v, 0.1f, Time.deltaTime);
            anim.SetFloat("Pace", v > 3 ? Mathf.Clamp(v / 4.8f, 0.6f, 1.2f) : Mathf.Clamp(v / 1.25f, 0.7f, 1.7f));
            if (!calm && (Time.frameCount + role) % 5 == 0)
                Fx.I.Glitter(headBone.position + transform.forward * 0.12f, new Color(0.55f, 0.85f, 1), 1, 1.8f);
            if (v < 2) return;
            foreach (var z in Game.I.Alive)
                if (z != this && !z.Big && z.pose == Pose.Up && (z.transform.position - transform.position).sqrMagnitude < 0.45f)
                {
                    Vector3 d = (z.transform.position - transform.position).normalized;
                    Fall(-d * 1.8f + Vector3.up * 1.5f, 1.2f);
                    z.Fall(d * 2.2f + Vector3.up * 1.5f, 1.2f);
                    Hud.I?.Shout("ゴチン！", headBone.position, 1.3f);
                    Sfx.Play(Sfx.Clang, headBone.position, 0.5f, 0.7f);
                    return;
                }
        }

        void Adore(Vector3 cat, float now)
        {
            Vector3 to = cat - transform.position;
            to.y = 0;
            float d = to.magnitude, ring = 1.05f + 0.35f * Mathf.Abs(Mathf.Sin(tilt));
            if (now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + 0.25f;
                nav.SetDestination(cat - to.normalized * ring);
            }
            nav.speed = Limping ? 1.6f : 4.2f;
            nav.isStopped = d < ring + 0.25f || now < stunned || Stuck;
            Shoved();
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 200 * Time.deltaTime);
            anim.SetFloat("Speed", nav.velocity.magnitude, 0.12f, Time.deltaTime);
            if (d > ring + 0.5f || now < groan) return;
            groan = now + Random.Range(1.5f, 4f);
            Hud.I?.Shout(Random.value < 0.5f ? "かわいい…" : "尊い…", headBone.position + Vector3.up * 0.3f, 0.9f);
        }
    }
}
