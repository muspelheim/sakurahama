using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Lamps blink first, then the arms drop, then the train crosses by the sea. Whoever is on the rails by then was warned.
    public class Crossing : MonoBehaviour
    {
        public static Crossing I { get; private set; }
        public Transform[] arms;
        public Renderer[] lampsA, lampsB;
        public Transform train;
        public Material lampOn, lampOff;
        public float every = 34, trackHalf = 90;
        /// Seconds from the bell to the engine, seconds on the map, half the length and half the width of the train.
        const float Warn = 5, Pass = 8, Half = 26.6f, Wide = 1.6f;
        public static int Hits;
        float start;
        bool on, blink, herHit;
        AudioSource bell, rumble;
        readonly HashSet<Zombie> hit = new HashSet<Zombie>();
        int caught;

        /// Nothing rings and nothing rolls.
        public bool Idle => !on && Time.time < start - 1.5f;
        /// Seconds until the engine is on the map, -1 when no train is on its way.
        public float Coming => on && Time.time - start < Warn ? Warn - (Time.time - start) : -1;
        public bool Running => train.gameObject.activeSelf;

        void Awake() => I = this;

        void Start()
        {
            start = Time.time + 7;
            train.gameObject.SetActive(false);
            bell = Sfx.Loop(gameObject, Sfx.Bell, 0.35f, 45);
            rumble = Sfx.Loop(train.gameObject, Sfx.Rumble, 0.8f, 60);
            bell.Stop();
        }

        /// An express out of turn.
        public void Call()
        {
            if (Idle) start = Time.time + 0.3f;
        }

        void Update()
        {
            float t = Time.time - start;
            bool active = t >= 0 && t < 15.5f;
            if (active != on)
            {
                on = active;
                if (on)
                    bell.Play();
                else
                {
                    bell.Stop();
                    Set(lampsA, false);
                    Set(lampsB, false);
                    start = Time.time + every;
                }
            }
            if (on)
            {
                bool b = Mathf.Repeat(t, 0.9f) < 0.45f;
                if (b != blink || t < 0.1f)
                {
                    blink = b;
                    Set(lampsA, b);
                    Set(lampsB, !b);
                }
            }
            float close = on ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.4f, 4, t)) * (1
                - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 15.2f, t))) : 0;
            foreach (var a in arms) a.localRotation = Quaternion.Euler(0, 0, 82 * (1 - close));
            bool run = on && t > Warn && t < Warn + Pass;
            if (run != train.gameObject.activeSelf)
            {
                train.gameObject.SetActive(run);
                if (run)
                {
                    rumble.Play();
                    hit.Clear();
                    herHit = false;
                    caught = 0;
                }
                else if (caught > 0) Report();
            }
            if (!run) return;
            var p = train.localPosition;
            p.x = Mathf.Lerp(-trackHalf, trackHalf, (t - Warn) / Pass);
            train.localPosition = p;
            Mow(train.position);
        }

        /// Fifty metres of steel at eighty kilometres an hour.
        void Mow(Vector3 c)
        {
            float speed = 2 * trackHalf / Pass;
            bool On(Vector3 q, float more) => Mathf.Abs(q.z - c.z) < Wide + more && Mathf.Abs(q.x - c.x) < Half + 0.6f && q.y < c.y + 4;
            var game = Game.I;
            if (!game || !Game.Playing) return;
            foreach (var z in new List<Zombie>(game.Alive))
            {
                if (!On(z.Spot, z.Girth * 0.5f) || !hit.Add(z)) continue;
                Vector3 to = new Vector3(1, 0, Mathf.Sign(z.Spot.z - c.z) * 0.25f).normalized;
                Hits++;
                caught++;
                Gore.I.Burst(z.Core, to * 1.6f + Vector3.up * 0.6f, 40);
                Sfx.Play(Sfx.Splat, z.Core, 1, 0.6f);
                Sfx.Play(Sfx.Land, z.Core, 1, 0.5f);
                Hud.I?.Shout(z.Big ? "人身事故！！" : Pick(), z.Core + Vector3.up * 0.8f, z.Big ? 2.6f : 1.9f);
                z.Take(new Blow { damage = z.Big ? 900 : 9999, point = z.Core, dir = to, along = Vector3.up, range = 1,
                    part = z.bodies[1].GetComponent<Collider>(), style = Style.Shot, hole = 0.05f, force = 160, fate = !z.Big });
                if (z.Alive) z.Fall(to * 11 + Vector3.up * 6, 2.4f);
                foreach (var b in z.bodies)
                    if (!b.isKinematic) b.linearVelocity = to * (speed * Random.Range(0.55f, 0.9f)) + Vector3.up * Random.Range(4f, 9f);
            }
            Loose.Push(new Vector3(c.x + Half, 0.4f, c.z), 3, Vector3.up * 4 + Vector3.right * 9, 3);
            var her = Player.I;
            if (herHit || her.Dead || her.Wire || !On(her.transform.position, -0.15f)) return;
            if (her.Dodging) return;
            herHit = true;
            Vector3 off = new Vector3(0.5f, 0, her.transform.position.z < c.z ? -1 : 1).normalized;
            her.Hurt(72, her.transform.position - off);
            her.Push(off * 13, 13);
            Hud.I?.Shout("キキーーッ！！", her.Chest + Vector3.up * 0.6f, 2.4f);
        }

        static string Pick() => new[] { "ドガァン！！", "ご乗車ありがとう！！", "定刻通り！！", "特急！！" }[Random.Range(0, 4)];

        void Report()
        {
            Player.I.Fury.Add(0.04f * caught);
            Game.I.Pay(60 * caught);
            Manga.I?.Say(Manga.Who.Voice, caught > 4 ? $"Экспресс прибыл по расписанию. Пассажиров принято: {caught}. Стоячих мест нет."
                : "Экспресс прошёл по расписанию. Задержки по вине тех, кто был на путях, не будет.", 1);
        }

        void Set(Renderer[] r, bool v)
        {
            foreach (var x in r) x.sharedMaterial = v ? lampOn : lampOff;
        }
    }
}
