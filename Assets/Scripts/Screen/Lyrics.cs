using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// The karaoke line under the boss bar: sung syllables turn gold, and over the dangerous ones hangs a sign.
    public class Lyrics
    {
        static Lyrics me;
        readonly Text line, signs;
        readonly RectTransform root;
        string[] words = { };
        string moves = "";
        int step = -1;
        float at = -99;

        public Lyrics(Hud h, RectTransform root)
        {
            me = this;
            this.root = root;
            line = h.Txt(root, 38, new Vector2(0.5f, 1), new Vector2(0, -176), TextAnchor.UpperCenter);
            signs = h.Txt(root, 24, new Vector2(0.5f, 1), new Vector2(0, -148), TextAnchor.UpperCenter);
            line.supportRichText = signs.supportRichText = true;
        }

        public static void Sing(string text, string moves, int step)
        {
            if (me == null) return;
            me.words = text.Split(' ');
            me.moves = moves;
            me.step = step;
            me.at = Clock.Now;
            me.Write();
        }

        public static void Off()
        {
            if (me != null) me.at = -99;
        }

        static (string sign, string tint) Of(char c) => c switch
        {
            'r' => ("JUMP", "FFC24A"),
            'b' => ("SIDE", "FF5FB4"),
            'l' => ("", ""),
            'x' => ("STEP", "5FE0FF"),
            _ => ("", "")
        };

        void Write()
        {
            var s = new StringBuilder();
            for (int i = 0; i < words.Length; i++)
            {
                var (sign, tint) = Of(i < moves.Length ? moves[i] : '.');
                string col = i < step ? "FFD75E" : i == step ? "FFFFFF" : sign != "" ? tint : "B9B3C9";
                if (i == step) s.Append("<size=50>");
                s.Append("<color=#").Append(col).Append('>').Append(words[i]).Append("</color>");
                if (i == step) s.Append("</size>");
                s.Append(i < words.Length - 1 ? "  " : "");
            }
            line.text = s.ToString();
            string next = "";
            for (int i = step; i < Mathf.Min(step + 3, moves.Length); i++)
            {
                var (sign, tint) = Of(moves[i]);
                if (sign == "") continue;
                next = i == step ? $"<size=34><color=#{tint}>{sign}!</color></size>" : $"<color=#{tint}>{sign} in {i - step}</color>";
                break;
            }
            signs.text = next;
        }

        public void Show(bool on)
        {
            on &= Clock.Now < at + 2.6f && !Stunt.Now;
            if (line.enabled == on) return;
            line.enabled = signs.enabled = on;
        }
    }
}
