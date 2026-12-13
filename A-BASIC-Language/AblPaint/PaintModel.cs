using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AblPaint
{
    public sealed class PicImage
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public byte[] Pixels { get; private set; }
        public PicImage(int width, int height)
        {
            if (width < 1 || width > 640 || height < 1 || height > 200)
                throw new ArgumentOutOfRangeException("width", "Image dimensions must be 1–640 pixels wide and 1–200 pixels high.");
            Width = width; Height = height; Pixels = new byte[width * height];
        }
        public PicImage Clone()
        {
            var copy = new PicImage(Width, Height);
            Array.Copy(Pixels, copy.Pixels, Pixels.Length);
            return copy;
        }
        public void SetPixel(int x, int y, byte color)
        {
            if (color > 15) throw new ArgumentOutOfRangeException("color");
            if (x >= 0 && y >= 0 && x < Width && y < Height) Pixels[y * Width + x] = color;
        }
    }

    public static class PicFile
    {
        public static PicImage Read(Stream stream)
        {
            int low = stream.ReadByte(), high = stream.ReadByte(), height = stream.ReadByte();
            int width = low | (high << 8);
            if (low < 0 || high < 0 || height < 1 || height > 200 || width < 1 || width > 640)
                throw new InvalidDataException("Invalid PIC header or image dimensions.");
            var image = new PicImage(width, height);
            for (int i = 0; i < image.Pixels.Length; i++)
            {
                int value = stream.ReadByte();
                if (value < 0 || value > 15) throw new InvalidDataException("The PIC file is incomplete or contains an invalid color index.");
                image.Pixels[i] = (byte)value;
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("The PIC file contains extra data.");
            return image;
        }
        public static void Write(Stream stream, PicImage image)
        {
            if (image.Pixels.Any(p => p > 15)) throw new InvalidDataException("Invalid color index.");
            stream.WriteByte((byte)(image.Width & 255)); stream.WriteByte((byte)(image.Width >> 8));
            stream.WriteByte((byte)image.Height); stream.Write(image.Pixels, 0, image.Pixels.Length);
        }
        public static void Save(string path, PicImage image)
        {
            string target = Path.GetFullPath(path);
            string temporary = Path.Combine(Path.GetDirectoryName(target), Guid.NewGuid() + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                { Write(stream, image); stream.Flush(true); }
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    public sealed class PaintDocument
    {
        private readonly List<PicImage> history = new List<PicImage>();
        private int position;
        private PicImage saved;
        public PicImage Image { get; private set; }
        public string FileName { get; private set; }
        public bool CanUndo { get { return position > 0; } }
        public bool CanRedo { get { return position + 1 < history.Count; } }
        public bool IsDirty { get { return saved == null || Image.Width != saved.Width || Image.Height != saved.Height || !Image.Pixels.SequenceEqual(saved.Pixels); } }
        public PaintDocument(PicImage image, string fileName = null)
        {
            Image = image; FileName = fileName; history.Add(image.Clone()); saved = image.Clone();
        }
        public void Commit()
        {
            if (Image.Pixels.SequenceEqual(history[position].Pixels)) return;
            history.RemoveRange(position + 1, history.Count - position - 1);
            history.Add(Image.Clone()); position++;
            if (history.Count > 101) { history.RemoveAt(0); position--; }
        }
        public void Undo() { if (CanUndo) Image = history[--position].Clone(); }
        public void Redo() { if (CanRedo) Image = history[++position].Clone(); }
        public void MarkSaved(string fileName) { FileName = fileName; saved = Image.Clone(); }
    }

    public enum PaintTool { Pencil, Eraser, Fill, Picker, Line, Rectangle, Ellipse }
    public static class DrawingTools
    {
        public static void Line(PicImage image, int x0, int y0, int x1, int y1, byte color)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1, error = dx + dy;
            while (true)
            {
                image.SetPixel(x0, y0, color);
                if (x0 == x1 && y0 == y1) break;
                int twice = 2 * error;
                if (twice >= dy) { error += dy; x0 += sx; }
                if (twice <= dx) { error += dx; y0 += sy; }
            }
        }
        public static void Fill(PicImage image, int x, int y, byte color)
        {
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height) return;
            byte original = image.Pixels[y * image.Width + x];
            if (original == color) return;
            var queue = new Queue<int>();
            int start = y * image.Width + x;
            image.Pixels[start] = color; queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int p = queue.Dequeue(), px = p % image.Width, py = p / image.Width;
                if (px > 0) Visit(image, p - 1, original, color, queue);
                if (px + 1 < image.Width) Visit(image, p + 1, original, color, queue);
                if (py > 0) Visit(image, p - image.Width, original, color, queue);
                if (py + 1 < image.Height) Visit(image, p + image.Width, original, color, queue);
            }
        }
        private static void Visit(PicImage image, int p, byte original, byte color, Queue<int> queue)
        { if (image.Pixels[p] == original) { image.Pixels[p] = color; queue.Enqueue(p); } }
        public static void Shape(PicImage image, PaintTool tool, int x0, int y0, int x1, int y1, byte color, bool filled)
        {
            if (tool == PaintTool.Line) { Line(image, x0, y0, x1, y1, color); return; }
            int left = Math.Min(x0, x1), right = Math.Max(x0, x1), top = Math.Min(y0, y1), bottom = Math.Max(y0, y1);
            if (tool == PaintTool.Rectangle)
            {
                for (int y = top; y <= bottom; y++)
                    for (int x = left; x <= right; x++)
                        if (filled || y == top || y == bottom || x == left || x == right) image.SetPixel(x, y, color);
                return;
            }
            if (left == right || top == bottom) { Line(image, left, top, right, bottom, color); return; }
            double cx = (left + right) / 2.0, cy = (top + bottom) / 2.0;
            double rx = (right - left) / 2.0, ry = (bottom - top) / 2.0;
            if (filled)
            {
                for (int y = top; y <= bottom; y++)
                {
                    int span = (int)Math.Round(rx * Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - cy) / ry, 2))));
                    Line(image, (int)Math.Ceiling(cx - span), y, (int)Math.Floor(cx + span), y, color);
                }
            }
            else
            {
                int steps = (int)Math.Ceiling(2 * Math.PI * Math.Max(rx, ry) * 2);
                int previousX = right, previousY = (int)Math.Round(cy);
                for (int i = 1; i <= steps; i++)
                {
                    double angle = i * 2 * Math.PI / steps;
                    int x = (int)Math.Round(cx + rx * Math.Cos(angle)), y = (int)Math.Round(cy + ry * Math.Sin(angle));
                    Line(image, previousX, previousY, x, y, color); previousX = x; previousY = y;
                }
            }
        }
    }
}
