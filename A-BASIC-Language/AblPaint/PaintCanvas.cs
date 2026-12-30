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

public sealed partial class PaintCanvas : Control
{
    private Bitmap? _bitmap;
    private int[]? _pixelColors;
    private PicImage? _before;
    private Point _start;
    private Point _previous;
    private byte _strokeColor;
    private bool _drawing;
    private PaintTool _strokeTool;
    private bool _strokeFilled;
    private Point? _hoverPosition;
    private Size? _fitArea;
    public static readonly Palette Palette = new();
    public bool Filled { get; set; }
    public bool Grid { get; set; }
    public int Zoom { get; private set; } = 2;
    public Size PixelRatio { get; private set; } = new(1, 1);
    public bool FitsWindow => _fitArea.HasValue;
    public double ViewScale { get; private set; } = 2;
    public event EventHandler? Changed;
    public event EventHandler? ColorsChanged;
    public event Action<Point>? PointerMoved;
    public event Action<int, Point>? ZoomRequested;

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public PaintDocument? Document
    {
        get;
        set
        {
            FinishStroke();
            field = value;
            _selection = Rectangle.Empty;
            SelectionStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public PaintCanvas()
    {
        DoubleBuffered = true;
        TabStop = true;
        Cursor = Cursors.Cross;
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
    }

    public PaintTool Tool
    {
        get;
        set
        {
            InvalidatePreview();
            field = value;
            Cursor = value == PaintTool.Hand ? Cursors.Hand : Cursors.Cross;
            InvalidatePreview();
            Invalidate();
        }
    }

    public byte Foreground
    {
        get;
        set
        {
            field = value;
            InvalidatePreview();
        }
    } = 1;

    public byte Background
    {
        get;
        set
        {
            field = value;
            InvalidatePreview();
        }
    }

    public void SetZoom(int zoom) =>
        SetView(zoom, PixelRatio);

    internal void SetView(int zoom, Size pixelRatio, Size? fitArea = null)
    {
        Zoom = zoom;
        PixelRatio = pixelRatio;
        _fitArea = fitArea;
        ResizeView();
    }

    private void ResizeView()
    {
        if (Document == null)
            return;

        var width = Document.Image.Width * PixelRatio.Width;
        var height = Document.Image.Height * PixelRatio.Height;

        ViewScale = _fitArea is { } area
            ? Math.Min(Math.Max(1, area.Width) / (double)width, Math.Max(1, area.Height) / (double)height)
            : Zoom;

        Size = new Size(Math.Max(1, (int)Math.Round(width * ViewScale)), Math.Max(1, (int)Math.Round(height * ViewScale)));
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

        _pixelColors = pixels;
        
        var data = _bitmap.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        
        try
        {
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        }
        finally
        {
            _bitmap.UnlockBits(data);
        }

        ResizeView();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        if (_bitmap == null)
            return;
        
        if (Width % _bitmap.Width != 0 || Height % _bitmap.Height != 0 || !StampDestination().IsEmpty)
        {
            DrawFractionalView(e, _bitmap.Size);
        }
        else
        {
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(_bitmap, ClientRectangle, 0, 0, _bitmap.Width, _bitmap.Height, GraphicsUnit.Pixel);
        }
        
        if (Grid && Width / _bitmap.Width >= 8 && Height / _bitmap.Height >= 8)
        {
            using var pen = new Pen(Color.FromArgb(95, Color.Gray));

            for (var x = 0; x < _bitmap.Width; x++)
            {
                var column = PixelBoundary(x, _bitmap.Width, Width);
                e.Graphics.DrawLine(pen, column, 0, column, Height);
            }

            for (var y = 0; y < _bitmap.Height; y++)
            {
                var row = PixelBoundary(y, _bitmap.Height, Height);
                e.Graphics.DrawLine(pen, 0, row, Width, row);
            }
        }

        DrawSelectionOutlines(e.Graphics);
        if (Tool is PaintTool.Select or PaintTool.Stamp)
            return;

        // Paint only on the control, never into the image or bitmap cache.
        var bounds = PreviewBounds();

        if (bounds.Width == 0 || bounds.Height == 0)
            return;

        var colorIndex = _drawing ? _strokeColor : Tool == PaintTool.Eraser || (MouseButtons & MouseButtons.Right) != 0 ? Background : Foreground;
        var color = Palette.GetColor(colorIndex);
        e.Graphics.PixelOffsetMode = PixelOffsetMode.None;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, bounds);

        // Keep the cursor visible even over pixels of the same color.
        if (bounds.Width >= 4 && bounds.Height >= 4)
        {
            using var outline = new Pen(color.GetBrightness() < 0.5f ? Color.White : Color.Black);
            e.Graphics.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
    }

    private void DrawFractionalView(PaintEventArgs e, Size imageSize)
    {
        var clip = Rectangle.Intersect(ClientRectangle, e.ClipRectangle);

        if (_pixelColors == null || clip.Width == 0 || clip.Height == 0)
            return;

        // Use the same sampling as the pointer and only resample the area being repainted.
        using var display = new Bitmap(clip.Width, clip.Height, PixelFormat.Format32bppArgb);
        var columns = new int[clip.Width];
        var row = new int[clip.Width];
        var stamp = StampDestination();

        for (var x = 0; x < columns.Length; x++)
            columns[x] = PixelAt(clip.Left + x, imageSize.Width, Width);

        var data = display.LockBits(new Rectangle(Point.Empty, display.Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            for (var y = 0; y < clip.Height; y++)
            {
                var imageY = PixelAt(clip.Top + y, imageSize.Height, Height);
                var source = imageY * imageSize.Width;

                for (var x = 0; x < row.Length; x++)
                    row[x] = StampPreviewColor(columns[x], imageY, _pixelColors[source + columns[x]], stamp);
                
                Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), row.Length);
            }
        }
        finally
        {
            display.UnlockBits(data);
        }

        e.Graphics.DrawImageUnscaled(display, clip.Location);
    }

    private Rectangle PreviewBounds()
    {
        if (Document == null || Tool == PaintTool.Hand || !_hoverPosition.HasValue || !ClientRectangle.Contains(_hoverPosition.Value))
            return Rectangle.Empty;

        var pixel = Pixel(_hoverPosition.Value);
        if (Tool == PaintTool.Stamp)
            return ImageRectangleToClient(Rectangle.Intersect(StampDestination(),
                new Rectangle(0, 0, Document.Image.Width, Document.Image.Height)));

        if (Tool == PaintTool.Select)
            return Rectangle.Empty;

        var image = Document.Image;

        return Rectangle.FromLTRB(
            PixelBoundary(pixel.X, image.Width, Width),
            PixelBoundary(pixel.Y, image.Height, Height),
            PixelBoundary(pixel.X + 1, image.Width, Width),
            PixelBoundary(pixel.Y + 1, image.Height, Height));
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

        return new Point(
            PixelAt(p.X, Document.Image.Width, Width),
            PixelAt(p.Y, Document.Image.Height, Height));
    }

    // Sample at the center of each display pixel.
    private static int PixelAt(int position, int imageSize, int displaySize)
    {
        var clipped = Math.Max(0, Math.Min(displaySize - 1, position));
        return (int)(((2L * clipped + 1) * imageSize) / (2L * Math.Max(1, displaySize)));
    }

    private static int PixelBoundary(int pixel, int imageSize, int displaySize) =>
        (int)Math.Ceiling(pixel * (double)displaySize / imageSize - 0.5);
    
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (Document == null || Tool == PaintTool.Hand)
            return;

        SetPreviewPosition(e.Location);
        Focus();

        if (_drawing || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right))
            return;
        
        _start = _previous = Pixel(e.Location);

        if (Tool == PaintTool.Select)
        {
            if (e.Button == MouseButtons.Left)
            {
                _selecting = true;
                SetSelection(RectangleFromPoints(_start, _start));
                Capture = true;
            }
            return;
        }

        if (Tool == PaintTool.Stamp)
        {
            if (e.Button == MouseButtons.Right)
                CancelSelectionInteraction();
            else
                StampAt(_start);
            return;
        }
        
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
        else if (_selecting)
            SetSelection(RectangleFromPoints(_start, p));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        SetPreviewPosition(e.Location);
        InvalidatePreview();

        if (_selecting)
        {
            if (e.Button != MouseButtons.Left)
                return;

            SetSelection(RectangleFromPoints(_start, Pixel(e.Location)));
            FinishSelection();
            return;
        }

        if (!_drawing)
            return;

        DrawTo(Pixel(e.Location));
        FinishStroke();
    }

    public void FinishStroke()
    {
        FinishSelection();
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
        if (e.KeyCode == Keys.Escape && Tool is PaintTool.Select or PaintTool.Stamp)
        {
            CancelSelectionInteraction();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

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
