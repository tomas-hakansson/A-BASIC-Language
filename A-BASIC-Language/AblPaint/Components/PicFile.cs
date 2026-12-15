#nullable enable
using System;
using System.IO;
using System.Linq;

namespace AblPaint.Components;

public static class PicFile
{
    public static PicImage Read(Stream stream)
    {
        var low = stream.ReadByte();
        var high = stream.ReadByte();
        var height = stream.ReadByte();
        var width = low | (high << 8);

        if (low < 0 || high < 0 || height < 1 || height > 200 || width < 1 || width > 640)
            throw new InvalidDataException("Invalid PIC header or image dimensions.");
        
        var image = new PicImage(width, height);
        
        for (var i = 0; i < image.Pixels.Length; i++)
        {
            var value = stream.ReadByte();

            if (value < 0 || value > 15)
                throw new InvalidDataException("The PIC file is incomplete or contains an invalid color index.");
            
            image.Pixels[i] = (byte)value;
        }
        
        if (stream.ReadByte() != -1)
            throw new InvalidDataException("The PIC file contains extra data.");
        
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
        var target = Path.GetFullPath(path);
        var directoryName = Path.GetDirectoryName(target);

        if (string.IsNullOrWhiteSpace(directoryName))
            throw new ArgumentException(@"Invalid file path.", nameof(path));

        var temporary = Path.Combine(directoryName, Guid.NewGuid() + ".tmp");
        
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                Write(stream, image);
                stream.Flush(true);
            }

            if (File.Exists(target))
                File.Replace(temporary, target, null);

            else File.Move(temporary, target);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
