using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using A_BASIC_Language.TerminalMatrix.TerminalColor;
using AblPaint.Components;

namespace AblPaint
{
    public sealed class PaintCanvas : Control
    {
        public static readonly Palette Palette = new Palette();
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public PaintDocument Document { get; set; }
        public PaintTool Tool { get; set; }
        public byte Foreground { get; set; } = 1;
        public byte Background { get; set; }
        public bool Filled { get; set; }
        public bool Grid { get; set; }
        public int Zoom { get; private set; } = 2;
        public event EventHandler Changed;
        public event EventHandler ColorsChanged;
        public event Action<Point> PointerMoved;
        public event Action<int, Point> ZoomRequested;
        private Bitmap bitmap;
        private PicImage before;
        private Point start, previous;
        private byte strokeColor;
        private bool drawing;
        private PaintTool strokeTool;
        private bool strokeFilled;
        public PaintCanvas()
        {
            DoubleBuffered = true; TabStop = true; Cursor = Cursors.Cross;
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        }
        public void SetZoom(int zoom)
        {
            Zoom = zoom; Size = new Size(Document.Image.Width * zoom, Document.Image.Height * zoom); Invalidate();
        }
        public void RefreshImage()
        {
            var image = Document.Image;
            if (bitmap == null || bitmap.Width != image.Width || bitmap.Height != image.Height)
            { if (bitmap != null) bitmap.Dispose(); bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb); }
            var pixels = new int[image.Pixels.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Palette.GetColor(image.Pixels[i]).ToArgb();
            var data = bitmap.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try { Marshal.Copy(pixels, 0, data.Scan0, pixels.Length); }
            finally { bitmap.UnlockBits(data); }
            SetZoom(Zoom);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (bitmap == null) return;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(bitmap, new Rectangle(0, 0, Width, Height), 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel);
            if (Grid && Zoom >= 8)
            {
                using (var pen = new Pen(Color.FromArgb(95, Color.Gray)))
                {
                    for (int x = 0; x < Width; x += Zoom) e.Graphics.DrawLine(pen, x, 0, x, Height);
                    for (int y = 0; y < Height; y += Zoom) e.Graphics.DrawLine(pen, 0, y, Width, y);
                }
            }
        }
        private Point Pixel(Point p)
        { return new Point(Math.Max(0, Math.Min(Document.Image.Width - 1, (int)Math.Floor(p.X / (double)Zoom))), Math.Max(0, Math.Min(Document.Image.Height - 1, (int)Math.Floor(p.Y / (double)Zoom)))); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Document == null) return;
            Focus();
            if (drawing || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right)) return;
            start = previous = Pixel(e.Location);
            if (Tool == PaintTool.Picker)
            {
                byte color = Document.Image.Pixels[start.Y * Document.Image.Width + start.X];
                if (e.Button == MouseButtons.Left) Foreground = color; else Background = color;
                ColorsChanged?.Invoke(this, EventArgs.Empty); return;
            }
            strokeColor = Tool == PaintTool.Eraser || e.Button == MouseButtons.Right ? Background : Foreground;
            strokeTool = Tool; strokeFilled = Filled;
            if (Tool == PaintTool.Fill)
            { DrawingTools.Fill(Document.Image, start.X, start.Y, strokeColor); Document.Commit(); RefreshImage(); Changed?.Invoke(this, EventArgs.Empty); return; }
            before = Document.Image.Clone(); drawing = true; Capture = true;
            DrawTo(start);
        }
        private void DrawTo(Point p)
        {
            if (strokeTool == PaintTool.Pencil || strokeTool == PaintTool.Eraser)
                DrawingTools.Line(Document.Image, previous.X, previous.Y, p.X, p.Y, strokeColor);
            else
            {
                Array.Copy(before.Pixels, Document.Image.Pixels, before.Pixels.Length);
                DrawingTools.Shape(Document.Image, strokeTool, start.X, start.Y, p.X, p.Y, strokeColor, strokeFilled);
            }
            previous = p; RefreshImage();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Document == null) return;
            var p = Pixel(e.Location); PointerMoved?.Invoke(p);
            if (drawing) DrawTo(p);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        { base.OnMouseUp(e); if (drawing) { DrawTo(Pixel(e.Location)); FinishStroke(); } }
        public void FinishStroke()
        {
            if (!drawing) return;
            drawing = false; before = null; Capture = false;
            Document.Commit(); Changed?.Invoke(this, EventArgs.Empty);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        { base.OnMouseCaptureChanged(e); if (!Capture) FinishStroke(); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            // Consume the wheel so the parent does not also scroll after zooming.
            var handled = e as HandledMouseEventArgs;
            if (handled != null) handled.Handled = true;
            if (Document != null) { FinishStroke(); ZoomRequested?.Invoke(e.Delta, PointToScreen(e.Location)); }
        }
        protected override bool IsInputKey(Keys keyData)
        { return keyData == Keys.Escape || base.IsInputKey(keyData); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && drawing)
            {
                Array.Copy(before.Pixels, Document.Image.Pixels, before.Pixels.Length);
                drawing = false; before = null; Capture = false; RefreshImage(); Changed?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
        protected override void Dispose(bool disposing)
        { if (disposing && bitmap != null) bitmap.Dispose(); base.Dispose(disposing); }
    }
}
