using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// Three cards face up between two waves. One comes along, with everything written on it in small letters.
    public class Draft
    {
        class Card { public RectTransform area; public Image edge, glow; public Text kanji, jp, name, good, bad; }

        readonly RectTransform root;
        readonly Card[] cards = new Card[3];
        readonly Text help;
        List<Perk> hand;
        int pick = 1;
        float openAt, takenAt;
        bool taken;
        public bool Closing => taken;

        public Draft(Hud h, RectTransform parent)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            root = new GameObject("Draft").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            h.Img(root, null, new Color(0.04f, 0.02f, 0.07f, 0.80f), mid, Vector2.zero, new Vector2(4000, 3000));
            var t = h.Txt(root, 46, mid, new Vector2(0, 400), TextAnchor.MiddleCenter);
            t.text = "運命の三択     ВЫБЕРИ СВОЮ ОШИБКУ";
            help = h.Txt(root, 24, mid, new Vector2(0, -412), TextAnchor.MiddleCenter);
            help.text = "CLICK  or  1 - 3   take          R   пусть решит судьба";
            for (int i = 0; i < 3; i++)
            {
                var c = cards[i] = new Card();
                c.glow = h.Img(root, null, Color.clear, mid, new Vector2((i - 1) * 470, 0), new Vector2(452, 668));
                c.edge = h.Img(c.glow.transform, null, Color.white, mid, Vector2.zero, new Vector2(432, 648));
                var back = h.Img(c.edge.transform, null, new Color(0.985f, 0.965f, 0.92f), mid, Vector2.zero, new Vector2(420, 636));
                c.area = back.rectTransform;
                h.Img(c.area, null, new Color(0.10f, 0.07f, 0.14f), mid, new Vector2(0, 172), new Vector2(388, 262));
                c.kanji = h.Txt(c.area, 170, mid, new Vector2(0, 178), TextAnchor.MiddleCenter);
                c.jp = h.Txt(c.area, 22, mid, new Vector2(0, 62), TextAnchor.MiddleCenter);
                c.name = Wide(h, c.area, 29, new Vector2(0, 2), 84, TextAnchor.MiddleCenter);
                c.good = Wide(h, c.area, 22, new Vector2(0, -102), 118, TextAnchor.UpperCenter);
                c.bad = Wide(h, c.area, 20, new Vector2(0, -232), 100, TextAnchor.UpperCenter);
                foreach (var x in new[] { c.name, c.good, c.bad })
                {
                    x.color = new Color(0.12f, 0.08f, 0.16f);
                    foreach (var s in x.GetComponents<Shadow>()) s.enabled = false;
                }
                c.bad.color = new Color(0.72f, 0.12f, 0.16f);
            }
            root.gameObject.SetActive(false);
        }

        static Text Wide(Hud h, Transform on, int size, Vector2 at, float high, TextAnchor a)
        {
            var t = h.Txt(on, size, new Vector2(0.5f, 0.5f), at, a);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(376, high);
            t.rectTransform.anchoredPosition = at;
            t.lineSpacing = 1.02f;
            return t;
        }

        public void Open(List<Perk> cardsIn)
        {
            hand = cardsIn;
            pick = 1;
            openAt = Clock.Now;
            taken = false;
            for (int i = 0; i < 3; i++)
            {
                bool on = i < hand.Count;
                cards[i].glow.gameObject.SetActive(on);
                if (!on) continue;
                var q = hand[i];
                cards[i].kanji.text = q.kanji;
                cards[i].kanji.color = q.tint;
                cards[i].jp.text = q.jp;
                cards[i].jp.color = q.tint;
                cards[i].name.text = q.name;
                cards[i].good.text = q.good;
                cards[i].bad.text = "НО: " + q.bad;
            }
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.8f, 1.3f);
        }

        /// True = the choice is made and shown.
        public bool Browse()
        {
            if (taken) return Clock.Now > takenAt + 0.55f;
            if (Clock.Now < openAt + 0.45f) return false;
            int n = hand.Count;
            if (Controls.Auto)
            {
                if (Clock.Now > openAt + 1) Take(Random.Range(0, n));
                return false;
            }
            var s = Controls.Step;
            if (s.x != 0) pick = (pick + s.x + n) % n;
            bool over = false;
            for (int i = 0; i < n; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].area, Controls.Pointer, null))
                {
                    over = true;
                    if (Controls.PointerMoved || Controls.Click) pick = i;
                }
            int key = Controls.Digit;
            if (key >= 0 && key < n)
                Take(key);
            else if (Controls.Reload)
                Take(Random.Range(0, n));
            else if (Controls.Fit || Controls.Enter || Controls.Click && over) Take(pick);
            return false;
        }

        void Take(int i)
        {
            pick = i;
            taken = true;
            takenAt = Clock.Now;
            Perks.Add(hand[i]);
            Sfx.Play(Sfx.Fit, Player.I.transform.position, 1, 0.9f);
            Sfx.Play(Sfx.Ting, Player.I.transform.position, 0.8f, 0.9f);
        }

        public void Show(bool on)
        {
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            float now = Clock.Now;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = cards[i];
                // Dealt from below, one after another, each turning over on the way.
                float u = Mathf.Clamp01((now - openAt - i * 0.09f) / 0.26f), k = 1 - Mathf.Pow(1 - u, 3), t = taken ? now - takenAt : 0;
                bool sel = i == pick;
                float y = Mathf.Lerp(-900, sel ? 12 : 0, k) + (taken && !sel ? -2400 * t * t * 3 : 0);
                c.glow.rectTransform.anchoredPosition = new Vector2((i - (hand.Count - 1) * 0.5f) * 470 * (taken && sel
                    ? 1 - Mathf.Clamp01(t * 3) : 1), y);
                float wide = Mathf.Abs(Mathf.Cos((1 - k) * Mathf.PI));
                float big = (sel ? 1.045f : 0.97f) * (taken && sel ? 1 + 0.18f * Mathf.Sin(Mathf.Clamp01(t * 4) * Mathf.PI) : 1);
                c.glow.rectTransform.localScale = new Vector3(Mathf.Max(0.03f, wide) * big, big, 1);
                c.glow.rectTransform.localRotation = Quaternion.Euler(0, 0,
                    (i - 1) * -2.2f * (1 - (taken && sel ? Mathf.Clamp01(t * 3) : 0)));
                c.edge.color = sel ? hand[i].tint : new Color(0.45f, 0.42f, 0.50f);
                var g = hand[i].tint;
                g.a = sel ? 0.30f + 0.15f * Mathf.Sin(now * 7) : 0;
                c.glow.color = g;
            }
        }
    }
}
