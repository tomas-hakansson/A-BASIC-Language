using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace AblPaint.Components;

internal static class ImageImport
{
    private const int OrientationProperty = 0x0112;
    private const double NearPaletteDistance = 0.012;
    private const double EdgeDistance = 0.13;
    private static readonly double[] LinearChannel = Enumerable.Range(0, 256).Select(ToLinear).ToArray();

    public static PicImage Read(Stream stream, Color background, Size pixelRatio, Size maximumSize)
    {
        using var source = Image.FromStream(stream, useEmbeddedColorManagement: true, validateImageData: true);

        if (source.RawFormat.Guid != ImageFormat.Png.Guid && source.RawFormat.Guid != ImageFormat.Jpeg.Guid)
            throw new InvalidDataException("Select a PNG or JPEG image.");

        ApplyOrientation(source);
        // Convert square source pixels to the selected display pixel shape before fitting the PIC limits.
        var logicalWidth = source.Width / (double)pixelRatio.Width;
        var logicalHeight = source.Height / (double)pixelRatio.Height;
        var scale = Math.Min(1, Math.Min(maximumSize.Width / logicalWidth, maximumSize.Height / logicalHeight));
        var width = Math.Max(1, (int)Math.Round(logicalWidth * scale));
        var height = Math.Max(1, (int)Math.Round(logicalHeight * scale));

        using var resized = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(resized))

        using (var sampling = new ImageAttributes())
        {
            graphics.Clear(background);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            sampling.SetWrapMode(WrapMode.TileFlipXY);
            graphics.DrawImage(source, new Rectangle(0, 0, width, height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, sampling);
        }

        return Quantize(resized);
    }

    private static void ApplyOrientation(Image image)
    {
        if (!image.PropertyIdList.Contains(OrientationProperty))
            return;

        var orientation = image.GetPropertyItem(OrientationProperty).Value;
        if (orientation.Length == 0)
            return;

        var transform = orientation[0] switch
        {
            2 => RotateFlipType.RotateNoneFlipX,
            3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX,
            6 => RotateFlipType.Rotate90FlipNone,
            7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone
        };
        if (transform != RotateFlipType.RotateNoneFlipNone)
            image.RotateFlip(transform);
    }

    private static PicImage Quantize(Bitmap bitmap)
    {
        var width = bitmap.Width;
        var height = bitmap.Height;
        var image = new PicImage(width, height);
        var palette = PaintCanvas.Palette.Select(LinearRgb).ToArray();
        var paletteLab = palette.Select(Oklab).ToArray();
        var source = new Channels[width * height];
        var sourceLab = new Channels[source.Length];
        var errors = new Channels[source.Length];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var index = y * width + x;
                source[index] = LinearRgb(bitmap.GetPixel(x, y));
                sourceLab[index] = Oklab(source[index]);
            }
        }

        for (var y = 0; y < height; y++)
        {
            var direction = y % 2 == 0 ? 1 : -1;
            var start = direction == 1 ? 0 : width - 1;

            for (var x = start; x >= 0 && x < width; x += direction)
            {
                var index = y * width + x;
                var originalColor = Nearest(sourceLab[index], paletteLab, out var distance);

                if (distance <= NearPaletteDistance * NearPaletteDistance)
                {
                    // Keep palette-colored areas clean, even next to dithered pixels.
                    image.Pixels[index] = originalColor;
                    continue;
                }

                var adjusted = (source[index] + errors[index]).Clamp();
                var chosenColor = Nearest(Oklab(adjusted), paletteLab, out _);
                image.Pixels[index] = chosenColor;
                var error = adjusted - palette[chosenColor];

                // Serpentine Floyd–Steinberg diffusion, stopped at strong edges.
                Diffuse(x + direction, y, 7.0 / 16);
                Diffuse(x - direction, y + 1, 3.0 / 16);
                Diffuse(x, y + 1, 5.0 / 16);
                Diffuse(x + direction, y + 1, 1.0 / 16);

                void Diffuse(int targetX, int targetY, double weight)
                {
                    if (targetX < 0 || targetX >= width || targetY >= height)
                        return;

                    var target = targetY * width + targetX;

                    if ((sourceLab[target] - sourceLab[index]).LengthSquared <= EdgeDistance * EdgeDistance)
                        errors[target] += error * weight;
                }
            }
        }

        return image;
    }

    private static byte Nearest(Channels color, Channels[] palette, out double distance)
    {
        byte best = 0;
        distance = double.PositiveInfinity;

        for (byte index = 0; index < palette.Length; index++)
        {
            var candidate = (color - palette[index]).LengthSquared;

            if (candidate < distance)
            {
                best = index;
                distance = candidate;
            }
        }

        return best;
    }

    private static Channels LinearRgb(Color color) =>
        new(LinearChannel[color.R], LinearChannel[color.G], LinearChannel[color.B]);

    private static double ToLinear(int channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static Channels Oklab(Channels rgb)
    {
        var l = Math.Pow(0.4122214708 * rgb.X + 0.5363325363 * rgb.Y + 0.0514459929 * rgb.Z, 1.0 / 3);
        var m = Math.Pow(0.2119034982 * rgb.X + 0.6806995451 * rgb.Y + 0.1073969566 * rgb.Z, 1.0 / 3);
        var s = Math.Pow(0.0883024619 * rgb.X + 0.2817188376 * rgb.Y + 0.6299787005 * rgb.Z, 1.0 / 3);

        return new Channels(
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private readonly struct Channels(double x, double y, double z)
    {
        public readonly double X = x;
        public readonly double Y = y;
        public readonly double Z = z;
        public double LengthSquared => X * X + Y * Y + Z * Z;

        public Channels Clamp() => new(ClampChannel(X), ClampChannel(Y), ClampChannel(Z));

        private static double ClampChannel(double value) =>
            Math.Max(0, Math.Min(1, value));

        public static Channels operator +(Channels a, Channels b) =>
            new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Channels operator -(Channels a, Channels b) =>
            new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Channels operator *(Channels color, double weight) =>
            new(color.X * weight, color.Y * weight, color.Z * weight);
    }
}
