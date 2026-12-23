using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// Marks a soda machine; its forward is where the customer stands.
    public class Vendor : MonoBehaviour
    {
        public Vector3 Front => transform.position + transform.forward * 1.15f;
        public Light lamp;

        void Update()
        {
            if (!lamp || !Game.I) return;
            bool on = Game.I.Resting;
            if (lamp.enabled != on) lamp.enabled = on;
            if (on) lamp.intensity = 2.2f + 0.5f * Mathf.Sin(Clock.Now * 5);
        }
    }

    /// Six cans behind the glass. Everything a girl needs between two waves, for the coins that zombies leave behind.
    public class Kiosk
    {
        class Item { public string jp, name, about; public int price; public Color can; }

        class Cell
        {
            public RectTransform area;
            public Image back, edge, flash;
            public Text price, about;
            public float at = -9;
        }

        static readonly Item[] items =
        {
            new Item { jp = "メロンソーダ", name = "MELON SODA", about = "+60 здоровья. Дыни: 0 %.", price = 400,
                can = new Color(0.35f, 0.88f, 0.45f) },
            new Item { jp = "激怒ウーロン茶", name = "OOLONG OF WRATH", about = "+50 % ярости. Заварен криком.", price = 700,
                can = new Color(0.90f, 0.42f, 0.22f) },
            new Item { jp = "残業エナジー", name = "OVERTIME ENERGY", about = "Урон ×1,5 на всю следующую волну. Сон отменён.", price = 900,
                can = new Color(1, 0.84f, 0.22f) },
            new Item { jp = "コーンポタージュ", name = "HOT CORN POTAGE",
                about = "+20 к запасу здоровья навсегда. Горячий суп в банке. Да, это правда бывает.", price = 1000,
                can = new Color(1, 0.93f, 0.62f) },
            new Item { jp = "謎の部品", name = "MYSTERY PART", about = "Деталь для оружия. Почему в автомате с газировкой? Япония.",
                price = 600, can = new Color(0.62f, 0.66f, 0.95f) },
            new Item { jp = "武器交換", name = "WEAPON TRADE-IN", about = "", price = 500, can = new Color(1, 0.50f, 0.70f) },
        };
        readonly RectTransform root;
        readonly Cell[] cells = new Cell[6];
        readonly Text purse, help, title;
        readonly Image shade;
        int pick;
        float openAt, noteAt = -9;
        int swap;
        string line = "";
        static readonly Color Panel = new Color(0.03f, 0.07f, 0.13f, 0.88f), Pink = new Color(1, 0.62f, 0.76f);

        public Kiosk(Hud h, RectTransform parent)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1), tl = new Vector2(0, 1), bot = new Vector2(0.5f, 0);
            root = new GameObject("Kiosk").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            shade = h.Img(root, null, new Color(0.02f, 0.05f, 0.10f, 0.72f), mid, Vector2.zero, new Vector2(4000, 3000));
            h.Img(root, null, new Color(0.80f, 0.10f, 0.12f), mid, Vector2.zero, new Vector2(1356, 850));
            h.Img(root, null, new Color(0.95f, 0.95f, 0.92f), mid, new Vector2(0, 8), new Vector2(1312, 706));
            title = h.Txt(root, 42, mid, new Vector2(-640, 393), TextAnchor.MiddleLeft);
            title.text = "桜ソーダ   SAKURA SODA";
            purse = h.Txt(root, 42, mid, new Vector2(640, 393), TextAnchor.MiddleRight);
            purse.color = new Color(1, 0.92f, 0.45f);
            help = h.Txt(root, 25, mid, new Vector2(0, -386), TextAnchor.MiddleCenter);
            for (int i = 0; i < 6; i++)
            {
                var c = cells[i] = new Cell();
                var q = items[i];
                c.edge = h.Img(root, null, Pink, mid, new Vector2((i % 3 - 1) * 430, 182 - i / 3 * 348), new Vector2(412, 332));
                c.back = h.Img(c.edge.transform, null, Panel, mid, Vector2.zero, new Vector2(402, 322));
                c.area = c.back.rectTransform;
                // The can: body, shine, rims.
                var can = h.Img(c.area, null, q.can, mid, new Vector2(-138, 34), new Vector2(82, 140));
                h.Img(can.transform, null, new Color(1, 1, 1, 0.45f), mid, new Vector2(-24, 0), new Vector2(12, 140));
                h.Img(can.transform, null, new Color(0, 0, 0, 0.18f), mid, new Vector2(33, 0), new Vector2(16, 140));
                foreach (int s in new[] { -1, 1 })
                    h.Img(can.transform, null, new Color(0.80f, 0.84f, 0.88f), mid, new Vector2(0, s * 75), new Vector2(70, 11));
                h.Img(can.transform, h.Diamond, new Color(1, 1, 1, 0.92f), mid, Vector2.zero, new Vector2(54, 54));
                var no = h.Txt(can.transform, 26, mid, Vector2.zero, TextAnchor.MiddleCenter);
                no.text = (i + 1).ToString();
                no.color = new Color(0.15f, 0.1f, 0.2f);
                var jp = h.Txt(c.area, 25, tl, new Vector2(128, -34), TextAnchor.UpperLeft);
                jp.text = q.jp;
                jp.color = q.can;
                h.Txt(c.area, 22, tl, new Vector2(128, -70), TextAnchor.UpperLeft).text = q.name;
                c.price = h.Txt(c.area, 34, tl, new Vector2(128, -110), TextAnchor.UpperLeft);
                c.about = h.Txt(c.area, 20, tl, new Vector2(22, -208), TextAnchor.UpperLeft);
                c.about.lineSpacing = 1.05f;
                c.about.horizontalOverflow = HorizontalWrapMode.Wrap;
                c.about.rectTransform.sizeDelta = new Vector2(362, 100);
                c.about.rectTransform.pivot = new Vector2(0, 1);
                c.about.rectTransform.anchoredPosition = new Vector2(20, -206);
                c.flash = h.Img(c.area, null, Color.clear, mid, Vector2.zero, new Vector2(402, 322));
            }
            root.gameObject.SetActive(false);
        }

        static int Other(int now) => now % 3 + 1;

        public void Open(Vendor v)
        {
            pick = Player.I.Hp < Player.I.maxHp * 0.7f ? 0 : 1;
            swap = Other(Player.Heavy);
            openAt = Clock.Now;
            line = "";
            Sfx.Play(Sfx.Coin, v.transform.position, 0.6f, 1);
        }

        /// Why this can will not come out; null = it will.
        string Refuse(int i)
        {
            var p = Player.I;
            if (Game.I.Yen < items[i].price) return "НЕ ХВАТАЕТ ИЕН. ЗОМБИ ПЛАТЯТ ЗА СЕБЯ САМИ.";
            return i switch
            {
                0 => p.Hp >= p.maxHp ? "ТЫ И ТАК ЗДОРОВА. ФИЗИЧЕСКИ." : null,
                1 => p.Fury.Full ? "ЗЛЕЕ УЖЕ НЕКУДА." : null,
                2 => Game.I.HasOvertime ? "ВТОРАЯ БАНКА ЗАПРЕЩЕНА В 46 ПРЕФЕКТУРАХ." : null,
                3 => p.maxHp >= 200 ? "СУП КОНЧИЛСЯ. ТЫ ВЫПИЛА ВЕСЬ." : null,
                _ => null
            };
        }

        public bool Buy(int i)
        {
            var no = Refuse(i);
            var p = Player.I;
            noteAt = Clock.Now;
            if (no != null)
            {
                line = no;
                Sfx.Play(Sfx.MagOut, p.transform.position, 0.6f, 0.7f);
                return false;
            }
            Game.I.Pay(-items[i].price);
            cells[i].at = Clock.Now;
            Sfx.Play(Sfx.Coin, p.transform.position, 0.8f, 1);
            Sfx.Play(Sfx.Can, p.transform.position, 0.8f, 1);
            line = "ГАТЯН! СПАСИБО ЗА ПОКУПКУ!";
            Fx.I.Glitter(p.Chest, items[i].can, 26, 2.4f);
            switch (i)
            {
                case 0: p.Heal(60); Manga.I?.Cheers("Ноль процентов дыни. Сто процентов счастья."); break;
                case 1: p.Fury.Add(0.5f); Manga.I?.Cheers("Я абсолютно спокойна. АБСОЛЮТНО."); break;
                case 2: Game.I.Overtime(); Manga.I?.Cheers("Я слышу цвета!"); break;
                case 3: p.Toughen(20); Manga.I?.Cheers("Суп. Из автомата. Цивилизация спасена."); break;
                case 4: Game.I.Found((PartKind)Game.I.Lucky()); break;
                case 5: p.Arm(swap, true); swap = Other(Player.Heavy); break;
            }
            return true;
        }

        /// True = closed.
        public bool Browse()
        {
            if (Clock.Now < openAt + 0.12f) return false;
            if (Controls.Bag || Controls.Pause) return true;
            var s = Controls.Step;
            if (s != Vector2Int.zero) pick = ((pick % 3 + s.x + 3) % 3) + ((pick / 3 + s.y + 2) % 2) * 3;
            bool over = false;
            var at = Controls.Pointer;
            for (int i = 0; i < 6; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(cells[i].area, at, null))
                {
                    over = true;
                    if (Controls.PointerMoved || Controls.Click) pick = i;
                }
            int key = Controls.Digit;
            if (key >= 0 && key < 6)
            {
                pick = key;
                Buy(key);
            }
            else if (Controls.Fit || Controls.Enter || Controls.Click && over) Buy(pick);
            return false;
        }

        public void Show(bool on)
        {
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            float now = Clock.Now, u = Mathf.Clamp01((now - openAt) / 0.16f);
            root.localScale = Vector3.one * (0.86f + 0.14f * (1 - (1 - u) * (1 - u)));
            purse.text = $"\u00a5 {Game.I.Yen:N0}".Replace(',', ' ').Replace('\u00a0', ' ');
            for (int i = 0; i < 6; i++)
            {
                var c = cells[i];
                var q = items[i];
                bool sel = i == pick, can = Refuse(i) == null;
                c.edge.color = sel ? Pink : new Color(0.55f, 0.60f, 0.68f, 0.5f);
                c.back.color = sel ? new Color(0.24f, 0.13f, 0.22f, 0.97f) : Panel;
                c.price.text = "\u00a5 " + q.price;
                c.price.color = can ? new Color(1, 0.92f, 0.45f) : new Color(1, 1, 1, 0.35f);
                c.edge.rectTransform.localScale = Vector3.one * (sel ? 1.03f : 1);
                float t = now - c.at;
                c.flash.color = new Color(1, 1, 1, Mathf.Clamp01(1 - t * 3) * 0.6f);
                c.about.text = i == 5 ? $"{Spec.Of((WeaponKind)Player.Heavy).name}  >  {Spec.Of((WeaponKind)swap).name}. Детали переедут сами. Не спрашивай как." : q.about;
            }
            help.text = now < noteAt + 1.8f ? line : "CLICK  or  1 - 6   buy          TAB   back to the street";
            help.color = now < noteAt + 1.8f ? new Color(1, 0.92f, 0.45f) : Color.white;
        }
    }
}
