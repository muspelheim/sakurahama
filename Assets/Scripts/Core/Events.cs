using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What happens in the middle of a wave, so that no wave is just "more of them": staff raining from the roofs, a rush hour,
    /// a golden employee who leaves on time, a parcel to sign for, a flash sale.
    public class Trouble : MonoBehaviour
    {
        public enum Kind { None, Rain, Rush, Gold, Parcel, Sale }
        public static Trouble I { get; private set; }
        /// How much faster everybody runs at the moment, and how many times over they pay.
        public static float Frenzy = 1;
        public static int Deal => Frenzy > 1 ? 2 : 1;

        public Kind Now { get; private set; }
        public string Line { get; private set; } = "";
        /// Progress for the bar on the screen, below zero = no bar.
        public float Share { get; private set; } = -1;
        /// Where the screen should point, if anywhere.
        public Vector3? Where { get; private set; }
        public static int Count { get; private set; }

        readonly List<(float at, Kind k)> plan = new List<(float, Kind)>();
        readonly List<Zombie> crowd = new List<Zombie>();
        Zombie gold;
        GameObject ring, box;
        Vector3 spot;
        float until, from, held, nextDrop, sayAt;
        int drops, size;

        void Awake()
        {
            I = this;
            Frenzy = 1;
            Count = 0;
        }

        void OnDestroy() { Frenzy = 1; }

        public void Plan(int wave, bool night, bool boss)
        {
            plan.Clear();
            if (boss)
            {
                plan.Add((0.35f, Kind.Rain));
                plan.Add((0.75f, Kind.Sale));
                return;
            }
            if (!night)
            {
                switch (wave)
                {
                    case 1: plan.Add((0.30f, Kind.Gold)); break;
                    case 2: plan.Add((0.15f, Kind.Rain)); plan.Add((0.55f, Kind.Sale)); break;
                    case 3: plan.Add((0.15f, Kind.Parcel)); plan.Add((0.60f, Kind.Rush)); break;
                    default: plan.Add((0.10f, Kind.Rain)); plan.Add((0.35f, Kind.Gold)); plan.Add((0.70f, Kind.Sale)); break;
                }
                return;
            }
            var all = new List<Kind> { Kind.Rain, Kind.Rush, Kind.Gold, Kind.Parcel, Kind.Sale };
            int n = wave < 3 ? 1 : 2;
            for (int i = 0; i < n; i++)
            {
                int k = Random.Range(0, all.Count);
                plan.Add((0.15f + 0.45f * i, all[k]));
                all.RemoveAt(k);
            }
        }

        void Update()
        {
            var g = Game.I;
            if (!Game.Playing || AutoTest.Gallery && Now == Kind.None) return;
            float now = Time.time;
            if (Now == Kind.None)
            {
                if (plan.Count == 0 || g.Resting || g.Left == 0 || g.Progress < plan[0].at || Player.I.Fury.On
                    || Hud.I && Hud.I.Show != null && Hud.I.Show.Busy)
                    return;
                var k = plan[0].k;
                plan.RemoveAt(0);
                if (g.Left < 4 && !g.Boss && k != Kind.Rain) k = Kind.Rush;
                Begin(k);
                return;
            }   // the last three left over: a second wind instead of a walk
            float left = Mathf.Max(0, until - now);
            int s = Mathf.CeilToInt(left);
            switch (Now)
            {
                case Kind.Rain:
                    if (drops > 0 && now > nextDrop)
                    {
                        nextDrop = now + Random.Range(0.25f, 0.6f);
                        drops--;
                        g.Drop(Player.I.transform.position, ZombieKind.Walker);
                    }
                    if (drops <= 0 && left <= 0) End();
                    break;
                case Kind.Rush:
                    crowd.RemoveAll(z => !z || !z.Alive);
                    Line = $"ЧАС ПИК: осталось {crowd.Count} из {size}, {s} с";
                    Share = 1 - crowd.Count / (float)size;
                    if (crowd.Count == 0)
                    {
                        Win(800, "Электричка ушла без них. Премия за порядок на платформе.");
                    }
                    else if (left <= 0)
                    {
                        Say(Manga.Who.Voice, "Час пик закончился. Они остались.");
                        End();
                    }
                    break;
                case Kind.Gold:
                    if (!gold || !gold.Alive)
                    {
                        if (gold)
                        {
                            g.Gift(gold.Core);
                            Fx.I.Glitter(gold.Core, new Color(1, 0.85f, 0.3f), 60, 6);
                        }
                        Win(1500, "Никто не уходит с работы вовремя. Никто.");
                        break;
                    }
                    Line = $"ЗОЛОТОЙ СОТРУДНИК УХОДИТ ДОМОЙ ВОВРЕМЯ!  {s} с";
                    Share = left / (until - from);
                    Where = gold.Core + Vector3.up * 0.8f;
                    if (now > sayAt)
                    {
                        sayAt = now + 0.35f;
                        Fx.I.Glitter(gold.Core, new Color(1, 0.88f, 0.35f), 4, 1.2f);
                    }
                    if (left <= 0)
                    {
                        Fx.I.Dust(gold.Spot, 2.2f, 16, new Color(1, 0.9f, 0.5f));
                        g.Dismiss(gold);
                        Say(Manga.Who.Voice, "Он ушёл. В 18:00. Историки не поверят.");
                        End();
                    }
                    break;
                case Kind.Parcel:
                    var p = Player.I.transform.position;
                    bool inside = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(spot.x, spot.z)) < 2.4f;
                    if (inside) held += Time.deltaTime;
                    Share = held / 9;
                    Where = spot + Vector3.up * 1.3f;
                    Line = inside ? $"РАСПИСЫВАЕТЕСЬ ЗА ПОСЫЛКУ...  форма {Mathf.Min(9, 1 + (int)held)} из 9"
                        : $"ПОСЫЛКА! Встаньте в круг и распишитесь  {s} с";
                    if (held >= 9)
                    {
                        g.Gift(spot + Vector3.up);
                        g.Gift(spot + Vector3.up + Vector3.right * 0.5f);
                        Fx.I.Glitter(spot + Vector3.up, new Color(0.5f, 1, 0.9f), 50, 5);
                        Win(300, "Подпись, печать, копия печати. Посылка ваша.");
                    }
                    else if (left <= 0)
                    {
                        Say(Manga.Who.Voice, "Курьер оставил извещение. Приходите вчера.");
                        End();
                    }
                    break;
                case Kind.Sale:
                    Line = $"ФЛЕШ-РАСПРОДАЖА: все бегут, иены ×2  {s} с";
                    Share = left / (until - from);
                    if (left <= 0)
                    {
                        Say(Manga.Who.Voice, "Распродажа окончена. Товар возврату не подлежит. Конечности тоже.");
                        End();
                    }
                    break;
            }
        }

        public void Begin(Kind k)
        {
            var g = Game.I;
            float now = Time.time;
            Now = k;
            Count++;
            from = now;
            Share = -1;
            Where = null;
            Vector3 me = Player.I.transform.position;
            Sfx.Play(Sfx.Bell, me, 0.6f, 1.3f);
            switch (k)
            {
                case Kind.Rain:
                    drops = 4 + g.Wave / 2;
                    nextDrop = now + 0.5f;
                    until = now + 5;
                    Line = "ПРОГНОЗ: местами сотрудники";
                    Say(Manga.Who.Voice, "Синоптики предупреждали. Зонтик не поможет.");
                    break;
                case Kind.Rush:
                    crowd.Clear();
                    g.Pack(5 + g.Wave / 3, crowd);
                    size = Mathf.Max(1, crowd.Count);
                    until = now + 26;
                    Say(Manga.Who.Voice, "Двери закрываются. Следующая станция: ваше лицо.");
                    break;
                case Kind.Gold:
                    gold = g.Runaway();
                    until = now + 24;
                    if (!gold)
                    {
                        End();
                        return;
                    }
                    Say(Manga.Who.Zombie, "Отсюда до дома двенадцать минут! Я УСПЕЮ НА УЖИН!");
                    break;
                case Kind.Parcel:
                    until = now + 36;
                    held = 0;
                    spot = me;
                    for (int i = 0; i < 24; i++)
                    {
                        var o = new Vector3(Random.Range(-1.6f, 1.6f), 0,
                            Mathf.Clamp(me.z + Random.Range(6f, 13f) * (Random.value < 0.5f ? -1 : 1), -44, 46));
                        if (UnityEngine.AI.NavMesh.SamplePosition(o, out var h, 0.6f, -1) && Vector3.Distance(h.position, me) > 4)
                        {
                            spot = h.position;
                            break;
                        }
                    }
                    ring = Instantiate(g.exitRing, spot + Vector3.up * 0.02f, Quaternion.identity);
                    ring.transform.localScale = Vector3.one * 1.2f;
                    ring.SetActive(true);
                    if (g.junk != null && g.junk.Length > 4 && g.junk[4])
                    {
                        box = Instantiate(g.junk[4], spot, Quaternion.Euler(0, 20, 0));
                        box.SetActive(true);
                    }
                    Say(Manga.Who.Voice, "Доставка! Распишитесь здесь, здесь и ещё семь раз.");
                    break;
                case Kind.Sale:
                    Frenzy = 1.5f;
                    until = now + 15;
                    Say(Manga.Who.Machine, "ВНИМАНИЕ! Скидка девяносто процентов! Осталась одна школьница!");
                    if (Hud.I) Hud.I.Lines();
                    break;
            }
        }

        void Win(int yen, string text)
        {
            Game.I.Pay(yen);
            Sfx.Play(Sfx.Coin, Player.I.transform.position, 0.8f, 1);
            Hud.I?.Toast($"+ ¥ {yen}");
            Player.I.Fury.Add(0.2f);
            Say(Manga.Who.Voice, text);
            End();
        }

        void End()
        {
            Now = Kind.None;
            Line = "";
            Share = -1;
            Where = null;
            Frenzy = 1;
            gold = null;
            crowd.Clear();
            if (ring) Destroy(ring);
            if (box) Destroy(box);
        }

        static void Say(Manga.Who who, string text) => Manga.I?.Say(who, text, 1);
    }
}
