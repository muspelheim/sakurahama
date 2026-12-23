using UnityEngine;

namespace Street
{
    /// Real seconds for screens and slow motion, and how much quicker she is than the slowed world.
    public static class Clock
    {
        /// Runs always: screens.
        public static float Now { get; private set; }
        /// Runs only while the fight is on, at full speed even in slow motion: cut-ins, afterimages, the length of slow motion.
        public static float Field { get; private set; }
        public static float Delta { get; private set; }
        /// 1 = she is as slow as everybody else.
        public static float Haste = 1;
        static readonly int Id = Shader.PropertyToID("_StreetClock");

        internal static void Tick(bool playing)
        {
            Delta = Controls.Auto ? 1 / 60f : Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Now += Delta;
            if (playing) Field += Delta;
            Shader.SetGlobalFloat(Id, Mathf.Repeat(Now, 1000));
        }
    }
}
