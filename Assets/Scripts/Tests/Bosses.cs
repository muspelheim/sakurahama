using System;
using System.Collections;
using UnityEngine;

namespace Street
{
    /// "-gallery -toys only=singer,director": both new bosses, their costumes, every attack, losing parts, the end.
    partial class Showroom
    {
        IEnumerator Bosses(Func<string, bool> Do)
        {
            var g = Game.I;
            foreach (Lord l in new[] { Lord.Singer, Lord.Director })
            {
                string n = l.ToString().ToLower();
                if (!Do(n)) continue;
                Put(new Vector3(0, 0.05f, -20), 180);
                P.maxHp = 9999;
                P.Heal(9999);
                Zombie.Casting = l;
                var b = Stand(2, 13, 0, ZombieKind.Boss);
                g.Crown(b);
                yield return Wait(0.05f);
                for (int k = 0; k < 6; k++) Shot($"{n} look {k}", b.Core + Vector3.up * 0.3f, 180 + k * 60, 8.5f, 0.5f, 40);
                for (int k = 0; k < 5; k++)
                {
                    yield return Field(0.9f);
                    Game_($"{n} card {k}");
                }
                yield return Film($"{n} fight", l == Lord.Singer ? 110 : 70, 0.3f, () => b.Core, 190, 9, 2.2f, 56, 2);
                log.WriteLine($"{n}: hp {b.Hp:F0}/{b.MaxHp:F0} rings {Zombie.Rings} blasts {Zombie.Blasts} floors {Zombie.Floors} scores {Zombie.Scores}" + $" volleys {Zombie.Volleys} streams {Zombie.Streams} pulls {Zombie.Pulls} hers {P.Hp:F0} bpm {Music.I.Bpm:F1} beats {Music.I.Beats}");
                // Off with the casing, then with the arm and the leg.
                foreach (int i in new[] { 1, 3, 7, 8, 6, 10, 2 })
                {
                    Hit(b, i, Style.Shot, 170, Vector3.zero);
                    Hit(b, i, Style.Shot, 60, Vector3.zero);
                    yield return Wait(0.35f);
                }
                Shot($"{n} zbare a", b.Core, 200, 8.5f, 0.5f, 40);
                Shot($"{n} zbare b", b.Core, 330, 8.5f, 0.5f, 40);
                b.Toughen(4);
                Hit(b, 7, Style.Shot, 900, Vector3.zero);
                yield return Film($"{n} zz arm", 14, 0.2f, () => b.Core, 190, 9, 2.2f, 56, 3);
                for (int k = 0; k < 3; k++) Hit(b, 10, Style.Shot, 900, Vector3.zero);
                yield return Film($"{n} zz leg", 40, 0.25f, () => b.Spot + Vector3.up, 190, 9, 2.2f, 56, 3);
                for (int k = 0; k < 6 && b.Alive; k++)
                {
                    Hit(b, 1, Style.Blade, 9999, Vector3.zero);
                    yield return Wait(0.1f);
                }
                for (int k = 0; k < 16; k++)
                {
                    yield return Field(0.45f);
                    Game_($"{n} zz over {k:D2}");
                }
                P.maxHp = 100;
                yield return Clean();
            }
            Zombie.Casting = Lord.Manager;
        }
    }
}
