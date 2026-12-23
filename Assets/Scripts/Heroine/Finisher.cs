using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// One second of bad manners with somebody who is already down: a stab, a golf lesson, or a shot over the shoulder without looking.
    public class Finisher : Stunt
    {
        enum Way { Stab, Golf, Cool }
        Way way;
        Zombie z;
        bool done;
        float yaw, hit, length;
        Vector3 from, to, spot, side;
        int last = -1;
        public int Count { get; private set; }
        public override float Yaw => yaw;

        /// Somebody lying or crawling within reach, or a boss on one knee.
        public Zombie Victim()
        {
            if (Now || p.Dead || !p.Grounded) return null;
            Vector3 f = Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward;
            Zombie best = null;
            float score = 9;
            foreach (var q in Game.I.Alive)
            {
                bool boss = q.Big && q.Kneeling;
                if (!boss && (!q.Low && !q.Fallen || q.Big)) continue;
                Vector3 d = q.Spot - p.transform.position;
                float m = Vector3.ProjectOnPlane(d, Vector3.up).magnitude, s = m - Vector3.Dot(d.normalized, f) * 0.7f;
                if (m > (boss ? 3 : 1.9f) || Mathf.Abs(d.y) > 1 || s >= score) continue;
                score = s;
                best = q;
            }
            return best;
        }

        public bool Begin(Zombie v)
        {
            if (!v || !Enter(0.12f)) return false;
            z = v;
            done = false;
            Count++;
            int k = Random.Range(0, 3);
            if (k == last) k = (k + 1) % 3;
            if (v.Big) k = 0;
            last = k;
            way = (Way)k;
            spot = v.Spot;
            Vector3 d = Vector3.ProjectOnPlane(spot - transform.position, Vector3.up);
            d = d.sqrMagnitude < 0.01f ? Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward : d.normalized;
            yaw = Quaternion.LookRotation(way == Way.Cool ? -d : d).eulerAngles.y;
            from = transform.position;
            to = spot - d * (v.Big ? 1.5f : way == Way.Golf ? 0.85f : 0.62f);
            to.y = from.y;
            side = Quaternion.Euler(0, Random.value < 0.5f ? 65 : -65, 0) * -d;
            hit = way == Way.Stab ? 0.62f : way == Way.Golf ? 0.70f : 0.75f;
            length = way == Way.Cool ? 1.75f : 1.45f;
            v.Stay(2);
            if (way != Way.Cool) p.gun.Hide(true);
            Sfx.Play(Sfx.Slow, transform.position, 0.5f, 1.5f);
            Sfx.Play(way == Way.Stab ? Sfx.Unsheathe : Sfx.Swing, transform.position, 0.7f, 0.9f);
            return true;
        }

        public override void Step()
        {
            float t = T;
            if (z && z.Alive) spot = z.Spot;
            Vector3 want = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t / 0.32f)) - transform.position;
            want.y = -0.02f;
            p.Body.Move(want);
            Vector3 look = Vector3.Lerp(p.Chest, spot + Vector3.up * 0.2f, way == Way.Cool ? 0.25f : 0.45f);
            if (way == Way.Cool)
                p.rig.Film((transform.position + Quaternion.Euler(0, yaw + 24, 0) * Vector3.forward * (2.3f - 0.25f * t)
                    + Vector3.up * 0.75f, look, 50));
            else p.rig.Film((spot + side * (2.5f - 0.3f * t) + Vector3.up * (0.5f + (z && z.Big ? 0.9f : 0)), look, 50));
            if (!done && t > hit)
            {
                done = true;
                Land();
            }
            World = done ? Mathf.Lerp(0.18f, 0.6f, (t - hit) / (length - hit)) : 0.12f;
            if (t < length) return;
            p.gun.Hide(false);
            p.melee.Sheathe();
            Leave();
        }

        void Land()
        {
            p.Fury.Add(0.10f);
            p.Splash(0.1f);
            Manga.I?.Impact(way == Way.Stab);
            Hud.I?.Lens(3);
            if (!z || !z.Alive) return;
            Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            if (z.Big)
            {
                z.Take(new Blow { damage = z.MaxHp * 0.10f + 120, point = z.Core, dir = f, along = Vector3.right, range = 1,
                    part = z.bodies[1].GetComponent<Collider>(), style = Style.Knife, force = 20, finisher = true });
                Gore.I.Burst(z.Core, -f + Vector3.up, 40);
                Hud.I?.Shout("接客終了！！", z.Core + Vector3.up, 2.2f);
                return;
            }
            Vector3 head = z.headBone.position;
            var b = new Blow { damage = 99999, point = head, dir = f, along = Vector3.right, range = 1, style = Style.Blade,
                force = 14, finisher = true };
            switch (way)
            {
                case Way.Stab:
                    b.style = Style.Knife;
                    b.dir = Vector3.down;
                    b.part = z.bodies[1].GetComponent<Collider>();
                    b.point = z.Core;
                    z.Take(b);
                    Gore.I.Burst(b.point, Vector3.up * 2, 40);
                    Hud.I?.Shout("ザクッ！！", b.point + Vector3.up * 0.6f, 2);
                    break;
                case Way.Golf:
                    var gib = z.Behead(f * 9 + Vector3.up * 5);
                    b.part = z.bodies[1].GetComponent<Collider>();
                    b.style = Style.Bullet;
                    z.Take(b);
                    Hud.I?.Shout("ナイスショット！！", head + Vector3.up * 0.6f, 2.1f);
                    Sfx.Play(Sfx.Clang, head, 1, 1.4f);
                    if (gib) Drive(gib, head, f);
                    break;
                default:
                    b.style = Style.Shot;
                    b.part = z.bodies[2].GetComponent<Collider>();
                    b.dir = -f;
                    b.hole = 0.02f;
                    z.Take(b);
                    Sfx.Play(Sfx.Pistol, transform.position, 1, 0.9f);
                    Manga.I?.Cool();
                    break;
            }
        }

        /// The ball finds the next hole by itself.
        static void Drive(Gib g, Vector3 at, Vector3 f)
        {
            Zombie goal = null;
            float best = 24;
            foreach (var q in Game.I.Alive)
            {
                Vector3 d = q.Core - at;
                if (d.magnitude > best || Vector3.Dot(d.normalized, f) < 0.3f) continue;
                best = d.magnitude;
                goal = q;
            }
            Vector3 v = f * 16 + Vector3.up * 3.5f;
            if (goal)
            {
                Vector3 d = goal.Core - at;
                float time = Mathf.Max(0.15f, d.magnitude / 18);
                v = d / time + Vector3.up * (0.5f * Missile.G * time);
            }
            g.Hold(true);
            Missile.Launch(g.transform, g, g.transform.InverseTransformPoint(g.Root.position), at, v, 0.25f);
        }

        public override void Pose()
        {
            float t = T, k = Mathf.SmoothStep(0, 1, t / 0.3f), s = Mathf.Clamp01((t - hit + 0.14f) / 0.14f),
                after = Mathf.SmoothStep(0, 1, (t - hit - 0.45f) / 0.3f);
            Quaternion body = Quaternion.Euler(0, p.ModelYaw, 0);
            s = s * s;
            if (way == Way.Stab)
            {
                p.Bend(Mathf.Lerp(-12 * k, 52, s) * (1 - after * 0.8f), 0, body, Mathf.Lerp(0, 35, s));
                Vector3 up = p.Chest + body * new Vector3(0, 0.46f, 0.10f), down = p.Chest + body * new Vector3(0, -0.36f, 0.34f),
                    at = Vector3.Lerp(Vector3.Lerp(p.Chest + body * new Vector3(0, 0, 0.3f), up, k), down, s),
                    blade = (body * new Vector3(0, -1, 0.22f)).normalized;
                Vector3 hilt = Player.Grip(p.left, at, blade, body * new Vector3(-1, -0.2f, 0));
                Knife(hilt, blade);
                p.right.fist = true;
                Player.Solve(p.right, hilt + Vector3.up * 0.07f, body * new Vector3(-0.8f, 0, 0.5f), body * new Vector3(-0.3f, 0, 1),
                    body * new Vector3(1, -0.2f, 0));
                return;
            }
            if (way == Way.Golf)
            {
                // Feet apart, eye on the ball.
                float swing = t < hit - 0.14f ? -88 * k : Mathf.Lerp(-88, 105, Mathf.Clamp01((t - hit + 0.14f) / 0.24f));
                p.Bend(24, swing * 0.35f, body, 22);
                Vector3 dir = body * Quaternion.Euler(0, 0, swing) * Vector3.down,
                    at = p.Chest + body * new Vector3(0, -0.10f, 0.16f) + dir * 0.30f;
                Vector3 hilt = Player.Grip(p.left, at, (dir + body * Vector3.forward * 0.35f).normalized, body * new Vector3(-1, -0.3f, 0));
                Knife(hilt, (dir + body * Vector3.forward * 0.35f).normalized, 2.6f);
                p.right.fist = true;
                Player.Solve(p.right, hilt + dir * 0.06f, body * new Vector3(-0.8f, -0.3f, 0.5f), body * new Vector3(-0.3f, 0, 1),
                    body * new Vector3(1, -0.2f, 0));
                return;
            }
            // Looks at the camera, points the gun behind her.
            var g = p.gun;
            p.Bend(-4, 14, body, -2);
            Vector3 aim = (z ? z.bodies[2].worldCenterOfMass : spot) - p.right.up.position,
                hold = p.right.up.position + aim.normalized * (g.kind == WeaponKind.Pistol ? 0.42f : 0.20f);
            if (g.Blade)
            {
                Vector3 h = Player.Grip(p.right, hold, aim.normalized, body * Vector3.right);
                g.bladeR.SetPositionAndRotation(h, Quaternion.LookRotation(aim));
                g.bladeL.SetPositionAndRotation(g.holsterL.position, g.holsterL.rotation);
            }
            else
            {
                var rot = Quaternion.LookRotation(aim, body * Vector3.back) * Quaternion.Euler(done ? -26 * Mathf.Exp(-(t - hit) * 7) : 0,
                    0, 0);
                g.transform.SetPositionAndRotation(hold - rot * Vector3.forward * (g.kind == WeaponKind.Pistol ? 0 : 0.2f), rot);
                g.flash.enabled = g.flashMesh.enabled = done && t < hit + 0.07f;
                p.right.fist = false;
                Player.Solve(p.right, g.gripR.position, (rot * new Vector3(0, -0.6f, 0.7f)).normalized, rot * Vector3.left,
                    body * Vector3.right);
            }
            p.left.fist = false;
            Player.Solve(p.left, p.Hips.position + p.model.rotation * new Vector3(-0.17f, 0.08f, 0.05f),
                p.model.rotation * new Vector3(0.7f, -0.3f, 0.4f), p.model.rotation * Vector3.right,
                p.model.rotation * new Vector3(-1, 0.1f, -0.4f));
        }

        void Knife(Vector3 hilt, Vector3 blade, float scale = 1)
        {
            var k = p.melee.tanto;
            if (k.parent != transform) k.SetParent(transform, true);
            k.localScale = Vector3.one * scale;
            k.SetPositionAndRotation(hilt, Quaternion.LookRotation(blade, Vector3.up));
        }
    }
}
