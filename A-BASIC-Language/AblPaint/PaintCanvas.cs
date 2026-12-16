#nullable enable
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using A_BASIC_Language.TerminalMatrix.TerminalColor;
using AblPaint.Components;

namespace AblPaint;

public sealed class PaintCanvas : Control
{
    private Bitmap? _bitmap;
    private PicImage? _before;
    private Point _start;
    private Point _previous;
    private byte _strokeColor;
    private bool _drawing;
    private PaintTool _strokeTool;
    private bool _strokeFilled;
    private Point? _hoverPosition;
    private PaintTool _tool;
    private byte _foreground = 1;
    private byte _background;
    public static readonly Palette Palette = new();
    public bool Filled { get; set; }
    public bool Grid { get; set; }
    public int Zoom { get; private set; } = 2;
    public event EventHandler? Changed;
    public event EventHandler? ColorsChanged;
    public event Action<Point>? PointerMoved;
    public event Action<int, Point>? ZoomRequested;

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public PaintDocument? Document { get; set; }

    public PaintCanvas()
    {
        DoubleBuffered = true;
        TabStop = true;
        Cursor = Cursors.Cross;
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
    }

    public PaintTool Tool
    {
        get => _tool;
        set { _tool = value; InvalidatePreview(); }
    }
    public byte Foreground
    {
        get => _foreground;
        set { _foreground = value; InvalidatePreview(); }
    }
    public byte Background
    {
        get => _background;
        set { _background = value; InvalidatePreview(); }
    }

    public void SetZoom(int zoom)
    {
        if (Document == null)
            return;

        Zoom = zoom;
        Size = new Size(Document.Image.Width * zoom, Document.Image.Height * zoom);
        Invalidate();
    }

    public void RefreshImage()
    {
        if (Document == null)
            return;

        var image = Document.Image;

        if (_bitmap == null || _bitmap.Width != image.Width || _bitmap.Height != image.Height)
        {
            _bitmap?.Dispose();
            _bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        }

        var pixels = new int[image.Pixels.Length];
        
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = Palette.GetColor(image.Pixels[i]).ToArgb();
        
        var data = _bitmap.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        
        try
        {
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        }
        finally
        {
            _bitmap.UnlockBits(data);
        }

        SetZoom(Zoom);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        if (_bitmap == null)
            return;
        
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(_bitmap, new Rectangle(0, 0, Width, Height), 0, 0, _bitmap.Width, _bitmap.Height, GraphicsUnit.Pixel);
        
        if (Grid && Zoom >= 8)
        {
            using var pen = new Pen(Color.FromArgb(95, Color.Gray));

            for (var x = 0; x < Width; x += Zoom)
                e.Graphics.DrawLine(pen, x, 0, x, Height);

            for (var y = 0; y < Height; y += Zoom)
                e.Graphics.DrawLine(pen, 0, y, Width, y);
        }

        // Paint only on the control, never into the image or bitmap cache.
        var bounds = PreviewBounds();

        if (bounds.IsEmpty)
            return;

        var colorIndex = _drawing ? _strokeColor : Tool == PaintTool.Eraser || (MouseButtons & MouseButtons.Right) != 0 ? Background : Foreground;
        var color = Palette.GetColor(colorIndex);
        e.Graphics.PixelOffsetMode = PixelOffsetMode.None;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, bounds);

        // Keep the cursor visible even over pixels of the same color.
        if (Zoom >= 4)
        {
            using var outline = new Pen(color.GetBrightness() < 0.5f ? Color.White : Color.Black);
            e.Graphics.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
    }

    private Rectangle PreviewBounds()
    {
        if (Document == null || !_hoverPosition.HasValue || !ClientRectangle.Contains(_hoverPosition.Value))
            return Rectangle.Empty;

        var pixel = Pixel(_hoverPosition.Value);
        return new Rectangle(pixel.X * Zoom, pixel.Y * Zoom, Zoom, Zoom);
    }

    private void InvalidatePreview()
    {
        var bounds = PreviewBounds();
        if (!bounds.IsEmpty)
            Invalidate(bounds);
    }

