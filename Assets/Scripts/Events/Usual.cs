using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Staff raining from the roofs.
    class Rain : Mess
    {
        int drops;
        float next;

        protected override void Start()
        {
            drops = 4 + G.Wave / 2;
            next = Time.time + 0.5f;
            For(5);
            line = "ПРОГНОЗ: местами сотрудники";
            Voice("Синоптики предупреждали. Зонтик не поможет.");
        }

        public override void Step()
        {
            if (drops > 0 && Time.time > next)
            {
                next = Time.time + Random.Range(0.25f, 0.6f);
                drops--;
                G.Drop(Me, ZombieKind.Walker);
            }
            over = drops <= 0 && Left <= 0;
        }
    }

    class Rush : Mess
    {
        readonly List<Zombie> crowd = new List<Zombie>();
        int size;

        protected override void Start()
        {
            G.Pack(5 + G.Wave / 3, crowd);
            size = Mathf.Max(1, crowd.Count);
            For(26);
            Voice("Двери закрываются. Следующая станция: ваше лицо.");
        }

        public override void Step()
        {
            crowd.RemoveAll(z => !z || !z.Alive);
            line = $"ЧАС ПИК: осталось {crowd.Count} из {size}, {Sec} с";
            share = 1 - crowd.Count / (float)size;
            if (crowd.Count == 0)
                Win(800, "Электричка ушла без них. Премия за порядок на платформе.");
            else if (Left <= 0) Lose("Час пик закончился. Они остались.");
        }
    }

    /// The golden employee who leaves on time.
    class Gold : Mess
    {
        Zombie gold;
        float spark;

        protected override void Start()
        {
            gold = G.Runaway();
            For(24);
            if (gold)
                Say(Manga.Who.Zombie, "Отсюда до дома двенадцать минут! Я УСПЕЮ НА УЖИН!");
            else over = true;
        }

        public override void Step()
        {
            if (!gold || !gold.Alive)
            {
                if (gold)
                {
                    G.Gift(gold.Core);
                    Fx.I.Glitter(gold.Core, new Color(1, 0.85f, 0.3f), 60, 6);
                }
                Win(1500, "Никто не уходит с работы вовремя. Никто.");
                return;
            }
            line = $"ЗОЛОТОЙ СОТРУДНИК УХОДИТ ДОМОЙ ВОВРЕМЯ!  {Sec} с";
            share = Rest;
            where = gold.Core + Vector3.up * 0.8f;
            if (Time.time > spark)
            {
                spark = Time.time + 0.35f;
                Fx.I.Glitter(gold.Core, new Color(1, 0.88f, 0.35f), 4, 1.2f);
            }
            if (Left > 0) return;
            Fx.I.Dust(gold.Spot, 2.2f, 16, new Color(1, 0.9f, 0.5f));
            G.Dismiss(gold);
            Lose("Он ушёл. В 18:00. Историки не поверят.");
        }
    }

    /// Stand in the circle and sign nine forms.
    class Parcel : Mess
    {
        Vector3 spot;
        float held;
        GameObject ring, box;

        protected override void Start()
        {
            For(36);
            spot = Ground(Me, 6, 13) ?? Me;
            ring = Object.Instantiate(G.exitRing, spot + Vector3.up * 0.02f, Quaternion.identity);
            ring.transform.localScale = Vector3.one * 1.2f;
            ring.SetActive(true);
            if (G.junk != null && G.junk.Length > 4 && G.junk[4])
            {
                box = Object.Instantiate(G.junk[4], spot, Quaternion.Euler(0, 20, 0));
                box.SetActive(true);
            }
            Voice("Доставка! Распишитесь здесь, здесь и ещё семь раз.");
        }

        public override void Step()
        {
            Vector3 d = Me - spot;
            bool inside = new Vector2(d.x, d.z).magnitude < 2.4f;
            if (inside) held += Time.deltaTime;
            share = held / 9;
            where = spot + Vector3.up * 1.3f;
            line = inside ? $"РАСПИСЫВАЕТЕСЬ ЗА ПОСЫЛКУ...  форма {Mathf.Min(9, 1 + (int)held)} из 9"
                : $"ПОСЫЛКА! Встаньте в круг и распишитесь  {Sec} с";
            if (held >= 9)
            {
                G.Gift(spot + Vector3.up);
                G.Gift(spot + Vector3.up + Vector3.right * 0.5f);
                Fx.I.Glitter(spot + Vector3.up, new Color(0.5f, 1, 0.9f), 50, 5);
                Win(300, "Подпись, печать, копия печати. Посылка ваша.");
            }
            else if (Left <= 0) Lose("Курьер оставил извещение. Приходите вчера.");
        }

        public override void Stop()
        {
            if (ring) Object.Destroy(ring);
            if (box) Object.Destroy(box);
        }
    }

    class Sale : Mess
    {
        protected override void Start()
        {
            Trouble.Frenzy = 1.5f;
            For(15);
            Say(Manga.Who.Machine, "ВНИМАНИЕ! Скидка девяносто процентов! Осталась одна школьница!");
            Hud.I?.Lines();
        }

        public override void Step()
        {
            line = $"ФЛЕШ-РАСПРОДАЖА: все бегут, иены ×2  {Sec} с";
            share = Rest;
            if (Left <= 0) Lose("Распродажа окончена. Товар возврату не подлежит. Конечности тоже.");
        }
    }
}
