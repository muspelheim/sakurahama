using UnityEngine;

namespace Street
{
    /// A steel rope from a roof to somewhere lower. She hangs on it with one hand and shoots with the other.
    public class Zip : MonoBehaviour
    {
        public Vector3 a, b;
        public float sag;
        public Transform trolley;
        /// Seconds of the way, and how far below the rope her feet are.
        const float Hang = 1.9f;
        float way, speed, length;
        AudioSource whirr;
        public static int Rides, Kicks;

        public static Vector3 Point(Vector3 a, Vector3 b, float sag, float t) =>
            Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t));

        Vector3 At(float t) => Point(a, b, sag, t);
        public Vector3 Grip => trolley.position + Vector3.down * 0.25f;
        /// Along the rope, downhill.
        public Vector3 Way => (At(Mathf.Min(1, way + 0.02f)) - At(Mathf.Min(1, way + 0.02f) - 0.02f)).normalized;

        void Start()
        {
            length = Vector3.Distance(a, b);
            if (Physics.Raycast(a + (a - b).normalized * 0.9f, Vector3.down, out var h, 5, Layers.World, QueryTriggerInteraction.Ignore))
                Handle.On(gameObject, 1.7f, h.point, () => Player.I.Wire ? null : "ZIP", Take);
            else Handle.On(gameObject, 1.9f, a + Vector3.down * 2.4f, () => Player.I.Wire ? null : "ZIP", Take);
        }

        void Take()
        {
            Player.I.Wire = this;
            way = 0.02f;
            speed = 3;
            Rides++;
            Sfx.Play(Sfx.Clang, a, 0.6f, 1.6f);
            Sfx.Play(Sfx.Dash, a, 0.7f, 0.8f);
            Hud.I?.Shout("いっけぇぇ！！", Player.I.Chest + Vector3.up * 0.6f, 1.8f);
            Manga.I?.Say(Manga.Who.Machine, "Канатная дорога. Страховка на рёбра не распространяется.", 1);
        }

        /// Where her feet are after this frame; null = the ride is over.
        public Vector3? Advance(float dt)
        {
            speed = Mathf.Min(speed + 9 * dt, 12.5f);
            way += speed * dt / length;
            trolley.position = At(Mathf.Min(way, 1));
            if (Time.frameCount % 4 == 0) Fx.I.Sparks(trolley.position, -Way);
            if (way >= 0.985f) return null;
            Vector3 feet = trolley.position + Vector3.down * Hang;
            // Boots first through whoever stands at the end.
            foreach (var z in Game.I.Alive)
            {
                if (z.Big || z.Fallen) continue;
                Vector3 d = z.Core - (feet + Vector3.up * 0.4f);
                if (d.sqrMagnitude > 1.1f) continue;
                Kicks++;
                Perks.Echo(z, 90, feet, Style.Shot, 60);
                if (z.Alive) z.Fall(Way * 9 + Vector3.up * 3, 1.6f);
                Hud.I?.Shout("飛び蹴り！！", z.Core + Vector3.up * 0.4f, 1.8f);
                Player.I.Fury.Add(0.05f);
                break;
            }
            return feet;
        }

        void Update()
        {
            if (Player.I.Wire == this) return;
            // The trolley comes back by itself: municipal service.
            trolley.position = Vector3.MoveTowards(trolley.position, a, 9 * Time.deltaTime);
        }
    }
}
