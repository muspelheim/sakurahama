using UnityEngine;
using UnityEngine.UI;

namespace Street
{
    /// The upgrade screen: the chosen weapon turns on a stage, a part flies in, clicks into place, the numbers run up.
    public class Bench
    {
        const int Layer = 20;
        const float Fly = 0.6f;
        static readonly Vector3 Origin = new Vector3(0, 500, 0);

        class Tab
        {
            public RectTransform area;
            public Image back, edge;
            public Text name;
            public RawImage icon;
            public int kind = -1;
            public Image[] dots = new Image[4];
        }

        class Row
        {
            public RectTransform area;
            public Image back, flash, bar, gain;
            public Text part, value, count;
            public Image[] pips = new Image[Weapon.MaxLevel];
            public float from, at = -9;
        }

        readonly RectTransform root;
        readonly RawImage stage;
        readonly Image burst, glare;
        readonly Tab[] tabs = new Tab[2];
        readonly Row[] rows = new Row[4];
        readonly Text title, help, note;
        readonly RenderTexture rt;
        readonly Camera cam;
        readonly LineRenderer[] rings = new LineRenderer[2];
        readonly ParticleSystem dust;
        Transform turn, part;
        Weapon model, source;
        int shown = -1;
        float start = -9, snap = -9, spin, noteAt = -9, dustOwed;
        PartKind kind;
        bool flying;
        Vector3 centre;
        static readonly Color Pink = new Color(1, 0.62f, 0.76f), Panel = new Color(0.03f, 0.07f, 0.13f, 0.82f);

        public int Hot { get; private set; } = -1;
        public int HotTab { get; private set; } = -1;

