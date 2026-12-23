using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// The storeroom: every model that comes and goes during the fight, by name. Filled by Assets/Editor/Models.cs.
    public class Stock : MonoBehaviour
    {
        static Stock me;
        public GameObject[] goods;
        readonly Dictionary<string, GameObject> by = new Dictionary<string, GameObject>();

        void Awake()
        {
            me = this;
            foreach (var g in goods)
                if (g) by[g.name] = g;
        }

        public static GameObject Get(string name) => me && me.by.TryGetValue(name, out var g) ? g : null;

        public static GameObject Make(string name, Vector3 at, Quaternion rot = default, Transform parent = null)
        {
            var g = Get(name);
            if (!g)
            {
                Debug.LogWarning("Nothing called '" + name + "' in stock");
                return null;
            }
            var o = Instantiate(g, at, rot.x == 0 && rot.y == 0 && rot.z == 0 && rot.w == 0 ? Quaternion.identity : rot, parent);
            o.name = name;
            o.SetActive(true);
            return o;
        }
    }
}
