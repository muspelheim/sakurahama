using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// A slanted picture or a plain colour ramp from left to right.
    public class Slab : MaskableGraphic
    {
        public Texture tex;
        public float skew;
        public Rect uv = new Rect(0, 0, 1, 1);
        public Color left = Color.white, right = Color.white;
        public override Texture mainTexture => tex ? tex : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float k = skew / 2;
            void Add(float x, float y, float u, float v, Color c) =>
                vh.AddVert(new Vector3(x, y), c * color, new Vector2(uv.x + u * uv.width, uv.y + v * uv.height));
            Add(r.xMin - k, r.yMin, 0, 0, left);
            Add(r.xMin + k, r.yMax, 0, 1, left);
            Add(r.xMax + k, r.yMax, 1, 1, right);
            Add(r.xMax - k, r.yMin, 1, 0, right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }

        public void Roll(float x)
        {
            uv.x = x;
            SetVerticesDirty();
        }
    }

    /// The anime on top of the game: cut-ins with her eyes, technique names, episode titles, subtitles, impact frames.
    public class Manga
    {
        public static Manga I { get; private set; }
        public enum Who { Mio, Zombie, Boss, Machine, Voice, Granny }
        static readonly Color White = new Color(1, 1, 1, 1), Pink = new Color(1, 0.62f, 0.76f), Gold = new Color(1, 0.90f, 0.42f);
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        readonly Hud hud;
        readonly RectTransform root;
        readonly Portrait studio;
        readonly Texture2D streak;
        readonly Sprite star, glowDot;
        Portrait.Actor mio, guest;

        // Rage strike.
        readonly RectTransform tech;
        readonly RenderTexture eyes;
        readonly Slab techLines;
        readonly Text techJp, techRu;
        readonly Image[] glints = new Image[2];
        float techAt = -99;
        string techName = "";
        bool rang;
        // Panel at the side.
        readonly RectTransform pop;
        readonly RenderTexture bust;
        readonly Slab popBase, popLines;
        readonly Text popJp, popName, popText;
        float popAt = -99, popFor;
        Mood popMood;
        Portrait.Actor popWho;
        float popYaw, popHigh = 0.42f;
        readonly RawImage popPic;
        // Boss card.
        readonly RectTransform boss;
        readonly Image bossShade;
        readonly RenderTexture bossFilm;
        readonly Slab bossLines;
        readonly Text bossJp, bossName;
        readonly Text[] bossRows;
        float bossAt = -99;
        int bossRow;
        // Episode, subtitles, flashes.
        readonly RectTransform top, bottom;
        readonly Text epJp, epRu, epNo, caption, note;
        readonly Image invert, white, slash;
        float epAt = -99, sayAt = -99, sayFor, noteAt = -99, invertAt = -99, whiteAt = -99, slashAt = -99, quietNext, noteNext,
            popNext, memoryNext, bars, barsHold = -99;
        Who sayer;
        readonly List<(float at, Who who, string text)> later = new List<(float, Who, string)>();
        int lastDodge = -1, lastWord = -1, lastChain = -1, lastNote = -1, lastAfter = -1, lastMemory = -1, lastCool = -1;
        float scan;

        /// Something large is on the screen, so small talk waits.
        public RectTransform Root => root;
        public bool Busy => Clock.Field < techAt + Fury.Talk || Clock.Field < bossAt + 4.4f;

        public Manga(Hud h, RectTransform parent)
        {
            I = this;
            hud = h;
            root = new GameObject("Manga").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            studio = new Portrait();
            streak = Streaks();
            star = Hud.Shape(d =>
            {
                float a = Mathf.Abs(d.x), b = Mathf.Abs(d.y);
                return Mathf.Clamp01((0.95f - Mathf.Pow(Mathf.Sqrt(a) + Mathf.Sqrt(b), 2)) * 14)
                    + 0.35f * Mathf.Clamp01(0.5f - d.magnitude);
            });
            glowDot = Hud.Shape(d => Mathf.Pow(Mathf.Clamp01(1 - d.magnitude), 2));

            top = Bar(1);
            bottom = Bar(0);
            foreach (var b in new[] { top, bottom })
            {
                b.SetParent(parent, false);
                b.SetAsFirstSibling();
            }   // the numbers stay readable on the black
            tech = Group("Technique", Mid, Vector2.zero, -6);
            hud.Img(tech, null, White, Mid, Vector2.zero, new Vector2(2500, 414));
            hud.Img(tech, null, new Color(0.06f, 0.01f, 0.05f), Mid, Vector2.zero, new Vector2(2500, 398));
            Ramp(tech, new Vector2(2500, 382), new Color(0.35f, 0.02f, 0.14f), new Color(1, 0.22f, 0.42f));
            techLines = Rush(tech, new Vector2(2500, 382), new Color(1, 0.75f, 0.85f, 0.5f));
            eyes = Portrait.Film(1536, 384);
            Picture(tech, eyes, new Vector2(-400, 0), new Vector2(1528, 382));
            for (int i = 0; i < 2; i++) glints[i] = hud.Img(tech, star, Color.clear, Mid, Vector2.zero, Vector2.one * 300);
            techJp = Big(tech, 112, new Vector2(500, 0), Gold);
            techRu = Big(tech, 38, new Vector2(120, -246), White);
            pop = Group("Panel", new Vector2(0, 0.5f), new Vector2(350, -30), 4);
            hud.Img(pop, null, White, Mid, Vector2.zero, new Vector2(560, 334));
            hud.Img(pop, null, new Color(0.05f, 0.03f, 0.10f), Mid, Vector2.zero, new Vector2(548, 322));
            popBase = Ramp(pop, new Vector2(536, 310), White, White);
            popLines = Rush(pop, new Vector2(536, 310), new Color(1, 1, 1, 0.35f));
            bust = Portrait.Film(1072, 620);
            popPic = Picture(pop, bust, Vector2.zero, new Vector2(536, 310));
            hud.Img(pop, null, new Color(0.04f, 0.02f, 0.08f, 0.82f), Mid, new Vector2(0, -190), new Vector2(560, 92));
            popJp = Big(pop, 50, new Vector2(96, 118), Gold);
            popName = Big(pop, 23, new Vector2(0, -168), Gold);
            popText = Big(pop, 19, new Vector2(0, -204), White);
            bossShade = hud.Img(root, null, Color.clear, Mid, Vector2.zero, new Vector2(4000, 3000));
            boss = Group("Boss", Mid, Vector2.zero, 4);
            hud.Img(boss, null, White, Mid, Vector2.zero, new Vector2(2500, 664));
            hud.Img(boss, null, new Color(0.03f, 0.02f, 0.03f), Mid, Vector2.zero, new Vector2(2500, 644));
            Ramp(boss, new Vector2(2500, 624), new Color(0.75f, 0.06f, 0.05f), new Color(0.10f, 0.02f, 0.05f));
            bossLines = Rush(boss, new Vector2(2500, 624), new Color(1, 0.5f, 0.3f, 0.4f));
            bossFilm = Portrait.Film(1200, 832);
            Picture(boss, bossFilm, new Vector2(500, 0), new Vector2(900, 624));
            bossJp = Big(boss, 230, new Vector2(-470, 168), Gold);
            bossName = Big(boss, 54, new Vector2(-470, 14), White);
            bossRows = new Text[Lines.BossTitles.Length];
            for (int i = 0; i < bossRows.Length; i++)
                bossRows[i] = Big(boss, 27, new Vector2(-470, -52 - i * 42), new Color(1, 0.86f, 0.78f));

            epJp = Big(root, 104, new Vector2(0, 178), White);
            epNo = Big(root, 25, new Vector2(0, 100), Pink);
            epRu = Big(root, 46, new Vector2(0, 50), Gold);
            caption = Big(root, 29, new Vector2(0, 232), White);
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(0.5f, 0);
            note = Big(root, 21, new Vector2(0, -44), new Color(0.86f, 0.90f, 0.95f));
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(0.5f, 1);
            note.fontStyle = FontStyle.Italic;
            slash = hud.Img(root, null, White, Mid, Vector2.zero, new Vector2(2800, 10));
            slash.rectTransform.localRotation = Quaternion.Euler(0, 0, 9);
            white = hud.Img(root, null, Color.clear, Mid, Vector2.zero, new Vector2(4000, 3000));
            invert = hud.Img(root, null, White, Mid, Vector2.zero, new Vector2(4000, 3000));
            invert.material = Fx.I.invertMat;
            invert.enabled = false;
            foreach (var g in new[] { tech, pop, boss }) g.gameObject.SetActive(false);
        }

        // ---- building blocks
        RectTransform Group(string n, Vector2 anchor, Vector2 at, float tilt)
        {
            var r = new GameObject(n).AddComponent<RectTransform>();
            r.SetParent(root, false);
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = at;
            r.sizeDelta = Vector2.zero;
            r.localRotation = Quaternion.Euler(0, 0, tilt);
            return r;
        }

        RectTransform Bar(float y)
        {
            var i = hud.Img(root, null, new Color(0.01f, 0.01f, 0.03f), new Vector2(0.5f, y), Vector2.zero, new Vector2(4000, 0));
            i.rectTransform.pivot = new Vector2(0.5f, y);
            return i.rectTransform;
        }

        Slab Ramp(Transform p, Vector2 size, Color l, Color r)
        {
            var s = new GameObject("Ramp").AddComponent<Slab>();
            s.transform.SetParent(p, false);
            s.rectTransform.sizeDelta = size;
            s.left = l;
            s.right = r;
            s.raycastTarget = false;
            return s;
        }

        Slab Rush(Transform p, Vector2 size, Color c)
        {
            var s = Ramp(p, size, c, c);
            s.tex = streak;
            s.uv = new Rect(0, 0, size.x / 1400, 1);
            return s;
        }

        static RawImage Picture(Transform p, Texture t, Vector2 at, Vector2 size)
        {
            var r = new GameObject("Picture").AddComponent<RawImage>();
            r.transform.SetParent(p, false);
            r.texture = t;
            r.raycastTarget = false;
            r.rectTransform.anchoredPosition = at;
            r.rectTransform.sizeDelta = size;
            return r;
        }

        Text Big(Transform p, int size, Vector2 at, Color c)
        {
            var t = hud.Txt(p, size, Mid, at, TextAnchor.MiddleCenter);
            t.color = c;
            t.text = "";
            var o = t.GetComponent<Outline>();
            float w = Mathf.Clamp(size * 0.055f, 1.6f, 5);
            o.effectColor = new Color(0.07f, 0.01f, 0.06f, 0.95f);
            o.effectDistance = new Vector2(w, w);
            return t;
        }

        /// Horizontal streaks that repeat without a seam.
        static Texture2D Streaks()
        {
            const int w = 512, h = 128;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            var g = new System.Random(4);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 0);
            for (int k = 0; k < 92; k++)
            {
                int y = g.Next(h), x = g.Next(w), len = 90 + g.Next(330), thick = 1 + g.Next(3);
                float a = 0.25f + 0.75f * (float)g.NextDouble();
                for (int j = 0; j < thick; j++)
                    for (int i = 0; i < len; i++)
                    {
                        int q = (y + j) % h * w + (x + i) % w;
                        px[q].a = (byte)Mathf.Max(px[q].a, 255 * a * Mathf.Sin(Mathf.PI * i / len));
                    }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        Portrait.Actor Mio => mio ??= studio.Cast(Player.I.anim.gameObject);

        // ---- what the game tells
        public void Technique(int n)
        {
            var q = Lines.Techniques[n % Lines.Techniques.Length];
            Title(q.jp, q.ru);
        }

        /// Her eyes across the screen and a name that takes longer to read than the strike takes.
        public void Title(string jp, string ru)
        {
            techName = jp;
            techRu.text = ru;
            techJp.text = "";
            techAt = Clock.Field;
            rang = false;
            popAt = -99;
            sayAt = -99;
            epAt = -99;
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 1, 0.9f);
        }

        /// Everything turns into its opposite for a few frames. 'cut' adds the line of the blade across the screen.
        public void Impact(bool cut)
        {
            invertAt = whiteAt = Clock.Field;
            if (cut) slashAt = Clock.Field;
        }

        public void Silence() => barsHold = Clock.Field + Fury.Hush + 0.4f;
        public void After(int n) => Say(Who.Mio, n > 0 ? Lines.Any(Lines.After, ref lastAfter)
            : Lines.Any(Lines.AfterNobody, ref lastAfter), 1);

        public void Dodged()
        {
            var q = Lines.Any(Lines.Dodges, ref lastDodge);
            hud.Shout(q.jp, Player.I.Chest + Vector3.up * 0.7f, 1.5f);
            if (Clock.Field < popNext) return;
            popNext = Clock.Field + 5;
            Panel(Mio, Mood.Smug, q.jp, "МИО", q.ru, new Color(0.10f, 0.35f, 0.62f), new Color(0.45f, 0.95f, 1), 1.9f, 14, 0.36f);
        }

        public void Memory()
        {
            if (Clock.Field < memoryNext) return;
            memoryNext = Clock.Field + 45;
            Player.I.Fury.Add(0.3f);
            Panel(Mio, Mood.Sad, "回想", "ВНЕЗАПНОЕ ВОСПОМИНАНИЕ", Lines.Any(Lines.Memories, ref lastMemory),
                new Color(0.45f, 0.33f, 0.20f), new Color(0.95f, 0.83f, 0.60f), 3.4f, -24, 0.40f);
        }

        public void Cool() => Say(Who.Voice, Lines.Any(Lines.Cool, ref lastCool), 1);
        public void Cheers(string text) => Panel(Mio, Mood.Joy, "ぷはーっ！", "МИО", text, new Color(0.12f, 0.55f, 0.38f),
            new Color(0.80f, 1, 0.55f), 2.2f, -10, 0.40f);

        void Panel(Portrait.Actor a, Mood m, string jp, string name, string text, Color l, Color r, float time, float yaw, float high)
        {
            if (popWho != null && popWho != a && popWho == guest)
            {
                Portrait.Strike(guest);
                guest = null;
            }
            popWho = a;
            popMood = m;
            popJp.text = jp;
            popName.text = name;
            popText.text = Wrap(text, 52);
            popBase.left = l;
            popBase.right = r;
            popBase.SetVerticesDirty();
            popAt = Clock.Field;
            popFor = time;
            popYaw = yaw;
            popHigh = high;
        }

        static string Wrap(string s, int n)
        {
            if (s.Length <= n) return s;
            int i = s.LastIndexOf(' ', Mathf.Min(s.Length - 1, s.Length / 2 + 8));
            return i < 0 ? s : s.Substring(0, i) + "\n" + s.Substring(i + 1);
        }

        public void Episode(int wave, bool night)
        {
            var q = Lines.Episode(wave, night);
            epJp.text = q.jp;
            epNo.text = night ? $"НОЧЬ {wave}" : wave >= 5 ? "ПОСЛЕДНЯЯ СЕРИЯ" : $"СЕРИЯ {wave}";
            epRu.text = $"«{q.ru}»";
            epAt = Clock.Field;
            barsHold = Clock.Field + 2.6f;
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.9f, 1);
        }

        public void Interlude(int wave, bool shops)
        {
            later.Clear();
            if (!Game.I.ForkAhead) later.Add((Clock.Field + 0.8f, Who.Voice, Lines.Next[(wave - 1) % Lines.Next.Length]));
            if (wave == 1 && shops) later.Add((Clock.Field + 6, Who.Machine, "Свежая газировка! Принимаем иены, снятые с тел!"));
        }

        public void Boss(Zombie z)
        {
            later.Clear();
            popAt = epAt = sayAt = -99;
            if (guest != null) Portrait.Strike(guest);
            guest = studio.Cast(z.anim.gameObject);
            bossAt = Clock.Field;
            bossRow = 0;
            Role.Enter(z.Lord);
            bossJp.text = Role.Now.jp;
            bossName.text = Role.Now.name;
            bossJp.fontSize = Mathf.Min(230, 940 / Role.Now.jp.Length);
            bossName.fontSize = Mathf.Min(54, 1500 / Role.Now.name.Length);
            foreach (var r in bossRows) r.text = "";
            Game.I.Slow(0.05f, 4.1f);
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 1, 0.7f);
            Impact(false);
            later.Add((Clock.Field + 4.6f, Who.Boss, Role.Now.hello));
        }

        public void BossLine(int phase)
        {
            Impact(false);
            Say(Who.Boss, Role.Now.phase[phase], 1);
        }

        public void Closed()
        {
            Impact(false);
            later.Clear();
            Say(Who.Boss, Role.Now.bye, 1);
            later.Add((Clock.Field + 3.4f, Who.Mio, "А сдача?!"));
            later.Add((Clock.Field + 6.5f, Who.Voice, Game.I.festival
                ? Role.Now.end ?? "Управляющий вернётся через пятнадцать серий. Он всегда возвращается."
                : Role.Now.end ?? "Храм открыт. Титры ждут у ворот."));
        }

        public void Fallen(Zombie z, Blow b, int chain)
        {
            if (Stunt.Now || Busy || z.Big) return;
            if (chain == 7 || chain == 14 || chain == 25)
            {
                Say(Who.Mio, Lines.Any(Lines.Chains, ref lastChain), 1);
                if (chain > 7) Impact(false);
                return;
            }
            if (Clock.Field > quietNext && Random.value < 0.3f)
            {
                quietNext = Clock.Field + 11;
                Say(Who.Zombie, Lines.Any(Lines.LastWords, ref lastWord), 1);
            }
            else if (Clock.Field > noteNext && Clock.Field > 25 && Random.value < 0.12f)
            {
                noteNext = Clock.Field + 55;
                note.text = Lines.Any(Lines.Notes, ref lastNote);
                noteAt = Clock.Field;
            }
        }

        public void Say(Who who, string text, float chance)
        {
            if (Random.value > chance) return;
            if (Clock.Field < sayAt + sayFor * 0.7f && Rank(sayer) > Rank(who)) return;
            sayer = who;
            sayAt = Clock.Field;
            sayFor = Mathf.Clamp(1.5f + text.Length * 0.045f, 2.2f, 4.6f);
            caption.color = who switch
            {
                Who.Mio => new Color(1, 0.80f, 0.88f),
                Who.Zombie => new Color(0.74f, 0.96f, 0.62f),
                Who.Boss => new Color(1, 0.45f, 0.36f),
                Who.Machine => new Color(0.60f, 0.93f, 1),
                Who.Granny => new Color(0.86f, 0.74f, 1),
                _ => new Color(1, 0.96f, 0.80f)
            };
            caption.text = (who switch
            {
                Who.Mio => "МИО:  ",
                Who.Zombie => "ЗОМБИ:  ",
                Who.Boss => Role.Now.voice + ":  ",
                Who.Machine => "АВТОМАТ:  ",
                Who.Granny => "БАБУШКА УМЭ:  ",
                _ => ""
            }) + text;
        }

        static int Rank(Who w) => w switch { Who.Boss => 3, Who.Mio => 2, Who.Voice => 2, Who.Granny => 2, Who.Machine => 1, _ => 0 };

        /// The first Tanaka, the first Sato, the first samurai: each gets a picture and a line about him.
        void Introduce()
        {
            if (Clock.Now < scan || Busy || Clock.Field < popAt + popFor + 0.4f || Stunt.Now) return;
            scan = Clock.Now + 0.3f;
            var cam = Player.I.rig.cam;
            foreach (var z in Game.I.Alive)
            {
                if (z.kind != ZombieKind.Spitter && z.kind != ZombieKind.Bomber && z.kind != ZombieKind.Samurai) continue;
                Vector3 v = cam.WorldToViewportPoint(z.Core);
                if (v.z < 1 || v.z > 17 || v.x < 0.05f || v.x > 0.95f
                    || Physics.Linecast(cam.transform.position, z.Core, Layers.Walls, QueryTriggerInteraction.Ignore))
                    continue;
                if (!Game.I.Meet(z.kind)) continue;
                Present(z);
                return;
            }
        }

        public void Present(Zombie z)
        {
            var c = Lines.Card(z.kind);
            if (guest != null) Portrait.Strike(guest);
            guest = studio.Cast(z.anim.gameObject);
            bool fat = z.kind == ZombieKind.Bomber;
            Panel(guest, z.kind == ZombieKind.Samurai ? Mood.Angry : Mood.Shock, c.jp, c.name, c.about, new Color(0.30f, 0.10f, 0.42f),
                new Color(1, 0.60f, 0.25f), 3.6f, fat ? 12 : -16, fat ? 1.05f : 0.62f);
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.8f, 1.2f);
        }

        // ---- every frame
        public void Tick(bool field)
        {
            float now = Clock.Field;
            root.gameObject.SetActive(field);
            if (!field) return;
            Introduce();
            for (int i = 0; i < later.Count; i++)
                if (now > later[i].at)
                {
                    var q = later[i];
                    later.RemoveAt(i);
                    Say(q.who, q.text, 1);
                    break;
                }
            float swell = 0.5f + 0.5f * Mathf.Sin(now * 31), t = now - techAt;
            bool on = t < Fury.Talk;
            if (tech.gameObject.activeSelf != on) tech.gameObject.SetActive(on);
            if (on)
            {
                float x = t < 0.14f ? Mathf.Lerp(2500, -40, Out(t / 0.14f)) : t < Fury.Talk - 0.13f
                    ? Mathf.Lerp(-40, -110, (t - 0.14f) / Fury.Talk)
                    : Mathf.Lerp(-110, -2700, Mathf.Pow((t - Fury.Talk + 0.13f) / 0.13f, 2));
                tech.anchoredPosition = new Vector2(x, 40) + (t > 0.14f && t < 0.34f
                    ? Random.insideUnitCircle * 9 * (1 - (t - 0.14f) / 0.2f) : Vector2.zero);
                techLines.Roll(now * 3.4f);
                studio.Shoot(Mio, eyes, Mood.Angry, Mathf.SmoothStep(0, 1, t / 0.3f), Mathf.Lerp(-9, -4, t / Fury.Talk), 4, -5,
                    Mathf.Lerp(0.150f, 0.128f, t / Fury.Talk), new Vector2(0, -0.04f), new Vector3(0.7f, -0.25f, 1));
                int n = Mathf.Clamp((int)((t - 0.30f) / 0.075f), 0, techName.Length);
                if (techJp.text.Length != n) techJp.text = techName.Substring(0, n);
                techJp.rectTransform.localScale = Vector3.one * (1
                    + 0.35f * Mathf.Clamp01(1 - (t - 0.30f - n * 0.075f) * 12) * (n > 0 ? 1 : 0));
                techJp.rectTransform.anchoredPosition = new Vector2(500, 0) + Random.insideUnitCircle * 2.5f;
                var rc = White;
                rc.a = Mathf.Clamp01((t - 0.55f) * 6);
                techRu.color = rc;
                if (!rang && t > 0.42f)
                {
                    rang = true;
                    Sfx.Play(Sfx.Ting, Player.I.transform.position, 1, 1);
                    Sfx.Play(Sfx.Taiko, Player.I.transform.position, 1, 1.1f);
                }
                for (int i = 0; i < 2; i++)
                {
                    var s = studio.Spot(Mio, i == 0);
                    float g = t - 0.42f - i * 0.05f, k = g < 0 ? 0 : g < 0.08f ? g / 0.08f
                        : 0.30f + 0.70f * Mathf.Exp(-(g - 0.08f) * 5) + 0.05f * swell;
                    glints[i].rectTransform.anchoredPosition = new Vector2(-400 + (s.x - 0.5f) * 1528, (s.y - 0.5f) * 382);
                    glints[i].rectTransform.localScale = Vector3.one * k * 1.25f;
                    glints[i].rectTransform.localRotation = Quaternion.Euler(0, 0, g * 40);
                    glints[i].color = new Color(1, 0.85f, 0.92f, Mathf.Clamp01(k * 2) * 0.95f);
                }
            }

            t = now - popAt;
            on = t < popFor && popWho != null && !Busy;
            if (pop.gameObject.activeSelf != on) pop.gameObject.SetActive(on);
            if (on)
            {
                float k = t < 0.13f ? Out(t / 0.13f) : t > popFor - 0.12f ? 1 - Mathf.Pow((t - popFor + 0.12f) / 0.12f, 2) : 1;
                pop.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-500, 350, k), -30);
                pop.localRotation = Quaternion.Euler(0, 0, 4 + 5 * Mathf.Exp(-t * 14) * Mathf.Cos(t * 40));
                popLines.Roll(-now * 1.8f);
                studio.Shoot(popWho, bust, popMood, Mathf.SmoothStep(0, 1, t / 0.25f), popYaw, popMood == Mood.Sad ? 10 : 2,
                    popMood == Mood.Smug ? 8 : 0, popHigh * Mathf.Lerp(1.05f, 0.95f, t / popFor),
                    new Vector2(-0.12f, popHigh > 0.9f ? -0.36f : -0.10f), new Vector3(-0.6f, 0.5f, 1));
                popPic.color = popMood == Mood.Sad ? new Color(1, 0.88f, 0.68f) : White;
                popJp.rectTransform.localScale = Vector3.one * (1 + 0.8f * Mathf.Clamp01(1 - (t - 0.1f) * 9));
                popJp.rectTransform.localRotation = Quaternion.Euler(0, 0, -7);
            }

            t = now - bossAt;
            on = t < 4.4f;
            if (boss.gameObject.activeSelf != on) boss.gameObject.SetActive(on);
            bossShade.color = new Color(0, 0, 0, on ? 0.55f * Mathf.Clamp01(t * 6) * Mathf.Clamp01((4.4f - t) * 4) : 0);
            if (on)
            {
                float x = t < 0.16f ? Mathf.Lerp(-2600, 30, Out(t / 0.16f)) : t < 4.25f ? 30 + 20 * t
                    : Mathf.Lerp(115, 2700, Mathf.Pow((t - 4.25f) / 0.15f, 2));
                boss.anchoredPosition = new Vector2(x, 0) + (t > 0.16f && t < 0.5f
                    ? Random.insideUnitCircle * 16 * (1 - (t - 0.16f) / 0.34f) : Vector2.zero);
                bossLines.Roll(-now * 2.6f);
                if (guest != null)
                    studio.Shoot(guest, bossFilm, Mood.Angry, 1, Mathf.Lerp(26, 12, t / 4.4f), 5, 4, Mathf.Lerp(0.74f, 0.60f, t / 4.4f),
                        new Vector2(0.04f, 0.02f), new Vector3(0.8f, -0.5f, 0.7f));
                bossJp.rectTransform.localScale = Vector3.one * (1 + 1.5f * Mathf.Clamp01(1 - (t - 0.1f) * 7));
                int n = Mathf.Clamp((int)((t - 0.75f) / 0.40f), 0, bossRows.Length);
                while (bossRow < n)
                {
                    var rows = Role.Now.titles ?? Lines.BossTitles;
                    bossRows[bossRow].text = bossRow < rows.Length ? rows[bossRow] : "";
                    bossRow++;
                    Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.7f, 1 + 0.06f * bossRow);
                }
                for (int i = 0; i < bossRow; i++)
                    bossRows[i].rectTransform.localScale = Vector3.one * (1 + 0.6f * Mathf.Clamp01(1 - (t - 0.75f - (i + 1) * 0.40f) * 8));
            }

            t = now - epAt;
            float e = t < 3.3f ? Mathf.Clamp01(Mathf.Min(t * 5, (3.3f - t) * 3)) : 0;
            Fade(epJp, e);
            Fade(epNo, e);
            Fade(epRu, e * Mathf.Clamp01((t - 0.35f) * 5));
            if (e > 0)
            {
                epJp.rectTransform.localScale = Vector3.one * (1 + 1.1f * Mathf.Clamp01(1 - t * 6));
                epRu.rectTransform.anchoredPosition = new Vector2(-14 + 9 * t, 50);
            }
            bars = Mathf.MoveTowards(bars, now < barsHold || Busy ? 1 : 0, Clock.Delta * 5);
            top.sizeDelta = bottom.sizeDelta = new Vector2(4000, 62 * Mathf.SmoothStep(0, 1, bars));
            t = now - sayAt;
            Fade(caption, Busy && sayer != Who.Boss ? 0 : Mathf.Clamp01(Mathf.Min(t * 9, (sayFor - t) * 4)));
            t = now - noteAt;
            note.rectTransform.anchoredPosition = new Vector2(0, -Mathf.Max(44, (Hud.I ? Hud.I.Top : 0) + 18));
            Fade(note, Mathf.Clamp01(Mathf.Min(t * 4, (5 - t) * 2)));
            t = now - invertAt;
            invert.enabled = t < 0.055f;
            t = now - whiteAt;
            white.color = new Color(1, 0.97f, 0.98f, t > 0.05f ? Mathf.Clamp01(1 - (t - 0.05f) * 5) * 0.55f : 0);
            t = now - slashAt;
            slash.enabled = t < 0.4f;
            if (slash.enabled)
            {
                slash.rectTransform.sizeDelta = new Vector2(2800 * Out(t / 0.09f), 26 * Mathf.Pow(1 - t / 0.4f, 2));
                slash.color = new Color(1, 0.93f, 0.96f, 1 - t / 0.4f);
            }
        }

        static float Out(float u)
        {
            u = Mathf.Clamp01(u);
            return 1 - (1 - u) * (1 - u) * (1 - u);
        }

        static void Fade(Text t, float a)
        {
            bool on = a > 0.004f;
            if (t.enabled != on) t.enabled = on;
            if (!on) return;
            var c = t.color;
            c.a = a;
            t.color = c;
        }
    }
}