        public Bench(Hud h, RectTransform parent)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f), l = new Vector2(0, 0.5f), r = new Vector2(1, 0.5f), tl = new Vector2(0, 1),
                tr = new Vector2(1, 1);
            root = new GameObject("Bench").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            burst = h.Img(root, Sun(), Color.clear, mid, new Vector2(-60, 40), new Vector2(1500, 1500));
            glare = h.Img(root, Soft(), Color.clear, mid, new Vector2(-60, 40), new Vector2(900, 620));
            rt = new RenderTexture(1500, 880, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            stage = new GameObject("Stage").AddComponent<RawImage>();
            stage.transform.SetParent(root, false);
            stage.texture = rt;
            stage.raycastTarget = false;
            stage.rectTransform.anchoredPosition = new Vector2(-60, 40);
            stage.rectTransform.sizeDelta = new Vector2(1600, 939);
            title = h.Txt(root, 52, mid, new Vector2(-60, 418), TextAnchor.MiddleCenter);
            for (int i = 0; i < 2; i++)
            {
                var t = tabs[i] = new Tab();
                t.edge = h.Img(root, null, Pink, mid, new Vector2(-760, 86 - i * 172), new Vector2(286, 160));
                t.back = h.Img(t.edge.transform, null, Panel, mid, Vector2.zero, new Vector2(280, 154));
                t.area = t.back.rectTransform;
                t.name = h.Txt(t.area, 21, tl, new Vector2(14, -10), TextAnchor.UpperLeft);
                t.icon = Icon(t.area, i, new Vector2(0, -8), new Vector2(232, 87));
                for (int k = 0; k < 4; k++)
                    t.dots[k] = h.Img(t.area, null, Color.white, new Vector2(0.5f, 0), new Vector2((k - 1.5f) * 58, 15),
                        new Vector2(48, 5));
            }
            for (int k = 0; k < 4; k++)
            {
                var q = rows[k] = new Row();
                q.back = h.Img(root, null, Panel, mid, new Vector2(700, 258 - k * 172), new Vector2(404, 154));
                q.area = q.back.rectTransform;
                q.flash = h.Img(q.area, null, Color.clear, mid, Vector2.zero, new Vector2(404, 154));
                h.Img(q.area, null, Garage.Tints[k], l, new Vector2(3, 0), new Vector2(6, 154));
                h.Img(q.area, h.Diamond, Garage.Tints[k], tl, new Vector2(34, -30), new Vector2(22, 22));
                q.part = h.Txt(q.area, 23, tl, new Vector2(54, -15), TextAnchor.UpperLeft);
                q.count = h.Txt(q.area, 21, tr, new Vector2(-18, -17), TextAnchor.UpperRight);
                q.value = h.Txt(q.area, 27, l, new Vector2(24, -6), TextAnchor.MiddleLeft);
                h.Img(q.area, null, new Color(1, 1, 1, 0.13f), new Vector2(0, 0), new Vector2(150, 26), new Vector2(252, 10));
                q.gain = Bar(h, q.area, new Color(1, 1, 1, 0.4f));
                q.bar = Bar(h, q.area, Garage.Tints[k]);
                for (int m = 0; m < q.pips.Length; m++)
                    q.pips[m] = h.Img(q.area, null, Color.white, new Vector2(1, 0), new Vector2(-86 + m * 30, 26), new Vector2(22, 16));
            }
            help = h.Txt(root, 22, mid, new Vector2(-60, -426), TextAnchor.MiddleCenter);
            note = h.Txt(root, 38, mid, new Vector2(-60, -330), TextAnchor.MiddleCenter);

            cam = new GameObject("Bench camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = 1 << Layer;
            cam.targetTexture = rt;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 12;
            cam.allowHDR = false;
            Player.I.rig.cam.cullingMask &= ~(1 << Layer);
            for (int i = 0; i < rings.Length; i++)
            {
                var g = rings[i] = new GameObject("Ring") { layer = Layer }.AddComponent<LineRenderer>();
                g.sharedMaterial = Player.I.melee.slashMat;
                g.positionCount = 56;
                g.loop = true;
                g.enabled = false;
            }
            dust = new GameObject("Dust") { layer = Layer }.AddComponent<ParticleSystem>();
            var mm = dust.main;
            mm.playOnAwake = false;
            mm.useUnscaledTime = true;
            mm.startSpeed = 0;
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.gravityModifier = 0.12f;
            mm.maxParticles = 400;
            var em = dust.emission;
            em.enabled = false;
            var sh = dust.shape;
            sh.enabled = false;
            var sz = dust.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = Fx.I.puffMat;
            root.gameObject.SetActive(false);
        }

        static Image Bar(Hud h, Transform p, Color c)
        {
            var b = h.Img(p, null, c, new Vector2(0, 0), new Vector2(24, 26), new Vector2(0, 10));
            b.rectTransform.pivot = new Vector2(0, 0.5f);
            return b;
        }

        internal static RawImage Icon(Transform p, int i, Vector2 at, Vector2 size)
        {
            var r = new GameObject("Icon").AddComponent<RawImage>();
            r.transform.SetParent(p, false);
            r.raycastTarget = false;
            r.texture = Resources.Load<Texture2D>("Weapon " + i);
            r.rectTransform.anchoredPosition = at;
            r.rectTransform.sizeDelta = size;
            return r;
        }

        static Sprite Paint(int n, System.Func<float, float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(f((i % n + 0.5f) / n * 2 - 1, (i / n + 0.5f) / n * 2 - 1))));
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2);
        }

        /// Rising-sun rays behind the weapon.
        static Sprite Sun() => Paint(512, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Repeat(Mathf.Atan2(y, x) / (2 * Mathf.PI) * 18, 1),
                e = 0.012f / Mathf.Max(0.02f, r);
            return Mathf.Clamp01((0.25f - Mathf.Abs(a - 0.5f)) / e * 0.5f + 0.5f) * Mathf.Clamp01((1 - r) * 1.7f);
        });
        static Sprite Soft() => Paint(128, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)), 1.6f));

        static void Tag(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        }

        /// A copy of the weapon on the turntable, centred.
        void Load(int i)
        {
            Finish();
            if (turn) Object.Destroy(turn.gameObject);
            shown = i;
            source = Player.I.Carried(i);
            turn = new GameObject("Turntable").transform;
            turn.position = Origin;
            Transform keepR = null, keepL = null;
            if (source.Blade)
            {
                keepR = source.bladeR.parent;
                keepL = source.bladeL.parent;
                source.bladeR.SetParent(source.transform, true);
                source.bladeL.SetParent(source.transform, true);
            }
            model = Object.Instantiate(source.gameObject).GetComponent<Weapon>();
            model.gameObject.SetActive(true);
            if (source.Blade)
            {
                source.bladeR.SetParent(keepR, true);
                source.bladeL.SetParent(keepL, true);
            }
            model.name = "Bench model";
            model.transform.SetPositionAndRotation(Origin, Quaternion.identity);
            model.transform.localScale = Vector3.one;
            model.Copy(source);
            Tag(model.gameObject);
            if (model.Blade)
            {
                model.bladeL.gameObject.SetActive(true);
                model.bladeR.SetPositionAndRotation(Origin + new Vector3(0, 0.05f, -0.28f), Quaternion.Euler(-13, 0, 0));
                model.bladeL.SetPositionAndRotation(Origin + new Vector3(0.03f, -0.05f, 0.36f), Quaternion.Euler(-13, 180, 0));
            }
            else
            {
                model.flash.enabled = false;
                model.flashMesh.enabled = false;
            }
            bool any = false;
            var b = new Bounds();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (r == model.flashMesh || !r.enabled) continue;
                if (any)
                    b.Encapsulate(r.bounds);
                else
                {
                    b = r.bounds;
                    any = true;
                }
            }
            centre = b.extents;
            model.transform.SetParent(turn, true);
            model.transform.position += Origin - b.center;
            spin = 0;
            start = snap = -9;
            foreach (var q in rows) q.at = -9;
        }

        /// Sends a part from the bag towards the weapon.
        public void Install(PartKind k)
        {
            if (flying || !model || Time.unscaledTime < snap + 0.25f) return;
            if (Game.I.Bag[(int)k] == 0)
            {
                Say(Game.I.Loose > 0 ? "NO " + Game.PartNames[(int)k] + " IN THE BAG" : "THE BAG IS EMPTY");
                return;
            }
            if (source.level[(int)k] >= Weapon.MaxLevel)
            {
                Say("ALREADY AT THE TOP");
                return;
            }
            flying = true;
            kind = k;
            start = Time.unscaledTime;
            part = Object.Instantiate(Game.I.parts[(int)k].body);
            Tag(part.gameObject);
            Sfx.Play(Sfx.Swing, Player.I.transform.position, 0.5f, 1.2f);
        }

        void Say(string s)
        {
            note.text = s;
            noteAt = Time.unscaledTime;
        }

        /// The click: also called when she leaves the bench while the part is still in the air.
        public void Finish()
        {
            if (!flying) return;
            flying = false;
            if (part) Object.Destroy(part.gameObject);
            int i = (int)kind;
            float was = source.level[i];
            if (!Game.I.Fit(kind, source)) return;
            model.Copy(source);
            model.Pop(kind);
            snap = Time.unscaledTime;
            rows[i].from = was;
            rows[i].at = snap;
            Say($"{source.StatName(kind)}  UP!");
            var p = model.Spot(kind);
            var c = Garage.Tints[i];
            for (int n = 0; n < 60; n++)
                dust.Emit(new ParticleSystem.EmitParams { position = p, velocity = Random.onUnitSphere * Random.Range(0.2f, 1.5f),
                    startSize = Random.Range(0.006f, 0.028f), startLifetime = Random.Range(0.3f, 0.9f),
                    startColor = Color.Lerp(c, Color.white, Random.value * 0.7f) }, 1);
        }

        public void Point(Vector2 at)
        {
            Hot = HotTab = -1;
            for (int i = 0; i < 4; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].area, at, null)) Hot = i;
                if (i < 2 && RectTransformUtility.RectangleContainsScreenPoint(tabs[i].area, at, null)) HotTab = i;
            }
        }

        public void Show(bool on, int pick, int slot)
        {
            if (root.gameObject.activeSelf != on)
            {
                root.gameObject.SetActive(on);
                if (!on)
                {
                    Finish();
                    if (turn) Object.Destroy(turn.gameObject);
                    shown = -1;
                    foreach (var g in rings) g.enabled = false;
                    dust.Clear();
                }
            }
            if (!on) return;
            if (shown != pick) Load(pick);
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime, u = (now - start) / Fly, t = now - snap;
            if (flying && u >= 1)
            {
                Finish();
                t = 0;
            }

            // Turntable: slow sway; the part goes in, then one fast turn.
            float kick = t < 1.1f ? 1 - Mathf.Pow(1 - t / 1.1f, 3) : 1, theta = 348;
            Quaternion face = Quaternion.Euler(0, theta - 90, 0);
            spin = Mathf.Sin(now * 0.8f) * (flying ? 6 : 20);
            Vector3 dir = Quaternion.Euler(0, theta, 0) * Vector3.forward, side = Vector3.Cross(Vector3.up, dir);
            turn.rotation = Quaternion.AngleAxis(4 * Mathf.Sin(now * 0.6f), dir) * Quaternion.Euler(0, spin + 360 * kick, 0) * face;
            turn.localScale = Vector3.one * (1 + (t < 0.5f ? 0.10f * Mathf.Exp(-9 * t) * Mathf.Cos(20 * t) : 0));
            const float fov = 22;
            float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad),
                dist = Mathf.Max(centre.z * 1.95f / (tan * rt.width / rt.height), centre.y * 2.2f / tan);
            Vector3 spot = model.Spot(flying ? kind : (PartKind)slot);
            float near = flying ? Mathf.SmoothStep(0, 1, u * 1.3f) : Mathf.SmoothStep(0, 1, 1 - (t - 0.25f) / 0.6f);
            Vector3 look = Vector3.Lerp(Origin, spot, 0.55f * near);
            cam.fieldOfView = Mathf.Lerp(fov, 15, near) - (t < 0.12f ? 1.2f : 0);
            cam.transform.position = Origin + dir * dist + Vector3.up * dist * 0.10f;
            cam.transform.LookAt(look);
            if (flying)
            {
                Vector3 from = cam.transform.position - dir * dist * 0.45f + side * dist * -0.11f + Vector3.down * dist * 0.06f;
                float e = u * u * (2.2f - 1.2f * u);
                part.position = Vector3.Lerp(from, spot, e) + (Vector3.up * 0.06f + dir * 0.05f) * Mathf.Sin(Mathf.PI * u) * dist;
                float size = Mathf.Lerp(0.55f, 0.20f, e) * Mathf.Clamp(centre.z / 0.4f, 0.45f, 1);
                part.localScale = Vector3.one * size;
                part.rotation = Quaternion.Euler(30, now * 620, 40);
                dustOwed += dt * 90;
                while (dustOwed > 1)
                {
                    dustOwed--;
                    dust.Emit(new ParticleSystem.EmitParams { position = part.position + Random.insideUnitSphere * 0.03f,
                        velocity = Random.insideUnitSphere * 0.12f, startSize = Random.Range(0.006f, 0.018f),
                        startLifetime = 0.35f, startColor = Garage.Tints[(int)kind] }, 1);
                }
            }
            for (int i = 0; i < rings.Length; i++)
            {
                float v = (t - i * 0.09f) / 0.55f;
                rings[i].enabled = v > 0 && v < 1;
                if (!rings[i].enabled) continue;
                float r = dist * (0.012f + (0.075f + 0.045f * i) * (1 - (1 - v) * (1 - v)));
                rings[i].widthMultiplier = 0.010f * dist * (1 - v);
                rings[i].startColor = rings[i].endColor = Garage.Tints[(int)kind];
                for (int k = 0; k < 56; k++)
                {
                    float a = k / 56f * 6.2832f;
                    rings[i].SetPosition(k, model.Spot(kind) + (cam.transform.right * Mathf.Cos(a) + cam.transform.up * Mathf.Sin(a)) * r);
                }
            }
            if (dt > 0) dust.Simulate(dt, false, false, false);
            Shader.SetGlobalFloat("_StreetStage", 1);
            Shader.SetGlobalVector("_StreetKey", new Vector4(-0.36f, 0.73f, 0.58f, 0));
            cam.Render();
            Shader.SetGlobalFloat("_StreetStage", 0);

            // Panels.
            var tint = Garage.Tints[slot];
            float flash = Mathf.Clamp01(1 - t * 1.8f);
            burst.rectTransform.localRotation = Quaternion.Euler(0, 0, now * 6 + 40 * kick);
            burst.color = Color.Lerp(new Color(1, 0.62f, 0.76f, 0.10f), new Color(1, 0.95f, 0.8f, 0.55f), flash);
            glare.color = Color.Lerp(new Color(1, 0.75f, 0.85f, 0.16f), Color.white, flash * 0.75f);
            title.text = $"{source.S.jp}   {source.S.name}";
            stage.rectTransform.anchoredPosition = new Vector2(-60, 40)
                + (t < 0.22f ? Random.insideUnitCircle * 9 * (1 - t / 0.22f) : Vector2.zero);
            for (int i = 0; i < 2; i++)
            {
                var mine = Player.I.Carried(i);
                if (tabs[i].kind != (int)mine.kind)
                {
                    tabs[i].kind = (int)mine.kind;
                    tabs[i].name.text = $"{i + 1}  {mine.S.name}";
                    tabs[i].icon.texture = Resources.Load<Texture2D>("Weapon " + tabs[i].kind);
                }
                bool sel = i == pick;
                tabs[i].edge.color = sel ? Pink : new Color(1, 1, 1, HotTab == i ? 0.35f : 0.10f);
                tabs[i].back.color = sel ? new Color(0.24f, 0.13f, 0.22f, 0.95f) : Panel;
                tabs[i].edge.rectTransform.anchoredPosition = new Vector2(sel ? -746 : -760, 86 - i * 172);
                for (int k = 0; k < 4; k++)
                {
                    var c = Garage.Tints[k];
                    int lv = mine.level[k];
                    c.a = lv == 0 ? 0.15f : 0.4f + 0.2f * lv;
                    tabs[i].dots[k].color = c;
                }
            }
            for (int k = 0; k < 4; k++)
            {
                var q = rows[k];
                var p = (PartKind)k;
                int lv = source.level[k], have = Game.I.Bag[k];
                bool here = k == slot, can = have > 0 && lv < Weapon.MaxLevel;
                float s = now - q.at, run = q.at > 0 ? Mathf.SmoothStep(0, 1, s / 0.7f) : 1,
                    level = q.at > 0 ? Mathf.Lerp(q.from, lv, run) : lv;
                var c = Garage.Tints[k];
                q.back.color = here ? new Color(0.09f, 0.17f, 0.27f, 0.95f) : Panel;
                q.back.rectTransform.anchoredPosition = new Vector2(here ? 688 : 700, 258 - k * 172);
                var fc = c;
                fc.a = q.at > 0 ? Mathf.Clamp01(1 - s * 1.6f) * 0.4f : 0;
                q.flash.color = fc;
                q.part.text = Game.NameOf(p, source);
                q.part.color = can || lv > 0 ? c : new Color(1, 1, 1, 0.5f);
                q.count.text = lv >= Weapon.MaxLevel ? "MAX" : $"x{have}";
                q.count.color = lv >= Weapon.MaxLevel ? c : new Color(1, 1, 1, have > 0 ? 1 : 0.35f);
                q.value.text = $"{source.StatName(p)}  {source.Stat(p, level)}" + (can && run >= 1 ? $"  >  {source.Stat(p, lv + 1)}" : "");
                q.value.rectTransform.localScale = Vector3.one * (q.at > 0 && s < 0.7f ? 1 + 0.16f * Mathf.Sin(Mathf.PI * s / 0.7f) : 1);
                q.bar.rectTransform.sizeDelta = new Vector2(252 * (0.4f + 0.6f * level / Weapon.MaxLevel), 10);
                q.gain.rectTransform.sizeDelta = new Vector2(can ? 252 * (0.4f + 0.6f * (lv + 1f) / Weapon.MaxLevel) : 0, 10);
                q.gain.color = new Color(1, 1, 1, here ? 0.35f + 0.2f * Mathf.Sin(now * 7) : 0.2f);
                for (int m = 0; m < q.pips.Length; m++)
                {
                    bool full = m < lv;
                    q.pips[m].color = full ? c : new Color(1, 1, 1, 0.16f);
                    q.pips[m].rectTransform.localScale = Vector3.one * (full && m == lv - 1 && q.at > 0 && s < 0.6f
                        ? 1 + 1.6f * Mathf.Exp(-6 * s) : 1);
                }
            }
            help.text = Game.I.Loose > 0 ? "CLICK A PART  or  E   fit it          1  2   weapon          TAB   back to the fight"
                : "Zombies drop parts, and two more wait after every wave          TAB   back to the fight";
            float na = Mathf.Clamp01((noteAt + 1.4f - now) * 3);
            note.color = new Color(1, 0.95f, 0.65f, na);
            float pop = now - noteAt;
            note.rectTransform.localScale = Vector3.one * (pop < 0.12f ? Mathf.Lerp(0.5f, 1.25f, pop / 0.12f)
                : Mathf.Lerp(1.25f, 1, (pop - 0.12f) * 8));
        }
    }
}
