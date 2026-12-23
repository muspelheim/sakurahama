using System;
using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Anything E works on: a cart, a ladder, a wire, a signpost, somebody's grandmother. The nearest one that has a label answers.
    public class Handle : MonoBehaviour
    {
        public static readonly List<Handle> All = new List<Handle>();
        public float radius = 1.5f;
        public Vector3 offset;
        /// null = not now.
        public Func<string> label;
        public Action use;
        public Vector3 At => transform.TransformPoint(offset);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Handle On(GameObject g, float radius, Vector3 offset, Func<string> label, Action use)
        {
            var h = g.AddComponent<Handle>();
            h.radius = radius;
            h.offset = offset;
            h.label = label;
            h.use = use;
            return h;
        }

        public static Handle Best
        {
            get
            {
                var p = Player.I;
                if (!p || p.Dead || Stunt.Now) return null;
                Vector3 me = p.transform.position + Vector3.up * 0.5f;
                Handle best = null;
                float score = 1;
                foreach (var h in All)
                {
                    Vector3 d = h.At - me;
                    if (Mathf.Abs(d.y) > 1.8f) continue;
                    d.y = 0;
                    float s = d.magnitude / h.radius;
                    if (s >= score || h.label == null || h.label() == null) continue;
                    score = s;
                    best = h;
                }
                return best;
            }
        }
    }
}
