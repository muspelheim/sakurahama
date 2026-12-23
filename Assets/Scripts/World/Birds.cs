using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Sparrows that peck around the road and burst into the air at a shot.
    public class Birds : MonoBehaviour
    {
        class Bird
        {
            public Transform t, wl, wr;
            public Vector3 vel, home;
            public int mode;
            public float until, phase;
        }

        public GameObject prefab;
        public int count = 16;
        public Vector2 half = new Vector2(3, 30);
        static readonly List<Bird> all = new List<Bird>();

        void Start()
        {
            all.Clear();
            for (int i = 0; i < count; i++)
            {
                var t = Instantiate(prefab, transform).transform;
                var b = new Bird { t = t, wl = t.Find("WingL"), wr = t.Find("WingR"), phase = Random.value * 10 };
                Land(b, i / 4);
                all.Add(b);
            }
        }

        void Land(Bird b, int flock)
        {
            var o = Random.insideUnitCircle * 1.3f;
            b.home = new Vector3(Mathf.Sin(flock * 2.3f) * half.x * 0.7f + o.x, 0,
                Mathf.Lerp(-half.y, half.y, Mathf.Repeat(flock * 0.29f + 0.1f, 1)) + o.y);
            b.t.position = b.home;
            b.t.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            b.mode = 0;
        }

        public static void Scare(Vector3 at, float radius)
        {
            foreach (var b in all)
            {
                if (b.mode != 0 || (b.t.position - at).sqrMagnitude > radius * radius) continue;
                Vector3 away = (b.t.position - at);
                away.y = 0;
                b.mode = 1;
                b.until = Time.time + Random.Range(0f, 0.25f);
                b.vel = away.normalized * Random.Range(3f, 5f) + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(3.6f, 5.4f),
                    Random.Range(-1.5f, 1.5f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            var p = Player.I ? Player.I.transform.position : Vector3.one * 999;
            for (int i = 0; i < all.Count; i++)
            {
                var b = all[i];
                float w = 0;
                if (b.mode == 0)
                {
                    float c = Mathf.Repeat(now * 0.9f + b.phase, 3.2f);
                    float hop = c < 0.3f ? Mathf.Sin(c / 0.3f * Mathf.PI) : 0;
                    float peck = c > 1.4f && c < 2.2f ? Mathf.Abs(Mathf.Sin((c - 1.4f) * 12)) : 0;
                    var q = b.t.position;
                    if (hop > 0) q += b.t.forward * (0.7f * dt);
                    q.y = hop * 0.06f;
                    b.t.position = q;
                    b.t.rotation = Quaternion.Euler(peck * 38, b.t.eulerAngles.y + (hop > 0 ? 80 * dt : 0), 0);
                    if ((q - p).sqrMagnitude < 9) Scare(p, 4.5f);
                }
                else if (b.mode == 1)
                {
                    if (now < b.until) continue;
                    b.vel += new Vector3(Mathf.Sin(now * 3 + b.phase), 0.5f, Mathf.Cos(now * 2.3f + b.phase)) * (3 * dt);
                    b.t.position += b.vel * dt;
                    b.t.rotation = Quaternion.LookRotation(b.vel);
                    w = Mathf.Sin(now * 48 + b.phase) * 62;
                    if (b.t.position.y > 24)
                    {
                        b.mode = 2;
                        b.until = now + Random.Range(12f, 26f);
                        b.t.gameObject.SetActive(false);
                    }
                }
                else if (now > b.until)
                {
                    b.t.gameObject.SetActive(true);
                    Land(b, i / 4);
                }
                b.wl.localRotation = Quaternion.Euler(0, 0, b.mode == 1 ? -w : 82);
                b.wr.localRotation = Quaternion.Euler(0, 0, b.mode == 1 ? w : -82);
            }
        }
    }
}
