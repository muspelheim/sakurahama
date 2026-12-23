using UnityEngine;

namespace Street
{
    /// Lamps blink first, then the arms drop, then the train crosses by the sea.
    public class Crossing : MonoBehaviour
    {
        public Transform[] arms;
        public Renderer[] lampsA, lampsB;
        public Transform train;
        public Material lampOn, lampOff;
        public float every = 34, trackHalf = 90;
        float start;
        bool on, blink;
        AudioSource bell, rumble;

        void Start()
        {
            start = Time.time + 7;
            train.gameObject.SetActive(false);
            bell = Sfx.Loop(gameObject, Sfx.Bell, 0.35f, 45);
            rumble = Sfx.Loop(train.gameObject, Sfx.Rumble, 0.8f, 60);
            bell.Stop();
        }

        void Update()
        {
            float t = Time.time - start;
            bool active = t >= 0 && t < 15.5f;
            if (active != on)
            {
                on = active;
                if (on)
                    bell.Play();
                else
                {
                    bell.Stop();
                    Set(lampsA, false);
                    Set(lampsB, false);
                    start = Time.time + every;
                }
            }
            if (on)
            {
                bool b = Mathf.Repeat(t, 0.9f) < 0.45f;
                if (b != blink || t < 0.1f)
                {
                    blink = b;
                    Set(lampsA, b);
                    Set(lampsB, !b);
                }
            }
            float close = on ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.4f, 4, t)) * (1
                - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 15.2f, t))) : 0;
            foreach (var a in arms) a.localRotation = Quaternion.Euler(0, 0, 82 * (1 - close));
            bool run = on && t > 5 && t < 13;
            if (run != train.gameObject.activeSelf)
            {
                train.gameObject.SetActive(run);
                if (run) rumble.Play();
            }
            if (run)
            {
                var p = train.localPosition;
                p.x = Mathf.Lerp(-trackHalf, trackHalf, (t - 5) / 8);
                train.localPosition = p;
            }
        }

        void Set(Renderer[] r, bool v)
        {
            foreach (var x in r) x.sharedMaterial = v ? lampOn : lampOff;
        }
    }
}
