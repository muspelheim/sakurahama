using UnityEngine;

namespace Street
{
    /// The lever at the platform: calls an express out of turn.
    public class SignalBox : MonoBehaviour
    {
        public Transform lever;
        public Vector3 at;
        float pull;

        void Start() => Handle.On(gameObject, 1.6f, transform.InverseTransformPoint(at),
            () => Crossing.I && Crossing.I.Idle ? "CALL THE EXPRESS" : null, Pull);

        void Pull()
        {
            pull = Time.time;
            Crossing.I.Call();
            Sfx.Play(Sfx.Clang, lever.position, 0.9f, 0.8f);
            Sfx.Play(Sfx.Bell, lever.position, 0.8f, 1);
            Hud.I?.Shout("出発進行！！", lever.position + Vector3.up * 0.8f, 2);
            Manga.I?.Say(Manga.Who.Voice, "Внимание. Экспресс проследует без остановок. И без сожалений.", 2);
        }

        void Update()
        {
            float u = Mathf.Clamp01((Time.time - pull) / 0.35f), back = Mathf.Clamp01((Time.time - pull - 14) / 1.5f);
            if (pull > 0)
                lever.localRotation = Quaternion.Euler(Mathf.Lerp(-34, 34, Mathf.SmoothStep(0, 1, u) - Mathf.SmoothStep(0, 1, back)), 0, 0);
        }
    }
}
