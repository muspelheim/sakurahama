using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Street
{
    /// By day: title -> five waves -> the manager -> the shrine. At night: the festival, waves without end and a record.
    /// Holds the bag of found parts, the purse, and answers "where is the closest threat".
    public class Game : MonoBehaviour
    {
        public enum Phase { Title, Play, Paused, Bag, Shop, Cards, Won, Lost }
        public static Game I { get; private set; }
        public static bool Playing => I && I.State == Phase.Play;

        public Zombie[] prefabs;
        public Transform[] spawns;
        public Transform exit;
        public GameObject exitRing;
        public Pickup kit;
        public Loot[] parts;   // in PartKind order
        public GameObject[] junk;   // what can be thrown: cone, crate, bin, soda machine; then the parcel
        public int[] waveSizes = { 6, 10, 14, 18, 12 };
        public int maxAlive = 14;
        public bool festival;

        public Phase State { get; private set; } = Phase.Title;
        public int Wave { get; private set; }
        public int Left => toSpawn + alive.Count;
        public int Kills { get; private set; }
        public int Yen { get; private set; }
        public bool ExitOpen { get; private set; }
        public float StateTime { get; private set; }
        public IReadOnlyList<Zombie> Alive => alive;
        public Queue<Zombie> Corpses => corpses;
        /// How much of the wave is over.
        public float Progress => size == 0 ? 0 : 1 - Left / (float)size;
        public Zombie Boss { get; private set; }
        /// Seconds until the next wave, 0 while there is one.
        public float Break => Playing && Left == 0 && !ExitOpen && breakUntil > 0 && !Last ? Mathf.Max(0.01f, breakUntil - Time.time) : 0;
        public bool Resting => Break > 0;
        bool Last => !festival && Wave >= waveSizes.Length;
        bool BossWave => festival ? Wave % 5 == 0 : Last;

        static bool skipTitle;
        readonly List<Zombie> alive = new List<Zombie>();
        readonly Queue<Zombie> corpses = new Queue<Zombie>();
        Vendor[] vendors = new Vendor[0];
        int toSpawn, dry, spawned, size, burst;
        Transform cluster;
        float nextSpawn, breakUntil, stopFor, slowTo = 1, slowUntil = -9, pace = 1;
        readonly HashSet<ZombieKind> met = new HashSet<ZombieKind>();

        /// Found but not fitted yet, by PartKind; 'fresh' remembers the order.
        public readonly int[] Bag = new int[4];
        readonly List<PartKind> fresh = new List<PartKind>();
        public int Loose => fresh.Count;
        public PartKind Newest => fresh[fresh.Count - 1];
        public static readonly string[] PartNames = { "BARREL", "SPRING", "MAGAZINE", "GRIP" },
            PartEdge = { "WHETSTONE", "LIGHT GUARD", "LONG BLADE", "HILT WRAP" };
        public static string NameOf(PartKind k, Weapon w) => (w.Blade ? PartEdge : PartNames)[(int)k];

        public static int BestWave => Save.I.bestWave;
        public static int BestKills => Save.I.bestKills;
        public bool Record { get; private set; }

        void Awake()
        {
            I = this;
            Time.timeScale = 1;
            Perks.Clear();
            int P = Layers.Player, E = Layers.Enemy, R = Layers.Ragdoll, D = Layers.Debris, F = Layers.Fallen;
            foreach (var (a, b) in new[] { (P, E), (P, R), (P, D), (E, E), (E, R), (E, D), (E, 0), (R, R), (R, D), (D, D), (F, P), (F, E),
                (F, R), (F, F) })
                Physics.IgnoreLayerCollision(a, b);
            exitRing.SetActive(false);
            kit.gameObject.SetActive(false);
            UnityEngine.AI.NavMesh.SetAreaCost(Town.Climb, 2);
            UnityEngine.AI.NavMesh.SetAreaCost(Town.Hop, 1.5f);
            Shader.SetGlobalFloat("_StreetNight", festival ? 1 : 0);
            Shader.SetGlobalFloat("_StreetStage", 0);
            gameObject.AddComponent<Trouble>();
        }

        void Start()
        {
            vendors = FindObjectsByType<Vendor>(FindObjectsSortMode.None);
            if (AutoTest.Gallery) return;
            if (skipTitle || Controls.Auto)
                Begin();
            else Lock(false);
            skipTitle = false;
        }

        static void Lock(bool on)
        {
            if (Controls.Auto) return;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        void Go(Phase p)
        {
            State = p;
            StateTime = Time.unscaledTime;
        }

        void Begin()
        {
            Go(Phase.Play);
            Lock(true);
            Company();
            Save.I.shifts++;
            Yen = Save.I.StartYen;
            Player.I.Toss.Found(0, 2 + Save.I.Rank);
            if (Save.I.Rank >= 3) Found((PartKind)Lucky());
            NextWave();
            hintAt = Time.time + 6;
            if (Save.I.Rank >= 5) cardsAt = Time.time + 1.5f;
        }

        /// Somebody walks along with her. At night the shop comes too.
        public void Company()
        {
            Buddy.Call(festival);
            vendors = FindObjectsByType<Vendor>(FindObjectsSortMode.None);
        }

        float hintAt = -1;
        int hint;
        static readonly string[] Hints = { "1  2   or   MOUSE WHEEL     change weapon",
            "CTRL     dodge: in the last moment it slows time",
            "C     crouch behind a cover: aiming brings you up",
            "Shoot the legs: whoever has none, crawls", "Kills fill the rage bar     X     unleash it" };

        /// For the test bot: one zombie on the spot, standing.
        public Zombie Pose(int i, Vector3 at, ZombieKind k)
        {
            var z = Create(k, at, Player.I.transform.position, i);
            return z;
        }

        /// For the test bot: show a screen without playing.
        public void Show(Phase p)
        {
            State = p;
            Time.timeScale = p == Phase.Bag || p == Phase.Shop || p == Phase.Cards ? 0 : 1;
        }

        public void Pay(int yen)
        {
            Yen += yen;
            if (yen > 0) Save.I.yen += yen;
        }

        public void Forget() => met.Clear();

        /// The other map.
        public void Travel()
        {
            Save.Write();
            int n = SceneManager.sceneCountInBuildSettings;
            if (n > 1) SceneManager.LoadScene((SceneManager.GetActiveScene().buildIndex + 1) % n);
        }

        public void Again()
        {
            skipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Update()
        {
            Clock.Tick(State == Phase.Play);
            switch (State)
            {
                case Phase.Title:
                    if (!Hud.I || Hud.I.Cards == null) return;
                    Hud.I.Cards.Browse(true);
                    Player.I.Arm(Hud.I.Cards.Pick);
                    if (Controls.Map || Hud.I.MapClicked)
                    {
                        Travel();
                        return;
                    }
                    if (Controls.Confirm) Begin();
                    return;
                case Phase.Bag:
                    Hud.I.Cards.Browse(false);
                    if (Controls.Fit || Controls.Enter || (Controls.Click && Hud.I.Cards.Over)) Hud.I.Cards.Install();
                    if (Controls.Bag || Controls.Pause)
                    {
                        Hud.I.Cards.Finish();
                        Resume();
                        Player.I.Equip(Hud.I.Cards.Pick == 0 ? 0 : Player.Heavy);
                    }
                    return;
                case Phase.Shop:
                    if (Hud.I.Kiosk.Browse()) Resume();
                    return;
                case Phase.Cards:
                    if (Hud.I.Draft.Browse()) Resume();
                    return;
                case Phase.Paused:
                    if (Controls.Pause || Controls.Confirm) Resume();
                    return;
                case Phase.Won:
                case Phase.Lost:
                    if (Time.unscaledTime > StateTime + 1.6f)
                    {
                        if (Controls.Map)
                            Travel();
                        else if (Controls.Confirm) Again();
                    }
                    return;
            }
            if (Controls.Pause)
            {
                Halt(Phase.Paused);
                return;
            }
            if (Controls.Bag && !Stunt.Now)
            {
                Halt(Phase.Bag);
                Hud.I.Cards.Open(Player.I.HeldSlot, Loose > 0 ? (int)Newest : 0);
                return;
            }
            Flow();
            Perks.Tick();
            if (cardsAt > 0 && Time.time > cardsAt && !Stunt.Now && !Player.I.Dead)
            {
                cardsAt = 0;
                Offer();
                if (State != Phase.Play) return;
            }
            var stand = Near;
            if (Controls.Fit && !Stunt.Now)
            {
                var grip = Handle.Best;
                if (Player.I.Wire)
                    Player.I.LetGo(2);
                else if (Cart.Ridden)
                    Cart.Ridden.Off();
                else if (grip)
                    grip.use();
                else if (!stand)
                    QuickFit();
                else if (Resting)
                {
                    Halt(Phase.Shop);
                    Hud.I.Kiosk.Open(stand);
                    return;
                }
                else Manga.I?.Say(Manga.Who.Machine, "Обслуживаем только живых. Сначала разберитесь с очередью.", 1);
            }
            if (hintAt > 0 && Time.time > hintAt)
            {
                Hud.I?.Toast(Hints[hint++]);
                hintAt = hint < Hints.Length ? Time.time + 9 : -1;
            }

            if (AutoTest.Gallery) return;
            if (toSpawn > 0 && Time.time > nextSpawn && alive.Count < (festival ? Mathf.Min(maxAlive, 6 + Wave * 2) : maxAlive))
            {
                // In packs with a breath in between, not one by one.
                if (burst <= 0)
                {
                    burst = Random.Range(2, 4 + Mathf.Min(4, Wave / 2));
                    cluster = null;
                }
                Spawn();
                burst--;
                nextSpawn = Time.time + (burst > 0 ? Random.Range(0.15f, 0.45f) : alive.Count < 3 ? 0.6f
                    : Random.Range(1.8f, 3.6f) * (festival ? Mathf.Lerp(1, 0.45f, Wave / 15f) : 1));
            }
            if (Left == 0 && !ExitOpen)
            {
                if (breakUntil == 0)
                {
                    breakUntil = Time.time + (Last ? 6 : Rest);
                    Save.I.waves++;
                    Save.Write();
                    if (!Last)
                    {
                        for (int i = 0; i < 2; i++) DropPart(null);
                        cardsAt = Time.time + 2.2f;
                        Manga.I?.Interlude(Wave, vendors.Length > 0);
                    }
                }
                else if (Time.time > breakUntil || Resting && Controls.Next && cardsAt == 0 && breakUntil - Time.time < Rest - 1)
                {
                    if (!Last)
                        NextWave();
                    else
                    {
                        ExitOpen = true;
                        exitRing.SetActive(true);
                        Sfx.Play(Sfx.Chime, Player.I.transform.position, 0.7f, 0.8f);
                    }
                }
            }
            if (ExitOpen && Vector3.Distance(Player.I.transform.position, exit.position) < 2.4f)
            {
                Calm();
                Go(Phase.Won);
                Lock(false);
                Save.I.wins++;
                Save.Write();
                Sfx.Play(Sfx.Chime, exit.position, 0.9f, 1);
            }
        }

        float cardsAt;
        static float Rest => 30 * Perks.Now.rest;

        /// Three cards on the table. True = there is something to choose from.
        public bool Offer()
        {
            var hand = Cards.Deal(Wave % 2 == 1 || Random.value < 0.5f);
            if (hand.Count == 0 || Hud.I == null || AutoTest.Gallery) return false;
            Halt(Phase.Cards);
            Hud.I.Draft.Open(hand);
            return true;
        }

        void OnApplicationQuit() => Save.Write();

        void Halt(Phase p)
        {
            Time.timeScale = 0;
            stopFor = 0;
            Go(p);
            Lock(false);
        }

        void Resume()
        {
            Time.timeScale = pace;
            Go(Phase.Play);
            Lock(true);
        }

        void Calm()
        {
            stopFor = 0;
            slowUntil = -9;
            pace = 1;
            Time.timeScale = 1;
            Clock.Haste = 1;
        }

        /// One place decides how fast the world runs: the rage strike, a perfect dodge, or the bite of a blade.
        void Flow()
        {
            var f = Stunt.Now;
            if (f)
            {
                pace = Time.timeScale = f.World;
                Clock.Haste = 1;
                stopFor = 0;
                return;
            }
            float want = Clock.Field < slowUntil ? slowTo : 1;
            pace = Mathf.MoveTowards(pace, want, Clock.Delta * (want < pace ? 9 : 2));
            stopFor -= Clock.Delta;
            Time.timeScale = stopFor > 0 ? Mathf.Min(pace, 0.12f) : pace;
            Clock.Haste = Mathf.Clamp(0.78f / pace, 1, 4);
        }

        public void Slow(float scale, float seconds)
        {
            slowTo = scale;
            slowUntil = Clock.Field + seconds;
        }

        /// 0 = normal, 1 = deep in slow motion.
        public float Slowness => Playing ? Mathf.InverseLerp(1, 0.25f, pace) : 0;

        /// A short freeze when an edge bites: only blades, never the camera of a shooter.
        public void Stop(float seconds)
        {
            if (State == Phase.Play) stopFor = Mathf.Max(stopFor, seconds);
        }

        /// The soda machine within arm's reach.
        public Vendor Near
        {
            get
            {
                Vector3 me = Player.I.transform.position;
                foreach (var v in vendors)
                    if (Vector3.Distance(v.Front, me) < 1.5f) return v;
                return null;
            }
        }
        public Vendor Closest
        {
            get
            {
                Vector3 me = Player.I.transform.position;
                return vendors.OrderBy(v => (v.Front - me).sqrMagnitude).FirstOrDefault();
            }
        }

        void NextWave()
        {
            Wave++;
            toSpawn = festival ? Mathf.Min(5 + Wave * 3, 45) : waveSizes[Wave - 1];
            spawned = 0;
            size = toSpawn;
            burst = 0;
            breakUntil = 0;
            int fixedUp = 0;
            foreach (var c in Cover.All.ToArray())
                if (!c.Whole && Vector3.Distance(c.Middle, Player.I.transform.position) > 1.7f)
                {
                    c.Restore();
                    fixedUp++;
                }
            Trouble.I.Plan(Wave, festival, BossWave);
            if (fixedUp > 2) StartCoroutine(Repaired());
            nextSpawn = Time.time + 0.8f;
            if (Wave > 1)
            {
                Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.9f, 1);
                Player.Might = overtime;
                overtime = 1;
            }
            Manga.I?.Episode(Wave, festival);
            Perks.Wave(Wave);
            if (!AutoTest.Gallery)
            {
                Trap.Restock(Mathf.Min(3 + Wave, 7));
                Cart.Restock(2);
            }
            if (!kit.gameObject.activeSelf) kit.Place();
            if (BossWave && !AutoTest.Gallery)
            {
                Zombie.Casting = festival ? (Lord)(Wave / 5 % Role.Count) : Lord.Manager;
                Boss = Create(ZombieKind.Boss, new Vector3(0, 0, exit.position.z + 4.2f), Vector3.zero, Mathf.Min(2, prefabs.Length - 1));
                toSpawn = Mathf.Min(toSpawn, 22);
                size = toSpawn + 1;
                if (festival) Boss.Wake();
            }
        }

        IEnumerator Repaired()
        {
            yield return new WaitForSeconds(5);
            Manga.I?.Say(Manga.Who.Voice, "Дорожная служба Сакурахамы уже всё починила. Она быстрее зомби.", 1);
        }

        float overtime = 1;
        /// Bought between the waves, drunk for the next one.
        public void Overtime() => overtime = 1.5f;
        public bool HasOvertime => overtime > 1;

        static readonly ZombieKind[] Debut = { ZombieKind.Walker, ZombieKind.Walker, ZombieKind.Spitter, ZombieKind.Bomber,
            ZombieKind.Samurai };

        ZombieKind Choose()
        {
            int w = festival ? Wave + (Wave < 3 ? 1 : 2) : Wave;
            if (!festival && spawned == 2 && w < Debut.Length && Debut[w] != ZombieKind.Walker) return Debut[w];
            var odds = new float[Breed.Count];
            for (int i = 0; i < odds.Length; i++)
            {
                var b = Breed.Of((ZombieKind)i);
                odds[i] = alive.Count(z => (int)z.kind == i) >= b.most ? 0 : b.Odds(w);
            }
            float r = Random.value * odds.Sum();
            for (int i = 0; i < odds.Length; i++)
            {
                r -= odds[i];
                if (r <= 0 && odds[i] > 0) return (ZombieKind)i;
            }
            return ZombieKind.Walker;
        }

        void Spawn()
        {
            Vector3 me = Player.I.transform.position;
            var k = Choose();
            float r = Random.value;
            toSpawn--;
            spawned++;
            if (Wave >= 2 && r < (me.y > 4 ? 0.4f : 0.15f) && k != ZombieKind.Bomber && k != ZombieKind.Spitter && Drop(me, k))
                return;
            if (!cluster) cluster = Gate(me, 13);
            var o = Random.insideUnitCircle * 1.4f;
            var pos = cluster.position + new Vector3(o.x, 0, o.y);
            pos = Reachable(pos, me) ?? Reachable(cluster.position, me) ?? cluster.position;
            var z = Create(k, pos, me, Random.Range(0, prefabs.Length));
            if (Wave >= 3 && k == ZombieKind.Walker && toSpawn > 0 && Random.value < 0.12f)
            {
                toSpawn--;
                spawned++;
                Zombie.Pair(z, Create(k, pos, me, Random.Range(0, prefabs.Length)));
            }
            else if (Wave >= 2 && k == ZombieKind.Walker && Random.value < 0.09f) z.Maim();
        }

        /// An alley to come from: not too close, not too far, rather behind her back.
        Transform Gate(Vector3 me, float min)
        {
            Transform best = null;
            float score = -1;
            Vector3 look = Player.I.rig.Forward;
            foreach (var s in spawns)
            {
                float d = Vector3.Distance(s.position, me);
                if (d < min) continue;
                float v = Random.value + (d < 42 ? 0.6f : 0) + (Vector3.Dot(look, s.position - me) < 0 ? 0.25f : 0);
                if (v > score)
                {
                    score = v;
                    best = s;
                }
            }
            return best ? best : spawns[Random.Range(0, spawns.Length)];
        }

        /// One falls off a roof near her, lies there for a moment and gets up.
        public Zombie Drop(Vector3 me, ZombieKind k)
        {
            // She is up there herself: the crows bring one.
            if (me.y > 4 && Town.Spot(me, 6, 15, 0.3f, 16, false) is Vector3 roof && roof.y > 4)
            {
                var c = Create(k, roof, me, Random.Range(0, prefabs.Length));
                c.DropIn(Random.Range(5f, 7f), new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)));
                Hud.I?.Shout("カラス便", roof + Vector3.up * 3, 1.6f);
                return c;
            }
            for (int i = 0; i < 4; i++)
            {
                if (!Town.Edge(me, out var at, out var way) || (new Vector3(at.x, me.y, at.z) - me).magnitude < 3.5f) continue;
                if (!(Reachable(new Vector3(at.x, 0.1f, at.z), me) is Vector3 p)) continue;
                var z = Create(k, p, me, Random.Range(0, prefabs.Length));
                z.DropIn(at.y - p.y + 0.1f, way * Random.Range(1.2f, 2.8f) + new Vector3(0, 0.5f, Random.Range(-1f, 1f)));
                return z;
            }
            return null;
        }

        /// A rush hour: everybody out of the same alley.
        public void Pack(int n, List<Zombie> into)
        {
            Vector3 me = Player.I.transform.position;
            var s = Gate(me, 11);
            for (int i = 0; i < n; i++)
            {
                var o = Random.insideUnitCircle * 1.6f;
                var at = Reachable(s.position + new Vector3(o.x, 0, o.y), me) ?? Reachable(s.position, me) ?? s.position;
                var z = Create(i % 4 == 3 ? ZombieKind.Runner : ZombieKind.Walker, at, me, Random.Range(0, prefabs.Length));
                z.Hurry();
                into.Add(z);
            }
        }

        /// Somebody in particular, in a ring around her.
        public void Summon(ZombieKind k, int n, float far, List<Zombie> into)
        {
            Vector3 me = Player.I.transform.position;
            for (int i = 0; i < n; i++)
                for (int t = 0; t < 14; t++)
                {
                    var o = Quaternion.Euler(0, Player.I.rig.yaw + (i - (n - 1) / 2f) * 50 + Random.Range(-30f, 30f) * t / 4,
                        0) * Vector3.forward * Mathf.Lerp(far, far * 0.6f, t / 14f);
                    if (!(Reachable(me + o, me) is Vector3 p)) continue;
                    var z = Create(k, p, me, Random.Range(0, prefabs.Length));
                    Fx.I.Dust(p, 1.4f, 10, new Color(0.9f, 0.88f, 0.95f));
                    into.Add(z);
                    break;
                }
        }

        /// The golden employee starts within sight, or it would not be fair.
        public Zombie Runaway()
        {
            Vector3 me = Player.I.transform.position;
            if (!(Town.Spot(me, 9, 15, 0.4f, 40) is Vector3 p)) return null;
            var z = Create(ZombieKind.Walker, p, me, Random.Range(0, prefabs.Length));
            z.Gild();
            Fx.I.Glitter(p + Vector3.up, new Color(1, 0.88f, 0.35f), 40, 4);
            return z;
        }

        /// For the gallery: this one is the boss.
        public void Crown(Zombie z) => Boss = z;

        /// The director's way out: down on a golden parachute, then away as fast as he can.
        public void Eject(Vector3 at, Vector3 way)
        {
            var spot = Reachable(new Vector3(at.x, 0, at.z) + way * 5,
                Player.I.transform.position) ?? Reachable(new Vector3(at.x, 0, at.z), Player.I.transform.position);
            if (!(spot is Vector3 p)) return;
            var z = Create(ZombieKind.Walker, p, p + way, Mathf.Min(2, prefabs.Length - 1));
            z.Gild();
            z.Glide(at, p, 4.5f);
            Payoff.On(z);
        }

        public void Gift(Vector3 at) => DropPart(at);

        /// Leaves the street alive.
        public void Dismiss(Zombie z)
        {
            if (!z || !alive.Remove(z)) return;
            Destroy(z.gameObject);
        }

        Zombie Create(ZombieKind k, Vector3 at, Vector3 look, int who)
        {
            var d = Vector3.ProjectOnPlane(look - at, Vector3.up);
            var z = Instantiate(prefabs[who], at, d == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(d));
            z.Spawn(k, Wave);
            alive.Add(z);
            return z;
        }

        /// The manager calls the staff.
        public void Reinforce(int n, Vector3 at)
        {
            for (int i = 0; i < n; i++)
            {
                var o = Quaternion.Euler(0, i * 360f / n + 30, 0) * Vector3.forward * 3.4f;
                if (Reachable(at + o, Player.I.transform.position) is Vector3 p)
                {
                    Create(i % 3 == 2 ? ZombieKind.Runner : ZombieKind.Walker, p, Player.I.transform.position,
                        Random.Range(0, prefabs.Length));
                    Fx.I.Dust(p, 1.6f, 9, new Color(0.9f, 0.86f, 0.95f));
                }
            }
        }

        static UnityEngine.AI.NavMeshPath probe;

        static Vector3? Reachable(Vector3 from, Vector3 to)
        {
            const int all = UnityEngine.AI.NavMesh.AllAreas;
            probe ??= new UnityEngine.AI.NavMeshPath();
            if (!UnityEngine.AI.NavMesh.SamplePosition(from, out var a, 1.5f, all)
                || !UnityEngine.AI.NavMesh.SamplePosition(to, out var b, 2, all))
                return null;
            return UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, all, probe)
                && probe.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? a.position : (Vector3?)null;
        }

        /// Three kinds of luck: what is worn least comes first, so no weapon gets four magazines in a row.
        void DropPart(Vector3? at)
        {
            int k = Lucky();
            Loot l = Instantiate(parts[k]);
            if (at.HasValue)
                l.Toss(at.Value);
            else l.Place();
        }

        public int Lucky()
        {
            int k = 0;
            float best = 9;
            for (int i = 0; i < 4; i++)
            {
                float have = Bag[i] + 0.4f * (Player.I.Carried(0).level[i] + Player.I.Carried(1).level[i]) + Random.value * 1.4f;
                if (have < best)
                {
                    best = have;
                    k = i;
                }
            }
            return k;
        }

        public void Found(PartKind k)
        {
            Bag[(int)k]++;
            fresh.Add(k);
            Sfx.Play(Sfx.Pick, Player.I.transform.position, 0.7f, 1);
            var g = Player.I.gun;
            Hud.I?.Toast(g.level[(int)k] < Weapon.MaxLevel ? $"FOUND  {NameOf(k, g)}     E  fit into {g.S.name}"
                : $"FOUND  {NameOf(k, g)}     TAB  weapons");
        }

        /// E in the fight: the newest part that still fits goes into the weapon in her hands.
        public void QuickFit()
        {
            for (int i = fresh.Count - 1; i >= 0; i--)
                if (Player.I.gun.level[(int)fresh[i]] < Weapon.MaxLevel)
                {
                    Player.I.BeginFit(fresh[i]);
                    return;
                }
            if (fresh.Count > 0) Hud.I?.Toast("NOTHING FITS HERE     TAB  weapons");
        }

        public bool Fit(PartKind k, Weapon w)
        {
            int l = w.level[(int)k];
            if (Bag[(int)k] == 0 || l >= Weapon.MaxLevel) return false;
            string was = w.Stat(k, l);
            w.Fit(k);
            Bag[(int)k]--;
            fresh.RemoveAt(fresh.LastIndexOf(k));
            Sfx.Play(Sfx.Fit, Player.I.transform.position, 0.8f, 1);
            if (Evolve.Ripe(w)) Player.I.Evolve.Ask(w);
            Hud.I?.Toast($"{w.S.name}   {w.StatName(k)}  {was} > {w.Stat(k, l + 1)}");
            return true;
        }

        public void Killed(Zombie z, Blow b)
        {
            if (++dry > 3 && Random.value < 0.22f * Perks.Now.drops)
            {
                dry = 0;
                DropPart(z.Core);
            }
            else if (Random.value < 0.09f * Perks.Now.drops) Snack.Drop(z.Core);
            Perks.Killed(z, b);
            Hud.I?.Kill();
            int chain = Hud.I ? Hud.I.Chain : 1;
            Yen += Mathf.RoundToInt((z.Breed.price + 10 * Mathf.Min(chain - 1, 20)) * Trouble.Deal * Perks.Now.yen);
            Player.I.Fury.Add(0.055f + 0.004f * Mathf.Min(chain, 8) + (b.style == Style.Blade || b.style == Style.Knife ? 0.012f : 0));
            Manga.I?.Fallen(z, b, chain);
            Kills++;
            Save.I.kills++;
            if (z.Big) Save.I.bosses++;
            alive.Remove(z);
            corpses.Enqueue(z);
            if (corpses.Count > 18)
            {
                var old = corpses.Dequeue();
                if (old) Destroy(old.gameObject);
            }
        }

        /// New faces are introduced properly, once.
        public bool Meet(ZombieKind k) => met.Add(k);

        /// The boss is gone: the staff quits on the spot.
        public void Closing(Zombie boss)
        {
            Boss = null;
            toSpawn = 0;
            Slow(0.22f, 2.4f);
            Manga.I?.Closed();
            StartCoroutine(Quit(boss.Spot));
        }

        IEnumerator Quit(Vector3 from)
        {
            yield return new WaitForSeconds(0.9f);
            foreach (var z in alive.OrderBy(q => (q.Spot - from).sqrMagnitude).ToList())
            {
                if (!z || !z.Alive || z.Golden) continue;
                Vector3 d = (z.transform.position - from).normalized;
                z.Take(new Blow { damage = 9999, point = z.Core, dir = d, along = Vector3.right, range = 6,
                    part = z.bodies[1].GetComponent<Collider>(), style = Style.Bullet, hole = 0.02f, force = 20, fate = true });
                yield return new WaitForSeconds(0.12f);
            }
        }

        public void Lose()
        {
            Calm();
            Go(Phase.Lost);
            Lock(false);
            Save.Write();
            if (!festival || Controls.Auto) return;
            if (Wave < BestWave || Wave == BestWave && Kills <= BestKills) return;
            Record = true;
            Save.I.bestWave = Wave;
            Save.I.bestKills = Kills;
            Save.Write();
        }

        /// Closest living zombie outside the camera's view; null when nothing is sneaking up.
        public Zombie Threat(float yaw, out float angle, out float dist)
        {
            Zombie best = null;
            angle = 0;
            dist = 11;
            foreach (var z in alive)
            {
                Vector3 d = z.Spot - Player.I.transform.position;
                float m = d.magnitude;
                if (m >= dist || z.Golden) continue;
                float a = Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                if (Mathf.Abs(a) < 48) continue;
                best = z;
                dist = m;
                angle = a;
            }
            return best;
        }

        public float ThreatTurn(float yaw) => Threat(yaw, out float a, out _) ? a : 180;
    }
}
