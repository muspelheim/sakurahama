using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What the special zombies add: armour, a belly that explodes, dinner that comes back up, and the doom of the rage strike.
    public partial class Zombie
    {
        public const float BossScale = 2.3f;
        public bool Big => kind == ZombieKind.Boss;
        public float Girth => Big ? 0.75f : 0;
        public float MaxHp { get; private set; }
        public bool Doomed { get; private set; }
        /// Things hanging on the body, and which body carries them.
        public (GameObject go, int body)[] Gear
        {
            get
            {
                var own = new[] { (helmet, 2), (band, 2), (kabuto, 2), (cuirass, 1), (padL, 3), (padR, 7), (blade, 8), (belly, 0),
                    (sign, 8) };
                return worn.Count == 0 ? own : System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(own, worn));
            }
        }
        readonly float[] plate = new float[11];
        float fuse, spitAt, nextSpit, clangAt;
        bool exploded;
        Renderer[] glow;
        MaterialPropertyBlock block;
        static readonly int Tint = Shader.PropertyToID("_BaseColor"), Glow = Shader.PropertyToID("_Glow");

        void Equip(ZombieKind k)
        {
            bool sam = k == ZombieKind.Samurai, boss = k == ZombieKind.Boss && Lord == Lord.Manager;
            void On(GameObject g, bool on)
            {
                if (g) g.SetActive(on);
            }
            On(helmet, k == ZombieKind.Worker);
            On(band, k == ZombieKind.Spitter);
            On(kabuto, sam || boss);
            On(cuirass, sam || boss);
            On(padL, sam || boss);
            On(padR, sam || boss);
            On(blade, sam);
            On(belly, k == ZombieKind.Bomber);
            On(sign, boss);
            System.Array.Clear(plate, 0, plate.Length);
            plate[2] = Breed.helmet;
            plate[1] = Breed.armour;
            plate[3] = plate[7] = Breed.pads;
            if (Big)
            {
                plate[2] = Part.helmet;
                plate[1] = Part.armour;
                plate[3] = plate[7] = Part.pads;
                foreach (int i in new[] { 4, 5, 6, 8, 9, 10 }) plate[i] = Part.shell;
            }
            if (Big && bossMoves) anim.runtimeAnimatorController = bossMoves;
            carry = sam || Big && !Robot ? 1 : 0;
            if (carry > 0) anim.SetLayerWeight(1, 1);
            if (belly) glow = belly.GetComponentsInChildren<Renderer>(true);
            nextSpit = Time.time + Random.Range(1f, 3f);
        }

        float carry;

        /// The weapon arm is held up except while it strikes.
        void Hold()
        {
            if (!Alive || !anim.enabled || kind != ZombieKind.Samurai && !Big || gone[7] || Robot) return;
            bool free = Big ? act != Move.Asleep && act != Move.Walk : Time.time < attackEnd || Time.time < stunned || !blade;
            float want = free ? 0 : 1;
            if (carry == want) return;
            carry = Mathf.MoveTowards(carry, want, Time.deltaTime * 7);
            anim.SetLayerWeight(1, carry);
        }

        /// Would a blow land here in a moment? That is when a dodge counts as perfect.
        public bool Threatens(Vector3 at, float within)
        {
            float left = attackAt - Time.time;
            if (!Alive || attackAt < 0 || left > within || left < -0.02f) return false;
            Vector3 d = at - Spot;
            d.y = 0;
            return d.magnitude < reach + 0.45f;
        }

        /// True when a plate took the blow; what goes through stays in b.damage.
        bool Guarded(ref Blow b, int i)
        {
            int k = i == 0 ? 1 : i;
            if (plate[k] <= 0) return false;
            bool shot = b.style == Style.Shot, blade = b.style == Style.Blade, knife = b.style == Style.Knife;
            plate[k] -= b.damage * (shot ? 1.5f : blade ? 1.3f : 1);
            Fx.I.Sparks(b.point, -b.dir);
            if (Time.time > clangAt)
            {
                clangAt = Time.time + 0.06f;
                Sfx.Play(Sfx.Clang, b.point, 0.55f, Random.Range(1.1f, 1.5f));
            }
            b.damage *= knife ? 0.6f : blade ? 0.4f : shot ? 0.25f : 0.12f;
            if (plate[k] <= 0) Break(k, b);
            return true;
        }

        float nextBlock;

        /// The part-time samurai has read one book about it: now and then a bullet meets the blade.
        bool Deflect(Blow b, int i)
        {
            if (kind != ZombieKind.Samurai || b.style != Style.Bullet || !blade || !blade.activeSelf || gone[7] || pose != Pose.Up
                || flying || Time.time < attackEnd || Time.time < stunned || Time.time < nextBlock || i == 5 || i == 6 || i == 9
                || i == 10 || Vector3.Dot(b.dir, transform.forward) > -0.4f || Random.value > 0.6f)
                return false;
            nextBlock = Time.time + 0.55f;
            stunned = Time.time + 0.35f;
            Act("Block");
            Vector3 at = b.point - b.dir * 0.25f;
            Fx.I.Sparks(at, -b.dir);
            Fx.I.Sparks(at, Vector3.up);
            Sfx.Play(Sfx.Clang, at, 0.8f, Random.Range(1.3f, 1.6f));
            if (Hud.I) Hud.I.Shout("カキン！", at + Vector3.up * 0.3f, 1.2f);
            return true;
        }

        void Break(int k, Blow b)
        {
            var g = casing.TryGetValue(k, out var w) ? w : k == 2 ? kabuto : k == 1 ? cuirass : k == 3 ? padL : padR;
            if (Robot) Unwrap(k, b);
            if (g && g.activeSelf) Toss(g, b.dir * 2.5f + Vector3.up * 4.5f);
            Sfx.Play(Sfx.Clang, b.point, 1, 0.7f);
            Fx.I.Glitter(b.point, new Color(1, 0.8f, 0.35f), 24, 4);
            if (Hud.I) Hud.I.Shout("\u30d1\u30ea\u30fc\u30f3\uff01", b.point + Vector3.up * 0.3f, Big ? 1.8f : 1.2f);
            if (Big)
            {
                Fury.I.Add(0.08f);
                return;
            }
            if (pose == Pose.Up)
            {
                Act("Hit");
                stunned = Time.time + 0.9f;
                attackAt = -1;
            }
            if (!Alive) return;
            if (k == 2)
                Manga.I?.Say(Manga.Who.Zombie, "\u0428\u043b\u0435\u043c \u0431\u044b\u043b \u0430\u0440\u0435\u043d\u0434\u043e\u0432\u0430\u043d\u043d\u044b\u0439!..", 0.5f);
        }

        /// Off it comes, and it rolls down the street.
        void Toss(GameObject g, Vector3 v)
        {
            if (!g) return;
            float s = g.transform.lossyScale.x;
            g.transform.SetParent(null, true);
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Debris;
            var f = g.GetComponent<MeshFilter>();
            if (f && !g.GetComponent<Collider>())
            {
                var c = g.AddComponent<BoxCollider>();
                c.center = f.sharedMesh.bounds.center;
                c.size = f.sharedMesh.bounds.size * 0.85f;
            }
            var r = g.AddComponent<Rigidbody>();
            r.mass = 2 * s;
            r.linearVelocity = v;
            r.angularVelocity = Random.onUnitSphere * 9;
            Destroy(g, 14);
            worn.RemoveAll(w => w.go == g);
            if (g == helmet)
                helmet = null;
            else if (g == band)
                band = null;
            else if (g == kabuto)
                kabuto = null;
            else if (g == cuirass)
                cuirass = null;
            else if (g == padL)
                padL = null;
            else if (g == padR)
                padR = null;
            else if (g == blade)
                blade = null;
            else if (g == belly)
                belly = null;
            else if (g == sign) sign = null;
        }

        /// A star on the edge of the sword: now is the moment to dodge.
        void Gleam()
        {
            if (blade)
            {
                Fx.I.Glitter(blade.transform.position + blade.transform.forward * 0.5f, new Color(0.8f, 0.95f, 1), 10, 1.4f);
                Sfx.Play(Sfx.Ting, transform.position, 0.45f, 1.3f);
            }
        }

        /// Bomber and spitter do something besides walking. True = busy.
        bool Special(Player p, Vector3 to, float dist, float now)
        {
            if (kind == ZombieKind.Bomber)
            {
                if (fuse <= 0 && dist < 4.6f && !p.Dead && Sees(p))
                {
                    Light(1.7f);
                    Sfx.Play(Sfx.Groan, transform.position, 1, 1.7f);
                    if (Hud.I) Hud.I.Shout("\u6e80\u8179\u2026\uff01", Core + Vector3.up * 0.6f, 1.1f);
                }
                else if (fuse > now + 0.25f && dist < 0.95f) fuse = now + 0.25f;
                Swell(now);
                return false;
            }
            if (kind != ZombieKind.Spitter) return false;
            if (spitAt > 0)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 300 * Time.deltaTime);
                if (now < spitAt) return true;
                spitAt = -1;
                if (!gone[2])
                {
                    Vector3 mouth = headBone.position + transform.forward * 0.16f + Vector3.up * 0.04f;
                    Spew.Throw(mouth, p.Chest + p.Velocity * 0.35f + Vector3.down * 0.35f);
                    Sfx.Play(Sfx.Spit, mouth, 0.9f, Random.Range(0.9f, 1.1f));
                }
            }
            if (now > nextSpit && now > stunned && now > attackEnd && dist > 2.6f && dist < 12.5f && !p.Dead && Game.Playing && !gone[2]
                && Sees(p))
            {
                nextSpit = now + Random.Range(3.2f, 4.6f);
                spitAt = now + 0.62f;
                attackEnd = now + 1.5f;
                attackAt = -1;
                Act("Spit");
                if (Hud.I) Hud.I.Shout("\u3046\u3063\u2026", headBone.position + Vector3.up * 0.35f, 0.9f);
                return true;
            }
            return dist < 6.5f && dist > 2 && Sees(p);   // keeps its distance: it knows what it ate
        }

        float seenAt;
        bool seen;

        bool Sees(Player p)
        {
            if (Time.time > seenAt)
            {
                seenAt = Time.time + 0.2f;
                seen = !Physics.Linecast(headBone.position, p.Chest, Layers.World, QueryTriggerInteraction.Ignore);
            }
            return seen;
        }

        void Light(float seconds)
        {
            fuse = Time.time + seconds;
            lit = Time.time;
        }

        float lit;

        /// The belly pumps up and blinks faster and faster.
        void Swell(float now)
        {
            if (fuse <= 0 || !belly) return;
            float u = Mathf.InverseLerp(lit, fuse, now), beat = Mathf.Sin(Mathf.Pow(u, 1.7f) * 60);
            belly.transform.localScale = Vector3.one * (1 + 0.32f * u + 0.05f * beat);
            block ??= new MaterialPropertyBlock();
            block.SetColor(Tint, Color.Lerp(Color.white, new Color(1, 0.18f, 0.12f), (beat * 0.5f + 0.5f) * (0.35f + 0.65f * u)));
            block.SetFloat(Glow, (beat * 0.5f + 0.5f) * 1.6f * u);
            foreach (var r in glow)
                if (r) r.SetPropertyBlock(block);
        }

        /// All you can eat, for everybody within four metres.
        void Explode()
        {
            if (exploded) return;
            exploded = true;
            fuse = 0;
            if (skirt) skirt.enabled = false;
            Vector3 at = Core;
            bool was = Alive;
            DropHeld();
            if (was)
            {
                Alive = false;
                deadAt = Time.time;
                nav.enabled = false;
                anim.enabled = false;
                Game.I.Killed(this, new Blow { style = Style.Shot, point = at });
            }
            Gore.I.Burst(at, Vector3.up * 1.4f, 90);
            Gore.I.Chunks(at, Vector3.up * 5, 18);
            Gore.I.Eyes(at, Vector3.up * 6);
            Gore.I.Pool(Spot);
            Gore.I.Pool(Spot);
            if (belly) belly.SetActive(false);
            foreach (var b in bodies)
                if (!gone[System.Array.IndexOf(bodies, b)])
                {
                    b.gameObject.layer = Layers.Ragdoll;
                    b.isKinematic = false;
                    b.linearVelocity = Random.insideUnitSphere * 4 + Vector3.up * 5;
                }
            foreach (var l in new[] { Limb.Head, Limb.ArmL, Limb.ArmR, Limb.LegL, Limb.LegR })
                if (!gone[Owns[(int)l][0]]) Sever(l, Random.onUnitSphere * 5 + Vector3.up * 5, true);
            Boom.At(at, 3.9f, 46, 230, 90, this);
        }

        LineRenderer cutLine;
        float cutAt;
        Vector3 cutDir;

        /// Cut already, but it has not noticed yet: it stands still with a thin bright line across it.
        public void Doom(bool on, float showAt)
        {
            if (!on)
            {
                Doomed = false;
                if (Alive && anim) anim.speed = 1;
                if (cutLine)
                {
                    Destroy(cutLine.gameObject);
                    cutLine = null;
                }
                return;
            }
            if (!Alive) return;
            Doomed = true;
            attackAt = spitAt = -1;
            DropHeld();
            anim.speed = 0;
            cutAt = showAt;
            cutLine = new GameObject("Cut").AddComponent<LineRenderer>();
            cutLine.sharedMaterial = Player.I.melee.slashMat;
            cutLine.positionCount = 2;
            cutLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cutLine.enabled = false;
            cutDir = Quaternion.Euler(0, 0, Random.Range(-24f, 24f)) * Vector3.right;
        }

        void Gleaming()
        {
            if (!cutLine) return;
            float t = (Clock.Field - cutAt) / 0.14f;
            cutLine.enabled = t > 0;
            if (t <= 0) return;
            var cam = Player.I.rig.cam.transform;
            Vector3 d = cam.rotation * cutDir * (Big ? 1.6f : 0.62f) * Mathf.Clamp01(t), o = Core - cam.forward * (Big ? 0.6f : 0.25f);
            cutLine.SetPosition(0, o - d);
            cutLine.SetPosition(1, o + d);
            cutLine.widthMultiplier = (Big ? 0.05f : 0.022f) * (1 + 1.6f * Mathf.Exp(-t));
            cutLine.widthCurve = Thin;
            cutLine.startColor = cutLine.endColor = new Color(1, 0.85f + 0.15f * Mathf.Sin(Clock.Field * 40), 0.95f, 1);
        }

        static readonly AnimationCurve Thin = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.5f, 1), new Keyframe(1, 0));
    }

    /// A family programme cannot show what a drunk section chief brings up, so it is a rainbow.
    public class Spew : MonoBehaviour
    {
        Vector3 vel, last;
        float born;
        readonly Transform[] tail = new Transform[7];
        readonly Vector3[] way = new Vector3[40];
        int n;
        static Mesh ball;

        static GameObject Blob(string name, Transform parent, float size)
        {
            if (!ball)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball = s.GetComponent<MeshFilter>().sharedMesh;
                Destroy(s);
            }
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = ball;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Fx.I.rainbowMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.localScale = Vector3.one * size;
            return g;
        }

        public static void Throw(Vector3 from, Vector3 to)
        {
            var g = Blob("Spew", null, 0.24f);
            g.transform.position = from;
            var s = g.AddComponent<Spew>();
            Vector3 d = to - from;
            float flat = new Vector2(d.x, d.z).magnitude, t = Mathf.Clamp(flat / 10.5f, 0.25f, 1.3f);
            s.vel = new Vector3(d.x / t, d.y / t + 0.5f * G * t, d.z / t);
            s.born = Time.time;
            s.last = from;
            for (int i = 0; i < s.tail.Length; i++)
            {
                s.tail[i] = Blob("Drop", null, 0.20f - 0.018f * i).transform;
                s.tail[i].position = from;
            }
        }

        const float G = 11;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            vel += Vector3.down * (G * dt);
            Vector3 a = transform.position, b = a + vel * dt;
            var p = Player.I;
            for (int i = way.Length - 1; i > 0; i--) way[i] = way[i - 1];
            way[0] = b;
            if (n < way.Length) n++;
            transform.position = b;
            transform.localScale = Vector3.one * (0.24f + 0.03f * Mathf.Sin(Time.time * 30));
            for (int i = 0; i < tail.Length; i++) tail[i].position = way[Mathf.Min(n - 1, 2 + i * 3)] + Vector3.up * 0.01f * i;
            if (Vector3.Distance(b, p.Chest) < 0.45f || Vector3.Distance(b, p.transform.position + Vector3.up * 0.7f) < 0.42f)
            {
                if (!p.Dodging)
                {
                    Splash(b);
                    p.Hurt(14, a - vel.normalized);
                    Manga.I?.Say(Manga.Who.Mio, "\u041d\u043e\u0432\u0430\u044f \u0448\u043a\u043e\u043b\u044c\u043d\u0430\u044f \u0444\u043e\u0440\u043c\u0430. \u041d\u041e. \u0412\u0410. \u042f.", 0.7f);
                    End();
                    return;
                }
                p.Hurt(14, a);
            }
            if (Physics.Linecast(a, b, out var h, Layers.World, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y > 0.6f) Puddle.Drop(h.point);
                Splash(h.point + h.normal * 0.1f);
                End();
            }
            else if (Time.time > born + 4) End();
        }

        static void Splash(Vector3 at)
        {
            Sfx.Play(Sfx.Splat, at, 0.7f, 1.3f);
            for (int i = 0; i < 5; i++) Fx.I.Glitter(at, Color.HSVToRGB(i / 5f, 0.75f, 1), 5, 3);
        }

        void End()
        {
            foreach (var t in tail)
                if (t) Destroy(t.gameObject);
            Destroy(gameObject);
        }

        /// Slippery, bright, and it stings.
        public class Puddle : MonoBehaviour
        {
            float born, bite, size;
            const float Life = 6.5f;

            public static void Drop(Vector3 at)
            {
                var g = Blob("Puddle", null, 0.01f);
                g.transform.position = at + Vector3.up * 0.005f;
                var d = g.AddComponent<Puddle>();
                d.born = Time.time;
                d.size = Random.Range(1.7f, 2.1f);
            }

            void Update()
            {
                float t = Time.time - born;
                if (t > Life)
                {
                    Destroy(gameObject);
                    return;
                }
                float s = size * Mathf.SmoothStep(0, 1, t / 0.3f) * Mathf.SmoothStep(0, 1, (Life - t) / 0.8f);
                transform.localScale = new Vector3(s, 0.05f, s * 0.85f);
                var p = Player.I;
                Vector3 d = p.transform.position - transform.position;
                float y = d.y;
                d.y = 0;
                if (d.magnitude < s * 0.46f && y < 0.25f && p.Grounded && Time.time > bite)
                {
                    bite = Time.time + 0.7f;
                    if (!p.Dodging) p.Hurt(5, transform.position);
                }
            }
        }
    }
}
