using System.Collections;
using System.Linq;
using UnityEngine;

namespace Street
{
    /// "-gallery -toys": grenades, traps, strange parts, evolved weapons, finishers, the slide and the cart, each photographed on its own.
    partial class Showroom
    {
        IEnumerator Clean()
        {
            P.Heal(300);
            P.Fury.Add(-9);
            Clear();
            Perks.Clear();
            Perks.Refresh();
            Time.timeScale = 1;
            yield return Wait(0.4f);
        }

        IEnumerator Film(string name, int count, float step, System.Func<Vector3> at, float yaw, float dist, float up, float fov,
            int every = 2)
        {
            for (int k = 0; k < count; k++)
            {
                yield return Wait(step);
                if (every > 0 && k % every == 0)
                    Game_($"{name} {k:D2}");
                else Shot($"{name} {k:D2}s", at(), yaw, dist, up, fov);
            }
        }

        /// Seconds of the scene, however slowly the world goes.
        IEnumerator Real(float s)
        {
            float end = Clock.Now + s;
            while (Clock.Now < end) yield return new WaitForEndOfFrame();
        }

        IEnumerator Slot(int i)
        {
            Controls.aSlot = i;
            yield return null;
            Controls.aSlot = -1;
            yield return Wait(1);
        }

        static bool Asked(string s) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), s) > 0;

        public IEnumerator Toys()
        {
            var g = Game.I;
            yield return Wait(0.5f);
            g.Show(Game.Phase.Play);
            Trouble.I.enabled = false;
            street = true;
            Vector3 F() => Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.forward;
            Vector3 Front(float d) => P.transform.position + F() * d;
            string only = "";
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a.StartsWith("only=")) only = a.Substring(5);
            bool Do(string s) => only == "" || only.Split(',').Contains(s);
            Put(new Vector3(0, 0.05f, -14), 0);
            yield return Wait(0.3f);

            if (Do("stock"))
            {
                // Every model from the storeroom, close.
                foreach (var m in g.GetComponent<Stock>().goods)
                {
                    var o = Stock.Make(m.name, new Vector3(0, 40, 0), Quaternion.Euler(0, 0, 0), null);
                    foreach (var r in o.GetComponentsInChildren<Rigidbody>()) r.isKinematic = true;
                    foreach (var c in o.GetComponentsInChildren<MonoBehaviour>()) c.enabled = false;
                    var b = o.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) =>
                    {
                        x.Encapsulate(y);
                        return x;
                    });
                    float size = b.extents.magnitude;
                    street = false;
                    Shot($"stock {m.name} a", b.center, 35, size * 4.6f, size * 1.6f, 30);
                    Shot($"stock {m.name} b", b.center, 100, size * 4.6f, size * 0.7f, 30);
                    street = true;
                    Object.DestroyImmediate(o);
                }
            }
            if (Do("rice"))
                for (int kind = 0; kind < 4; kind++)
                {
                    for (int i = 0; i < 4; i++) Stand(i, 7 + i % 2 * 1.2f, i - 1.5f, ZombieKind.Walker);
                    P.Toss.Found(kind, 2);
                    while (P.Toss.Kind != kind) P.Toss.Next(1);
                    yield return Wait(0.3f);
                    Controls.aPin = true;
                    yield return Wait(0.5f);
                    Game_($"rice{kind} aim");
                    Shot($"rice{kind} aim side", Body, 60, 2.8f);
                    Controls.aPin = false;
                    yield return Film($"rice{kind}", 22, 0.16f, () => Front(6) + Vector3.up * 0.8f, 235, 6.5f, 1.2f, 46, 2);
                    yield return Clean();
                }
            if (Do("grab"))
            {
                var z = Stand(1, 5, 0, ZombieKind.Walker);
                z.Toughen(5);
                yield return Wait(0.3f);
                Hit(z, 8, Style.Shot, 60, Vector3.zero);
                yield return Wait(1);
                var limb = Gib.All.FirstOrDefault(q => q && q.owner == z);
                log.WriteLine($"limb {(limb ? limb.name : "none")}");
                if (limb)
                {
                    limb.transform.position += Front(0.9f) + Vector3.up * 0.1f - limb.Root.position;
                    yield return Wait(0.4f);
                    Game_("grab before");
                    Controls.aGrab = true;
                    yield return null;
                    Controls.aGrab = false;
                    yield return Film("grab lift", 5, 0.12f, () => Body, 50, 2.6f, 0.2f, 38, 3);
                    Controls.aGrab = true;
                    yield return null;
                    Controls.aGrab = false;
                    yield return Film("grab throw", 9, 0.10f, () => Front(2.5f) + Vector3.up, 70, 5.5f, 0.4f, 44, 2);
                }
                yield return Clean();
            }
            if (Do("traps"))
                foreach (Trap.What w in System.Enum.GetValues(typeof(Trap.What)))
                {
                    var t = Trap.Put(w, Front(6));
                    yield return Wait(0.5f);
                    Shot($"trap {w} rest", t.transform.position + Vector3.up * 0.2f, 200, 2.4f, 0.6f, 34);
                    for (int i = 0; i < 4; i++) Stand(i, 7.5f + i % 2, (i - 1.5f) * 0.8f, ZombieKind.Walker);
                    yield return Wait(0.8f);
                    t.Hit(999, F());
                    yield return Film($"trap {w}", 24, 0.14f, () => Front(6) + Vector3.up * 0.9f, 240, 7.5f, 1.6f, 48, 2);
                    yield return Clean();
                }
            if (Do("quirks"))
                foreach (int slot in new[] { 0, 1 })
                    for (int q = 0; q < 5; q++)
                    {
                        if (slot == 1 && Player.Heavy == 3 && (q == 1 || q == 4)) continue;
                        Perks.Add(Quirks.Make((Quirk)q, slot));
                        yield return Slot(slot == 0 ? 0 : Player.Heavy);
                        Shot($"quirk {slot} {(Quirk)q} side", P.Chest, 75, 1.7f, 0.1f, 36);
                        Game_($"quirk {slot} {(Quirk)q} game");
                        var z = Stand(q % 5, 3.4f, 0.2f, ZombieKind.Walker);
                        Stand((q + 1) % 5, 5, -1, ZombieKind.Walker);
                        z.Toughen(3);
                        for (int k = 0; k < 14; k++)
                        {
                            Controls.aFire = Controls.aHold = k % 3 == 0;
                            Vector3 d = z.Core - P.rig.transform.position;
                            P.rig.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                            yield return null;
                            Controls.aFire = Controls.aHold = false;
                            yield return Wait(0.15f);
                            if (k % 2 == 1) Game_($"quirk {slot} {(Quirk)q} {k:D2}");
                        }
                        yield return Clean();
                        Put(new Vector3(0, 0.05f, -14), 0);
                    }
            if (Do("evolve"))
                foreach (int i in new[] { 1, 2, 3, 0 })
                {
                    if (i > 0)
                    {
                        P.Arm(i);
                        yield return Wait(0.3f);
                    }
                    yield return Slot(i);
                    for (int k = 0; k < 4; k++)
                        while (P.gun.level[k] < 2)
                        {
                            g.Found((PartKind)k);
                            g.Fit((PartKind)k, P.gun);
                        }
                    yield return Wait(0.1f);
                    for (int k = 0; k < 14; k++)
                    {
                        yield return Real(0.34f);
                        Game_($"evolve {i} {k:D2}");
                    }
                    yield return Wait(1);
                    Shot($"evolved {i} side", P.Chest, 80, 2.0f, 0.1f, 38);
                    Shot($"evolved {i} front", P.Chest, 25, 2.2f, 0.1f, 38);
                    for (int k = 0; k < 5; k++) Stand(k, 5 + k % 2 * 2, (k - 2) * 0.8f, ZombieKind.Walker);
                    yield return Wait(0.3f);
                    for (int k = 0; k < 24; k++)
                    {
                        Controls.aFire = Controls.aHold = i == 3 || k % 3 == 0;
                        yield return null;
                        Controls.aFire = false;
                        yield return Wait(0.13f);
                        if (k % 3 == 1) Game_($"evolved {i} fire {k:D2}");
                    }
                    Controls.aHold = false;
                    yield return Clean();
                }
            if (Do("finish"))
                foreach (int slot in new[] { 0, Player.Heavy })
                {
                    yield return Slot(slot);
                    var z = Stand(slot, 1.7f, 0, ZombieKind.Walker);
                    yield return Wait(0.3f);
                    z.Fall(F() * 0.6f + Vector3.up, 4);
                    yield return Wait(1.2f);
                    Game_($"finish{slot} ask");
                    Controls.aMelee = true;
                    yield return null;
                    Controls.aMelee = false;
                    yield return Film($"finish{slot}", 16, 0.12f, () => Front(0.8f) + Vector3.up * 0.7f, 75, 3.6f, 0.5f, 42, 2);
                    yield return Clean();
                }
            if (Do("slide"))
            {
                for (int i = 0; i < 4; i++) Stand(i, 8.5f + i * 0.7f, (i - 1.5f) * 0.45f, ZombieKind.Walker);
                Controls.aSprint = true;
                Controls.aMove = Vector2.up;
                yield return Wait(0.75f);
                Controls.aCrouch = true;
                yield return null;
                Controls.aCrouch = false;
                yield return Film("slide", 12, 0.08f, () => Body + Vector3.down * 0.4f, 70, 3.8f, 0.4f, 44, 2);
                Controls.aSprint = false;
                Controls.aMove = Vector2.zero;
                yield return Wait(0.6f);
                Game_("slide after");
                yield return Clean();
                Put(new Vector3(0, 0.05f, -14), 0);
            }
            if (Do("cart"))
            {
                foreach (var c in Cart.All.ToArray()) Object.Destroy(c.gameObject);
                yield return null;
                Stock.Make("Cart", Front(1.2f), Quaternion.Euler(0, 20, 0));
                yield return Wait(0.4f);
                Game_("cart ask");
                for (int i = 0; i < 7; i++) Stand(i % 5, 13 + i * 0.9f, (i % 3 - 1) * 0.7f, ZombieKind.Walker);
                Controls.aFit = true;
                yield return null;
                Controls.aFit = false;
                yield return Wait(0.2f);
                Controls.aMove = Vector2.up;
                yield return Film("cart", 26, 0.10f, () => Body, 75, 4.2f, 0.4f, 46, 2);
                Controls.aFit = true;
                yield return null;
                Controls.aFit = false;
                Controls.aMove = Vector2.zero;
                yield return Film("cart off", 8, 0.15f, () => Front(3) + Vector3.up, 75, 7, 0.8f, 46, 2);
                yield return Clean();
            }
            if (Do("cards"))
            {
                Hud.I.Draft.Open(Cards.Deal(true));
                Controls.Auto = false;
                g.Show(Game.Phase.Cards);
                for (int k = 0; k < 12; k++) yield return new WaitForEndOfFrame();
                for (int k = 0; k < 4; k++)
                {
                    float until = Time.unscaledTime + 0.25f;
                    while (Time.unscaledTime < until) yield return new WaitForEndOfFrame();
                    Game_($"cards {k}");
                }
                Controls.Auto = true;
                g.Show(Game.Phase.Play);
                foreach (var c in Cards.Deal(true)) Perks.Add(c);
                yield return Wait(0.5f);
                Game_("cards on the belt");
                yield return Clean();
            }
            yield return Visits(Do);
            yield return Bosses(Do);
            log.WriteLine($"END toys {n}");
            Application.Quit();
        }
    }
}
