using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Street
{
    /// A wave with a purpose: instead of "kill everybody" there is something to carry, to guard or to see home.
    /// The dead want it more than her, and they keep coming until it is done. A new errand is a class here and a row in 'all'.
    public abstract class Errand : Mess
    {
        public enum Kind { Shrine, Stand, Granny }

        static readonly Func<Errand>[] all = { () => new Shrine(), () => new Stand(), () => new Granny() };
        static int last = -1;
        public static int Won, Lost;

        public static Errand Any()
        {
            int k = Random.Range(0, all.Length);
            if (k == last) k = (k + 1 + Random.Range(0, all.Length - 1)) % all.Length;
            return Make((Kind)k);
        }

        public static Errand Make(Kind k)
        {
            last = (int)k;
            return all[last]();
        }

        /// What everybody is after, and how thick it is.
        public Transform bait;
        public float girth = 1;
        /// A short name for the corner of the screen.
        public abstract string Name { get; }
        /// How far along it is, 0..1.
        public abstract float Done { get; }
        public bool won;
        public float hp, most;
        protected float Health => Mathf.Clamp01(hp / most);
        public Vector3 At => bait ? bait.position : Me;
        protected float Far => Vector3.ProjectOnPlane(Me - At, Vector3.up).magnitude + Mathf.Max(0, Me.y - 3);
        protected float struckAt = -9;

        /// A zombie got its claws on it.
        public virtual void Struck(Zombie z, float damage)
        {
            hp -= damage;
            struckAt = Time.time;
            Sfx.Play(Sfx.Clang, At, 0.5f, 0.8f);
        }

        protected int Around(float r)
        {
            int n = 0;
            foreach (var z in G.Alive)
                if (!z.Fallen && Vector3.ProjectOnPlane(z.Spot - At, Vector3.up).sqrMagnitude < r * r && Mathf.Abs(z.Spot.y - At.y) < 2)
                    n++;
            return n;
        }

        protected void Finish(bool good, string text)
        {
            won = good;
            over = true;
            if (good)
                Won++;
            else Lost++;
            Voice(text);
            Sfx.Play(good ? Sfx.Chime : Sfx.Clang, Me, 0.9f, good ? 1 : 0.6f);
        }

        /// Walks on its own feet, over the ground only.
        protected static NavMeshAgent Walker(GameObject g, float speed, float radius)
        {
            var nav = g.AddComponent<NavMeshAgent>();
            nav.areaMask = Town.Ground;
            nav.speed = speed;
            nav.radius = radius;
            nav.height = 1.6f;
            nav.acceleration = 9;
            nav.angularSpeed = 160;
            nav.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            return nav;
        }

        protected static float Rest_(NavMeshAgent nav, Vector3 goal, float all)
        {
            float d = nav.hasPath && !nav.pathPending && !float.IsInfinity(nav.remainingDistance) ? nav.remainingDistance
                : Vector3.Distance(nav.transform.position, goal);
            return Mathf.Clamp01(1 - d / all);
        }

        /// Of these places the one that makes a decent walk: neither around the corner nor across the whole town.
        protected static Vector3 Decent(Vector3 from, float want, params Vector3[] places)
        {
            Vector3 best = places[0];
            float score = 1e9f;
            foreach (var p in places)
            {
                float d = Town.Walk(from, p, Town.Ground);
                if (d < 25 || Mathf.Abs(d - want) >= score) continue;
                score = Mathf.Abs(d - want);
                best = p;
            }
            return best;
        }

        protected static readonly Vector3 Temple = new Vector3(0, 0, -56), Market = new Vector3(-26, 0, 0),
            Station = new Vector3(37.5f, 0, 49.5f), Shore = new Vector3(0, 0, 57);

        // ---- the walking shrine
        /// Thirty porters are unavailable, so the shrine walks by itself, but only in company.
        class Shrine : Errand
        {
            public override string Name => "MIKOSHI";
            public override float Done => done;
            NavMeshAgent nav;
            Transform body;
            readonly Transform[] leg = new Transform[4];
            Vector3 goal, bodyAt;
            float length, done, phase, hopAt, hopY, shy, tilt;
            bool aloft;

            protected override void Start()
            {
                hp = most = 460;
                girth = 0.95f;
                var from = Town.Spot(Me, 5, 12, 0.9f, 60) ?? Town.Spot(Me, 5, 20, 0.4f, 60) ?? Vector3.zero;
                goal = Temple;
                if (Town.Walk(from, goal, Town.Ground) < 40) goal = Decent(from, 75, Shore, Market, Station);
                var g = Stock.Make("Mikoshi", from, Quaternion.LookRotation(Vector3.ProjectOnPlane(goal - from, Vector3.up)));
                bait = g.transform;
                body = bait.Find("Body");
                bodyAt = body.localPosition;
                for (int i = 0; i < 4; i++) leg[i] = bait.Find(new[] { "LegFL", "LegFR", "LegBL", "LegBR" }[i]);
                nav = Walker(g, 2, 0.6f);
                length = Mathf.Max(30, Town.Walk(from, goal, Town.Ground));
                nav.SetDestination(goal);
                hopAt = Time.time + 3;
                Fx.I.Glitter(from + Vector3.up, new Color(1, 0.85f, 0.35f), 50, 4);
                Sfx.Play(Sfx.Taiko, from, 1, 1);
                Voice("Носильщики микоси заболели. Смертельно. Храм идёт домой сам, но стесняется ходить один.");
                Hud.I?.Shout("わっしょい！！", from + Vector3.up * 2.6f, 2.4f);
            }

            public override void Step()
            {
                float now = Time.time, dt = Time.deltaTime, far = Far;
                int grab = Around(1.9f);
                nav.speed = aloft ? 3 : (far < 6.5f ? 2.15f : far < 11 ? 1.1f : 0) / (1 + 0.45f * grab);
                float v = nav.velocity.magnitude;
                phase += dt * (1.4f + v * 1.9f);
                float step = Mathf.Sin(phase * Mathf.PI);
                // The great heave: up it goes, and down on whoever stands around.
                if (!aloft && far < 7 && now > hopAt)
                {
                    aloft = true;
                    hopAt = now;
                    Hud.I?.Shout("わっしょい！！", At + Vector3.up * 2.7f, 1.8f);
                    Sfx.Play(Sfx.Taiko, At, 0.9f, 1.15f);
                }
                if (aloft)
                {
                    float u = (now - hopAt) / 0.62f;
                    hopY = 1.25f * 4 * u * (1 - u);
                    if (u >= 1)
                    {
                        aloft = false;
                        hopY = 0;
                        hopAt = now + (grab > 1 ? 3.2f : 4.6f);
                        Land();
                    }
                }
                tilt = Mathf.Lerp(tilt, now - struckAt < 0.3f ? 9 : 0, 10 * dt);
                shy = Mathf.MoveTowards(shy, far > 11 ? 1 : 0, dt * 2);
                body.localPosition = bodyAt + Vector3.up * (hopY + 0.05f * Mathf.Abs(step) * Mathf.Clamp01(v) - 0.20f * shy);
                body.localRotation = Quaternion.Euler(aloft ? -6 : 3 * step * Mathf.Clamp01(v), shy * 6 * Mathf.Sin(now * 9),
                    4 * Mathf.Sin(phase * Mathf.PI * 0.5f) + tilt * Mathf.Sin(now * 40));
                for (int i = 0; i < 4; i++)
                {
                    float w = Mathf.Sin(phase * Mathf.PI + (i == 0 || i == 3 ? 0 : Mathf.PI));
                    leg[i].localRotation = Quaternion.Euler(aloft ? 40 * Mathf.Sin(now * 22 + i) : 26 * w * Mathf.Clamp01(v), 0, 0);
                    leg[i].localPosition = new Vector3(leg[i].localPosition.x,
                        0.60f + hopY + 0.06f * Mathf.Max(0, w) * Mathf.Clamp01(v) - 0.20f * shy, leg[i].localPosition.z);
                }
                // She cannot stand inside it.
                Vector3 off = Vector3.ProjectOnPlane(Me - At, Vector3.up);
                if (off.magnitude < 0.95f && Mathf.Abs(Me.y - At.y) < 1.5f) P.Push(off.normalized * (30 * dt), 3);
                done = Rest_(nav, goal, length);
                share = Health;
                where = far > 9 ? At + Vector3.up * 2.4f : goal + Vector3.up * 2.2f;
                line = far > 11 ? "МИКОСИ СТЕСНЯЕТСЯ ИДТИ ОДИН: вернитесь к нему" : $"ДОНЕСТИ МИКОСИ: держитесь рядом   {done * 100:F0} %";
                if (hp <= 0)
                {
                    Gore.I.Burst(At + Vector3.up, Vector3.up, 20);
                    Fx.I.Glitter(At + Vector3.up, new Color(1, 0.8f, 0.3f), 80, 6);
                    Finish(false, "Микоси разобрали на сувениры. Боги просят перезвонить в будний день.");
                }
                else if (nav.hasPath && !nav.pathPending && nav.remainingDistance < 1.6f || Vector3.Distance(At, goal) < 1.8f)
                {
                    Hud.I?.Shout("奉納！！", At + Vector3.up * 2.8f, 3);
                    Fx.I.Glitter(At + Vector3.up * 1.4f, new Color(1, 0.9f, 0.4f), 120, 8);
                    Finish(true, "Микоси дома. Боги довольны и ненадолго включают молнию.");
                }
            }

            void Land()
            {
                Sfx.Play(Sfx.Land, At, 1, 0.6f);
                Fx.I.Ring(At, 0.4f, 2.7f, 0.3f, new Color(1, 0.88f, 0.5f));
                Fx.I.Dust(At, 1.6f, 10, new Color(1, 0.96f, 0.9f), 0.35f);
                for (int i = G.Alive.Count - 1; i >= 0; i--)
                {
                    if (i >= G.Alive.Count) continue;
                    var z = G.Alive[i];
                    Vector3 d = Vector3.ProjectOnPlane(z.Spot - At, Vector3.up);
                    if (d.magnitude > 2.5f + z.Girth * 0.5f || Mathf.Abs(z.Spot.y - At.y) > 1.5f) continue;
                    Perks.Echo(z, z.Low ? 130 : 48, At, Style.Shot, 50);
                    if (z.Alive && !z.Big) z.Fall(d.normalized * 5.5f + Vector3.up * 3.6f, 1.3f);
                }
                Loose.Push(At, 2.4f, Vector3.up * 3, 4);
            }

            public override void Stop()
            {
                if (bait) UnityEngine.Object.Destroy(bait.gameObject, won ? 5 : 0);
            }
        }

        // ---- the melonpan stand
        /// She only went out for one melonpan. This is the last stand that bakes them, and it bakes slowly.
        class Stand : Errand
        {
            public override string Name => "THE STAND";
            public override float Done => Mathf.Clamp01(1 - Rest);
            Transform body, flag;
            float lure, smoke;
            int warned;

            protected override void Start()
            {
                For(75);
                hp = most = 620;
                girth = 1.25f;
                var at = Town.Spot(Me, 5, 13, 1.7f, 80) ?? Town.Spot(Me, 4, 18, 1.2f, 80) ?? Town.Spot(Me, 3, 20, 0.5f, 60) ?? Me
                    + Vector3.forward * 4;
                var g = Stock.Make("Stand", at, Quaternion.LookRotation(Vector3.ProjectOnPlane(Me - at, Vector3.up)));
                bait = g.transform;
                body = bait.Find("Body");
                flag = body.Find("Flag");
                var o = g.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = Vector3.up * 1.2f;
                o.size = new Vector3(2.3f, 2.4f, 1.25f);
                o.carving = true;
                Fx.I.Dust(at, 2, 18, new Color(1, 0.95f, 0.85f));
                Sfx.Play(Sfx.Taiko, at, 1, 1);
                lure = Time.time + 16;
                Voice("Последний киоск с мелонпаном в городе. До готовности семьдесят пять секунд. Отстоять. В обоих смыслах.");
                Hud.I?.Shout("焼きたて！？", at + Vector3.up * 3.6f, 2.4f);
            }

            public override void Struck(Zombie z, float damage)
            {
                base.Struck(z, damage);
                Fx.I.Dust(z.Core + z.transform.forward * 0.5f, 0.4f, 4, new Color(0.9f, 0.8f, 0.6f), 0.2f);
                if (Random.value < 0.25f) Hud.I?.Shout("バリバリ！", At + Vector3.up * 2.6f, 1.3f);
            }

            public override void Step()
            {
                float now = Time.time, hurt = Mathf.Clamp01(1 - (now - struckAt) * 3);
                body.localRotation = Quaternion.Euler(2 * hurt * Mathf.Sin(now * 47), 0, hurt * 3 * Mathf.Sin(now * 38) + (1 - Health) * 7);
                float fear = Health < 0.45f ? 1 : 0;
                flag.localPosition = Vector3.Lerp(flag.localPosition, new Vector3(-0.45f, fear > 0 ? 1.05f : 0.42f, 0.05f),
                    5 * Time.deltaTime);
                flag.localRotation = Quaternion.Euler(0, 0, fear * 24 * Mathf.Sin(now * 9));
                if (now > smoke)
                {
                    smoke = now + 0.5f;
                    Fx.I.Dust(bait.TransformPoint(new Vector3(0.78f, 1.6f, 0.3f)), 0.15f, 2, new Color(1, 1, 1, 0.6f), 0.25f);
                }
                if (now > lure)
                {
                    lure = now + 18;
                    Snack.Drop(bait.TransformPoint(new Vector3(0, 1.4f, 0.9f)));
                    Hud.I?.Shout("試食どうぞ！", At + Vector3.up * 3, 1.6f);
                }
                if (warned == 0 && Health < 0.45f)
                {
                    warned = 1;
                    Voice("Продавец поднял белый флаг. Продавец всегда поднимает белый флаг. Держитесь.");
                }
                share = Health;
                where = Far > 8 ? At + Vector3.up * 3.6f : (Vector3?)null;
                line = $"ОТСТОЯТЬ КИОСК: мелонпан готов через {Sec} с";
                if (hp <= 0)
                {
                    Fx.I.Dust(At, 2.6f, 40, new Color(0.95f, 0.85f, 0.65f));
                    for (int i = 0; i < 5; i++) Snack.Drop(At + Vector3.up * 1.5f);
                    Finish(false, "Киоск пал. Мелонпан остался сырым. Как и сюжет этой серии.");
                }
                else if (Left <= 0)
                {
                    P.Heal(300);
                    Hud.I?.Shout("メロンパン！！！", P.Chest + Vector3.up * 0.8f, 3);
                    Fx.I.Glitter(At + Vector3.up * 2.4f, new Color(1, 0.9f, 0.45f), 90, 6);
                    Finish(true, "Мелонпан готов! Мио откусила один раз. Остальное унёс голубь. История продолжается.");
                }
            }

            public override void Stop()
            {
                if (!bait) return;
                if (!won)
                    UnityEngine.Object.Destroy(bait.gameObject);
                else UnityEngine.Object.Destroy(bait.gameObject, 25);
            }
        }

        // ---- somebody's grandmother
        /// She does not need help. She needs somebody to carry the conversation.
        class Granny : Errand
        {
            public override string Name => "GRANNY";
            public override float Done => done;
            NavMeshAgent nav;
            Transform body, head;
            readonly Transform[] arm = new Transform[2], foot = new Transform[2];
            Vector3 goal;
            float length, done, phase, chat, chatEnd, swingAt = -9, nextSwing, bored;
            string name;
            bool gone;
            float goneAt;

            static readonly string[] Talk = { "Внученька, ты кушала? Худая какая.",
                "Молодой человек, не сутультесь. И челюсть подберите.",
                "В моё время мертвецы здоровались.", "Подожди, я ключи проверю. Нет, утюг. Нет, ключи.",
                "А этот на соседа похож. Был.", "Не беги. Куда ты бежишь? Все там будем.", "Скидка на редьку до шести. Нам бы успеть." };
            static readonly string[] Bonk = { "近頃の若いもんは！！", "行儀が悪い！！", "めっ！！", "順番を守りな！！" };

            protected override void Start()
            {
                hp = most = 100;
                girth = 0.45f;
                var from = Town.Spot(Me, 4, 11, 0.5f, 60) ?? Vector3.zero;
                goal = Decent(from, 72, Temple, Market, Station, Shore);
                name = goal == Temple ? "ДО ХРАМА" : goal == Market ? "НА РЫНОК" : goal == Station ? "НА СТАНЦИЮ" : "К МОРЮ";
                var g = Stock.Make("Granny", from, Quaternion.LookRotation(Vector3.ProjectOnPlane(Me - from, Vector3.up)));
                bait = g.transform;
                body = bait.Find("Body");
                head = body.Find("Head");
                arm[0] = body.Find("ArmL");
                arm[1] = body.Find("ArmR");
                foot[0] = bait.Find("FootL");
                foot[1] = bait.Find("FootR");
                nav = Walker(g, 1.5f, 0.3f);
                length = Mathf.Max(25, Town.Walk(from, goal, Town.Ground));
                nav.SetDestination(goal);
                chat = Time.time + 9;
                Fx.I.Dust(from, 0.8f, 10, new Color(1, 0.96f, 0.92f), 0.3f);
                Sfx.Play(Sfx.Taiko, from, 1, 1.2f);
                Voice("Бабушке Умэ девяносто четыре. Ей нужно в другой конец города. Апокалипсис ей не мешает.");
                Hud.I?.Shout("ちょいとお嬢ちゃん", from + Vector3.up * 1.8f, 1.8f);
            }

            public override void Struck(Zombie z, float damage)
            {
                hp -= damage * 0.62f;
                struckAt = Time.time;
                nextSwing = Mathf.Min(nextSwing, Time.time + 0.25f);
            }

            public override void Step()
            {
                float now = Time.time, dt = Time.deltaTime, far = Far;
                if (gone)
                {
                    Leave(now);
                    return;
                }
                // Whoever comes too close gets the bag.
                Zombie close = null;
                float bd = 1.75f;
                foreach (var z in G.Alive)
                {
                    float d = Vector3.ProjectOnPlane(z.Spot - At, Vector3.up).magnitude - z.Girth * 0.5f;
                    if (d > bd || z.Out || Mathf.Abs(z.Spot.y - At.y) > 1.5f) continue;
                    bd = d;
                    close = z;
                }
                if (close && now > nextSwing && now > swingAt + 0.6f)
                {
                    swingAt = now;
                    nextSwing = now + 2.1f;
                    victim = close;
                    Sfx.Play(Sfx.Swing, At, 0.7f, 0.8f);
                }
                if (victim && now > swingAt + 0.22f) Hit();
                if (now > chat && !close && far < 9)
                {
                    chatEnd = now + 2.2f;
                    chat = now + Random.Range(10f, 15f);
                    Manga.I?.Say(Manga.Who.Granny, Talk[Random.Range(0, Talk.Length)], 1);
                }
                bool talks = now < chatEnd, fights = now < swingAt + 0.6f;
                nav.speed = talks || fights ? 0 : 1.7f;
                if (talks || fights) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 12 * dt);
                Vector3? face = fights && close ? close.Spot : talks ? Me : (Vector3?)null;
                if (face.HasValue)
                {
                    Vector3 d = Vector3.ProjectOnPlane(face.Value - At, Vector3.up);
                    if (d.sqrMagnitude > 0.01f)
                        bait.rotation = Quaternion.RotateTowards(bait.rotation, Quaternion.LookRotation(d), 420 * dt);
                }
                bored = far > 14 ? bored + dt : 0;
                if (far > 14)
                    hp -= 5 * dt;
                else if (far < 6 && !close) hp = Mathf.Min(most, hp + 3 * dt);
                Shuffle(now, dt, talks);
                done = Rest_(nav, goal, length);
                share = Health;
                where = far > 9 ? At + Vector3.up * 1.7f : goal + Vector3.up * 2;
                line = far > 14 ? "БАБУШКА СКУЧАЕТ: терпение кончается" : $"ПРОВОДИТЬ БАБУШКУ {name}   {done * 100:F0} %";
                if (hp <= 0)
                {
                    gone = true;
                    goneAt = now;
                    line = "";
                    where = null;
                    Hud.I?.Shout("もういい！！", At + Vector3.up * 1.9f, 2.4f);
                    Manga.I?.Say(Manga.Who.Granny, "Всё, сама дойду! Молодёжь!", 1);
                }
                else if (nav.hasPath && !nav.pathPending && nav.remainingDistance < 1.4f || Vector3.Distance(At, goal) < 1.6f)
                {
                    P.Fury.Add(1);
                    for (int i = 0; i < 4; i++) P.Toss.Found(i, 1);
                    Hud.I?.Shout("飴ちゃんあげる", At + Vector3.up * 1.9f, 2.4f);
                    Fx.I.Glitter(At + Vector3.up, new Color(1, 0.7f, 0.85f), 60, 4);
                    Finish(true, "Бабушка дома. В награду карамель. Срок годности: эпоха Сёва. Сил прибавилось подозрительно.");
                }
            }

            Zombie victim;

            void Hit()
            {
                var z = victim;
                victim = null;
                if (!z || !z.Alive) return;
                Vector3 d = Vector3.ProjectOnPlane(z.Spot - At, Vector3.up).normalized;
                Hud.I?.Shout(Bonk[Random.Range(0, Bonk.Length)], z.Core + Vector3.up * 0.7f, 1.9f);
                Sfx.Play(Sfx.Clang, z.Core, 0.9f, 0.7f);
                Fx.I.Sparks(z.Core, d);
                Perks.Echo(z, z.Big ? 220 : 110, At, Style.Shot, 80);
                if (z.Alive && !z.Big) z.Fall(d * 9.5f + Vector3.up * 5.5f, 1.8f);
                Loose.Push(z.Spot, 1, d * 6, 2);
            }

            void Shuffle(float now, float dt, bool talks)
            {
                float v = nav.velocity.magnitude;
                phase += v * dt * 2.6f;
                float s = Mathf.Sin(phase * Mathf.PI), hit = Mathf.Clamp01(1 - (now - struckAt) * 3), u = (now - swingAt) / 0.6f;
                bool swing = u < 1;
                float turn = swing ? u < 0.33f ? Mathf.Lerp(0, 70, u / 0.33f)
                    : Mathf.Lerp(70, -60, Mathf.SmoothStep(0, 1, (u - 0.33f) / 0.3f)) : 0;
                body.localRotation = Quaternion.Euler(2 * Mathf.Abs(s) - 8 * hit, turn, 3 * s + 6 * hit * Mathf.Sin(now * 40));
                body.localPosition = new Vector3(0, 0.50f + 0.012f * Mathf.Abs(s), 0);
                head.localRotation = Quaternion.Euler(talks ? -14 + 6 * Mathf.Sin(now * 11) : 4 * Mathf.Sin(now * 2.1f),
                    talks ? 0 : 10 * Mathf.Sin(now * 0.7f), 0);
                arm[0].localRotation = Quaternion.Euler(-16 * s, 0, 0);
                arm[1].localRotation = swing ? Quaternion.Euler(-95, 0, 40)
                    : Quaternion.Euler(12 * s + (talks ? 18 * Mathf.Sin(now * 6) : 0), 0, 0);
                for (int i = 0; i < 2; i++)
                {
                    float w = i == 0 ? s : -s;
                    foot[i].localPosition = new Vector3(foot[i].localPosition.x,
                        0.20f + 0.03f * Mathf.Max(0, Mathf.Cos(phase * Mathf.PI + i * Mathf.PI)) * Mathf.Clamp01(v),
                        0.09f * w * Mathf.Clamp01(v));
                }
            }

            /// It turns out she can run.
            void Leave(float now)
            {
                nav.speed = 13;
                nav.acceleration = 60;
                nav.angularSpeed = 900;
                Shuffle(now, Time.deltaTime, false);
                Fx.I.Dust(At, 0.4f, 2, new Color(1, 0.97f, 0.92f, 0.8f), 0.3f);
                if (now > goneAt + 2.2f) Finish(false, "Бабушка ушла без вас. Бежит быстрее электрички. Стыдно всем.");
            }

            public override void Stop()
            {
                if (bait) UnityEngine.Object.Destroy(bait.gameObject, won ? 6 : 0);
            }
        }
    }
}
