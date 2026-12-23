using UnityEngine;

namespace Street
{
    /// Over-the-shoulder camera: heroine left of centre, lens near shoulder height.
    /// Only buildings push it. Poles, trees and machines do not: the shaders cut them away between lens and heroine.
    public class CameraRig : MonoBehaviour
    {
        public Transform target;
        public Camera cam;
        public float yaw, pitch = 4;
        public float height = 1.22f, side = 0.42f, distance = 2.35f, fov = 58;
        public float aimSide = 0.40f, aimDistance = 1.3f, aimFov = 46;

        public Vector3 AimPoint { get; private set; }
        public Vector3 Forward => transform.forward;
        /// For the test bot: where the rig hangs, and the lens relative to it before any turning.
        public Vector3 Pivot { get; private set; }
        public Vector3 Offset { get; private set; }

        /// 0 = hip, 1 = down the sights.
        public float Zoom => zoom;
        /// Steps back when the manager is near: he is twice her size.
        float wide, wideVel;
        /// 1 = she ducks behind something: the lens sinks a little, but still looks over it.
        public float Duck { get; set; }
        float duck, duckVel;
        const float Skin = 0.18f;
        static readonly int Hero = Shader.PropertyToID("_StreetHero");
        float aim, zoom, zoomVel, dist, kick, kickVel, shake, turnBy, turnAt, foot, footVel, sideNow, sideVel, open = 1, openVel;
        Vector2 at, atVel;
        bool set;

        public string Debug => $"dist={dist:F2} side={sideNow:F2} open={open:F2} aim={aim:F2} kick={kick:F1} shake={shake:F2} turn={turnAt:F2}";

        void Awake()
        {
            dist = distance;
            sideNow = side;
        }

        void OnDisable() { Shader.SetGlobalVector(Hero, Vector4.zero); }

        public void Look(Vector2 d)
        {
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -38, 55);
        }

        public void QuickTurn(float degrees)
        {
            turnBy = degrees;
            turnAt = 0;
        }

        public void Kick(float amount)
        {
            kickVel += amount;
            shake = Mathf.Min(1, shake + amount * 0.005f);
        }

        public void Shake(float s) { shake = Mathf.Min(1, shake + s); }

        /// The next frame is a new shot: nothing glides over from the old one.
        public void Cut()
        {
            cut = true;
            turnBy = 0;
        }

        bool cut;
        (Vector3 at, Vector3 look, float fov)? film;

        /// A scene takes the lens: from where, at what, how wide. null = back over her shoulder.
        public void Film((Vector3 at, Vector3 look, float fov)? shot)
        {
            if (film.HasValue && !shot.HasValue) Cut();
            film = shot;
        }

        /// Starts and stops with no jolt.
        static float Ease(float t) => t * t * t * (t * (t * 6 - 15) + 10);

