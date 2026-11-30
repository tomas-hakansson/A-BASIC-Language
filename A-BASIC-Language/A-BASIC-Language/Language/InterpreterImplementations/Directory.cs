using System;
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
}
