using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// What else is on her: rice grenades, the cards she took, and the one key that would do something here and now.
    public class Belt
    {
        readonly Text rice, cards, ask;
        int shown = -1;
        float flash = -9;
        int total;

        public Belt(Hud h, RectTransform root)
        {
            rice = h.Txt(root, 22, new Vector2(1, 0), new Vector2(-46, 206), TextAnchor.LowerRight);
            cards = h.Txt(root, 30, new Vector2(0, 1), new Vector2(34, -330), TextAnchor.UpperLeft);
            cards.supportRichText = true;
            ask = h.Txt(root, 27, new Vector2(0.5f, 0), new Vector2(0, 268), TextAnchor.LowerCenter);
        }

        public void Show(bool on)
        {
            var p = Player.I;
            var t = p.Toss;
            on &= !Stunt.Now;
            if (t.Total != total)
            {
                flash = Clock.Now;
                total = t.Total;
            }
            var r = Rice.All[t.Kind];
            rice.text = !on || t.Total == 0 ? "" : $"G   {r.jp}  x{t.Rice_[t.Kind]}"
                + (t.Total > t.Rice_[t.Kind] ? $"   (+{t.Total - t.Rice_[t.Kind]})" : "");
            rice.color = r.tint;
            rice.rectTransform.localScale = Vector3.one * (1 + 0.3f * Mathf.Clamp01(1 - (Clock.Now - flash) * 4));
            if (cards.enabled != on) cards.enabled = on;
            int n = 0;
            foreach (var q in Perks.Active) n += q.kanji.GetHashCode() / 7;
            if (n != shown)
            {
                shown = n;
                var s = new StringBuilder();
                int k = 0;
                foreach (var q in Perks.Active)
                {
                    if (k > 0 && k % 6 == 0) s.Append('\n');
                    s.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(q.tint)).Append('>').Append(q.kanji).Append("</color> ");
                    k++;
                }
                cards.text = s.ToString();
            }
            string what = "";
            if (on && Game.Playing && !p.Dead)
            {
                var h = Handle.Best;
                var v = p.Finish.Victim();
                if (Cart.Ridden)
                    what = "E   LET GO     SPACE   JUMP OFF";
                else if (t.Aiming)
                    what = t.Held ? "T   THROW" : $"{r.jp}   {r.tip}     WHEEL   other";
                else if (v)
                    what = v.Big ? "V   FINISH THE BOSS" : "V   FINISH";
                else if (h)
                    what = "E   " + h.label();
                else if (t.Handy) what = t.Handy.GetComponent<Gib>() ? "T   PICK UP (IT IS A PIECE OF SOMEBODY)" : "T   PICK UP";
            }
            ask.text = what;
        }
    }
}
