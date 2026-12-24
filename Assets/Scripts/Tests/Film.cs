using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Street
{
    /// "-film" next to "-autotest <folder>": thirty pictures a second for cutting a trailer, and a list of every sound with its moment.
    /// Nothing is heard while it runs. Editor/Trailer.cs puts the pieces together.
    [DefaultExecutionOrder(20000)] public class Film : MonoBehaviour
    {
        public const int Rate = 30;
        public static bool On => Array.IndexOf(Environment.GetCommandLineArgs(), "-film") > 0;
        public static int Frame { get; private set; }
        public RenderTexture rt;
        public string dir;
        readonly HashSet<string> known = new HashSet<string>();
        Texture2D page;
        StreamWriter sounds;
        Task last = Task.CompletedTask;
        int tick;

        void Start()
        {
            page = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            Directory.CreateDirectory(Path.Combine(dir, "clips"));
            sounds = new StreamWriter(Path.Combine(dir, "sounds.txt"));
            Sfx.Heard += Hear;
        }

        void LateUpdate()
        {
            if (!Player.I) return;
            if (Player.I.Hp < 45 && !Player.I.Dead) Player.I.Heal(60);
            if (tick++ % 2 == 1) return;
            Canvas.ForceUpdateCanvases();
            Player.I.rig.cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            page.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = old;
            var raw = page.GetRawTextureData();
            string to = Path.Combine(dir, $"f{Frame++:D5}.jpg");
            uint w = (uint)rt.width, h = (uint)rt.height;
            last.Wait();
            last = Task.Run(() => File.WriteAllBytes(to, ImageConversion.EncodeArrayToJPG(raw,
                UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8_SRGB, w, h, 0, 88)));
        }

        /// One line per sound: time in the film, clip, left, right, pitch. The clip itself is saved the first time.
        void Hear(AudioClip c, Vector3 at, float vol, float pitch)
        {
            if (!c || sounds == null || !Player.I) return;
            if (known.Add(c.name)) Keep(c);
            var ear = Player.I.rig.cam.transform;
            Vector3 d = at - ear.position;
            float far = d.magnitude, gain = vol * (0.15f + 0.85f * Mathf.Min(1, 3 / Mathf.Max(3, far)));
            float side = far > 0.1f ? Vector3.Dot(d / far, ear.right) * 0.7f : 0, turn = (side + 1) * Mathf.PI / 4;
            sounds.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F4}\t{1}\t{2:F4}\t{3:F4}\t{4:F3}", tick / 60f, c.name,
                gain * Mathf.Cos(turn) * 1.414f, gain * Mathf.Sin(turn) * 1.414f, pitch));
        }

        void Keep(AudioClip c)
        {
            var all = new float[c.samples * c.channels];
            c.GetData(all, 0);
            var raw = new byte[all.Length * 4];
            Buffer.BlockCopy(all, 0, raw, 0, raw.Length);
            File.WriteAllBytes(Path.Combine(dir, "clips", $"{c.name}.{c.frequency}.{c.channels}.raw"), raw);
        }

        void OnDestroy() => Cut();

        void OnApplicationQuit() => Cut();

        void Cut()
        {
            if (sounds == null) return;
            Sfx.Heard -= Hear;
            sounds.Dispose();
            sounds = null;
            last.Wait();
        }
    }
}
