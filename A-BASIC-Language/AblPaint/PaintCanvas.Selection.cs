#nullable enable
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using AblPaint.Components;

namespace AblPaint;

public sealed partial class PaintCanvas
{
    private Rectangle _selection;
    private bool _selecting;
    private PicImage? _brush;
    private int[]? _brushColors;

    public event EventHandler? SelectionStateChanged;

    [Browsable(false)]
    public Rectangle Selection => _selection;

    [Browsable(false)]
    public bool HasBrush => _brush != null;

    [Browsable(false)]
    public Size BrushSize => _brush == null ? Size.Empty : new Size(_brush.Width, _brush.Height);

    [DefaultValue(true)]
    public bool TransparentStamp
    {
        get;
        set
        {
            field = value;
            InvalidatePreview();
        }
    } = true;

    public void SelectAll()
    {
        FinishStroke();
        if (Document != null)
            SetSelection(new Rectangle(0, 0, Document.Image.Width, Document.Image.Height));
    }

    public void Deselect()
    {
        FinishSelection();
        SetSelection(Rectangle.Empty);
    }

    public void CopySelection()
    {
        FinishStroke();
        if (Document == null || _selection.IsEmpty)
            return;

        var image = Document.Image;
        _brush = new PicImage(_selection.Width, _selection.Height);
        _brushColors = new int[_brush.Pixels.Length];
        for (var y = 0; y < _brush.Height; y++)
        {
            Array.Copy(image.Pixels, (_selection.Top + y) * image.Width + _selection.Left,
                _brush.Pixels, y * _brush.Width, _brush.Width);
        }

        for (var i = 0; i < _brush.Pixels.Length; i++)
            _brushColors[i] = Palette.GetColor(_brush.Pixels[i]).ToArgb();

        SelectionStateChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void CutSelection()
    {
        CopySelection();
        DeleteSelection();
    }

    public void DeleteSelection()
    {
        FinishStroke();
        
        if (Document == null || _selection.IsEmpty)
            return;

        var image = Document.Image;
        
        for (var y = _selection.Top; y < _selection.Bottom; y++)
        {
            for (var x = _selection.Left; x < _selection.Right; x++)
            {
                image.SetPixel(x, y, Background);
            }
        }

        Document.Commit();
        RefreshImage();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetSelection(Rectangle rectangle)
    {
        if (_selection == rectangle)
            return;

        _selection = rectangle;
        Invalidate();
        SelectionStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void FinishSelection()
    {
        if (!_selecting)
            return;

        _selecting = false;
        Capture = false;
    }

    private void CancelSelectionInteraction()
    {
        Deselect();

        if (Tool == PaintTool.Stamp)
            Tool = PaintTool.Select;
        
        SelectionStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static Rectangle RectangleFromPoints(Point first, Point second) =>
        Rectangle.FromLTRB(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y),
            Math.Max(first.X, second.X) + 1, Math.Max(first.Y, second.Y) + 1);

    private Rectangle StampRectangle(Point center) => _brush == null
        ? Rectangle.Empty
        : new Rectangle(center.X - _brush.Width / 2, center.Y - _brush.Height / 2, _brush.Width, _brush.Height);

    private Rectangle StampDestination()
    {
        if (Document == null || Tool != PaintTool.Stamp || _brush == null || !_hoverPosition.HasValue || !ClientRectangle.Contains(_hoverPosition.Value))
            return Rectangle.Empty;

        return StampRectangle(Pixel(_hoverPosition.Value));
    }

    private int StampPreviewColor(int x, int y, int original, Rectangle destination)
    {
        if (_brush == null || _brushColors == null || !destination.Contains(x, y))
            return original;

        var offset = (y - destination.Top) * _brush.Width + x - destination.Left;
        return TransparentStamp && _brush.Pixels[offset] == Background ? original : _brushColors[offset];
    }

    private void StampAt(Point center)
    {
        if (Document == null || _brush == null)
            return;

        var destination = StampRectangle(center);
        var image = Document.Image;
        var clipped = Rectangle.Intersect(destination, new Rectangle(0, 0, image.Width, image.Height));

        for (var y = clipped.Top; y < clipped.Bottom; y++)
        {
            for (var x = clipped.Left; x < clipped.Right; x++)
            {
                var index = _brush.Pixels[(y - destination.Top) * _brush.Width + x - destination.Left];
                
                if (!TransparentStamp || index != Background)
                    image.SetPixel(x, y, index);
            }
        }

        Document.Commit();
        RefreshImage();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private Rectangle ImageRectangleToClient(Rectangle rectangle)
    {
        if (Document == null || rectangle.IsEmpty)
            return Rectangle.Empty;

        return Rectangle.FromLTRB(
            PixelBoundary(rectangle.Left, Document.Image.Width, Width),
            PixelBoundary(rectangle.Top, Document.Image.Height, Height),
            PixelBoundary(rectangle.Right, Document.Image.Width, Width),
            PixelBoundary(rectangle.Bottom, Document.Image.Height, Height));
    }

    private void DrawSelectionOutlines(Graphics graphics)
    {
        graphics.PixelOffsetMode = PixelOffsetMode.None;

        if (Tool != PaintTool.Stamp)
            DrawOutline(ImageRectangleToClient(_selection));
        
        DrawOutline(ImageRectangleToClient(StampDestination()));

        void DrawOutline(Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            using var white = new Pen(Color.White);
            
            using var black = new Pen(Color.Black)
            {
                DashStyle = DashStyle.Dash
            };

            graphics.DrawRectangle(white, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            graphics.DrawRectangle(black, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
    }
}
