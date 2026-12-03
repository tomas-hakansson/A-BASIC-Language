using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace A_BASIC_Language;

internal static class Program
{
    private static readonly Stopwatch ApplicationClock = Stopwatch.StartNew();

    // Initialize the monotonic clock before Main, rather than at the first TIMER call.
    static Program() { }

    internal static double ElapsedMilliseconds => ApplicationClock.Elapsed.TotalMilliseconds;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainWindow());
    }
}
