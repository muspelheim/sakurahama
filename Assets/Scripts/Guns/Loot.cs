using UnityEngine;

namespace Street
{
    /// A weapon part lying in the street. Comes to her when she is close.
    public class Loot : MonoBehaviour
    {
        public PartKind part;
        public Transform body;
        /// In somebody's mouth.
        public Transform carrier;
        Vector3 vel;
        float floor, born;
        bool air, taken;

        public void Toss(Vector3 at)
        {
            transform.position = at;
            floor = 0;
            if (Physics.Raycast(at, Vector3.down, out var h, 4, Layers.World, QueryTriggerInteraction.Ignore)) floor = h.point.y;
            Vector3 to = Vector3.ProjectOnPlane(Player.I.transform.position - at, Vector3.up).normalized;
            vel = to * 1.3f + Vector3.up * 4;
            air = true;
            born = Time.time;
        }

        /// Between waves: a few steps away from her, where she can walk.
        public void Place()
        {
            var p = Player.I.transform.position;
            var t = p + Vector3.forward * 2;
            for (int i = 0; i < 20; i++)
            {
                var o = Random.insideUnitCircle.normalized * Random.Range(3f, 7f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(p + new Vector3(o.x, 0, o.y), out var h, 1, -1)
                    || UnityEngine.AI.NavMesh.Raycast(p, h.position, out _, -1))
                    continue;
                t = h.position;
                break;
            }
            Toss(t + Vector3.up * 2.2f);
            vel = Vector3.zero;
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            if (carrier)
            {
                transform.position = carrier.position - Vector3.up * 0.34f;
                return;
            }
            Vector3 me = Player.I.transform.position;
            float d = Vector3.Distance(Vector3.ProjectOnPlane(me, Vector3.up), Vector3.ProjectOnPlane(transform.position, Vector3.up));
            if (air)
            {
                vel += Vector3.down * (13 * dt);
                transform.position += vel * dt;
                if (transform.position.y < floor && vel.y < 0)
                {
                    air = false;
                    transform.position = new Vector3(transform.position.x, floor, transform.position.z);
                }
            }
            else if (!Player.I.Dead && d < 2.4f)
                transform.position = Vector3.MoveTowards(transform.position, me, (2.8f - d) * 5 * dt);
            body.localPosition = Vector3.up * (0.34f + 0.05f * Mathf.Sin(t * 2.6f));
            body.localRotation = Quaternion.Euler(0, t * 90, 0) * Quaternion.Euler(0, 0, 18);
            if (taken || t < born + 0.35f || d > 0.6f || Player.I.Dead) return;
            taken = true;
            Game.I.Found(part);
            Destroy(gameObject);
        }
    }
}