    private void SetPreviewPosition(Point? location)
    {
        var previous = PreviewBounds();
        _hoverPosition = location;
        var current = PreviewBounds();

        if (previous == current)
            return;

        if (!previous.IsEmpty)
            Invalidate(previous);

        if (!current.IsEmpty)
            Invalidate(current);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        SetPreviewPosition(PointToClient(MousePosition));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetPreviewPosition(null);
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);

        if (_hoverPosition.HasValue && IsHandleCreated)
            SetPreviewPosition(PointToClient(MousePosition));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);

        if (_hoverPosition.HasValue && IsHandleCreated)
            SetPreviewPosition(PointToClient(MousePosition));
    }

    private Point Pixel(Point p)
    {
        if (Document == null)
            return Point.Empty;

        var x = Math.Max(0, Math.Min(Document.Image.Width - 1, (int)Math.Floor(p.X / (double)Zoom)));
        var y = Math.Max(0, Math.Min(Document.Image.Height - 1, (int)Math.Floor(p.Y / (double)Zoom)));
        return new Point(x, y);
    }
    
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (Document == null)
            return;

        SetPreviewPosition(e.Location);
        Focus();

        if (_drawing || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right))
            return;
        
        _start = _previous = Pixel(e.Location);
        
        if (Tool == PaintTool.Picker)
        {
            var color = Document.Image.Pixels[_start.Y * Document.Image.Width + _start.X];
            if (e.Button == MouseButtons.Left) Foreground = color; else Background = color;
            ColorsChanged?.Invoke(this, EventArgs.Empty); return;
        }

        _strokeColor = Tool == PaintTool.Eraser || e.Button == MouseButtons.Right ? Background : Foreground;
        _strokeTool = Tool; _strokeFilled = Filled;

        if (Tool == PaintTool.Fill)
        {
            DrawingTools.Fill(Document.Image, _start.X, _start.Y, _strokeColor);
            Document.Commit(); RefreshImage();
            Changed?.Invoke(this, EventArgs.Empty); return;
        }

        _before = Document.Image.Clone(); _drawing = true; Capture = true;
        DrawTo(_start);
    }

    private void DrawTo(Point p)
    {
        if (Document == null || _before == null)
            return;

        if (_strokeTool is PaintTool.Pencil or PaintTool.Eraser)
        {
            DrawingTools.Line(Document.Image, _previous.X, _previous.Y, p.X, p.Y, _strokeColor);
        }
        else
        {
            Array.Copy(_before.Pixels, Document.Image.Pixels, _before.Pixels.Length);
            DrawingTools.Shape(Document.Image, _strokeTool, _start.X, _start.Y, p.X, p.Y, _strokeColor, _strokeFilled);
        }

        _previous = p; RefreshImage();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (Document == null)
            return;

        var p = Pixel(e.Location);
        SetPreviewPosition(e.Location);
        PointerMoved?.Invoke(p);

        if (_drawing)
            DrawTo(p);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        SetPreviewPosition(e.Location);
        InvalidatePreview();

        if (!_drawing)
            return;

        DrawTo(Pixel(e.Location));
        FinishStroke();
    }

    public void FinishStroke()
    {
        if (!_drawing)
            return;

        _drawing = false;
        _before = null;
        Capture = false;
        InvalidatePreview();
        Document?.Commit();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        
        if (!Capture)
            FinishStroke();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Consume the wheel so the parent does not also scroll after zooming.
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;

        if (Document == null)
            return;

        FinishStroke();
        ZoomRequested?.Invoke(e.Delta, PointToScreen(e.Location));
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData == Keys.Escape || base.IsInputKey(keyData);
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Document == null || _before == null)
            return;

        if (e.KeyCode == Keys.Escape && _drawing)
        {
            Array.Copy(_before.Pixels, Document.Image.Pixels, _before.Pixels.Length);
            _drawing = false;
            _before = null;
            Capture = false;
            RefreshImage();
            Changed?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _bitmap != null)
            _bitmap.Dispose();
        
        base.Dispose(disposing);
    }
}
