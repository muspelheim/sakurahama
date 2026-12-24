using UnityEngine;
using UnityEngine.AI;

namespace Street
{
    public enum Site { Street, Lane, Market, Station, Tracks, Roof }

    /// The plan of the town: where the lanes, the market square and the station are, and how to find a free spot anywhere in it.
    /// The street generator builds from the same numbers, so nothing else needs to know a coordinate.
    public static class Town
    {
        /// Back walls of the shops, the far wall of the lanes behind them, the fence by the sea, the fence at the shrine, the rails.
        public const float Back = 13.3f, Lane = 17.6f, Sea = 71.2f, South = -60.15f, Track = 66;
        /// x and z of the two squares.
        public static readonly Rect Market = Rect.MinMaxRect(-38, -12.5f, -Lane, 12.5f), Station = Rect.MinMaxRect(Lane, 37, 41, 64.3f);
        /// NavMesh areas besides the ground: up a ladder, over a gap, down from an edge.
        public const int Climb = 3, Hop = 4, Plunge = 5, Ground = 1;

        public static Site At(Vector3 p)
        {
            if (p.y > 4) return Site.Roof;
            var q = new Vector2(p.x, p.z);
            if (p.z > Track - 2.2f) return Site.Tracks;
            if (Market.Contains(q)) return Site.Market;
            if (Station.Contains(q)) return Site.Station;
            return Mathf.Abs(p.x) > Back - 0.5f && Mathf.Abs(p.z) < 55 ? Site.Lane : Site.Street;
        }

        public static Vector3 Middle(Site s) => s == Site.Market ? new Vector3(-26, 0, 0) : s == Site.Station ? new Vector3(28, 0, 50)
            : Vector3.zero;

        static NavMeshPath way;

        /// How far it is on foot, or -1 when there is no way.
        public static float Walk(Vector3 from, Vector3 to, int areas = NavMesh.AllAreas)
        {
            way ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out var a, 1.5f, areas) || !NavMesh.SamplePosition(to, out var b, 2, areas)
                || !NavMesh.CalculatePath(a.position, b.position, areas, way) || way.status != NavMeshPathStatus.PathComplete)
                return -1;
            float d = 0;
            var c = way.corners;
            for (int i = 1; i < c.Length; i++) d += Vector3.Distance(c[i - 1], c[i]);
            return d;
        }

        /// A free place on the ground between 'min' and 'max' metres from 'me', with 'room' around it. Works on every part of the map.
        public static Vector3? Spot(Vector3 me, float min, float max, float room = 0.45f, int tries = 24, bool level = true)
        {
            for (int i = 0; i < tries; i++)
            {
                var o = Random.insideUnitCircle.normalized * Random.Range(min, max);
                if (!NavMesh.SamplePosition(new Vector3(me.x + o.x, level ? 0.1f : me.y, me.z + o.y), out var h, 1, Ground))
                    continue;
                Vector3 p = h.position;
                if (level && p.y > 0.6f || p.z > Track - 3 || (p - me).magnitude < min * 0.8f) continue;
                if (room > 0 && Physics.CheckSphere(p + Vector3.up * (room + 0.15f), room, Layers.World, QueryTriggerInteraction.Ignore))
                    continue;
                float w = Walk(p, me);
                if (w >= 0 && w < max * 3.2f) return p;
            }
            return null;
        }

        /// An edge of a roof close to her, and the way down from it.
        public static bool Edge(Vector3 me, out Vector3 at, out Vector3 outward)
        {
            at = outward = Vector3.zero;
            for (int i = 0; i < 14; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // A wall seen from the ground, then whatever is on top of it.
                if (!Physics.Raycast(new Vector3(me.x, 3.5f, me.z), d, out var h, 14, Layers.Walls, QueryTriggerInteraction.Ignore)
                    || h.distance < 2.5f || Mathf.Abs(h.normal.y) > 0.3f)
                    continue;
                if (!Physics.Raycast(h.point - h.normal * 0.5f + Vector3.up * 14, Vector3.down, out var top, 14,
                    Layers.Walls, QueryTriggerInteraction.Ignore) || top.point.y > 9.6f || top.point.y < 5)
                    continue;
                outward = h.normal;
                at = new Vector3(h.point.x, top.point.y, h.point.z) + h.normal * 0.9f;
                return NavMesh.SamplePosition(new Vector3(at.x, 0.1f, at.z), out _, 1.2f, Ground);
            }
            return false;
        }
    }
}
