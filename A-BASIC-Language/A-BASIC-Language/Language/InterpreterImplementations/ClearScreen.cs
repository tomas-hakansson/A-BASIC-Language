using A_BASIC_Language.TerminalMatrix;

namespace A_BASIC_Language.Language.InterpreterImplementations;

public static class ClearScreen
{
    public static void Go(IBasicTerminal? terminal, int columns)
    {
        if (terminal == null)
            return;

        var resolution = columns switch
        {
            20 => Resolution.Pixels160X200Characters20X25,
            40 => Resolution.Pixels320X200Characters40X25,
            60 => Resolution.Pixels480X200Characters60X25,
            80 => Resolution.Pixels640X200Characters80X25,
            _ => terminal.ScreenResolution
        };

        if (terminal.ScreenResolution == resolution)
            terminal.ClearScreen();
        else
            terminal.SetScreenResolution(resolution);

        if (terminal is TerminalAdapter screen)
            screen.HomeCursor();

        terminal.SetTextRenderLimit(0);
    }
}
