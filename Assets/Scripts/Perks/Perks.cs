using System;
using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Numbers of the whole game that perks turn up and down. Every one of them is 1 when nothing is active.
    public class Tune
    {
        public float foeSpeed = 1, foeHp = 1, foeSize = 1, foeHurt = 1, foeHead = 1;
        public float damage = 1, head = 1, rate = 1, mag = 1, reload = 1, blast = 1;
        public float walk = 1, jump = 1, gravity = 1, dodge = 1, heal = 1, rage = 1;
        public float yen = 1, drops = 1, rest = 1;
        /// Extra jumps in the air, and the share of zombies that is on strike.
        public int leaps;
        public float strike;
    }

    public delegate void Struck(Zombie z, ref Blow b, int part);
    public delegate void Hurt(ref float damage, Vector3 from);

    /// "When X happens, do Y". A card, a strange weapon part or an evolved weapon is one of these: fill in what it reacts to, leave out the rest.
    public class Perk
    {
        public string kanji, jp, name, good, bad;
        public Color tint = new Color(1, 0.62f, 0.76f);
        public Action<Tune> tune;
        public Action taken, dropped, tick;
        public Struck struck;
        public Action<Zombie, Blow> killed;
        public Hurt hurt;
        public Action<bool> dodged;   // true = in the last moment
        public Action<Weapon> fired, loaded;
        public Action<Weapon, Vector3, Vector3, float> wall;   // a bullet met a wall: where, its normal, damage
        public Action<int> wave;
        public Func<bool> dies;   // true = she does not
        /// Works only while this returns true: parts belong to one weapon.
        public Func<bool> when;
        public bool Now => when == null || when();
    }

    /// The one place everything happens through. The game reports here, active perks answer.
    public static class Perks
    {
        public static Tune Now { get; private set; } = new Tune();
        static readonly List<Perk> on = new List<Perk>();
        static readonly List<(float at, Action act)> later = new List<(float, Action)>();
        public static IReadOnlyList<Perk> Active => on;
        public static bool Has(Perk p) => on.Contains(p);

        public static void Clear()
        {
            on.Clear();
            later.Clear();
            Refresh();
        }

        public static void Add(Perk p)
        {
            if (p == null || on.Contains(p)) return;
            on.Add(p);
            Refresh();
            p.taken?.Invoke();
        }

        public static void Remove(Perk p)
        {
            if (!on.Remove(p)) return;
            Refresh();
            p.dropped?.Invoke();
        }

        /// Counts the numbers anew. Call it when a perk changes its mind.
        public static void Refresh()
        {
            Now = new Tune();
            foreach (var p in on)
                if (p.Now) p.tune?.Invoke(Now);
            Physics.gravity = Vector3.down * (9.81f * Now.gravity);
        }

        /// Not at once: whatever a kill sets off happens a moment after the kill.
        public static void Later(float seconds, Action act) => later.Add((Time.time + seconds, act));

        public static void Tick()
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].tick != null && on[i].Now) on[i].tick();
            for (int i = later.Count - 1; i >= 0; i--)
                if (Time.time >= later[i].at)
                {
                    var a = later[i].act;
                    later.RemoveAt(i);
                    a();
                }
        }

        public static void Struck(Zombie z, ref Blow b, int part)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].struck != null && on[i].Now) on[i].struck(z, ref b, part);
        }

        public static void Killed(Zombie z, Blow b)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].killed != null && on[i].Now) on[i].killed(z, b);
        }

        public static void Hurt(ref float damage, Vector3 from)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].hurt != null && on[i].Now) on[i].hurt(ref damage, from);
        }

        public static void Dodged(bool perfect)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].dodged != null && on[i].Now) on[i].dodged(perfect);
        }

        public static void Fired(Weapon w)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].fired != null && on[i].Now) on[i].fired(w);
        }

        public static void Wall(Weapon w, Vector3 at, Vector3 normal, float damage)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].wall != null && on[i].Now) on[i].wall(w, at, normal, damage);
        }

        public static void Loaded(Weapon w)
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].loaded != null && on[i].Now) on[i].loaded(w);
        }

        public static void Wave(int n)
        {
            for (int i = 0; i < on.Count; i++) on[i].wave?.Invoke(n);
        }

        public static bool Dies()
        {
            for (int i = 0; i < on.Count; i++)
                if (on[i].dies != null && on[i].dies()) return false;
            return true;
        }

        /// Everybody alive within a circle, nearest first.
        public static List<Zombie> Around(Vector3 at, float r, Zombie but = null)
        {
            var l = new List<Zombie>();
            foreach (var z in Game.I.Alive)
                if (z && z != but && z.Alive && (z.Core - at).sqrMagnitude < (r + z.Girth) * (r + z.Girth)) l.Add(z);
            l.Sort((a, b) => (a.Core - at).sqrMagnitude.CompareTo((b.Core - at).sqrMagnitude));
            return l;
        }

        /// A hit that comes from an effect, not from her hand: it sets off no further effects.
        public static void Echo(Zombie z, float damage, Vector3 from, Style style = Style.Shot, float force = 40, int body = 1)
        {
            if (!z || !z.Alive) return;
            Vector3 d = z.Core - from;
            z.Take(new Blow { damage = damage, point = z.bodies[body].worldCenterOfMass,
                dir = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.up, along = Vector3.right, range = 4,
                part = z.bodies[body].GetComponent<Collider>(), style = style, hole = 0.025f, force = force, echo = true });
        }
    }
}
