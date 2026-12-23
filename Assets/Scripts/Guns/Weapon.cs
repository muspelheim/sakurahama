using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    public enum WeaponKind { Pistol, Shotgun, Rifle, Swords }
    public enum PartKind { Power, Speed, Size, Control }

    /// What a weapon does before any part is fitted.
    public class Spec
    {
        public string name, jp;
        public float damage, cycle, cone, aimCone, reload, kick, near, far, reach, hole, force;
        public int mag, pellets, pierce;
        public bool auto;

        static readonly Spec[] all =
        {
            new Spec { name = "PISTOL", jp = "\u62f3\u9283", damage = 36, cycle = 0.15f, cone = 0.9f, aimCone = 0.2f, reload = 1.05f,
                kick = 24, near = 14, far = 45, hole = 0.017f, force = 20, mag = 12, pellets = 1, pierce = 1 },
            new Spec { name = "SHOTGUN", jp = "\u6563\u5f3e\u9283", damage = 15, cycle = 0.68f, cone = 3.1f, aimCone = 1.7f,
                reload = 0.40f, kick = 60, near = 6, far = 28, hole = 0.019f, force = 46, mag = 6, pellets = 9, pierce = 1 },
            new Spec { name = "RIFLE", jp = "\u5c0f\u9283", damage = 26, cycle = 0.105f, cone = 1.5f, aimCone = 0.4f, reload = 1.6f,
                kick = 13, near = 20, far = 60, hole = 0.019f, force = 16, mag = 30, pellets = 1, pierce = 2, auto = true },
            new Spec { name = "TWIN SWORDS", jp = "\u4e8c\u5200\u6d41", damage = 62, cycle = 0.40f, reach = 2.0f, force = 26, auto = true },
        };
        public static Spec Of(WeaponKind k) => all[(int)k];
    }

    /// One of the four weapons, with up to three parts of each kind fitted. Swords only keep their numbers here: Melee swings them.
    public class Weapon : MonoBehaviour
    {
        public const int MaxLevel = 3;
        public WeaponKind kind;
        public Transform muzzle, loadAt, port, gripR, gripL, slide, mag, bladeR, bladeL;
        public Light flash;
        public Renderer flashMesh;
        public GameObject[] mods;   // what a fitted part looks like, one per PartKind
        public Transform holster, holsterL;   // where it hangs while another weapon is in her hands
        public bool Evolved { get; private set; }
        GameObject[] form;
        [System.NonSerialized] public readonly int[] level = new int[4];
        readonly float[] popAt = { -9, -9, -9, -9 };
        readonly List<Transform>[] pivots = new List<Transform>[4];
        Transform home;

        public Spec S => Spec.Of(kind);
        public bool Blade => kind == WeaponKind.Swords;
        public float Damage => DamageAt(level[0]) * Player.Might * Perks.Now.damage;
        public float Cycle => CycleAt(level[1]) / Clock.Haste / Perks.Now.rate;
        public int Capacity => Mathf.Max(1, Mathf.RoundToInt(CapacityAt(level[2]) * Perks.Now.mag));
        public float Reach => ReachAt(level[2]) * (Evolved ? 1.25f : 1);
        float DamageAt(float l) => S.damage * (1 + 0.30f * l);
        float CycleAt(float l) => S.cycle / (1 + 0.22f * l);
        int CapacityAt(float l) => Mathf.RoundToInt(S.mag * (1 + 0.34f * l));
        float ReachAt(float l) => S.reach * (1 + 0.15f * l);
        float ReloadAt(float l) => S.reload / (1 + 0.28f * l);
        /// Half angle a sword strike covers.
        public float Arc => ArcAt(level[3]);
        float ArcAt(float l) => 60 + 14 * l;
        float Cone(bool aim) => (aim ? S.aimCone : S.cone) * (1 - 0.2f * level[3]) + heat * (aim ? 0.6f : 1.6f);

        public int Ammo { get; private set; }
        public bool Reloading { get; private set; }
        public float LastShot { get; private set; } = -99;
        public float LastHit { get; private set; } = -99;
        public bool LastHitKill { get; private set; }
        public float LeftHandAway { get; private set; }

        float recoil, recoilVel, heat, loadStart, loadEnd;
        int cue;
        bool ejected = true, dropped, ready;
        Vector3 slideRest, magRest;

        void Awake() => Setup();

        void Setup()
        {
            if (ready) return;
            ready = true;
            Ammo = Capacity;
            if (!Blade) home = transform.parent;
            for (int i = 0; i < 4; i++)
            {
                pivots[i] = new List<Transform>();
                if (!mods[i]) continue;
                Hinge(mods[i], i);
                var t = mods[i].GetComponent<Twin>();
                if (t && t.other) Hinge(t.other, i);
            }
            if (slide) slideRest = slide.localPosition;
            if (mag) magRest = mag.localPosition;
            if (flashMesh)
            {
                flashMesh.enabled = false;
                flash.enabled = false;
            }
            Dress();
        }

        /// Numbers for the weapon card: now and with one more part.
        public string Stat(PartKind p, float l) => p switch
        {
            PartKind.Power => Mathf.RoundToInt(DamageAt(l) * Mathf.Max(1, S.pellets)).ToString(),
            PartKind.Speed => (1 / CycleAt(l)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "/s",
            PartKind.Size => Blade ? ReachAt(l).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m"
                : CapacityAt(l).ToString(),
            _ => Blade ? Mathf.RoundToInt(ArcAt(l) * 2) + "\u00b0"
                : (ReloadAt(l) * (kind == WeaponKind.Shotgun ? S.mag : 1)).ToString("0.0",
                System.Globalization.CultureInfo.InvariantCulture) + " s"
        };
        public string StatName(PartKind p) => p switch
        {
            PartKind.Power => "POWER",
            PartKind.Speed => Blade ? "STRIKES" : "FIRE RATE",
            PartKind.Size => Blade ? "REACH" : "MAGAZINE",
            _ => Blade ? "SWEEP" : "RELOAD"
        };

        public bool Fit(PartKind p)
        {
            if (level[(int)p] >= MaxLevel) return false;
            int was = Capacity;
            level[(int)p]++;
            if (!Blade && p == PartKind.Size) Ammo += Capacity - was;   // the new magazine comes loaded
            Dress();
            Pop(p);
            return true;
        }

        /// A part grows from its own middle, not from the butt of the gun.
        void Hinge(GameObject g, int kind)
        {
            var t = g.transform;
            if (t.parent.name == "Hinge")
            {
                pivots[kind].Add(t.parent);
                return;
            }
            var h = new GameObject("Hinge").transform;
            h.gameObject.layer = g.layer;
            h.SetParent(t.parent, false);
            h.position = t.TransformPoint(g.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            t.SetParent(h, true);
            pivots[kind].Add(h);
        }

        public void Pop(PartKind p) { popAt[(int)p] = Time.unscaledTime; }

        /// Where a part of this kind goes.
        public Vector3 Spot(PartKind p)
        {
            Setup();
            return pivots[(int)p].Count > 0 ? pivots[(int)p][0].position : transform.position;
        }

        /// The model on the bench shows the same parts.
        public void Copy(Weapon w)
        {
            Setup();
            w.level.CopyTo(level, 0);
            Dress();
        }

        /// Every level is visible: the part gets bigger, and a new one bounces into place.
        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                float t = Time.unscaledTime - popAt[i];
                if (t > 1 && t < 1e6f && popAt[i] > 0) popAt[i] = -9;
                if (pivots[i] == null) continue;
                float bounce = t < 1 ? 1 + 1.1f * Mathf.Exp(-6.5f * t) * Mathf.Cos(17 * t) : 1,
                    s = (1 + (i == 1 ? 0.07f : 0.17f) * Mathf.Max(0, level[i] - 1)) * bounce;
                foreach (var h in pivots[i])
                    if (h.localScale.x != s) h.localScale = Vector3.one * s;
            }
        }

        void Dress()
        {
            for (int i = 0; i < mods.Length; i++)
                if (mods[i])
                {
                    mods[i].SetActive(level[i] > 0);
                }
            if (Blade)
                foreach (var b in new[] { bladeR, bladeL })
                {
                    var steel = b.Find("Steel");
                    if (steel) steel.localScale = new Vector3(1, 1, 1 + 0.13f * level[2]);
                }
        }

        void Calm()
        {
            Setup();
            Reloading = false;
            LeftHandAway = 0;
            ejected = true;
            if (mag)
            {
                mag.gameObject.SetActive(true);
                mag.localPosition = magRest;
            }
            if (slide) slide.localPosition = slideRest;
            if (flash)
            {
                flash.enabled = false;
                flashMesh.enabled = false;
            }
        }

        public void Draw()
        {
            Calm();
            LastShot = Mathf.Min(LastShot, Time.time - 0.5f);
            if (!Blade)
            {
                transform.SetParent(home, true);
                return;
            }
            bladeR.SetParent(transform, true);
            bladeL.SetParent(transform, true);
            Fish(1);
        }

        /// Two whole tunas do not fit on a girl's hip: on the belt they shrink.
        void Fish(float size)
        {
            if (form == null) return;
            foreach (var f in form)
                if (f) f.transform.localScale = Vector3.one * size;
        }

        /// Hangs on her until it is needed again.
        public void Stow()
        {
            Calm();
            if (!Blade)
            {
                Hang(transform, holster);
                return;
            }
            bladeL.gameObject.SetActive(true);
            Hang(bladeR, holster);
            Hang(bladeL, holsterL);
            Fish(0.6f);
        }

        /// Only the pistol and one heavy weapon are with her; the others stay at home, scabbards included.
        public void Carry(bool on)
        {
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!Blade) return;
            holster.gameObject.SetActive(on);
            holsterL.gameObject.SetActive(on);
        }

        /// Out of her hands for a moment without going back to the holster.
        public void Hide(bool on)
        {
            if (Blade)
            {
                bladeR.gameObject.SetActive(!on);
                bladeL.gameObject.SetActive(!on);
            }
            else gameObject.SetActive(!on);
        }

        /// The last step: another shell over the same machine.
        public void Evolve()
        {
            Evolved = true;
            var model = Form.Of(kind).model;
            if (!Blade)
            {
                form = new[] { Stock.Make(model, transform.position, transform.rotation, transform) };
                Paint(form[0]);
                return;
            }
            form = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                var b = i == 0 ? bladeR : bladeL;
                form[i] = Stock.Make(model, b.position, b.rotation, b);
                Paint(form[i]);
                foreach (var r in b.Find("Steel").GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
        }

        void Paint(GameObject g)
        {
            if (!g) return;
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
        }

        /// The parts move over from the weapon she traded in.
        public void Inherit(Weapon w)
        {
            Setup();
            w.Setup();
            w.level.CopyTo(level, 0);
            System.Array.Clear(w.level, 0, 4);
            w.Dress();
            Dress();
            Ammo = Capacity;
        }

        static void Hang(Transform t, Transform at)
        {
            t.SetParent(at, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
        }

        public void Jolt(float power) => recoilVel += power;

        public void Tick(bool press, bool held, bool reload)
        {
            float now = Time.time, t = now - LastShot;
            heat = Mathf.MoveTowards(heat, 0, Time.deltaTime * 1.6f);
            if (Blade) return;
            bool shells = kind == WeaponKind.Shotgun;
            if (!ejected && t > (shells ? 0.40f : 0.03f) * Cycle)
            {
                ejected = true;
                Fx.I.Shell(port.position, transform, shells);
                if (shells) Sfx.Play(Sfx.Pump, transform.position, 0.55f, 1);
            }

            if ((press || held && S.auto) && t > Cycle)
            {
                if (Ammo > 0 && (shells || !Reloading))
                    Shoot();
                else StartReload();
            }
            else if (reload || (Ammo == 0 && t > Cycle)) StartReload();
            if (!Reloading) return;

            float phase = Mathf.InverseLerp(loadStart, loadEnd, now);
            if (shells)
            {
                LeftHandAway = Mathf.Sin(phase * Mathf.PI) * 0.98f + 0.02f;
                if (phase < 1) return;
                Ammo++;
                loadStart = now;
                loadEnd = now + ReloadAt(level[3]) / Clock.Haste / Perks.Now.reload;
                Sfx.Play(Sfx.Insert, transform.position, 0.6f, Random.Range(0.95f, 1.08f));
                if (Ammo >= Capacity)
                {
                    Reloading = false;
                    Sfx.Play(Sfx.Pump, transform.position, 0.5f, 1.08f);
                    Perks.Loaded(this);
                }
                return;
            }
            // Magazine out, hand to the pouch, new one in, bolt.
            LeftHandAway = phase < 0.82f ? Mathf.Clamp01(Mathf.Min(phase / 0.2f, (0.82f - phase) / 0.24f)) * 0.98f + 0.02f : 0;
            mag.gameObject.SetActive(phase < 0.14f || phase > 0.70f);
            mag.localPosition = magRest + Vector3.down * (phase < 0.14f ? phase * 0.9f : phase < 0.82f ? (0.82f - phase) * 0.55f : 0);
            if (cue == 0 && phase > 0.1f)
            {
                cue = 1;
                Sfx.Play(Sfx.MagOut, transform.position, 0.5f, 1);
            }
            if (cue == 1 && phase > 0.80f)
            {
                cue = 2;
                Sfx.Play(Sfx.Insert, transform.position, 0.7f, 0.9f);
            }
            if (phase >= 1)
            {
                Reloading = false;
                Ammo = Capacity;
                mag.localPosition = magRest;
                Sfx.Play(Sfx.Pump, transform.position, 0.45f, 1.25f);
                Perks.Loaded(this);
            }
        }

        /// Full again, whoever paid for it.
        public void Fill()
        {
            Reloading = false;
            LeftHandAway = 0;
            Ammo = Capacity;
            if (!mag) return;
            mag.gameObject.SetActive(true);
            mag.localPosition = magRest;
        }

        void StartReload()
        {
            if (Reloading || Ammo >= Capacity) return;
            Reloading = true;
            cue = 0;
            loadStart = Time.time;
            loadEnd = Time.time + ReloadAt(level[3]) / Clock.Haste / Perks.Now.reload + (kind == WeaponKind.Shotgun ? 0.05f : 0);
        }

        class Tally
        {
            public Zombie z;
            public int n;
            public Vector3 point, dir;
            public float range;
        }

        static readonly List<Tally> tally = new List<Tally>();

        void Shoot()
        {
            Reloading = false;
            Ammo--;
            LastShot = Time.time;
            ejected = false;
            var p = Player.I;
            var rig = p.rig;
            rig.Kick(S.kick * (p.Aiming ? 0.77f : 1));
            recoilVel += S.kick * 0.087f;
            flash.enabled = true;
            flashMesh.enabled = true;
            float big = kind == WeaponKind.Shotgun ? 1 : 0.62f;
            flashMesh.transform.localScale = Vector3.one * (big * Mathf.Lerp(0.35f, 0.75f,
                Mathf.InverseLerp(0.5f, 2.6f, Vector3.Distance(rig.transform.position, flashMesh.transform.position))));
            flashMesh.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
            Sfx.Play(kind == WeaponKind.Shotgun ? Sfx.Shot : kind == WeaponKind.Pistol ? Sfx.Pistol : Sfx.Rifle, transform.position,
                kind == WeaponKind.Rifle ? 0.7f : 1, Random.Range(0.96f, 1.04f));
            Birds.Scare(transform.position, 22);

            Physics.SyncTransforms();   // hit the zombies where they are drawn, not where they stood a physics step ago
            float cone = Cone(p.Aiming);
            tally.Clear();
            any = kill = false;
            for (int i = 0; i < S.pellets; i++)
            {
                var off = i == 0 && S.pellets > 1 ? Vector2.zero : Random.insideUnitCircle * cone;
                Bullet(Quaternion.LookRotation(rig.Forward) * Quaternion.Euler(off.y, off.x, 0) * Vector3.forward, i % 3 == 0);
            }
            foreach (var t in tally)
                if (t.n >= 5 && t.range < 7) t.z.Blast(t.point, t.dir);   // most of the shot in one body
            heat = Mathf.Min(1, heat + (S.auto ? 0.13f : 0.2f));
            if (any) Landed(kill);
            Perks.Fired(this);
        }

        static bool any, kill;

        public void Landed(bool killed)
        {
            LastHit = Time.time;
            LastHitKill = killed;
            if (killed) Sfx.Play(Sfx.Kill, Player.I.transform.position, 0.35f, 1);
        }

        /// First what is under the crosshair, then whoever stands between her and that point: the lens hangs beside her, so a zombie in her face is not under the crosshair.
        void Bullet(Vector3 dir, bool trace)
        {
            const float range = 70;
            const QueryTriggerInteraction no = QueryTriggerInteraction.Ignore;
            int enemy = Layers.Foe;
            var rig = Player.I.rig;
            Vector3 from = rig.RayOrigin, end = from + dir * range, chest = Player.I.Chest;
            float gone = 0;
            Zombie last = null;
            for (int n = 0; n < S.pierce; n++)
            {
                bool hit = Physics.Raycast(from, dir, out var h, range, Layers.Shootable, no);
                var z = hit ? h.collider.GetComponentInParent<Zombie>() : null;
                // A hair's breadth past a zombie still counts as a hit.
                if (!z && Physics.SphereCast(from, 0.045f, dir, out var near, hit ? h.distance : range, enemy, no))
                {
                    h = near;
                    hit = true;
                    z = h.collider.GetComponentInParent<Zombie>();
                }
                if (hit)
                    end = h.point;
                else if (n > 0) break;
                if (n == 0)
                {
                    Vector3 to = end - chest;
                    if (Physics.Raycast(chest, to, out var face, to.magnitude - 0.05f, enemy, no))
                    {
                        h = face;
                        hit = true;
                        end = h.point;
                        z = h.collider.GetComponentInParent<Zombie>();
                        dir = to.normalized;
                    }
                }
                if (!hit) break;
                gone = Vector3.Distance(chest, h.point);
                if (!z)
                {
                    Fx.I.Impact(h.point, h.normal);
                    Perks.Wall(this, h.point, h.normal, Damage);
                    var c0 = Cover.Of(h.collider);
                    if (c0) c0.Hit(Damage * (c0.gas ? 1 : 0.12f), h.point, dir);
                    break;
                }
                if (z != last)
                {
                    bool was = z.Alive;
                    float fall = Mathf.Lerp(1, 0.4f, Mathf.InverseLerp(S.near, S.far, gone));
                    z.Take(new Blow { damage = Damage * fall, point = h.point, dir = dir, range = gone, part = h.collider,
                        style = S.pellets > 1 ? Style.Shot : Style.Bullet, hole = S.hole * (1 + 0.12f * level[0]), force = S.force });
                    any = true;
                    kill |= was && !z.Alive;
                    last = z;
                    var t = tally.Find(q => q.z == z);
                    if (t == null) tally.Add(t = new Tally { z = z, point = h.point, dir = dir, range = gone });
                    t.n++;
                }
                from = h.point + dir * 0.35f;
            }
            // Bodies on the ground do not stop a bullet, but they do not ignore it either.
            Vector3 lie = end - rig.RayOrigin;
            if (Physics.Raycast(rig.RayOrigin, lie, out var c, lie.magnitude + 0.3f, 1 << Layers.Ragdoll | 1 << Layers.Debris, no))
            {
                var z = c.collider.GetComponentInParent<Zombie>();
                if (c.collider.gameObject.layer == Layers.Debris)
                {
                    Fx.I.Impact(c.point, c.normal);
                    Trap.Of(c.collider)?.Hit(Damage, dir);
                    if (c.rigidbody && !c.rigidbody.isKinematic)
                        c.rigidbody.AddForceAtPosition((dir + Vector3.up * 0.35f) * (S.force * 0.22f), c.point, ForceMode.Impulse);
                }
                else if (z)
                    z.Take(new Blow { damage = Damage, point = c.point, dir = dir, range = c.distance, part = c.collider,
                        style = S.pellets > 1 ? Style.Shot : Style.Bullet, hole = S.hole, force = S.force * 0.5f });
                else Gore.I.Burst(c.point, dir, 3);
            }
            if (trace) Fx.I.Tracer(muzzle.position, end);
        }

        public void Place(Vector3 pos, Quaternion rot)
        {
            float dt = Mathf.Min(Time.deltaTime, 1 / 30f), t = Time.time - LastShot;
            recoilVel += (-recoil * 420 - recoilVel * 30) * dt;
            recoil += recoilVel * dt;
            if (Reloading) rot *= Quaternion.Euler(-14, 0, kind == WeaponKind.Pistol ? -18 : -28);
            transform.SetPositionAndRotation(pos - rot * Vector3.forward * recoil * 0.45f, rot * Quaternion.Euler(-recoil * 46, 0, 0));
            float a = kind == WeaponKind.Shotgun ? 0.26f : 0, b = kind == WeaponKind.Shotgun ? 0.91f : 0.8f, u = t / Cycle, back = u < a
                || u > b ? 0 : Mathf.Sin(Mathf.InverseLerp(a, b, u) * Mathf.PI);
            if (kind == WeaponKind.Pistol && Ammo == 0) back = 1;
            slide.localPosition = slideRest + Vector3.back * ((kind == WeaponKind.Shotgun ? 0.085f : 0.035f) * back);
            if (!Reloading) LeftHandAway = Mathf.MoveTowards(LeftHandAway, 0, dt * 5);
            if (t > 0.05f)
            {
                flash.enabled = false;
                flashMesh.enabled = false;
            }
        }

        public void Drop()
        {
            if (dropped) return;
            dropped = true;
            if (Blade)
            {
                foreach (var b in new[] { bladeR, bladeL })
                    Fall(b.gameObject, new Vector3(0, 0, 0.28f), new Vector3(0.03f, 0.04f, 0.8f));
                return;
            }
            Fall(gameObject, kind == WeaponKind.Pistol ? new Vector3(0, 0.01f, 0.05f) : new Vector3(0, 0, 0.38f),
                kind == WeaponKind.Pistol ? new Vector3(0.03f, 0.12f, 0.18f) : new Vector3(0.05f, 0.1f, 0.78f));
        }

        static void Fall(GameObject g, Vector3 c, Vector3 s)
        {
            var b = g.AddComponent<BoxCollider>();
            b.center = c;
            b.size = s;
            g.layer = Layers.Debris;
            g.transform.SetParent(null);
            var r = g.AddComponent<Rigidbody>();
            r.linearVelocity = Vector3.up * 1.4f + Random.insideUnitSphere * 0.4f;
            r.angularVelocity = Random.insideUnitSphere * 3;
        }
    }
}
