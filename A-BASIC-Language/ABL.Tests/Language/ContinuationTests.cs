using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using A_BASIC_Language.Language.LanguageInterpreter;
using A_BASIC_Language.TerminalMatrix;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace A_BASIC_Language.Language;

[TestClass]
public class ContinuationTests
{
    public sealed class PropertyObject : ABLExpansion.IExpansionInterface
    {
        public double Number { get; set; }
        public int Count { get; set; }
        public string Text { get; set; } = "";
        public bool Unsupported { get; set; }
        public int ReadOnly => 42;
        public string PrivateSetter { get; private set; } = "value";
        public int Failing => throw new InvalidOperationException("getter failed");
        public int Execute(string input) => input.Length;
        public ABLExpansion.IExpansionInterface GetObject(string input) => input switch
        {
            "self" => this,
            "null" => null!,
            "throw" => throw new InvalidOperationException("factory failed"),
            _ => new PropertyObject { Text = input, Count = input.Length }
        };
    }

    private static PropertyObject AttachPropertyObject(Host host)
    {
        var instance = new PropertyObject();
        var objects = (System.Collections.IDictionary)typeof(RuntimeState)
            .GetProperty("ObjectVariables", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(host.Session.GetRuntimeState())!;
        objects["A@"] = instance;
        return instance;
    }

    [TestMethod]
    public void GetObjectFromObjectReturnsUsableObjectsAndSupportsSelfAndReplacement()
    {
        var host = new Host("");
        var original = AttachPropertyObject(host);
        host.Execute("PARAM$=\"Hej\":GETOBJECT a@,PARAM$+\"!\",b@:TEXT$=B@.Text$:N=EXECUTE(B@,\"abc\"):B@.Count%=9");
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
        Assert.AreEqual("Hej!", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["TEXT$"]).Value);
        Assert.AreEqual(3.0, host.Number("N"));
        Assert.AreEqual(0, original.Count);
        host.Execute("GETOBJECT A@,\"self\",B@:B@.Count%=7");
        Assert.AreEqual(7, original.Count);
        host.Execute("GETOBJECT A@,\"replacement\",A@:TEXT$=A@.Text$");
        Assert.AreEqual("replacement", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["TEXT$"]).Value);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
    }

    [TestMethod]
    public void GetObjectFromObjectWorksInProgramsAndIfBranches()
    {
        var host = new Host("10 STOP\n20 IF 1 THEN GETOBJECT A@,\"child\",B@ ELSE GETOBJECT A@,\"unused\",B@\n30 N=B@.Count%\n40 END");
        host.Execute("RUN");
        AttachPropertyObject(host);
        host.Execute("CONT");
        Assert.AreEqual(5.0, host.Number("N"));
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
    }

    [TestMethod]
    public void GetObjectFromObjectReportsErrorsAndPreservesTarget()
    {
        foreach (var (statement, message) in new[]
        {
            ("GETOBJECT A@,\"null\",A@", "returned null"),
            ("GETOBJECT A@,\"throw\",A@", "factory failed"),
            ("GETOBJECT A@,42,A@", "requires a string"),
            ("GETOBJECT MISSING@,\"x\",A@", "Use GETOBJECT first")
        })
        {
            var host = new Host("");
            var original = AttachPropertyObject(host);
            original.Count = 17;
            host.Execute(statement);
            StringAssert.Contains(host.Terminal.Output.ToString(), message);
            host.Execute("N=A@.Count%");
            Assert.AreEqual(17.0, host.Number("N"));
        }
    }

    [TestMethod]
    public void GetObjectClassCreationAndFactoryCallsWorkTogether()
    {
        foreach (var numbered in new[] { false, true })
        {
            var statements = new[]
            {
                "USING \"ABL.Tests\"", "GETOBJECT \"PropertyObject\",A@",
                "GETOBJECT A@,\"child\",B@", "N=B@.Count%"
            };
            var host = new Host(numbered
                ? string.Join("\n", statements.Select((statement, index) => $"{(index + 1) * 10} {statement}"))
                : "");
            host.Execute(numbered ? "RUN" : string.Join(":", statements));
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
            Assert.AreEqual(5.0, host.Number("N"));
        }
    }

    [TestMethod]
    public void GetObjectValidatesBothForms()
    {
        foreach (var statement in new[] { "GETOBJECT \"Example\",A@", "GETOBJECT A@,\"x\",B@" })
            Assert.IsTrue(new Parsing.BasicParser(statement, true).Result.Success, statement);
        foreach (var statement in new[]
        {
            "GETOBJECT A,\"x\",B@", "GETOBJECT A@,\"x\",B", "GETOBJECT A@,\"x\"",
            "GETOBJECT A@,,B@", "GETOBJECT A@,\"x\",B@,C@", "GETOBJECT \"Example\",A@,B@"
        })
            Assert.IsFalse(new Parsing.BasicParser(statement, true).Result.Success, statement);
    }

    [TestMethod]
    public void ObjectPropertiesWorkInExpressionsAndAssignmentTargets()
    {
        var host = new Host("");
        var instance = AttachPropertyObject(host);
        host.Execute("a@.Text$=\"Hej\":B$=a@.Text$:a@.Number=1.5:a@.Count%=3:N=a@.Number+a@.Count%:DIM X(5):X(a@.Count%)=N");
        Assert.AreEqual("Hej", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["B$"]).Value);
        Assert.AreEqual(4.5, host.Number("N"));
        Assert.AreEqual(4.5, (double)host.Session.GetRuntimeState().Arrays["X"].Get(new List<int> { 3 }).GetValueAsType<ValueTypes.FloatValue>());
        Assert.AreEqual("Hej", instance.Text);
        Assert.AreEqual(3, instance.Count);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
    }

    [TestMethod]
    public void ObjectPropertiesSupportReadInputAndForNext()
    {
        var host = new Host("10 STOP\n20 DATA \"Hej\",2\n30 READ A@.Text$,A@.Count%\n40 FOR A@.Number=1 TO 3\n50 TOTAL=TOTAL+A@.Number\n60 NEXT A@.Number\n70 END");
        host.Execute("RUN");
        var instance = AttachPropertyObject(host);
        host.Execute("CONT");
        Assert.AreEqual("Hej", instance.Text);
        Assert.AreEqual(2, instance.Count);
        Assert.AreEqual(6.0, host.Number("TOTAL"));
        host.Terminal.Inputs.Enqueue("world");
        host.Execute("INPUT A@.Text$");
        Assert.AreEqual("world", instance.Text);
    }

    [TestMethod]
    public void ObjectPropertiesRejectInvalidTypesAndAccessors()
    {
        foreach (var statement in new[] { "X=A@.Count", "X=A@.Unsupported", "A@.ReadOnly%=1", "A@.PrivateSetter$=\"x\"", "X=A@.Missing", "X=A@.Failing%", "A@.Count%=\"text\"" })
        {
            var host = new Host("");
            AttachPropertyObject(host);
            host.Execute(statement);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?Error", statement);
        }
        var missing = new Host("");
        missing.Execute("X=A@.Number");
        StringAssert.Contains(missing.Terminal.Output.ToString(), "Use GETOBJECT first");
        Assert.IsFalse(new Parsing.BasicParser("A@.Text$(1)=\"x\"", true).Result.Success);
    }

    [TestMethod]
    public void TextFilesRequireSavedProgramAndValidateSyntax()
    {
        var host = new Host("");
        host.Execute("OPEN \"notes.txt\" FOR WRITE AS TEXTFILE");
        StringAssert.Contains(host.Terminal.Output.ToString(), "Save your BASIC program before using OPEN");
        StringAssert.Contains(host.Terminal.Output.ToString(), "data folder");
        foreach (var statement in new[] { "OPEN \"x\" FOR BAD AS F", "OPEN \"x\" FOR READ F", "READLINE F,A", "READRECORD F,1,A", "PRINT EOF(1)", "CLOSE F$" })
            Assert.IsFalse(new Parsing.BasicParser(statement, true).Result.Success, statement);
    }

    [TestMethod]
    public void SequentialTextFilesPreserveLinesAndWorkAcrossDirectCommands()
    {
        WithTextFiles(host =>
        {
            host.Execute("TEXTFILE=42:OPEN \"notes.txt\" FOR WRITE AS TEXTFILE");
            host.Execute("WRITELINE textfile,\"Åäö, spaces preserved  \":WRITELINE TEXTFILE,\"\":CLOSE TEXTFILE");
            host.Execute("OPEN \"notes.txt\" FOR APPEND AS TEXTFILE:WRITELINE TEXTFILE,\"last\":CLOSE TEXTFILE");
            host.Execute("OPEN \"notes.txt\" FOR READ AS TEXTFILE:READLINE TEXTFILE,A$(1):READLINE TEXTFILE,B$:READLINE TEXTFILE,C$:DONE=EOF(TEXTFILE):CLOSE TEXTFILE");
            Assert.AreEqual("Åäö, spaces preserved  ", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Arrays["A$"].Get(new List<int> { 1 })).Value);
            Assert.AreEqual("", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["B$"]).Value);
            Assert.AreEqual("last", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["C$"]).Value);
            Assert.AreEqual(-1, host.Number("DONE"));
            Assert.AreEqual(42, host.Number("TEXTFILE"));
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
        });
    }

    [TestMethod]
    public void RandomTextRecordsReplaceVariableLengthLinesAndRejectGaps()
    {
        WithTextFiles(host =>
        {
            host.Execute("OPEN \"register.txt\" FOR RANDOM AS REGISTER:WRITERECORD REGISTER,1,\"Åsa\":WRITERECORD REGISTER,2,\"\":WRITERECORD REGISTER,1,\"A longer replacement\"");
            host.Execute("N=1:READRECORD REGISTER,N,A$(2):COUNT=RECORDCOUNT(REGISTER):CLOSE REGISTER");
            Assert.AreEqual(2, host.Number("COUNT"));
            Assert.AreEqual("A longer replacement", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Arrays["A$"].Get(new List<int> { 2 })).Value);
            host.Execute("OPEN \"register.txt\" FOR RANDOM AS REGISTER:READRECORD REGISTER,2,B$:CLOSE REGISTER");
            Assert.AreEqual("", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["B$"]).Value);
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
            host.Execute("OPEN \"register.txt\" FOR RANDOM AS REGISTER:WRITERECORD REGISTER,4,\"gap\"");
            StringAssert.Contains(host.Terminal.Output.ToString(), "existing record or the next record");
            Assert.AreEqual(2, File.ReadAllLines(Path.Combine(host.Session.DataDirectory!.FullName, "register.txt")).Length);
            host.Execute("OPEN \"register.txt\" FOR RANDOM AS REGISTER:READRECORD REGISTER,1.5,B$");
            StringAssert.Contains(host.Terminal.Output.ToString(), "positive whole number");
        });
    }

    [TestMethod]
    public void OpenFilesSurviveStopAndCloseAtEndResetAndErrors()
    {
        WithTextFiles(host =>
        {
            host.Source = "10 OPEN \"notes.txt\" FOR WRITE AS F\n20 WRITELINE F,\"one\":STOP\n30 WRITELINE F,\"two\"\n40 END";
            host.Execute("RUN");
            Assert.IsTrue(host.Session.CanContinue);
            host.Execute("CONT");
            Assert.IsFalse(host.Session.CanContinue);
            Assert.AreEqual(2, File.ReadAllLines(Path.Combine(host.Session.DataDirectory!.FullName, "notes.txt")).Length);
            host.Execute("OPEN \"notes.txt\" FOR READ AS F:READLINE F,A$:CLOSE F");
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
            host.Execute("OPEN \"notes.txt\" FOR READ AS F:WRITELINE F,\"wrong mode\"");
            StringAssert.Contains(host.Terminal.Output.ToString(), "opened FOR READ");
            host.Execute("OPEN \"notes.txt\" FOR READ AS F");
            var path = Path.Combine(host.Session.DataDirectory!.FullName, "notes.txt");
            host.Execute("NEW");
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            Assert.IsNull(host.Session.ProgramFile);
        });
    }

    [TestMethod]
    public void TextFilesReportInvalidOperationsAndReleaseFilesAfterErrors()
    {
        WithTextFiles(host =>
        {
            host.Execute("OPEN \"notes.txt\" FOR WRITE AS F:WRITELINE F,\"one\":CLOSE F");
            host.Session.GetRuntimeState().Variables["BREAK$"] = new ValueTypes.StringValue("\n");
            foreach (var pair in new[]
            {
                ("OPEN \"../escape.txt\" FOR WRITE AS F", "without a directory path"),
                ("OPEN \"missing.txt\" FOR READ AS F", "Text file operation failed"),
                ("CLOSE MISSING", "is not open"),
                ("OPEN \"notes.txt\" FOR READ AS F:OPEN \"other.txt\" FOR WRITE AS F", "already open"),
                ("OPEN \"notes.txt\" FOR READ AS F:OPEN \"notes.txt\" FOR WRITE AS OTHER", "another alias"),
                ("OPEN \"notes.txt\" FOR READ AS F:READLINE F,A$:READLINE F,A$", "End of file"),
                ("OPEN \"notes.txt\" FOR RANDOM AS F:READRECORD F,2,A$", "does not exist"),
                ("OPEN \"notes.txt\" FOR WRITE AS F:WRITELINE F,42", "require a string"),
                ("OPEN \"notes.txt\" FOR WRITE AS F:WRITELINE F,BREAK$", "cannot contain line breaks")
            })
            {
                host.Terminal.Output.Clear();
                host.Execute(pair.Item1);
                StringAssert.Contains(host.Terminal.Output.ToString(), pair.Item2);
                using (new FileStream(Path.Combine(host.Session.DataDirectory!.FullName, "notes.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            }
            host.Execute("OPEN \"notes.txt\" FOR READ AS F");
            var path = Path.Combine(host.Session.DataDirectory!.FullName, "notes.txt");
            host.Execute("RESET SOFT");
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            Assert.IsNull(host.Session.ProgramFile);
        });
    }

    [TestMethod]
    public void TextReadPositionSurvivesUserBreakAndIfBranchesWork()
    {
        WithTextFiles(host =>
        {
            host.Execute("OPEN \"notes.txt\" FOR WRITE AS F:WRITELINE F,\"one\":WRITELINE F,\"two\":CLOSE F");
            host.Source = "10 OPEN \"notes.txt\" FOR READ AS F\n20 READLINE F,A$\n30 INPUT X$\n40 IF NOT EOF(F) THEN READLINE F,B$\n50 END";
            host.Terminal.OnInput = () => host.Session.Break();
            host.Execute("RUN");
            Assert.IsTrue(host.Session.CanContinue);
            host.Terminal.Inputs.Enqueue("resume");
            host.Execute("CONT");
            Assert.AreEqual("two", ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["B$"]).Value);
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"), host.Terminal.Output.ToString());
        });
    }

    private static void WithTextFiles(Action<Host> test)
    {
        var root = Path.Combine(Path.GetTempPath(), "ABL text " + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        var program = new FileInfo(Path.Combine(root, "demo.bas"));
        File.WriteAllText(program.FullName, "10 END");
        var host = new Host("");
        try
        {
            Assert.IsTrue(host.Session.SetFolders(program));
            test(host);
        }
        finally
        {
            host.Session.GetRuntimeState().Clear();
            System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void StartupRunExecutesProgramAndStartupLoadOnlyListsIt()
    {
        var root = Path.Combine(Path.GetTempPath(), "ABL launch " + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(Path.Combine(root, "demo"));
        var file = Path.Combine(root, "demo.bas");
        File.WriteAllText(file, "10 STARTED=42\r\n20 END");
        var previous = IO.Paths.StartupProgramDirectory;
        var previousDirectory = Environment.CurrentDirectory;
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        try
        {
            Environment.CurrentDirectory = root;
            foreach (var option in new[] { "-load", "-run" })
            {
                using var window = new MainWindow(StartupOptions.Parse(new[] { option, @".\demo.bas" }));
                var terminal = (TerminalMatrixControl)typeof(MainWindow).GetField("terminalMatrixControl1", flags)!.GetValue(window)!;
                terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
                typeof(MainWindow).GetMethod("MainWindow_Shown", flags)!.Invoke(window, new object[] { window, EventArgs.Empty });
                var session = (BasicSession)typeof(MainWindow).GetField("_session", flags)!.GetValue(window)!;
                StringAssert.Contains(terminal.GetProgramAsString(), "STARTED=42");
                if (option == "-load")
                    StringAssert.Contains(ScreenText(terminal), "STARTED=42");
                Assert.AreEqual(option == "-run", session.GetRuntimeState().Variables.ContainsKey("STARTED"));
                Assert.AreEqual(file, session.ProgramFile!.FullName);
                Assert.AreEqual(Path.Combine(root, "demo"), session.DataDirectory!.FullName);
            }
        }
        finally
        {
            Environment.CurrentDirectory = previousDirectory;
            IO.Paths.StartupProgramDirectory = previous;
            System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void StartupOptionsRequireBasFileAndExistingDataFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "ABL startup " + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        var file = Path.Combine(root, "Example.BAS");
        try
        {
            Assert.IsNull(StartupOptions.Parse(Array.Empty<string>()));
            foreach (var args in new[] { new[] { "-run" }, new[] { "-other", file }, new[] { "-load", " " }, new[] { "-run", file, "extra" }, new[] { "-load", Path.Combine(root, "example.txt") } })
                Assert.ThrowsExactly<ArgumentException>(() => StartupOptions.Parse(args));

            Assert.ThrowsExactly<FileNotFoundException>(() => StartupOptions.Parse(new[] { "-run", file }));
            File.WriteAllText(file, "10 END");
            var error = Assert.ThrowsExactly<DirectoryNotFoundException>(() => StartupOptions.Parse(new[] { "-load", file }));
            var dataPath = Path.Combine(root, "Example");
            StringAssert.Contains(error.Message, dataPath);
            StringAssert.Contains(error.Message, "Create the folder");
            Assert.IsFalse(System.IO.Directory.Exists(dataPath));

            System.IO.Directory.CreateDirectory(dataPath);
            foreach (var option in new[] { "-run", "-RUN", "-load", "-LoAd" })
            {
                var startup = StartupOptions.Parse(new[] { option, file })!;
                Assert.AreEqual(file, startup.File.FullName);
                Assert.AreEqual(option.Equals("-run", StringComparison.OrdinalIgnoreCase), startup.Run);
            }
        }
        finally
        {
            System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void StartupOptionsResolveRelativePathsAgainstWorkingDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "ABL relative " + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, "My programs");
        System.IO.Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "example.bas");
        File.WriteAllText(file, "10 END");
        var previousDirectory = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = root;
            foreach (var option in new[] { "-run", "-load" })
            {
                Assert.ThrowsExactly<FileNotFoundException>(() => StartupOptions.Parse(new[] { option, @"My programs\missing.bas" }));
                Assert.ThrowsExactly<DirectoryNotFoundException>(() => StartupOptions.Parse(new[] { option, @"My programs\example.bas" }));
            }
            Assert.IsFalse(System.IO.Directory.Exists(Path.Combine(folder, "example")));
            System.IO.Directory.CreateDirectory(Path.Combine(folder, "example"));
            foreach (var option in new[] { "-run", "-load" })
                foreach (var path in new[] { @"My programs\example.bas", @".\My programs\example.bas", @"My programs\..\My programs\example.bas", file })
                    Assert.AreEqual(file, StartupOptions.Parse(new[] { option, path })!.File.FullName);

            Environment.CurrentDirectory = folder;
            Assert.AreEqual(file, StartupOptions.Parse(new[] { "-load", "example.bas" })!.File.FullName);
            Assert.AreEqual(file, StartupOptions.Parse(new[] { "-run", @"..\My programs\example.bas" })!.File.FullName);
        }
        finally
        {
            Environment.CurrentDirectory = previousDirectory;
            System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void ExternalStartupUsesProgramDirectoryAndNeverCreatesDataFolders()
    {
        var root = Path.Combine(Path.GetTempPath(), "ABL external " + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        var previous = IO.Paths.StartupProgramDirectory;
        try
        {
            IO.Paths.StartupProgramDirectory = new DirectoryInfo(root);
            var file = IO.Paths.GetUserProgramFile("example");
            Assert.AreEqual(Path.Combine(root, "example.bas"), file.FullName);
            Assert.ThrowsExactly<DirectoryNotFoundException>(() => IO.Paths.GetProgramDataPath(file));
            Assert.IsFalse(System.IO.Directory.Exists(Path.Combine(root, "example")));
            System.IO.Directory.CreateDirectory(Path.Combine(root, "example"));
            var session = new BasicSession();
            Assert.IsTrue(session.SetFolders(file));
            Assert.AreEqual(file.FullName, session.ProgramFile!.FullName);
            Assert.AreEqual(Path.Combine(root, "example"), session.DataDirectory!.FullName);
            System.IO.Directory.Delete(session.DataDirectory.FullName);
            Assert.IsFalse(session.SetFolders(file));
            Assert.IsFalse(System.IO.Directory.Exists(session.DataDirectory.FullName));
        }
        finally
        {
            IO.Paths.StartupProgramDirectory = previous;
            System.IO.Directory.Delete(root, true);
        }
    }

    private sealed class PaintableTerminal : TerminalMatrixControl
    {
        public Bitmap CaptureFrame()
        {
            var result = new Bitmap(Width, Height);
            using var graphics = Graphics.FromImage(result);
            OnPaint(new PaintEventArgs(graphics, ClientRectangle));
            return result;
        }
    }

    [TestMethod]
    public void FastFreezesTextGraphicsSpritesAndBorderThroughResizeAndResolutionChange()
    {
        using var terminal = new PaintableTerminal();
        terminal.BorderWidth = 8;
        terminal.BorderHeight = 8;
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        terminal.Width = 400;
        terminal.Height = 300;
        terminal.SetCursorVisible(false);
        terminal.SetGraphics(true, false);
        terminal.PlotPixel(100, 50, 3);
        terminal.CreateBlockSprite(1, 5, 5, 'A', 2);
        terminal.SetAutomaticScreenUpdates(false);
        using var original = terminal.CaptureFrame();
        terminal.SetAutomaticScreenUpdates(false);
        terminal.PlotPixel(100, 50, 7);
        terminal.WriteLine("HIDDEN TEXT");
        terminal.MoveBlockSprite(1, 10, 10, null);
        terminal.SetBorderColor(4);
        terminal.ResizePreservingContents(Resolution.Pixels640X200Characters80X25);
        using var changed = terminal.CaptureFrame();
        for (var y = 0; y < original.Height; y++)
            for (var x = 0; x < original.Width; x++)
                Assert.AreEqual(original.GetPixel(x, y), changed.GetPixel(x, y));
        terminal.Width = 800;
        terminal.Height = 600;
        using var resized = terminal.CaptureFrame();
        Assert.AreEqual(original.GetPixel(0, 0), resized.GetPixel(0, 0));
        Assert.IsFalse(terminal.AutomaticScreenUpdates);
        Assert.AreEqual(new Point(100, 50), terminal.GraphicsCursor);
        Assert.AreEqual(Color.FromArgb(0, 0, 170).ToArgb(), terminal.GraphicsPixels[100, 50]);
        terminal.SetAutomaticScreenUpdates(true);
        Assert.IsTrue(terminal.AutomaticScreenUpdates);
        using var visible = terminal.CaptureFrame();
        Assert.AreNotEqual(resized.GetPixel(0, 0), visible.GetPixel(0, 0));
    }

    [TestMethod]
    public void FastAndSlowAreProgramOnlyAndExitAlwaysRestoresUpdates()
    {
        foreach (var command in new[] { "FAST", "SLOW", "IF 1 THEN FAST", "PRINT 1:SLOW" })
        {
            var direct = new Host("");
            direct.Execute(command);
            StringAssert.Contains(direct.Terminal.Output.ToString(), "only allowed in numbered program lines");
            Assert.IsTrue(direct.Terminal.AutomaticScreenUpdates);
        }
        foreach (var ending in new[] { "", "20 END", "20 STOP", "20 X=1/0", "20 RESET", "20 RESET HARD" })
        {
            var host = new Host("10 FAST\n" + ending);
            host.Execute("RUN");
            Assert.IsTrue(host.Terminal.AutomaticScreenUpdates, ending);
        }
        var observed = new List<bool>();
        var running = new Host("10 FAST\n20 GETKEY A$\n30 SLOW\n40 GETKEY B$");
        running.Terminal.OnReadKey = () =>
        {
            observed.Add(running.Terminal.AutomaticScreenUpdates);
            running.Terminal.Keys.Enqueue("A");
        };
        running.Execute("RUN");
        CollectionAssert.AreEqual(new[] { false, true }, observed);
        Assert.IsTrue(running.Terminal.AutomaticScreenUpdates);
        var interrupted = new Host("10 FAST\n20 GETKEY A$");
        interrupted.Terminal.OnReadKey = () => interrupted.Session.Break();
        interrupted.Execute("RUN");
        Assert.IsTrue(interrupted.Terminal.AutomaticScreenUpdates);
        var continuation = new Host("10 FAST\n20 STOP\n30 GETKEY A$");
        continuation.Execute("RUN");
        Assert.IsTrue(continuation.Terminal.AutomaticScreenUpdates);
        continuation.Terminal.OnReadKey = () =>
        {
            Assert.IsTrue(continuation.Terminal.AutomaticScreenUpdates);
            continuation.Terminal.Keys.Enqueue("A");
        };
        continuation.Execute("CONT");
        foreach (var command in new[] { "FAST 1", "SLOW 0" })
        {
            var invalid = new Host("10 " + command);
            invalid.Execute("RUN");
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "Syntax error");
            Assert.IsTrue(invalid.Terminal.AutomaticScreenUpdates);
        }
    }

    [TestMethod]
    public void InputTemporarilyEnablesUpdatesAndRestoresPreviousModeIncludingRetries()
    {
        foreach (var fast in new[] { false, true })
        {
            var host = new Host("10 " + (fast ? "FAST" : "SLOW") +
                "\n20 INPUT \"VALUE\";A,B$\n30 GETKEY K$\n40 SLOW");
            host.Terminal.Inputs.Enqueue("invalid");
            host.Terminal.Inputs.Enqueue("7");
            host.Terminal.Inputs.Enqueue("hello");
            host.Terminal.OnReadKey = () =>
            {
                Assert.AreEqual(!fast, host.Terminal.AutomaticScreenUpdates);
                host.Terminal.Keys.Enqueue("A");
            };
            host.Execute("RUN");
            Assert.AreEqual(7d, host.Number("A"));
            CollectionAssert.AreEqual(new[] { true, true, true }, host.Terminal.InputUpdateModes);
            Assert.IsTrue(host.Terminal.AutomaticScreenUpdates);
        }
    }

    [TestMethod]
    public void InterruptedInputLeavesUpdatesEnabledAndContinuationUsesSlow()
    {
        var host = new Host("10 FAST\n20 INPUT A$\n30 GETKEY K$");
        host.Terminal.OnInput = () =>
        {
            Assert.IsTrue(host.Terminal.AutomaticScreenUpdates);
            host.Session.Break();
        };
        host.Execute("RUN");
        Assert.IsTrue(host.Terminal.AutomaticScreenUpdates);
        host.Terminal.OnInput = null;
        host.Terminal.Inputs.Enqueue("hello");
        host.Terminal.OnReadKey = () =>
        {
            Assert.IsTrue(host.Terminal.AutomaticScreenUpdates);
            host.Terminal.Keys.Enqueue("A");
        };
        host.Execute("CONT");
        CollectionAssert.AreEqual(new[] { true, true }, host.Terminal.InputUpdateModes);
        Assert.IsTrue(host.Terminal.AutomaticScreenUpdates);
    }

    [TestMethod]
    public void DateDiffReturnsSignedDoubleAndUsesCalendarYearsAndMonths()
    {
        foreach (var (first, second, interval, expected) in new[]
        {
            ("2025-12-31 23:59:59", "2026-01-01", "YEAR", 1d),
            ("2025-12-31 23:59:59", "2026-01-01", "month", 1d),
            ("2024-01-31", "2025-02-01", "MONTH", 13d),
            ("2026-01-01", "2026-01-02 12:00:00", "DaY", 1.5d),
            ("2026-01-01", "2026-01-01 01:30:00", "HOUR", 1.5d),
            ("12:00:00", "12:01:30", "MINUTE", 1.5d),
            ("12:00:00", "12:01:30", "SECOND", 90d),
            ("2024-02-28", "2024-03-01", "DAY", 2d),
            ("2026-01-01", "2026-12-31", "YEAR", 0d),
            ("0001-01-01", "9999-12-31 23:59:59", "SECOND", 315537897599d)
        })
        {
            foreach (var reverse in new[] { false, true })
            {
                var expression = "datediff(\"" + (reverse ? second : first) + "\",\""
                    + (reverse ? first : second) + "\",\"" + interval + "\")";
                var host = new Host("10 RESULT=" + expression);
                foreach (var command in new[] { "RESULT=" + expression, "RUN" })
                {
                    host.Execute(command);
                    Assert.AreEqual(reverse ? -expected : expected, host.Number("RESULT"), expression);
                    Assert.IsInstanceOfType<ValueTypes.FloatValue>(host.Session.GetRuntimeState().Variables["RESULT"]);
                }
            }
        }
        var equal = new Host("");
        equal.Execute("A$=DATE$():RESULT=DATEDIFF(A$,A$,\"DAY\")");
        Assert.AreEqual(0d, equal.Number("RESULT"));
    }

    [TestMethod]
    public void DateDiffRejectsInvalidArguments()
    {
        foreach (var arguments in new[]
        {
            "", "\"2026-01-01\"", "\"2026-01-01\",\"2026-01-02\"",
            "\"2026-01-01\",\"2026-01-02\",\"DAY\",1",
            "1,\"2026-01-02\",\"DAY\"", "\"2026-01-01\",1,\"DAY\"",
            "\"2026-01-01\",\"2026-01-02\",1",
            "\"2026-02-30\",\"2026-01-02\",\"DAY\"",
            "\"2026-01-01\",\"24:00:00\",\"DAY\"",
            "\"2026-01-01\",\"2026-01-02\",\"WEEK\""
        })
        {
            var host = new Host("");
            host.Execute("RESULT=DATEDIFF(" + arguments + ")");
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", arguments);
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"), arguments);
        }
    }

    [TestMethod]
    public void DateAddSupportsCalendarIntervalsAndDateAndTimeInputs()
    {
        foreach (var (date, interval, amount, expected) in new[]
        {
            ("2024-02-29 12:34:56", "year", "1", "2025-02-28 12:34:56"),
            ("2024-01-31", "MoNtH", "1", "2024-02-29 00:00:00"),
            ("2025-01-31", "MONTH", "1", "2025-02-28 00:00:00"),
            ("2026-01-01", "DAY", "-1", "2025-12-31 00:00:00"),
            ("2026-12-31 23:00:00", "HOUR", "2", "2027-01-01 01:00:00"),
            ("2026-12-05 12:00:00", "MINUTE", "-1", "2026-12-05 11:59:00"),
            ("2026-12-05 23:59:59", "SECOND", "1+1", "2026-12-06 00:00:01"),
            ("2026-12-05", "DAY", "0", "2026-12-05 00:00:00")
        })
        {
            var expression = "dateadd$(\"" + date + "\",\"" + interval + "\"," + amount + ")";
            var host = new Host("10 RESULT$=" + expression);
            foreach (var command in new[] { "RESULT$=" + expression, "RUN" })
            {
                host.Execute(command);
                Assert.AreEqual(expected, ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["RESULT$"]).Value);
            }
        }
        var time = new Host("");
        var before = DateTime.Today;
        time.Execute("D$=\"23:59:59\":I$=\"SECOND\":N=1:RESULT$=DATEADD$(D$,I$,N)");
        var actual = ((ValueTypes.StringValue)time.Session.GetRuntimeState().Variables["RESULT$"]).Value;
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        Assert.IsTrue(actual == before.AddDays(1).ToString("yyyy-MM-dd HH:mm:ss", culture)
            || actual == DateTime.Today.AddDays(1).ToString("yyyy-MM-dd HH:mm:ss", culture));
    }

    [TestMethod]
    public void DateAddRejectsInvalidInputsAndOutOfRangeResults()
    {
        foreach (var arguments in new[]
        {
            "", "\"2026-01-01\"", "\"2026-01-01\",\"DAY\"",
            "\"2026-01-01\",\"DAY\",1,2", "1,\"DAY\",1",
            "\"2026-01-01\",1,1", "\"2026-01-01\",\"DAY\",\"1\"",
            "\"2026-02-30\",\"DAY\",1", "\"2026-1-01\",\"DAY\",1",
            "\"24:00:00\",\"DAY\",1", "\"2026-01-01\",\"WEEK\",1",
            "\"2026-01-01\",\"DAY\",0.5", "\"2026-01-01\",\"DAY\",1E100",
            "\"9999-12-31 23:59:59\",\"SECOND\",1", "\"0001-01-01\",\"YEAR\",-1"
        })
        {
            var host = new Host("");
            host.Execute("RESULT$=DATEADD$(" + arguments + ")");
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", arguments);
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT$"), arguments);
        }
    }

    [TestMethod]
    public void SystemClockFunctionsReturnLocalTimeInFixedFormats()
    {
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
            foreach (var (function, format) in new[]
            {
                ("DATETIME$", "yyyy-MM-dd HH:mm:ss"),
                ("DATE$", "yyyy-MM-dd"),
                ("TIME$", "HH:mm:ss")
            })
            {
                var host = new Host("10 RESULT$=" + function + "()");
                foreach (var command in new[] { "RESULT$=" + function.ToLowerInvariant() + " ()", "RUN" })
                {
                    var before = DateTime.Now;
                    host.Execute(command);
                    var after = DateTime.Now;
                    var value = ((ValueTypes.StringValue)host.Session.GetRuntimeState().Variables["RESULT$"]).Value;
                    var culture = System.Globalization.CultureInfo.InvariantCulture;
                    Assert.IsTrue(DateTime.TryParseExact(value, format, culture,
                        System.Globalization.DateTimeStyles.None, out _), value);
                    Assert.IsTrue(value == before.ToString(format, culture) || value == after.ToString(format, culture), value);
                }
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = originalCulture;
        }
        var names = new Host("");
        names.Execute("DATE$=\"date\":TIME$=\"time\":DATETIME$=\"both\"");
        Assert.AreEqual(3, names.Session.GetRuntimeState().Variables.Count);
    }

    [TestMethod]
    public void SystemClockFunctionsRejectArguments()
    {
        foreach (var function in new[] { "DATETIME$", "DATE$", "TIME$" })
            foreach (var argument in new[] { "0", "1,2", "\"text\"" })
            {
                var host = new Host("");
                host.Execute("RESULT$=" + function + "(" + argument + ")");
                StringAssert.Contains(host.Terminal.Output.ToString(), "?");
                Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT$"));
            }
    }

    [TestMethod]
    public void TimerMeasuresElapsedMillisecondsAndSurvivesRunAndReset()
    {
        var before = Program.ElapsedMilliseconds;
        var host = new Host("10 SLEEP 20:RESULT=TIMER()");
        host.Execute("START=TIMER():SLEEP 20:RESULT=timer()");
        Assert.IsTrue(host.Number("START") >= before);
        Assert.IsTrue(host.Number("RESULT") - host.Number("START") >= 15);
        var previous = host.Number("RESULT");
        host.Execute("RUN");
        Assert.IsTrue(host.Number("RESULT") >= previous + 15);
        previous = host.Number("RESULT");
        host.Execute("RESET");
        host.Execute("RESULT=TIMER()");
        Assert.IsTrue(host.Number("RESULT") >= previous);
        previous = host.Number("RESULT");
        host.Execute("RESET HARD");
        host.Execute("RESULT=TIMER()");
        Assert.IsTrue(host.Number("RESULT") >= previous);
        host.Execute("TIMERVALUE=7");
        Assert.AreEqual(7d, host.Number("TIMERVALUE"));
    }

    [TestMethod]
    public void RoundReturnsNearestWholeDoubleWithMidpointsAwayFromZero()
    {
        foreach (var (argument, expected) in new (string, double)[]
        {
            ("3.2", 3), ("3.8", 4), ("-3.2", -3), ("-3.8", -4),
            ("2.5", 3), ("-2.5", -3), ("0.5", 1), ("-0.5", -1),
            ("0", 0), ("7", 7), ("-7", -7), ("0.49", 0), ("-0.49", 0),
            ("2147483648.6", 2147483649d), ("-2147483649.6", -2147483650d),
            ("1E100", 1E100)
        })
        {
            var host = new Host("10 RESULT=ROUND(" + argument + ")");
            foreach (var command in new[] { "RESULT=round(" + argument + ")", "RUN" })
            {
                host.Execute(command);
                Assert.AreEqual(expected, host.Number("RESULT"), argument);
                Assert.IsInstanceOfType<ValueTypes.FloatValue>(host.Session.GetRuntimeState().Variables["RESULT"]);
            }
        }
        var names = new Host("");
        names.Execute("ROUNDVALUE=7:RESULT=ROUND(1+2.6)");
        Assert.AreEqual(7d, names.Number("ROUNDVALUE"));
        Assert.AreEqual(4d, names.Number("RESULT"));
    }

    [TestMethod]
    public void RoundRejectsInvalidArguments()
    {
        foreach (var argument in new[] { "", "1,2", "\"3\"", "SQR(-1)", "EXP(10000)" })
        {
            var host = new Host("");
            host.Execute("RESULT=ROUND(" + argument + ")");
            StringAssert.Contains(host.Terminal.Output.ToString(), "?");
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"));
        }
    }

    [TestMethod]
    public void TimerRejectsArguments()
    {
        foreach (var argument in new[] { "0", "1,2", "\"text\"" })
        {
            var host = new Host("");
            host.Execute("RESULT=TIMER(" + argument + ")");
            StringAssert.Contains(host.Terminal.Output.ToString(), "?");
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"));
        }
    }

    [TestMethod]
    public void ResolutionFunctionsReportCurrentLogicalDimensionsInAllModes()
    {
        foreach (Resolution resolution in Enum.GetValues(typeof(Resolution)))
        {
            var host = new Host("10 C=TRES(0):R=TRES(1):W=GRES(0):H=GRES(1)");
            host.Terminal.ScreenResolution = resolution;
            var expected = ResolutionHelper.GetCharacterMapSize(resolution);
            foreach (var command in new[] { "C=TRES(0):R=TRES(1):W=GRES(0):H=GRES(1)", "RUN" })
            {
                host.Execute(command);
                Assert.AreEqual((double)expected.Width, host.Number("C"));
                Assert.AreEqual(25d, host.Number("R"));
                Assert.AreEqual(expected.Width * 8d, host.Number("W"));
                Assert.AreEqual(200d, host.Number("H"));
            }
            host.Terminal.ScreenResolution = Resolution.Pixels160X200Characters20X25;
            host.Execute("C=tres(1-1):W=gres(0)");
            Assert.AreEqual(20d, host.Number("C"));
            Assert.AreEqual(160d, host.Number("W"));
            host.Execute("TRESVALUE=7:GRESVALUE=9");
            Assert.AreEqual(7d, host.Number("TRESVALUE"));
            Assert.AreEqual(9d, host.Number("GRESVALUE"));
        }
    }

    [TestMethod]
    public void ResolutionFunctionsRejectInvalidSelectorsAndArgumentCounts()
    {
        foreach (var function in new[] { "TRES", "GRES" })
        foreach (var argument in new[] { "", "-1", "2", "0.5", "\"0\"", "0,1", "SQR(-1)" })
        {
            var host = new Host("");
            host.Execute("RESULT=" + function + "(" + argument + ")");
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", function + "(" + argument + ")");
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"));
        }
    }

    [TestMethod]
    public void ColorTargetThreeSetsOnlyFutureGraphicsColorWithoutMovingCursor()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        new Interpreter("PSET 10,20:COLOR 3,3", false, log).Run(adapter);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(10, 20), terminal.GraphicsCursor);
        Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[10, 20]);
        new Interpreter("PLOT 11,20:COLOR 1,6:PSET 12,20", false, log).Run(adapter);
        Assert.AreEqual(Color.FromArgb(136, 0, 0).ToArgb(), terminal.GraphicsPixels[11, 20]);
        Assert.AreEqual(terminal.GraphicsPixels[11, 20], terminal.GraphicsPixels[12, 20]);
        new Interpreter("10 COLOR 3,16\n20 PSET 13,20", true, log).Run(adapter);
        Assert.AreEqual(16, terminal.GraphicsForegroundColor);
        Assert.AreEqual(Color.FromArgb(187, 187, 187).ToArgb(), terminal.GraphicsPixels[13, 20]);
        foreach (var arguments in new[] { "3,0", "3,17", "3,1.5", "4,2", "-1,2", "3.5,2" })
        {
            new Interpreter("COLOR " + arguments, false, log).Run(adapter);
            Assert.AreEqual(16, terminal.GraphicsForegroundColor);
            Assert.AreEqual(new Point(13, 20), terminal.GraphicsCursor);
            var host = new Host("");
            host.Execute("COLOR " + arguments);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?");
        }
    }

    [TestMethod]
    public void PsetAndPlotShareColorAndCursorAndDrawWhileHidden()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        Assert.AreEqual(2, terminal.GraphicsForegroundColor);
        Assert.AreEqual(Point.Empty, terminal.GraphicsCursor);
        new Interpreter("PSET 10,20", false, log).Run(adapter);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[10, 20]);
        Assert.AreEqual(new Point(10, 20), terminal.GraphicsCursor);
        new Interpreter("PLOT 3,30,40:PSET 31,41", false, log).Run(adapter);
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(31, 41), terminal.GraphicsCursor);
        Assert.AreEqual(Color.FromArgb(136, 0, 0).ToArgb(), terminal.GraphicsPixels[30, 40]);
        Assert.AreEqual(terminal.GraphicsPixels[30, 40], terminal.GraphicsPixels[31, 41]);

        var before = terminal.GraphicsPixels.Cast<int>().ToArray();
        new Interpreter("PSET 7,-1,200", false, log).Run(adapter);
        Assert.AreEqual(7, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(-1, 200), terminal.GraphicsCursor);
        CollectionAssert.AreEqual(before, terminal.GraphicsPixels.Cast<int>().ToArray());
        new Interpreter("PLOT 320,-1", false, log).Run(adapter);
        Assert.AreEqual(new Point(320, -1), terminal.GraphicsCursor);
        Assert.AreEqual(7, terminal.GraphicsForegroundColor);
        CollectionAssert.AreEqual(before, terminal.GraphicsPixels.Cast<int>().ToArray());
        new Interpreter("GRAPHICS 1:PLOT 319,199:PSET 1,0,0", false, log).Run(adapter);
        Assert.AreEqual(Color.FromArgb(0, 0, 170).ToArgb(), terminal.GraphicsPixels[319, 199]);
        Assert.AreEqual(Color.Black.ToArgb(), terminal.GraphicsPixels[0, 0]);
        Assert.AreEqual(1, terminal.GraphicsForegroundColor);
        Assert.AreEqual(Point.Empty, terminal.GraphicsCursor);

        new Interpreter("10 PLOT 16,2+3,4*2\n20 PSET 6,9", true, log).Run(adapter);
        Assert.AreEqual(16, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(6, 9), terminal.GraphicsCursor);
        Assert.AreEqual(terminal.GraphicsPixels[5, 8], terminal.GraphicsPixels[6, 9]);
    }

    [TestMethod]
    public void LinesShareGraphicsStateAndClipExtremeEndpoints()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        new Interpreter("LINETO 2,2:LINE 3,10,10,13,10:LINETO 13,13:PLOT 14,14", false, log).Run(adapter);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(14, 14), terminal.GraphicsCursor);
        for (int i = 0; i <= 2; i++)
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[i, i]);
        int red = Color.FromArgb(136, 0, 0).ToArgb();
        for (int i = 10; i <= 13; i++)
        {
            Assert.AreEqual(red, terminal.GraphicsPixels[i, 10]);
            Assert.AreEqual(red, terminal.GraphicsPixels[13, i]);
        }
        new Interpreter("10 LINE 2,-2147483648,50,2147483647,50\n20 LINETO 3,319,52", true, log).Run(adapter);
        Assert.AreEqual(new Point(319, 52), terminal.GraphicsCursor);
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        for (int x = 0; x < 320; x++)
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[x, 50]);
        terminal.DrawLine(5, 6, 5, 6, 2);
        Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[5, 6]);
        terminal.DrawLine(-10, -10, -5, -5);
        Assert.AreEqual(new Point(-5, -5), terminal.GraphicsCursor);
        foreach (var end in new[] { new Point(107, 103), new Point(103, 107),
            new Point(97, 107), new Point(93, 103), new Point(93, 97),
            new Point(97, 93), new Point(103, 93), new Point(107, 97) })
        {
            terminal.ResetGraphics();
            terminal.DrawLine(100, 100, end.X, end.Y);
            Assert.AreEqual(8, terminal.GraphicsPixels.Cast<int>().Count(pixel => pixel != 0));
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[100, 100]);
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[end.X, end.Y]);
        }
    }

    [TestMethod]
    public void LinesRejectInvalidArguments()
    {
        foreach (var command in new[] { "LINE", "LINETO" })
        foreach (var args in command == "LINE"
            ? new[] { "", "1,2,3", "1,2,3,4,5,6", "0,1,2,3,4", "17,1,2,3,4", "1.5,2,3,4", "1,2,3,2147483648" }
            : new[] { "", "1", "1,2,3,4", "0,1,2", "17,1,2", "1.5,2", "1,2147483648" })
        {
            var host = new Host("");
            host.Execute(command + " " + args);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", command + " " + args);
        }
    }

    [TestMethod]
    public void PsetAndPlotRejectMalformedOrInvalidArguments()
    {
        foreach (var command in new[] { "PSET", "PLOT" })
        foreach (var arguments in new[] { "", "1", "1,", "1,2,3,4", "0,1,2", "17,1,2",
            "1.5,2", "1,2.5", "2.5,1,2", "2147483648,1", "1,-2147483649", "\"red\",1,2" })
        {
            var host = new Host("");
            host.Execute(command + " " + arguments);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", command + " " + arguments);
        }
    }

    [TestMethod]
    public void ImageCommandsLoadDrawAndPreserveTheSlotOnFailedReplacement()
    {
        var directory = System.IO.Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var program = new FileInfo(Path.Combine(directory.FullName, "demo.bas"));
        var data = directory.CreateSubdirectory("demo");
        var picture = Path.Combine(data.FullName, "logo.pic");
        try
        {
            // 2×2 pixels, row-major: black and red, then white and light gray.
            File.WriteAllBytes(picture, new byte[] { 2, 0, 2, 0, 2, 1, 15 });
            using var window = new MainWindow();
            using var terminal = new TerminalMatrixControl();
            terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
            var adapter = new TerminalAdapter(window, terminal);
            var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
            var state = new RuntimeState();
            void Run(string source, bool numbered = false)
            {
                var interpreter = new Interpreter(source, numbered, log, state) { GetProgramFile = () => program };
                interpreter.Run(adapter);
            }

            Run("PSET 3,99,99:ILOAD 1,\"logo.pic\":DRAW 1,10,10");
            var red = Color.FromArgb(136, 0, 0).ToArgb();
            Assert.AreEqual(Color.Black.ToArgb(), terminal.GraphicsPixels[10, 10]);
            Assert.AreEqual(red, terminal.GraphicsPixels[11, 10]);
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[10, 11]);
            Run("DRAW 1,40,40,0");
            for (var y = 0; y < 2; y++)
                for (var x = 0; x < 2; x++)
                    Assert.AreEqual(terminal.GraphicsPixels[10 + x, 10 + y], terminal.GraphicsPixels[40 + x, 40 + y]);

            // A new interpreter can draw from the same slot while the layer is hidden.
            Run("10 BOX 3,20,20,21,21,1\n20 DRAW 1,20,20,1\n30 DRAW 1,-1,-1", true);
            Assert.AreEqual(red, terminal.GraphicsPixels[20, 20]);
            Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[20, 21]);
            Assert.AreEqual(terminal.GraphicsPixels[21, 21], terminal.GraphicsPixels[0, 0]);
            Assert.AreEqual(new Point(99, 99), terminal.GraphicsCursor);
            Assert.AreEqual(3, terminal.GraphicsForegroundColor);
            Assert.IsFalse(terminal.GraphicsEnabled);

            File.WriteAllBytes(picture, new byte[] { 2, 0, 2, 0, 2, 1 });
            Run("ILOAD 1,\"logo.pic\"");
            Run("DRAW 1,30,30");
            Assert.AreEqual(red, terminal.GraphicsPixels[31, 30]);
            Assert.AreEqual(Color.Black.ToArgb(), terminal.GraphicsPixels[10, 10]);

            Run("DRAW 1,2147483647,-2147483648");
            Assert.AreEqual(red, terminal.GraphicsPixels[31, 30]);
        }
        finally
        {
            File.Delete(picture);
            data.Delete();
            directory.Delete();
        }
    }

    [TestMethod]
    public void ImageCommandsRejectInvalidArity()
    {
        foreach (var statement in new[] { "ILOAD 1", "ILOAD 1,\"logo.pic\",2", "DRAW 1,2", "DRAW 1,2,3,", "DRAW 1,2,3,4,5" })
            Assert.IsFalse(new Parsing.BasicParser(statement, true).Result.Success, statement);
    }

    [TestMethod]
    public void BoxDrawsFramesAndFillsWithoutMovingGraphicsCursor()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        new Interpreter("PSET 99,99:BOX 10,10,13,12", false, log).Run(adapter);
        Assert.AreEqual(new Point(99, 99), terminal.GraphicsCursor);
        Assert.AreEqual(2, terminal.GraphicsForegroundColor);
        Assert.IsFalse(terminal.GraphicsEnabled);
        for (int x = 10; x <= 13; x++)
        for (int y = 10; y <= 12; y++)
            Assert.AreEqual(x == 10 || x == 13 || y == 10 || y == 12 ? Color.White.ToArgb() : 0,
                terminal.GraphicsPixels[x, y]);
        new Interpreter("10 FAST\n20 BOX 3,23,22,20,20,1\n30 BOX 30,30,32,32,1\n40 SLOW", true, log).Run(adapter);
        int red = Color.FromArgb(136, 0, 0).ToArgb();
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(99, 99), terminal.GraphicsCursor);
        for (int x = 20; x <= 23; x++)
        for (int y = 20; y <= 22; y++)
            Assert.AreEqual(red, terminal.GraphicsPixels[x, y]);
        Assert.AreEqual(red, terminal.GraphicsPixels[31, 31]);
        new Interpreter("BOX 40,40,42,42,0:BOX 16,50,50,50,50,0", false, log).Run(adapter);
        Assert.AreEqual(0, terminal.GraphicsPixels[41, 41]);
        Assert.AreEqual(red, terminal.GraphicsPixels[40, 41]);
        Assert.AreEqual(16, terminal.GraphicsForegroundColor);
        terminal.ClearGraphics();
        terminal.DrawBox(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, false);
        Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == 0));
        terminal.DrawBox(-2, -2, 2, 2, false, 2);
        Assert.AreEqual(0, terminal.GraphicsPixels[0, 0]);
        Assert.AreEqual(Color.White.ToArgb(), terminal.GraphicsPixels[2, 0]);
        terminal.SetGraphics(true, false);
        terminal.DrawBox(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, true);
        Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == Color.White.ToArgb()));
        Assert.AreEqual(new Point(99, 99), terminal.GraphicsCursor);
    }

    [TestMethod]
    public void BoxRejectsInvalidArgumentsAndHighlightsAsAKeyword()
    {
        foreach (var args in new[] { "", "1,2,3", "1,2,3,4,", "1,2,3,4,2", "1,2,3,4,-1",
            "0,1,2,3,4,1", "17,1,2,3,4,1", "1,2,3,4,0.5", "1.5,2,3,4",
            "1,2,3,2147483648", "1,2,3,4,1,0,9", "2,1,2,3,4,1.5", "\"x\",1,2,3" })
        {
            var host = new Host("");
            host.Execute("BOX " + args);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", args);
        }
        var variables = new Host("");
        variables.Execute("BOXVALUE=7");
        Assert.AreEqual(7d, variables.Number("BOXVALUE"));
        Assert.AreEqual("BOX 1,2,3,4", Gui.UserControls.CodeEditor.BasicSyntax.UppercaseKeywords("box 1,2,3,4"));
        Assert.IsTrue(Gui.UserControls.CodeEditor.BasicSyntax.GetSpans("BOX 1,2,3,4")
            .Any(span => span.Start == 0 && span.Length == 3 && span.Color == Color.Blue));
    }

    [TestMethod]
    public void GclsClearsGraphicsAndPreservesDrawingState()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        foreach (bool visible in new[] { false, true })
        {
            terminal.SetGraphics(visible, false);
            new Interpreter("PSET 3,10,20:GCLS", false, log).Run(adapter);
            Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == 0));
            Assert.AreEqual(visible, terminal.GraphicsEnabled);
            Assert.AreEqual(3, terminal.GraphicsForegroundColor);
            Assert.AreEqual(new Point(10, 20), terminal.GraphicsCursor);
            new Interpreter("LINETO 12,20", false, log).Run(adapter);
            Assert.AreEqual(Color.FromArgb(136, 0, 0).ToArgb(), terminal.GraphicsPixels[11, 20]);
        }
        new Interpreter("10 FAST\n20 GCLS\n30 IF 1 THEN GCLS\n40 SLOW", true, log).Run(adapter);
        Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == 0));
        Assert.IsTrue(terminal.GraphicsEnabled);
        Assert.AreEqual(3, terminal.GraphicsForegroundColor);
        Assert.AreEqual(new Point(12, 20), terminal.GraphicsCursor);
        Assert.IsTrue(terminal.AutomaticScreenUpdates);
    }

    [TestMethod]
    public void GclsRejectsArgumentsAndAllowsVariablesWithTheSamePrefix()
    {
        foreach (var argument in new[] { "1", "1,1", "\"x\"", "(1)" })
        {
            var host = new Host("");
            host.Execute("GCLS " + argument);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?");
        }
        var variables = new Host("");
        variables.Execute("GCLSVALUE=7");
        Assert.AreEqual(7d, variables.Number("GCLSVALUE"));
    }

    [TestMethod]
    public void ResetClearsAndDisablesGraphicsEvenWhenAlreadyHidden()
    {
        foreach (var hard in new[] { false, true })
        foreach (var enabled in new[] { false, true })
        {
            using var window = new MainWindow();
            var field = typeof(MainWindow).GetField("terminalMatrixControl1",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var terminal = (TerminalMatrixControl)field!.GetValue(window)!;
            terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
            var adapter = new TerminalAdapter(window, terminal);
            terminal.PlotPixel(100, 50, 3);
            terminal.SetGraphics(enabled, false);
            var session = new BasicSession();
            session.Reset(hard, adapter, () => { });
            Assert.IsFalse(terminal.GraphicsEnabled);
            Assert.AreEqual(2, terminal.GraphicsForegroundColor);
            Assert.AreEqual(Point.Empty, terminal.GraphicsCursor);
            Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == 0));
            terminal.SetGraphics(true, false);
            Assert.AreEqual(0, terminal.GraphicsPixels[100, 50]);
        }
    }

    [TestMethod]
    public void GraphicsResolutionChangesPreserveCropAndClearLikeText()
    {
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        terminal.SetGraphics(true, false);
        terminal.GraphicsPixels[100, 50] = Color.Red.ToArgb();
        terminal.GraphicsPixels[300, 199] = Color.Blue.ToArgb();
        terminal.ResizePreservingContents(Resolution.Pixels640X200Characters80X25);
        Assert.IsTrue(terminal.GraphicsEnabled);
        Assert.AreEqual(640, terminal.GraphicsPixels.GetLength(0));
        Assert.AreEqual(200, terminal.GraphicsPixels.GetLength(1));
        Assert.AreEqual(Color.Red.ToArgb(), terminal.GraphicsPixels[100, 50]);
        Assert.AreEqual(Color.Blue.ToArgb(), terminal.GraphicsPixels[300, 199]);
        Assert.AreEqual(0, terminal.GraphicsPixels[500, 50]);

        terminal.SetGraphics(false, false);
        terminal.ResizePreservingContents(Resolution.Pixels160X200Characters20X25);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreEqual(160, terminal.GraphicsPixels.GetLength(0));
        Assert.AreEqual(Color.Red.ToArgb(), terminal.GraphicsPixels[100, 50]);
        terminal.ResizePreservingContents(Resolution.Pixels480X200Characters60X25);
        Assert.AreEqual(0, terminal.GraphicsPixels[300, 199]);
        Assert.AreEqual(Color.Red.ToArgb(), terminal.GraphicsPixels[100, 50]);

        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreEqual(320, terminal.GraphicsPixels.GetLength(0));
        Assert.IsTrue(terminal.GraphicsPixels.Cast<int>().All(pixel => pixel == 0));
    }

    [TestMethod]
    public void GraphicsVisibilityPreservesPixelsAndClearOnlyAppliesWhenEnabled()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Color RenderedPixel()
        {
            var field = typeof(TerminalMatrixControl).GetField("_fastBitmap",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return ((Bitmap)field!.GetValue(terminal)!).GetPixel(100 + terminal.BorderWidth, 50 + terminal.BorderHeight);
        }
        terminal.GraphicsPixels[100, 50] = Color.Red.ToArgb();

        new Interpreter("GRAPHICS 1", false, log).Run(adapter);
        Assert.IsTrue(terminal.GraphicsEnabled);
        Assert.AreEqual(Color.Red.ToArgb(), RenderedPixel().ToArgb());
        new Interpreter("GRAPHICS 0,1", false, log).Run(adapter);
        Assert.IsFalse(terminal.GraphicsEnabled);
        Assert.AreNotEqual(Color.Red.ToArgb(), RenderedPixel().ToArgb());
        Assert.AreEqual(Color.Red.ToArgb(), terminal.GraphicsPixels[100, 50]);
        new Interpreter("GRAPHICS 1,0:CLS:SCROLL 2", false, log).Run(adapter);
        Assert.IsTrue(terminal.GraphicsEnabled);
        Assert.AreEqual(Color.Red.ToArgb(), terminal.GraphicsPixels[100, 50]);
        new Interpreter("GRAPHICS 1,1", false, log).Run(adapter);
        Assert.IsTrue(terminal.GraphicsEnabled);
        Assert.AreEqual(0, terminal.GraphicsPixels[100, 50]);
        Assert.AreNotEqual(Color.Red.ToArgb(), RenderedPixel().ToArgb());

        foreach (var argument in new[] { "", "1,", "1,0,1" })
        {
            var host = new Host("");
            host.Execute("GRAPHICS " + argument);
            StringAssert.Contains(host.Terminal.Output.ToString(), "Syntax error");
        }
    }

    [TestMethod]
    public void ScrollLockTemporarilyEnablesUpdatesAndRestoresPreviousMode()
    {
        foreach (var fast in new[] { false, true })
        {
            using var terminal = new PaintableTerminal();
            terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
            terminal.SetAutomaticScreenUpdates(!fast);
            terminal.BeginPagedOutput();
            var pages = 0;
            using var timer = PageKeyTimer(terminal, () =>
            {
                pages++;
                Assert.IsTrue(terminal.AutomaticScreenUpdates);
                return Keys.Space;
            });
            for (var i = 0; i < 48; i++) terminal.WriteLine("X");
            Assert.AreEqual(2, pages);
            Assert.AreEqual(!fast, terminal.AutomaticScreenUpdates);
            Assert.IsFalse(ScreenText(terminal).Contains("More... ("));
            terminal.EndPagedOutput();
        }
    }

    [TestMethod]
    public void FastScrollLockInterruptRestoresUpdatesWhenExecutionEnds()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var pages = 0;
        using var timer = PageKeyTimer(terminal, () =>
        {
            pages++;
            Assert.IsTrue(terminal.AutomaticScreenUpdates);
            return Keys.Control | Keys.C;
        });
        new Interpreter("10 FAST:FOR I=1 TO 100:PRINT I:NEXT I", true,
            new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont)).Run(adapter);
        Assert.AreEqual(1, pages);
        Assert.IsTrue(terminal.AutomaticScreenUpdates);
        Assert.IsFalse(ScreenText(terminal).Contains("More... ("));
        StringAssert.Contains(ScreenText(terminal), "User break.");
    }

    [TestMethod]
    public void ScrollLockBreakCanContinueRepeatedlyWithoutRepeatingLoopWork()
    {
        foreach (bool fast in new[] { false, true })
        {
            using var window = new MainWindow();
            using var terminal = new TerminalMatrixControl();
            terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
            var adapter = new TerminalAdapter(window, terminal);
            var session = new BasicSession();
            var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
            string source = "10 " + (fast ? "FAST:" : "") + "FOR I=1 TO 60:PRINT I:A=A+1:NEXT I\n20 DONE=1";
            int pages = 0;
            using var timer = PageKeyTimer(terminal, () => { pages++; return Keys.Control | Keys.C; });
            void Execute(string command) => session.Execute(command, log, adapter, () => source,
                (_, _) => { }, () => { }, _ => { });
            Execute("RUN");
            for (int page = 1; page <= 2; page++)
            {
                Assert.AreEqual(page, pages);
                Assert.IsTrue(session.CanContinue);
                Assert.IsFalse(session.IsRunning);
                Assert.IsTrue(terminal.AutomaticScreenUpdates);
                Assert.IsFalse(ScreenText(terminal).Contains("More... ("));
                StringAssert.Contains(ScreenText(terminal), "User break.");
                Assert.IsFalse(session.GetRuntimeState().Variables.ContainsKey("DONE"));
                Execute("CONT");
            }
            Assert.AreEqual(2, pages);
            Assert.IsFalse(session.CanContinue);
            Assert.AreEqual(60d, (double)session.GetRuntimeState().Variables["A"].GetValueAsType<ValueTypes.FloatValue>());
            Assert.AreEqual(1d, (double)session.GetRuntimeState().Variables["DONE"].GetValueAsType<ValueTypes.FloatValue>());
            Assert.IsFalse(ScreenText(terminal).Contains("?Can't continue."));
        }
    }

    [TestMethod]
    public void ScrollLockBreakFinishesWrappedOutputBeforeSavingContinuation()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var session = new BasicSession();
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        string source = "10 PRINT \"" + new string('X', terminal.CharacterWidth * 25) + "TAIL\":DONE=1";
        int pages = 0;
        using var timer = PageKeyTimer(terminal, () => { pages++; return Keys.Control | Keys.C; });
        void Execute(string command) => session.Execute(command, log, adapter, () => source,
            (_, _) => { }, () => { }, _ => { });
        Execute("RUN");
        Assert.AreEqual(1, pages);
        Assert.IsTrue(session.CanContinue);
        StringAssert.Contains(ScreenText(terminal), "TAIL");
        Assert.IsFalse(ScreenText(terminal).Contains("More... ("));
        Assert.IsFalse(session.GetRuntimeState().Variables.ContainsKey("DONE"));
        Execute("CONT");
        Assert.IsFalse(session.CanContinue);
        Assert.AreEqual(1d, (double)session.GetRuntimeState().Variables["DONE"].GetValueAsType<ValueTypes.FloatValue>());
        Assert.AreEqual(1, pages);
    }

    [TestMethod]
    public void ScrollLockCountsPhysicalRowsAndConsumesContinuationKeys()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        terminal.SetStartPosition(0, 0);
        adapter.BeginPagedOutput();
        var pages = 0;
        using var timer = PageKeyTimer(terminal, () => { pages++; return Keys.Right; });
        adapter.Write(new string('X', terminal.CharacterWidth * 49));
        adapter.EndPagedOutput();
        Assert.AreEqual(2, pages);
        Assert.AreEqual("", adapter.ReadKey());
        Assert.IsFalse(ScreenText(terminal).Contains("More... ("));
    }

    [TestMethod]
    public void ScrollLockSettingSurvivesScrollZeroAndRejectsInvalidArguments()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
        var adapter = new TerminalAdapter(window, terminal);
        var log = new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        new Interpreter("SCROLL 0:SCRLOCK OFF", false, log).Run(adapter);
        new Interpreter("SCROLL 1", false, log).Run(adapter);
        var pages = 0;
        using var timer = PageKeyTimer(terminal, () => { pages++; return Keys.Space; });
        adapter.BeginPagedOutput();
        for (var i = 0; i < 50; i++) adapter.WriteLine("X");
        adapter.EndPagedOutput();
        Assert.AreEqual(0, pages);
        new Interpreter("SCROLL 0:SCRLOCK ON", false, log).Run(adapter);
        adapter.BeginPagedOutput();
        for (var i = 0; i < 50; i++) adapter.WriteLine("X");
        adapter.EndPagedOutput();
        Assert.AreEqual(0, pages);
        new Interpreter("SCROLL 1", false, log).Run(adapter);
        adapter.BeginPagedOutput();
        for (var i = 0; i < 24; i++) adapter.WriteLine("X");
        adapter.EndPagedOutput();
        Assert.AreEqual(1, pages);
        foreach (var argument in new[] { "", "1", "ON OFF" })
        {
            var host = new Host("");
            host.Execute("SCRLOCK " + argument);
            StringAssert.Contains(host.Terminal.Output.ToString(), "Syntax error");
        }
    }

    [TestMethod]
    public void ScrollLockInterruptStopsRuntimeDirectPrintAndRangedList()
    {
        foreach (var runtime in new[] { false, true })
        {
            using var window = new MainWindow();
            using var terminal = new TerminalMatrixControl();
            terminal.SetResolution(Resolution.Pixels320X200Characters40X25);
            var adapter = new TerminalAdapter(window, terminal);
            var pages = 0;
            using var timer = PageKeyTimer(terminal, () => { pages++; return Keys.Control | Keys.C; });
            var source = runtime
                ? "10 FOR I=1 TO 100:PRINT I:NEXT I\n20 PRINT \"SHOULD NOT APPEAR\""
                : "PRINT \"" + new string('X', terminal.CharacterWidth * 50) + "\":PRINT \"SHOULD NOT APPEAR\"";
            new Interpreter(source, runtime, new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont)).Run(adapter);
            Assert.AreEqual(1, pages);
            var screen = ScreenText(terminal);
            StringAssert.Contains(screen, runtime ? "User break." : "User interrupt.");
            Assert.IsFalse(screen.Contains("More... (") || screen.Contains("SHOULD NOT APPEAR"));
        }
        using var listing = new TerminalMatrixControl();
        listing.SetResolution(Resolution.Pixels320X200Characters40X25);
        listing.SetProgramLines(string.Join("\n", Enumerable.Range(1, 60).Select(i => $"{i * 10} PRINT {i}")));
        using var listTimer = PageKeyTimer(listing, () => Keys.Control | Keys.C);
        listing.List(100, 600);
        StringAssert.Contains(ScreenText(listing), "User interrupt.");
        Assert.IsFalse(ScreenText(listing).Contains("600 PRINT 60"));
    }

    private static string ScreenText(TerminalMatrixControl terminal)
    {
        var characters = (char[,])typeof(TerminalMatrixControl).GetField("_characterMap",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(terminal)!;
        return string.Join("\n", Enumerable.Range(0, terminal.CharacterHeight).Select(y =>
            new string(Enumerable.Range(0, terminal.CharacterWidth).Select(x => characters[x, y]).ToArray())));
    }

    private static Timer PageKeyTimer(TerminalMatrixControl terminal, Func<Keys> key)
    {
        var fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var pending = typeof(TerminalMatrixControl).GetField("_morePending", fields)!;
        var keyDown = typeof(TerminalMatrixControl).GetMethod("OnKeyDown", fields)!;
        var timer = new Timer { Interval = 1 };

        timer.Tick += (_, _) =>
        {
            if (!(bool)pending.GetValue(terminal)!) return;
            StringAssert.Contains(ScreenText(terminal), "More... (");
            keyDown.Invoke(terminal, [new KeyEventArgs(Keys.ControlKey)]);
            Assert.IsTrue((bool)pending.GetValue(terminal)!);
            keyDown.Invoke(terminal, [new KeyEventArgs(key())]);
        };

        timer.Start();
        return timer;
    }

    [TestMethod]
    public void SilentBreakStopsExecutionWithoutMessagesOrContinuation()
    {
        foreach (var source in new[] { "10 GETKEY:A=99", "10 GETKEY" })
        {
            var host = new Host(source);
            host.Terminal.OnReadKey = () =>
            {
                host.Session.Break(silent: true);
                host.Source = "10 PRINT \"NEW\"";
                host.Terminal.WriteLine(host.Source);
                host.Terminal.WriteLine(true, "Ready.");
            };
            host.Execute("RUN");
            Assert.AreEqual("10 PRINT \"NEW\"" + Environment.NewLine + Environment.NewLine + "Ready." + Environment.NewLine,
                host.Terminal.Output.ToString());
            Assert.IsFalse(host.Session.CanContinue);
            Assert.IsFalse(host.Session.IsRunning);
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("A"));
        }
        var normal = new Host("10 GETKEY:A=99");
        normal.Terminal.OnReadKey = () => normal.Session.Break();
        normal.Execute("RUN");
        StringAssert.Contains(normal.Terminal.Output.ToString(), "User break.");
        Assert.IsTrue(normal.Session.CanContinue);
    }

    [TestMethod]
    public void LoadingThroughTerminalDoesNotBreakTheExecutingLoadCommand()
    {
        using var window = new MainWindow();
        using var terminal = new TerminalMatrixControl();
        var fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var session = (BasicSession)typeof(MainWindow).GetField("_session", fields)!.GetValue(window)!;
        var interpreter = new Interpreter("LOAD \"hej\"", false,
            new Log(new ToolStripStatusLabel(), SystemFonts.DefaultFont), new RuntimeState());
        typeof(BasicSession).GetField("_interpreter", fields)!.SetValue(session, interpreter);

        new TerminalAdapter(window, terminal).MainWindowLoadProgram("10 PRINT \"HEJ\"");
        Assert.IsFalse(interpreter.UserBreak);

        // Opening a program externally must still interrupt an active execution.
        Assert.IsTrue(window.LoadProgram("10 END", list: false, showReady: false));
        Assert.IsTrue(interpreter.UserBreak);
    }

    [TestMethod]
    public void ProgramFileNamesAlwaysEndInBasAndDataFoldersOnlyStripThatExtension()
    {
        var root = Path.Combine(Path.GetTempPath(), "AblExtension-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var name in new[] { "hej", "hej.bas", "hej.BAS", "hej.txt", "hej.txt.bas", "load.txt" })
            {
                var file = IO.Paths.GetUserProgramFile(name);
                var expectedFile = name.EndsWith(".bas", StringComparison.OrdinalIgnoreCase) ? name : name + ".bas";
                Assert.AreEqual(expectedFile, file.Name);
                var data = IO.Paths.GetProgramDataPath(new FileInfo(Path.Combine(root, file.Name)));
                Assert.AreEqual(Path.Combine(root, expectedFile.Substring(0, expectedFile.Length - 4)), data.FullName);
                Assert.IsTrue(data.Exists);
                System.IO.Directory.Delete(data.FullName);
                Assert.IsTrue(IO.Paths.GetProgramDataPath(new FileInfo(Path.Combine(root, file.Name))).Exists);
            }
        }
        finally
        {
            if (System.IO.Directory.Exists(root))
                System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void ProgramDataDirectoryIsSharedWithExtensionAndRecreatedWhenMissing()
    {
        var root = Path.Combine(Path.GetTempPath(), "AblLoad-" + Guid.NewGuid().ToString("N"));
        var session = new BasicSession();
        try
        {
            foreach (var name in new[] { "hej.bas", "hej", "hej.bas", "hej" })
            {
                var file = new FileInfo(Path.Combine(root, name));
                Assert.IsTrue(session.SetFolders(file));
                Assert.AreEqual(Path.Combine(root, "hej"), session.DataDirectory!.FullName);
                Assert.IsTrue(System.IO.Directory.Exists(session.DataDirectory.FullName));
                Assert.AreEqual(file.FullName, session.ProgramFile!.FullName);
                // Loading again must also work while the directory already exists.
                Assert.IsTrue(session.SetFolders(file));
                System.IO.Directory.Delete(session.DataDirectory.FullName);
            }
        }
        finally
        {
            if (System.IO.Directory.Exists(root))
                System.IO.Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void DirectoryAliasesDispatchByArgumentCountAndRequireAString()
    {
        foreach (var command in new[] { "DIRECTORY", "DIR", "CATALOG" })
        {
            var noArgument = new Parser(command, direct: true).Result;
            Assert.IsTrue(noArgument.Success);
            Assert.IsTrue(noArgument.EvalValues.OfType<LanguageParts.AblProcedure>().Any(p => p.Name == "DIRECTORY"));
            var oneArgument = new Parser(command + " \"test\"", direct: true).Result;
            Assert.IsTrue(oneArgument.Success);
            Assert.IsTrue(oneArgument.EvalValues.OfType<LanguageParts.AblProcedure>().Any(p => p.Name == "#DIRECTORY-ARGUMENT"));
            var host = new Host("10 P$=\"test\"\n20 IF 1 THEN " + command + " P$ ELSE END\n30 A=7");
            host.Execute("RUN");
            Assert.AreEqual(7d, host.Number("A"));
            Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
            foreach (var arguments in new[] { "1", "1.5", "\"one\",\"two\"", "\"one\",", ",", "\"one\" \"two\"" })
            {
                var invalid = new Host("");
                invalid.Execute(command + " " + arguments);
                StringAssert.Contains(invalid.Terminal.Output.ToString(), "?", command + " " + arguments);
            }
        }
    }

    [TestMethod]
    public void DialogResetClearsRuntimeStateAndOptionallySourceWhileIdleOrRunning()
    {
        foreach (var hard in new[] { false, true })
        {
            var idle = new Host("10 STOP");
            idle.Execute("RUN");
            idle.Execute("A=7");
            idle.Session.Reset(hard, idle.Terminal, () => idle.Source = "");
            Assert.AreEqual(hard ? "" : "10 STOP", idle.Source);
            Assert.AreEqual(0, idle.Session.GetRuntimeState().Variables.Count);
            Assert.IsFalse(idle.Session.CanContinue);
            Assert.AreEqual((hard ? "Hard reset." : "Soft reset.") + Environment.NewLine + Environment.NewLine + "Ready." + Environment.NewLine,
                idle.Terminal.Output.ToString());

            var running = new Host("10 A=7:GETKEY:B=99");
            running.Terminal.OnReadKey = () => running.Session.Reset(hard, running.Terminal, () => running.Source = "");
            running.Execute("RUN");
            Assert.AreEqual(hard ? "" : "10 A=7:GETKEY:B=99", running.Source);
            Assert.AreEqual(0, running.Session.GetRuntimeState().Variables.Count);
            Assert.IsFalse(running.Session.CanContinue);
            Assert.IsFalse(running.Session.IsRunning);
            Assert.AreEqual((hard ? "Hard reset." : "Soft reset.") + Environment.NewLine + Environment.NewLine + "Ready." + Environment.NewLine,
                running.Terminal.Output.ToString());
        }
    }

    [TestMethod]
    public void CharAtDefaultsToSpritesAndValidatesTheOptionalLayer()
    {
        var host = new Host("");
        host.Execute("A=CHARAT(0,0)");
        Assert.IsTrue(host.Terminal.LastIncludeSprites);
        host.Execute("A=CHARAT(0,0,0)");
        Assert.IsFalse(host.Terminal.LastIncludeSprites);
        host.Execute("A=CHARAT(0,0,1)");
        Assert.IsTrue(host.Terminal.LastIncludeSprites);
        foreach (var layer in new[] { "-1", "2", "0.5", "SQR(-1)", "EXP(1000)", "\"1\"" })
        {
            var invalid = new Host("10 A=CHARAT(-1,0," + layer + "):B=99");
            invalid.Execute("RUN");
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?Argument out of range");
            Assert.IsFalse(invalid.Session.GetRuntimeState().Variables.ContainsKey("A"));
            Assert.IsFalse(invalid.Session.GetRuntimeState().Variables.ContainsKey("B"));
            Assert.IsFalse(invalid.Session.CanContinue);
        }
        foreach (var layer in new[] { 0, 1 })
        {
            host.Execute("A=CHARAT(-1,0," + layer + ")");
            Assert.AreEqual(-1d, host.Number("A"));
        }
    }

    [TestMethod]
    public void CharAtReadsScreenCodesAndReturnsMinusOneOutsideTheScreen()
    {
        var host = new Host("10 PRINTAT 3,4,ASC(\"Å\")\n20 A=CHARAT(3,4)\n30 B=CHARAT(0,0)\n40 IF CHARAT(3,4)=128 THEN C=1");
        host.Execute("RUN");
        Assert.AreEqual(128d, host.Number("A"));
        Assert.AreEqual(32d, host.Number("B"));
        Assert.AreEqual(1d, host.Number("C"));
        foreach (var arguments in new[] { "-1,0", "0,-1", "80,0", "0,25", "2147483648,0", "0.5,0", "SQR(-1),0", "EXP(1000),0" })
        {
            host.Execute("RESULT=CHARAT(" + arguments + ")");
            Assert.AreEqual(-1d, host.Number("RESULT"), arguments);
        }
        foreach (var expression in new[] { "CHARAT()", "CHARAT(1)", "CHARAT(1,2,3)", "CHARAT(\"X\",0)" })
        {
            var invalid = new Host("");
            invalid.Execute("RESULT=" + expression);
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?", expression);
            Assert.IsFalse(invalid.Session.GetRuntimeState().Variables.ContainsKey("RESULT"));
        }
    }

    [TestMethod]
    public void IntReturnsTheLargestIntegerNotGreaterThanItsArgument()
    {
        var host = new Host("");
        foreach (var (expression, expected) in new (string, double)[]
        {
            ("INT(3.9)", 3), ("INT(-3.9)", -4), ("INT(-0.1)", -1),
            ("INT(0.1)", 0), ("INT(0)", 0), ("INT(-3)", -3),
            ("INT(-1E-20)", -1), ("INT(2147483648.9)", 2147483648d),
            ("INT(-2147483648.1)", -2147483649d), ("INT(1E20)", 1e20)
        })
        {
            host.Execute("RESULT=" + expression);
            Assert.AreEqual(expected, host.Number("RESULT"), expression);
        }
        // Changing INT must not change truncation in other language operations.
        host.Execute("I%=-3.9:Q=-7.9\\2.9:N=NOT -1.9");
        Assert.AreEqual(-3d, host.Number("I%"));
        Assert.AreEqual(-3d, host.Number("Q"));
        Assert.AreEqual(0d, host.Number("N"));
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void IntWorksInProgramsAndRejectsStringsAndNonFiniteValues()
    {
        var host = new Host("10 DEF FNF(X)=INT(X)\n20 DIM A(3)\n30 A(INT(2.9))=FNF(-3.9)\n40 IF A(2)=-4 THEN B=1");
        host.Execute("RUN");
        Assert.AreEqual(-4, host.Session.GetRuntimeState().Arrays["A"].Get(2));
        Assert.AreEqual(1d, host.Number("B"));
        foreach (var expression in new[] { "INT(\"3\")", "INT(SQR(-1))", "INT(EXP(1000))" })
        {
            var invalid = new Host("");
            invalid.Execute("RESULT=" + expression);
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?Error", expression);
            Assert.IsFalse(invalid.Session.GetRuntimeState().Variables.ContainsKey("RESULT"), expression);
        }
    }

    [TestMethod]
    public void ContinueRestoresCursorModeAfterBreakDuringGetKey()
    {
        foreach (var visible in new[] { false, true })
        {
            var host = new Host("10 CURSOR " + (visible ? "ON" : "OFF") + "\n20 GETKEY A$\n30 END");
            host.Terminal.OnReadKey = () =>
            {
                Assert.AreEqual(visible, host.Terminal.CursorVisible);
                host.Session.Break();
            };
            host.Execute("RUN");
            Assert.IsTrue(host.Session.CanContinue);
            Assert.IsTrue(host.Terminal.CursorVisible);
            host.Execute("CURSOR ON:PRINT 123");
            host.Terminal.OnReadKey = null;
            host.Terminal.Keys.Enqueue("A");
            host.Terminal.OnPump = () => Assert.AreEqual(visible, host.Terminal.CursorVisible);
            host.Execute("CONT");
            Assert.IsFalse(host.Session.CanContinue);
            Assert.IsTrue(host.Terminal.CursorVisible);
        }
    }

    [TestMethod]
    public void ContinueRemembersCursorChangesBetweenStops()
    {
        var host = new Host("10 CURSOR OFF:STOP:CURSOR ON:STOP:END");
        host.Execute("RUN");
        Assert.IsTrue(host.Terminal.CursorVisible);
        host.Terminal.OnPump = () => Assert.IsFalse(host.Terminal.CursorVisible);
        host.Execute("CONT");
        Assert.IsTrue(host.Session.CanContinue);
        Assert.IsTrue(host.Terminal.CursorVisible);
        host.Terminal.OnPump = () => Assert.IsTrue(host.Terminal.CursorVisible);
        host.Execute("CONT");
        Assert.IsFalse(host.Session.CanContinue);
        Assert.IsTrue(host.Terminal.CursorVisible);
    }

    [TestMethod]
    public void GetKeyReadsMixedTargetsAndRetriesOnlyInvalidNumericKeys()
    {
        var host = new Host("10 DIM A$(1)\n20 GETKEY G$,F,I%,A$(1)\n30 K$=INKEY$\n40 END");

        foreach (var key in new[] { "å", "X", "-", "\r", " ", "٩", "7", "9", "Ö", "Z" })
            host.Terminal.Keys.Enqueue(key);
        
        host.Execute("RUN");
        Assert.AreEqual("å", host.Session.GetRuntimeState().Variables["G$"].GetValueAsType<ValueTypes.StringValue>());
        Assert.AreEqual(7d, host.Number("F"));
        Assert.AreEqual(9d, host.Number("I%"));
        Assert.AreEqual("Ö", host.Session.GetRuntimeState().Arrays["A$"].Get(new List<int> { 1 }).GetValueAsType<ValueTypes.StringValue>());
        Assert.AreEqual("Z", host.Session.GetRuntimeState().Variables["K$"].GetValueAsType<ValueTypes.StringValue>());
        Assert.AreEqual(5, host.Terminal.Output.ToString().Split(new[] { "?Redo from start" }, StringSplitOptions.None).Length - 1);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void GetKeyWithoutTargetDiscardsOneKeyAndWorksInDirectAndIfBranches()
    {
        var host = new Host("");
        host.Terminal.Keys.Enqueue("X");
        host.Terminal.Keys.Enqueue("0");
        host.Execute("GETKEY:GETKEY A%");
        Assert.AreEqual(0d, host.Number("A%"));
        host.Terminal.Keys.Enqueue("Q");
        host.Execute("IF 1 THEN GETKEY ELSE A%=99");
        Assert.AreEqual(0, host.Terminal.Keys.Count);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?"));
        
        foreach (var command in new[] { "GETKEY A$,", "GETKEY 123", "GETKEY()" })
        {
            var invalid = new Host("");
            invalid.Execute(command);
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?Syntax error");
        }
    }

    [TestMethod]
    public void InterruptedGetKeyContinuesAtUnfinishedTargetWithoutRepeatingEarlierKeys()
    {
        var host = new Host("10 DIM A(2)\n20 FOR I=1 TO 2\n30 GETKEY G$,A(I)\n40 NEXT I\n50 END");
        host.Terminal.Keys.Enqueue("X");
        host.Terminal.OnReadKey = () => host.Session.Break();
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        Assert.AreEqual(1d, host.Number("I"));
        Assert.AreEqual("X", host.Session.GetRuntimeState().Variables["G$"].GetValueAsType<ValueTypes.StringValue>());
        host.Terminal.OnReadKey = null;
        
        foreach (var key in new[] { "4", "Y", "5" })
            host.Terminal.Keys.Enqueue(key);
        
        host.Execute("CONT");
        Assert.IsFalse(host.Session.CanContinue);
        Assert.AreEqual(4, host.Session.GetRuntimeState().Arrays["A"].Get(1));
        Assert.AreEqual(5, host.Session.GetRuntimeState().Arrays["A"].Get(2));
        Assert.AreEqual("Y", host.Session.GetRuntimeState().Variables["G$"].GetValueAsType<ValueTypes.StringValue>());
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void KeyDownReturnsBasicBooleansWithoutConsumingBufferedInput()
    {
        var host = new Host("10 A=KEYDOWN(65)\n20 B=KEYDOWN(256)\n30 C=KEYDOWN(66)\n40 IF KEYDOWN(65) AND KEYDOWN(256) THEN D=1\n50 K$=INKEY$");
        host.Terminal.HeldKeys.Add(65);
        host.Terminal.HeldKeys.Add(256);
        host.Terminal.Keys.Enqueue("X");
        host.Execute("RUN");
        Assert.AreEqual(-1d, host.Number("A"));
        Assert.AreEqual(-1d, host.Number("B"));
        Assert.AreEqual(0d, host.Number("C"));
        Assert.AreEqual(1d, host.Number("D"));
        Assert.AreEqual("X", host.Session.GetRuntimeState().Variables["K$"].GetValueAsType<ValueTypes.StringValue>());
        
        foreach (var expression in new[] { "KEYDOWN(-1)", "KEYDOWN(263)", "KEYDOWN(1.5)", "KEYDOWN(SQR(-1))", "KEYDOWN(\"A\")", "KEYDOWN()", "KEYDOWN(65,66)" })
        {
            var invalid = new Host("");
            invalid.Execute("RESULT=" + expression);
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?", expression);
            Assert.IsFalse(invalid.Session.GetRuntimeState().Variables.ContainsKey("RESULT"), expression);
        }
    }

    [TestMethod]
    public void KeyboardFunctionsConsumeOneSharedQueueAndReturnEmptyDefaults()
    {
        var host = new Host("");
        host.Terminal.Keys.Enqueue("å");
        host.Terminal.Keys.Enqueue("Ä");
        host.Terminal.Keys.Enqueue("a");
        host.Terminal.Keys.Enqueue("\r");
        host.Terminal.Keys.Enqueue("\\");
        host.Execute("A$=INKEY$:B=GET():C=GET:D=GET:E=GET:F$=INKEY$():G=GET");
        Assert.AreEqual("å", host.Session.GetRuntimeState().Variables["A$"].GetValueAsType<ValueTypes.StringValue>());
        Assert.AreEqual(129d, host.Number("B"));
        Assert.AreEqual(65d, host.Number("C"));
        Assert.AreEqual(13d, host.Number("D"));
        Assert.AreEqual(92d, host.Number("E"));
        Assert.AreEqual("", host.Session.GetRuntimeState().Variables["F$"].GetValueAsType<ValueTypes.StringValue>());
        Assert.AreEqual(0d, host.Number("G"));
        Assert.IsFalse(host.Terminal.KeyboardPolling);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void KeyboardFunctionsWorkInPollingLoopsAndRejectArguments()
    {
        var host = new Host("10 A$=INKEY$\n20 IF A$=\"\" THEN 10\n30 IF GET=0 THEN A=1\n40 END");
        host.Terminal.Keys.Enqueue("");
        host.Terminal.Keys.Enqueue("X");
        host.Execute("RUN");
        Assert.AreEqual(1d, host.Number("A"));
        Assert.IsFalse(host.Terminal.KeyboardPolling);
        foreach (var expression in new[] { "GET(1)", "INKEY$(1)", "GET(", "INKEY$(" })
        {
            var invalid = new Host("");
            invalid.Execute("PRINT " + expression);
            StringAssert.Contains(invalid.Terminal.Output.ToString(), "?Syntax error");
            Assert.IsFalse(invalid.Terminal.KeyboardPolling);
        }
        host.Execute("GETAWAY=7:RESULT=GETAWAY");
        Assert.AreEqual(7d, host.Number("RESULT"));
    }

    [TestMethod]
    public void IntegerDivisionTruncatesAndHasItsOwnPrecedence()
    {
        var host = new Host("");
        foreach (var (expression, expected) in new (string, double)[]
        {
            (@"7\2", 3), (@"-7\2", -3), (@"7\-2", -3), (@"-7\-2", 3),
            (@"7.9\2.9", 3), (@"-7.9\2.9", -3), (@"1\2", 0),
            (@"20\3\2", 3), (@"20\3*2", 3), (@"20\4/2", 10),
            (@"2+9\2", 6), (@"9\2+2", 6), (@"2^3\3", 2),
            (@"(20\3)*2", 12), (@"NOT 7\2", -4), (@"7\2=3", -1),
            (@"2147483647\1", 2147483647), (@"(-2147483648)\1", -2147483648d),
            (@"7/2", 3.5)
        })
        {
            host.Execute("RESULT=" + expression);
            Assert.AreEqual(expected, host.Number("RESULT"), expression);
        }
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?"));
    }

    [TestMethod]
    public void IntegerDivisionWorksInProgramsFunctionsAndArraySubscripts()
    {
        var host = new Host("10 DIM A(3)\n20 DEF FNF(X)=X\\2\n30 A(7\\2)=FNF(9)\n40 IF A(3)=4 THEN B=1\n50 PRINT \"A\\B\"");
        host.Execute("RUN");
        Assert.AreEqual(4, host.Session.GetRuntimeState().Arrays["A"].Get(3));
        Assert.AreEqual(1d, host.Number("B"));
        StringAssert.Contains(host.Terminal.Output.ToString(), @"A\B");
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void IntegerDivisionRejectsZeroOverflowAndInvalidOperands()
    {
        foreach (var expression in new[] { @"1\0", @"1\0.9", @"1\-0.9", @"2147483648\1", @"1\2147483648", @"(-2147483648)\-1", @"SQR(-1)\1", "\"7\"\\2", @"7\", @"\2" })
        {
            var host = new Host("");
            host.Execute("RESULT=" + expression);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", expression);
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"), expression);
        }
    }

    [TestMethod]
    public void NotAndExclamationComplementIntegersWithBasicPrecedence()
    {
        var host = new Host("");
        foreach (var (expression, expected) in new (string, double)[]
        {
            ("NOT 0", -1), ("!0", -1), ("NOT -1", 0), ("!-1", 0),
            ("NOT 1", -2), ("!5", -6), ("NOT 1.9", -2), ("NOT -1.9", 0),
            ("NOT NOT 5", 5), ("!!5", 5), ("NOT !5", 5),
            ("NOT 2=1", -1), ("!2=1", -1), ("NOT 1=1", 0),
            ("NOT 1 AND 2", 2), ("!1 AND 2", 2), ("NOT 1 OR 2", -2),
            ("NOT (1 AND 2)", -1), ("NOT 1+2*3", -8),
            ("1!=2", -1), ("1!=1", 0), ("1<>2", -1),
            ("NOT 2147483647", -2147483648d), ("NOT (-2147483648)", 2147483647),
            ("not 0", -1), ("NOT0", -1), ("NOT123", -124),
            ("not0", -1), ("NOT0.5", -1), ("NOT1E2", -101), ("NOT0=1", -1)
        })
        {
            host.Execute("RESULT=" + expression);
            Assert.AreEqual(expected, host.Number("RESULT"), expression);
        }
        host.Execute("NOTABLE=7:RESULT=NOTABLE");
        Assert.AreEqual(7d, host.Number("RESULT"));
        host.Execute("NOTABLE4EVER=42:RESULT=NOTABLE4EVER");
        Assert.AreEqual(42d, host.Number("RESULT"));
        host.Execute("A1=9:RESULT=A1");
        Assert.AreEqual(9d, host.Number("RESULT"));
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?"));
    }

    [TestMethod]
    public void NotWorksInConditionsFunctionsAndNumberedPrograms()
    {
        var host = new Host("10 DEF FNF(X)=!X\n20 IF NOT 2=1 THEN A=FNF(0)\n30 IF !(3=3) THEN B=1 ELSE B=2\n40 C=NOT (\"A\"=\"B\")");
        host.Execute("RUN");
        Assert.AreEqual(-1d, host.Number("A"));
        Assert.AreEqual(2d, host.Number("B"));
        Assert.AreEqual(-1d, host.Number("C"));
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void NotRejectsInvalidOperandsAndMissingExpressions()
    {
        foreach (var expression in new[] { "NOT \"1\"", "!\"text\"", "NOT 2147483648", "NOT (-2147483649)", "NOT SQR(-1)", "NOT", "!", "!!", "!=1" })
        {
            var host = new Host("");
            host.Execute("RESULT=" + expression);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?", expression);
            Assert.IsFalse(host.Session.GetRuntimeState().Variables.ContainsKey("RESULT"), expression);
        }
    }

    [TestMethod]
    public void StopResumesWithinLineAndPreservesLoopsSubroutinesAndData()
    {
        var host = new Host("10 DATA 7,8\n20 FOR I=1 TO 2\n30 GOSUB 100\n40 NEXT I\n50 END\n100 READ A:PRINT A:STOP:PRINT I:RETURN");
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        host.Execute("PRINT A");
        host.Execute("A=A+1");
        host.Execute("CONT");
        Assert.IsTrue(host.Session.CanContinue);
        Assert.AreEqual(8d, host.Number("A"));
        host.Execute("CONT");
        Assert.IsFalse(host.Session.CanContinue);
        Assert.AreEqual(3d, host.Number("I"));
        Assert.AreEqual(2, host.Session.GetRuntimeState().DataPointer);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void StopDoesNotRepeatEarlierStatementsAndCanPauseAtEndOfProgram()
    {
        var host = new Host("10 A=A+1:STOP:A=A+10:STOP");
        host.Execute("RUN");
        Assert.AreEqual(1d, host.Number("A"));
        host.Execute("CONT");
        Assert.AreEqual(11d, host.Number("A"));
        Assert.IsTrue(host.Session.CanContinue);
        host.Execute("CONT");
        Assert.IsFalse(host.Session.CanContinue);
        Assert.AreEqual(11d, host.Number("A"));
    }

    [TestMethod]
    public void BreakDuringSleepResumesAtFollowingInstruction()
    {
        var host = new Host("10 A=A+1:SLEEP 10000:A=A+10");
        host.Terminal.OnPump = () => host.Session.Break();
        // The first two pumps happen before instruction execution.
        host.Terminal.SkipPumps = 2;
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        Assert.AreEqual(1d, host.Number("A"));
        host.Terminal.OnPump = null;
        host.Execute("CONT");
        Assert.AreEqual(11d, host.Number("A"));
        Assert.IsFalse(host.Session.CanContinue);
    }

    [TestMethod]
    public void InterruptedInputRestartsPromptAndPreservesArrayAndLoopState()
    {
        var host = new Host("10 DIM A(2)\n20 FOR I=1 TO 2\n30 INPUT \"VALUE\";A(I),B$\n40 NEXT I\n50 END");
        host.Terminal.Inputs.Enqueue("3"); // Partial input, then break at the continuation prompt.
        host.Terminal.OnInput = () => host.Session.Break();
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        Assert.AreEqual(1d, host.Number("I"));
        host.Terminal.OnInput = null;
        host.Terminal.Inputs.Enqueue("7,first");
        host.Terminal.Inputs.Enqueue("8,second");
        host.Execute("CONT");
        Assert.AreEqual(7, host.Session.GetRuntimeState().Arrays["A"].Get(1));
        Assert.AreEqual(8, host.Session.GetRuntimeState().Arrays["A"].Get(2));
        Assert.IsFalse(host.Session.CanContinue);
        Assert.AreEqual(3, host.Terminal.Output.ToString().Split(new[] { "VALUE" }, StringSplitOptions.None).Length - 1);
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void BreakDuringFunctionEvaluationRetainsPendingOperandsAndCalls()
    {
        var body = string.Join("+", Enumerable.Repeat("1", 2000));
        var host = new Host("10 DEF FNF(X)=X+" + body + "\n20 FOR I=1 TO 100\n30 A=A+FNF(I)\n40 NEXT I\n50 END");
        host.Terminal.SkipPumps = 2;
        host.Terminal.OnPump = () => host.Session.Break();
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        host.Terminal.OnPump = null;
        host.Execute("CONT");
        Assert.IsFalse(host.Session.CanContinue);
        Assert.AreEqual(205050d, host.Number("A"));
        Assert.IsFalse(host.Terminal.Output.ToString().Contains("?Error"));
    }

    [TestMethod]
    public void EditingAndRestoringTheSameLineStillInvalidatesContinuation()
    {
        var host = new Host("10 STOP");
        var lines = new ProgramLineDictionary();
        lines.Changed += (_, _) => host.Session.InvalidateContinuation();
        host.Execute("RUN");
        Assert.IsTrue(host.Session.CanContinue);
        lines.InsertProgramLine(new ProgramLine("10 END", 10, "END"));
        lines.InsertProgramLine(new ProgramLine("10 STOP", 10, "STOP"));
        Assert.IsFalse(host.Session.CanContinue);
    }

    [TestMethod]
    public void EndErrorsAndNormalCompletionCannotContinue()
    {
        foreach (var source in new[] { "10 END", "10 A=1", "10 A=1/0" })
        {
            var host = new Host(source);
            host.Execute("RUN");
            host.Execute("CONT");
            Assert.IsFalse(host.Session.CanContinue);
            StringAssert.Contains(host.Terminal.Output.ToString(), "?Can't continue.");
        }
    }

    [TestMethod]
    public void EditingNewRunAndResetInvalidateContinuation()
    {
        var host = new Host("10 STOP:A=99");
        host.Execute("RUN");
        host.Source = "10 A=3";
        host.Execute("CONT");
        StringAssert.Contains(host.Terminal.Output.ToString(), "?Can't continue.");
        foreach (var command in new[] { "NEW", "RESET", "RESET HARD" })
        {
            host.Source = "10 STOP:A=99";
            host.Execute("RUN");
            host.Execute(command);
            Assert.IsFalse(host.Session.CanContinue, command);
        }
        host.Source = "10 A=A+1:STOP";
        host.Execute("RUN");
        host.Execute("RUN");
        Assert.AreEqual(1d, host.Number("A"));
        host.Session.InvalidateContinuation();
        Assert.IsFalse(host.Session.CanContinue);
    }

    [TestMethod]
    public void SessionExposesExecutingSourceAcrossBranchesSubroutinesAndContinuation()
    {
        const string first = "IF 0 THEN A=1 ELSE INPUT A$";
        const string second = "@ASK: INPUT B$:RETURN";
        var host = new Host("10 " + first + "\r\n20 GOSUB 100:STOP\r\n30 INPUT C$:END\r\n100 " + second);
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
        int inputs = 0;
        host.Terminal.OnInput = () =>
        {
            Assert.IsTrue(host.Session.IsRunning);
            inputs++;
            Assert.AreEqual(inputs == 1 ? 10 : inputs == 2 ? 100 : 30, host.Session.CurrentLineNumber);
            Assert.AreEqual(inputs == 1 ? first : inputs == 2 ? second : "INPUT C$:END", host.Session.CurrentLineCode);
        };
        host.Execute("RUN");
        Assert.AreEqual(2, inputs);
        Assert.IsTrue(host.Session.CanContinue);
        Assert.IsFalse(host.Session.IsRunning);
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
        host.Execute("CONT");
        Assert.AreEqual(3, inputs);
        Assert.IsFalse(host.Session.IsRunning);
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
    }

    [TestMethod]
    public void SessionSourceUsesRunningSnapshotAndClearsAfterErrorsAndDirectCommands()
    {
        var host = new Host("10 INPUT A$:INPUT B$\n20 A=1/0");
        host.Terminal.OnInput = () =>
        {
            host.Source = "10 PRINT \"CHANGED\"";
            Assert.AreEqual(10, host.Session.CurrentLineNumber);
            Assert.AreEqual("INPUT A$:INPUT B$", host.Session.CurrentLineCode);
        };
        host.Execute("RUN");
        StringAssert.Contains(host.Terminal.Output.ToString(), "?Error in line 20");
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
        host.Terminal.OnInput = () =>
        {
            Assert.IsTrue(host.Session.IsRunning);
            Assert.AreEqual(0, host.Session.CurrentLineNumber);
            Assert.AreEqual("INPUT D$", host.Session.CurrentLineCode);
        };
        host.Execute("INPUT D$");
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
        host.Source = "10 NOTACOMMAND";
        host.Execute("RUN");
        Assert.IsFalse(host.Session.IsRunning);
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
    }

    [TestMethod]
    public void SessionReportsForLineWhenNextReturnsToStatementsOnThatLine()
    {
        var host = new Host("10 FOR I=1 TO 3:INPUT A$\n20 NEXT I");
        int inputs = 0;
        host.Terminal.OnInput = () =>
        {
            inputs++;
            Assert.AreEqual(10, host.Session.CurrentLineNumber);
            Assert.AreEqual("FOR I=1 TO 3:INPUT A$", host.Session.CurrentLineCode);
        };
        host.Execute("RUN");
        Assert.AreEqual(3, inputs);
        Assert.IsNull(host.Session.CurrentLineNumber);
        Assert.IsNull(host.Session.CurrentLineCode);
    }

    private sealed class Host
    {
        public readonly BasicSession Session = new();
        public readonly TestTerminal Terminal = new();
        private readonly Log _log = new(new ToolStripStatusLabel(), SystemFonts.DefaultFont);
        public string Source;
        public Host(string source) => Source = source;
        public void Execute(string command) => Session.Execute(command, _log, Terminal, () => Source,
            (_, _) => { }, () => Source = "", source => Source = source);
        public double Number(string name) => (double)Session.GetRuntimeState().Variables[name]
            .GetValueAsType<ValueTypes.FloatValue>();
    }

    private sealed class TestTerminal : IBasicTerminal
    {
        public readonly StringBuilder Output = new();
        public readonly Queue<string> Inputs = new();
        public readonly Queue<string> Keys = new();
        public readonly HashSet<int> HeldKeys = new();
        public bool IsKeyDown(int code) => HeldKeys.Contains(code);
        public bool KeyboardPolling;
        public void SetKeyboardPolling(bool enabled) => KeyboardPolling = enabled;
        public Action? OnReadKey;
        public string ReadKey()
        {
            if (Keys.Count > 0)
                return Keys.Dequeue();
            OnReadKey?.Invoke();
            return "";
        }
        public Action? OnPump;
        public Action? OnInput;
        public int SkipPumps;
        public bool QuitFlag => false;
        public int OutputColumn => 0;
        public Resolution ScreenResolution { get; set; } = Resolution.Pixels640X200Characters80X25;
        public void SetScreenResolution(Resolution resolution, bool preserveContents = false) { }
        public void Write(string text) => Output.Append(text);
        public void WriteLine(string text) => Output.AppendLine(text);
        public void WriteLine(bool blankLineFirst, string text)
        {
            if (blankLineFirst)
                WriteLine("");
            WriteLine(text);
        }

        public string InputString(string prompt)
        {
            InputUpdateModes.Add(AutomaticScreenUpdates);
            if (Inputs.Count > 0)
                return Inputs.Dequeue();
            if (OnInput == null)
                throw new InvalidOperationException("Test input exhausted.");
            OnInput();
            return "";
        }
        
        public void PumpEvents()
        {
            if (SkipPumps > 0) SkipPumps--;
            else OnPump?.Invoke();
        }
        
        public void ClearScreen()
        {
            Output.Clear();
            Screen.Clear();
        }
        public void SetTextRenderLimit(int limit) { }
        public bool CursorVisible = true;
        public void SetGraphics(bool enabled, bool clear) { }
        public bool AutomaticScreenUpdates { get; private set; } = true;
        public readonly List<bool> InputUpdateModes = new();
        public void SetAutomaticScreenUpdates(bool enabled) => AutomaticScreenUpdates = enabled;
        public void ClearGraphics() { }
        public void ResetGraphics() { }
        public void PlotPixel(int x, int y, int? color = null) { }
        public void DrawImage(AblPaint.Components.PicImage image, int x, int y, int? transparentIndex) { }
        public void DrawBox(int x1, int y1, int x2, int y2, bool filled, int? color = null) { }
        public void DrawLine(int? x1, int? y1, int x2, int y2, int? color = null) { }

        public void SetCursorVisible(bool visible) => CursorVisible = visible;
        public void ResetAppearance() { }
        public void SetTextColor(int color) { }
        public void SetGraphicsColor(int color) { }
        public void SetBackgroundColor(int color) { }
        public void SetBorderColor(int color) { }
        public void MainWindowLoadProgram(string source) { }
        public bool MainWindowSaveProgram(string source) => false;
        public void MainWindowSessionSetFolders(FileInfo basicFileInfo) { }
        public readonly Dictionary<Point, char> Screen = new();
        public void WriteCharacterAt(int x, int y, char character, int? color = null) => Screen[new Point(x, y)] = character;
        public bool LastIncludeSprites;
        public int CharacterAt(int x, int y, bool includeSprites = true)
        {
            LastIncludeSprites = includeSprites;
            return Screen.TryGetValue(new Point(x, y), out var character) ? Petscii.Encode(character) : 32;
        }
        public void CreateBlockSprite(int number, int x, int y, char character, int color) { }
        public void MoveBlockSprite(int number, int x, int y, char? character) { }
        public void MoveBlockSpriteRelative(int number, int relativeX, int relativeY) { }
        public void DeleteBlockSprite(int? number) { }
        public Point? GetBlockSpritePosition(int number) => null;
    }
}
