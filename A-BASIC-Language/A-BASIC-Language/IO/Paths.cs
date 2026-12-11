using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using A_BASIC_Language.Gui;

namespace A_BASIC_Language.IO;

public static class Paths
{
    internal static DirectoryInfo? StartupProgramDirectory { get; set; }

    public static DirectoryInfo? GetProgramBasePath()
    {
        try
        {
            var assembly = Assembly.GetEntryAssembly();

            if (assembly == null)
                return null;

            var location = assembly.Location;
            var file = new FileInfo(location);
            return file.Directory;
        }
        catch
        {
            return null;
        }
    }

    public static DirectoryInfo GetUserProgramsRootPath()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programsRoot = Path.Combine(folder, "AblPrograms");

        if (!Directory.Exists(programsRoot))
            Directory.CreateDirectory(programsRoot);

        return new DirectoryInfo(programsRoot);
    }

    public static DirectoryInfo? GetUser101GamesPath()
    {
        DirectoryInfo? result;

        try
        {
            var path = Path.Combine(GetUserProgramsRootPath().FullName, "101Games");

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            result = new DirectoryInfo(path);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return null;
        }

        return result;
    }

    public static DirectoryInfo? GetUserProgramsPath()
    {
        if (StartupProgramDirectory != null)
            return StartupProgramDirectory;

        try
        {
            var path = Path.Combine(GetUserProgramsRootPath().FullName, "UserPrograms");

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            return new DirectoryInfo(path);
        }
        catch
        {
            return null;
        }
    }

    internal static FileInfo GetUserProgramFile(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            fileName.EndsWith(".", StringComparison.Ordinal) ||
            fileName.EndsWith(" ", StringComparison.Ordinal))
            throw new ArgumentException("Expected a file name in the User Programs folder.");

        if (!fileName.EndsWith(".bas", StringComparison.OrdinalIgnoreCase))
            fileName += ".bas";

        if (string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(fileName)))
            throw new ArgumentException("Expected a file name in the User Programs folder.");

        var directory = GetUserProgramsPath() ?? throw new InvalidOperationException("Could not open the User Programs folder.");
        return new FileInfo(Path.Combine(directory.FullName, fileName));
    }

    public static DirectoryInfo GetProgramDataPath(FileInfo programFile, bool create = true)
    {
        var directory = programFile.Directory ?? GetUserProgramsPath();
        var name = Path.GetFileNameWithoutExtension(programFile.Name);
        var path = Path.Combine(directory!.FullName, name);

        if (!create || (StartupProgramDirectory != null && !IsManagedProgramDirectory(directory.FullName)))
        {
            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException($"Program data folder not found: {path}\nCreate the folder \"{path}\" beside \"{programFile.FullName}\", copy any required data files into it, then try again.");
            return new DirectoryInfo(path);
        }

        // CreateDirectory also succeeds when the directory already exists.
        return Directory.CreateDirectory(path);
    }

    private static bool IsManagedProgramDirectory(string directory)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AblPrograms");
        return directory.Equals(Path.Combine(root, "UserPrograms"), StringComparison.OrdinalIgnoreCase) ||
               directory.Equals(Path.Combine(root, "101Games"), StringComparison.OrdinalIgnoreCase);
    }

    public static DirectoryInfo? GetGamesSourceDirectory()
    {
        var dir = GetProgramBasePath();

        if (dir == null)
            return null;

        try
        {
            return new DirectoryInfo(Path.Combine(dir.FullName, @"Games"));
        }
        catch
        {
            return null;
        }
    }

    public static void OpenAblProgramDirectory(IMsgBox msgBox)
    {
        try
        {
            Process.Start("explorer.exe", GetProgramBasePath()!.FullName);
        }
        catch
        {
            msgBox.Fail("Failed to open the source folder.");
        }
    }

    public static bool FilenameWithoutPathIsCorrect(string filename) =>
        !string.IsNullOrWhiteSpace(filename) && filename.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !filename.EndsWith(".", StringComparison.Ordinal) && !filename.EndsWith(" ", StringComparison.Ordinal);
}
