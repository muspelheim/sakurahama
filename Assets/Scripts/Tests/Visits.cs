using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Street
{
    /// "-gallery -toys only=buddy,tandem,typhoon...": companions, teamwork and every event of the middle of a wave.
    partial class Showroom
    {
        /// A crowd that behaves as usual, and she cannot die of it.
        void Crowd(int n, float from = 7)
        {
            for (int i = 0; i < n; i++)
                Stand(i % 5, from + i * 0.8f, (i % 3 - 1) * 1.1f, i % 5 == 4 ? ZombieKind.Runner : ZombieKind.Walker);
        }

        IEnumerator Visits(Func<string, bool> Do)
        {
            var g = Game.I;
            if (Do("buddy"))
            {
                foreach (bool night in new[] { false, true })
                {
                    Put(new Vector3(0, 0.05f, -14), 0);
                    var b = Buddy.Call(night);
                    string who = night ? "jihan" : "shiba";
                    yield return Wait(1.5f);
                    for (int k = 0; k < 4; k++)
                        Shot($"{who} still {k}", b.transform.position + Vector3.up * (night ? 1 : 0.35f), k * 55 + 20, night ? 4 : 1.9f,
                            0.3f, 40);
                    Controls.aMove = Vector2.up;
                    Controls.aSprint = true;
                    yield return Film($"{who} walk", 12, 0.09f, () => b.transform.position + Vector3.up * (night ? 1 : 0.35f), 80,
                        night ? 5 : 2.6f, 0.3f, 40, 4);
                    Controls.aMove = Vector2.zero;
                    Controls.aSprint = false;
                    if (!night)
                    {
                        yield return Wait(0.6f);
                        g.Gift(P.transform.position + new Vector3(0.5f, 0.5f, 9));
                        yield return Film("shiba fetch", 24, 0.16f, () => b.transform.position + Vector3.up * 0.35f, 75, 3, 0.4f, 44, 4);
                        yield return Wait(1);
                        Game_("shiba pet");
                        Controls.aFit = true;
                        yield return null;
                        Controls.aFit = false;
                        yield return Film("shiba petted", 5, 0.2f, () => b.transform.position + Vector3.up * 0.35f, 40, 2.4f, 0.4f, 40, 2);
                        yield return Wait(6);
                    }
                    Crowd(3, 6);
                    yield return Film($"{who} fight", 26, 0.18f, () => b.transform.position + Vector3.up * 0.7f, 75,
                        night ? 5.5f : 3.4f, 0.6f, 46, 3);
                    UnityEngine.Object.Destroy(b.gameObject);
                    yield return Clean();
                }
            }
            if (Do("tandem"))
            {
                Put(new Vector3(0, 0.05f, -14), 0);
                Zombie Off(Zombie z, params Limb[] l)
                {
                    foreach (var x in l) z.Shed(x);
                    return z;
                }
                var pair = Stand(0, 6, -1.4f, ZombieKind.Walker);
                Zombie.Pair(pair, Stand(1, 6, -1.4f, ZombieKind.Walker));
                yield return Wait(0.3f);
                for (int k = 0; k < 4; k++) Shot($"tandem ready {k}", pair.Core + Vector3.up * 0.4f, k * 60 + 160, 3.4f, 0.3f, 44);
                var legs = Off(Stand(2, 12, 1.2f, ZombieKind.Walker), Limb.ArmL, Limb.ArmR);
                var arms = Stand(3, 14.5f, 1.8f, ZombieKind.Walker);
                arms.Maim();
                yield return Film("tandem climb", 34, 0.2f, () => legs.Core + Vector3.up * 0.3f, 100, 4.2f, 0.5f, 46, 4);
                log.WriteLine($"tandems {Zombie.Tandems} riding {arms && arms.Riding} up {pair.Carrying}");
                if (legs && legs.Carrying)
                {
                    Hit(legs, 0, Style.Shot, 70, Vector3.zero);
                    legs.Fall(Vector3.forward * 3 + Vector3.up * 2, 1.5f);
                    yield return Film("tandem fall", 12, 0.12f, () => legs.Core + Vector3.up * 0.3f, 100, 4.6f, 0.5f, 46, 0);
                }
                yield return Clean();
            }
            foreach (Trouble.Kind k in Enum.GetValues(typeof(Trouble.Kind)))
            {
                if (k < Trouble.Kind.Typhoon || !Do(k.ToString().ToLower())) continue;
                Put(new Vector3(0, 0.05f, -14), 0);
                P.maxHp = 9999;
                P.Heal(9999);
                yield return Wait(0.2f);
                if (k != Trouble.Kind.Cinema) Crowd(8, 8);
                yield return Wait(0.4f);
                Trouble.I.enabled = true;
                Trouble.I.Begin(k);
                bool near = k == Trouble.Kind.Gym || k == Trouble.Kind.Pigeons;
                Vector3 at = P.transform.position + (near ? new Vector3(0, 1.4f, 9) : new Vector3(0, 1.2f, 5));
                int shots = k == Trouble.Kind.Kaiju || k == Trouble.Kind.Daruma ? 34 : 24;
                yield return Film(k.ToString().ToLower(), shots, 0.33f, () => at, near ? 165 : 62, near ? 5.2f : 12, near ? 0.6f : 3.2f,
                    50, 2);
                log.WriteLine($"event {k}: line '{Trouble.I.Line}' share {Trouble.I.Share:F2} alive {g.Alive.Count} hp {P.Hp:F0}");
                for (int i = 0; i < 60 && Trouble.I.Now != Trouble.Kind.None; i++) yield return Wait(0.7f);
                log.WriteLine($"  ended: {Trouble.I.Now}, gravity {Physics.gravity.y:F1}, perks {Perks.Active.Count}");
                Game_($"{k.ToString().ToLower()} zz end");
                Trouble.I.enabled = false;
                P.maxHp = 100;
                yield return Clean();
            }
        }
    }
}
