using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Street.EditorTools
{
    /// A small GIF writer: one palette for the whole film (median cut), a light ordered dither, and only the pixels that changed.
    public static class Gif
    {
        const int Clear = 255;

        /// Frames come bottom row first, as Unity keeps them. The pause is in hundredths of a second.
        public static void Write(string path, List<Color32[]> frames, int w, int h, int pause)
        {
            var pal = Palette(frames);
            var near = new int[32 * 32 * 32];
            for (int i = 0; i < near.Length; i++) near[i] = -1;
            int Near(int r, int g, int b)
            {
                int key = r >> 3 << 10 | g >> 3 << 5 | b >> 3;
                if (near[key] >= 0) return near[key];
                int best = 0, d = int.MaxValue;
                for (int i = 0; i < pal.Count; i++)
                {
                    int x = pal[i].r - r, y = pal[i].g - g, z = pal[i].b - b, e = 3 * x * x + 6 * y * y + 2 * z * z;
                    if (e >= d) continue;
                    d = e;
                    best = i;
                }
                return near[key] = best;
            }

            using var f = new BinaryWriter(File.Create(path));
            f.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
            f.Write((ushort)w);
            f.Write((ushort)h);
            f.Write((byte)0xF7);
            f.Write((byte)0);
            f.Write((byte)0);
            for (int i = 0; i < 256; i++)
            {
                var c = i < pal.Count ? pal[i] : new Color32(0, 0, 0, 255);
                f.Write(c.r);
                f.Write(c.g);
                f.Write(c.b);
            }
            f.Write(new byte[] { 0x21, 0xFF, 11 });
            f.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            f.Write(new byte[] { 3, 1, 0, 0, 0 });

            int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            var shown = new Color32[w * h];
            var index = new byte[w * h];
            for (int n = 0; n < frames.Count; n++)
            {
                var src = frames[n];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        var c = src[(h - 1 - y) * w + x];
                        var o = shown[i];
                        // Close enough to what is already on the screen: leave it.
                        if (n > 0 && Mathf.Abs(c.r - o.r) + Mathf.Abs(c.g - o.g) + Mathf.Abs(c.b - o.b) < 30)
                        {
                            index[i] = Clear;
                            continue;
                        }
                        int d = bayer[(y & 3) * 4 + (x & 3)] - 8;
                        int k = Near(Mathf.Clamp(c.r + d, 0, 255), Mathf.Clamp(c.g + d, 0, 255), Mathf.Clamp(c.b + d, 0, 255));
                        index[i] = (byte)k;
                        shown[i] = pal[k];
                    }
                f.Write(new byte[] { 0x21, 0xF9, 4, 5 });
                f.Write((ushort)pause);
                f.Write((byte)Clear);
                f.Write((byte)0);
                f.Write((byte)0x2C);
                f.Write((ushort)0);
                f.Write((ushort)0);
                f.Write((ushort)w);
                f.Write((ushort)h);
                f.Write((byte)0);
                Pack(f, index);
            }
            f.Write((byte)0x3B);
        }

        static List<Color32> Palette(List<Color32[]> frames)
        {
            var all = new List<Color32>();
            foreach (var fr in frames)
                for (int i = frames.IndexOf(fr) % 7; i < fr.Length; i += 211) all.Add(fr[i]);
            var boxes = new List<List<Color32>> { all };
            int Span(List<Color32> b, out int axis)
            {
                int r = b.Max(c => c.r) - b.Min(c => c.r), g = b.Max(c => c.g) - b.Min(c => c.g), u = b.Max(c => c.b) - b.Min(c => c.b);
                axis = g >= r && g >= u ? 1 : r >= u ? 0 : 2;
                return Mathf.Max(r, g, u);
            }
            var worth = new List<float> { 1 };
            while (boxes.Count < 255)
            {
                int k = worth.IndexOf(worth.Max());
                var b = boxes[k];
                if (b.Count < 2 || Span(b, out int axis) == 0) break;
                b = b.OrderBy(c => axis == 0 ? c.r : axis == 1 ? c.g : c.b).ToList();
                var one = b.GetRange(0, b.Count / 2);
                var two = b.GetRange(b.Count / 2, b.Count - b.Count / 2);
                float Worth(List<Color32> x) => x.Count < 2 ? 0 : Span(x, out _) * Mathf.Sqrt(x.Count);
                boxes[k] = one;
                worth[k] = Worth(one);
                boxes.Add(two);
                worth.Add(Worth(two));
            }
            return boxes.Select(b => new Color32((byte)b.Average(c => c.r), (byte)b.Average(c => c.g), (byte)b.Average(c => c.b), 255)).ToList();
        }

        /// LZW with eight-bit symbols, in blocks of 255 bytes.
        static void Pack(BinaryWriter f, byte[] data)
        {
            f.Write((byte)8);
            var block = new List<byte>(256);
            int bits = 0, held = 0, size = 9, next = 258;
            var book = new Dictionary<int, int>(5000);
            void Byte(byte b)
            {
                block.Add(b);
                if (block.Count < 255) return;
                f.Write((byte)255);
                f.Write(block.ToArray());
                block.Clear();
            }
            void Code(int c)
            {
                bits |= c << held;
                held += size;
                while (held >= 8)
                {
                    Byte((byte)bits);
                    bits >>= 8;
                    held -= 8;
                }
            }
            Code(256);
            int cur = data[0];
            for (int i = 1; i < data.Length; i++)
            {
                int key = cur << 8 | data[i];
                if (book.TryGetValue(key, out int known))
                {
                    cur = known;
                    continue;
                }
                Code(cur);
                if (next < 4096)
                {
                    book[key] = next;
                    if (next++ == 1 << size) size++;
                }
                else
                {
                    Code(256);
                    book.Clear();
                    size = 9;
                    next = 258;
                }
                cur = data[i];
            }
            Code(cur);
            Code(257);
            if (held > 0) Byte((byte)bits);
            if (block.Count > 0)
            {
                f.Write((byte)block.Count);
                f.Write(block.ToArray());
            }
            f.Write((byte)0);
        }
    }
}
