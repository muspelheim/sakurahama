using UnityEngine;

namespace Street
{
    /// A short scene in the middle of a fight: the world slows down or stops, the usual controls rest, she does one thing in style.
    /// Step() runs instead of walking, Pose() after the animator. While a scene is on nobody can hurt her.
    public abstract class Stunt : MonoBehaviour
    {
        /// The scene that is on; null = ordinary play.
        public static Stunt Now { get; private set; }
        public bool On => Now == this;
        /// How fast the world runs meanwhile.
        public float World { get; protected set; } = 1;
        /// Where she faces.
        public virtual float Yaw => p.rig.yaw;
        /// Speed for the animator: 0 = stands.
        public virtual float Walk => 0;
        protected Player p;
        protected float at;
        protected float T => Clock.Field - at;

        internal static void Clear() => Now = null;

        protected virtual void Awake() => p = GetComponent<Player>();

        protected bool Enter(float world)
        {
            if (Now || p.Dead || !Game.Playing) return false;
            Now = this;
            at = Clock.Field;
            World = world;
            p.melee.Cancel();
            p.Toss.Cancel();
            return true;
        }

        protected void Leave()
        {
            if (Now == this) Now = null;
            World = 1;
            p.rig.Film(null);
            p.Redraw();
        }

        public abstract void Step();
        public abstract void Pose();
    }
}
