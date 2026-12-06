using System;
using System.Diagnostics;
using System.IO;
using A_BASIC_Language.IO;
using System.Windows.Forms;

namespace A_BASIC_Language;

internal static class Program
{
    private static readonly Stopwatch ApplicationClock = Stopwatch.StartNew();

    // Initialize the monotonic clock before Main, rather than at the first TIMER call.
    static Program() { }

    internal static double ElapsedMilliseconds => ApplicationClock.Elapsed.TotalMilliseconds;

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            var startup = StartupOptions.Parse(args);
            Application.Run(new MainWindow(startup));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ABL startup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }
}

internal sealed class StartupOptions
{
    internal FileInfo File { get; }
    internal bool Run { get; }

    private StartupOptions(FileInfo file, bool run)
    {
        File = file;
        Run = run;
    }

    internal static StartupOptions? Parse(string[] args)
    {
        if (args.Length == 0)
            return null;

        if (args.Length != 2 ||
            (!args[0].Equals("-run", StringComparison.OrdinalIgnoreCase) &&
             !args[0].Equals("-load", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Use ABL -run \"folder\\program.bas\" or ABL -load \"folder\\program.bas\". Supply exactly one option and a path; quote paths containing spaces.");

        var path = args[1];
        if (string.IsNullOrWhiteSpace(path) || !Path.GetExtension(path).Equals(".bas", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Supply a relative or absolute path to a .bas file, for example \"folder\\program.bas\".");

        // Resolve relative paths against the working directory before configuring program folders.
        var file = new FileInfo(Path.GetFullPath(path));
        if (!file.Exists)
            throw new FileNotFoundException($"BASIC program not found: {file.FullName}\nCheck the path or copy the .bas file to this location, then start ABL again.");

        Paths.GetProgramDataPath(file, create: false);
        return new StartupOptions(file, args[0].Equals("-run", StringComparison.OrdinalIgnoreCase));
    }
}
