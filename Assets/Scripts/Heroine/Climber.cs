using UnityEngine;

namespace Street
{
    /// Up a ladder hand over hand, down it like a fireman. The world does not wait meanwhile, but nobody bites through a ladder.
    public class Climber : Stunt
    {
        Ladder l;
        bool up;
        Vector3 from;
        float y, over;
        Transform[] thigh, shin;
        public static int Climbs;

        public override float Yaw => Quaternion.LookRotation(-l.away).eulerAngles.y;

        protected override void Awake()
        {
            base.Awake();
            thigh = new[] { p.anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), p.anim.GetBoneTransform(HumanBodyBones.RightUpperLeg) };
            shin = new[] { p.anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), p.anim.GetBoneTransform(HumanBodyBones.RightLowerLeg) };
        }

        public bool Begin(Ladder ladder, bool upwards)
        {
            if (!Enter(1)) return false;
            l = ladder;
            up = upwards;
            from = transform.position;
            y = from.y;
            over = 0;
            p.gun.Stow();
            p.Body.enabled = false;
            Climbs++;
            Sfx.Play(Sfx.Clang, from, 0.35f, 1.7f);
            return true;
        }

        public override void Step()
        {
            float dt = Clock.Delta;
            p.rig.Look(Controls.Look);
            if (up)
                Rise(dt);
            else Slide(dt);
        }

        void Rise(float dt)
        {
            if (y < l.head.y - 0.02f)
            {
                float was = y;
                y = Mathf.MoveTowards(y, l.head.y, dt * (T < 0.15f ? 1.5f : 4.1f));
                if ((int)(was / Ladder.Rung / 2) != (int)(y / Ladder.Rung / 2)) Sfx.Play(Sfx.Step, transform.position, 0.35f, 1.5f);
                var side = Vector3.Lerp(from, l.foot, T / 0.15f);
                transform.position = new Vector3(side.x, y, side.z);
                return;
            }
            // One leg over the edge.
            over = Mathf.MoveTowards(over, 1, dt / 0.32f);
            transform.position = Vector3.Lerp(l.Top, l.head, over) + Vector3.up * (0.25f * Mathf.Sin(over * Mathf.PI) + 0.03f);
            if (over >= 1) Finish();
        }

        void Slide(float dt)
        {
            if (over < 1)
            {
                over = Mathf.MoveTowards(over, 1, dt / 0.26f);
                transform.position = Vector3.Lerp(from, l.Top, over) + Vector3.up * (0.2f * Mathf.Sin(over * Mathf.PI));
                return;
            }
            y = Mathf.MoveTowards(y, l.foot.y, dt * 7.5f);
            transform.position = new Vector3(l.foot.x, y, l.foot.z);
            if (Time.frameCount % 3 == 0) Fx.I.Sparks(p.Chest - l.away * 0.2f, Vector3.up);
            if (y > l.foot.y + 0.02f) return;
            Sfx.Play(Sfx.Land, transform.position, 0.6f, 1);
            Finish();
        }

        void Finish()
        {
            p.Body.enabled = true;
            p.gun.Draw();
            Leave();
        }

        public override void Pose()
        {
            if (!l) return;
            Quaternion body = Quaternion.LookRotation(-l.away);
            Vector3 right = body * Vector3.right, wall = l.foot - l.away * 0.29f;
            float cycle = (y - l.foot.y) / (2 * Ladder.Rung), show = up ? 1 - over : over;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1, c = cycle + i * 0.5f, whole = Mathf.Floor(c), u = c - whole;
                // Hangs on its rung for two thirds of the way, then takes the next but one.
                float at = up ? whole - i * 0.5f + Mathf.SmoothStep(0, 1, (u - 0.62f) / 0.38f) : cycle;
                Vector3 hand = new Vector3(wall.x, l.foot.y + 1.42f + at * 2 * Ladder.Rung, wall.z) + right * (side * (up ? 0.14f : 0.23f));
                hand.y = Mathf.Min(hand.y, l.head.y + 0.85f);
                var arm = i == 0 ? p.left : p.right;
                arm.fist = true;
                Player.Solve(arm, hand, (-l.away + Vector3.up * 0.5f).normalized, (-l.away - Vector3.up * 0.6f).normalized,
                    right * side - Vector3.up * 0.6f);
                float lift = up ? 24 + 30 * Mathf.Sin((c + 0.35f) * Mathf.PI * 2) : 34;
                thigh[i].rotation = Quaternion.AngleAxis(-Mathf.Max(4, lift) * show, right) * thigh[i].rotation;
                shin[i].rotation = Quaternion.AngleAxis(Mathf.Max(6, lift * 1.5f) * show, right) * shin[i].rotation;
            }
        }
    }
}
