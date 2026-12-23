using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What a weapon turns into when nothing more can be fitted to it.
    public class Form
    {
        public string jp, name, line, model;
        public Color tint;
        public Perk perk;

        static Form[] all;
        static int shots;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Zero() => all = null;

        public static Form Of(WeaponKind k) => (all ??= Make())[(int)k];

        static Form[] Make()
        {
            var p = new Form { jp = "真・判子砲", name = "ВЕЛИКАЯ ПЕЧАТЬ ГЛАВНОГО ОФИСА", model = "Hanko",
                line = "Заявление на бессмертие: ОТКЛОНЕНО.", tint = new Color(1, 0.32f, 0.30f) };
            p.perk = new Perk { kanji = "印", name = p.name, tint = p.tint, tune = t => t.damage *= 1.5f,
                struck = (Zombie z, ref Blow b, int part) =>
            {
                if (b.echo || b.style != Style.Bullet || ++shots % 4 != 0) return;
                Vector3 at = z.Spot;
                Perks.Later(0.02f, () => Seal(at));
            } };
            var s = new Form { jp = "真・龍神花火砲", name = "ДРАКОН ЛЕТНЕГО ФЕЙЕРВЕРКА", model = "Dragon",
                line = "Соседи, простите. Соседей не осталось? Тогда не прощайте.", tint = new Color(1, 0.72f, 0.28f) };
            s.perk = new Perk { kanji = "龍", name = s.name, tint = s.tint, tune = t => t.damage *= 1.25f, fired = w =>
            {
                var q = Player.I.rig;
                for (int i = -1; i <= 1; i++)
                    Salute.Rocket(w.muzzle.position + q.Forward * 0.2f,
                        Quaternion.AngleAxis(i * 16, Vector3.up) * (q.Forward + Vector3.up * 0.12f) * 17, 46 * Player.Might);
                Fx.I.Dust(w.muzzle.position + q.Forward * 0.6f, 1.2f, 8, new Color(1, 0.6f, 0.25f), 0.5f);
            } };
            var r = new Form { jp = "真・新幹線銃", name = "СИНКАНСЭН, ПРИБЫВАЕТ ПО РАСПИСАНИЮ", model = "Shinkansen",
                line = "Опоздание составит ноль секунд. Отойдите от края платформы.", tint = new Color(0.45f, 0.75f, 1) };
            r.perk = new Perk { kanji = "速", name = r.name, tint = r.tint, tune = t =>
            {
                t.damage *= 1.2f;
                t.rate *= 1.15f;
            }, fired = w =>
            {
                if (++shots % 14 != 0) return;
                Express();
            } };
            var m = new Form { jp = "真・冷凍本鮪二刀流", name = "ДВА ЗАМОРОЖЕННЫХ ТУНЦА", model = "Tuna",
                line = "Минус шестьдесят. Свежайшие. Не облизывать.", tint = new Color(0.60f, 0.90f, 1) };
            m.perk = new Perk { kanji = "鮪", name = m.name, tint = m.tint, tune = t => t.damage *= 1.35f, fired = w =>
            {
                var q = Player.I.rig;
                Vector3 f = Quaternion.Euler(Mathf.Clamp(q.pitch, -8, 12), q.yaw, 0) * Vector3.forward,
                    at = Player.I.Chest + f * 0.8f + Vector3.down * 0.15f;
                var ice = Flyer.Go(null, at, f * 17);
                ice.damage = w.Damage * 0.6f;
                ice.pierce = 12;
                ice.radius = 1;
                ice.life = 0.62f;
                ice.style = Style.Blade;
                ice.trail = m.tint;
                ice.touch = z => z.Chill(2.4f);
                Fx.I.Crescent(at, Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, Random.Range(-35f, 35f)), 1.1f, 2.3f, 0.6f,
                    new Color(0.65f, 0.95f, 1), 17);
            } };
            var forms = new[] { p, s, r, m };
            // Works only while that very weapon is in her hands.
            for (int i = 0; i < forms.Length; i++)
            {
                var kind = (WeaponKind)i;
                forms[i].perk.when = () => Player.I.gun && Player.I.gun.kind == kind && Player.I.gun.Evolved;
            }
            return forms;
        }

        /// From the very top. Nobody has ever seen the hand.
        static void Seal(Vector3 at)
        {
            var f = Flyer.Go("Seal", at + Vector3.up * 9, Vector3.down * 26);
            f.transform.rotation = Quaternion.Euler(0, Player.I.rig.yaw, 0);
            f.damage = 0;
            f.pierce = 99;
            f.life = 9 / 26f;
            f.ghost = true;
            f.spin = 0;
            f.end = p =>
            {
                Vector3 g = at + Vector3.up * 0.1f;
                Boom.At(g + Vector3.up * 0.2f, 2.7f, 0, 210 * Player.Might, 80 * Player.Might, null);
                Fx.I.Ring(g, 0.3f, 2.8f, 0.4f, new Color(1, 0.3f, 0.3f), true);
                var mark = Stock.Make("Stamped", at + Vector3.up * 0.02f, Quaternion.Euler(0, Player.I.rig.yaw, 0));
                if (mark) Object.Destroy(mark, 9);
                Hud.I?.Shout("却下！！", g + Vector3.up * 1.2f, 2.4f);
                Player.I.rig.Shake(0.4f);
            };
        }

        /// Seven cars, thirty centimetres high, on time.
        public static void Express()
        {
            var q = Player.I.rig;
            Vector3 f = Quaternion.Euler(0, q.yaw, 0) * Vector3.forward, at = Player.I.transform.position + f * 0.7f + Vector3.up * 0.35f;
            var t = Flyer.Go("Express", at, f * 24);
            t.damage = 170 * Player.Might;
            t.pierce = 40;
            t.radius = 0.75f;
            t.life = 1.6f;
            t.style = Style.Shot;
            t.trail = new Color(0.55f, 0.8f, 1);
            t.touch = z =>
            {
                if (z.Alive && !z.Big) z.Fall(f * 9 + Vector3.up * 5, 1.4f);
            };
            Sfx.Play(Sfx.Horn, at, 0.8f, 1.7f);
            Sfx.Play(Sfx.Rumble, at, 1, 1.6f);
            Hud.I?.Shout("まもなく発車！！", at + Vector3.up * 1.2f, 1.8f);
        }
    }

    /// The scene: everything stops, the parts circle the weapon, light, and something entirely unreasonable in her hands.
    public class Evolve : Stunt
    {
        const float Swap = 2.35f, Length = 4.5f;
        Weapon w, waiting;
        Form form;
        readonly List<Transform> parts = new List<Transform>();
        bool swapped;
        float yaw;
        public override float Yaw => yaw;

        /// All four kinds fitted and at least seven parts altogether.
        public static bool Ripe(Weapon w)
        {
            if (w.Evolved) return false;
            int sum = 0;
            foreach (int l in w.level)
            {
                if (l == 0) return false;
                sum += l;
            }
            return sum >= 7;
        }

        public void Ask(Weapon w) => waiting = w;

        void Update()
        {
            if (!waiting || Now || !Game.Playing || p.Dead || !p.Grounded || p.Fitting || p.gun != waiting) return;
            var next = waiting;
            waiting = null;
            if (Ripe(next)) Begin(next);
        }

        public bool Begin(Weapon weapon)
        {
            if (!Enter(0.02f)) return false;
            w = weapon;
            form = Form.Of(w.kind);
            swapped = false;
            yaw = p.rig.yaw;
            for (int i = 0; i < 4; i++)
            {
                var t = Instantiate(Game.I.parts[i].body, transform.position, Quaternion.identity);
                t.localScale = Vector3.one * 0.55f;
                parts.Add(t);
            }
            Sfx.Play(Sfx.Slow, transform.position, 1, 0.8f);
            Sfx.Play(Sfx.Chime, transform.position, 0.8f, 0.7f);
            return true;
        }

        Vector3 Stage => transform.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.52f, 0.62f);

        public override void Step()
        {
            float t = T;
            p.Glow.Burn = 1;
            Vector3 mid = Stage;
            // Around her and up, then low from the front for the pose.
            float a = t < Swap ? yaw + 180 + 150 * (1 - Mathf.SmoothStep(0, 1, t / Swap)) : yaw + 180 - 22 + 9 * (t - Swap);
            Vector3 eye = t < Swap ? mid + Quaternion.Euler(-6, a, 0) * Vector3.back * -Mathf.Lerp(3, 1.9f, t / Swap)
                : transform.position + Vector3.up * 0.55f + Quaternion.Euler(0, a, 0) * Vector3.back * 2.5f;
            if (t < Swap)
                eye = mid + Quaternion.Euler(0, a, 0) * Vector3.back * Mathf.Lerp(3.1f, 1.9f, t / Swap)
                    + Vector3.up * Mathf.Lerp(0.9f, 0.1f, t / Swap);
            p.rig.Film((eye, t < Swap ? Vector3.Lerp(p.Chest, mid, 0.7f) : p.Chest + Vector3.up * 0.28f, t < Swap ? 46 : 52));
            for (int i = 0; i < parts.Count; i++)
            {
                if (!parts[i]) continue;
                float u = Mathf.Clamp01(t / Swap), r = Mathf.Lerp(1.1f, 0.05f, u * u * u),
                    g = (i * 90 + 260 * t + 420 * u * u * u) * Mathf.Deg2Rad;
                parts[i].position = mid + new Vector3(Mathf.Cos(g) * r, 0.25f * Mathf.Sin(g * 2 + i) * (1 - u), Mathf.Sin(g) * r);
                parts[i].rotation = Quaternion.Euler(t * 200, t * 330 + i * 90, 0);
                if (Time.frameCount % 2 == 0) Fx.I.Glitter(parts[i].position, Garage.Tints[i], 1, 0.3f);
            }
            if (!swapped && t > Swap)
            {
                swapped = true;
                foreach (var q in parts)
                    if (q) Destroy(q.gameObject);
                parts.Clear();
                w.Evolve();
                Perks.Add(form.perk);
                Save.I.evolved++;
                Fx.I.Flash(Color.white);
                Manga.I?.Impact(true);
                Manga.I?.Title(form.jp, form.name);
                Fx.I.Petals(mid, 140, 9);
                Fx.I.Glitter(mid, form.tint, 120, 8);
                Fx.I.Ring(mid, 0.2f, 5, 0.6f, form.tint);
                Fx.I.Ring(transform.position + Vector3.up * 0.1f, 0.4f, 6, 0.5f, form.tint, true);
                Sfx.Play(Sfx.Boom, mid, 0.8f, 1.2f);
                Sfx.Play(Sfx.Click, mid, 1, 0.8f);
                World = 0.12f;
                foreach (var z in Perks.Around(transform.position, 5))
                    if (!z.Big) z.Fall((z.Spot - transform.position).normalized * 6 + Vector3.up * 4, 1.6f);
            }
            if (t < Length) return;
            Manga.I?.Say(Manga.Who.Mio, form.line, 1);
            p.gun.Hide(false);
            Leave();
        }

        public override void Pose()
        {
            float t = T, spin = t < Swap ? 90 + 40 * t + 700 * Mathf.Pow(t / Swap, 4) : 0;
            Quaternion body = Quaternion.Euler(0, p.ModelYaw, 0), face = Quaternion.Euler(0, yaw, 0);
            float up = Mathf.SmoothStep(0, 1, (t - Swap - 0.15f) / 0.3f);
            p.Bend(t < Swap ? -8 : -4, up * -18, body, -10 - 6 * up);
            // The weapon floats, then she takes it and shows it to the sky.
            Vector3 hold = p.Chest + face * new Vector3(0.26f, 0.42f, 0.16f);
            float bob = 0.03f * Mathf.Sin(Clock.Now * 3);
            for (int s = 0; s < (w.Blade ? 2 : 1); s++)
            {
                bool right = s == 0;
                Vector3 side = new Vector3(right ? 1 : -1, 1, 1),
                    at = w.Blade ? p.Chest + face * Vector3.Scale(new Vector3(0.34f, 0.26f, 0.16f), side) : hold;
                Vector3 dir = face * (w.Blade ? Vector3.Scale(new Vector3(0.55f, 1, 0.1f), side) : new Vector3(0.35f, 1, 0.25f)).normalized;
                Transform m = w.Blade ? right ? w.bladeR : w.bladeL : w.transform;
                var idle = Quaternion.Euler(0, yaw + spin, w.Blade ? right ? 55 : -55 : 0) * Quaternion.Euler(-12, 0, 0);
                float mid = w.Blade ? 0.3f : w.kind == WeaponKind.Pistol ? 0.06f : 0.38f;
                Vector3 air = Stage + Vector3.up * bob - idle * Vector3.forward * mid;
                var arm = right ? p.right : p.left;
                if (up <= 0)
                {
                    m.SetPositionAndRotation(air, idle);
                    Reach(arm, Stage + face * new Vector3(right ? 0.12f : -0.12f, -0.20f, -0.12f), face, right);
                    if (!w.Blade) Reach(p.left, Stage + face * new Vector3(-0.12f, -0.20f, -0.12f), face, false);
                    continue;
                }
                if (w.Blade)
                {
                    Vector3 hilt = Player.Grip(arm, Vector3.Lerp(Stage, at, up), dir, face * new Vector3(right ? 1 : -1, -0.6f, 0));
                    m.SetPositionAndRotation(Vector3.Lerp(air, hilt, up),
                        Quaternion.Slerp(idle, Quaternion.LookRotation(dir, face * Vector3.back), up));
                    continue;
                }
                var rot = Quaternion.Slerp(idle, Quaternion.LookRotation(dir, face * Vector3.back), up);
                m.SetPositionAndRotation(Vector3.Lerp(air, at, up), rot);
                p.right.fist = false;
                Vector3 f = (m.forward * 0.62f - m.up * 0.72f).normalized;
                Player.Solve(p.right, w.gripR.position, f, -m.right, face * new Vector3(1, -0.5f, 0));
                // The other fist on the hip: the contract demands it.
                p.left.fist = true;
                Player.Solve(p.left, p.Hips.position + p.model.rotation * new Vector3(-0.17f, 0.08f, 0.05f),
                    p.model.rotation * new Vector3(0.7f, -0.3f, 0.4f), p.model.rotation * Vector3.right,
                    p.model.rotation * new Vector3(-1, 0.1f, -0.4f));
            }
        }

        static void Reach(Player.Limbs a, Vector3 at, Quaternion face, bool right)
        {
            a.fist = false;
            Player.Solve(a, at, face * new Vector3(right ? -0.2f : 0.2f, 0.5f, 0.8f), face * new Vector3(right ? -0.4f : 0.4f, 0.9f, 0),
                face * new Vector3(right ? 1 : -1, -1, -0.2f));
        }
    }
}
