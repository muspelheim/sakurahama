using UnityEngine;

namespace Street
{
    /// Petals drifting in a box that follows the heroine, plus the sea in the distance.
    public class Ambience : MonoBehaviour
    {
        public Material petalMat;
        public Mesh petalMesh;
        public int count = 420;
        public Vector3 box = new Vector3(16, 8, 44);

        struct Petal { public Vector3 p, drift, axis; public float size, spin, phase; }

        Petal[] all;
        Matrix4x4[] m;

        void Start()
        {
            all = new Petal[count];
            m = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
                all[i] = new Petal { p = new Vector3(Random.value * box.x, Random.value * box.y, Random.value * box.z),
                    drift = new Vector3(Random.Range(0.1f, 0.6f), -Random.Range(0.35f, 0.75f), Random.Range(-0.25f, 0.3f)),
                    axis = Random.onUnitSphere, size = Random.Range(0.045f, 0.085f), spin = Random.Range(60f, 200f),
                    phase = Random.value * 10 };
            Sfx.Loop(gameObject, Sfx.Sea, 0.07f, 0).Play();
        }

        void LateUpdate()
        {
            if (!Player.I) return;
            float t = Time.time;
            Vector3 o = Player.I.transform.position - new Vector3(box.x, 0, box.z) / 2;
            o.y = 0.03f;
            for (int i = 0; i < count; i++)
            {
                var q = all[i];
                Vector3 p = q.p + q.drift * t;
                p.x += 0.35f * Mathf.Sin(t * 0.9f + q.phase);
                p.z += 0.3f * Mathf.Cos(t * 0.7f + q.phase);
                p = o + new Vector3(Mathf.Repeat(p.x - o.x, box.x), Mathf.Repeat(p.y, box.y), Mathf.Repeat(p.z - o.z, box.z));
                m[i] = Matrix4x4.TRS(p, Quaternion.AngleAxis(q.spin * t + q.phase * 36, q.axis), Vector3.one * q.size);
            }
            Graphics.RenderMeshInstanced(new RenderParams(petalMat) { worldBounds =
                new Bounds(Player.I.transform.position, Vector3.one * 60) }, petalMesh, 0, m);
        }
    }
}
