using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.UI;

namespace Street.EditorTools
{
    /// Cuts docs/demo.mp4 and docs/demo.gif out of what the bot filmed ("-film"), by the list in Tools/trailer.txt.
    ///   music <file> <bpm> <first beat, s> <start beat> <gain>
    ///   cut <folder> <first frame> <beats> [caption, "|" breaks the line]
    ///     "!" after the frame holds it still; the encoder also needs a calm start, or the first seconds come out as mush
    ///   short, the same as cut: Logs/demo-short.mp4, below the 10 MB that GitHub plays on the page
    ///   gif <folder> <first frame> <frames>
    public static class Trailer
    {
        const int W = 1920, H = 1080, Rate = 30, Hz = 48000;
        const string List = "Tools/trailer.txt", Out = "docs";

        class Cut
        {
            public string dir, text;
            public int from, count, at;
            public bool still;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        [MenuItem("Street/Cut the trailer")] public static void Run()
        {
            Directory.CreateDirectory(Out);
            var lines = File.ReadAllLines(List).Where(l => l.Trim() != "" && l[0] != '#').Select(l => l.Split(' ')).ToList();
            var m = lines.First(l => l[0] == "music");
            float beat = 60 / F(m[2]), start = F(m[3]) + F(m[4]) * beat;
            void Cuts(string word, string to, int w, int h, uint rate)
            {
                float beats = 0;
                var cuts = new List<Cut>();
                foreach (var l in lines.Where(l => l[0] == word))
                {
                    int at = Mathf.RoundToInt(beats * beat * Rate);
                    beats += F(l[3]);
                    cuts.Add(new Cut { dir = l[1], from = int.Parse(l[2].TrimEnd('!')), still = l[2].EndsWith("!"), at = at, count = Mathf.RoundToInt(beats * beat * Rate) - at,
                        text = string.Join(" ", l.Skip(4)).Replace("|", "\n") });
                }
                if (cuts.Count > 0) Film(cuts, Mix(cuts, m[1], start, F(m[5])), to, w, h, rate);
            }
            Directory.CreateDirectory("Logs");
            Cuts("cut", Out + "/demo.mp4", W, H, 6200000);
            Cuts("short", "Logs/demo-short.mp4", 1280, 720, 2120000);
            var g = lines.Where(l => l[0] == "gif").Select(l => (l[1], int.Parse(l[2]), int.Parse(l[3]))).ToList();
            if (g.Count > 0) Moving(g);
        }

        // ---- sound

        static float[] Mix(List<Cut> cuts, string song, float start, float gain)
        {
            int total = (cuts.Last().at + cuts.Last().count) * (Hz / Rate);
            var mix = new float[total * 2];
            foreach (var c in cuts.Where(c => !c.still))
            {
                float t0 = c.from / (float)Rate, len = c.count / (float)Rate;
                foreach (var s in File.ReadAllLines(c.dir + "/sounds.txt").Select(l => l.Split('\t')))
                {
                    float t = F(s[0]) - t0;
                    if (s.Length < 5 || t < 0 || t >= len) continue;
                    var clip = Clip(c.dir, s[1], out int hz, out int ch);
                    if (clip == null) continue;
                    double step = hz / (double)Hz * Mathf.Max(0.05f, F(s[4]));
                    int i0 = (int)((c.at / (float)Rate + t) * Hz), end = (int)((c.at / (float)Rate + len) * Hz);
                    float left = F(s[2]) * 0.62f, right = F(s[3]) * 0.62f;
                    for (int i = 0; i0 + i < total; i++)
                    {
                        double p = i * step;
                        int k = (int)p;
                        if ((k + 1) * ch >= clip.Length) break;
                        float over = Mathf.Clamp01(1 - (i0 + i - end) / (Hz * 0.25f));   // the next shot cuts the tail short
                        if (over <= 0) break;
                        float v = Mathf.Lerp(clip[k * ch], clip[(k + 1) * ch], (float)(p - k)) * over;
                        mix[(i0 + i) * 2] += v * left;
                        mix[(i0 + i) * 2 + 1] += v * right;
                    }
                }
            }
            // The song is loaded whole from a copy with other import settings.
            string tmp = "Assets/Trailer song" + Path.GetExtension(song);
            AssetDatabase.CopyAsset(song, tmp);
            var im = (AudioImporter)AssetImporter.GetAtPath(tmp);
            var set = im.defaultSampleSettings;
            set.loadType = AudioClipLoadType.DecompressOnLoad;
            set.compressionFormat = AudioCompressionFormat.PCM;
            im.defaultSampleSettings = set;
            im.SaveAndReimport();
            var a = AssetDatabase.LoadAssetAtPath<AudioClip>(tmp);
            a.LoadAudioData();
            var m = new float[a.samples * a.channels];
            if (!a.GetData(m, 0)) Debug.LogError("no music data");
            string loud = "";
            for (int b = 0; b * 4 * a.frequency < a.samples; b++)
            {
                double sum = 0;
                int n = 0;
                for (int i = b * 4 * a.frequency * a.channels; i < Mathf.Min(m.Length, (b + 1) * 4 * a.frequency * a.channels); i += 7, n++)
                    sum += m[i] * m[i];
                loud += $" {b * 4}:{System.Math.Sqrt(sum / n):F2}";
            }
            Debug.Log("trailer: the song by second:" + loud);
            for (int i = 0; i < total; i++)
            {
                double p = (start + i / (double)Hz) * a.frequency;
                int k = (int)p;
                if (k < 0 || (k + 1) * a.channels >= m.Length) continue;
                float f = (float)(p - k), t = i / (float)Hz, rest = (total - i) / (float)Hz;
                float v = gain * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01(rest / 2.2f);
                for (int e = 0; e < 2; e++)
                {
                    int ch = a.channels > 1 ? e : 0;
                    mix[i * 2 + e] += Mathf.Lerp(m[k * a.channels + ch], m[(k + 1) * a.channels + ch], f) * v;
                }
            }
            AssetDatabase.DeleteAsset(tmp);
            for (int i = 0; i < mix.Length; i++)
            {
                float x = mix[i], b = Mathf.Abs(x);
                mix[i] = b < 0.7f ? x : Mathf.Sign(x) * (0.7f + 0.28f * (float)System.Math.Tanh((b - 0.7f) / 0.28f));
            }
            return mix;
        }

