using UnityEngine;

namespace Street
{
    /// While there is an errand, most of them want what she looks after. A bullet reminds them of her.
    public partial class Zombie
    {
        bool keen, gnaws;
        float grudge = -9;

        /// Flat on the floor, on a ladder or in the air: nobody to hit with a bag.
        public bool Out => pose == Pose.Down || Rungs || flying;

        /// True while it is busy with the errand.
        bool Covet(Player p, float now)
        {
            var job = Game.I.Job;
            if (job == null || !job.bait || !keen || Golden || fuse > 0 || kind == ZombieKind.Bomber || kind == ZombieKind.Spitter)
            {
                gnaws = false;
                return false;
            }
            Vector3 to = job.bait.position - transform.position, her = p.transform.position - transform.position;
            if (Mathf.Abs(to.y) > 1.8f && to.sqrMagnitude < 9) return false;
            to.y = 0;
            float d = to.magnitude, ring = job.girth + 0.45f;
            if (gnaws)
            {
                if (attackAt > 0 && now >= attackAt)
                {
                    attackAt = -1;
                    struck = true;
                    if (d < ring + 1) job.Struck(this, Breed.claws);
                }
                if (now < attackEnd)
                {
                    Stand(to);
                    return true;
                }
                gnaws = false;
            }
            if (now < grudge || her.magnitude < 2.6f || her.magnitude < d * 0.45f && Mathf.Abs(her.y) < 2) return false;
            bool busy = now < stunned || now < attackEnd || Stuck;
            if (!busy && d < ring + 0.35f)
            {
                gnaws = true;
                bool bites = Hands == 0;
                attackEnd = now + 1.35f;
                attackAt = now + (bites ? 0.4f : 0.5f);
                struck = false;
                reach = 0;
                Act("Attack");
                Stand(to);
                return true;
            }
            if (now > nextPath && nav.isOnNavMesh)
            {
                nextPath = now + Mathf.Lerp(0.2f, 0.7f, d / 30);
                nav.SetDestination(job.bait.position - to.normalized * (ring * 0.8f));
            }
            nav.speed = Tempo(d, now);
            nav.isStopped = busy;
            if (busy) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 18 * Time.deltaTime);
            Shoved();
            Stumble(now);
            if (pose != Pose.Up) return true;
            Tread();
            return true;
        }

        void Stand(Vector3 to)
        {
            nav.isStopped = true;
            nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 18 * Time.deltaTime);
            Shoved();
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 260 * Time.deltaTime);
            Tread();
        }

        void Tread()
        {
            float v = nav.velocity.magnitude;
            anim.SetFloat("Speed", v, 0.12f, Time.deltaTime);
            anim.SetFloat("Pace", v > 3 ? Mathf.Clamp(v / 4.8f, 0.6f, 1.2f) : Mathf.Clamp(v / 1.25f, 0.7f, 1.7f));
        }
    }
}
