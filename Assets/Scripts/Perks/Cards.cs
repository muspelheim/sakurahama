using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What is offered between the waves. Each one is a gift with small print.
    public static class Cards
    {
        static int count;
        static float beat;
        static readonly Color Rose = new Color(1, 0.62f, 0.76f), Gold = new Color(1, 0.82f, 0.35f), Sky = new Color(0.55f, 0.82f, 1),
            Mint = new Color(0.55f, 0.95f, 0.80f), Fire = new Color(1, 0.52f, 0.36f), Violet = new Color(0.78f, 0.66f, 1);

        public static readonly Perk[] All =
        {
            new Perk { kanji = "花", jp = "花吹雪", name = "ЛЕПЕСТКОВАЯ СМЕРТЬ", tint = Rose,
                good = "Убитые взрываются лепестками и ранят соседей.", bad = "Зомби на 15% быстрее. От красоты.",
                tune = t => t.foeSpeed *= 1.15f, killed = (z, b) =>
            {
                if (b.spent) return;
                Vector3 at = z.Core;
                Perks.Later(b.echo ? 0.22f : 0.08f, () =>
                {
                    Fx.I.Petals(at, 54, 6);
                    Fx.I.Ring(at, 0.3f, 3, 0.3f, new Color(1, 0.6f, 0.8f));
                    Sfx.Play(Sfx.Slice, at, 0.6f, 1.4f);
                    foreach (var q in Perks.Around(at, 2.9f)) Perks.Echo(q, 48 * Perks.Now.blast, at, Style.Bullet);
                });
            } },
            new Perk { kanji = "珈", jp = "八杯目の珈琲", name = "ВОСЬМОЙ ЭСПРЕССО", tint = Fire,
                good = "Стреляешь, рубишь и перезаряжаешь на треть быстрее.", bad = "Магазин на четверть меньше: руки дрожат.", tune = t =>
            {
                t.rate *= 1.33f;
                t.reload *= 1.33f;
                t.mag *= 0.75f;
            } },
            new Perk { kanji = "巨", jp = "大きいことはいいことだ", name = "ГИГАНТОМАНИЯ", tint = Gold, good = "За каждого зомби платят вдвое.",
                bad = "Каждый зомби на треть больше. И здоровее.", tune = t =>
            {
                t.foeSize *= 1.28f;
                t.foeHp *= 1.3f;
                t.yen *= 2;
            } },
            new Perk { kanji = "月", jp = "月面有給休暇", name = "ОТПУСК НА ЛУНЕ", tint = Sky,
                good = "Прыжки втрое выше. Подстреленные улетают.", bad = "Приземляться придётся дольше.", tune = t =>
            {
                t.gravity *= 0.36f;
                t.jump *= 1.05f;
            } },
            new Perk { kanji = "頭", jp = "頭でっかち", name = "ГОЛОВА С ПЛЕЧ", tint = Violet,
                good = "Головы у зомби вдвое больше, и попадать в них больнее.", bad = "Всё, что ниже шеи, на четверть крепче.", tune = t =>
            {
                t.foeHead *= 1.8f;
                t.head *= 1.4f;
            }, struck = (Zombie z, ref Blow b, int part) =>
            {
                if (part != 2) b.damage *= 0.75f;
            } },
            new Perk { kanji = "吸", jp = "吸血弁当", name = "ВАМПИРСКОЕ БЕНТО", tint = Fire, good = "Убийство вблизи лечит.",
                bad = "Аптечки и газировка лечат вдвое хуже.", tune = t => t.heal *= 0.5f, killed = (z, b) =>
            {
                if (b.spent || Vector3.Distance(z.Spot, Player.I.transform.position) > 3.4f) return;
                if (Player.I.Mend(6)) Fx.I.Glitter(Player.I.Chest, new Color(1, 0.3f, 0.4f), 12, 1.6f);
            } },
            new Perk { kanji = "金", jp = "金利三百％", name = "КРЕДИТ ПОД 300%", tint = Gold, good = "5000 иен прямо сейчас.",
                bad = "Дальше половина выручки уходит банку. Навсегда.", taken = () => Game.I.Pay(5000), tune = t => t.yen *= 0.5f },
            new Perk { kanji = "爆", jp = "忘年会", name = "КОРПОРАТИВ", tint = Fire,
                good = "Каждый шестой убитый взрывается по-настоящему.", bad = "Тебя тоже пригласили.", taken = () => count = 0,
                killed = (z, b) =>
            {
                if (b.spent || ++count % 6 != 0) return;
                Vector3 at = z.Core;
                Perks.Later(0.18f, () => Boom.At(at, 3.8f, 14, 190, 80, null));
            } },
            new Perk { kanji = "硝", jp = "ガラスの女子高生", name = "СТЕКЛЯННАЯ ШКОЛЬНИЦА", tint = Sky, good = "Весь твой урон выше на 60%.",
                bad = "Здоровья на 35 меньше.", tune = t => t.damage *= 1.6f, taken = () => Player.I.Toughen(-35) },
            new Perk { kanji = "罷", jp = "春闘", name = "ПРОФСОЮЗ ЗОМБИ", tint = Mint,
                good = "Каждый пятый зомби бастует: стоит и не работает.", bad = "Остальные работают за двоих: бьют на 25% больнее.",
                tune = t =>
            {
                t.strike = 0.2f;
                t.foeHurt *= 1.25f;
            } },
            new Perk { kanji = "忍", jp = "通信講座忍者", name = "ЗАОЧНЫЕ КУРСЫ НИНДЗЯ", tint = Violet,
                good = "Второй прыжок в воздухе, бег на 12% быстрее.",
                bad = "Уворот восстанавливается вдвое дольше: конспекты тяжёлые.", tune = t =>
            {
                t.leaps++;
                t.walk *= 1.12f;
                t.dodge *= 2;
            } },
            new Perk { kanji = "落", jp = "落とし物センター", name = "СТОЛ НАХОДОК", tint = Mint,
                good = "Зомби роняют вдвое больше деталей и онигири.", bad = "Они на 15% живучее: рюкзаки полные.", tune = t =>
            {
                t.drops *= 2.2f;
                t.foeHp *= 1.15f;
            } },
            new Perk { kanji = "押", jp = "押し売り", name = "АГРЕССИВНАЯ РЕКЛАМА", tint = Gold,
                good = "Конец перезарядки сбивает с ног всех рядом.", bad = "Сама перезарядка на 20% дольше.",
                tune = t => t.reload *= 0.8f, loaded = w => Shout(3.4f, "いかがですか！！") },
            new Perk { kanji = "鼓", jp = "上の階の住人", name = "СОСЕДИ СВЕРХУ", tint = Rose,
                good = "Каждые девять секунд удар барабана валит всех вокруг.", bad = "Зомби злятся на шум: на 8% быстрее.",
                tune = t => t.foeSpeed *= 1.08f, taken = () => beat = Time.time + 3, tick = () =>
            {
                if (Time.time < beat || Game.I.Alive.Count == 0) return;
                beat = Time.time + 9;
                Sfx.Play(Sfx.Taiko, Player.I.transform.position, 1, 0.8f);
                Shout(5.2f, "ドン！！");
            } },
            new Perk { kanji = "保", jp = "生命保険", name = "СТРАХОВКА ЖИЗНИ", tint = Mint, good = "Один раз смерть отменяется. Со взрывом.",
                bad = "Страховая заберёт все иены.", dies = () =>
            {
                var p = Player.I;
                Perks.Remove(Find("保"));
                Game.I.Pay(-Game.I.Yen);
                p.Mend(p.maxHp * 0.5f);
                Vector3 at = p.transform.position + Vector3.up * 0.6f;
                Boom.At(at, 5, 0, 260, 120, null);
                Fx.I.Petals(at, 160, 8);
                Game.I.Slow(0.25f, 1.4f);
                Manga.I?.Say(Manga.Who.Voice, "Страховой случай признан. Документы по почте. Живите.", 1);
                return true;
            } },
            new Perk { kanji = "残", jp = "サービス残業", name = "СВЕРХУРОЧНЫЕ", tint = Sky,
                good = "Полторы оплаты и онигири в начале каждой волны.", bad = "Перерыв втрое короче.", tune = t =>
            {
                t.yen *= 1.5f;
                t.rest *= 0.34f;
            }, wave = n => Player.I.Toss.Found(Random.Range(0, 4), 1) },
        };

        public static Perk Find(string kanji) => System.Array.Find(All, p => p.kanji == kanji);

        /// Everybody near her is thrown off their feet.
        static void Shout(float r, string word)
        {
            Vector3 at = Player.I.transform.position;
            Fx.I.Ring(at + Vector3.up * 0.15f, 0.4f, r, 0.35f, new Color(1, 0.85f, 0.4f), true);
            foreach (var z in Perks.Around(at + Vector3.up, r))
                if (!z.Big) z.Fall((z.Spot - at).normalized * 3.6f + Vector3.up * 2.4f, 0.9f);
            Loose.Push(at, r, Vector3.up * 3, 2);
            Hud.I?.Shout(word, at + Vector3.up * 1.5f, 1.7f);
        }

        /// Three that she does not have yet; one of them, when there is one, is a strange part for a weapon she carries.
        public static List<Perk> Deal(bool part)
        {
            var hand = new List<Perk>();
            if (part)
            {
                var q = Quirks.Offer();
                if (q != null) hand.Add(q);
            }
            var rest = new List<Perk>(All);
            rest.RemoveAll(Perks.Has);
            if (Player.I.maxHp < 80) rest.Remove(Find("硝"));
            while (hand.Count < 3 && rest.Count > 0)
            {
                int i = Random.Range(0, rest.Count);
                hand.Add(rest[i]);
                rest.RemoveAt(i);
            }
            for (int i = 0; i < hand.Count; i++)
            {
                int k = Random.Range(i, hand.Count);
                (hand[i], hand[k]) = (hand[k], hand[i]);
            }
            return hand;
        }
    }
}
