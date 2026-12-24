using UnityEngine;

namespace Street
{
    /// Two signposts that were not there a minute ago. One wave is fought where she decides, and paid accordingly.
    public class Fork : MonoBehaviour
    {
        static Fork a, b;
        static float chosenAt;
        public Site site;
        float born;

        /// The signs stand, nothing is chosen yet.
        public static bool Up => a;
        public static int Taken;

        public static void Raise()
        {
            a = Plant("Sign market", Site.Market, -1);
            b = Plant("Sign station", Site.Station, 1);
            Sfx.Play(Sfx.Taiko, Player.I.transform.position, 0.9f, 1.1f);
            Hud.I?.Shout("分かれ道！！", Player.I.Chest + Player.I.rig.Forward * 3 + Vector3.up * 1.4f, 2.6f);
            Manga.I?.Say(Manga.Who.Voice, "Развилка! Налево рынок, направо станция. Прямо нельзя, там сюжет.", 1);
        }

        static Fork Plant(string model, Site s, int side)
        {
            Vector3 me = Player.I.transform.position, f = Vector3.ProjectOnPlane(Player.I.rig.Forward, Vector3.up).normalized;
            Vector3 at = Town.Spot(me, 2.5f, 7, 0.4f, 60) ?? me + Quaternion.Euler(0, side * 60, 0) * f * 2;
            // Side by side in front of her, if there is room.
            for (float d = 4.6f; d > 2; d -= 0.5f)
            {
                var p = me + Quaternion.Euler(0, side * Mathf.Lerp(38, 22, (d - 2) / 2.6f), 0) * f * d;
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 0.4f, Town.Ground)
                    || Physics.CheckSphere(h.position + Vector3.up * 0.8f, 0.45f, Layers.World, QueryTriggerInteraction.Ignore)
                    || Physics.Linecast(me + Vector3.up * 1.4f, h.position + Vector3.up * 1.4f, Layers.World,
                    QueryTriggerInteraction.Ignore))
                    continue;
                at = h.position;
                break;
            }
            var g = Stock.Make(model, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(me - at, Vector3.up)));
            var x = g.AddComponent<Fork>();
            x.site = s;
            x.born = Time.time;
            Handle.On(g, 1.5f, Vector3.zero, () => Up ? s == Site.Market ? "MARKET      3 parts, rice balls"
                : "STATION      ¥ 3000, one more card" : null, () => Choose(s));
            Fx.I.Dust(at, 0.8f, 10, new Color(1, 0.95f, 0.88f), 0.35f);
            return x;
        }

        public static void Choose(Site s)
        {
            Taken++;
            Game.I.Head(s);
            var no = s == Site.Market ? b : a;
            var yes = s == Site.Market ? a : b;
            a = b = null;
            if (no) no.Fall();
            if (yes) Destroy(yes.gameObject, 20);
            Sfx.Play(Sfx.Chime, Player.I.transform.position, 0.8f, 1);
            Manga.I?.Say(Manga.Who.Voice, s == Site.Market ? "Рынок. Свежая рыба, свежие покойники, живая музыка."
                : "Станция. Следующая остановка: неприятности. Выход на обе стороны.", 1);
        }

        /// The road not taken takes offence.
        void Fall()
        {
            var r = gameObject.AddComponent<Rigidbody>();
            r.mass = 14;
            var c = gameObject.AddComponent<BoxCollider>();
            c.center = Vector3.up * 1.3f;
            c.size = new Vector3(1, 2.5f, 0.12f);
            gameObject.layer = Layers.Debris;
            r.AddForce((-transform.forward + Vector3.up * 0.4f) * 60, ForceMode.Impulse);
            r.AddTorque(transform.right * -60, ForceMode.Impulse);
            Hud.I?.Shout("ガーン…", transform.position + Vector3.up * 2.6f, 1.6f);
            Destroy(gameObject, 7);
        }

        void Update()
        {
            // Pops out of the pavement with a wobble.
            float t = Time.time - born;
            if (t < 0.7f)
                transform.localScale = Vector3.one * (1 + 0.35f * Mathf.Exp(-6 * t) * Mathf.Sin(t * 26)) * Mathf.Clamp01(t * 9 + 0.05f);
        }

        void OnDestroy()
        {
            if (this == a) a = null;
            if (this == b) b = null;
        }
    }
}
