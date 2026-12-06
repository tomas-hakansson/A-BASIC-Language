using System;
using System.IO;
using A_BASIC_Language.IO;

namespace A_BASIC_Language.Language.InterpreterImplementations;

public static class Directory
{
    public static void Do(IBasicTerminal? terminal)
    {
        if (terminal == null)
            return;

        terminal.WriteLine("");
        var dir = Paths.GetUserProgramsPath();

        if (dir == null)
        {
            terminal.WriteLine("?Failed to get file list");
            return;
        }

        var files = dir.GetFiles();
        var count = 0;

        foreach (var file in files)
        {
            if (!file.Extension.Equals(".bas", StringComparison.OrdinalIgnoreCase))
                continue;

            count++;
            var dataFilesCount = 0;
            var size = file.Length.ToString("n0");

            try
            {
                var dataPath = Paths.GetProgramDataPath(file);
                dataFilesCount = dataPath?.GetFiles().Length ?? 0;
            }
            catch
            {
                // ignored
            }

            var name = file.Name.Substring(0, file.Name.Length - 4);
            terminal.WriteLine(dataFilesCount <= 0 ? $@"""{name}"" {size} bytes" : $@"""{name}"" {size} bytes ({dataFilesCount} data files)");
        }

        terminal.WriteLine("");
        terminal.WriteLine($@"{count} program files found");
    }

    public static void Do(IBasicTerminal? terminal, string programName)
    {
        if (terminal == null)
            return;

        var originalName = programName;

        if (originalName.EndsWith(".bas", StringComparison.CurrentCultureIgnoreCase))
            originalName = originalName.Substring(0, originalName.Length - 4);

        if (programName.IndexOf('.') < 0)
            programName = $"{programName}.bas";

        var programPath = new FileInfo(Path.Combine((Paths.StartupProgramDirectory ?? Paths.GetUserProgramsRootPath()).FullName, programName));
        var dataPath = Paths.GetProgramDataPath(programPath);
        terminal.WriteLine("");
        terminal.WriteLine($@"Files used by ""{originalName}"":");
        terminal.WriteLine("");
        var count = 0;

        foreach (var fileInfo in dataPath.GetFiles())
        {
            count++;
            terminal.WriteLine($@"""{fileInfo.Name}"" ({fileInfo.Length} bytes)");
        }

        terminal.WriteLine("");
        terminal.WriteLine($@"{count} files found");
    }
}
