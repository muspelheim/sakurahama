using UnityEngine;

namespace Street
{
    /// Movement, health, weapons in hand and the procedural upper body: torso twist, head look and two-bone arms.
    [RequireComponent(typeof(CharacterController))] public class Player : MonoBehaviour
    {
        public static Player I { get; private set; }

        public Animator anim;
        public Transform model;
        public CameraRig rig;
        public Weapon[] weapons;   // in WeaponKind order
        public Melee melee;
        public SkinnedMeshRenderer[] skins;
        public float maxHp = 100;

        public Weapon gun { get; private set; }
        public float Hp { get; private set; }
        public bool Dead { get; private set; }
        public bool Aiming { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Sprinting => sprint;
        public float LastHurt { get; private set; } = -99;
        public float LastBlock { get; private set; } = -99;
        public Vector3 Velocity => vel;
        /// Middle of the shoulders: shots and strikes start here.
        public Vector3 Chest => (right.up.position + left.up.position) / 2;
        internal float ModelYaw => modelYaw;
        public CharacterController Body => cc;
        public Climber Climb { get; private set; }
        /// The rope she hangs on.
        public Zip Wire { get; set; }
        public Transform Hips { get; private set; }
        public Aura Glow { get; private set; }
        public Fury Fury { get; private set; }
        public Toss Toss { get; private set; }
        public Evolve Evolve { get; private set; }
        public Finisher Finish { get; private set; }
        /// Her own seconds: they run faster than the world's in slow motion.
        public float Age { get; private set; }

        // Dodge: a burst sideways that nothing can hit. In the last moment before a blow it slows the world down.
        const float DashTime = 0.27f, DashSpeed = 13;
        float dashAt = -9;
        Vector3 dashDir;
        bool perfect;
        public bool Dodging => Age - dashAt < DashTime + 0.07f;
        public float LastPerfect { get; private set; } = -99;

        // Crouch: low behind a cover. Aiming or shooting brings her up for as long as it takes.
        bool low;
        float duck, shownDuck, snareUntil = -9, kickAt;
        bool coverTold;
        public bool Crouched => duck > 0.5f;
        public bool Snared => Age < snareUntil;

        /// Something has her by the ankle. A dodge tears her loose.
        /// Wind, a shock wave: carries her along, but not faster than 'most'.
        public void Push(Vector3 v, float most = 10)
        {
            if (gale.magnitude < most) gale = Vector3.ClampMagnitude(gale + v, most);
        }

        public void Snare(float seconds)
        {
            if (Dodging || Dead || Stunt.Now || Cart.Ridden) return;
            snareUntil = Age + seconds;
            sprint = false;
            if (Hud.I) Hud.I.Toast("GRABBED     CTRL  tear loose");
        }

        const float Gravity = 18, JumpSpeed = 5.7f;
        CharacterController cc;
        Vector3 vel, shove, lunge, gale;
        float vy, modelYaw, yawVel, ready = 1, lower, step, air, jumpAsk = -9, jumpedAt = -9, draw = 1, stepOffset, blood, shownBlood = -1;
        bool sprint, reverse;
        int leaps;

        Transform spine, chest, upper, head;
        internal Limbs right, left;

        internal class Limbs
        {
            public bool isRight;
            public Transform up, low, hand;
            public Quaternion grip;   // hand-local frame: z = fingers, y = back of hand
            public Transform[] curl;
            public Quaternion[] rest;
            public Vector3[] axis;
            public float[] angle;
            public bool fist;
        }

        void Awake()
        {
            I = this;
            Hp = maxHp;
            cc = GetComponent<CharacterController>();
            stepOffset = cc.stepOffset;
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            upper = anim.GetBoneTransform(HumanBodyBones.UpperChest);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            Hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            Might = 1;
            Clock.Haste = 1;
            Stunt.Clear();
            Fury = gameObject.AddComponent<Fury>();
            Evolve = gameObject.AddComponent<Evolve>();
            Finish = gameObject.AddComponent<Finisher>();
            Glow = gameObject.AddComponent<Aura>();
            Toss = gameObject.AddComponent<Toss>();
            Climb = gameObject.AddComponent<Climber>();
            right = Bind(true);
            left = Bind(false);
            modelYaw = transform.eulerAngles.y;
            rig.yaw = modelYaw;
            foreach (var w in weapons)
            {
                w.Stow();
                w.Carry(Carries((int)w.kind));
            }
            Take(weapons[Heavy], false);
            draw = 1;
        }

        /// The one heavy weapon that comes along with the pistol. Kept between runs, so a restart brings back the same one.
        public static int Heavy = (int)WeaponKind.Shotgun;
        /// Damage of everything she does; overtime soda raises it.
        public static float Might = 1;
        public static bool Carries(int i) => i == 0 || i == Heavy;
        /// Slot 0 = pistol, slot 1 = the heavy one.
        public Weapon Carried(int slot) => weapons[slot == 0 ? 0 : Heavy];
        public int HeldSlot => Held == weapons[0] ? 0 : 1;

        /// Another heavy weapon instead of the present one. A trade moves the fitted parts over.
        public void Arm(int heavy, bool trade = false)
        {
            if (heavy <= 0 || heavy == Heavy) return;
            Weapon old = weapons[Heavy], w = weapons[heavy];
            StopFit();
            melee.Cancel();
            w.Carry(true);
            w.Stow();
            if (trade) w.Inherit(old);
            Heavy = heavy;
            if (gun == old)
                Take(w, false);
            else if (wish == old) wish = w;
            old.Carry(false);
            ChangedAt = Time.unscaledTime;
            if (trade) Quirks.Moved();
            Perks.Refresh();
            if (Evolve.Ripe(w)) Evolve.Ask(w);
        }

        /// Puts the weapon in her hands away first, then draws the other one.
        public void Equip(int i, bool sound = true)
        {
            var w = weapons[i];
            if (!Carries(i) || w == Held) return;
            ChangedAt = Time.unscaledTime;
            loud = sound;
            wish = w == gun ? null : w;
            StopFit();
            if (wish) melee.Cancel();
        }

        Weapon wish;
        bool loud;
        float cycled;
        /// The weapon she holds or is about to draw.
        public Weapon Held => wish ? wish : gun;
        public float ChangedAt { get; private set; } = -99;

        void Take(Weapon w, bool sound)
        {
            if (gun) gun.Stow();
            gun = w;
            w.Draw();
            draw = 0;
            if (Evolve) Perks.Refresh();
            wish = null;
            if (sound) Sfx.Play(w.Blade ? Sfx.Unsheathe : Sfx.Pump, transform.position, 0.4f, w.Blade ? 1 : 1.15f);
        }

        // Fitting a part in the fight: weapon up, part out of the pouch, onto its place, click.
        const float FitTime = 1.05f, FitClick = 0.55f;
        float fitAt = -9;
        bool fitted;
        PartKind fitPart;
        Transform fitMesh;
        float FitT => Time.time - fitAt;
        public bool Fitting => FitT < FitTime;
        internal float FitClock => FitT;
        /// 0 = normal pose, 1 = weapon held up for the part.
        internal float FitWeight
        {
            get
            {
                float t = FitT;
                return t >= FitTime ? 0 : Mathf.SmoothStep(0, 1, t / 0.2f) * Mathf.SmoothStep(0, 1, (FitTime - t) / 0.24f);
            }
        }

        public bool BeginFit(PartKind k)
        {
            if (Fitting || Dead || wish || draw < 0.9f || melee.Busy || gun.Reloading) return false;
            fitAt = Time.time;
            fitted = false;
            fitPart = k;
            if (fitMesh) Destroy(fitMesh.gameObject);
            fitMesh = Instantiate(Game.I.parts[(int)k].body, transform);
            fitMesh.localScale = Vector3.one * 0.36f;
            Sfx.Play(Sfx.MagOut, transform.position, 0.5f, 1.2f);
            return true;
        }

        /// Shooting, a strike or a hit interrupts; the part stays in the bag.
        void StopFit()
        {
            fitAt = -9;
            if (fitMesh)
            {
                Destroy(fitMesh.gameObject);
                fitMesh = null;
            }
        }

        /// Path of the left hand: pouch, place of the part, press, back to 'rest'.
        internal Vector3 FitHand(Vector3 rest, Vector3 spot)
        {
            float t = FitT;
            Vector3 pouch = chest.position + model.rotation * new Vector3(-0.13f, -0.24f, 0.12f),
                side = spot - Quaternion.Euler(0, rig.yaw, 0) * new Vector3(0.05f, 0.05f, 0.02f), p;
            if (t < 0.2f)
                p = Vector3.Lerp(rest, pouch, Mathf.SmoothStep(0, 1, t / 0.2f));
            else if (t < FitClick)
                p = Vector3.Lerp(pouch, spot, Mathf.Pow((t - 0.2f) / (FitClick - 0.2f), 2))
                    + Vector3.up * 0.07f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.2f, FitClick, t));
            else if (t < 0.78f)
                p = Vector3.Lerp(spot, side, Mathf.SmoothStep(0, 1, (t - FitClick) / 0.23f));
            else p = Vector3.Lerp(side, rest, Mathf.SmoothStep(0, 1, (t - 0.78f) / 0.24f));
            if (fitMesh)
            {
                fitMesh.gameObject.SetActive(t > 0.17f);
                fitMesh.SetPositionAndRotation(p, Quaternion.Euler(20, rig.yaw + 60 + 200 * t, 70));
            }
            return p;
        }

