using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Street
{
    /// Wind that carries everybody off, and umbrellas that carry on without their owners.
    class Typhoon : Mess
    {
        Vector3 wind;
        float gust, umbrella, turn;

        protected override void Start()
        {
            For(20);
            Blow();
            Voice("Тайфун номер девятнадцать. Метро работает. Метро всегда работает.");
        }

        void Blow()
        {
            float a = (Random.value < 0.5f ? 0 : 180) + Random.Range(-40f, 40f);
            wind = Quaternion.Euler(0, a, 0) * Vector3.forward;
            turn = Time.time + Random.Range(5f, 7f);
            Hud.I?.Shout("ビュオオォ！！", P.Chest + wind * 2, 2.4f);
            Sfx.Play(Sfx.Rumble, Me, 0.7f, 1.6f);
        }

        public override void Step()
        {
            line = $"ТАЙФУН: держитесь за укрытия  {Sec} с";
            share = Rest;
            if (Time.time > turn) Blow();
            float dt = Time.deltaTime, k = 0.6f + 0.4f * Mathf.Sin(T * 2.1f);
            // Behind something solid it is calm.
            bool calm = Physics.Raycast(P.Chest, -wind, 1.6f, Layers.World, QueryTriggerInteraction.Ignore);
            if (!calm) P.Push(wind * (40 * k * dt), 2.1f);
            foreach (var z in G.Alive)
                if (!z.Big) z.Push(wind * (34 * k * dt), 2.4f);
            if (Time.time > gust)
            {
                gust = Time.time + 0.35f;
                Loose.Push(Me - wind * 4, 13, wind * 2.2f + Vector3.up * 1.6f, 0.2f);
                Fx.I.Petals(Me - wind * 9 + Vector3.up * 2, 16, 9);
                for (int i = 0; i < 3; i++)
                    Fx.I.Dust(Me - wind * 6 + Random.insideUnitSphere * 5, 1.2f, 2, new Color(1, 1, 1, 0.5f), 0.3f);
                // Somebody light loses the ground.
                if (Random.value < 0.4f && G.Alive.Count > 0)
                {
                    var z = G.Alive[Random.Range(0, G.Alive.Count)];
                    if (!z.Big && !z.Low) z.Fall(wind * 7 + Vector3.up * 4.5f, 1.4f);
                }
            }
            if (Time.time > umbrella)
            {
                umbrella = Time.time + Random.Range(0.7f, 1.3f);
                Vector3 side = Vector3.Cross(Vector3.up, wind);
                var f = Flyer.Go("Umbrella", Me - wind * 16 + side * Random.Range(-3.5f, 3.5f) + Vector3.up * Random.Range(1.0f, 1.7f),
                    wind * 13);
                f.damage = 45;
                f.radius = 0.6f;
                f.life = 3.2f;
                f.pierce = 5;
                f.spin = 420;
                f.force = 40;
                f.ghost = true;
                f.touch = z => z.Fall(wind * 5 + Vector3.up * 3, 1.2f);
                f.gameObject.AddComponent<Harm>().Set(0.75f, 7, "傘ッ！");
            }
            if (Left <= 0) Win(400, "Тайфун прошёл. Восемьсот зонтиков ищут хозяев.");
        }
    }

    /// Something that flies or rolls and does not care who is in the way: this part minds the heroine.
    public class Harm : MonoBehaviour
    {
        float radius, damage, next;
        string cry;

        public void Set(float r, float d, string shout)
        {
            radius = r;
            damage = d;
            cry = shout;
        }

        void Update()
        {
            var p = Player.I;
            if (p.Dead || Time.time < next || !Game.Playing) return;
            Vector3 d = p.Chest + Vector3.down * 0.35f - transform.position;
            if (new Vector2(d.x, d.z).sqrMagnitude > radius * radius || Mathf.Abs(d.y) > radius + 0.6f) return;
            next = Time.time + 1;
            if (p.Dodging)
            {
                Manga.I?.Cool();
                return;
            }
            p.Hurt(damage, transform.position);
            Hud.I?.Shout(cry, p.Chest + Vector3.up * 0.3f, 1.5f);
        }
    }

    /// A foot from the sky. The rest does not fit into the picture, or into the budget.
    class Kaiju : Mess
    {
        const float Fall = 1.7f, R = 3.3f;
        Transform foot, shade;
        Vector3 at;
        float stepAt;
        int steps = 5;
        bool down;

        protected override void Start()
        {
            stepAt = Time.time - 99;
            Voice("Внимание: проходит нога. Остальное тело появится в платном дополнении.");
            Sfx.Play(Sfx.Roar, Me, 1, 0.5f);
            P.rig.Shake(0.5f);
        }

        public override void Step()
        {
            line = $"НОГА КАЙДЗЮ: заманите их в тень  ×{steps}";
            float t = Time.time - stepAt;
            if (t > 3.6f)
            {
                if (steps == 0)
                {
                    Win(600, "Нога ушла. Страховая уже звонит.");
                    return;
                }
                steps--;
                stepAt = Time.time;
                t = 0;
                down = false;
                // In turn: where the crowd is, and where she is.
                Vector3 aim = steps % 2 == 0 ? Crowd(20) ?? Me : Me + Vector3.ProjectOnPlane(P.Velocity, Vector3.up) * 0.5f;
                at = UnityEngine.AI.NavMesh.SamplePosition(aim, out var h, 3, -1) ? h.position : new Vector3(aim.x, 0, aim.z);
                if (!foot) foot = Stock.Make("Foot", at + Vector3.up * 40, Quaternion.Euler(0, Random.Range(0, 360), 0))?.transform;
                if (!shade) shade = Stock.Make("Shade", at, Quaternion.identity)?.transform;
                if (!foot || !shade)
                {
                    over = true;
                    return;
                }
                foot.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            }
            where = down ? (Vector3?)null : at + Vector3.up * 0.5f;
            shade.position = at + Vector3.up * 0.045f;
            shade.localScale = Vector3.one * (R * (down ? 1 : Mathf.SmoothStep(0.15f, 1, t / Fall)));
            shade.gameObject.SetActive(t < Fall + 1.2f);
            float y = t < Fall ? Mathf.Lerp(44, 0, Mathf.Pow(Mathf.Clamp01((t - Fall + 0.45f) / 0.45f), 2)) : t < Fall + 0.9f ? 0
                : Mathf.Pow((t - Fall - 0.9f) / 0.9f, 2) * 44;
            foot.position = at + Vector3.up * y;
            if (down || t < Fall) return;
            down = true;
            Slam();
        }

        void Slam()
        {
            Fx.I.Ring(at + Vector3.up * 0.1f, R * 0.8f, R * 2.6f, 0.5f, new Color(1, 0.95f, 0.8f, 1), true);
            for (int i = 0; i < 10; i++)
                Fx.I.Dust(at + Quaternion.Euler(0, i * 36, 0) * Vector3.forward * R, 1.4f, 4, new Color(0.95f, 0.9f, 0.84f), 0.5f);
            Sfx.Play(Sfx.Boom, at, 1, 0.5f);
            Hud.I?.Shout("ズシーン！！！", at + Vector3.up * 2, 3.2f);
            float d = Vector3.Distance(Me, at);
            P.rig.Shake(Mathf.Clamp01(1.3f - d / 22));
            Cover.Smash(at + Vector3.up * 0.4f, R, 999);
            Loose.Push(at, 10, Vector3.up * 5.5f, 2.5f);
            foreach (var z in new List<Zombie>(G.Alive))
            {
                Vector3 o = Vector3.ProjectOnPlane(z.Spot - at, Vector3.up);
                if (o.magnitude < R)
                {
                    Perks.Echo(z, z.Big ? 500 : 999, at + Vector3.up * 3, Style.Shot, 60);
                    Gore.I.Burst(z.Spot + Vector3.up * 0.2f, Vector3.up, 26);
                    Gore.I.Pool(z.Spot);
                }
                else if (o.magnitude < R * 2 && !z.Big) z.Fall(o.normalized * 3 + Vector3.up * 3.5f, 1.2f);
            }
            if (d < R && !P.Dead)
            {
                if (P.Dodging)
                    Manga.I?.Cool();
                else P.Hurt(45, at);
                P.Push((Me - at).normalized * 9);
            }
        }

        public override void Stop()
        {
            if (foot) Object.Destroy(foot.gameObject);
            if (shade) Object.Destroy(shade.gameObject);
        }
    }

    /// They have been watching. They have been taking notes. They have been eating well.
    class Pigeons : Mess
    {
        class Bird
        {
            public Transform t, wl, wr;
            public float phase, high;
            public Vector3 v;
            public bool shot;
        }

        const int Many = 14, Need = 7;
        readonly List<Bird> flock = new List<Bird>();
        readonly List<(Vector3 at, float when, GameObject mark)> bombs = new List<(Vector3, float, GameObject)>();
        Vector3 centre;
        float next;
        int down;

        protected override void Start()
        {
            For(28);
            centre = Me;
            for (int i = 0; i < Many; i++)
            {
                var g = Stock.Make("Pigeon", Me + Quaternion.Euler(0, i * 26, 0) * Vector3.forward * 22 + Vector3.up * 14,
                    Quaternion.identity);
                if (!g)
                {
                    over = true;
                    return;
                }
                var b = new Bird { t = g.transform, wl = g.transform.Find("WingL"), wr = g.transform.Find("WingR"), phase = i * 0.45f,
                    high = 2.9f + i % 4 * 0.45f };
                foreach (var c in g.GetComponentsInChildren<Transform>()) c.gameObject.layer = Layers.Debris;
                var s = g.AddComponent<SphereCollider>();
                s.radius = 0.34f;
                s.isTrigger = false;
                Target.On(g, (dmg, dir) => Shot(b, dir));
                flock.Add(b);
            }
            Voice("Голуби всё это время работали на них. Сбейте семерых, остальные дадут показания.");
        }

        void Shot(Bird b, Vector3 dir)
        {
            if (b.shot || !b.t) return;
            b.shot = true;
            down++;
            b.v = dir * 6 + Vector3.up * 2;
            Fx.I.Dust(b.t.position, 0.5f, 10, new Color(0.85f, 0.88f, 0.95f), 0.22f);
            Hud.I?.Shout("クルッポー！！", b.t.position, 1.5f);
            Sfx.Play(Sfx.Whistle, b.t.position, 0.5f, 1.8f);
            G.Pay(100);
            P.gun.Landed(true);
        }

        public override void Step()
        {
            line = $"ЗАГОВОР ГОЛУБЕЙ: сбито {down} из {Need}  {Sec} с";
            share = down / (float)Need;
            float dt = Time.deltaTime, now = Time.time;
            centre = Vector3.Lerp(centre, Me, 1 - Mathf.Exp(-1.2f * dt));
            where = null;
            float near = 99;
            foreach (var b in flock)
            {
                if (!b.t) continue;
                if (!b.shot)
                {
                    // Point at whichever is easiest to aim at.
                    float s = Vector3.Angle(b.t.position - P.rig.transform.position, P.rig.Forward);
                    if (s < near)
                    {
                        near = s;
                        where = b.t.position + Vector3.up * 0.3f;
                    }
                }
                if (b.shot)
                {
                    b.v += Vector3.down * (14 * dt);
                    b.t.position += b.v * dt;
                    b.t.Rotate(700 * dt, 300 * dt, 0);
                    if (b.t.position.y < 0.2f)
                    {
                        Fx.I.Dust(b.t.position, 0.4f, 6, new Color(0.85f, 0.88f, 0.95f), 0.2f);
                        Object.Destroy(b.t.gameObject);
                    }
                    continue;
                }
                float a = now * 0.75f + b.phase;
                Vector3 to = centre + new Vector3(Mathf.Cos(a) * 4.2f, b.high + 0.4f * Mathf.Sin(now * 2 + b.phase), Mathf.Sin(a) * 9);
                Vector3 was = b.t.position;
                b.t.position = Vector3.MoveTowards(was, to, 11 * dt);
                if ((b.t.position - was).sqrMagnitude > 1e-6f)
                    b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.LookRotation(b.t.position - was), 1 - Mathf.Exp(-7 * dt));
                float w = Mathf.Sin(now * 26 + b.phase * 5) * 48;
                b.wl.localRotation = Quaternion.Euler(0, 0, -w);
                b.wr.localRotation = Quaternion.Euler(0, 0, w);
            }
            if (now > next && down < Need)
            {
                next = now + 1.5f;
                Vector3 aim = Random.value < 0.5f ? Me + Vector3.ProjectOnPlane(P.Velocity, Vector3.up) * 0.7f : Crowd(14) ?? Me;
                aim.y = 0;
                if (Physics.Raycast(aim + Vector3.up * 5, Vector3.down, out var h, 9, Layers.World, QueryTriggerInteraction.Ignore))
                    aim = h.point;
                var m = Object.Instantiate(G.exitRing, aim + Vector3.up * 0.04f, Quaternion.identity);
                m.transform.localScale = Vector3.one * 0.72f;
                m.SetActive(true);
                bombs.Add((aim, now + 1.15f, m));
            }
            for (int i = bombs.Count - 1; i >= 0; i--)
            {
                if (now < bombs[i].when) continue;
                var (at, _, mark) = bombs[i];
                bombs.RemoveAt(i);
                Object.Destroy(mark);
                Splat(at);
            }
            if (down >= Need)
                Win(900, "Голуби сдали всех. Заговор вели хлебные крошки.");
            else if (Left <= 0) Lose("Голуби улетели на совещание. Протокол засекречен.");
        }

        void Splat(Vector3 at)
        {
            var p = Stock.Make("Puddle", at + Vector3.up * 0.03f, Quaternion.Euler(0, Random.Range(0, 360), 0));
            if (p)
            {
                p.transform.localScale = new Vector3(1.3f, 0.7f, 1.3f);
                Object.Destroy(p, 7);
            }
            Fx.I.Dust(at + Vector3.up * 0.3f, 1.2f, 14, Color.white, 0.3f);
            Sfx.Play(Sfx.Splat, at, 0.9f, 1.3f);
            Hud.I?.Shout("ベチャッ！！", at + Vector3.up, 1.5f);
            foreach (var z in new List<Zombie>(G.Alive))
                if ((z.Spot - at).sqrMagnitude < 3)
                {
                    z.Blind(5);
                    Perks.Echo(z, 15, at + Vector3.up * 4, Style.Bullet, 4);
                }
            if ((Me - at).sqrMagnitude > 2.4f || P.Dead) return;
            if (P.Dodging)
            {
                Manga.I?.Cool();
                return;
            }
            P.Hurt(6, at);
            Say(Manga.Who.Mio, "Говорят, это к деньгам. Врут.");
        }

        public override void Stop()
        {
            foreach (var b in flock)
                if (b.t) Object.Destroy(b.t.gameObject);
            foreach (var b in bombs) Object.Destroy(b.mark);
        }
    }

    /// Half past six, the radio plays, the whole company stretches. Nobody asked the company.
    class Gym : Mess
    {
        static readonly string[] Count = { "いち！", "に！", "さん！", "し！" };
        float beat;
        int n;

        protected override void Start()
        {
            For(10);
            Voice("Радиогимнастика! Руки вверх. У кого остались, оба раза.");
            Sfx.Play(Sfx.Whistle, Me, 0.9f, 1);
        }

        public override void Step()
        {
            line = $"РАДИОГИМНАСТИКА: по уставу никто не сопротивляется  {Sec} с";
            share = Rest;
            foreach (var z in G.Alive) z.Exercise(0.4f);
            if (Time.time > beat)
            {
                beat = Time.time + 0.55f;
                Sfx.Play(Sfx.Taiko, Me, 0.55f, n % 4 == 0 ? 1.1f : 1.5f);
                if (G.Alive.Count > 0)
                {
                    var z = G.Alive[Random.Range(0, G.Alive.Count)];
                    Hud.I?.Shout(Count[n % 4], z.headBone.position + Vector3.up * 0.4f, 1.3f);
                }
                n++;
            }
            if (Left <= 0) Lose("Спасибо за внимание. Возвращаемся к поеданию.");
        }
    }

    /// Somebody forgot to pay for the gravity.
    class Moon : Mess
    {
        readonly Perk light = new Perk { kanji = "軽", jp = "無重力", name = "НЕВЕСОМОСТЬ", good = "Все летают.", bad = "Все летают.",
            tint = new Color(0.62f, 0.80f, 1), tune = t =>
        {
            t.gravity *= 0.24f;
            t.jump *= 1.15f;
        } };

        protected override void Start()
        {
            For(16);
            Perks.Add(light);
            Voice("Гравитация отключена за неуплату. Приносим извинения всем, у кого были ноги.");
            foreach (var z in new List<Zombie>(G.Alive))
                if (!z.Big && Random.value < 0.5f) z.Fall(Vector3.up * 3 + Random.insideUnitSphere, 1);
            Loose.Push(Me, 14, Vector3.up * 2.4f, 0.4f);
        }

        public override void Step()
        {
            line = $"НЕВЕСОМОСТЬ: подстреленные улетают  {Sec} с";
            share = Rest;
            if (Left <= 0) Lose("Платёж прошёл. Осторожно, потолок возвращается.");
        }

        public override void Stop() => Perks.Remove(light);
    }

    /// A wish doll of papier-mache, four metres tall. The wish was "strike".
    class Daruma : Mess
    {
        class Ball
        {
            public Transform t;
            public Vector3 dir;
            public float way, spin, y, vy;
            public readonly HashSet<Zombie> hit = new HashSet<Zombie>();
        }

        const float R = 1.35f, Pace = 9;
        readonly List<Ball> balls = new List<Ball>();
        int left = 4, struck;
        float next;

        protected override void Start()
        {
            next = Time.time + 1.2f;
            Voice("Кто-то загадал страйк. Дарума исполняет.");
        }

        public override void Step()
        {
            line = struck > 0 ? $"ДАРУМА КАТИТСЯ: сбито {struck}" : "ДАРУМА КАТИТСЯ: с дороги!";
            float dt = Time.deltaTime;
            if (left > 0 && Time.time > next)
            {
                next = Time.time + 3.4f;
                left--;
                // Down whatever is the longest alley she stands in.
                Vector3 dir = Vector3.forward, eye = new Vector3(Me.x, 1.4f, Me.z);
                float back = 0, most = 0;
                for (int i = 0; i < 8; i++)
                {
                    var d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
                    float Free(Vector3 w) => Physics.SphereCast(eye, 0.8f, w, out var h, 31, Layers.Walls, QueryTriggerInteraction.Ignore)
                        ? h.distance : 31;
                    float b = Free(-d), all = b + Free(d) + Random.value * 14;
                    if (b < 9 || all < most) continue;
                    most = all;
                    back = b;
                    dir = d;
                }
                var at = new Vector3(Me.x, 0, Me.z) - dir * Mathf.Max(8, back - 1)
                    + Vector3.Cross(Vector3.up, dir) * Random.Range(-1.2f, 1.2f);
                var g = Stock.Make("Daruma", at + Vector3.up * R, Quaternion.LookRotation(-dir));
                if (!g)
                {
                    over = true;
                    return;
                }
                g.AddComponent<Harm>().Set(R + 0.15f, 28, "ゴロン！！");
                balls.Add(new Ball { t = g.transform, dir = dir, y = R });
                Sfx.Play(Sfx.Rumble, at, 1, 1.4f);
                Hud.I?.Shout("ゴロゴロゴロ…", at + Vector3.up * 2.4f, 2.2f);
            }
            where = null;
            foreach (var b in balls)
            {
                if (!b.t) continue;
                float step = Pace * dt;
                b.way += step;
                b.vy -= 18 * dt;
                b.y += b.vy * dt;
                if (b.y < R)
                {
                    b.y = R;
                    if (b.vy < -2) Sfx.Play(Sfx.Land, b.t.position, 0.9f, 0.5f);
                    b.vy = b.vy < -2 ? -b.vy * 0.4f : 0;
                }
                Vector3 p = b.t.position + b.dir * step;
                p.y = b.y;
                b.t.position = p;
                b.t.Rotate(Vector3.Cross(Vector3.up, b.dir), step / R * Mathf.Rad2Deg, Space.World);
                if (Vector3.Dot(b.dir, Me - p) > 0) where = p + Vector3.up * 1.6f;
                foreach (var z in new List<Zombie>(G.Alive))
                {
                    Vector3 d = z.Core - p;
                    if (new Vector2(d.x, d.z).magnitude > R + 0.3f + z.Girth || d.y > R + 1 || !b.hit.Add(z)) continue;
                    struck++;
                    b.vy = 2.6f;
                    Perks.Echo(z, z.Big ? 300 : 130, p, Style.Shot, 60);
                    if (z.Alive && !z.Big) z.Fall(b.dir * 8 + Vector3.up * 4 + Random.insideUnitSphere * 2, 1.6f);
                    Hud.I?.Shout(b.hit.Count > 3 ? "ストライク！！" : "ドゴッ！", z.Core + Vector3.up * 0.5f, 1.7f);
                    Sfx.Play(Sfx.Splat, z.Core, 0.8f, 0.7f);
                }
                Cover.Smash(p + b.dir * 0.6f + Vector3.down * 0.7f, 1.1f, 999);
                Loose.Kick(new Vector3(p.x, 0, p.z) + b.dir * R * 0.7f, b.dir * Pace);
                if (Time.frameCount % 4 == 0)
                    Fx.I.Dust(new Vector3(p.x, 0.1f, p.z), 0.9f, 2, new Color(1, 0.96f, 0.92f, 0.8f), 0.35f);
                if (b.way < 62 && !Physics.Raycast(new Vector3(p.x, 1.4f, p.z), b.dir, R + 0.2f, Layers.Walls,
                    QueryTriggerInteraction.Ignore))
                    continue;
                Fx.I.Dust(p, 2, 16, new Color(1, 0.8f, 0.75f));
                Object.Destroy(b.t.gameObject);
            }
            balls.RemoveAll(b => !b.t);
            if (left > 0 || balls.Count > 0) return;
            if (struck >= 5)
                Win(150 * struck, "Страйк засчитан. Дарума закрашивает второй глаз.");
            else Lose("Дарума укатилась. Желание перенесено на следующий год.");
        }

        public override void Stop()
        {
            foreach (var b in balls)
                if (b.t) Object.Destroy(b.t.gameObject);
        }
    }

    /// Partly cloudy, with lunch.
    class Lunch : Mess
    {
        int drops = 18;
        float next;

        protected override void Start()
        {
            next = Time.time + 0.8f;
            Voice("Облачно, местами обед. Часть обеда просрочена.");
        }

        public override void Step()
        {
            line = "ДОЖДЬ ИЗ ОНИГИРИ: ловите ртом, не головой";
            share = drops / 18f;
            if (drops <= 0)
            {
                if (Time.time > next + 1.5f) Lose("Обед окончен. Чаевые в Японии не принимают.");
                return;
            }
            if (Time.time < next) return;
            next = Time.time + Random.Range(0.25f, 0.6f);
            drops--;
            Vector3 at = Ground(Me, 1.5f, 9) ?? Me;
            bool bad = drops % 4 == 0;
            int kind = bad ? 0 : Snack.Luck();
            var f = Flyer.Go(Rice.All[kind].model, at + Vector3.up * 13 + Vector3.left * 1.5f, new Vector3(1.5f, -13, 0), 5);
            f.damage = 30;
            f.radius = 0.5f;
            f.life = 3;
            f.spin = 300;
            f.trail = bad ? new Color(1, 0.4f, 0.3f, 1) : Rice.All[kind].tint;
            f.touch = z => z.Fall(Vector3.up * 1.5f, 1);
            f.end = p =>
            {
                if (bad)
                {
                    Boom.At(p + Vector3.up * 0.3f, 2.2f, 12, 90, 40, null);
                    return;
                }
                Sfx.Play(Sfx.Land, p, 0.8f, 0.9f);
                Fx.I.Dust(p, 0.7f, 8, new Color(1, 0.98f, 0.94f), 0.25f);
                Hud.I?.Shout("ぽてっ", p + Vector3.up * 0.4f, 1);
                Snack.Drop(p + Vector3.up * 0.3f, kind, 2);
            };
        }
    }

    /// Ten quiet seconds. Every shot is taxable.
    class Taxes : Mess
    {
        float quiet, spent = -9;
        int fines;

        protected override void Start()
        {
            For(22);
            spent = P.gun.LastShot;
            Voice("Налоговая проверка! Десять секунд без выстрелов. Клинки, рис и тележки не облагаются.");
        }

        public override void Step()
        {
            float shot = P.gun.Blade ? spent : P.gun.LastShot;
            if (shot > spent + 0.01f)
            {
                spent = shot;
                if (quiet > 0.3f)
                {
                    fines++;
                    G.Pay(-Mathf.Min(G.Yen, 300));
                    Hud.I?.Shout("課税！！  -¥300", P.Chest + Vector3.up * 0.4f, 1.6f);
                    Sfx.Play(Sfx.Coin, Me, 0.8f, 0.5f);
                }
                quiet = 0;
            }
            else quiet += Time.deltaTime;
            line = $"НАЛОГОВАЯ: не стреляйте ещё {Mathf.CeilToInt(Mathf.Max(0, 10 - quiet))} с";
            share = quiet / 10;
            if (quiet >= 10)
                Win(2500, "Нарушений не найдено. Инспектор плачет. Возврат налога ваш.");
            else if (Left <= 0) Lose(fines > 2 ? "Проверка окончена. Вас внесли в учебник." : "Проверка окончена. Вас запомнили.");
        }
    }

    /// Black and white, letterbox, three swordsmen. Gunpowder has not been invented yet.
    class Cinema : Mess
    {
        readonly List<Zombie> three = new List<Zombie>();
        ColorAdjustments look;
        UnityEngine.UI.Image top, bottom;
        float was;
        readonly Perk era = new Perk { kanji = "映", jp = "時代劇", name = "ЭПОХА САМУРАЕВ", good = "Клинки режут вдвое сильнее.",
            bad = "Порох ещё не изобрели.", tint = new Color(0.9f, 0.9f, 0.9f),
            struck = (Zombie z, ref Blow b, int part) => b.damage *= b.style == Style.Blade || b.style == Style.Knife ? 2 : 0.55f };

        protected override void Start()
        {
            For(34);
            G.Summon(ZombieKind.Samurai, 3, 9, three);
            if (three.Count == 0)
            {
                over = true;
                return;
            }
            var v = Object.FindAnyObjectByType<Volume>();
            if (v && v.profile.TryGet(out look))
            {
                was = look.saturation.value;
                look.saturation.Override(-100);
            }
            Perks.Add(era);
            if (Hud.I)
            {
                top = Hud.I.Bar(true);
                bottom = Hud.I.Bar(false);
            }
            Voice("Однажды, в эпоху без цвета, трое пришли за зарплатой.");
            Sfx.Play(Sfx.Taiko, Me, 1, 0.6f);
        }

        public override void Step()
        {
            three.RemoveAll(z => !z || !z.Alive);
            line = $"ЧЁРНО-БЕЛОЕ КИНО: осталось самураев {three.Count}. Клинки ×2  {Sec} с";
            share = Rest;
            if (three.Count > 0) where = three[0].Core + Vector3.up * 0.9f;
            if (three.Count == 0)
                Win(1200, "Конец фильма. Титры отменены, все актёры погибли.");
            else if (Left <= 0) Lose("Плёнка кончилась. Самураи остались без сценария.");
        }

        public override void Stop()
        {
            Perks.Remove(era);
            if (look) look.saturation.Override(was);
            if (top) Object.Destroy(top.gameObject);
            if (bottom) Object.Destroy(bottom.gameObject);
        }
    }

    /// By day somebody switches the sun off, at night somebody switches it on.
    class Eclipse : Mess
    {
        Light sun;
        Color colour, ambient;
        float power, night;
        bool dark;

        protected override void Start()
        {
            For(20);
            sun = RenderSettings.sun;
            if (!sun) sun = Object.FindAnyObjectByType<Light>();
            colour = sun.color;
            power = sun.intensity;
            ambient = RenderSettings.ambientLight;
            dark = !G.festival;
            night = G.festival ? 1 : 0;
            Shader.SetGlobalFloat("_StreetNight", 1 - night);
            sun.color = dark ? new Color(0.33f, 0.40f, 0.78f) : new Color(1, 0.955f, 0.89f);
            RenderSettings.ambientLight = dark ? new Color(0.16f, 0.17f, 0.34f) : new Color(0.45f, 0.55f, 0.7f);
            Fx.I.Flash(dark ? new Color(0.1f, 0.1f, 0.3f) : Color.white);
            Sfx.Play(Sfx.Slow, Me, 1, 0.8f);
            Voice(dark ? "Солнце отключили за неуплату. Зомби без начальства теряются."
                : "Кто-то включил солнце. Зомби забыли тёмные очки.");
            if (!dark)
                foreach (var z in G.Alive) z.Blind(5);
        }

        public override void Step()
        {
            line = dark ? $"СОЛНЦЕ ВЫКЛЮЧИЛИ: не стреляйте, и издалека вас не видно  {Sec} с"
                : $"СОЛНЦЕ ВКЛЮЧИЛИ: ослеплённые бегают  {Sec} с";
            share = Rest;
            bool loud = Time.time < P.gun.LastShot + 1.4f && !P.gun.Blade;
            foreach (var z in G.Alive)
                if (dark)
                {
                    if (!loud && (z.Spot - Me).sqrMagnitude > 36) z.Grope(0.4f);
                }
                else if (Random.value < 0.12f * Time.deltaTime) z.Blind(3);
            if (Left <= 0) Win(500, dark ? "Солнце оплачено до конца месяца." : "Солнце выключили. Извините за беспокойство.");
        }

        public override void Stop()
        {
            Shader.SetGlobalFloat("_StreetNight", night);
            if (!sun) return;
            sun.color = colour;
            sun.intensity = power;
            RenderSettings.ambientLight = ambient;
        }
    }
}
