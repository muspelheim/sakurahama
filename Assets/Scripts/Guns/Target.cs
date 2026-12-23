using System;
using UnityEngine;

namespace Street
{
    /// Anything that is not a zombie and still minds being shot or cut: a pigeon, a lamp, a piece of a robot. Put it on the Debris layer.
    public class Target : MonoBehaviour
    {
        public Action<float, Vector3> hit;

        public static Target On(GameObject g, Action<float, Vector3> hit)
        {
            var t = g.AddComponent<Target>();
            t.hit = hit;
            return t;
        }

        /// Reports a hit to whatever the collider belongs to.
        public static void Tell(Collider c, float damage, Vector3 dir)
        {
            if (!c) return;
            Trap.Of(c)?.Hit(damage, dir);
            c.GetComponentInParent<Target>()?.hit?.Invoke(damage, dir);
        }
    }
}
