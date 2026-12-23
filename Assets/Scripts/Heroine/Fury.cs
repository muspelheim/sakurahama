using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// The rage meter and what it pays for: the world stops, she says something long, dashes through everybody, sheathes the knife, and only then do they notice.
    public class Fury : MonoBehaviour
    {
        public static Fury I { get; private set; }
        public float Value { get; private set; }
        public bool Full => Value >= 1;
        public bool On { get; private set; }
        public float FullAt { get; private set; } = -9;
        /// How fast the world runs meanwhile.
        public float World { get; private set; } = 1;
        /// Counts strikes, so that every one has another name.
        public int Used { get; private set; }

        public const float Talk = 1.75f, Rush = 0.20f, Hush = 1.55f, Fall = 1.15f;
        const float Click = Talk + Rush + Hush, Reach = 8.5f;
        Player p;
        float at, yaw, nextCut;
        Vector3 from, to, dir;
        int stage, cut;
        readonly List<Zombie> doomed = new List<Zombie>();
        Transform beam;
        Material beamMat;
        bool said;
        float T => Clock.Field - at;
        public float Yaw => stage == 3 && T > Click + Fall * 0.45f ? yaw + 180 : yaw;

        void Awake() => I = this;
        void Start() => p = GetComponent<Player>();

        /// Kills, close escapes and grandmother's advice fill it.
        public void Add(float v)
        {
            if (On || !p || p.Dead) return;
            bool was = Full;
            Value = Mathf.Clamp01(Value + v);
            if (was || !Full) return;
            FullAt = Clock.Now;
            Sfx.Play(Sfx.Ting, transform.position, 0.9f, 0.75f);
            Sfx.Play(Sfx.Taiko, transform.position, 0.8f, 1);
            Hud.I?.Toast("RAGE IS FULL     X  \u5965\u7fa9");
        }

        public bool Begin()
        {
            if (!Full || On || p.Dead || !p.Grounded) return false;
            On = true;
            at = Clock.Field;
            stage = 0;
            cut = 0;
            said = false;
            Value = 0;
            yaw = p.rig.yaw;
            World = 0.03f;
            doomed.Clear();
            p.melee.Cancel();
            p.gun.Hide(true);
            Manga.I?.Technique(Used++);
            Sfx.Play(Sfx.Slow, transform.position, 0.8f, 1);
            Sfx.Play(Sfx.Unsheathe, transform.position, 0.8f, 0.7f);
            return true;
        }

        /// Death, restart or the end of the show.
        void End()
        {
            On = false;
            World = 1;
            Show(0, default, default);
            p.melee.Sheathe();
            p.gun.Hide(false);
            p.Redraw();
            foreach (var z in doomed)
                if (z) z.Doom(false, 0);
            doomed.Clear();
        }

        /// Called by the player instead of walking.
        public void Step()
        {
            float t = T;
            var cc = p.Body;
            if (stage == 0 && t >= Talk)
            {
                stage = 1;
                from = transform.position;
                dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                to = Landing();
                Mark();
                cc.enabled = false;
                p.Glow.Trail(Rush + 0.10f);
                Sfx.Play(Sfx.Dash, from, 1, 0.8f);
                Sfx.Play(Sfx.Slice, from, 1, 0.55f);
                Sfx.Play(Sfx.Boom, from, 0.45f, 1.5f);
                var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 7);
                Vector3 o = from + Vector3.up * 1.05f;
                Fx.I.Crescent(o, q, 1.2f, 8.5f, 0.55f, new Color(1, 0.55f, 0.75f, 1), 9);
                Fx.I.Crescent(o + Vector3.up * 0.1f, q * Quaternion.Euler(0, 0, -16), 0.8f, 6.5f, 0.5f, new Color(1, 0.97f, 0.9f, 1), 14);
                Fx.I.Dust(from, 3, 16, new Color(1, 0.9f, 0.95f));
                Manga.I?.Impact(true);
            }
            if (stage == 1)
            {
                float u = Mathf.Clamp01((t - Talk) / Rush);
                transform.position = Vector3.Lerp(from, to, u * u * (3 - 2 * u));
                if (u >= 1)
                {
                    stage = 2;
                    cc.enabled = true;
                    p.rig.yaw = yaw + 180;
                    p.rig.pitch = 3;
                    p.rig.Cut();
                    Manga.I?.Silence();
                }
            }
            if (stage == 2 && t >= Click)
            {
                stage = 3;
                nextCut = 0;
                Sfx.Play(Sfx.Click, transform.position, 1, 1);
                Manga.I?.Impact(false);
                World = 0.22f;
                doomed.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position
                    - transform.position).sqrMagnitude));
            }
            if (stage == 3)
            {
                float u = t - Click;
                while (cut < doomed.Count && u >= nextCut)
                {
                    nextCut += 0.055f;
                    Slay(doomed[cut++]);
                }
                World = Mathf.Lerp(0.22f, 1, Mathf.InverseLerp(Fall * 0.55f, Fall, u));
                if (u > 0.5f && !said)
                {
                    said = true;
                    Manga.I?.After(doomed.Count);
                }
                if (u >= Fall && cut >= doomed.Count) End();
            }
            else World = stage == 2 ? 0.015f : 0.03f;
            p.Glow.Burn = stage < 2 ? 1 : 0;
        }

        /// As far ahead as there is street.
        Vector3 Landing()
        {
            Vector3 me = transform.position;
            const int all = UnityEngine.AI.NavMesh.AllAreas;
            if (!UnityEngine.AI.NavMesh.SamplePosition(me, out var a, 1.5f, all)) return me;
            var end = UnityEngine.AI.NavMesh.Raycast(a.position, a.position + dir * Reach, out var h, all) ? h.position - dir * 0.35f
                : a.position + dir * Reach;
            if (Vector3.Dot(end - me, dir) < 1) return me;
            return end + Vector3.up * 0.03f;
        }

        /// Everybody near the path who is not behind a wall.
        void Mark()
        {
            foreach (var z in Game.I.Alive)
            {
                Vector3 q = z.Spot, near = from + Vector3.ClampMagnitude(dir * Mathf.Max(0, Vector3.Dot(q - from, dir)),
                    Vector3.Distance(from, to));
                if (Vector3.Distance(q, near) > 10.5f) continue;
                Vector3 eye = near + Vector3.up * 1.1f;
                if (Physics.Linecast(eye, z.Core, Layers.Walls, QueryTriggerInteraction.Ignore)) continue;
                doomed.Add(z);
                z.Doom(true, Talk + Rush + at + Random.Range(0.05f, 0.35f));
            }
        }

        void Slay(Zombie z)
        {
            if (!z || !z.Alive) return;
            z.Doom(false, 0);
            Vector3 away = Vector3.ProjectOnPlane(z.Spot - from, Vector3.up).normalized;
            if (away == Vector3.zero) away = dir;
            bool big = z.Big;
            var c = z.bodies[1].GetComponent<Collider>();
            z.Take(new Blow { damage = big ? z.MaxHp * 0.13f + 150 : 99999, point = z.Core, dir = away,
                along = Quaternion.Euler(0, yaw, 0) * Vector3.right, range = 2, part = c, style = Style.Blade, force = 30,
                finisher = true, fate = true });
            Fx.I.Petals(z.Core, big ? 90 : 34, big ? 5 : 3);
            Sfx.Play(Sfx.Slice, z.Core, 0.7f, Random.Range(0.8f, 1.2f));
            p.gun.Landed(!z.Alive);
        }

        /// Knife arm, blade of light and torso. World positions come from the posed skeleton, so this runs after the animator.
        public void Pose()
        {
            float t = T;
            Quaternion body = Quaternion.Euler(0, p.ModelYaw, 0);
            float lean, twist, a, w, length;
            Vector3 home = p.melee.sheath.position - p.melee.sheath.forward * 0.05f, back = -p.melee.sheath.forward;
            if (stage == 0)
            {
                float k = Mathf.SmoothStep(0, 1, t / 0.45f), breath = Mathf.Sin(Clock.Now * 9) * 0.4f;
                lean = 26 * k + breath;
                twist = 46 * k;
                a = 82;
                w = Mathf.SmoothStep(0, 1, (t - 0.12f) / 0.4f);
                length = 1.5f * Mathf.SmoothStep(0, 1, (t - 0.55f) / (Talk - 0.7f));
            }
            else if (stage == 1)
            {
                float u = Mathf.Clamp01((t - Talk) / Rush);
                lean = 20;
                twist = Mathf.Lerp(46, -34, u);
                a = Mathf.Lerp(82, -104, u);
                w = 1;
                length = 3.6f;
            }
            else
            {
                float u = Mathf.Clamp01((t - Talk - Rush) / Hush), still = Mathf.SmoothStep(0, 1, (u - 0.42f) / 0.5f);
                lean = Mathf.Lerp(12, 0, u * 3);
                twist = Mathf.Lerp(-34, 0, still);
                a = -104 + 4 * u;
                w = 1 - still;
                length = 3.6f * Mathf.Clamp01(1 - (u - 0.12f) / 0.34f);
            }
            p.Bend(lean, twist, body, stage >= 2 ? 14 : stage == 0 ? -20 : 0);
            Vector3 o = Vector3.Lerp(p.Chest, p.left.up.position, 0.5f) + Vector3.down * (stage == 0 ? 0.16f : 0.05f),
                dirNow = body * Quaternion.Euler(0, a, 0) * Vector3.forward,
                at = o + dirNow * 0.40f + Vector3.down * (stage >= 2 ? 0.16f : 0.02f),
                blade = (body * Quaternion.Euler(0, a + (stage == 0 ? 46 : -8), 0) * Vector3.forward
                + Vector3.down * (stage >= 2 ? 0.30f : 0.10f)).normalized;
            at = Vector3.Lerp(home, at, w);
            blade = Vector3.Slerp(back, blade, w).normalized;
            Vector3 hilt = Player.Grip(p.left, at, blade, body * new Vector3(-0.8f, -0.6f, -0.4f));
            var k0 = p.melee.tanto;
            bool put = stage == 3;
            if (put)
                p.melee.Sheathe();
            else
            {
                if (k0.parent != transform) k0.SetParent(transform, true);
                k0.SetPositionAndRotation(hilt, Quaternion.LookRotation(blade, Vector3.up));
            }
            Show(put ? 0 : length, hilt, blade);
            // The other fist waits at her hip, later it hangs loose.
            float loose = stage >= 2 ? 1 : 0;
            Vector3 fist = p.Hips.position + p.model.rotation * Vector3.Lerp(new Vector3(0.17f, 0.10f, 0.10f),
                new Vector3(0.24f, -0.10f, 0.02f), loose), f = p.model.rotation * Vector3.Lerp(new Vector3(-0.2f, -0.1f, 1),
                new Vector3(0.1f, -1, 0.15f), loose).normalized;
            p.right.fist = true;
            Player.Solve(p.right, fist, f, p.model.rotation * Vector3.left, p.model.rotation * new Vector3(0.6f, -0.3f, -1));
        }

        /// A blade that is mostly light.
        void Show(float length, Vector3 hilt, Vector3 dir)
        {
            if (!beam)
            {
                beam = new GameObject("Blade of light").transform;
                var v = new List<Vector3>();
                var c = new List<Color>();
                var tr = new List<int>();
                Color rim = new Color(1, 0.35f, 0.62f, 0.85f), core = new Color(1, 1, 1, 1);
                foreach (var side in new[] { Vector3.right, Vector3.up })
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int i = v.Count;
                        v.AddRange(new[]
                        {
                            Vector3.zero,
                            Vector3.forward,
                            side * s * 0.055f + Vector3.forward * 0.03f,
                            side * s * 0.040f + Vector3.forward * 0.86f
                        });
                        c.AddRange(new[] { core, core, rim, rim });
                        tr.AddRange(new[] { i, i + 3, i + 1, i, i + 2, i + 3 });
                    }
                beam.gameObject.AddComponent<MeshFilter>().sharedMesh =
                    new Mesh { vertices = v.ToArray(), colors = c.ToArray(), uv = new Vector2[v.Count], triangles = tr.ToArray() };
                var r = beam.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = p.melee.slashMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            bool on = length > 0.02f;
            if (beam.gameObject.activeSelf != on) beam.gameObject.SetActive(on);
            if (!on) return;
            float hum = 1 + 0.12f * Mathf.Sin(Clock.Now * 47);
            beam.SetPositionAndRotation(hilt + dir * 0.06f, Quaternion.LookRotation(dir, Vector3.up));
            beam.localScale = new Vector3(hum * Mathf.Lerp(0.6f, 1.9f, length / 3.6f), hum * Mathf.Lerp(0.6f, 1.9f, length / 3.6f), length);
        }
    }
}
