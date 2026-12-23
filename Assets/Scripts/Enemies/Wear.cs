using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// What a boss puts on over the common costume: models from the storeroom, fixed to the bones while the body still stands in the T-pose.
    public partial class Zombie
    {
        public Lord Lord { get; private set; }
        /// The next boss will be this one.
        public static Lord Casting;
        Role Part => Role.Of(Lord);
        bool Robot => Big && Lord == Lord.Director;
        bool Star => Big && Lord == Lord.Singer;
        readonly List<(GameObject go, int body)> worn = new List<(GameObject, int)>();
        /// Casing by body: this is what flies off when the plate of that part gives way.
        readonly Dictionary<int, GameObject> casing = new Dictionary<int, GameObject>();
        Transform micHead, cannon;

        GameObject Wear(string model, int b, int body, Vector3 off = default)
        {
            var g = bone[b] ? Stock.Make(model, Vector3.zero, default, bone[b]) : null;
            if (!g) return null;
            g.name = model + " " + body;
            g.transform.SetPositionAndRotation(bone[b].position + anim.transform.TransformVector(off), anim.transform.rotation);
            g.transform.localScale = Vector3.one;
            worn.Add((g, body));
            return g;
        }

        /// Moves a joint outwards; the animator only turns it.
        void Widen(int b, float by)
        {
            if (!bone[b]) return;
            float s = b == LArm || b == LLeg ? -1 : 1;
            bone[b].position += anim.transform.TransformVector(new Vector3(s * by, 0, 0));
            home[b] = bone[b].localPosition;
        }

        void Dress()
        {
            if (Star)
            {
                Vector3 skull = helmet ? helmet.transform.position : headBone.position + Vector3.up * (0.09f * Size);
                Vector3 off = anim.transform.InverseTransformVector(skull - headBone.position);
                Wear("Afro", Head, 2, off);
                Wear("Shades", Head, 2, off);
                if (gone[7]) return;
                foreach (int s in new[] { -1, 1 }) casing[s < 0 ? 3 : 7] = Wear(s < 0 ? "Amp L" : "Amp R", Chest, 1);
                var m = Stock.Make("Mic", Vector3.zero, default, sign.transform.parent);
                m.name = "Mic 8";
                m.transform.localPosition = sign.transform.localPosition;
                m.transform.localRotation = sign.transform.localRotation;
                m.transform.localScale = sign.transform.localScale;
                worn.Add((m, 8));
                micHead = m.transform;
                Disco.Over(this);
            }
            else if (Robot)
            {
                // Two machines side by side are wider than any shoulders.
                Widen(LArm, 0.215f);
                Widen(RArm, 0.215f);
                Widen(LLeg, 0.075f);
                Widen(RLeg, 0.075f);
                // Nothing of him is to be seen but the head.
                foreach (var s in skins)
                    if (s.name.StartsWith("Body")) s.enabled = false;
                Wear("Mech Chest frame", Chest, 1);
                casing[1] = Wear("Mech Chest", Chest, 1);
                Wear("Mech Hips", Hip, 0);
                casing[2] = Wear("Mech Cage", Head, 2);
                Wear("Topper", Head, 2, helmet ? anim.transform.InverseTransformVector(helmet.transform.position - headBone.position)
                    : Vector3.up * 0.09f);
                for (int i = 0; i < 2; i++)
                {
                    string s = i == 0 ? " L" : " R";
                    int a = i == 0 ? LArm : RArm, l = i == 0 ? LLeg : RLeg, ab = i == 0 ? 3 : 7, lb = i == 0 ? 5 : 9;
                    Wear("Mech Upper frame" + s, a, ab);
                    casing[ab] = Wear("Mech Upper" + s, a, ab);
                    Wear("Mech Fore frame" + s, a + 1, ab + 1);
                    casing[ab + 1] = Wear("Mech Fore" + s, a + 1, ab + 1);
                    Wear("Mech Thigh frame", l, lb);
                    casing[lb] = Wear("Mech Thigh", l, lb);
                    Wear("Mech Shin frame", l + 1, lb + 1);
                    casing[lb + 1] = Wear("Mech Shin", l + 1, lb + 1);
                    Wear("Mech Foot", l + 2, lb + 1);
                }
                cannon = bone[RArm + 2];
            }
        }

        /// Turns an arm so that it points along 'way', straight.
        void Point(int arm, Vector3 way)
        {
            var look = Quaternion.LookRotation(transform.forward);
            var q = Quaternion.FromToRotation(look * (arm == LArm ? Vector3.left : Vector3.right), way.normalized);
            for (int j = 0; j < 3; j++)
                if (bone[arm + j]) bone[arm + j].rotation = q * look * tpose[arm + j];
        }
    }
}
