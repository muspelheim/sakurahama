using UnityEngine;

namespace Street
{
    /// How the dead get about where there is no floor: up ladders one behind the other, across alleys with a jump, off the roofs without thinking.
    public partial class Zombie
    {
        /// The ladder this one hangs on.
        public Ladder Rungs { get; private set; }
        public static int Climbs, Plunges, Hops;
        bool tumbling;
        float grip;

        /// True while it is busy with a link of the NavMesh.
        bool Travel(float now)
        {
            if (Rungs)
            {
                Ascend(now);
                return true;
            }
            if (!nav.enabled || !nav.isOnOffMeshLink) return false;
            Vector3 to = nav.currentOffMeshLinkData.endPos, d = to - transform.position;
            float rise = d.y;
            d.y = 0;
            if (rise > 1.6f && d.magnitude < 2.6f)
            {
                var l = Ladder.Near(transform.position);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 300 * Time.deltaTime);
                anim.SetFloat("Speed", 0, 0.1f, Time.deltaTime);
                if (now < stunned || Gone(3) && Gone(7) || !l || !l.Take(this)) return true;
                Climbs++;
                Rungs = l;
                nav.enabled = false;
                grip = 0;
                transform.position = new Vector3(l.foot.x, transform.position.y, l.foot.z);
                if (Random.value < 0.3f) Hud.I?.Shout("失礼します", headBone.position + Vector3.up * 0.3f, 1);
                return true;
            }
            if (rise < -3.6f)
            {
                Topple(d.normalized);
                return true;
            }
            Hops++;
            Act("Vault");
            transform.rotation = Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d : transform.forward);
            Leave(to, Mathf.Max(0.5f, rise + 0.45f), 0.42f + 0.07f * d.magnitude, false);
            Sfx.Play(Sfx.Jump, transform.position, 0.5f, 0.8f);
            return true;
        }

        /// Over the edge, face first.
        void Topple(Vector3 d)
        {
            Plunges++;
            tumbling = true;
            transform.rotation = Quaternion.LookRotation(d);
            Act("Vault");
            Leave(transform.position + d * 2.6f + Vector3.down * 0.3f, 0.75f, 0.46f, false);
            if (Hud.I) Hud.I.Shout(Random.value < 0.5f ? "ヒャッハー！" : "近道！！", headBone.position + Vector3.up * 0.3f, 1.4f);
        }

        void Ascend(float now)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-Rungs.away), 400 * Time.deltaTime);
            anim.SetFloat("Speed", 0);
            if (now < stunned) return;
            float v = (kind == ZombieKind.Runner ? 3.4f : 1.9f) * Rush * (Hands < 2 ? 0.55f : 1);
            grip += v * Time.deltaTime;
            transform.position += Vector3.up * (v * Time.deltaTime);
            if (transform.position.y < Rungs.head.y - 0.05f) return;
            Vector3 to = Rungs.head;
            Rungs = null;
            Leave(to, 0.35f, 0.38f, false);
            neat = true;
        }

        bool neat;

        /// Hands on the rungs, in turn. Runs after the animator.
        void Cling()
        {
            if (!Rungs || !Alive) return;
            Quaternion body = Quaternion.LookRotation(-Rungs.away);
            Vector3 right = body * Vector3.right, wall = Rungs.foot - Rungs.away * 0.29f;
            for (int i = 0; i < 2; i++)
            {
                if (gone[i == 0 ? 3 : 7]) continue;
                float side = i == 0 ? -1 : 1, c = grip / (2 * Ladder.Rung) + i * 0.5f, u = c - Mathf.Floor(c),
                    high = Mathf.Lerp(0.42f, -0.2f, Mathf.Min(1, u / 0.65f)) + 0.62f * Mathf.SmoothStep(0, 1, (u - 0.65f) / 0.35f);
                int k = i == 0 ? LArm : RArm;
                Vector3 at = new Vector3(wall.x, bone[k].position.y + high * Size, wall.z) + right * (side * 0.16f);
                Reach(k, body, at, right * side - Vector3.up * 0.5f);
                int leg = i == 0 ? LLeg : RLeg;
                if (gone[i == 0 ? 5 : 9] || !bone[leg]) continue;
                float lift = 30 + 28 * Mathf.Sin(c * Mathf.PI * 2);
                var thigh = Quaternion.AngleAxis(-lift, right) * body;
                bone[leg].rotation = thigh * tpose[leg];
                bone[leg + 1].rotation = Quaternion.AngleAxis(lift * 1.6f, right) * thigh * tpose[leg + 1];
            }
        }
    }
}
