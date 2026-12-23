using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// Three heavy weapons to choose from on the title screen; during play (Tab) the bench takes over.
    public class Garage
    {
        class Row
        {
            public RectTransform area;
            public Image back;
            public Text name, value;
            public Image[] pips = new Image[Weapon.MaxLevel];
        }

        class Card
        {
            public RectTransform area;
            public Image back, edge;
            public Text title;
            public Row[] rows = new Row[4];
        }

        readonly RectTransform root;
        readonly Card[] cards = new Card[3];
        readonly Bench bench;
        const float W = 392, H = 424, Gap = 22;
        static readonly Color Panel = new Color(0.03f, 0.07f, 0.13f, 0.80f), Pink = new Color(1, 0.62f, 0.76f),
            Dim = new Color(1, 1, 1, 0.55f);
        /// Same colours as the parts lying in the street.
        public static readonly Color[] Tints = { new Color(1, 0.45f, 0.38f), new Color(1, 0.80f, 0.32f), new Color(0.45f, 0.80f, 1),
            new Color(0.66f, 0.95f, 0.55f) };

        /// Title: which weapon. Bench: which of the two slots.
        public int Pick { get; private set; } = Player.Heavy;
        public int Slot { get; private set; }
        /// The pointer is on a part slot.
        public bool Over { get; private set; }

        public Garage(Hud h, RectTransform parent)
        {
            root = new GameObject("Weapons").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            Vector2 mid = new Vector2(0.5f, 0.5f), tl = new Vector2(0, 1), tr = new Vector2(1, 1);
            for (int i = 0; i < 3; i++)
            {
                var c = cards[i] = new Card();
                var s = Spec.Of((WeaponKind)(i + 1));
                c.edge = h.Img(root, null, Pink, mid, new Vector2((i - 1) * (W + Gap), 0), new Vector2(W + 6, H + 6));
                c.back = h.Img(c.edge.transform, null, Panel, mid, Vector2.zero, new Vector2(W, H));
                c.area = c.back.rectTransform;
                c.title = h.Txt(c.area, 26, tl, new Vector2(20, -16), TextAnchor.UpperLeft);
                c.title.text = $"{i + 1}  {s.name}";
                var jp = h.Txt(c.area, 20, tr, new Vector2(-18, -20), TextAnchor.UpperRight);
                jp.text = s.jp;
                jp.color = Pink;
                var icon = new GameObject("Icon").AddComponent<RawImage>();
                icon.transform.SetParent(c.area, false);
                icon.raycastTarget = false;
                icon.texture = Resources.Load<Texture2D>("Weapon " + (i + 1));
                var r = icon.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1);
                r.anchoredPosition = new Vector2(0, -118);
                r.sizeDelta = new Vector2(360, 135);
                icon.enabled = icon.texture;
                for (int k = 0; k < 4; k++)
                {
                    var q = c.rows[k] = new Row();
                    q.back = h.Img(c.area, null, Color.clear, new Vector2(0.5f, 1), new Vector2(0, -217 - k * 50), new Vector2(W - 20, 46));
                    q.area = q.back.rectTransform;
                    Vector2 l = new Vector2(0, 0.5f), rr = new Vector2(1, 0.5f);
                    h.Img(q.area, h.Diamond, Tints[k], l, new Vector2(18, 0), new Vector2(15, 15));
                    q.name = h.Txt(q.area, 18, l, new Vector2(36, 0), TextAnchor.MiddleLeft);
                    q.value = h.Txt(q.area, 18, rr, new Vector2(-74, 0), TextAnchor.MiddleRight);
                    for (int m = 0; m < q.pips.Length; m++)
                        q.pips[m] = h.Img(q.area, null, Dim, rr, new Vector2(-54 + m * 18, 0), new Vector2(13, 13));
                }
            }
            root.gameObject.SetActive(false);
            bench = new Bench(h, parent);
        }

        public void Open(int gun, int slot)
        {
            Pick = gun;
            Slot = slot;
        }

        public void Install() => bench.Install((PartKind)Slot);
        public void Finish() => bench.Finish();

        /// Mouse, keys or pad: which weapon, and in play which slot.
        public void Browse(bool title)
        {
            int key = Controls.Slot;
            var s = Controls.Step;
            if (title)
            {
                if (key >= 0 && key < 3) Pick = key + 1;
                Pick = (Pick - 1 + s.x + 3) % 3 + 1;
            }
            else
            {
                if (key >= 0 && key < 2) Pick = key;
                if (s.x != 0) Pick = 1 - Pick;
            }
            if (!title) Slot = (Slot + s.y + 4) % 4;
            Over = false;
            if (Controls.Auto) return;
            var at = Controls.Pointer;
            bool act = Controls.PointerMoved || Controls.Click;
            if (!title)
            {
                bench.Point(at);
                Over = bench.Hot >= 0;
                if (act && Over) Slot = bench.Hot;
                if (Controls.Click && bench.HotTab >= 0) Pick = bench.HotTab;
                int by = Controls.Cycle;
                if (by != 0 && Time.unscaledTime > turned + 0.16f)
                {
                    turned = Time.unscaledTime;
                    Pick = 1 - Pick;
                }
                return;
            }
            for (int i = 0; i < 3; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].area, at, null) && act) Pick = i + 1;
        }

        float turned;

        public void Show(bool on, bool title)
        {
            bench.Show(on && !title, Pick, Slot);
            on &= title;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            root.anchoredPosition = new Vector2(0, 6);
            for (int i = 0; i < 3; i++)
            {
                var c = cards[i];
                var w = Player.I.weapons[i + 1];
                bool sel = i + 1 == Pick;
                c.edge.color = sel ? Pink : new Color(1, 1, 1, 0.10f);
                c.back.color = sel ? new Color(0.24f, 0.13f, 0.22f, 0.95f) : Panel;
                for (int k = 0; k < 4; k++)
                {
                    var q = c.rows[k];
                    var kind = (PartKind)k;
                    int l = w.level[k];
                    q.back.color = Color.clear;
                    q.name.text = w.StatName(kind);
                    q.value.text = w.Stat(kind, l);
                    for (int m = 0; m < q.pips.Length; m++) q.pips[m].color = m < l ? Tints[k] : new Color(1, 1, 1, 0.16f);
                }
            }
        }
    }
}
