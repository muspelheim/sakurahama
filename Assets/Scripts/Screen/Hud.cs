using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// Radar and wave top-left, health bottom centre, weapon and rounds bottom right, manga shouts over the hits.
    /// Starts before the game does: the first wave already wants to show its title.
    [DefaultExecutionOrder(-50)] public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }
        public string heroine = "MIO";
        public Texture2D blood;
        Font font;
        Sprite disc, ring;
        RectTransform root;
        internal Sprite Diamond { get; private set; }
        public Garage Cards { get; private set; }
        public Kiosk Kiosk { get; private set; }
        public Draft Draft { get; private set; }
        Belt belt;
        Lyrics lyrics;
        public Manga Show { get; private set; }
        /// The button with the other map on the title screen.
        public bool MapClicked { get; private set; }
        public int Chain => chain;
        Text task, taskHint;
        Image taskBack, taskBar;
        RectTransform taskMark;
        Text duty;
        Image dutyBack, dutyBar;
        RectTransform dutyMark;
        Text yen, next, soda, bossName, rageText, slow_, mapText;
        Image rageBack, rageBar, bossBack, bossBar, bossLag, tintSlow, mapBack;
        RectTransform sodaMark;
        int shownYen;
        float yenAt = -9, lag = 1;

        /// Clear in the middle, solid at the rim: a hit must not hide the zombie that gave it.
        static Sprite Edge()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
            {
                float x = (i % n + 0.5f) / n * 2 - 1, y = (i / n + 0.5f) / n * 2 - 1;
                px[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(0.5f, 1.3f, Mathf.Sqrt(x * x + y * y)))));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2);
        }

        /// Manga speed lines: thin wedges pointing at the middle.
        static Sprite Rays()
        {
            const int w = 512, h = 288;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            var len = new float[150];
            var g = new System.Random(3);
            for (int i = 0; i < len.Length; i++) len[i] = 0.52f + 0.5f * (float)g.NextDouble();
            for (int i = 0; i < px.Length; i++)
            {
                float x = (i % w + 0.5f) / w * 2 - 1, y = (i / w + 0.5f) / h * 2 - 1, r = Mathf.Sqrt(x * x + y * y),
                    a = Mathf.Repeat(Mathf.Atan2(y, x) / (2 * Mathf.PI), 1) * len.Length;
                int k = (int)a % len.Length;
                float f = Mathf.Abs(a - Mathf.Floor(a) - 0.5f) * 2, thick = Mathf.Clamp01((r - len[k]) / 0.8f);
                px[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((thick - f) * 5)));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), Vector2.one / 2);
        }

        Text wave, left, name_, hp, ammo, armed, threat, big, small, kitText, exitText, toast, streak, song, credits;
        Image hpBar, hurt, shade, hit, lines;
        readonly Image[] cross = new Image[4], slots = new Image[2];
        readonly RawImage[] slotIcons = new RawImage[2];
        readonly int[] slotKind = { -1, -1 };
        Image[] pips;
        readonly Text[] slotKeys = new Text[2];
        readonly List<Image> rounds = new List<Image>();
        Image dot, back;
        RectTransform radar, kitMark, exitMark;
        readonly List<Image> blips = new List<Image>();
        static readonly Color Mint = new Color(0.55f, 0.95f, 0.85f), Red = new Color(1, 0.36f, 0.33f),
            White = new Color(1, 1, 1, 0.94f), Pink = new Color(1, 0.62f, 0.76f);
        int shownWave, chain;
        float waveAt, toastAt = -9, chainAt = -9, shoutAt = -9, linesAt = -9;

        class Word { public Text t; public Vector3 at; public float born = -9, size, tilt; }

        readonly Word[] words = new Word[7];
        int nextWord;

        class Drip { public RawImage i; public float born = -9; }

        readonly Drip[] drips = new Drip[6];
        int nextDrip;

        void Awake() => I = this;

        void Start()
        {
            font = Resources.Load<Font>("MPLUSRounded1c-ExtraBold");
            disc = Shape(d => Mathf.Clamp01((0.97f - d.magnitude) * 40));
            ring = Shape(d => Mathf.Clamp01((0.97f - d.magnitude) * 40) * Mathf.Clamp01((d.magnitude - 0.91f) * 40));
            Diamond = Shape(d => Mathf.Clamp01((0.95f - Mathf.Abs(d.x) - Mathf.Abs(d.y)) * 30));
            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = gameObject.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            root = (RectTransform)transform;

            hurt = Img(root, null, new Color(0.7f, 0.02f, 0.05f, 0), Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(hurt);
            hurt.sprite = Edge();
            tintSlow = Img(root, null, Color.clear, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(tintSlow);
            lines = Img(root, Rays(), Color.clear, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(lines);
            for (int i = 0; i < drips.Length; i++)
            {
                var r = new GameObject("Lens blood").AddComponent<RawImage>();
                r.transform.SetParent(root, false);
                r.texture = blood;
                r.raycastTarget = false;
                r.color = Color.clear;
                drips[i] = new Drip { i = r };
            }
            Vector2 tl = new Vector2(0, 1), bc = new Vector2(0.5f, 0), br = new Vector2(1, 0), bl = Vector2.zero,
                mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < words.Length; i++)
            {
                var t = Txt(root, 60, bl, Vector2.zero, TextAnchor.MiddleCenter);
                t.text = "";
                var o = t.GetComponent<Outline>();
                o.effectColor = new Color(0.10f, 0.01f, 0.04f, 0.95f);
                o.effectDistance = new Vector2(4, 4);
                words[i] = new Word { t = t };
            }

            radar = Img(root, disc, new Color(0.02f, 0.05f, 0.08f, 0.8f), tl, new Vector2(108, -108), new Vector2(156, 156)).rectTransform;
            Img(radar, ring, new Color(1, 1, 1, 0.35f), mid, Vector2.zero, new Vector2(156, 156));
            Img(radar, Diamond, White, mid, Vector2.zero, new Vector2(11, 14));
            wave = Txt(root, 27, tl, new Vector2(34, -204), TextAnchor.UpperLeft);
            left = Txt(root, 20, tl, new Vector2(34, -240), TextAnchor.UpperLeft);
            pips = new Image[Game.I.waveSizes.Length];
            for (int i = 0; i < pips.Length; i++)
                pips[i] = Img(root, null, White, tl, new Vector2(48 + i * 36, -274), new Vector2(29, 3));

            name_ = Txt(root, 20, bc, new Vector2(-150, 66), TextAnchor.LowerLeft);
            name_.text = heroine;
            hp = Txt(root, 20, bc, new Vector2(150, 66), TextAnchor.LowerRight);
            back = Img(root, null, new Color(0, 0.04f, 0.08f, 0.5f), bc, new Vector2(0, 54), new Vector2(304, 10));
            hpBar = Img(root, null, Mint, bc, new Vector2(-150, 54), new Vector2(300, 6));
            hpBar.rectTransform.pivot = new Vector2(0, 0.5f);
            ammo = Txt(root, 40, br, new Vector2(-46, 122), TextAnchor.LowerRight);
            armed = Txt(root, 20, br, new Vector2(-46, 174), TextAnchor.LowerRight);
            armed.color = Pink;
            for (int i = 0; i < 2; i++)
            {
                slots[i] = Img(root, null, White, br, new Vector2(-46 - 64 - (1 - i) * 136, 52), new Vector2(128, 58));
                slotIcons[i] = Bench.Icon(slots[i].transform, i, new Vector2(6, 0), new Vector2(118, 44));
                slotKeys[i] = Txt(slots[i].transform, 17, tl, new Vector2(6, -3), TextAnchor.UpperLeft);
                slotKeys[i].text = (i + 1).ToString();
            }

            for (int i = 0; i < 4; i++)
                cross[i] = Img(root, null, White, mid, Vector2.zero, i < 2 ? new Vector2(11, 2.5f) : new Vector2(2.5f, 11));
            dot = Img(root, disc, White, mid, Vector2.zero, new Vector2(4, 4));
            hit = Img(root, null, Color.clear, mid, Vector2.zero, new Vector2(26, 3));
            Img(hit.transform, null, Color.white, mid, Vector2.zero, new Vector2(3, 26));
            hit.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            threat = Txt(root, 24, mid, new Vector2(0, -150), TextAnchor.MiddleCenter);
            toast = Txt(root, 25, bc, new Vector2(0, 150), TextAnchor.LowerCenter);
            streak = Txt(root, 46, new Vector2(1, 0.5f), new Vector2(-70, 60), TextAnchor.MiddleRight);
            kitMark = Mark(out kitText, "MED KIT");
            exitMark = Mark(out exitText, "EXIT");
            shade = Img(root, null, Color.clear, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(shade);
            big = Txt(root, 92, mid, new Vector2(0, 90), TextAnchor.MiddleCenter);
            small = Txt(root, 27, mid, new Vector2(0, -40), TextAnchor.UpperCenter);
            small.lineSpacing = 1.25f;
            song = Txt(root, 18, bl, new Vector2(34, 34), TextAnchor.LowerLeft);
            credits = Txt(root, 15, bc, new Vector2(0, 16), TextAnchor.LowerCenter);
            credits.color = new Color(1, 1, 1, 0.6f);
            rageBack = Img(root, null, new Color(0.12f, 0, 0.04f, 0.6f), bc, new Vector2(0, 40), new Vector2(304, 10));
            rageBar = Img(root, null, Pink, bc, new Vector2(-150, 40), new Vector2(0, 6));
            rageBar.rectTransform.pivot = new Vector2(0, 0.5f);
            rageText = Txt(root, 24, bc, new Vector2(0, 104), TextAnchor.LowerCenter);
            yen = Txt(root, 25, tl, new Vector2(34, -290), TextAnchor.UpperLeft);
            yen.color = new Color(1, 0.92f, 0.45f);
            next = Txt(root, 25, tc, new Vector2(0, -92), TextAnchor.UpperCenter);
            sodaMark = Mark(out soda, "SODA");
            task = Txt(root, 27, tc, new Vector2(0, -30), TextAnchor.UpperCenter);
            task.color = new Color(1, 0.93f, 0.55f);
            taskBack = Img(root, null, new Color(0.05f, 0, 0.02f, 0.6f), tc, new Vector2(0, -72), new Vector2(424, 12));
            taskBar = Img(root, null, new Color(1, 0.80f, 0.30f), tc, new Vector2(-210, -72), new Vector2(0, 7));
            taskBar.rectTransform.pivot = new Vector2(0, 0.5f);
            taskMark = Mark(out taskHint, "");
            duty = Txt(root, 27, tc, new Vector2(0, -92), TextAnchor.UpperCenter);
            duty.color = new Color(0.66f, 1, 0.86f);
            dutyBack = Img(root, null, new Color(0.05f, 0, 0.02f, 0.6f), tc, new Vector2(0, -134), new Vector2(424, 12));
            dutyBar = Img(root, null, Mint, tc, new Vector2(-210, -134), new Vector2(0, 7));
            dutyBar.rectTransform.pivot = new Vector2(0, 0.5f);
            dutyMark = Mark(out _, "");
            dutyMark.sizeDelta = new Vector2(24, 24);
            bossName = Txt(root, 25, tc, new Vector2(0, -74), TextAnchor.UpperCenter);
            bossBack = Img(root, null, new Color(0.05f, 0, 0.02f, 0.7f), tc, new Vector2(0, -122), new Vector2(908, 20));
            bossLag = Img(root, null, new Color(1, 0.86f, 0.5f), tc, new Vector2(-450, -122), new Vector2(900, 12));
            bossBar = Img(root, null, new Color(0.95f, 0.16f, 0.18f), tc, new Vector2(-450, -122), new Vector2(900, 12));
            bossLag.rectTransform.pivot = bossBar.rectTransform.pivot = new Vector2(0, 0.5f);
            mapBack = Img(root, null, new Color(0.24f, 0.13f, 0.22f, 0.92f), mid, new Vector2(0, 292), new Vector2(980, 60));
            mapText = Txt(mapBack.transform, 25, mid, Vector2.zero, TextAnchor.MiddleCenter);
            Show = new Manga(this, root);
            Kiosk = new Kiosk(this, root);
            shade.transform.SetSiblingIndex(Show.Root.GetSiblingIndex());
            big.transform.SetAsLastSibling();
            small.transform.SetAsLastSibling();
            mapBack.transform.SetAsLastSibling();
            Cards = new Garage(this, root);
            Draft = new Draft(this, root);
            belt = new Belt(this, root);
            lyrics = new Lyrics(this, root);
        }

        static readonly Vector2 tc = new Vector2(0.5f, 1);

        /// Purse, rage, the break between waves and the manager's patience.
        void Extras(Game g, Player p, bool field, bool title, float real)
        {
            if (g.Yen != shownYen)
            {
                if (g.Yen > shownYen) yenAt = Clock.Now;
                shownYen = g.Yen;
            }
            yen.text = field ? $"\u00a5 {g.Yen}" : "";
            yen.rectTransform.localScale = Vector3.one * (1 + 0.25f * Mathf.Clamp01(1 - (Clock.Now - yenAt) * 5));
            var f = p.Fury;
            float beat = 0.5f + 0.5f * Mathf.Sin(Clock.Now * 11);
            rageBack.enabled = rageBar.enabled = field;
            rageBar.rectTransform.sizeDelta = new Vector2(300 * f.Value, f.Full ? 6 + 5 * beat : 6);
            rageBar.color = f.Full ? Color.Lerp(new Color(1, 0.25f, 0.35f), new Color(1, 0.95f, 0.5f), beat) : new Color(1, 0.45f, 0.62f);
            bool ready = field && f.Full && !Stunt.Now;
            rageText.text = ready ? "X   \u5965\u7fa9" : "";
            rageText.color = Color.Lerp(new Color(1, 0.55f, 0.65f), new Color(1, 0.97f, 0.6f), beat);
            rageText.rectTransform.localScale = Vector3.one * (1 + 0.10f * beat + 0.8f * Mathf.Clamp01(1 - (Clock.Now - f.FullAt) * 4));
            if (!Stunt.Now) p.Glow.Burn = f.Full && !title ? 0.30f + 0.12f * beat : 0;
            bool rest = g.Resting && field;
            next.text = rest ? $"NEXT WAVE IN {Mathf.CeilToInt(g.Break)}      N   start now" : "";
            var near = field ? g.Near : null;
            var v = near ? near : g.Closest;
            if (v)
            {
                soda.text = near ? rest ? "E   SODA" : "SOLD OUT?" : "SODA";
                Follow(sodaMark, rest, v.transform.position + Vector3.up * 1.45f, p.rig.cam);
            }
            var tr = Trouble.I;
            bool what = field && tr && tr.Line != "" && !Show.Busy;
            task.text = what ? tr.Line : "";
            bool bar = what && tr.Share >= 0;
            if (taskBack.enabled != bar) taskBack.enabled = taskBar.enabled = bar;
            if (bar) taskBar.rectTransform.sizeDelta = new Vector2(420 * Mathf.Clamp01(tr.Share), 7);
            Follow(taskMark, what && tr.Where.HasValue, what && tr.Where.HasValue ? tr.Where.Value : Vector3.zero, p.rig.cam);
            // The errand, or the way that was chosen: under the event if there is one, in its place if there is none.
            string note = field && !Show.Busy ? g.Notice : title ? Save.I.Line + (Save.I.Bonus != "" ? "\n" + Save.I.Bonus : "") : "";
            if (duty.fontSize != (title ? 21 : 27)) duty.fontSize = title ? 21 : 27;
            float y0 = what ? -92 : -30;
            bool gauge = note != "" && !title && g.NoticeShare >= 0;
            Top = (what ? 80 : 0) + (note == "" ? 0 : gauge ? 84 : 66);
            duty.text = note;
            duty.rectTransform.anchoredPosition = new Vector2(0, y0);
            if (dutyBack.enabled != gauge) dutyBack.enabled = dutyBar.enabled = gauge;
            if (gauge)
            {
                dutyBack.rectTransform.anchoredPosition = new Vector2(0, y0 - 42);
                dutyBar.rectTransform.anchoredPosition = new Vector2(-210, y0 - 42);
                dutyBar.rectTransform.sizeDelta = new Vector2(420 * Mathf.Clamp01(g.NoticeShare), 7);
                dutyBar.color = g.NoticeShare < 0.35f ? Red : Mint;
            }
            var beacon = field ? g.Beacon : null;
            Follow(dutyMark, field && note != "" && beacon.HasValue, beacon ?? Vector3.zero, p.rig.cam, true);
            var b = g.Boss;
            bool on = field && b && b.Alive && b.Awake_ && !Show.Busy;
            if (bossBack.enabled != on)
            {
                bossBack.enabled = bossBar.enabled = bossLag.enabled = on;
            }
            if (on) Top = Mathf.Max(Top, 134);
            bossName.text = on ? Role.Of(b.Lord).jp + "    " + Role.Of(b.Lord).name : "";
            if (on)
            {
                float h = Mathf.Clamp01(b.Hp / b.MaxHp);
                lag = h > lag ? h : Mathf.MoveTowards(lag, h, Clock.Delta * 0.25f);
                bossBar.rectTransform.sizeDelta = new Vector2(900 * h, 12);
                bossLag.rectTransform.sizeDelta = new Vector2(900 * lag, 12);
            }
            else lag = 1;
            if (g.Boss && field && !g.Boss.Awake_)
            {
                exitText.text = "BOSS";
                Follow(exitMark, true, g.Boss.Core + Vector3.up * 2, p.rig.cam);
            }
            else exitText.text = "EXIT";
            tintSlow.color = new Color(0.25f, 0.55f, 1, field && !Stunt.Now ? 0.13f * g.Slowness : 0);
            bool mapOn = title || g.State == Game.Phase.Won || g.State == Game.Phase.Lost;
            if (mapBack.gameObject.activeSelf != mapOn) mapBack.gameObject.SetActive(mapOn);
            MapClicked = false;
            if (mapOn)
            {
                string best = Game.BestWave > 0 ? $"      BEST: WAVE {Game.BestWave}, {Game.BestKills} KILLS" : "";
                mapText.text = title ? g.festival ? $"\u591c\u796d\u308a  NIGHT FESTIVAL, ENDLESS{best}        N  >  DAY"
                    : $"\u5546\u5e97\u8857  SHOPPING STREET, 5 WAVES        N  >  NIGHT FESTIVAL{best}" : g.festival
                    ? "N  >  SHOPPING STREET BY DAY" : "N  >  NIGHT FESTIVAL, ENDLESS";
                mapBack.rectTransform.anchoredPosition = new Vector2(0, title ? 292 : -300);
                mapBack.rectTransform.sizeDelta = new Vector2(Mathf.Max(760, mapText.preferredWidth + 60), 56);
                bool over = RectTransformUtility.RectangleContainsScreenPoint(mapBack.rectTransform, Controls.Pointer, null);
                mapBack.color = over ? new Color(0.62f, 0.22f, 0.42f, 0.95f) : new Color(0.24f, 0.13f, 0.22f, 0.92f);
                MapClicked = over && Controls.Click && title;
            }
        }

        internal static Sprite Shape(System.Func<Vector2, float> f)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var p = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    p[y * n + x] = new Color(1, 1, 1, f(new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1)));
            t.SetPixels(p);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// A black bar across the picture, as in the cinema.
        internal Image Bar(bool top)
        {
            var i = Img(transform, null, new Color(0, 0, 0, 0.94f), new Vector2(0.5f, top ? 1 : 0), Vector2.zero, new Vector2(0, 170));
            var r = i.rectTransform;
            r.anchorMin = new Vector2(0, top ? 1 : 0);
            r.anchorMax = new Vector2(1, top ? 1 : 0);
            i.transform.SetAsFirstSibling();
            return i;
        }

        internal Image Img(Transform p, Sprite s, Color c, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var i = new GameObject("Image").AddComponent<Image>();
            i.transform.SetParent(p, false);
            i.sprite = s;
            i.color = c;
            i.raycastTarget = false;
            var r = i.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return i;
        }

        static void Stretch(Image i)
        {
            var r = i.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        internal Text Txt(Transform p, int size, Vector2 anchor, Vector2 pos, TextAnchor a)
        {
            var t = new GameObject("Text").AddComponent<Text>();
            t.transform.SetParent(p, false);
            t.font = font;
            t.fontSize = size;
            t.color = White;
            t.alignment = a;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(((int)a % 3) * 0.5f, 1 - ((int)a / 3) * 0.5f);
            r.sizeDelta = new Vector2(20, 20);
            r.anchoredPosition = pos;
            var o = t.gameObject.AddComponent<Shadow>();
            o.effectColor = new Color(0, 0.05f, 0.1f, 0.6f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            var l = t.gameObject.AddComponent<Outline>();
            l.effectColor = new Color(0, 0.05f, 0.12f, 0.42f);
            l.effectDistance = new Vector2(1.4f, 1.4f);
            return t;
        }

        RectTransform Mark(out Text t, string s)
        {
            var i = Img(root, Diamond, Mint, Vector2.zero, Vector2.zero, new Vector2(16, 16));
            t = Txt(i.transform, 18, new Vector2(0.5f, 0.5f), new Vector2(0, -20), TextAnchor.MiddleCenter);
            t.text = s;
            return i.rectTransform;
        }

        public void Toast(string s)
        {
            toast.text = s;
            toastAt = Time.unscaledTime;
        }

        /// A manga sound word over the spot; not more than a few a second.
        public void Shout(string s, Vector3 at, float size)
        {
            if (Time.time < shoutAt + 0.16f) return;
            shoutAt = Time.time;
            var w = words[nextWord];
            nextWord = (nextWord + 1) % words.Length;
            w.t.text = s;
            w.at = at;
            w.born = Time.time;
            w.size = size;
            w.tilt = Random.Range(-16f, 16f);
            w.t.color = Random.value < 0.4f ? new Color(1, 0.93f, 0.36f) : Random.value < 0.5f ? White : new Color(1, 0.35f, 0.38f);
        }

        public void Kill()
        {
            chain = Time.time < chainAt + 3.2f ? chain + 1 : 1;
            chainAt = Time.time;
            if (chain == 4 || chain == 8) Lines();
        }

        public void Lines() => linesAt = Time.time;

        /// Blood on the lens, only near the edges so that the fight stays visible.
        public void Lens(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var d = drips[nextDrip];
                nextDrip = (nextDrip + 1) % drips.Length;
                d.born = Time.time;
                float a = Random.value * 6.283f;
                var r = d.i.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f + 0.46f * Mathf.Cos(a), 0.5f + 0.44f * Mathf.Sin(a));
                r.anchoredPosition = Vector2.zero;
                r.sizeDelta = Vector2.one * Random.Range(150f, 330f);
                r.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
                d.i.uvRect = new Rect(Random.Range(0, 2) * 0.5f, Random.Range(0, 2) * 0.5f, 0.5f, 0.5f);
            }
        }

        void Rounds(Weapon g, bool show)
        {
            int cap = show && !g.Blade ? g.Capacity : 0;
            float w = Mathf.Min(17, 250f / Mathf.Max(1, cap));
            while (rounds.Count < cap) rounds.Add(Img(root, null, White, new Vector2(1, 0), Vector2.zero, Vector2.zero));
            for (int i = 0; i < rounds.Count; i++)
            {
                if (rounds[i].enabled != i < cap) rounds[i].enabled = i < cap;
                if (i >= cap) continue;
                rounds[i].rectTransform.anchoredPosition = new Vector2(-46 - w * (i + 0.5f), 106);
                rounds[i].rectTransform.sizeDelta = new Vector2(w * 0.66f, 13);
                rounds[i].color = i < g.Ammo ? new Color(1, 0.55f, 0.2f) : new Color(1, 1, 1, 0.22f);
            }
        }

        void LateUpdate()
        {
            var g = Game.I;
            var p = Player.I;
            if (!g || !p || Cards == null) return;
            float now = Time.time, real = Time.unscaledTime;
            var rig = p.rig;
            var gun = p.gun;
            bool title = g.State == Game.Phase.Title, bag = g.State == Game.Phase.Bag, shop = g.State == Game.Phase.Shop,
                field = !title && !bag && !shop && g.State != Game.Phase.Cards;
            wave.text = g.Wave > 0 ? g.festival ? $"NIGHT {g.Wave}" : $"WAVE {g.Wave} / {g.waveSizes.Length}" : "";
            left.text = title ? "" : g.ExitOpen ? "GO TO THE SHRINE" : g.Left == 0 ? "NEXT WAVE SOON" : g.Boss && !g.Boss.Awake_
                && g.Left < 4 ? "THE MANAGER WAITS AT THE SHRINE" : g.Job != null ? g.Job.Name : $"{g.Left} LEFT";
            Extras(g, p, field && g.State != Game.Phase.Won && g.State != Game.Phase.Lost, title, real);
            for (int i = 0; i < pips.Length; i++)
                pips[i].color = g.festival ? Color.clear : i < g.Wave ? Mint : new Color(1, 1, 1, 0.3f);
            float h = p.Hp / p.maxHp;
            hpBar.rectTransform.sizeDelta = new Vector2(300 * h, 6);
            hpBar.color = h < 0.35f ? Red : Mint;
            hp.text = Mathf.CeilToInt(p.Hp).ToString();
            armed.text = title ? "" : $"{gun.S.name}  {gun.S.jp}";
            ammo.text = title ? "" : gun.Blade ? "\u221e" : gun.Reloading ? "RELOAD" : $"{gun.Ammo} / {gun.Capacity}";
            ammo.color = !gun.Blade && gun.Ammo <= gun.Capacity / 6 ? Red : White;
            Rounds(gun, field);
            float swap = Mathf.Clamp01(1 - (real - p.ChangedAt) * 3.5f);
            for (int i = 0; i < 2; i++)
            {
                var own = p.Carried(i);
                bool mine = own == p.Held;
                if (slotKind[i] != (int)own.kind)
                {
                    slotKind[i] = (int)own.kind;
                    slotIcons[i].texture = Resources.Load<Texture2D>("Weapon " + slotKind[i]);
                }
                if (slots[i].gameObject.activeSelf != field) slots[i].gameObject.SetActive(field);
                slots[i].color = mine ? new Color(0.95f, 0.45f, 0.64f, 0.92f) : new Color(0.02f, 0.06f, 0.1f, 0.55f);
                slots[i].rectTransform.localScale = Vector3.one * (mine ? 1.08f + 0.22f * swap : 1);
            }
            if (radar.gameObject.activeSelf != field)
            {
                radar.gameObject.SetActive(field);
                foreach (var q in pips) q.enabled = field;
                foreach (var q in cross) q.enabled = field;
                dot.enabled = back.enabled = hpBar.enabled = field;
            }
            if (!field)
            {
                wave.text = left.text = hp.text = armed.text = ammo.text = "";
            }
            name_.text = field ? heroine : "";

            float gap = (gun.Blade ? 20 : p.Aiming ? 9 : 17)
                + Mathf.Clamp01(1 - (now - gun.LastShot) * 3) * (gun.kind == WeaponKind.Shotgun ? 22 : 9) + p.Velocity.magnitude * 1.2f;
            cross[0].rectTransform.anchoredPosition = Vector2.left * gap;
            cross[1].rectTransform.anchoredPosition = Vector2.right * gap;
            cross[2].rectTransform.anchoredPosition = Vector2.up * gap;
            cross[3].rectTransform.anchoredPosition = Vector2.down * gap;
            float hm = Mathf.Clamp01(1 - (now - gun.LastHit) * 5);
            var hc = gun.LastHitKill ? Red : Color.white;
            hc.a = hm;
            hit.color = hc;
            hit.transform.GetChild(0).GetComponent<Image>().color = hc;
            hurt.color = new Color(0.7f, 0.02f, 0.05f, Mathf.Clamp01(1 - (now - p.LastHurt) * 1.8f) * 0.6f
                + (h < 0.35f ? 0.30f + 0.10f * Mathf.Sin(now * 5) : 0));
            lines.color = new Color(1, 1, 1, Mathf.Clamp01(1 - (now - linesAt) * 3.2f) * 0.55f);

            var z = g.Threat(rig.yaw, out float a, out float d);
            if (z && Game.Playing)
            {
                float m = Mathf.Abs(a);
                threat.text = $"{(m > 155 ? "BEHIND" : (m > 95 ? "BACK " : "") + (a > 0 ? "RIGHT" : "LEFT"))}   {Mathf.Max(1, Mathf.RoundToInt(d))} M   /   F";
                threat.color = d < 4.5f ? Red : White;
            }
            else threat.text = "";

            float ta = Mathf.Clamp01(Mathf.Min((real - toastAt) * 8, (toastAt + 3.4f - real) * 2.5f));
            toast.color = new Color(1, 0.95f, 0.75f, field && !Stunt.Now ? ta : 0);
            if (ta <= 0 && g.Loose > 0 && Game.Playing && !Stunt.Now)
            {
                toast.text = $"{g.Loose} LOOSE PART{(g.Loose > 1 ? "S" : "")}     TAB  weapons";
                toast.color = new Color(1, 0.95f, 0.75f, 0.55f + 0.25f * Mathf.Sin(real * 3));
            }
            float ca = Mathf.Clamp01((chainAt + 3.2f - now) * 2);
            streak.text = chain > 1 && ca > 0 && field ? $"{chain} \u9023\u6483\uff01" : "";
            streak.color = new Color(1, 0.90f - 0.08f * Mathf.Min(chain, 7), 0.35f, ca);
            streak.rectTransform.localScale = Vector3.one * (1 + 0.45f * Mathf.Clamp01(1 - (now - chainAt) * 6));
            streak.rectTransform.localRotation = Quaternion.Euler(0, 0, 5);

            foreach (var w in words)
            {
                float t = now - w.born;
                bool on = t < 0.85f && field;
                Vector3 v = rig.cam.WorldToViewportPoint(w.at + Vector3.up * t * 0.35f);
                on &= v.z > 0.3f;
                if (w.t.enabled != on) w.t.enabled = on;
                if (!on) continue;
                float pop = t < 0.09f ? Mathf.Lerp(0.3f, 1.35f, t / 0.09f) : Mathf.Lerp(1.35f, 1, (t - 0.09f) * 9),
                    big = w.size * Mathf.Clamp(3.4f / v.z, 0.45f, 1.15f),
                    half = Mathf.Min(0.45f, (w.t.preferredWidth * big * 0.55f + 20) / Mathf.Max(1, root.rect.width));
                var r = w.t.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(Mathf.Clamp(v.x, half, 1 - half), Mathf.Clamp(v.y, 0.14f, 0.88f));
                r.anchoredPosition = Vector2.zero;
                r.localScale = Vector3.one * (pop * big);
                r.localRotation = Quaternion.Euler(0, 0, w.tilt);
                var c = w.t.color;
                c.a = Mathf.Clamp01((0.85f - t) * 5);
                w.t.color = c;
            }
            foreach (var q in drips)
            {
                float t = now - q.born;
                var c = new Color(0.42f, 0, 0.03f, Mathf.Clamp01((1.7f - t) * 1.4f) * 0.9f);
                if (t > 1.7f) c.a = 0;
                q.i.color = c;
            }

            int n = 0;
            foreach (var e in g.Alive)
            {
                Vector3 v = Quaternion.Euler(0, -rig.yaw, 0) * (e.Spot - p.transform.position);
                var q = new Vector2(v.x, v.z) * (70 / 28f);
                if (q.magnitude > 70) continue;
                if (n == blips.Count) blips.Add(Img(radar, disc, Red, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9)));
                blips[n].enabled = true;
                blips[n].color = e.Golden ? new Color(1, 0.88f, 0.3f) : e.Low ? new Color(1, 0.62f, 0.55f) : Red;
                blips[n++].rectTransform.anchoredPosition = q;
            }
            for (; n < blips.Count; n++) blips[n].enabled = false;
            Follow(kitMark, g.kit.gameObject.activeSelf && field, g.kit.transform.position + Vector3.up * 0.75f, rig.cam);
            if (!(g.Boss && !g.Boss.Awake_)) Follow(exitMark, g.ExitOpen && field, g.exit.position + Vector3.up * 1.7f, rig.cam);

            var mu = Music.I;
            if (mu && mu.Now != null)
            {
                song.text = $"\u266a  {mu.Now.title}  -  {mu.Now.author}";
                song.color = new Color(1, 1, 1, title ? 0 : Music.Off ? 0 : Mathf.Clamp01(5.5f - (real - mu.Changed)) * 0.85f);
                if (title && credits.text == "") credits.text = Thanks(mu);
            }
            credits.enabled = title;
            if (g.Wave != shownWave)
            {
                shownWave = g.Wave;
                waveAt = now;
            }
            float dark = 0;
            string b = "", s = "";
            Vector2 bp = new Vector2(0, 90), sp = new Vector2(0, -40);
            int ss = 27;
            switch (g.State)
            {
                case Game.Phase.Title:
                    dark = 0.42f;
                    b = "\u685c\u6d5c";
                    bp = new Vector2(0, 392);
                    sp = new Vector2(0, -252);
                    ss = 21;
                    s = "CHOOSE ONE HEAVY WEAPON AND CLICK        THE PISTOL ALWAYS COMES ALONG\n\nWASD  move     SHIFT  or  W W  run     SPACE  jump     CTRL  dodge     C  crouch, SHIFT + C  slide     LMB  shoot / slash     RMB  aim / guard     V  tanto, finisher\nG  rice grenade (hold, WHEEL  next kind)     T  grab and throw     E  ladder / wire / cart / part / soda     X  rage     1  2  WHEEL  weapon     R  reload\nTAB  weapons     F  turn to threat     N  next wave     M  music     ESC  pause";
                    break;
                case Game.Phase.Shop: break;
                case Game.Phase.Bag: dark = 0.80f; break;
                case Game.Phase.Paused: dark = 0.5f; b = "PAUSED"; s = "CLICK OR ESC TO CONTINUE\n\nM  music     ALT+F4  quit"; break;
                case Game.Phase.Won:
                    dark = 0.35f;
                    b = "\u5b8c";
                    s = $"\u041a\u043e\u043d\u0435\u0446 \u0441\u0435\u0437\u043e\u043d\u0430. \u041c\u0435\u043b\u043e\u043d\u043f\u0430\u043d \u0442\u0430\u043a \u0438 \u043d\u0435 \u043a\u0443\u043f\u0438\u043b\u0438.\n{g.Kills} zombies down     \u00a5 {g.Yen}\n\nCLICK TO PLAY AGAIN";
                    break;
                case Game.Phase.Lost:
                    dark = 0.55f;
                    b = g.Record ? "\u65b0\u8a18\u9332\uff01" : "\u7d9a\u304f\u2026";
                    s = $"{(g.Record ? "\u041d\u041e\u0412\u042b\u0419 \u0420\u0415\u041a\u041e\u0420\u0414!  \u0411\u0430\u0431\u0443\u0448\u043a\u0430 \u0433\u043e\u0440\u0434\u0438\u0442\u0441\u044f." : "\u041f\u0440\u043e\u0434\u043e\u043b\u0436\u0435\u043d\u0438\u0435 \u0441\u043b\u0435\u0434\u0443\u0435\u0442... \u0435\u0441\u043b\u0438 \u043d\u0430\u0436\u0430\u0442\u044c \u043a\u043d\u043e\u043f\u043a\u0443.")}\nWave {g.Wave}, {g.Kills} zombies down     \u00a5 {g.Yen}\n\nCLICK TO TRY AGAIN";
                    break;
                default: break;
            }
            shade.color = new Color(0.02f, 0.05f, 0.10f, dark);
            big.text = b;
            small.text = s;
            big.rectTransform.anchoredPosition = bp;
            small.rectTransform.anchoredPosition = sp;
            if (small.fontSize != ss) small.fontSize = ss;
            var bc = White;
            if (g.State == Game.Phase.Play) bc.a = Mathf.Clamp01(Mathf.Min((now - waveAt) * 4, (2 - now + waveAt) * 2));
            big.color = bc;
            Cards.Show(title || bag, title);
            Kiosk.Show(shop);
            Draft.Show(g.State == Game.Phase.Cards);
            lyrics.Show(field && g.Boss);
            belt.Show(field && g.State != Game.Phase.Won && g.State != Game.Phase.Lost);
            Show.Tick(field && g.State != Game.Phase.Won && g.State != Game.Phase.Lost);
        }

        static string Thanks(Music m)
        {
            var s = "MUSIC     " + m.title.title + " - " + m.title.author;
            int n = 1;
            foreach (var t in new List<Music.Track>(m.waves) { m.boss })
                if (t != null && !s.Contains(t.title)) s += (n++ % 2 == 0 ? "\n" : "     /     ") + t.title + " - " + t.author;
            return s;
        }

        /// How far down the lines at the top of the screen reach.
        public float Top { get; private set; }

        /// 'edge': stays at the border of the picture when the thing is out of it.
        void Follow(RectTransform r, bool on, Vector3 at, Camera cam, bool edge = false)
        {
            Vector3 v = cam.WorldToViewportPoint(at);
            if (edge && on)
            {
                if (v.z < 0.5f) v = new Vector3(v.x > 0.5f ? 0.02f : 0.98f, 0.45f, 1);
                v.x = Mathf.Clamp(v.x, 0.02f, 0.98f);
            }
            on &= v.z > 0.5f && v.x > -0.05f && v.x < 1.05f;
            if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
            if (on)
            {
                r.anchorMin = r.anchorMax = new Vector2(v.x, Mathf.Clamp(v.y, 0.05f, 0.95f));
                r.anchoredPosition = Vector2.zero;
            }
        }
    }
}
