#nullable enable
using System;
using System.Collections.Generic;

namespace AblPaint.Components;

public static class DrawingTools
{
    public static void Line(PicImage image, int x0, int y0, int x1, int y1, byte color)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;

        while (true)
        {
            image.SetPixel(x0, y0, color);

            if (x0 == x1 && y0 == y1)
                break;
            
            var twice = 2 * error;

            if (twice >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (twice <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }
    public static void Fill(PicImage image, int x, int y, byte color)
    {
        if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            return;

        var original = image.Pixels[y * image.Width + x];

        if (original == color)
            return;
        
        var queue = new Queue<int>();
        var start = y * image.Width + x;
        image.Pixels[start] = color;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            var px = p % image.Width;
            var py = p / image.Width;

            if (px > 0)
                Visit(image, p - 1, original, color, queue);

            if (px + 1 < image.Width)
                Visit(image, p + 1, original, color, queue);

            if (py > 0)
                Visit(image, p - image.Width, original, color, queue);

            if (py + 1 < image.Height)
                Visit(image, p + image.Width, original, color, queue);
        }
    }

    private static void Visit(PicImage image, int p, byte original, byte color, Queue<int> queue)
    {
        if (image.Pixels[p] == original)
        {
            image.Pixels[p] = color;
            queue.Enqueue(p);
        }
    }

    public static void Shape(PicImage image, PaintTool tool, int x0, int y0, int x1, int y1, byte color, bool filled)
    {
        if (tool == PaintTool.Line)
        {
            Line(image, x0, y0, x1, y1, color);
            return;
        }

        var left = Math.Min(x0, x1);
        var right = Math.Max(x0, x1);
        var top = Math.Min(y0, y1);
        var bottom = Math.Max(y0, y1);
        
        if (tool == PaintTool.Rectangle)
        {
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    if (filled || y == top || y == bottom || x == left || x == right) image.SetPixel(x, y, color);
                }
            }

            return;
        }

        if (left == right || top == bottom)
        {
            Line(image, left, top, right, bottom, color);
            return;
        }

        double cx = (left + right) / 2.0, cy = (top + bottom) / 2.0;
        double rx = (right - left) / 2.0, ry = (bottom - top) / 2.0;
        int previousX = right, previousY = (int)Math.Round(cy);

        if (filled)
        {
            for (var y = top; y <= bottom; y++)
            {
                var span = (int)Math.Round(rx * Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - cy) / ry, 2))));
                Line(image, (int)Math.Ceiling(cx - span), y, (int)Math.Floor(cx + span), y, color);
            }
        }
        else
        {
            var steps = (int)Math.Ceiling(2 * Math.PI * Math.Max(rx, ry) * 2);

            for (var i = 1; i <= steps; i++)
            {
                var angle = i * 2 * Math.PI / steps;
                int x = (int)Math.Round(cx + rx * Math.Cos(angle)), y = (int)Math.Round(cy + ry * Math.Sin(angle));
                Line(image, previousX, previousY, x, y, color); previousX = x; previousY = y;
            }
        }
    }
}
