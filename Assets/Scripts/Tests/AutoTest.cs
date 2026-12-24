using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Street
{
    /// "Sakurahama.exe -batchmode -autotest <folder> [seconds]": a bot plays with no window and no sound,
    /// at a fixed 60 steps per second, saving screenshots, a log and how much the camera jumps.
    [DefaultExecutionOrder(10000)] public class AutoTest : MonoBehaviour
    {
        string dir;
        float shotAt = 1.2f, every = 3, end = 150, fireAt, turnAt, keepUntil;
        int n, frames, jumps, rigJumps;
        bool snap, healed, gallery;
        int heals, force = -1;
        float crouchAt = 9, jumpAt = 6, knifeAt, dodgeAt, shopAt;
        int dodges, perfects, furies, cans;
        float lastPerfect = -99;
        bool wasOn, shopped, night, gentle;
        int rounds;
        StreamWriter log;
        RenderTexture rt;
        Film film;
        Zombie target;
        Vector3 c0, c1, v0, v1, o0, o1, aim;
        float y0, y1, maxPos, maxAng, maxRig;
        UnityEngine.AI.NavMeshPath path;

        /// Poses instead of a fight: every weapon, every strike, every wound, from the side as well.
        public static bool Gallery;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-autotest");
            if (i < 0 || i + 1 >= a.Length) return;
            Controls.Auto = true;
            AudioListener.volume = 0;
            Time.captureDeltaTime = 1 / 60f;
            UnityEngine.Random.InitState(7);
            var t = new GameObject("AutoTest").AddComponent<AutoTest>();
            DontDestroyOnLoad(t.gameObject);
            t.dir = a[i + 1];
            t.path = new UnityEngine.AI.NavMeshPath();
            if (i + 2 < a.Length && float.TryParse(a[i + 2], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float e))
                t.end = e;
            t.healed = Array.IndexOf(a, "-healed") > 0;   // cannot die: checks that every wave and the exit work
            t.gallery = Array.IndexOf(a, "-gallery") > 0;
            Gallery = t.gallery;
            int f = Array.IndexOf(a, "-weapon");
            if (f > 0) t.force = int.Parse(a[f + 1]);   // one weapon all the way
            t.night = Array.IndexOf(a, "-night") > 0;
            t.gentle = Array.IndexOf(a, "-gentle") > 0;
            int rn = Array.IndexOf(a, "-rounds");
            if (rn > 0) t.rounds = int.Parse(a[rn + 1]);
            Directory.CreateDirectory(t.dir);
            t.log = new StreamWriter(Path.Combine(t.dir, "bot.log")) { AutoFlush = true };
            Application.logMessageReceived += (m, s, k) =>
            {
                if (k != LogType.Log) t.log.WriteLine($"[{k}] {m}\n{s}");
            };
        }

        bool Sees(Player p, Zombie z) => !Physics.Linecast(p.rig.transform.position, z.headBone.position, Layers.World);

        void Update()
        {
            float now = Time.timeSinceLevelLoad, dt = Time.deltaTime;
            frames++;
            var p = Player.I;
            var g = Game.I;
            if (gentle) System.Threading.Thread.Sleep(22);   // somebody is playing next to this
            if (!p || !g) return;
            if (night)
            {
                night = false;
                if (!g.festival)
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(1);
                    return;
                }
            }
            if (!rt)
            {
                rt = new RenderTexture(Film.On ? 1920 : 1600, Film.On ? 1080 : 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                if (Film.On && !film)
                {
                    film = gameObject.AddComponent<Film>();
                    film.dir = this.dir;
                }
                if (film) film.rt = rt;
                p.rig.cam.targetTexture = rt;
                var cv = FindAnyObjectByType<Hud>().GetComponent<Canvas>();
                if (cv)
                {
                    cv.renderMode = RenderMode.ScreenSpaceCamera;
                    cv.worldCamera = p.rig.cam;
                    cv.planeDistance = 0.1f;
                }
                aim = p.transform.position + Vector3.forward * 10;
            }
            if (gallery)
            {
                gallery = false;
                enabled = false;
                var room = new Showroom(this, rt, log);
                bool Has(string s) => Array.IndexOf(Environment.GetCommandLineArgs(), s) > 0;
                StartCoroutine(Has("-bodies") ? room.Bodies() : Has("-checks") ? room.Checks() : Has("-street") ? room.Street()
                    : Has("-map") ? room.Map() : Has("-toys") ? room.Toys() : Has("-new") ? room.Fresh() : room.Run());
                return;
            }
            foreach (var z in g.Alive) z.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;   // nothing is "visible" without a window

            if (g.State == Game.Phase.Shop)
            {
                Controls.aFit = false;
                foreach (int can in new[] { p.Hp < p.maxHp * 0.7f ? 0 : 2, 1, 4, 3, 5 })
                    if (UnityEngine.Random.value < 0.6f && Hud.I.Kiosk.Buy(can)) cans++;
                shopped = true;
                g.Show(Game.Phase.Play);
                return;
            }
            Controls.aDodge = Controls.aRage = Controls.aNext = Controls.aCrouch = false;
            Controls.aHold = Controls.aJump = Controls.aMelee = Controls.aFit = false;
            Controls.aGrab = Controls.aPin = false;
            Controls.aSlot = -1;
            Controls.aFire = Controls.aTurn = Controls.aReload = Controls.aSprint = false;
            Controls.aLook = Controls.aMove = Vector2.zero;
            // The errand comes first: too far from it, and the shooting has to wait.
            bool late = g.Job != null && Vector3.Distance(g.Job.At, p.transform.position) > 8;
            if (late) target = null;
            if (!late && (!target || !target.Alive || now > keepUntil))
            {
                target = null;
                float bd = 24;
                foreach (var z in g.Alive)
                {
                    float d = Vector3.Distance(z.Spot, p.transform.position);
                    if (d < bd && Sees(p, z))
                    {
                        bd = d;
                        target = z;
                    }
                }
                if (target) keepUntil = now + 1.2f;
            }
            Vector3 me = p.transform.position, goal;
            float dist = target ? Vector3.Distance(target.Spot, me) : 99;
            if (target)
                goal = target.Low ? target.Core : target.Big || target.GetInstanceID() % 3 == 0
                    ? target.bodies[target.Gone(6) ? 10 : 6].position : target.Spot + Vector3.up * 1.05f;   // every third one, and the boss, in the legs
            else
            {
                Vector3 to = g.exit.position;
                float bd = 1e9f;
                if (!g.ExitOpen)
                {
                    to = new Vector3(Mathf.Sin(now * 0.3f) * 2, 0, Mathf.Sin(now * 0.05f) * 30);
                    foreach (var z in g.Alive)
                    {
                        float d = Vector3.Distance(z.Spot, me);
                        if (d < bd)
                        {
                            bd = d;
                            to = z.Spot;
                        }
                    }
                    if (g.Resting && !shopped && g.Closest)
                    {
                        to = g.Closest.Front;
                        if (g.Near) Controls.aFit = true;
                    }
                }
                if (!g.ExitOpen) to = Tour(g, me, now) ?? to;
                goal = to;
                if (UnityEngine.AI.NavMesh.SamplePosition(me, out var h, 2, Town.Ground)
                    && UnityEngine.AI.NavMesh.SamplePosition(to, out var h2, 2, Town.Ground)
                    && UnityEngine.AI.NavMesh.CalculatePath(h.position, h2.position, Town.Ground, path) && path.corners.Length > 1)
                    goal = path.corners[1];
                goal += Vector3.up * 1.2f;
                Controls.aMove = Vector2.up;
                Controls.aSprint = g.ExitOpen;
            }
            aim = Vector3.Lerp(aim, goal, 1 - Mathf.Exp(-6 * dt));
            Vector3 dir = aim - p.rig.transform.position;
            float dy = Mathf.DeltaAngle(p.rig.yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg),
                dp = Mathf.DeltaAngle(p.rig.pitch, -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg),
                k = 1 - Mathf.Exp(-7 * dt), lim = 260 * dt;
            Controls.aLook = new Vector2(Mathf.Clamp(dy * k, -lim, lim), -Mathf.Clamp(dp * k, -lim, lim));
            Controls.aAim = target && dist > 7;
            if (target && Mathf.Abs(dy) < 3 && Mathf.Abs(dp) < 4 && dist < 17 && now > fireAt
                && (!p.gun.Reloading || p.gun.Ammo >= 3 || dist < 5))
            {
                Controls.aFire = true;
                fireAt = now + 0.75f;
            }
            if (target && dist < 4) Controls.aMove = new Vector2(0.3f, -1);
            if (p.Hp < 65 && g.kit.gameObject.activeSelf && (!target || dist > 3.5f)
                && UnityEngine.AI.NavMesh.SamplePosition(me, out var k0, 2, -1)
                && UnityEngine.AI.NavMesh.CalculatePath(k0.position, g.kit.transform.position, -1, path) && path.corners.Length > 1)
            {
                var w = Quaternion.Euler(0, -p.rig.yaw, 0) * Vector3.ProjectOnPlane(path.corners[1] - me, Vector3.up).normalized;
                Controls.aMove = new Vector2(w.x, w.z);
            }
            // A new weapon every wave, parts fitted as they come, a jump now and then, the knife at arm's length.
            int arm = force >= 0 ? force : (g.Wave + 2) % 4;
            if ((int)p.gun.kind != arm) Controls.aSlot = arm;
            if (g.Loose > 0 && now > shotAt - 1 && !p.Wire) Controls.aFit = true;
            if (!g.Resting)
                shopped = false;
            else if (shopped || !g.Closest || g.Break < 8) Controls.aNext = true;
            if (now > dodgeAt)
                foreach (var z in g.Alive)
                    if (z.Threatens(me, 0.22f) && UnityEngine.Random.value < 0.7f)
                    {
                        dodgeAt = now + 0.6f;
                        Controls.aDodge = true;
                        Controls.aMove = new Vector2(UnityEngine.Random.value < 0.5f ? -1 : 1, -0.4f);
                        dodges++;
                        break;
                    }
            int close = 0;
            foreach (var z in g.Alive)
                if (Vector3.Distance(z.Spot, me) < 8) close += z.Big ? 3 : 1;
            if (p.Fury.Full && close > 2) Controls.aRage = true;
            if (p.Fury.On && !wasOn) furies++;
            wasOn = p.Fury.On;
            if (p.LastPerfect != lastPerfect)
            {
                lastPerfect = p.LastPerfect;
                perfects++;
            }
            if (now > crouchAt)
            {
                crouchAt = now + (p.Crouched ? 6 : 1.4f);
                Controls.aCrouch = true;
            }
            if (now > jumpAt)
            {
                jumpAt = now + 7;
                Controls.aJump = true;
            }
            bool facing = target && Mathf.Abs(dy) < 25;
            if (p.gun.Blade && target)
            {
                Controls.aFire = false;
                Controls.aAim = false;
                Controls.aMove = dist > 1.5f ? Vector2.up : Vector2.zero;
                Controls.aSprint = dist > 5;
                Controls.aHold = facing && dist < p.gun.Reach + 0.2f;
            }
            else if (facing && p.gun.S.auto && Controls.aFire) Controls.aHold = true;
            if (p.gun.kind != WeaponKind.Shotgun) fireAt = Mathf.Min(fireAt, now + p.gun.Cycle * 1.2f);
            if (facing && dist < 1.45f && now > knifeAt && !p.gun.Blade)
            {
                knifeAt = now + 1.1f;
                Controls.aMelee = true;
            }
            Tricks(p, g, now, dist, facing);
            if (healed && p.Hp < 45)
            {
                p.Heal(60);
                heals++;
            }
            if (g.Threat(p.rig.yaw, out _, out float td) && td < 5 && dist > 5 && now > turnAt)
            {
                turnAt = now + 2;
                Controls.aTurn = true;
                target = null;
            }

            if (now > shotAt)
            {
                shotAt = now + every;
                snap = true;
                log.WriteLine($"t={now:F1} wave={g.Wave} left={g.Left} kills={g.Kills} yen={g.Yen} rage={p.Fury.Value:F2} boss={(g.Boss ? g.Boss.Hp : 0):F0} kinds={string.Concat(g.Alive.Select(z => z.kind.ToString()[0]))} hp={p.Hp:F0} draw={DrawCost():F1} gun={p.gun.kind} {string.Join("", p.gun.level)} ammo={p.gun.Ammo} state={g.State} down={g.Alive.Count(z => z.Fallen)} crawl={g.Alive.Count(z => z.Crawling)} event={(Trouble.I ? Trouble.I.Now.ToString() : "")} stage={g.Stage} job={g.Job?.Name} {g.Job?.Done:F2} {(g.Job != null ? g.Job.hp : 0):F0} pos={me} far={(g.Alive.Count > 0 && !target ? Vector3.Distance(g.Alive[0].Spot, me) : 0):F0} rigJumps={rigJumps} all={jumps}");
            }
            if (snap && Array.IndexOf(Environment.GetCommandLineArgs(), "-costs") > 0) log.WriteLine("  " + Costs());
            if (now > end || ((g.State == Game.Phase.Won || g.State == Game.Phase.Lost) && Time.unscaledTime > g.StateTime + 1))
            {
                log.WriteLine($"END {g.State} t={now:F0} wave={g.Wave} kills={g.Kills} yen={g.Yen} dodges={dodges} perfect={perfects} rage strikes={furies} cans={cans} record={Game.BestWave}/{Game.BestKills} heals={heals} draw={DrawCost():F1}ms frames={frames} legs={Zombie.Legs} arms={Zombie.Arms} falls={Zombie.Falls} crawls={Zombie.Crawls} pounces={Zombie.Pounces} vaults={Zombie.Vaults} throws={Zombie.Throws} trips={Zombie.Trips} covers broken={Cover.Broken} of {Cover.All.Count} events={Trouble.Count} ({string.Join(",", Trouble.Log)}) tandems={Zombie.Tandems} buddy fetched={Buddy.Fetched} tripped={Buddy.Tripped} served={Buddy.Served} slides={slides} throws of rice={pins} grabs={grabs} rides={rides} finishers={finishes} ladders={Climber.Climbs} wires={Zip.Rides}/{Zip.Kicks} stomps={Player.Stomps} dead climbed={Zombie.Climbs} hopped={Zombie.Hops} plunged={Zombie.Plunges} kicked={Ladder.Kicked} train={Crossing.Hits} forks={Fork.Taken} errands={Errand.Won}+/{Errand.Lost}- seen={string.Join("/", seen)} cards={Perks.Active.Count} camera with turning: {jumps} jumps over 1.5 cm, worst {maxPos * 100:F1} cm, {maxAng:F1} deg; rig alone: {rigJumps}, worst {maxRig * 100:F1} cm");
                enabled = false;
                if (rounds-- > 0)
                {
                    log.WriteLine("ROUND");
                    enabled = true;
                    rt = null;
                    target = null;
                    foreach (var f in GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                        if (f.FieldType == typeof(float) && f.Name.EndsWith("At")) f.SetValue(this, 0f);
                    if (rounds % 2 == 0)
                        g.Again();
                    else g.Travel();
                    return;
                }
                Application.Quit();
            }
        }

        float tourAt = 6, tourEnd, aloftAt, leapAt;
        Vector3? stop;
        bool pressing;
        readonly HashSet<Site> seen = new HashSet<Site>();

        /// Sightseeing between fights: up a ladder, along the roofs, down a wire, through the lanes and the squares.
        Vector3? Tour(Game g, Vector3 me, float now)
        {
            seen.Add(Town.At(me));
            var p = Player.I;
            if (p.Wire || Stunt.Now) return stop;
            if (g.Job != null) return Vector3.Distance(g.Job.At, me) > 4 ? g.Job.At : (Vector3?)null;
            if (Fork.Up)
            {
                var signs = FindObjectsByType<Fork>(FindObjectsSortMode.None);
                var s = signs[g.Kills % signs.Length];
                if (Vector3.Distance(s.transform.position, me) < 1.4f && Handle.Best) Controls.aFit = true;
                return s.transform.position;
            }
            if (g.Beacon.HasValue) return new Vector3(g.Beacon.Value.x, 0, g.Beacon.Value.z);
            bool aloft = me.y > 4;
            if (!aloft) aloftAt = now;
            if (aloft && now > aloftAt + 9)
            {
                // Long enough up here: off the edge towards the street.
                if (now > leapAt)
                {
                    leapAt = now + 0.9f;
                    Controls.aJump = true;
                }
                return new Vector3(0, 0, me.z);
            }
            if (now > tourAt && (!stop.HasValue || aloft))
            {
                tourAt = now + 28;
                tourEnd = now + 16;
                pressing = true;
                if (aloft)
                {
                    Zip z = null;
                    foreach (var q in FindObjectsByType<Zip>(FindObjectsSortMode.None))
                        if (Town.Walk(me, q.a + Vector3.down * 2.7f, Town.Ground) >= 0) z = q;
                    stop = z ? z.a + Vector3.down * 2.7f : (Vector3?)null;
                }
                else if (UnityEngine.Random.value < 0.6f)
                    stop = Ladder.All.Where(l => l.foot.y < 1).OrderBy(l =>
                        (l.foot - me).sqrMagnitude).Skip(UnityEngine.Random.Range(0, 2)).First().foot;
                else
                {
                    pressing = false;
                    stop = new[] { Town.Middle(Site.Market), Town.Middle(Site.Station), new Vector3(15.4f, 0, me.z),
                        new Vector3(-15.4f, 0, me.z) }[UnityEngine.Random.Range(0, 4)];
                }
            }
            if (!stop.HasValue) return null;
            Vector3 d = stop.Value - me;
            d.y = 0;
            if (now > tourEnd || d.magnitude < 0.9f)
            {
                if (pressing && d.magnitude < 1.4f && Handle.Best)
                {
                    Controls.aFit = true;
                    tourAt = now + (Handle.Best.GetComponent<Ladder>() ? 1.8f : 24);
                }
                stop = null;
            }
            return stop;
        }

        float slideAt = 12, pinAt = 8, pinUntil, grabAt = 5, rideAt = 15, rideUntil;
        int slides, pins, grabs, rides, finishes;

        /// Everything beyond shooting: rice, whatever lies about, the slide, the cart, finishers.
        void Tricks(Player p, Game g, float now, float dist, bool facing)
        {
            int near = 0;
            foreach (var z in g.Alive)
                if (target && Vector3.Distance(z.Spot, target.Spot) < 3.5f) near++;
            if (now < pinUntil)
                Controls.aPin = true;
            else if (p.Toss.Total > 0 && now > pinAt && facing && dist > 4.5f && dist < 14 && (near > 2 || target.Big))
            {
                pinAt = now + 5;
                pinUntil = now + 0.45f;
                pins++;
                if (UnityEngine.Random.value < 0.5f) p.Toss.Next(1);
            }
            if (now > grabAt && (p.Toss.Held ? facing && dist < 11 : p.Toss.Handy))
            {
                grabAt = now + (p.Toss.Held ? 2.5f : 0.5f);
                if (p.Toss.Held) grabs++;
                Controls.aGrab = true;
            }
            if (Controls.aSprint && now > slideAt)
            {
                slideAt = now + 5;
                slides++;
                Controls.aCrouch = true;
            }
            var cart = Cart.Ridden;
            if (cart)
            {
                Controls.aMove = Vector2.up;
                Controls.aFit = Controls.aDodge = Controls.aCrouch = Controls.aJump = false;
                if (now > rideUntil) Controls.aFit = true;
            }
            else if (now > rideAt && !g.Resting && Handle.Best && Handle.Best.GetComponent<Cart>())
            {
                rideAt = now + 20;
                rideUntil = now + 3.5f;
                Controls.aFit = true;
                rides++;
            }
            if (p.Finish.Victim() && now > knifeAt)
            {
                knifeAt = now + 1.5f;
                Controls.aMelee = true;
            }
            finishes = p.Finish.Count;
        }

        void LateUpdate()
        {
            var p = Player.I;
            if (!p || !Game.I) return;
            Measure(p, Time.timeSinceLevelLoad);
            if (snap)
            {
                snap = false;
                Canvas.ForceUpdateCanvases();
                p.rig.cam.Render();
                Snap($"shot_{n++:D2}_w{Game.I.Wave}");
            }
        }

        /// A smooth camera changes speed gradually; the change of speed between frames is what the eye sees as a jerk.
        void Measure(Player p, float now)
        {
            var c = p.rig.transform.position;
            var e = p.rig.transform.eulerAngles;
            float a = (c - 2 * c1 + c0).magnitude, r = Mathf.Abs(Mathf.DeltaAngle(y1, e.y) - Mathf.DeltaAngle(y0, y1));
            Vector3 v = p.rig.Pivot, o = p.rig.Offset;
            float b = (v - 2 * v1 + v0).magnitude + (o - 2 * o1 + o0).magnitude;
            v0 = v1;
            v1 = v;
            o0 = o1;
            o1 = o;
            if (now > 2 && Game.Playing && Time.timeScale == 1)
            {
                if (a > 0.015f) jumps++;
                maxRig = Mathf.Max(maxRig, b);
                if (b > 0.015f)
                {
                    rigJumps++;
                    if (b > 0.03f)
                        log.WriteLine($"  jump t={now:F2} {b * 100:F1}cm shot={Time.time - p.gun.LastShot:F2}s hurt={Time.time - p.LastHurt:F2}s aim={p.Aiming} y={p.transform.position.y:F2} {p.rig.Debug}");
                }
                maxPos = Mathf.Max(maxPos, a);
                maxAng = Mathf.Max(maxAng, r);
            }
            c0 = c1;
            c1 = c;
            y0 = y1;
            y1 = e.y;
        }

        /// Cost of drawing one full frame here, CPU and GPU together.
        float DrawCost()
        {
            var cam = Player.I.rig.cam;
            var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
            void Sync()
            {
                RenderTexture.active = rt;
                one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
            }
            cam.Render();
            Sync();
            var w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 60; i++)
            {
                cam.Render();
                Sync();
            }
            return (float)w.Elapsed.TotalMilliseconds / 60;
        }

        /// What the frame is spent on: draws it again with one group of things missing.
        string Costs()
        {
            var all = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled).ToList();
            var sun = FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            float full = DrawCost();
            string o = $"full={full:F1}";
            float Without(IEnumerable<Renderer> g)
            {
                var l = g.ToList();
                foreach (var r in l) r.enabled = false;
                float c = DrawCost();
                foreach (var r in l) r.enabled = true;
                return full - c;
            }
            bool Of(Renderer r, bool dead)
            {
                var z = r.GetComponentInParent<Zombie>();
                return z && z.Alive != dead;
            }
            var gib = all.Where(r => r.GetComponentInParent<Gib>()).ToList();
            var dead = all.Where(r => Of(r, true)).ToList();
            var live = all.Where(r => Of(r, false)).ToList();
            var her = all.Where(r => r.GetComponentInParent<Player>()).ToList();
            o += $" gibs({gib.Count})={Without(gib):F1} dead({dead.Count})={Without(dead):F1} live({live.Count})={Without(live):F1} her({her.Count})={Without(her):F1} street={Without(all.Except(gib).Except(dead).Except(live).Except(her)):F1}";
            sun.shadows = LightShadows.None;
            o += $" shadows={full - DrawCost():F1}";
            sun.shadows = LightShadows.Soft;
            Gore.I.enabled = false;
            o += $" full again={DrawCost():F1}";
            Gore.I.enabled = true;
            return o;
        }

        internal void Snap(string name)
        {
            if (film)
            {
                log.WriteLine($"film {Film.Frame} {name}");
                return;
            }
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
