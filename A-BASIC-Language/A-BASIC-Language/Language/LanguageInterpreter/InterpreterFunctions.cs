#nullable enable
using A_BASIC_Language.IO;
using System;
using System.IO;
using System.Reflection;

namespace A_BASIC_Language.Language.LanguageInterpreter;

public static class InterpreterFunctions
{
    public static void FailTerminalIsNull(IBasicTerminal? terminal)
    {
        if (terminal == null)
            throw new SystemException("Terminal not initialized.");
    }

    public static void Load(FileInfo basicFile, IBasicTerminal terminal)
    {
        var source = File.ReadAllText(basicFile.FullName);
        _ = Paths.GetProgramDataPath(basicFile);
        terminal.MainWindowLoadProgram(source);
        terminal.MainWindowSessionSetFolders(basicFile);
    }

    public static void Save(IBasicTerminal? terminal, string filename)
    {
        if (terminal == null)
            throw new SystemException("Terminal not initialized.");

        var fileInfo = Paths.GetUserProgramFile(filename);

        if (terminal.MainWindowSaveProgram(filename))
            terminal.MainWindowSessionSetFolders(fileInfo);
        else
            terminal.WriteLine("?SAVE failed");
    }
}