        void FitStep()
        {
            if (!Fitting)
            {
                if (fitMesh) StopFit();
                return;
            }
            if (fitted || FitT < FitClick) return;
            fitted = true;
            if (fitMesh)
            {
                Destroy(fitMesh.gameObject);
                fitMesh = null;
            }
            Game.I.Fit(fitPart, gun);
            var at = gun.Spot(fitPart);
            gun.Jolt(3.2f);
            Fx.I.Fitted(at, Garage.Tints[(int)fitPart]);
            if (Hud.I) Hud.I.Shout("\u30ab\u30c1\u30c3\uff01", at + Vector3.up * 0.12f, 0.75f);
        }

        Limbs Bind(bool r)
        {
            HumanBodyBones B(HumanBodyBones l, HumanBodyBones rr) => r ? rr : l;
            var a = new Limbs { isRight = r, up = anim.GetBoneTransform(B(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm)),
                low = anim.GetBoneTransform(B(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm)),
                hand = anim.GetBoneTransform(B(HumanBodyBones.LeftHand, HumanBodyBones.RightHand)) };
            var mid = anim.GetBoneTransform(B(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal));
            var idx = anim.GetBoneTransform(B(HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal));
            var lit = anim.GetBoneTransform(B(HumanBodyBones.LeftLittleProximal, HumanBodyBones.RightLittleProximal));
            Vector3 fingers = a.hand.InverseTransformDirection(mid.position - a.hand.position).normalized;
            Vector3 across = a.hand.InverseTransformDirection(idx.position - lit.position).normalized;
            Vector3 back = Vector3.Cross(fingers, across) * (r ? 1 : -1);
            a.grip = Quaternion.LookRotation(fingers, back);

            int first = (int)(r ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            a.curl = new Transform[12];
            a.rest = new Quaternion[12];
            a.axis = new Vector3[12];
            a.angle = new float[12];
            for (int i = 0; i < 12; i++)
            {
                var b = anim.GetBoneTransform((HumanBodyBones)(first + i));
                a.curl[i] = b;
                if (!b) continue;
                a.rest[i] = b.localRotation;
                a.axis[i] = b.InverseTransformDirection(a.hand.TransformDirection(across)) * (r ? 1 : -1);
                a.angle[i] = (i % 3) switch { 0 => 52, 1 => 62, _ => 38 };
            }
            return a;
        }

        void Update()
        {
            float dt = Time.deltaTime * Clock.Haste, now = Time.time;
            Age += dt;
            anim.speed = Stunt.Now ? Mathf.Min(40, 1 / Mathf.Max(0.01f, Time.timeScale)) : Clock.Haste;
            var scene = Stunt.Now;
            if (scene && !Dead)
            {
                if (Game.Playing) scene.Step();
                if (!scene.On) return;
                Aiming = sprint = false;
                vel = shove = lunge = Vector3.zero;
                vy = -2;
                step = 0;
                slideAt = -9;
                modelYaw = Mathf.MoveTowardsAngle(modelYaw, scene.Yaw, Clock.Delta * 900);
                model.rotation = Quaternion.Euler(0, modelYaw, 0);
                anim.SetFloat("Speed", scene.Walk);
                anim.SetBool("Air", false);
                anim.SetBool("Slide", false);
                anim.SetBool("Crouch", false);
                return;
            }
            bool live = Game.Playing && !Dead;
            if (live && Controls.Rage && Fury.Begin()) return;
            var mv = live ? Controls.Move : Vector2.zero;
            if (live)
            {
                rig.Look(Controls.Look);
                if (Controls.Turn) rig.QuickTurn(Game.I.ThreatTurn(rig.yaw));
                int slot = Controls.Slot;
                bool other = Controls.Last;
                if (Controls.Cycle != 0 && now > cycled + 0.16f && !Toss.Aiming)
                {
                    cycled = now;
                    other = true;
                }
                if (Controls.Auto)
                    Arm(slot);
                else slot = slot == 0 ? 0 : slot == 1 ? Heavy : -1;
                if (slot < 0 && other) slot = HeldSlot == 0 ? Heavy : 0;
                if (slot >= 0) Equip(slot);
                if (Fitting && (Controls.Fire || Controls.Melee) && !fitted) StopFit();
                Aiming = Controls.Aim;
                if (Controls.Crouch)
                {
                    if (sprint && Grounded && vel.sqrMagnitude > 16 && !Cart.Ridden)
                        Slide();
                    else if (!Sliding) low = !low;
                }
                if (Controls.Jump)
                {
                    jumpAsk = now;
                    low = false;
                    if (Cart.Ridden) Cart.Ridden.Off();
                    if (Wire) LetGo(4.2f);
                    slideAt = -9;
                }
                if (Controls.Sprint && mv.y > 0.3f) low = false;
                if (Controls.Dodge && Age > dashAt + 0.55f * Perks.Now.dodge && air < 0.25f && !Wire)
                {
                    if (Cart.Ridden) Cart.Ridden.Off();
                    Dash(mv);
                }
                if (Controls.Melee && !Cart.Ridden && !Wire)
                {
                    var victim = Finish.Victim();
                    if (victim && Finish.Begin(victim)) return;
                    melee.Tanto();
                }
                Toss.Step(draw > 0.7f && !wish && !melee.Knife && !Fitting);
                bool free = draw > 0.7f && !wish && !melee.Busy && !Fitting && !Toss.Held;
                if (gun.Blade)
                {
                    if (Controls.FireHeld && draw > 0.7f && !wish && !Fitting && !Toss.Busy) melee.Swords();
                }
                else if (!Fitting) gun.Tick(free && Controls.Fire, free && Controls.FireHeld, free && Controls.Reload);
            }
            else
            {
                Aiming = false;
                Wire = null;
            }
            if (wish)
            {
                draw = Mathf.MoveTowards(draw, 0, dt * 7);
                if (draw <= 0) Take(wish, loud);
            }
            else draw = Mathf.MoveTowards(draw, 1, dt * 4.2f);
            FitStep();

            bool dash = Age - dashAt < DashTime, slide = Sliding && !dash;
            var cart = live ? Cart.Ridden : null;
            sprint = live && !dash && !slide && !cart && Controls.Sprint && mv.y > 0.3f && !Aiming && !gun.Reloading && !Fitting
                && !melee.Busy && now > gun.LastShot + 0.35f;
            bool down = slide || live && low && !cart && !dash && Grounded && !Aiming && !melee.Busy && !Fitting
                && now > gun.LastShot + 0.45f;
            duck = Mathf.MoveTowards(duck, down ? 1 : 0, dt * (slide ? 12 : 6.5f));
            rig.Duck = duck;
            if (duck != shownDuck)
            {
                shownDuck = duck;
                float tall = Mathf.Lerp(1.42f, 0.96f, duck);
                cc.height = tall;
                cc.center = new Vector3(0, tall / 2 + 0.04f, 0);
            }
            if (Snared) sprint = false;
            float top = duck > 0.3f ? 1.9f : Aiming ? 2.1f : sprint ? gun.Blade ? 6.6f : 6.0f : 3.9f;
            top *= Perks.Now.walk;
            Vector3 goal = Quaternion.Euler(0, rig.yaw, 0) * new Vector3(mv.x, 0, mv.y) * top;
            if (Snared) goal *= 0.28f;
            vel = Vector3.MoveTowards(vel, goal, (Grounded ? goal.sqrMagnitude > 0.01f ? 24 : 34 : 9) * dt);
            // Bodies push softly: PhysX would throw her out of a crowd by a metre in one frame.
            Vector3 push = Vector3.zero;
            foreach (var z in Game.I.Alive)
            {
                if (z.Fallen) continue;
                Vector3 d = transform.position - z.Bulk;
                if (d.y > (z.Low ? 0.35f : 1.1f)) continue;
                d.y = 0;
                float m = d.magnitude, own = (z.Low ? 0.50f : 0.66f) + z.Girth;
                if (m > own || m < 0.001f || dash || slide || cart) continue;
                d /= m;
                push += d * ((own - m) * 10);
                float into = -Vector3.Dot(vel, d);
                if (into > 0) vel += d * (into * Mathf.InverseLerp(own, own - 0.24f, m));
            }
            shove = Vector3.Lerp(shove, Vector3.ClampMagnitude(push, 2.6f), 1 - Mathf.Exp(-14 * dt));
            lunge = Vector3.MoveTowards(lunge, Vector3.zero, 16 * dt);
            gale = Vector3.MoveTowards(gale, Vector3.zero, 18 * dt);

            // Jump: a press shortly before landing or just after leaving an edge still counts.
            Grounded = cc.isGrounded && vy <= 0;
            air = Grounded ? 0 : air + dt;
            if (Grounded)
            {
                if (vy < -5) Sfx.Play(Sfx.Land, transform.position, 0.45f, 1);
                if (vy < -9.5f && live) Stomp(-vy);
                vy = -2;
            }
            if (live && !Snared && now - jumpAsk < 0.13f && air < 0.1f && now > jumpedAt + 0.3f)
            {
                vy = JumpSpeed * Perks.Now.jump;
                jumpedAt = now;
                jumpAsk = -9;
                Grounded = false;
                air = 0.2f;
                leaps = 0;
                Sfx.Play(Sfx.Jump, transform.position, 0.35f, Random.Range(0.95f, 1.1f));
            }
            else if (live && !Snared && now - jumpAsk < 0.13f && air > 0.15f && leaps < Perks.Now.leaps && now > jumpedAt + 0.2f)
            {
                leaps++;
                vy = JumpSpeed * Perks.Now.jump;
                jumpedAt = now;
                jumpAsk = -9;
                Sfx.Play(Sfx.Jump, transform.position, 0.5f, 1.4f);
                Fx.I.Ring(transform.position, 0.2f, 1.1f, 0.3f, new Color(0.8f, 0.7f, 1));
                Fx.I.Petals(transform.position, 14, 3);
            }
            cc.stepOffset = Grounded ? stepOffset : 0.02f;
            if (dash)
            {
                float u = (Age - dashAt) / DashTime;
                vel = dashDir * (DashSpeed * (1 - 0.55f * u * u));
                if (Age + dt - dashAt >= DashTime) vel = dashDir * top;
                lunge = Vector3.zero;
            }
            else if (slide) Skid();
            if (cart)
            {
                vel = cart.Drive(mv, dt);
                shove = lunge = Vector3.zero;
            }
            if (Wire)
                Dangle(dt);
            else
            {
                vy -= Gravity * Perks.Now.gravity * dt;
                var hit = cc.Move((vel + shove + lunge + gale + Vector3.up * vy) * dt);
                if ((hit & CollisionFlags.Above) != 0 && vy > 0) vy = 0;
            }

            float speed = vel.magnitude, face = rig.yaw;
            if (speed > 0.3f)
            {
                float travel = Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, d = Mathf.DeltaAngle(rig.yaw, travel);
                if (sprint)
                {
                    face = travel;
                    reverse = false;
                }
                else
                {
                    if (Mathf.Abs(d) > (reverse ? 82 : 100))
                    {
                        reverse = true;
                        d = Mathf.DeltaAngle(rig.yaw, travel + 180);
                    }
                    else reverse = false;
                    face = rig.yaw + Mathf.Clamp(d, -70, 70);
                }
            }
            if (slide)
            {
                face = Mathf.Atan2(slideDir.x, slideDir.z) * Mathf.Rad2Deg;
                reverse = false;
            }
            if (cart) face = cart.Yaw;
            if (!Dead) modelYaw = Mathf.SmoothDampAngle(modelYaw, face, ref yawVel, 0.09f);
            float tip = Mathf.Sin(Mathf.PI * Mathf.Clamp01((Age - dashAt) / (DashTime + 0.12f))) * 24;
            model.rotation = Quaternion.AngleAxis(tip, Vector3.Cross(Vector3.up, dashDir)) * Quaternion.Euler(0, modelYaw, 0);
            // Fast enough, she stands on the lower bar and lets the wheels do the work.
            perch = Mathf.MoveTowards(perch, cart && speed > 4.2f ? 1 : 0, dt * 5);
            model.localPosition = Vector3.down * (0.004f * tip) + Vector3.up * (0.16f * perch);
            anim.SetBool("Slide", slide);
            anim.SetFloat("Speed", dash ? 6 : perch > 0.5f ? 0 : speed, 0.08f, dt);
            anim.SetFloat("Dir", reverse ? -1 : 1);
            anim.SetBool("Air", air > 0.12f);
            anim.SetBool("Crouch", duck > 0.35f && !slide);
            if (!coverTold && live && Game.I.Alive.Count > 0 && duck == 0 && Cover.Near(transform.position, 1.1f))
            {
                coverTold = true;
                if (Hud.I) Hud.I.Toast("C     crouch behind it");
            }
            if (speed > 2 && now > kickAt)
            {
                kickAt = now + 0.05f;
                Loose.Kick(transform.position + vel.normalized * 0.2f, vel);
            }

            if (Grounded && !slide && perch < 0.5f) step += speed * dt;
            if (speed > 1 && step > (sprint ? 1.7f : 1.15f))
            {
                step = 0;
                Sfx.Play(Sfx.Step, transform.position, sprint ? 0.32f : 0.2f, Random.Range(0.9f, 1.15f));
            }
            if (live && Hp < maxHp * 0.35f && now > LastHurt + 6) Hp = Mathf.Min(maxHp * 0.35f, Hp + 4 * dt);
            blood = Mathf.MoveTowards(blood, 0, dt * 0.006f);
            if (Mathf.Abs(blood - shownBlood) > 0.02f) Stain();
        }

        /// Down the rope: the trolley leads, she follows with a swing.
        void Dangle(float dt)
        {
            if (dt <= 0) return;
            if (!(Wire.Advance(dt) is Vector3 feet))
            {
                LetGo(1.5f);
                return;
            }
            Vector3 was = transform.position, now = Vector3.Lerp(was, feet, 1 - Mathf.Exp(-16 * dt));
            cc.enabled = false;
            transform.position = now;
            cc.enabled = true;
            vel = Vector3.ProjectOnPlane(now - was, Vector3.up) / dt;
            shove = lunge = gale = Vector3.zero;
            vy = 0;
            air = 0.3f;
            Grounded = false;
        }

        public void LetGo(float lift)
        {
            if (!Wire) return;
            vel = Vector3.ProjectOnPlane(Wire.Way, Vector3.up).normalized * 7;
            vy = lift;
            jumpAsk = -9;
            Wire = null;
            Sfx.Play(Sfx.Jump, transform.position, 0.4f, 1.1f);
        }

        public static int Stomps;

        /// Down from a roof: whoever stands there breaks the fall.
        void Stomp(float speed)
        {
            Vector3 me = transform.position;
            float r = Mathf.Lerp(1.7f, 2.8f, (speed - 9.5f) / 6);
            int n = 0;
            for (int i = Game.I.Alive.Count - 1; i >= 0; i--)
            {
                if (i >= Game.I.Alive.Count) continue;
                var z = Game.I.Alive[i];
                Vector3 d = z.Spot - me;
                if (Mathf.Abs(d.y) > 1.3f || Vector3.ProjectOnPlane(d, Vector3.up).magnitude > r + z.Girth) continue;
                n++;
                Vector3 off = Vector3.ProjectOnPlane(d, Vector3.up).normalized;
                Perks.Echo(z, (z.Big ? 160 : 45) + speed * 5, me + Vector3.up * 0.2f, Style.Shot, 50);
                if (z.Alive && !z.Big) z.Fall(off * 5 + Vector3.up * 4.5f, 1.5f);
            }
            Fx.I.Ring(me, 0.3f, r + 0.4f, 0.32f, new Color(1, 0.93f, 0.8f));
            Fx.I.Dust(me, r, 14, new Color(0.95f, 0.92f, 0.88f), 0.4f);
            Loose.Push(me, r, Vector3.up * 3, 4);
            rig.Shake(n > 0 ? 0.35f : 0.12f);
            Sfx.Play(Sfx.Land, me, 1, 0.6f);
            if (n == 0) return;
            Stomps += n;
            Sfx.Play(Sfx.Splat, me, 0.9f, 0.7f);
            Fury.Add(0.05f * n);
            Hud.I?.Shout(n > 2 ? "メテオ着地！！" : "ドスン！！", me + Vector3.up * 1.6f, 2);
        }

        // Slide: out of a run, feet first, under the arms and through the legs of whoever stands there. The gun keeps firing.
        const float SlideTime = 0.85f;
        float slideAt = -9, perch;
        Vector3 slideDir;
        readonly System.Collections.Generic.List<Zombie> tripped = new System.Collections.Generic.List<Zombie>();
        public bool Sliding => Age - slideAt < SlideTime;

        void Slide()
        {
            slideAt = Age;
            slideDir = vel.normalized;
            low = false;
            tripped.Clear();
            StopFit();
            Sfx.Play(Sfx.Dash, transform.position, 0.5f, 0.8f);
        }

        void Skid()
        {
            float u = (Age - slideAt) / SlideTime;
            vel = slideDir * Mathf.Lerp(9.2f, 4.2f, u * u);
            lunge = Vector3.zero;
            if (Time.frameCount % 3 == 0)
                Fx.I.Dust(transform.position + slideDir * 0.3f, 0.5f, 2, new Color(1, 0.97f, 0.94f, 0.8f), 0.24f);
            for (int i = Game.I.Alive.Count - 1; i >= 0; i--)
            {
                if (i >= Game.I.Alive.Count) continue;
                var z = Game.I.Alive[i];
                Vector3 d = z.Spot - transform.position;
                if (z.Big || z.Fallen || tripped.Contains(z) || Mathf.Abs(d.y) > 0.8f) continue;
                d.y = 0;
                if (d.magnitude > 1.05f || Vector3.Dot(d, slideDir) < -0.3f) continue;
                tripped.Add(z);
                z.Fall(slideDir * 4.4f + Vector3.up * 3.4f, 1.6f, z.Spot + Vector3.up * 0.15f, slideDir * 40);
                Sfx.Play(Sfx.Land, z.Spot, 0.9f, 0.8f);
                Hud.I?.Shout(tripped.Count > 2 ? "ストライク！！" : "スパーン！", z.Core, 1.4f);
                Fury.Add(0.03f);
                rig.Shake(0.15f);
            }
        }

        void Dash(Vector2 mv)
        {
            var q = Quaternion.Euler(0, rig.yaw, 0);
            dashDir = mv.sqrMagnitude > 0.04f ? q * new Vector3(mv.x, 0, mv.y).normalized : q * Vector3.back;
            dashAt = Age;
            perfect = false;
            snareUntil = -9;
            StopFit();
            melee.Cancel();
            Glow.Trail(DashTime + 0.04f);
            Sfx.Play(Sfx.Dash, transform.position, 0.6f, Random.Range(1.05f, 1.2f));
            Fx.I.Dust(transform.position, 1.4f, 7, new Color(1, 0.97f, 0.95f), 0.22f);
            foreach (var z in Game.I.Alive)
                if (z.Threatens(transform.position, 0.30f))
                {
                    Perfect();
                    break;
                }
            if (!perfect) Perks.Dodged(false);
        }

        /// The blow went through an afterimage.
        void Perfect()
        {
            if (perfect) return;
            perfect = true;
            LastPerfect = Clock.Field;
            Game.I.Slow(0.2f, 1.9f);
            Fury.Add(0.17f);
            Sfx.Play(Sfx.Slow, transform.position, 0.7f, 1.3f);
            Sfx.Play(Sfx.Ting, transform.position, 0.6f, 1.2f);
            if (Manga.I != null) Manga.I.Dodged();
            Perks.Dodged(true);
        }

        /// The weapon comes out of its holster again.
        internal void Redraw()
        {
            draw = 0;
            ready = 1;
        }

        /// Leans and turns the torso; the head keeps looking ahead.
        internal void Bend(float lean, float twist, Quaternion body, float nod)
        {
            var part = Quaternion.AngleAxis(lean / 3, body * Vector3.right) * Quaternion.AngleAxis(twist / 3, Vector3.up);
            Twist(spine, part);
            Twist(chest, part);
            Twist(upper ? upper : chest, part);
            if (head) head.rotation = Quaternion.Slerp(head.rotation, body * Quaternion.Euler(nod, 0, 0), 0.9f);
        }

        /// A step into the strike.
        internal void Lunge(float speed) => lunge = Quaternion.Euler(0, rig.yaw, 0) * Vector3.forward * speed;

        void LateUpdate()
        {
            if (Stunt.Now && !Dead)
            {
                if (Game.Playing)
                {
                    rig.Tick(false, Clock.Delta);
                    Stunt.Now.Pose();
                }
                return;
            }
            float dt = Time.deltaTime * Clock.Haste;
            rig.Tick(Aiming && !gun.Blade || Fitting, dt);
            if (Dead) return;

            bool hot = Aiming || Toss.Busy || gun.Reloading || melee.Busy || Fitting || Time.time < gun.LastShot + 1.6f;
            ready = Mathf.MoveTowards(ready, sprint ? 0 : 1, dt * 5);
            lower = Mathf.MoveTowards(lower, hot ? 0 : 1, dt * (hot ? 9 : 2.5f));
            melee.Advance();

            bool pistol = gun.kind == WeaponKind.Pistol;
            float twist = Mathf.Clamp(Mathf.DeltaAngle(modelYaw, rig.yaw), -85, 85) + (gun.Blade ? 0 : pistol ? 8 : 24) * ready
                + melee.Twist;
            float pitch = Mathf.DeltaAngle(0, rig.pitch) * ready;
            Vector3 rightAxis = Quaternion.Euler(0, rig.yaw, 0) * Vector3.right;
            var part = Quaternion.AngleAxis(pitch * 0.22f + melee.Lean, rightAxis) * Quaternion.AngleAxis(twist / 3, Vector3.up);
            Twist(spine, part);
            Twist(chest, part);
            Twist(upper ? upper : chest, part);
            if (head)
                head.rotation = Quaternion.Slerp(head.rotation, Quaternion.Euler(rig.pitch * 0.7f, rig.yaw - 3, 4 * (1 - lower)), 0.85f);

            if (gun.Blade)
                melee.Hold(ready, Aiming, draw);
            else HoldGun(pistol);
            if (Cart.Ridden && !Toss.Busy && gun.LeftHandAway <= 0) Steer();
            if (Wire)
            {
                left.fist = true;
                Vector3 w = Vector3.ProjectOnPlane(Wire.Way, Vector3.up).normalized;
                Solve(left, Wire.Grip - Vector3.Cross(Vector3.up, w) * 0.05f, (Vector3.up + w * 0.35f).normalized, w,
                    -Vector3.Cross(Vector3.up, w) - Vector3.up * 0.4f);
            }
            Toss.Pose();
            if (melee.Knife)
                melee.HoldKnife();
            else melee.Sheathe();
        }

        /// One hand on the handlebar: safety first.
        void Steer()
        {
            var g = Cart.Ridden.grip;
            left.fist = true;
            Solve(left, g.position - g.right * 0.12f, (g.forward - g.up * 0.25f).normalized, -g.up, -g.right - g.up);
        }

        /// Long guns: butt in the shoulder pocket. Pistol: both arms out. Muzzle on the crosshair, relaxed when nothing happens.
        void HoldGun(bool pistol)
        {
            Quaternion yaw = Quaternion.Euler(0, rig.yaw, 0);
            Vector3 pocket = pistol ? Chest + Quaternion.Euler(rig.pitch * 0.9f, rig.yaw, 0) * new Vector3(0.035f, 0.035f, 0.31f)
                : right.up.position + yaw * new Vector3(-0.03f, -0.02f, 0.045f);
            Quaternion aim = Quaternion.LookRotation(rig.AimPoint - pocket);
            aim = Quaternion.Slerp(aim, Quaternion.Euler(rig.pitch, rig.yaw, 0),
                Mathf.InverseLerp(3, 1.2f, Vector3.Distance(rig.AimPoint, pocket)));
            float relax = Mathf.SmoothStep(0, 1, lower) * 0.7f;
            Quaternion rest = pistol ? Quaternion.Euler(rig.pitch * 0.4f + 50, rig.yaw - 12, 0)
                : Quaternion.Euler(rig.pitch * 0.4f + 24, rig.yaw - 26, 0),
                run = pistol ? Quaternion.Euler(-38, modelYaw - 20, 0) : Quaternion.Euler(-32, modelYaw - 52, 10);
            Quaternion rot = Quaternion.Slerp(run, Quaternion.Slerp(aim, rest, relax), ready);
            Vector3 pos = pocket + (pistol ? yaw * new Vector3(0, -0.20f, -0.10f) * relax : Vector3.down * (0.05f * relax))
                + Quaternion.Euler(0, modelYaw, 0) * (pistol ? new Vector3(0.04f, -0.15f, -0.14f)
                : new Vector3(-0.02f, -0.16f, 0.10f)) * (1 - ready);
            if (gun.Reloading && pistol) pos += yaw * new Vector3(0, -0.03f, -0.08f);
            // A part goes in: the weapon stands up beside her head, where the camera sees it.
            float fit = FitWeight;
            if (fit > 0)
            {
                pos = Vector3.Lerp(pos, Chest + yaw * (pistol ? new Vector3(0.27f, 0.10f, 0.28f) : new Vector3(0.27f, -0.12f, 0.20f)), fit);
                rot = Quaternion.Slerp(rot, yaw * Quaternion.Euler(pistol ? -34 : -50, pistol ? -30 : -12, -20), fit);
            }
            // The knife pushes it aside; a weapon comes from its place on her and goes back there.
            float s = Mathf.SmoothStep(0, 1, draw), aside = melee.Knife ? melee.Weight : 0;
            rot = yaw * Quaternion.Euler(-14 * aside, 34 * aside, -20 * aside) * Quaternion.Inverse(yaw) * rot;
            pos += yaw * new Vector3(0.05f, -0.07f, -0.05f) * aside;
            if (s < 1)
            {
                pos = Vector3.Lerp(gun.holster.position, pos, s)
                    + yaw * new Vector3(0.12f, pistol ? 0.02f : 0.12f, 0) * Mathf.Sin(Mathf.PI * s);
                rot = Quaternion.Slerp(gun.holster.rotation, rot, s);
            }
            gun.Place(pos, rot);

            Transform g = gun.transform;
            right.fist = left.fist = false;
            Solve(right, gun.gripR.position, (pistol ? g.forward * 0.86f - g.up * 0.42f : g.forward * 0.62f - g.up * 0.72f).normalized,
                -g.right, g.right * 0.8f - Vector3.up);
            if (melee.Knife) return;
            Vector3 lp = gun.gripL.position, lf = (pistol ? g.forward * 0.72f + g.right * 0.42f - g.up * 0.30f
                : g.right * 0.85f + g.forward * 0.45f).normalized, palm = pistol ? Vector3.ProjectOnPlane(g.right,
                lf).normalized : Vector3.ProjectOnPlane(g.up, lf).normalized;
            if (gun.LeftHandAway > 0)
            {
                var pouch = chest.position + model.rotation * new Vector3(-0.10f, -0.18f, 0.16f);
                var load = gun.loadAt.position - g.up * 0.03f;
                lp = Vector3.Lerp(lp, Vector3.Lerp(load, pouch, gun.LeftHandAway), Mathf.Min(1, gun.LeftHandAway * 6) * 0.95f);
            }
            if (s < 1) lp = Vector3.Lerp(chest.position + model.rotation * new Vector3(-0.15f, -0.26f, 0.16f), lp, s * s);
            if (Fitting) lp = FitHand(lp, gun.Spot(fitPart));
            Solve(left, lp, lf, palm, -g.right * 0.7f - Vector3.up);
        }

        static void Twist(Transform t, Quaternion q)
        {
            if (t) t.rotation = q * t.rotation;
        }

        internal static void Solve(Limbs a, Vector3 grip, Vector3 fingers, Vector3 palm, Vector3 pole)
        {
            Vector3 t = grip - fingers * 0.055f - palm * 0.028f;
            float ab = Vector3.Distance(a.up.position, a.low.position), bc = Vector3.Distance(a.low.position, a.hand.position);
            Vector3 at = t - a.up.position;
            float d = Mathf.Clamp(at.magnitude, 0.02f, (ab + bc) * 0.998f);
            Vector3 dir = at.normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2 * ab * d), -1, 1);
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;
            Vector3 elbow = a.up.position + dir * (ab * cos) + bend * (ab * Mathf.Sqrt(1 - cos * cos));
            a.up.rotation = Quaternion.FromToRotation(a.low.position - a.up.position, elbow - a.up.position) * a.up.rotation;
            a.low.rotation = Quaternion.FromToRotation(a.hand.position - a.low.position,
                a.up.position + dir * d - a.low.position) * a.low.rotation;
            a.hand.rotation = Quaternion.LookRotation(fingers, -palm) * Quaternion.Inverse(a.grip);
            for (int i = 0; i < a.curl.Length; i++)
                if (a.curl[i])
                    a.curl[i].localRotation = a.rest[i] * Quaternion.AngleAxis(a.isRight && !a.fist && i < 3 ? 28 : a.angle[i], a.axis[i]);
        }

        /// Closes a hand on a hilt so that the blade leaves it along 'blade'. Returns where the hilt ended up: the arm may be too short for 'at'.
        internal static Vector3 Grip(Limbs a, Vector3 at, Vector3 blade, Vector3 pole)
        {
            Vector3 f = Vector3.ProjectOnPlane(at - a.up.position, blade);
            if (f.sqrMagnitude < 0.0004f) f = Vector3.ProjectOnPlane(Vector3.down, blade);
            f.Normalize();
            Vector3 palm = a.isRight ? Vector3.Cross(blade, f) : Vector3.Cross(f, blade);
            a.fist = true;
            Solve(a, at, f, palm, pole);
            return a.hand.position + f * 0.055f + palm * 0.028f;
        }

        public void Hurt(float dmg, Vector3 from)
        {
            if (Dead || !Game.Playing || Stunt.Now) return;
            if (Dodging)
            {
                Perfect();
                return;
            }
            dmg *= Perks.Now.foeHurt * Game.I.Mercy;
            Perks.Hurt(ref dmg, from);
            if (dmg <= 0) return;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - from, Vector3.up).normalized;
            if (gun.Blade && Aiming && !melee.Busy && Vector3.Dot(Quaternion.Euler(0, rig.yaw, 0) * Vector3.forward, -away) > 0.3f)
            {
                dmg *= 0.2f;
                LastBlock = Time.time;
                Fury.Add(0.03f);
                Sfx.Play(Sfx.Clang, transform.position, 0.8f, Random.Range(0.95f, 1.1f));
                Fx.I.Sparks(Chest - away * 0.35f, -away);
                vel += away * 1.5f;
                Hp -= Mathf.Min(dmg, Hp - 1);
                return;
            }
            if (!fitted) StopFit();
            Hp -= dmg;
            LastHurt = Time.time;
            rig.Shake(0.7f);
            Fury.Add(dmg * 0.0025f);
            if (Hp > 0 && Hp < maxHp * 0.3f) Manga.I?.Memory();
            Sfx.Play(Sfx.Hurt, transform.position, 0.7f, Random.Range(0.95f, 1.08f));
            vel += away * 2.5f;
            if (Hp > 0 || !Perks.Dies()) return;
            Hp = 0;
            Dead = true;
            anim.SetBool("Crouch", false);
            StopFit();
            Toss.Cancel();
            anim.SetTrigger("Die");
            gun.Drop();
            melee.Sheathe();
            Game.I.Lose();
        }

        /// Corn soup: more health for good.
        public void Toughen(float v)
        {
            maxHp += v;
            Hp = Mathf.Min(maxHp, Hp + v);
        }

        public bool Heal(float v)
        {
            if (Hp >= maxHp || Dead) return false;
            Hp = Mathf.Min(maxHp, Hp + v * Perks.Now.heal);
            return true;
        }

        /// The same without small print.
        public bool Mend(float v)
        {
            if (v > 0 && Hp >= maxHp || Dead) return false;
            Hp = Mathf.Clamp(Hp + v, 1, maxHp);
            return true;
        }

        /// Close kills leave their mark on her clothes; it wears off slowly.
        public void Splash(float v) => blood = Mathf.Min(0.55f, blood + v);
        MaterialPropertyBlock block;
        static readonly int Blood = Shader.PropertyToID("_Blood");

        void Stain()
        {
            shownBlood = blood;
            block ??= new MaterialPropertyBlock();
            block.SetFloat(Blood, blood);
            foreach (var r in skins)
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                    if (r.sharedMaterials[i].name.Contains("CLOTH")) r.SetPropertyBlock(block, i);
        }
    }
}