        static readonly Dictionary<string, (float[], int, int)> clips = new Dictionary<string, (float[], int, int)>();

        static float[] Clip(string dir, string name, out int hz, out int ch)
        {
            if (!clips.TryGetValue(name, out var c))
            {
                var f = Directory.GetFiles(dir + "/clips").FirstOrDefault(x => Path.GetFileName(x).StartsWith(name + "."));
                if (f != null)
                {
                    var part = Path.GetFileName(f).Substring(name.Length + 1).Split('.');
                    var raw = File.ReadAllBytes(f);
                    var d = new float[raw.Length / 4];
                    System.Buffer.BlockCopy(raw, 0, d, 0, raw.Length);
                    c = (d, int.Parse(part[0]), int.Parse(part[1]));
                }
                clips[name] = c;
            }
            hz = c.Item2;
            ch = c.Item3;
            return c.Item1;
        }

        // ---- picture

        static void Film(List<Cut> cuts, float[] sound, string to, int w, int h, uint rate)
        {
            var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var final = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = new GameObject("Trailer").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.cullingMask = 1 << 5;
            cam.targetTexture = rt;
            cam.transform.position = new Vector3(0, 900, 0);
            var cv = new GameObject("Canvas") { layer = 5 }.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 5;
            RectTransform Fill(GameObject o)
            {
                o.layer = 5;
                o.transform.SetParent(cv.transform, false);
                var r = o.GetComponent<RectTransform>() ?? o.AddComponent<RectTransform>();
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                return r;
            }
            var pic = new GameObject("Picture").AddComponent<RawImage>();
            Fill(pic.gameObject);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/MPLUSRounded1c-ExtraBold.ttf");
            // A slanted plate under the words: it also covers the subtitles of the game itself.
            var plate = new GameObject("Plate").AddComponent<Image>();
            var place = Fill(plate.gameObject);
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 0);
            place.localRotation = Quaternion.Euler(0, 0, 1.2f);
            var words = new GameObject("Words").AddComponent<Text>();
            var inside = Fill(words.gameObject);
            inside.SetParent(place, false);
            words.font = font;
            words.fontSize = 84;
            words.lineSpacing = 0.9f;
            words.color = Color.white;
            words.alignment = TextAnchor.MiddleCenter;
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            words.verticalOverflow = VerticalWrapMode.Overflow;
            words.supportRichText = true;
            var o = words.gameObject.AddComponent<Shadow>();
            o.effectColor = new Color(0.35f, 0, 0.16f, 0.9f);
            o.effectDistance = new Vector2(5, -5);
            var frame = new Texture2D(2, 2, TextureFormat.RGB24, false);
            var page = new Texture2D(w, h, TextureFormat.RGBA32, false);
            // A key frame on every beat, so each shot starts clean.
            var v = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 15, numConsecutiveBFrames = 0,
                profile = VideoEncodingProfile.H264High }) { frameRate = new MediaRational(Rate), width = (uint)w, height = (uint)h,
                targetBitRate = rate };
            var s = new AudioTrackAttributes { sampleRate = new MediaRational(Hz), channelCount = 2, language = "" };
            int per = Hz / Rate * 2;
            using (var mp4 = new MediaEncoder(to, v, s))
            using (var part = new NativeArray<float>(per, Allocator.Persistent))
                foreach (var c in cuts)
                    for (int i = 0; i < c.count; i++)
                    {
                        string f = $"{c.dir}/f{c.from + (c.still ? 0 : i):D5}.jpg";
                        if (File.Exists(f)) frame.LoadImage(File.ReadAllBytes(f));
                        pic.texture = frame;
                        float t = i / (float)Rate, left = (c.count - i) / (float)Rate, end = c == cuts.Last() ? left / 1.2f : 1;
                        float hit = 1 + 0.035f * Mathf.Exp(-t * 14);   // every cut lands with a small bump
                        pic.rectTransform.localScale = Vector3.one * hit;
                        pic.color = Color.Lerp(Color.black, Color.white, end);
                        words.text = c.text;
                        float pop = Mathf.Clamp01(t / 0.16f), ease = 1 + 2.2f * Mathf.Pow(pop - 1, 3) + 1.2f * Mathf.Pow(pop - 1, 2);
                        place.localScale = Vector3.one * Mathf.Max(0.01f, ease);
                        float high = Mathf.Max(150, words.preferredHeight + 50);
                        place.sizeDelta = new Vector2(Mathf.Max(1180, words.preferredWidth + 150), high);
                        place.anchoredPosition = new Vector2(0, 118 + high / 2);
                        plate.enabled = c.text != "";
                        plate.color = new Color(0.86f, 0.1f, 0.42f, Mathf.Min(1, end));
                        words.color = new Color(1, 1, 1, Mathf.Min(1, end));
                        Canvas.ForceUpdateCanvases();
                        cam.Render();
                        Graphics.Blit(rt, final);
                        RenderTexture.active = final;
                        page.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        page.Apply();
                        RenderTexture.active = null;
                        if (!mp4.AddFrame(page)) throw new System.Exception("the encoder refused a frame");
                        NativeArray<float>.Copy(sound, (c.at + i) * per, part, 0, per);
                        mp4.AddSamples(part);
                        if (i == c.count / 2)
                        {
                            string look = "Logs/Trailer " + Path.GetFileNameWithoutExtension(to);
                            Directory.CreateDirectory(look);
                            File.WriteAllBytes($"{look}/{cuts.IndexOf(c):D2} {c.dir}.jpg", page.EncodeToJPG(85));
                        }
                    }
            Object.DestroyImmediate(cv.gameObject);
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log($"trailer: {cuts.Last().at + cuts.Last().count} frames, {new FileInfo(to).Length / 1e6f:F1} MB");
        }

        // ---- a short moving picture for the page

        const int GW = 640, GH = 360, Skip = 3;

        static void Moving(List<(string dir, int from, int count)> parts)
        {
            var frames = new List<Color32[]>();
            var big = new Texture2D(2, 2, TextureFormat.RGB24, true);
            var rt = new RenderTexture(GW, GH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var small = new Texture2D(GW, GH, TextureFormat.RGBA32, false);
            foreach (var p in parts)
                for (int i = 0; i < p.count; i += Skip)
                {
                    big.LoadImage(File.ReadAllBytes($"{p.dir}/f{p.from + i:D5}.jpg"));
                    big.filterMode = FilterMode.Trilinear;
                    Graphics.Blit(big, rt);
                    RenderTexture.active = rt;
                    small.ReadPixels(new Rect(0, 0, GW, GH), 0, 0);
                    RenderTexture.active = null;
                    frames.Add(small.GetPixels32());
                }
            Gif.Write(Out + "/demo.gif", frames, GW, GH, Skip * 100 / Rate);
            Debug.Log($"gif: {frames.Count} frames, {new FileInfo(Out + "/demo.gif").Length / 1e6f:F1} MB");
        }
    }
}
