using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    public enum Quirk { Saw, Bounce, Shards, Carp, Jaw }

    /// Weapon parts that no factory would make. Each belongs to the pistol (slot 0) or to the heavy weapon (slot 1) and works while that one is in her hands.
    public static class Quirks
    {
        class Odd : Perk { public Quirk what; public int slot, n; public float next; }

        static readonly Color Steel = new Color(0.80f, 0.88f, 0.96f);

        static bool Fits(Quirk q, WeaponKind k) => k != WeaponKind.Swords || q == Quirk.Saw || q == Quirk.Shards || q == Quirk.Carp;

        public static bool Has(int slot, Quirk q)
        {
            foreach (var p in Perks.Active)
                if (p is Odd o && o.slot == slot && o.what == q) return true;
            return false;
        }

        /// A strange part she does not have yet, for one of the two weapons on her.
        public static Perk Offer()
        {
            var l = new List<(int, Quirk)>();
            for (int s = 0; s < 2; s++)
                for (int q = 0; q < 5; q++)
                    if (Fits((Quirk)q, Player.I.Carried(s).kind) && !Has(s, (Quirk)q)) l.Add((s, (Quirk)q));
            if (l.Count == 0) return null;
            var (slot, what) = l[Random.Range(0, l.Count)];
            return Make(what, slot);
        }

        /// The heavy weapon was traded in: what does not fit the new one is paid back.
        public static void Moved()
        {
            var old = new List<Perk>();
            foreach (var p in Perks.Active)
                if (p is Odd o && o.slot == 1 && !Fits(o.what, Player.I.Carried(1).kind)) old.Add(p);
            foreach (var p in old)
            {
                Perks.Remove(p);
                Game.I.Pay(500);
            }
            Gadgets.Dress(Player.I.Carried(1), 1);
        }

        public static Perk Make(Quirk q, int slot)
        {
            var w = Player.I.Carried(slot);
            string on = w.kind switch
            {
                WeaponKind.Pistol => "ПИСТОЛЕТ",
                WeaponKind.Shotgun => "ДРОБОВИК",
                WeaponKind.Rifle => "ВИНТОВКА",
                _ => "МЕЧИ"
            };
            var o = new Odd { what = q, slot = slot, when = () => Player.I.gun == Player.I.Carried(slot),
                taken = () => Gadgets.Dress(Player.I.Carried(slot), slot), dropped = () => Gadgets.Dress(Player.I.Carried(slot), slot) };
            switch (q)
            {
                case Quirk.Saw:
                    o.kanji = "鋸";
                    o.jp = "チェーンソー";
                    o.name = "ЗУБЬЯ: " + on;
                    o.good = w.Blade ? "Цепная пила на мечах. Рана пилится ещё долго. В блоке пилит всех, кто подошёл."
                        : "Штык-пила под стволом. Пилит всех, кто подошёл вплотную. Конечности тоже.";
                    o.bad = "Тарахтит. Зомби на 5% быстрее: им любопытно.";
                    o.tint = new Color(1, 0.50f, 0.36f);
                    o.tune = t => t.foeSpeed *= 1.05f;
                    if (w.Blade)
                        o.struck = (Zombie z, ref Blow b, int part) =>
                        {
                            if (b.echo || b.style != Style.Blade) return;
                            float d = b.damage * 0.22f;
                            for (int i = 1; i <= 3; i++) Perks.Later(0.09f * i, () => Gadgets.Bite(z, d, Player.I.Chest));
                        };
                    break;
                case Quirk.Bounce:
                    o.kanji = "跳";
                    o.jp = "スーパーボール弾";
                    o.name = "ПОПРЫГУНЧИКИ: " + on;
                    o.good = "Пули из резины: промах отскакивает от стены в ближайшего зомби. Дважды.";
                    o.bad = "Магазин на 10% меньше: пули толстенькие.";
                    o.tint = new Color(0.55f, 0.95f, 0.80f);
                    o.tune = t => t.mag *= 0.9f;
                    o.wall = (g, at, n, dmg) => Bounce(at, n, dmg, 2);
                    break;
                case Quirk.Shards:
                    o.kanji = "砕";
                    o.jp = "お皿の破片";
                    o.name = "БИТАЯ ПОСУДА: " + on;
                    o.good = "Каждое попадание разлетается осколками по трём соседям.";
                    o.bad = "Стрельба и удары на 10% медленнее: фарфор хрупкий.";
                    o.tint = new Color(0.62f, 0.80f, 1);
                    o.tune = t => t.rate *= 0.9f;
                    o.struck = (Zombie z, ref Blow b, int part) =>
                    {
                        if (b.echo || b.style == Style.Knife || Time.time < o.next) return;
                        o.next = Time.time + 0.09f;
                        Vector3 at = b.point;
                        float d = b.damage * 0.5f;
                        Sfx.Play(Sfx.Ting, at, 0.35f, 1.7f);
                        Fx.I.Glitter(at, o.tint, 8, 3);
                        Perks.Later(0.03f, () =>
                        {
                            int n = 0;
                            foreach (var q2 in Perks.Around(at, 6, z))
                            {
                                if (Physics.Linecast(at, q2.Core, Layers.Walls, QueryTriggerInteraction.Ignore)) continue;
                                Fx.I.Tracer(at, q2.Core);
                                Perks.Echo(q2, d, at, Style.Bullet, 12);
                                if (++n == 3) break;
                            }
                        });
                    };
                    break;
                case Quirk.Carp:
                    o.kanji = "鯉";
                    o.jp = "追尾鯉";
                    o.name = "КАРПЫ-КАМИКАДЗЕ: " + on;
                    int every = w.kind == WeaponKind.Rifle ? 7 : w.kind == WeaponKind.Pistol ? 3 : 2;
                    o.good = $"Каждый {(every == 2 ? "второй" : every == 3 ? "третий" : "седьмой")} {(w.Blade ? "удар" : "выстрел")} выпускает карпа. Он сам найдёт кого укусить.";
                    o.bad = "Урон самого оружия на 8% ниже: карпам тоже надо платить.";
                    o.tint = new Color(1, 0.62f, 0.38f);
                    o.tune = t => t.damage *= 0.92f;
                    o.fired = g =>
                    {
                        if (++o.n % every != 0) return;
                        var p = Player.I;
                        Vector3 from = g.Blade ? p.Chest + p.rig.Forward * 0.6f : g.muzzle.position;
                        Koi(from, (p.rig.Forward + p.rig.transform.right * Random.Range(-0.5f, 0.5f) + Vector3.up * 0.35f).normalized * 11,
                            g.S.damage * Mathf.Max(1, g.S.pellets * 0.6f) * (every == 7 ? 3 : 1.8f) * Player.Might);
                    };
                    break;
                default:
                    o.kanji = "喰";
                    o.jp = "腹ペコ弾倉";
                    o.name = "ГОЛОДНЫЙ МАГАЗИН: " + on;
                    o.good = "Магазин с пастью. Когда патронов меньше половины, откусывает ближайшую голову и наедается доверху.";
                    o.bad = "Не нашёл головы и пришлось перезаряжать вручную? Может куснуть тебя.";
                    o.tint = new Color(0.86f, 0.60f, 1);
                    o.tick = () => Hunt(o);
                    o.loaded = g =>
                    {
                        if (Random.value > 0.35f || Player.I.Hp < 20) return;
                        Player.I.Mend(-5);
                        Sfx.Play(Sfx.Hurt, Player.I.transform.position, 0.5f, 1.3f);
                        Hud.I?.Shout("ガブッ！", Player.I.Chest + Vector3.up * 0.3f, 1.4f);
                    };
                    break;
            }
            return o;
        }

        static void Bounce(Vector3 at, Vector3 normal, float damage, int left)
        {
            foreach (var z in Perks.Around(at, 14))
            {
                Vector3 to = z.Core - at;
                if (Vector3.Dot(to, normal) < 0 || Physics.Linecast(at + normal * 0.05f, z.Core, Layers.World,
                    QueryTriggerInteraction.Ignore))
                    continue;
                Fx.I.Tracer(at, z.Core);
                Sfx.Play(Sfx.Jump, at, 0.5f, 2);
                Perks.Echo(z, damage * 0.8f, at, Style.Bullet, 20);
                if (left <= 1) return;
                Vector3 p = z.Core;
                foreach (var q in Perks.Around(p, 8, z))
                {
                    Fx.I.Tracer(p, q.Core);
                    Perks.Echo(q, damage * 0.6f, p, Style.Bullet, 14);
                    return;
                }
                return;
            }
        }

        public static Flyer Koi(Vector3 at, Vector3 v, float damage)
        {
            var f = Flyer.Go("Koi", at, v);
            f.damage = damage;
            f.homing = 420;
            f.wiggle = 26;
            f.life = 3.4f;
            f.trail = new Color(0.55f, 0.85f, 1);
            f.style = Style.Bullet;
            f.touch = z =>
            {
                Hud.I?.Shout("コイッ！", z.Core + Vector3.up * 0.4f, 1.1f);
                Sfx.Play(Sfx.Splat, z.Core, 0.7f, 1.4f);
            };
            Sfx.Play(Sfx.Can, at, 0.35f, 1.5f);
            return f;
        }

        /// The magazine looks around for a snack.
        static void Hunt(Odd o)
        {
            var p = Player.I;
            var g = p.gun;
            if (Time.time < o.next || Stunt.Now || g.Ammo > g.Capacity * 0.5f || p.Dead) return;
            Vector3 f = Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward;
            foreach (var z in Perks.Around(p.Chest, 2.7f))
            {
                if (z.Big || z.Fallen || Vector3.Dot(z.Spot - p.transform.position, f) < 0.2f) continue;
                o.next = Time.time + 3.5f;
                Gadgets.Of(g)?.Snap(z);
                return;
            }
        }
    }

    /// What the strange parts look like on a weapon, and the two of them that bite.
    public class Gadgets : MonoBehaviour
    {
        Weapon w;
        int slot;
        Transform saw, jawHome, jaw, top, bottom;
        readonly List<(Transform t, Transform steel)> teeth = new List<(Transform, Transform)>();
        readonly List<GameObject> all = new List<GameObject>();
        Zombie meal;
        float snapAt = -9, bite, turn, buzz;
        bool eaten;

        public static Gadgets Of(Weapon w) => w.GetComponent<Gadgets>();

        public static void Dress(Weapon w, int slot)
        {
            var g = Of(w);
            if (!g) g = w.gameObject.AddComponent<Gadgets>();
            g.w = w;
            g.slot = slot;
            g.Build();
        }

        Transform Add(string model, Transform on, Vector3 at, Quaternion rot, float scale = 1)
        {
            var o = Stock.Make(model, on.position, on.rotation, on);
            if (!o) return new GameObject(model).transform;
            o.transform.localPosition = at;
            o.transform.localRotation = rot;
            o.transform.localScale = Vector3.one * scale;
            all.Add(o);
            return o.transform;
        }

        void Build()
        {
            foreach (var o in all)
                if (o) Destroy(o);
            all.Clear();
            teeth.Clear();
            saw = jaw = null;
            bool pistol = w.kind == WeaponKind.Pistol;
            if (Quirks.Has(slot, Quirk.Saw))
            {
                if (w.Blade)
                    foreach (var b in new[] { w.bladeR, w.bladeL })
                    {
                        var steel = b.Find("Steel");
                        for (int i = 0; i < 16; i++) teeth.Add((Add("Tooth", steel, Vector3.zero, Quaternion.identity), steel));
                    }
                else
                    saw = Add("Saw", w.muzzle, new Vector3(0, pistol ? -0.036f : -0.046f, pistol ? -0.01f : -0.05f),
                        Quaternion.identity, pistol ? 0.72f : 1);
            }
            var body = w.Blade ? w.bladeR : w.transform;
            if (Quirks.Has(slot, Quirk.Carp))
                Add("Koi", body, w.Blade ? new Vector3(0, 0.05f, -0.02f)
                    : new Vector3(-0.045f, pistol ? 0.03f : 0.01f, pistol ? 0.03f : 0.30f), Quaternion.identity, pistol
                    || w.Blade ? 0.16f : 0.26f);
            if (Quirks.Has(slot, Quirk.Shards))
                for (int i = 0; i < 5; i++)
                    Add("Shard", w.Blade ? (i % 2 == 0 ? w.bladeR : w.bladeL) : w.transform,
                        w.Blade ? new Vector3(0, 0.03f, 0.08f + 0.05f * i)
                        : new Vector3(0, pistol ? 0.055f : 0.045f, (pistol ? -0.02f : 0.22f) + i * (pistol ? 0.03f : 0.05f)),
                        Quaternion.Euler(-25 + 9 * i, 0, i % 2 * 30 - 15), pistol ? 0.7f : 1);
            if (Quirks.Has(slot, Quirk.Bounce) && w.muzzle)
                for (int i = 0; i < 3; i++)
                    Add("Ball", w.muzzle, Quaternion.Euler(0, 0, 120 * i) * new Vector3(0, pistol ? 0.022f : 0.030f, -0.03f),
                        Quaternion.identity, pistol ? 0.7f : 1);
            if (Quirks.Has(slot, Quirk.Jaw) && w.loadAt)
            {
                jawHome = w.mag ? w.mag : w.loadAt;
                jaw = Add("Jaw", jawHome, w.mag ? jawHome.InverseTransformPoint(w.loadAt.position) : new Vector3(0, -0.05f, 0),
                    Quaternion.identity, pistol ? 0.55f : 0.8f);
                top = jaw.Find("Top");
                bottom = jaw.Find("Bottom");
            }
            SetLayer();
        }

        void SetLayer()
        {
            foreach (var o in all)
                foreach (var t in o.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
        }

        public void Snap(Zombie z)
        {
            if (!jaw) return;
            meal = z;
            snapAt = Time.time;
            eaten = false;
            Sfx.Play(Sfx.Roar, transform.position, 0.6f, 2.2f);
        }

        /// One tooth's worth of damage to whatever limb is nearest.
        public static void Bite(Zombie z, float damage, Vector3 from)
        {
            if (!z || !z.Alive) return;
            int best = 1;
            float near = 9;
            for (int i = 0; i < z.bodies.Length; i++)
            {
                if (z.Gone(i)) continue;
                float d = (z.bodies[i].worldCenterOfMass - from).sqrMagnitude;
                if (d >= near) continue;
                near = d;
                best = i;
            }
            Vector3 at = z.bodies[best].worldCenterOfMass, dir = (at - from).normalized;
            z.Take(new Blow { damage = damage, point = at, dir = dir, along = Vector3.up, range = 1,
                part = z.bodies[best].GetComponent<Collider>(), style = Style.Blade, force = 8, echo = true });
            Fx.I.Sparks(at, -dir);
            Gore.I.Burst(at, -dir + Vector3.up, 5);
            if (Random.value < 0.18f) Hud.I?.Shout("ギュイィィン！！", at + Vector3.up * 0.3f, 1.4f);
        }

        void Update()
        {
            var p = Player.I;
            bool live = p && p.gun == w && !p.Dead && Game.Playing && !Stunt.Now;
            if (saw || teeth.Count > 0)
            {
                bool rev = live && (Time.time < buzz || p.Aiming || p.melee.Busy);
                turn += Time.deltaTime * (rev ? 1900 : live ? 260 : 0);
                if (saw)
                {
                    var disc = saw.Find("Disc");
                    if (disc) disc.localRotation = Quaternion.Euler(turn, 0, 0);
                }
                for (int i = 0; i < teeth.Count; i++)
                {
                    var (t, _) = teeth[i];
                    if (!t) continue;
                    // The chain runs up the edge and comes back along the back.
                    float u = Mathf.Repeat(i % 16 / 16f + turn / 2600, 1), k = u < 0.5f ? u * 2 : 2 - u * 2;
                    t.localPosition = new Vector3(0, (u < 0.5f ? -0.016f : 0.014f) + 0.030f * k * k, 0.03f + 0.55f * k);
                    t.localRotation = Quaternion.Euler(u < 0.5f ? 0 : 180, 0, 0);
                }
                if (live && Time.time > bite) Cut(p);
            }
            if (!jaw) return;
            float s = Time.time - snapAt;
            float open = s < 0.14f ? 1 : s < 0.2f ? 0 : live && w.Ammo <= w.Capacity * 0.5f ? 0.45f + 0.35f * Mathf.Sin(Time.time * 13)
                : 0.12f;
            if (top) top.localRotation = Quaternion.Euler(-48 * open, 0, 0);
            if (bottom) bottom.localRotation = Quaternion.Euler(38 * open, 0, 0);
        }

        /// The saw touches everybody who stands too close to it.
        void Cut(Player p)
        {
            bool blades = w.Blade;
            if (blades && (!p.Aiming || p.melee.Busy)) return;
            Vector3 f = Quaternion.Euler(0, p.rig.yaw, 0) * Vector3.forward,
                at = blades ? p.Chest + f * 0.75f : saw.position + saw.forward * 0.1f;
            bool any = false;
            foreach (var z in Perks.Around(at, blades ? 0.75f : 0.62f))
            {
                if (Vector3.Dot(z.Core - p.Chest, f) < 0) continue;
                Bite(z, (blades ? 26 : 19) * Player.Might * Perks.Now.damage, at);
                any = true;
            }
            bite = Time.time + 0.09f / Clock.Haste;
            if (!any) return;
            buzz = Time.time + 0.3f;
            Sfx.Play(Sfx.Saw, at, 0.75f, Random.Range(0.9f, 1.1f));
            p.rig.Shake(0.05f);
            p.gun.Landed(false);
        }

        void LateUpdate()
        {
            if (!jaw) return;
            float s = Time.time - snapAt;
            if (s > 0.42f || !meal && !eaten)
            {
                if (jaw.parent == jawHome) return;
                jaw.SetParent(jawHome, true);
                jaw.localPosition = w.mag ? jawHome.InverseTransformPoint(w.loadAt.position) : new Vector3(0, -0.05f, 0);
                jaw.localRotation = Quaternion.identity;
                jaw.localScale = Vector3.one * (w.kind == WeaponKind.Pistol ? 0.55f : 0.8f);
                return;
            }
            // Out to the head on a stretched neck, a bite, and back.
            if (jaw.parent == jawHome) jaw.SetParent(transform, true);
            Vector3 home = w.loadAt.position, head = meal ? meal.headBone.position + Vector3.up * 0.06f : home;
            float k = s < 0.16f ? Mathf.Sin(s / 0.16f * Mathf.PI / 2) : Mathf.Clamp01(1 - (s - 0.2f) / 0.2f);
            jaw.position = Vector3.Lerp(home, eaten ? last : head, k);
            if ((last - home).sqrMagnitude > 0.01f || !eaten)
                jaw.rotation = Quaternion.LookRotation((eaten ? last : head) - home);
            jaw.localScale = Vector3.one * Mathf.Lerp(w.kind == WeaponKind.Pistol ? 0.55f : 0.8f, 2.3f, k);
            if (eaten || s < 0.16f || !meal) return;
            eaten = true;
            last = head;
            var z = meal;
            z.Take(new Blow { damage = 9999, point = head, dir = (head - home).normalized, along = Vector3.right, range = 2,
                part = z.bodies[2].GetComponent<Collider>(), style = Style.Shot, force = 10, hole = 0.02f });
            Sfx.Play(Sfx.Splat, head, 1, 0.8f);
            Sfx.Play(Sfx.Clang, head, 0.5f, 0.6f);
            Hud.I?.Shout("ガブリ！！", head + Vector3.up * 0.4f, 1.8f);
            w.Fill();
        }

        Vector3 last;
    }
}
