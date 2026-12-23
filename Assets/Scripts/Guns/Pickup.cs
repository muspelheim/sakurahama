using UnityEngine;

namespace Street
{
    public class Pickup : MonoBehaviour
    {
        public Transform body;
        public float heal = 45;
        public Vector2 halfArea = new Vector2(2.4f, 26);

        public void Place()
        {
            var p = Player.I.transform.position;
            for (int i = 0; i < 12; i++)
            {
                var t = new Vector3(Random.Range(-halfArea.x, halfArea.x), 0,
                    Mathf.Clamp(p.z + Random.Range(6f, 14f) * (Random.value < 0.5f ? -1 : 1), -halfArea.y, halfArea.y));
                if (Vector3.Distance(t, p) > 5)
                {
                    transform.position = t;
                    break;
                }
            }
            gameObject.SetActive(true);
        }

        void Update()
        {
            body.localPosition = Vector3.up * (0.12f + 0.04f * Mathf.Sin(Time.time * 2.4f));
            body.Rotate(0, 28 * Time.deltaTime, 0);
            if (Vector3.Distance(Player.I.transform.position, transform.position) > 1.15f || !Player.I.Heal(heal)) return;
            Sfx.Play(Sfx.Chime, transform.position, 0.6f, 1.5f);
            gameObject.SetActive(false);
        }
    }
}
