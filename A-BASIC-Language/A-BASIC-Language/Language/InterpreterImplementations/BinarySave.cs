using A_BASIC_Language.IO;
using System;
using System.IO;

namespace A_BASIC_Language.Language.InterpreterImplementations;

public static class BinarySave
{
    public static void Do(string fileName, int start, int end, Func<FileInfo?>? getProgramFile, RuntimeState state)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || fileName.EndsWith(".", StringComparison.Ordinal) || fileName.EndsWith(" ", StringComparison.Ordinal))
            throw new InvalidOperationException("BSAVE requires a valid file name.");

        var programFile = getProgramFile?.Invoke() ?? throw new InvalidOperationException("Save or load a program before using BSAVE.");

        try
        {
            var directory = Paths.GetProgramDataPath(programFile);
            var bytes = new byte[end - start + 3];
            bytes[0] = (byte)start;
            bytes[1] = (byte)(start >> 8);
            Array.Copy(state.Memory, start, bytes, 2, end - start + 1);
            File.WriteAllBytes(Path.Combine(directory.FullName, fileName + ".bin"), bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new InvalidOperationException("BSAVE failed: " + ex.Message, ex);
        }
    }
}
