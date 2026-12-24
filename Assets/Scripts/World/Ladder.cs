using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// A ladder to the roofs. She climbs it with E, the dead queue for it, and whoever stands on top can kick it.
    public class Ladder : MonoBehaviour
    {
        public static readonly List<Ladder> All = new List<Ladder>();
        public const float Rung = 0.32f;
        /// Where feet stand below and above, and the way that points off the wall.
        public Vector3 foot, head, away;
        readonly List<Zombie> on = new List<Zombie>();
        float started = -9;
        public static int Kicked;

        /// The point right above the foot, level with the roof.
        public Vector3 Top => new Vector3(foot.x, head.y, foot.z);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            Handle.On(gameObject, 1.15f, foot, () => "CLIMB", () => Player.I.Climb.Begin(this, true));
            Handle.On(gameObject, 1.35f, head, () => Busy ? "KICK IT" : "SLIDE DOWN", () =>
            {
                if (Busy)
                    Kick();
                else Player.I.Climb.Begin(this, false);
            });
        }

        public static Ladder Near(Vector3 p)
        {
            foreach (var l in All)
                if ((l.foot - p).sqrMagnitude < 2.6f || (l.head - p).sqrMagnitude < 2.6f) return l;
            return null;
        }

        public bool Busy { get { on.RemoveAll(z => !z || !z.Alive || z.Rungs != this); return on.Count > 0; } }

        /// One after the other: the next may start when there is a metre of air above him.
        public bool Take(Zombie z)
        {
            if (Time.time < started + 1.0f) return false;
            started = Time.time;
            on.Add(z);
            return true;
        }

        void Kick()
        {
            int n = 0;
            foreach (var z in on.ToArray())
            {
                if (!z || !z.Alive || z.Rungs != this) continue;
                z.Fall(away * Random.Range(2.5f, 4.5f) + Vector3.up * 1.5f, 1.6f);
                n++;
            }
            on.Clear();
            Kicked += n;
            Sfx.Play(Sfx.Clang, head, 1, 0.7f);
            Hud.I?.Shout(n > 2 ? "全員、不採用！！" : "ガコーン！！", Top + Vector3.up * 1.2f, 2);
            Player.I.Fury.Add(0.05f * n);
            Player.I.rig.Shake(0.3f);
        }
    }
}
