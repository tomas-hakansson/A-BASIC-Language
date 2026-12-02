using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.SpriteManagement;

namespace A_BASIC_Language.TerminalMatrix.PixelMapLibrary;

public class Pixelmap
{
    private readonly Bitmap _bitmap;
    private BitmapData? _data;
    private byte[]? _pixels;
    internal const PixelFormat Format = PixelFormat.Format24bppRgb;
    private const int BytesPerPixel = 3;
    public int Width { get; }
    public int Height { get; }

    public Pixelmap(Bitmap bitmap)
    {
        if (bitmap == null)
            throw new ArgumentNullException(nameof(bitmap));

        if (bitmap.PixelFormat != Format)
            throw new ArgumentException(@"Bitmap must use Format24bppRgb. Use CreateCompatibleBitmap to convert images.", nameof(bitmap));

        _bitmap = bitmap;
        _pixels = null;
        _data = null;
        Width = _bitmap.Width;
        Height = _bitmap.Height;
    }

    public static Bitmap CreateCompatibleBitmap(int width, int height) =>
        new(width, height, Format);

    public void LockBits()
    {
        if (_data != null)
            throw new InvalidOperationException("Bitmap is already locked.");

        var rowBytes = checked(Width * BytesPerPixel);
        var pixels = new byte[checked(rowBytes * Height)];
        var rect = new Rectangle(0, 0, Width, Height);
        var data = _bitmap.LockBits(rect, ImageLockMode.ReadWrite, Format);

        try
        {
            for (var y = 0; y < Height; y++)
                Marshal.Copy(IntPtr.Add(data.Scan0, checked(y * data.Stride)), pixels, y * rowBytes, rowBytes);
            _pixels = pixels;
            _data = data;
        }
        catch
        {
            _bitmap.UnlockBits(data);
            throw;
        }
    }

    public void UnlockBits()
    {
        if (_data == null)
            throw new InvalidOperationException("Bitmap is not locked.");

        var data = _data;

        try
        {
            var rowBytes = checked(Width * BytesPerPixel);

            for (var y = 0; y < Height; y++)
                Marshal.Copy(_pixels!, y * rowBytes, IntPtr.Add(data.Scan0, checked(y * data.Stride)), rowBytes);
        }
        finally
        {
            _bitmap.UnlockBits(data);
            _data = null;
            _pixels = null;
        }
    }

    public void SetPixel(int x, int y, Color color)
    {
        var i = (y * Width + x) * BytesPerPixel;
        _pixels![i] = color.B;
        _pixels[i + 1] = color.G;
        _pixels[i + 2] = color.R;
    }

    public void RangeSafeSetPixel(int x, int y, Color color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        var i = (y * Width + x) * BytesPerPixel;
        _pixels![i] = color.B;
        _pixels[i + 1] = color.G;
        _pixels[i + 2] = color.R;
    }

    public void Clear(Color color)
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                SetPixel(x, y, color);
    }

    public void DrawSprite(MonochromeSprite s, int plane, int x, int y, Color color)
    {
        s.CurrentPlane = plane;

        for (var yp = 0; yp < s.Height; yp++)
        {
            for (var xp = 0; xp < s.Width; xp++)
            {
                if (s.Get(xp, yp))
                    RangeSafeSetPixel(xp + x, yp + y, color);
            }
        }
    }

    public void DrawSpriteOpaque(MonochromeSprite s, int plane, int x, int y, Color foreColor, Color backColor)
    {
        s.CurrentPlane = plane;

        for (var yp = 0; yp < s.Height; yp++)
        {
            for (var xp = 0; xp < s.Width; xp++)
            {
                RangeSafeSetPixel(xp + x, yp + y, s.Get(xp, yp) ? foreColor : backColor);
            }
        }
    }
}
