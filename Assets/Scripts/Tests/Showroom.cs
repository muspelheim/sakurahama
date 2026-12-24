using System.Collections;
using System.IO;
using UnityEngine;

namespace Street
{
    /// "-gallery": photographs of poses, strikes, wounds and screens, to judge them without playing.
    partial class Showroom
    {
        readonly AutoTest bot;
        readonly RenderTexture rt;
        readonly StreamWriter log;
        int n;

        public Showroom(AutoTest b, RenderTexture r, StreamWriter l)
        {
            bot = b;
            rt = r;
            log = l;
        }

        Player P => Player.I;

        IEnumerator Wait(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return new WaitForEndOfFrame();
        }

        /// yaw: 0 = from her front, 90 = from her right, 180 = the game camera's side.
        bool street;   // keep the lens between the houses

        void Shot(string name, Vector3 at, float yaw, float dist, float up = 0.15f, float fov = 34)
        {
            var cam = P.rig.cam;
            Vector3 p = cam.transform.position;
            var q = cam.transform.rotation;
            float f = cam.fieldOfView;
            var hud = Object.FindAnyObjectByType<Hud>().GetComponent<Canvas>();
            hud.enabled = false;
            Shader.SetGlobalVector("_StreetHero", Vector4.zero);
            var from = at + Quaternion.Euler(0, P.rig.yaw + yaw, 0) * Vector3.forward * dist + Vector3.up * up;
            if (street) from.x = Mathf.Clamp(from.x, -4.6f, 4.6f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            cam.fieldOfView = fov;
            cam.Render();
            bot.Snap($"{n++:D2}_{name}");
            cam.transform.SetPositionAndRotation(p, q);
            cam.fieldOfView = f;
            hud.enabled = true;
        }

        void Game_(string name)
        {
            Canvas.ForceUpdateCanvases();
            P.rig.cam.Render();
            bot.Snap($"{n++:D2}_{name}");
        }

        Vector3 Body => P.transform.position + Vector3.up * 0.95f;

        public IEnumerator Run()
        {
            var g = Game.I;
            yield return Wait(0.5f);
            Game_("title");
            g.Show(Game.Phase.Play);
            foreach (var i in new[] { 0, 1, 2, 3 })
                for (int k = 0; k <= i; k++)
                {
                    g.Found((PartKind)i);
                }
            for (int i = 0; i < 4; i++)
            {
                Controls.aSlot = i;
                yield return null;
                Controls.aSlot = -1;
                yield return Wait(3);
                string w = P.gun.kind.ToString();
                Shot(w + "_rest", Body, 35, 2.6f);
                Shot(w + "_rest_back", Body, 205, 2.6f);
                Controls.aAim = true;
                yield return Wait(0.6f);
                Shot(w + "_aim", Body, 35, 2.6f);
                Shot(w + "_aim_side", Body, 90, 2.6f);
                Shot(w + "_aim_left", Body, -70, 2.6f);
                Game_(w + "_aim_game");
                Controls.aAim = false;
                Controls.aSprint = true;
                Controls.aMove = Vector2.up;
                yield return Wait(0.8f);
                Shot(w + "_run", Body, 60, 2.8f);
                Controls.aSprint = false;
                Controls.aMove = Vector2.zero;
                yield return Wait(0.5f);
                if (i == 3) continue;
                Controls.aFire = true;
                yield return null;
                Controls.aFire = false;
                Controls.aHold = false;
                yield return Wait(0.3f);
                Controls.aReload = true;
                yield return null;
                Controls.aReload = false;
                yield return Wait(P.gun.kind == WeaponKind.Shotgun ? 0.2f : 0.5f);
                Shot(w + "_reload", Body, 20, 2.4f);
                yield return Wait(2);
            }
            // Four strikes of the swords, three moments each.
            Controls.aHold = true;
            float t0 = Time.time;
            for (int k = 0; k < 14; k++)
            {
                yield return Wait(0.11f);
                Shot($"swing_{k}", Body, 20, 3.2f);
                if (k % 3 == 1) Game_($"swing_game_{k}");
            }
            Controls.aHold = false;
            yield return Wait(1);
            foreach (int slot in new[] { 1, 3 })
            {
                Controls.aSlot = slot;
                yield return null;
                Controls.aSlot = -1;
                yield return Wait(1);
                Controls.aMelee = true;
                yield return null;
                Controls.aMelee = false;
                for (int k = 0; k < 5; k++)
                {
                    yield return Wait(0.07f);
                    Shot($"tanto{slot}_{k}", Body, 10, 2.8f);
                    if (k == 2) Game_("tanto_game");
                }
                yield return Wait(0.6f);
            }
            Controls.aJump = true;
            yield return null;
            Controls.aJump = false;
            float top = 0;
            for (int k = 0; k < 4; k++)
            {
                yield return Wait(0.13f);
                top = Mathf.Max(top, P.transform.position.y);
                Shot($"jump_{k}", new Vector3(P.transform.position.x, 1.1f, P.transform.position.z), 60, 3.4f);
            }
            log.WriteLine($"jump height {top:F2}");
            yield return Wait(0.8f);

            // Parts and the bench.
            for (int i = 0; i < 4; i++)
            {
                Controls.aSlot = i;
                yield return null;
                Controls.aSlot = -1;
                for (int k = 0; k < 4; k++)
                {
                    while (g.Bag[k] < 1) g.Found((PartKind)k);
                    g.Fit((PartKind)k, P.gun);
                }
                yield return Wait(1);
                Controls.aAim = i < 3;
                yield return Wait(0.5f);
                Shot($"parts_{P.gun.kind}", P.Chest, 60, 1.5f);
                Controls.aAim = false;
            }
            // Swapping: every step from one weapon to the next.
            foreach (int slot in new[] { 1, 3, 0, 2 })
            {
                Controls.aSlot = slot;
                yield return null;
                Controls.aSlot = -1;
                for (int k = 0; k < 4; k++)
                {
                    yield return Wait(0.08f);
                    Shot($"swap{slot}_{k}", Body, 150, 2.7f);
                }
                Game_($"swap{slot}_game");
                yield return Wait(0.5f);
            }
            // A part goes in during the fight, for every weapon.
            for (int i = 0; i < 4; i++)
            {
                Controls.aSlot = i;
                yield return null;
                Controls.aSlot = -1;
                yield return Wait(1);
                g.Found((PartKind)i);
                Controls.aFit = true;
                yield return null;
                Controls.aFit = false;
                for (int k = 0; k < 6; k++)
                {
                    yield return Wait(0.13f);
                    if (k % 2 == 1) Shot($"fit{i}_{k}", P.Chest, 30, 2.2f);
                    if (k > 1 && k < 5) Game_($"fit{i}_game_{k}");
                }
                yield return Wait(0.6f);
            }
            // The bench: idle, part in the air, click, after.
            for (int i = 0; i < 4; i++)
            {
                Controls.aSlot = i;
                yield return null;
                Controls.aSlot = -1;
                yield return Wait(0.5f);
                while (g.Bag[(i + 2) % 4] < 1) g.Found((PartKind)((i + 2) % 4));
                Hud.I.Cards.Open(P.HeldSlot, (i + 2) % 4);
                g.Show(Game.Phase.Bag);
                for (int k = 0; k < 3; k++) yield return new WaitForEndOfFrame();
                Game_($"bench{i}_idle");
                Hud.I.Cards.Install();
                float t1 = Time.unscaledTime;
                foreach (float at in new[] { 0.3f, 0.5f, 0.68f, 0.85f, 1.6f })
                {
                    while (Time.unscaledTime < t1 + at) yield return new WaitForEndOfFrame();
                    if (i == 2 || at == 0.68f) Game_($"bench{i}_{at * 100:F0}");
                }
                g.Show(Game.Phase.Play);
                yield return null;
                yield return null;
            }
            Vector3 ahead = Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.forward, side = Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.right;
            for (int k = 0; k < 4; k++)
            {
                var l = Object.Instantiate(g.parts[k]);
                l.Toss(P.transform.position + ahead * 4 + side * (k - 1.5f) * 0.9f + Vector3.up);
            }
            yield return Wait(1.2f);
            Shot("loot", P.transform.position + ahead * 4 + Vector3.up * 0.35f, 180, 3.2f, 0.5f, 50);

            // Wounds: bullets, then a kill of every kind.
            var z0 = Stand(0, 2.4f, 0);
            yield return Wait(0.6f);
            for (int k = 0; k < 6; k++)
                Hit(z0, k < 4 ? 1 : k == 4 ? 2 : 7, Style.Bullet, 4, new Vector3(0.05f * (k % 3 - 1), 0.06f * (k / 3), 0));
            yield return Wait(0.12f);
            Shot("holes", z0.Core, 215, 1.7f);
            Shot("holes_back", z0.Core, 20, 1.7f);
            Hit(z0, 1, Style.Bullet, 60, Vector3.zero);
            yield return Wait(0.8f);
            Shot("belly", z0.Core, 220, 2.2f);
            yield return Kill("head_shot", 1, 2, Style.Shot, false);
            yield return Kill("shot_body", 2, 1, Style.Shot, false);
            yield return Kill("shot_body2", 3, 1, Style.Shot, false);
            yield return Kill("shot_body3", 0, 1, Style.Shot, false);
            yield return Kill("shot_leg", 4, 9, Style.Shot, false);
            yield return Kill("blade_half", 1, 1, Style.Blade, true);
            yield return Kill("blade", 2, 1, Style.Blade, false);
            yield return Kill("blade2", 3, 1, Style.Blade, false);
            yield return Kill("knife", 4, 2, Style.Knife, false);
            var z1 = Stand(3, 2.2f, 0);
            yield return Wait(0.5f);
            Hit(z1, 8, Style.Shot, 45, Vector3.zero);
            yield return Wait(0.25f);
            Shot("arm_off", z1.Core, 225, 2.6f);
            Clear();

            // The real thing: swords and shotgun into a crowd, seen by the player.
            foreach (int slot in new[] { 3, 1 })
            {
                Controls.aSlot = slot;
                yield return null;
                Controls.aSlot = -1;
                yield return Wait(1);
                for (int k = 0; k < 4; k++) Stand(k, 1.6f, (k - 1.5f) * 0.6f);
                yield return Wait(0.3f);
                Controls.aHold = Controls.aFire = true;
                yield return null;
                Controls.aFire = slot == 3;
                for (int k = 0; k < 6; k++)
                {
                    yield return Wait(0.24f);
                    Game_($"crowd{slot}_{k}");
                    if (slot == 1)
                    {
                        Controls.aFire = true;
                        yield return null;
                        Controls.aFire = false;
                    }
                }
                Controls.aHold = Controls.aFire = false;
                yield return Wait(1);
                Game_($"crowd{slot}_after");
                Clear();
            }
            log.WriteLine("END gallery " + n);
            Application.Quit();
        }

        IEnumerator Field(float s)
        {
            float end = Clock.Field + s;
            while (Clock.Field < end) yield return new WaitForEndOfFrame();
        }

        IEnumerator Screen(float s)
        {
            float end = Clock.Now + s;
            while (Clock.Now < end) yield return new WaitForEndOfFrame();
        }

        void Put(Vector3 at, float yaw)
        {
            var cc = P.Body;
            cc.enabled = false;
            P.transform.position = at;
            cc.enabled = true;
            P.rig.yaw = yaw;
            P.rig.pitch = 6;
            P.rig.Cut();
        }

        Zombie Stand(int i, float dist, float side, ZombieKind k)
        {
            i = (i % 5 + 5) % 5;
            var q = Quaternion.Euler(0, P.rig.yaw, 0);
            var z = Game.I.Pose(i, P.transform.position + q * new Vector3(side, 0, dist), k);
            z.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return z;
        }

        /// "-gallery -street [-night]": the empty street from many places.
        public IEnumerator Street()
        {
            var g = Game.I;
            yield return Wait(1.5f);
            Game_("title");
            g.Show(Game.Phase.Play);
            yield return Wait(4);
            var fw = Object.FindAnyObjectByType<Fireworks>();
            foreach (var (x, z, yaw) in new[]
            {
                (0.6f, -14f, 0f),
                (0.6f, -14f, 180f),
                (0f, 30f, 0f),
                (0f, 44f, 0f),
                (0f, -40f, 180f),
                (-2f, 0f, 60f),
                (1f, 12f, -60f),
                (0f, -20f, 90f),
                (0f, -20f, -90f),
                (0f, 48f, 180f)
            })
            {
                if (fw)
                    for (int i = 0; i < 3; i++) fw.Launch(1, i);
                Put(new Vector3(x, 0.05f, z), yaw);
                yield return Wait(1.9f);
                Game_($"at_{z:F0}_{yaw:F0}");
            }
            log.WriteLine("END street " + n);
            Application.Quit();
        }

        /// "-gallery -new": dodge, rage, the special zombies, the boss, the soda machine and every cut-in.
        public IEnumerator Fresh()
        {
            var g = Game.I;
            yield return Wait(0.6f);
            Game_("title");
            g.Show(Game.Phase.Play);
            yield return Wait(0.8f);
            Controls.aSlot = 1;
            yield return null;
            Controls.aSlot = -1;
            yield return Wait(1);
            Manga.I.Episode(2, g.festival);
            yield return Wait(0.9f);
            Game_("episode");
            yield return Wait(2.5f);
            // Dodge to the right, then a perfect one.
            Controls.aMove = Vector2.right;
            Controls.aDodge = true;
            yield return null;
            Controls.aDodge = false;
            Controls.aMove = Vector2.zero;
            for (int k = 0; k < 5; k++)
            {
                yield return Wait(0.06f);
                Shot($"dodge_{k}", Body, 20, 3.4f);
                if (k % 2 == 0) Game_($"dodge_game_{k}");
            }
            yield return Wait(1);
            {
                var z = Stand(1, 1.6f, 0);
                float end = Time.time + 5;
                while (!z.Threatens(P.transform.position, 0.2f) && Time.time < end) yield return new WaitForEndOfFrame();
                Controls.aMove = Vector2.left;
                Controls.aDodge = true;
                yield return null;
                Controls.aDodge = false;
                Controls.aMove = Vector2.zero;
                for (int k = 0; k < 7; k++)
                {
                    yield return Field(0.17f);
                    Game_($"perfect_{k}");
                }
                yield return Field(2);
                Clear();
                yield return Wait(0.3f);
            }
            // Rage.
            Put(new Vector3(0, 0.05f, -14), 0);
            for (int k = 0; k < 9; k++)
                Stand(k % 5, 3 + k * 0.8f, (k * 7 % 5 - 2) * 0.9f, k == 4 ? ZombieKind.Samurai : ZombieKind.Walker);
            P.Fury.Add(1);
            yield return Wait(0.3f);
            Game_("rage_full");
            Shot("rage_full_side", Body, 30, 2.6f);
            Controls.aRage = true;
            yield return null;
            Controls.aRage = false;
            for (int k = 0; k < 36; k++)
            {
                yield return Field(0.14f);
                Game_($"rage_{k:D2}");
                if (k == 3 || k == 8 || k == 11 || k == 15 || k == 19 || k == 22)
                    Shot($"rage_side_{k:D2}", Body, k < 13 ? 25 : 205, 3.2f);
            }
            Clear();
            yield return Wait(0.5f);
            // Special zombies: from the side, their card, and what they do.
            foreach (var kind in new[] { ZombieKind.Bomber, ZombieKind.Spitter, ZombieKind.Samurai })
                for (int who = 0; who < 2; who++)
                {
                    P.Heal(200);
                    Put(new Vector3(0, 0.05f, -14), 0);
                    var z = Stand((int)kind + who * 2 - 3 + who, kind == ZombieKind.Spitter ? 7 : 5.4f, 0.3f, kind);
                    yield return Wait(0.35f);
                    Shot($"{kind}{who}_front", z.Core + Vector3.down * 0.1f, 200, 3.4f);
                    Shot($"{kind}{who}_side", z.Core + Vector3.down * 0.1f, 270, 3.4f);
                    Shot($"{kind}{who}_back", z.Core + Vector3.down * 0.1f, 20, 3.4f);
                    if (who == 0)
                    {
                        Manga.I.Present(z);
                        yield return Field(0.7f);
                        Game_($"{kind}_card");
                    }
                    for (int k = 0; k < 16; k++)
                    {
                        yield return Wait(kind == ZombieKind.Bomber ? 0.3f : 0.16f);
                        if (k > 1 || who > 0) Game_($"{kind}{who}_act_{k:D2}");
                        if (kind == ZombieKind.Samurai && z && z.Threatens(P.transform.position, 0.5f))
                            Shot($"{kind}{who}_slash_{k}", z.Core, 250, 3.6f);
                    }
                    Clear();
                    yield return Wait(0.4f);
                }
            {
                var z = Stand(2, 2.4f, 0, ZombieKind.Samurai);
                yield return Wait(0.5f);
                for (int k = 0; k < 6; k++)
                {
                    Hit(z, k < 3 ? 1 : 2, Style.Blade, 60, Vector3.zero);
                    yield return Wait(0.12f);
                    Game_($"armour_{k}");
                }
                Clear();
                yield return Wait(0.5f);
            }
            // The purse, the break and the machine.
            g.Pay(6500);
            var v = g.Closest;
            if (v)
            {
                P.Heal(200);
                P.Hurt(55, v.transform.position);
                Put(v.Front, v.transform.eulerAngles.y + 180);
                yield return Wait(1);
                Game_("vendor");
                Hud.I.Kiosk.Open(v);
                g.Show(Game.Phase.Shop);
                yield return Screen(0.6f);
                Game_("shop");
                Hud.I.Kiosk.Buy(0);
                yield return Screen(0.1f);
                Game_("shop_bought");
                Hud.I.Kiosk.Buy(5);
                yield return Screen(0.3f);
                Game_("shop_trade");
                g.Show(Game.Phase.Play);
                yield return Wait(0.7f);
                Game_("shop_after");
                yield return Wait(2);
            }
            P.Heal(300);
            while (P.Hp > 31) P.Hurt(8, P.transform.position + Vector3.forward);
            yield return Wait(0.9f);
            Game_("memory");
            yield return Wait(3);
            P.Heal(300);
            // The manager.
            Put(new Vector3(0, 0.05f, -20), 180);
            var b = Stand(2, 12, 0, ZombieKind.Boss);
            yield return Wait(0.05f);
            Shot("boss_front", b.Core, 180, 9, 0.6f);
            Shot("boss_side", b.Core, 270, 9, 0.6f);
            for (int k = 0; k < 8; k++)
            {
                yield return Field(0.55f);
                Game_($"boss_card_{k}");
            }
            for (int k = 0; k < 60; k++)
            {
                yield return Wait(0.22f);
                if (P.Hp < 60) P.Heal(200);
                P.rig.yaw = Mathf.MoveTowardsAngle(P.rig.yaw, Quaternion.LookRotation(b.transform.position
                    - P.transform.position).eulerAngles.y, 40);
                if (k % 2 == 0) Game_($"boss_{k:D2}");
                if (k % 6 == 0) Shot($"boss_side_{k:D2}", b.Core, 235, 9, 1);
                if (k == 30) Hit(b, 1, Style.Blade, 900, Vector3.zero);
                if (k == 36) Hit(b, 1, Style.Blade, 700, Vector3.zero);
            }
            Hit(b, 1, Style.Blade, 9999, Vector3.zero);
            for (int k = 0; k < 12; k++)
            {
                yield return Field(0.3f);
                Game_($"boss_end_{k:D2}");
            }
            g.Show(Game.Phase.Won);
            yield return Screen(0.3f);
            Game_("won");
            g.Show(Game.Phase.Lost);
            yield return Screen(0.3f);
            Game_("lost");
            log.WriteLine("END new " + n);
            Application.Quit();
        }

        /// "-gallery -bodies": legs off, falling, getting up, crawling, covers, the manager without legs, and what happens in the middle of a wave.
        public IEnumerator Bodies()
        {
            var g = Game.I;
            yield return Wait(0.6f);
            Game_("title");
            g.Show(Game.Phase.Play);
            yield return Wait(0.6f);
            Controls.aSlot = 1;
            yield return null;
            Controls.aSlot = -1;
            yield return Wait(1);
            Put(new Vector3(0, 0.05f, -14), 0);
            // One leg, from the side and as the player sees it.
            foreach (int who in new[] { 0, 2, 4 })
            {
                var z = Stand(who, 4.6f, 0.2f);
                yield return Wait(0.7f);
                Hit(z, 6, Style.Bullet, 30, Vector3.zero);
                yield return Wait(0.5f);
                Shot($"limp{who}", z.Core + Vector3.down * 0.3f, 250, 3.6f);
                Hit(z, 6, Style.Bullet, 30, Vector3.zero);
                for (int k = 0; k < 16; k++)
                {
                    yield return Wait(k < 6 ? 0.12f : 0.3f);
                    if (!z) break;
                    Shot($"leg{who}_{k:D2}", z.Spot + Vector3.up * 0.35f, 250, 3.8f, 0.5f, 40);
                    if (k % 3 == 2) Game_($"leg{who}_game_{k:D2}");
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            // Knocked down on the back and on the face, and up again.
            foreach (int way in new[] { 1, -1 })
            {
                var z = Stand(1, 3.6f, 0);
                yield return Wait(0.5f);
                if (way < 0)
                    z.Fall(Quaternion.Euler(0, P.rig.yaw, 0) * new Vector3(0, 1.4f, -3), 0.8f);
                else Hit(z, 1, Style.Shot, 75, new Vector3(0.05f, 0.1f, 0));
                for (int k = 0; k < 16; k++)
                {
                    yield return Wait(k < 5 ? 0.12f : 0.2f);
                    if (!z) break;
                    Shot($"fall{way}_{k:D2}", z.Spot + Vector3.up * 0.5f, 250, 4, 0.4f, 40);
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            // Both legs, no arms.
            street = true;
            {
                var z = Stand(3, 5, 0);
                z.Toughen(4);
                yield return Wait(0.4f);
                Hit(z, 6, Style.Bullet, 60, Vector3.zero);
                yield return Wait(1.6f);
                Hit(z, 10, Style.Bullet, 60, Vector3.zero);
                yield return Wait(1.0f);
                Shot("nolegs", z.Core, 250, 3.4f, 0.5f, 40);
                for (int k = 0; k < 2; k++) Hit(z, k == 0 ? 4 : 8, Style.Bullet, 60, Vector3.zero);
                for (int k = 0; k < 5 && z; k++)
                {
                    yield return Wait(0.3f);
                    Shot($"worm_{k}", z.Core, 250, 3.4f, 0.5f, 40);
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            // Pounce, throw, vault, block, roof.
            {
                var z = Stand(2, 5.2f, 0, ZombieKind.Runner);
                for (int k = 0; k < 26 && z; k++)
                {
                    yield return Wait(0.09f);
                    if (k % 2 == 0) Shot($"runner_{k:D2}", (z.Spot + P.transform.position) / 2 + Vector3.up * 0.6f, 90, 6.5f, 0.6f, 44);
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            {
                var z = Stand(1, 9, 0.4f, ZombieKind.Worker);
                for (int k = 0; k < 34 && z; k++)
                {
                    yield return Wait(0.2f);
                    if (k > 8 && k % 2 == 0) Shot($"worker_{k:D2}", z.Core, 245, 4.2f, 0.3f, 42);
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            {
                var z = g.Drop(P.transform.position, ZombieKind.Walker);
                for (int k = 0; k < 18 && z; k++)
                {
                    yield return Wait(0.13f);
                    if (k % 2 == 0) Shot($"roof_{k:D2}", new Vector3(z.Spot.x, 1.6f, z.Spot.z), 210, 9, 1, 46);
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.3f);
            }
            // Covers: each one from the front, crouching behind it, a vault over it, and how it breaks.
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var c in Cover.All.ToArray())
            {
                if (!seen.Add(c.name)) continue;
                Vector3 back = c.transform.position + new Vector3(0, 0.05f, -1.05f);
                if (!c.low) back = c.transform.position + new Vector3(-0.2f, 0.05f, -2.4f);
                Put(back, 0);
                yield return Wait(0.6f);
                Shot($"cover {c.name} front", c.Middle, 20, 4.2f, 0.5f, 40);
                Controls.aCrouch = true;
                yield return null;
                Controls.aCrouch = false;
                yield return Wait(0.8f);
                Shot($"cover {c.name} side", c.Middle, 115, 4.2f, 0.3f, 42);
                Game_($"cover {c.name} crouch");
                Controls.aAim = true;
                yield return Wait(0.7f);
                Game_($"cover {c.name} aim");
                Shot($"cover {c.name} aim side", c.Middle, 115, 4.2f, 0.3f, 42);
                Controls.aAim = false;
                if (c.low && !c.gas)
                {
                    Stand(seen.Count % 5, 5, 0, ZombieKind.Walker);
                    for (int k = 0; k < 34; k++)
                    {
                        yield return Wait(0.1f);
                        if (k > 6 && k % 2 == 0) Shot($"cover {c.name} zombie {k:D2}", c.Middle, 100, 5, 0.4f, 44);
                    }
                    P.Heal(200);
                    Clear();
                }
                if (c.low)
                {
                    c.Hit(999, c.Middle, Vector3.forward);
                    for (int k = 0; k < 6; k++)
                    {
                        yield return Wait(k < 3 ? 0.13f : 0.25f);
                        Shot($"cover {c.name} break {k}", c.Middle, 115, 5, 0.6f, 44);
                    }
                }
                if (P.Crouched)
                {
                    Controls.aCrouch = true;
                    yield return null;
                    Controls.aCrouch = false;
                }
                P.Heal(200);
                yield return Wait(0.4f);
            }
            // Events.
            foreach (var e in new[] { Trouble.Kind.Gold, Trouble.Kind.Parcel, Trouble.Kind.Rain, Trouble.Kind.Rush })
            {
                Put(new Vector3(0, 0.05f, -14), 0);
                Trouble.I.Begin(e);
                for (int k = 0; k < 5; k++)
                {
                    yield return Wait(0.8f);
                    Game_($"event {e} {k}");
                }
                for (int k = 0; k < 60 && Trouble.I.Now != Trouble.Kind.None; k++)
                {
                    P.Heal(200);
                    if (e == Trouble.Kind.Parcel)
                    {
                        Put(Trouble.I.Where.Value + Vector3.down * 1.25f, 0);
                        yield return Wait(1.5f);
                        if (k < 3) Game_($"event Parcel inside {k}");
                    }
                    else
                    {
                        foreach (var z in new System.Collections.Generic.List<Zombie>(g.Alive)) Hit(z, 1, Style.Bullet, 9999, Vector3.zero);
                        yield return Wait(0.5f);
                    }
                }
                P.Heal(200);
                Clear();
                yield return Wait(0.5f);
            }
            // The manager: one knee, one leg, no legs.
            Put(new Vector3(0, 0.05f, -17), 180);
            var b = Stand(2, 13, 0, ZombieKind.Boss);
            yield return Wait(0.3f);
            b.Wake();
            yield return Field(5.2f);
            IEnumerator Watch(string n, int count, float step)
            {
                for (int k = 0; k < count && b; k++)
                {
                    yield return Wait(step);
                    if (P.Hp < 60) P.Heal(200);
                    P.rig.yaw = Mathf.MoveTowardsAngle(P.rig.yaw, Quaternion.LookRotation(b.Spot - P.transform.position).eulerAngles.y, 50);
                    if (k % 2 == 0)
                        Game_($"boss {n} {k:D2}");
                    else Shot($"boss {n} side {k:D2}", b.Spot + Vector3.up * 1.2f, 240, 9, 1.2f, 46);
                }
            }
            float leg = b.MaxHp * 0.13f;
            Hit(b, 6, Style.Bullet, leg * 0.5f, Vector3.zero);
            yield return Watch("knee", 14, 0.25f);
            Hit(b, 6, Style.Shot, leg * 0.6f, Vector3.zero);
            yield return Watch("fall", 16, 0.2f);
            yield return Watch("crawl", 60, 0.25f);
            Hit(b, 10, Style.Shot, leg * 1.1f, Vector3.zero);
            yield return Watch("legless", 24, 0.25f);
            Hit(b, 8, Style.Shot, leg * 1.1f, Vector3.zero);
            yield return Watch("onearm", 20, 0.25f);
            Hit(b, 1, Style.Blade, 9999, Vector3.zero);
            yield return Watch("end", 10, 0.3f);
            log.WriteLine($"END bodies {n}: legs={Zombie.Legs} arms={Zombie.Arms} falls={Zombie.Falls} crawls={Zombie.Crawls} pounces={Zombie.Pounces} vaults={Zombie.Vaults} throws={Zombie.Throws} covers broken={Cover.Broken}");
            Application.Quit();
        }

        /// "-gallery -checks": numbers instead of pictures. Do the hit shapes match what is seen, and can a jump leave the street?
        public IEnumerator Checks()
        {
            var g = Game.I;
            yield return Wait(0.5f);
            g.Show(Game.Phase.Play);
            yield return Wait(0.2f);
            const int Probe = 2;
            int all = 0, both = 0, shape = 0;
            for (int who = 0; who < 5; who++)
                for (int moment = 0; moment < 3; moment++)
                {
                    Clear();
                    yield return Wait(0.1f);
                    var z = Stand(who, 4, 0);
                    yield return Wait(0.45f + moment * 0.37f);
                    Physics.SyncTransforms();
                    var temp = new System.Collections.Generic.List<GameObject>();
                    foreach (var s in z.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var m = new Mesh();
                        s.BakeMesh(m, true);
                        var o = new GameObject("Probe") { layer = Probe };
                        o.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
                        o.AddComponent<MeshCollider>().sharedMesh = m;
                        temp.Add(o);
                    }
                    Physics.SyncTransforms();
                    int a1 = 0, b1 = 0, s1 = 0;
                    var miss = new int[4];
                    foreach (float yaw in new[] { 0f, 90f, 180f })
                    {
                        var q = Quaternion.Euler(0, yaw, 0);
                        for (float x = -0.7f; x <= 0.7f; x += 0.02f)
                            for (float y = 0.05f; y <= 2; y += 0.02f)
                            {
                                var from = z.transform.position + q * new Vector3(x, y, -3);
                                var dir = q * Vector3.forward;
                                bool seen = Physics.Raycast(from, dir, 6, 1 << Probe),
                                    hit = Physics.Raycast(from, dir, out var h, 6, 1 << Layers.Enemy, QueryTriggerInteraction.Ignore)
                                    && h.collider.GetComponentInParent<Zombie>() == z;
                                if (seen)
                                {
                                    a1++;
                                    if (hit)
                                        b1++;
                                    else miss[Mathf.Min(3, (int)(y / 0.5f))]++;
                                }
                                if (hit) s1++;
                            }
                    }
                    foreach (var o in temp) Object.Destroy(o);
                    all += a1;
                    both += b1;
                    shape += s1;
                    log.WriteLine($"hit shape {who}.{moment}: covers {100f * b1 / a1:F0}% of what is seen, {100f * (s1 - b1) / s1:F0}% of it is empty air; missed by height {string.Join(" ", miss)} of {a1}");
                }
            log.WriteLine($"HIT SHAPES cover {100f * both / all:F1}%, empty {100f * (shape - both) / shape:F1}%");
            Clear();

            // Runs and jumps blindly from every corner of the town: nobody may fall out of it or get stuck where there is no way back.
            int bad = 0, runs = 0;
            float far = 0;
            var starts = new System.Collections.Generic.List<Vector3>();
            for (float z = -58; z <= 70; z += 5.5f)
                for (float x = -44; x <= 47; x += 5.2f)
                    foreach (float y in new[] { 0.2f, 1, 6.6f, 9.6f })
                        if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, y, z), out var h, y > 3 ? 1.2f : 0.6f, -1)
                            && !starts.Exists(s => (s - h.position).sqrMagnitude < 4) && Town.Walk(h.position, Vector3.zero) >= 0)
                            starts.Add(h.position);
            foreach (var s in starts)
            {
                float turn = Random.Range(0, 60);
                for (int k = 0; k < 3; k++)
                {
                    Put(s + Vector3.up * 0.05f, turn + k * 120);
                    P.Heal(100);
                    Controls.aMove = Vector2.up;
                    Controls.aSprint = true;
                    float end = Time.time + 2.6f;
                    int f = 0;
                    while (Time.time < end)
                    {
                        Controls.aJump = f++ % 5 == 0;
                        yield return new WaitForEndOfFrame();
                    }
                    Controls.aJump = false;
                    Controls.aMove = Vector2.zero;
                    end = Time.time + 1.5f;
                    while (Time.time < end && !P.Grounded) yield return new WaitForEndOfFrame();
                    var p = P.transform.position;
                    runs++;
                    far = Mathf.Max(far, Mathf.Abs(p.x));
                    bool lost = p.y < -0.3f || p.z > Town.Sea || p.z < Town.South - 0.2f, cut = Town.Walk(p, new Vector3(0, 0, 0)) < 0;
                    if (!lost && !cut) continue;
                    bad++;
                    log.WriteLine($"  {(lost ? "LOST" : "no way back")}: from {s} yaw={turn + k * 120:F0} to {p}");
                }
            }
            Controls.aSprint = false;
            log.WriteLine($"EDGES {runs} runs from {starts.Count} places, {bad} bad, widest x={far:F1}");
            log.WriteLine("END checks");
            Application.Quit();
        }

        Zombie Stand(int i, float dist, float side)
        {
            var q = Quaternion.Euler(0, P.rig.yaw, 0);
            var z = Game.I.Pose(i, P.transform.position + q * new Vector3(side, 0, dist), ZombieKind.Walker);
            z.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return z;
        }

        void Clear()
        {
            foreach (var z in Object.FindObjectsByType<Zombie>(FindObjectsSortMode.None))
            {
                if (z.Alive) Hit(z, 1, Style.Bullet, 9999, Vector3.zero);
                Object.Destroy(z.gameObject);
            }
        }

        void Hit(Zombie z, int body, Style s, float damage, Vector3 off)
        {
            Physics.SyncTransforms();
            var c = z.bodies[body].GetComponent<Collider>();
            Vector3 dir = Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.forward, right = Quaternion.Euler(0, P.rig.yaw, 0) * Vector3.right,
                at = c.bounds.center + right * off.x + Vector3.up * off.y;
            if (c.Raycast(new Ray(at - dir, dir), out var h, 2)) at = h.point;
            z.Take(new Blow { damage = damage, point = at, dir = dir, along = -right, range = 2, part = c, style = s, hole = 0.019f,
                force = s == Style.Shot ? 46 : 22, finisher = finisher });
            if (s == Style.Shot) z.Blast(at, dir);
        }

        bool finisher;

        IEnumerator Kill(string name, int who, int body, Style s, bool fin)
        {
            Clear();
            yield return Wait(0.1f);
            var z = Stand(who, 2.6f, 0);
            yield return Wait(0.5f);
            var at = z.Core;
            finisher = fin;
            Hit(z, body, s, 400, Vector3.zero);
            finisher = false;
            yield return Wait(0.13f);
            Shot(name + "_a", at, 215, 3.4f, 0.3f, 40);
            yield return Wait(0.35f);
            Shot(name + "_b", at + Vector3.down * 0.2f, 215, 3.8f, 0.5f, 42);
            yield return Wait(1.4f);
            Shot(name + "_c", at + Vector3.down * 0.9f, 200, 3.2f, 1.5f, 46);
        }
    }
}
