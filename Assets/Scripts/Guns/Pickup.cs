using UnityEngine;

namespace Street
{
    public class Pickup : MonoBehaviour
    {
        public Transform body;
        public float heal = 45;

        public void Place()
        {
            var p = Player.I.transform.position;
            transform.position = Town.Spot(p, 6, 15, 0.3f) ?? new Vector3(p.x, 0, p.z);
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
