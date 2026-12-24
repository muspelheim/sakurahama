using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    /// "-gallery -map only=views,roofs,…": every corner of the town, then what can be done there.
    partial class Showroom
    {
        /// A free camera anywhere on the map.
        void Eye(string name, Vector3 from, Vector3 at, float fov = 58)
        {
            var cam = P.rig.cam;
            Vector3 p = cam.transform.position;
            var q = cam.transform.rotation;
            float f = cam.fieldOfView;
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>().GetComponent<Canvas>();
            hud.enabled = false;
            Shader.SetGlobalVector("_StreetHero", Vector4.zero);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            cam.fieldOfView = fov;
            cam.Render();
            bot.Snap($"{n++:D2}_{name}");
            cam.transform.SetPositionAndRotation(p, q);
            cam.fieldOfView = f;
            hud.enabled = true;
        }

        IEnumerator Tap()
        {
            Controls.aFit = true;
            yield return null;
            Controls.aFit = false;
        }

        static Vector3 X(float x, float y, float z) => new Vector3(x, y, z);

        public IEnumerator Map()
        {
            var g = Game.I;
            yield return Wait(0.5f);
            Game_("title");
            Save.I.shifts = 9;
            Save.I.kills = 1612;
            yield return Wait(0.3f);
            Game_("title, an old hand");
            g.Show(Game.Phase.Play);
            Trouble.I.enabled = false;
            string only = "";
            foreach (var a in Environment.GetCommandLineArgs())
                if (a.StartsWith("only=")) only = a.Substring(5);
            bool Do(string s) => only == "" || only.Split(',').Contains(s);

            if (Do("views"))
            {
                foreach (var (name, from, at) in new[]
                {
                    ("alley", X(4.5f, 1.6f, -28), X(13, 1.4f, -27.4f)),
                    ("lane R", X(15.4f, 1.7f, -44), X(15.4f, 1.5f, 0)),
                    ("lane R back", X(15.4f, 1.7f, 30), X(15.4f, 1.5f, -10)),
                    ("lane L", X(-15.4f, 1.7f, -40), X(-15.4f, 1.5f, 0)),
                    ("lane L gate", X(-14.2f, 1.7f, -6), X(-24, 2.5f, 1)),
                    ("market", X(-18.6f, 1.8f, 0), X(-34, 2.2f, 0)),
                    ("market corner", X(-20, 1.8f, -10), X(-34, 2, 6)),
                    ("stage", X(-29, 1.8f, 1.5f), X(-37, 2.2f, 0)),
                    ("market back", X(-34, 2.4f, 3), X(-20, 2, -2)),
                    ("market above", X(-21, 14, 14), X(-29, 0, -1)),
                    ("station", X(19, 1.8f, 44), X(40, 3, 51)),
                    ("platform", X(20, 2.6f, 62), X(42, 2, 62)),
                    ("platform side", X(30, 1.8f, 55), X(31, 1.8f, 63)),
                    ("station above", X(20, 13, 34), X(32, 0, 54)),
                    ("tracks", X(-14, 1.8f, 64), X(20, 1, 66)),
                    ("crossing", X(0, 1.8f, 55), X(0, 1.2f, 68)),
                    ("sea strip", X(-13, 1.8f, 57), X(12, 1.5f, 57)),
                    ("shrine strip", X(14, 1.8f, -57.5f), X(-10, 1.5f, -57.5f)),
                    ("roof R", X(9, 8.6f, -30), X(9, 6.5f, 10)),
                    ("roof L", X(-9, 8.6f, 30), X(-9, 6, -10)),
                    ("roof over street", X(8, 10.8f, -8), X(-9, 5, 6)),
                    ("roof to market", X(-8, 10.4f, -14), X(-27, 1, 2)),
                    ("town", X(0, 40, -75), X(0, 0, 0)),
                    ("town market", X(-60, 34, -20), X(-15, 0, 5)),
                    ("town station", X(62, 30, 20), X(24, 0, 54))
                })
                {
                    Eye(name, from, at, name.StartsWith("town") ? 66 : 62);
                    yield return null;
                }
            }
            P.maxHp = 9999;
            P.Heal(9999);
            var all = Ladder.All.OrderBy(l => l.foot.y).ThenBy(l => l.foot.z).ToList();
            log.WriteLine($"ladders {all.Count}: {string.Join("; ", all.Select(l => $"{l.foot} > {l.head}"))}");
            var low = all.First(l => l.foot.y < 1 && l.foot.x > 0 && l.foot.z > -40);
            if (Do("climb"))
            {
                Put(low.foot + low.away * 0.8f + Vector3.up * 0.05f, Quaternion.LookRotation(-low.away).eulerAngles.y);
                yield return Wait(0.6f);
                log.WriteLine($"handle {(Handle.Best ? Handle.Best.label() : "none")}");
                Game_("climb before");
                yield return Tap();
                for (int k = 0; k < 14; k++)
                {
                    yield return Wait(0.16f);
                    if (k % 3 == 0)
                        Game_($"climb {k}");
                    else
                        Eye($"climb {k}s", P.transform.position + low.away * 1.2f + X(-1.9f, 0.9f, 0),
                            P.transform.position + Vector3.up * 0.8f, 40);
                }
                log.WriteLine($"up at {P.transform.position}, wanted {low.head}, grounded {P.Grounded}");
                // Along the roofs: over the ridges, across the alley with a jump.
                foreach (float yaw in new[] { 0f, 180f })
                {
                    Put(low.head + Vector3.up * 0.1f, yaw);
                    Controls.aMove = Vector2.up;
                    Controls.aSprint = true;
                    for (int k = 0; k < 11; k++)
                    {
                        for (int f = 0; f < 24; f++)
                        {
                            Controls.aJump = f == 12;
                            yield return new WaitForEndOfFrame();
                        }
                        Game_($"run {yaw} {k}");
                    }
                    log.WriteLine($"ran {yaw} to {P.transform.position}");
                }
                Controls.aMove = Vector2.zero;
                Controls.aSprint = Controls.aJump = false;
            }
            if (Do("chase"))
            {
                // She waits on the roof, the dead come up.
                Put(low.head - low.away * 1.5f + Vector3.up * 0.1f, Quaternion.LookRotation(low.away).eulerAngles.y);
                yield return Wait(0.4f);
                for (int k = 0; k < 7; k++)
                    g.Pose(k % 5, low.foot + low.away * 1.2f + X((k % 3 - 1) * 1.1f, 0, 0), k == 2 ? ZombieKind.Runner : ZombieKind.Walker);
                for (int k = 0; k < 40; k++)
                {
                    yield return Wait(0.22f);
                    P.rig.pitch = 26;
                    if (k % 4 == 0)
                        Game_($"chase {k:D2}");
                    else if (k % 2 == 0)
                        Eye($"chase {k:D2}s", low.foot + low.away * 1.9f + X(low.foot.x > 0 ? -3.6f : 3.6f, 1.2f, 0),
                            low.Top - Vector3.up * 3.4f, 70);
                    if (k == 21)
                    {
                        Put(low.head - low.away * 0.1f + Vector3.up * 0.1f, P.rig.yaw);
                        yield return Tap();
                    }
                }
                log.WriteLine($"zombies climbed {Zombie.Climbs} hops {Zombie.Hops} plunges {Zombie.Plunges} kicked {Ladder.Kicked}");
                Put(low.foot + low.away + X(low.foot.x > 0 ? -8 : 8, 0.1f, 0), 0);
                for (int k = 0; k < 16; k++)
                {
                    yield return Wait(0.3f);
                    Eye($"down {k:D2}", P.transform.position + X(-1.5f, 1.8f, -7), low.head + Vector3.down * 2, 66);
                }
                log.WriteLine($"plunges {Zombie.Plunges} hops {Zombie.Hops}");
                Clear();
            }
            if (Do("zip"))
                foreach (var z in UnityEngine.Object.FindObjectsByType<Zip>(FindObjectsSortMode.None).OrderBy(z => z.name))
                {
                    yield return Clean();
                    var way = z.b - z.a;
                    if (!Physics.Raycast(z.a - way.normalized * 0.9f, Vector3.down, out var h, 6, Layers.World)) continue;
                    Put(h.point + Vector3.up * 0.06f, Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up)).eulerAngles.y);
                    for (int k = 0; k < 4; k++)
                        g.Pose(k, z.b + Vector3.down * 2.4f + way.normalized * (0.6f - k * 0.7f), ZombieKind.Walker).Stay(6);
                    yield return Wait(0.5f);
                    Game_(z.name + " start");
                    yield return Tap();
                    for (int k = 0; k < 14; k++)
                    {
                        yield return Wait(0.17f);
                        if (k % 3 == 0)
                            Eye($"{z.name} {k:D2}s", P.transform.position + Vector3.Cross(Vector3.up, way.normalized) * 3
                                + Vector3.up * 0.8f, P.Chest, 44);
                        else Game_($"{z.name} {k:D2}");
                    }
                    log.WriteLine($"{z.name}: {z.a} > {z.b}, landed {P.transform.position}, kicks {Zip.Kicks}");
                }
            yield return Clean();
            if (Do("stomp"))
            {
                Put(low.head + X(low.foot.x > 0 ? -5.2f : 5.2f, 0.4f, 0) - low.away, low.foot.x > 0 ? 270 : 90);
                Vector3 to = X(low.foot.x > 0 ? 4.4f : -4.4f, 0.1f, P.transform.position.z);
                for (int k = 0; k < 5; k++)
                    g.Pose(k, to + Quaternion.Euler(0, k * 72, 0) * Vector3.forward * 1.1f, ZombieKind.Walker).Stay(5);
                yield return Wait(0.3f);
                Controls.aMove = Vector2.up;
                Controls.aSprint = true;
                Controls.aJump = true;
                yield return null;
                Controls.aJump = false;
                for (int k = 0; k < 14; k++)
                {
                    yield return Wait(0.12f);
                    if (k > 3) Controls.aMove = Vector2.zero;
                    Eye($"stomp {k:D2}", to + X(-5, 2.6f, -5), to + Vector3.up * 1.4f, 50);
                }
                Controls.aSprint = false;
                log.WriteLine($"stomped {Player.Stomps}");
                yield return Clean();
            }
            if (Do("train"))
            {
                Put(X(-3, 0.05f, 60), 20);
                for (int k = 0; k < 10; k++)
                    g.Pose(k % 5, X(-5 + k * 1.4f, 0, 66 + (k % 3 - 1) * 0.7f), k == 4 ? ZombieKind.Worker : ZombieKind.Walker).Stay(14);
                yield return Wait(0.2f);
                while (!Crossing.I.Idle) yield return Wait(0.5f);
                Crossing.I.Call();
                yield return Wait(5.1f);
                for (int k = 0; k < 30; k++)
                {
                    yield return Wait(0.13f);
                    if (k % 3 == 0)
                        Game_($"train {k:D2}");
                    else Eye($"train {k:D2}s", X(-7, 2.6f, 58.5f), X(3, 1, 66), 60);
                }
                log.WriteLine($"train hits {Crossing.Hits}, left {g.Alive.Count}");
                yield return Clean();
            }
            if (Do("models"))
                foreach (var (m, h) in new[] { ("Sign market", 1.4f), ("Sign station", 1.4f), ("Mikoshi", 1.3f), ("Stand", 1.7f),
                    ("Granny", 0.7f) })
                {
                    var o = Stock.Make(m, X(0, 0.1f, -20), Quaternion.Euler(0, 180, 0));
                    foreach (float a in new[] { 180f, 215f, 270f, 20f })
                        Eye($"{m} {a}", o.transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * h * 2.9f
                            + Vector3.up * h * 1.2f, o.transform.position + Vector3.up * h * 0.95f, 40);
                    UnityEngine.Object.DestroyImmediate(o);
                }
            if (Do("fork"))
            {
                Put(X(0.5f, 0.05f, -14), 0);
                yield return Wait(0.3f);
                Fork.Raise();
                for (int k = 0; k < 8; k++)
                {
                    yield return Wait(k < 4 ? 0.12f : 0.5f);
                    Game_($"fork {k}");
                }
                foreach (var s in UnityEngine.Object.FindObjectsByType<Fork>(FindObjectsSortMode.None))
                    log.WriteLine($"sign {s.site} at {s.transform.position}, scale {s.transform.localScale}");
                Fork.Choose(Site.Market);
                for (int k = 0; k < 6; k++)
                {
                    yield return Wait(0.3f);
                    Game_($"chosen {k}");
                }
                yield return Clean();
            }
            foreach (Errand.Kind e in Enum.GetValues(typeof(Errand.Kind)))
            {
                string s = e.ToString().ToLower();
                if (!Do(s)) continue;
                foreach (bool good in new[] { true, false })
                {
                    Put(X(0.5f, 0.05f, good ? -8 : 20), 180);
                    yield return Wait(0.3f);
                    g.Hire(Errand.Make(e));
                    var job = g.Job;
                    float until = Time.time + (good ? 100 : 26);
                    int k = 0, wave = 0;
                    while (g.Job == job && Time.time < until)
                    {
                        // She walks along; zombies keep coming.
                        Vector3 b = job.At, side = Quaternion.Euler(0, 70, 0) * (job.bait.forward * 3.2f);
                        if (good || k < 12)
                        {
                            if (NavMesh.SamplePosition(b + side, out var h, 2, Town.Ground)
                                && (h.position - P.transform.position).magnitude > 1.2f)
                            {
                                P.Body.enabled = false;
                                P.transform.position = Vector3.MoveTowards(P.transform.position, h.position + Vector3.up * 0.05f, 1.4f);
                                P.Body.enabled = true;
                            }
                            var look = b + Vector3.up - P.rig.transform.position;
                            P.rig.yaw = Mathf.LerpAngle(P.rig.yaw, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0.3f);
                        }
                        if (k % 14 == 5 && g.Alive.Count < 8 || !good && k % 6 == 5 && g.Alive.Count < 14)
                            for (int i = 0; i < 4; i++)
                                if (Town.Spot(b, 5, 9, 0.3f) is Vector3 q)
                                    g.Pose(wave++ % 5, q, wave % 5 == 4 ? ZombieKind.Runner : ZombieKind.Walker);
                        if (!good) job.hp -= job.most * 0.02f;
                        yield return Wait(0.35f);
                        if (g.Job != job) break;
                        if (k % 3 == 0)
                            Game_($"{s} {(good ? "" : "bad ")}{k:D3}");
                        else if (k % 3 == 1)
                            Eye($"{s} {(good ? "" : "bad ")}{k:D3}s", b + Quaternion.Euler(0, 25, 0) * job.bait.forward * 3.9f
                                + Vector3.up * 2.1f, b + Vector3.up, 46);
                        k++;
                    }
                    log.WriteLine($"{s} {(g.Job == job ? "RUNNING" : job.won ? "WON" : "LOST")} after {k} looks, done {job.Done:F2}, hp {job.hp:F0} of {job.most:F0}, hers {P.Hp:F0}");
                    for (int j = 0; j < 5; j++)
                    {
                        yield return Wait(0.4f);
                        Game_($"{s} {(good ? "" : "bad ")}zz {j}");
                    }
                    yield return Clean();
                }
            }
            if (Do("ways")) Ways();
            log.WriteLine("END map " + n);
            Application.Quit();
        }

        /// Can everybody reach everything? From the start to every corner, and back down from every roof.
        void Ways()
        {
            Vector3 home = X(0.6f, 0, -14);
            foreach (var (name, at) in new[]
            {
                ("lane R", X(15.4f, 0, 0)),
                ("lane L", X(-15.4f, 0, 20)),
                ("market", X(-26, 0, 0)),
                ("stage", X(-36.4f, 0.5f, 2.4f)),
                ("market passage", X(-42, 0, 11)),
                ("station", X(26, 0, 45)),
                ("station hall", X(44, 0, 49.5f)),
                ("platform", X(38, 1, 62.6f)),
                ("tracks", X(10, 0, 66)),
                ("sea west", X(-15, 0, 60)),
                ("shrine east", X(15, 0, -57))
            })
                log.WriteLine($"way to {name}: {Town.Walk(home, at, Town.Ground):F0} m on foot, {Town.Walk(home, at):F0} any way");
            int up = 0, tops = 0;
            for (float z = -53; z < 53; z += 2.1f)
                foreach (int s in new[] { -1, 1 })
                    if (Physics.Raycast(X(s * 9.2f, 14, z), Vector3.down, out var h, 12, Layers.Walls) && h.point.y > 5)
                    {
                        tops++;
                        if (Town.Walk(home, h.point) > 0 && Town.Walk(h.point, home) > 0)
                            up++;
                        else log.WriteLine($"  no way to the roof at {h.point}");
                    }
            log.WriteLine($"ROOFS {up} of {tops} points can be reached and left");
            foreach (var s in Game.I.spawns)
            {
                float w = Town.Walk(s.position, home, Town.Ground);
                if (w < 0) log.WriteLine($"  spawn {s.position} is cut off");
            }
            log.WriteLine($"SPAWNS {Game.I.spawns.Length}");
        }
    }
}
