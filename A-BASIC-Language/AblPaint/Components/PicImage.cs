using System;

namespace AblPaint.Components;

public sealed class PicImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }

    public PicImage(int width, int height)
    {
        if (width < 1 || width > 640 || height < 1 || height > 200)
            throw new ArgumentOutOfRangeException(nameof(width), @"Image dimensions must be 1–640 pixels wide and 1–200 pixels high.");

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
        if (color > 15)
            throw new ArgumentOutOfRangeException(nameof(color));

        if (x >= 0 && y >= 0 && x < Width && y < Height)
            Pixels[y * Width + x] = color;
    }
}
