using UnityEngine;

namespace Street
{
    /// Keeps the same fitted part visible on the second sword.
    public class Twin : MonoBehaviour
    {
        public GameObject other;

        void OnEnable()
        {
            if (other) other.SetActive(true);
        }

        void OnDisable()
        {
            if (other && !gameObject.activeSelf) other.SetActive(false);
        }
    }
}
