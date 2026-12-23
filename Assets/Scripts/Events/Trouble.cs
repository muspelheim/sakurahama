using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Street
{
    /// One thing that happens in the middle of a wave. A new event is a class with Start and Step, and a row in Trouble.table.
    public abstract class Mess
    {
        /// The line on the screen, the bar under it (below zero = none), and where to point.
        public string line = "";
        public float share = -1;
        public Vector3? where;
        /// The event is finished.
        public bool over;
        /// Can it happen right now?
        public virtual bool Can => true;

        float born, until = 1e9f, length = 1;
        protected float T => Time.time - born;
        protected float Left => Mathf.Max(0, until - Time.time);
        protected int Sec => Mathf.CeilToInt(Left);
        /// 1 at the beginning, 0 when the time is up.
        protected float Rest => Left / length;
        protected static Game G => Game.I;
        protected static Player P => Player.I;
        protected static Vector3 Me => Player.I.transform.position;

        internal void Open()
        {
            born = Time.time;
            Start();
        }

        protected void For(float seconds)
        {
            length = seconds;
            until = Time.time + seconds;
        }

        protected abstract void Start();
        public abstract void Step();
        /// Puts everything back. Runs in any case, also when the scene is closed.
        public virtual void Stop() { }

        protected static void Say(Manga.Who who, string text) => Manga.I?.Say(who, text, 1);
        protected static void Voice(string text) => Say(Manga.Who.Voice, text);

        protected void Win(int yen, string text)
        {
            G.Pay(yen);
            Sfx.Play(Sfx.Coin, Me, 0.8f, 1);
            Hud.I?.Toast($"+ ¥ {yen}");
            P.Fury.Add(0.2f);
            Voice(text);
            over = true;
        }

        protected void Lose(string text)
        {
            Voice(text);
            over = true;
        }

        /// A free spot on the road near a point.
        protected static Vector3? Ground(Vector3 around, float from, float to)
        {
            for (int i = 0; i < 24; i++)
            {
                var o = Random.insideUnitCircle.normalized * Random.Range(from, to);
                if (UnityEngine.AI.NavMesh.SamplePosition(around + new Vector3(o.x, 0, o.y), out var h, 0.8f, -1)
                    && Mathf.Abs(h.position.y - around.y) < 1.5f)
                    return h.position;
            }
            return null;
        }

        /// The middle of the thickest crowd within reach.
        protected static Vector3? Crowd(float within)
        {
            Vector3? best = null;
            int most = 0;
            foreach (var z in G.Alive)
            {
                if ((z.Spot - Me).sqrMagnitude > within * within) continue;
                int n = 0;
                Vector3 mid = Vector3.zero;
                foreach (var o in G.Alive)
                    if ((o.Spot - z.Spot).sqrMagnitude < 9)
                    {
                        n++;
                        mid += o.Spot;
                    }
                if (n <= most) continue;
                most = n;
                best = mid / n;
            }
            return best;
        }
    }

    /// The director: decides what happens and when, so that no wave is just "more of them" and no two shifts are alike.
    public class Trouble : MonoBehaviour
    {
        public enum Kind { None, Rain, Rush, Gold, Parcel, Sale, Typhoon, Kaiju, Pigeons, Gym, Moon, Daruma, Lunch, Taxes, Cinema, Eclipse }

        /// Everything that can happen: from which wave on, how to make it, and whether it goes together with a boss.
        static readonly (Kind kind, int from, bool boss, Func<Mess> make)[] table =
        {
            (Kind.Rain, 1, true, () => new Rain()),
            (Kind.Gold, 1, false, () => new Gold()),
            (Kind.Gym, 1, false, () => new Gym()),
            (Kind.Lunch, 1, true, () => new Lunch()),
            (Kind.Sale, 2, true, () => new Sale()),
            (Kind.Rush, 2, false, () => new Rush()),
            (Kind.Parcel, 2, false, () => new Parcel()),
            (Kind.Typhoon, 2, true, () => new Typhoon()),
            (Kind.Daruma, 2, true, () => new Daruma()),
            (Kind.Pigeons, 2, false, () => new Pigeons()),
            (Kind.Moon, 2, true, () => new Moon()),
            (Kind.Kaiju, 3, true, () => new Kaiju()),
            (Kind.Taxes, 3, false, () => new Taxes()),
            (Kind.Cinema, 3, false, () => new Cinema()),
            (Kind.Eclipse, 3, false, () => new Eclipse())
        };

        public static Trouble I { get; private set; }
        /// How much faster everybody runs at the moment, and how many times over they pay.
        public static float Frenzy = 1;
        public static int Deal => Frenzy > 1 ? 2 : 1;

        public Kind Now { get; private set; }
        public string Line => mess?.line ?? "";
        public float Share => mess?.share ?? -1;
        public Vector3? Where => mess?.where;
        public static int Count { get; private set; }
        /// What has happened in this shift, for the test bot.
        public static readonly List<Kind> Log = new List<Kind>();

        Mess mess;
        readonly List<(float at, Kind k)> plan = new List<(float, Kind)>();
        /// Shuffled like cards: nothing comes twice before everything has come once.
        readonly List<Kind> deck = new List<Kind>();
        float breath;

        void Awake()
        {
            I = this;
            Frenzy = 1;
            Count = 0;
            Log.Clear();
        }

        void OnDestroy()
        {
            mess?.Stop();
            Frenzy = 1;
        }

        Kind Draw(int wave, bool boss)
        {
            for (int again = 0; again < 2; again++)
            {
                for (int i = 0; i < deck.Count; i++)
                {
                    var row = Array.Find(table, t => t.kind == deck[i]);
                    if (row.from > wave || boss && !row.boss) continue;
                    deck.RemoveAt(i);
                    return row.kind;
                }
                foreach (var t in table) deck.Insert(Random.Range(0, deck.Count + 1), t.kind);
            }
            return Kind.Rain;
        }

        public void Plan(int wave, bool night, bool boss)
        {
            plan.Clear();
            // The first wave always shows the same small thing, or a newcomer would not know what hit them.
            int n = wave == 1 && !night ? 1 : wave < 4 ? 2 : 3;
            for (int i = 0; i < n; i++)
                plan.Add((0.14f + 0.66f * i / Mathf.Max(1, n - 1) * (n > 1 ? 1 : 0) + Random.Range(0, 0.08f),
                    Draw(wave + (night ? 1 : 0), boss)));
            if (wave == 1 && !night) plan[0] = (0.30f, Kind.Gold);
        }

        void Update()
        {
            var g = Game.I;
            if (!Game.Playing || AutoTest.Gallery && Now == Kind.None) return;
            if (mess == null)
            {
                if (plan.Count == 0 || g.Resting || g.Left == 0 || g.Progress < plan[0].at || Stunt.Now || Time.time < breath
                    || Hud.I && Hud.I.Show != null && Hud.I.Show.Busy)
                    return;
                var k = plan[0].k;
                plan.RemoveAt(0);
                // Only three left over: reinforcements instead of a walk.
                if (g.Left < 4 && !g.Boss && k != Kind.Rain && k != Kind.Cinema && k != Kind.Rush)
                {
                    deck.Add(k);
                    k = Log.Count > 0 && Log[Log.Count - 1] == Kind.Rush ? Kind.Rain : Kind.Rush;
                }
                Begin(k);
                return;
            }
            mess.Step();
            if (mess.over) End();
        }

        public void Begin(Kind k)
        {
            if (mess != null) End();
            mess = Array.Find(table, t => t.kind == k).make();
            if (!mess.Can) mess = new Rain();
            Now = k;
            Count++;
            Log.Add(k);
            Sfx.Play(Sfx.Bell, Player.I.transform.position, 0.6f, 1.3f);
            mess.Open();
            if (mess.over) End();
        }

        void End()
        {
            var m = mess;
            mess = null;
            Now = Kind.None;
            Frenzy = 1;
            breath = Time.time + 6;
            m?.Stop();
        }
    }
}