        public void Tick(bool aiming, float dt)
        {
            if (dt <= 0) return;
            if (turnBy != 0)
            {
                float was = Ease(turnAt);
                turnAt = Mathf.Min(1, turnAt + dt / 0.34f);
                yaw += turnBy * (Ease(turnAt) - was);
                if (turnAt >= 1) turnBy = 0;
            }
            aim = Mathf.MoveTowards(aim, aiming ? 1 : 0, dt * 4.2f);
            zoom = Mathf.SmoothDamp(zoom, Ease(aim), ref zoomVel, 0.045f, 99, dt);
            float a = zoom, sdt = Mathf.Min(dt, 1 / 30f);
            kickVel += (-kick * 260 - kickVel * 24) * sdt;
            kick += kickVel * sdt;
            shake = Mathf.MoveTowards(shake, 0, dt * 2.4f);

            // Kerbs and steps lift the body at once; the lens follows softly.
            var ground = new Vector2(target.position.x, target.position.z);
            if (!set || cut)
            {
                atVel = Vector2.zero;
                footVel = 0;
                foot = target.position.y;
                at = ground;
                set = true;
            }
            at = Vector2.SmoothDamp(at, ground, ref atVel, 0.075f, 99, dt);   // steps, lunges and shoves of a crowd must not reach the lens
            foot = Mathf.SmoothDamp(foot, target.position.y, ref footVel, 0.12f, 99, dt);

            var rot = Quaternion.Euler(pitch - kick, yaw, 0);
            duck = Mathf.SmoothDamp(duck, Duck, ref duckVel, 0.12f, 99, dt);
            if (cut)
            {
                duck = Duck;
                duckVel = 0;
            }
            var pivot = new Vector3(at.x, foot + height - 0.15f * duck, at.y);

            float full = Mathf.Lerp(side, aimSide, a), room = full;
            if (Physics.SphereCast(pivot, Skin, rot * Vector3.right, out var hs, full, Layers.Walls, QueryTriggerInteraction.Ignore))
                room = hs.distance;
            sideNow = Mathf.Min(Mathf.SmoothDamp(sideNow, room, ref sideVel, room < sideNow ? 0.05f : 0.2f, 99, dt), room + 0.05f);
            if (cut)
            {
                sideNow = room;
                sideVel = 0;
            }
            var shoulder = pivot + rot * Vector3.right * sideNow;

            // 'open' is the share of the wanted distance that is free: quick to shrink, slow to grow back, never at once.
            // A lens caught inside a wall for a moment is fine: walls have no back faces and are cut away in front of her.
            var big = Game.I ? Game.I.Boss : null;
            bool near = big && big.Awake_ && (big.Spot - target.position).sqrMagnitude < 11 * 11;
            wide = Mathf.SmoothDamp(wide, near ? 1 : 0, ref wideVel, 0.6f, 99, dt);
            full = Mathf.Lerp(distance * (1 + 0.55f * wide), aimDistance * (1 + 0.35f * wide), a);
            room = full;
            if (Physics.SphereCast(shoulder, Skin - 0.06f, rot * Vector3.back, out var h, full, Layers.Walls,
                QueryTriggerInteraction.Ignore))
                room = Mathf.Max(0.35f, h.distance);
            float share = room / full;
            open = cut ? share : Mathf.SmoothDamp(open, share, ref openVel, share < open ? 0.085f : 0.32f, 99, dt);
            if (cut)
            {
                openVel = 0;
                cut = false;
            }
            dist = full * open;

            float t = Time.time * 13;
            var jitter = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0) * (shake * shake * 0.05f);
            Pivot = pivot;
            Offset = new Vector3(sideNow, 0, -dist) + jitter;
            transform.SetPositionAndRotation(pivot + rot * Offset, rot);
            cam.fieldOfView = Mathf.Lerp(fov, aimFov, a);
            if (film.HasValue)
            {
                var (eye, look, wide_) = film.Value;
                Vector3 back = eye - look;
                if (Physics.SphereCast(look, 0.12f, back.normalized, out var block, back.magnitude, Layers.World,
                    QueryTriggerInteraction.Ignore))
                    eye = look + back.normalized * Mathf.Max(0.5f, block.distance);
                transform.SetPositionAndRotation(eye + jitter, Quaternion.LookRotation(look - eye));
                cam.fieldOfView = wide_;
                Shader.SetGlobalVector(Hero, new Vector4(look.x, look.y, look.z, 1));
                return;
            }
            Shader.SetGlobalVector(Hero, new Vector4(pivot.x, pivot.y - 0.25f, pivot.z, 1));

            var from = transform.position + transform.forward * (dist + 0.3f);
            AimPoint = Physics.Raycast(from, transform.forward, out var hit, 90, Layers.Shootable, QueryTriggerInteraction.Ignore)
                ? hit.point : from + transform.forward * 60;
        }

        public Vector3 RayOrigin => transform.position + transform.forward * (dist + 0.15f);
    }
}
