using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using A_BASIC_Language.Gui;
using A_BASIC_Language.Gui.Dialogs;
using A_BASIC_Language.Gui.Multimedia;
using A_BASIC_Language.IO;
using A_BASIC_Language.Language;
using A_BASIC_Language.MainWindowControllers;
using A_BASIC_Language.Properties;
using A_BASIC_Language.SamplePrograms;
using A_BASIC_Language.StringManipulation;
using A_BASIC_Language.TerminalMatrix;
using A_BASIC_Language.TerminalMatrix.Events;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement;

namespace A_BASIC_Language;

public partial class MainWindow : Form
{
    public const string CantWriteToDisk = "?Permission to write to disk is denied by Windows.";
    private readonly IMsgBox _msgBox;
    private readonly VersionService _versionService;
    private readonly BasicSession _session = new();
    private bool _logVisible;
    private readonly Log _log;
    private readonly StartupOptions? _startup;
    public static string UserDataPath { get; set; }

    static MainWindow()
    {
        UserDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "A-BASIC-Language");
        var d = new DirectoryInfo(UserDataPath);

        if (!d.Exists)
            d.Create();
    }

    public MainWindow() : this(null)
    {
    }

    internal MainWindow(StartupOptions? startup)
    {
        _startup = startup;
        InitializeComponent();
        terminalMatrixControl1.ProgramLines.Changed += (_, _) => _session.InvalidateContinuation();
        terminalMatrixControl1.AttachFontMemory(_session.GetRuntimeState().Memory);
        _msgBox = new MsgBox(this);
        _versionService = new VersionService(this);
        _logVisible = false;
        _log = new Log(lblUserAction, new Font(FontFamily.GenericMonospace, 9, FontStyle.Regular));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _session.Break();
        terminalMatrixControl1.Quit();
        base.OnFormClosed(e);
    }

    private void MainWindow_Load(object sender, EventArgs e)
    {
        var highQualityRendering = Settings.Default.HighQualityRendering;
        highQualityRenderingToolStripMenuItem.Checked = highQualityRendering;
        terminalMatrixControl1.RenderingMode = highQualityRendering ? RenderingMode.HighQuality : RenderingMode.HighSpeed;
        terminalMatrixControl1.CurrentFont = new FontConfigurationList().Get((CurrentFont)Settings.Default.Font);
        new WindowConfigurator(terminalMatrixControl1, _log).Configure(this, resolutionToolStripMenuItem, Settings.Default.Resolution);
        ApplyColorScheme((ColorScheme)Settings.Default.ColorScheme);
        toolStrip1.Visible = Settings.Default.ViewToolbar;
    }

    private void exitToolStripMenuItem_Click(object sender, EventArgs e) =>
        Close();

    private void MainWindow_FormClosing(object sender, FormClosingEventArgs e)
    {
#if !DEBUG
        if (e.CloseReason == CloseReason.UserClosing && !_msgBox.Ask("Are you sure you want to quit? Any unsaved changes will be lost."))
            e.Cancel = true;
#endif
    }

    public void debugOutputToolStripMenuItem_Click(object sender, EventArgs e)
    {
        debugOutputToolStripMenuItem.Checked = !debugOutputToolStripMenuItem.Checked;
        btnDebug.Checked = debugOutputToolStripMenuItem.Checked;
        _logVisible = debugOutputToolStripMenuItem.Checked;
        _log.TraceEnabled = _logVisible;
        _log.ClearIf(_logVisible);
        var text = $"{DateTime.Now:mm:HH:ss} - Logging {(debugOutputToolStripMenuItem.Checked ? "enabled" : "disabled")}.";
        _log.Write(text);
        lblUserAction.Text = text;
        terminalMatrixControl1.Invalidate();
    }

    private void btnDebug_Click(object sender, EventArgs e) =>
        debugOutputToolStripMenuItem_Click(sender, e);

    private void terminalMatrixControl1_RequestToggleFullscreen(object sender, EventArgs e)
    {
        var text = $"{DateTime.Now:mm:HH:ss} - Toggle full screen";
        _log.WriteIf(_logVisible, text);
        fullscreenToolStripMenuItem_Click(sender, e);
        lblUserAction.Text = text.MaxLength(10, 30);
    }

    private void terminalMatrixControl1_TypedLine(object sender, TypedLineEventArgs e)
    {
        if (e.InputValue.IsEmpty())
            return;

        var preProcessor = e.InputValue.Trim();

        if (preProcessor.StartsWith("!"))
        {
            new PreProcessorController(terminalMatrixControl1, this).Run(preProcessor, out var quitFlag);

            if (quitFlag)
                Close();

            return;
        }

        var text = e.InputValue.IsEmpty()
            ? $"{DateTime.Now:mm:HH:ss} - Press enter"
            : $"{DateTime.Now:mm:HH:ss} - Typed: {e.InputValue}";

        _log.WriteIf(_logVisible, text);
        lblUserAction.Text = text;

        _session.Execute(
            e.InputValue,
            _log,
            new TerminalAdapter(this, terminalMatrixControl1),
            terminalMatrixControl1.GetProgramAsString,
            (first, last) => terminalMatrixControl1.List(first, last),
            terminalMatrixControl1.New,
            source => terminalMatrixControl1.SetProgramLines(source));
    }

    public void CheckResolutionBox()
    {
        var resolution = terminalMatrixControl1.Resolution;

        foreach (ToolStripMenuItem item in resolutionToolStripMenuItem.DropDownItems)
            item.Checked = ((TerminalResolution)item.Tag!).Resolution == resolution;
    }

    private void terminalMatrixControl1_UserBreak(object sender, EventArgs e)
    {
        var text = $"{DateTime.Now:mm:HH:ss} - User break";
        _log.WriteIf(_logVisible, text);
        lblUserAction.Text = text;
        _session.Break();
    }

    private void terminalMatrixControl1_Paint(object sender, PaintEventArgs e) =>
        _log.PaintIf(_logVisible, e.Graphics, terminalMatrixControl1);

    private void MainWindow_Shown(object sender, EventArgs e)
    {
        terminalMatrixControl1.Focus();
        Refresh();
        CheckResolutionBox();

        if (_startup != null)
        {
            try
            {
                Paths.GetProgramDataPath(_startup.File, create: false);
                var source = File.ReadAllText(_startup.File.FullName);
                Paths.StartupProgramDirectory = _startup.File.Directory;

                if (!_session.SetFolders(_startup.File))
                    throw new IOException("Could not set the program folders. Check that the data folder exists and that you have permission to access it.");

                if (!LoadProgram(source, list: !_startup.Run, showReady: !_startup.Run))
                    throw new IOException("Could not load the BASIC program. Check the source file and try again.");

                if (_startup.Run)
                    RunProgram();
            }
            catch (Exception ex)
            {
                _msgBox.Fail(ex.Message, "ABL startup failed");
                Environment.ExitCode = 1;
                Close();
            }

            return;
        }

        using var x = new ProgramPropertiesDialog();
        x.AutoClose = true;
        x.BasicSession = _session;
        x.ShowDialog(this);
    }

    private void terminalMatrixControl1_Leave(object sender, EventArgs e) =>
        terminalMatrixControl1.Focus();

    private void terminalMatrixControl1_Tick(object sender, TickEventArgs e) =>
        lblCursPos.Text = $@"Cursor: {e.CursorX}, {e.CursorY}";

    private void terminalMatrixControl1_InputCompleted(object sender, TypedLineEventArgs e)
    {
        var text = $"{DateTime.Now:mm:HH:ss} - Input command completed.";
        _log.WriteIf(_logVisible, text);
        lblUserAction.Text = text;
    }

    public void highQualityRenderingToolStripMenuItem_Click(object sender, EventArgs e)
    {
        highQualityRenderingToolStripMenuItem.Checked = !highQualityRenderingToolStripMenuItem.Checked;
        terminalMatrixControl1.RenderingMode = highQualityRenderingToolStripMenuItem.Checked ? RenderingMode.HighQuality : RenderingMode.HighSpeed;
        Settings.Default.HighQualityRendering = highQualityRenderingToolStripMenuItem.Checked;
        Refresh();
    }

    private void fullscreenToolStripMenuItem_Click(object sender, EventArgs e) =>
        ToggleFullscreen(!_logVisible && !fullscreenToolStripMenuItem.Checked);

    public void ToggleFullscreen(bool warn)
    {
        if (warn)
        {
            if (fullscreenToolStripMenuItem.Checked)
                return;

            if (!_msgBox.Ask("Enter fullscreen mode? Use F11 to exit."))
                return;

            new FullScreenController(this, menuStrip1, toolStrip1, statusStrip1).Set(true, terminalMatrixControl1);
            fullscreenToolStripMenuItem.Checked = !fullscreenToolStripMenuItem.Checked;
            _log.Write("Enter fullscreen (F11 to exit)");
            return;
        }

        fullscreenToolStripMenuItem.Checked = !fullscreenToolStripMenuItem.Checked;

        if (fullscreenToolStripMenuItem.Checked)
        {
            new FullScreenController(this, menuStrip1, toolStrip1, statusStrip1).Set(true, terminalMatrixControl1);
            _log.Write("Enter fullscreen (F11 to exit)");
        }
        else
        {
            new FullScreenController(this, menuStrip1, toolStrip1, statusStrip1).Set(false, terminalMatrixControl1);
            _log.Write("Exit fullscreen (F11 to re-enter)");
        }
    }

    internal void onlineHelpToolStripMenuItem_Click(object sender, EventArgs e) =>
        _versionService.GetOnlineHelp(terminalMatrixControl1.WriteLine);

    private void aboutToolStripMenuItem_Click(object sender, EventArgs e) =>
        _msgBox.Tell(_versionService.GetAboutBoxText(), @"About ABL");

    private void versionHistoryToolStripMenuItem_Click(object sender, EventArgs e) =>
        _versionService.GetVersionHistory();

    private void optionsToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var x = new OptionsDialog();
        x.Resolution = terminalMatrixControl1.Resolution;
        x.HighQualityRendering = highQualityRenderingToolStripMenuItem.Checked;
        x.ColorScheme = (ColorScheme)Settings.Default.ColorScheme;
        x.TerminalFont = (CurrentFont)Settings.Default.Font;

        if (x.ShowDialog(this) != DialogResult.OK)
            return;

        if (terminalMatrixControl1.Resolution != x.Resolution)
        {
            terminalMatrixControl1.SetResolution(x.Resolution);
            CheckResolutionBox();
            terminalMatrixControl1.WriteLine("Changed resolution.");
        }

        Settings.Default.Resolution = x.Resolution;

        if ((ColorScheme)Settings.Default.ColorScheme != x.ColorScheme)
        {
            Settings.Default.ColorScheme = (int)x.ColorScheme;
            terminalMatrixControl1.WriteLine("Default color scheme changed.");
            ApplyColorScheme(x.ColorScheme);
        }

        if ((CurrentFont)Settings.Default.Font != x.TerminalFont)
        {
            Settings.Default.Font = (int)x.TerminalFont;
            terminalMatrixControl1.WriteLine("Font changed.");
            ApplyTerminalFont(x.TerminalFont);
        }

        if (x.HighQualityRendering != highQualityRenderingToolStripMenuItem.Checked)
        {
            highQualityRenderingToolStripMenuItem_Click(sender, e);
        }
    }

    private void ApplyColorScheme(ColorScheme scheme)
    {
        var colors = new ColorSchemeConfigurationList().Get(scheme);
        terminalMatrixControl1.CurrentCursorColor = (byte)colors.Text;
        terminalMatrixControl1.ClearColorMap();
        terminalMatrixControl1.SetBackgroundColor((byte)colors.Background);
        terminalMatrixControl1.SetBorderColor((byte)colors.Border);
    }

    internal void ResetTerminalAppearance()
    {
        terminalMatrixControl1.ScrollText(1);
        ApplyTerminalFont((CurrentFont)Settings.Default.Font);
        ApplyColorScheme((ColorScheme)Settings.Default.ColorScheme);
        terminalMatrixControl1.DeleteBlockSprite(null);
        terminalMatrixControl1.SetCursorVisible(true);
    }

    private void ApplyTerminalFont(CurrentFont font)
    {
        var fontConfiguration = new FontConfigurationList().Get(font);
        var fontConfig = new FontConfigurationList().Get(fontConfiguration);
        terminalMatrixControl1.CurrentFont = fontConfig;
    }

    private void btnOptions_Click(object sender, EventArgs e) =>
        optionsToolStripMenuItem_Click(sender, e);

    public bool LoadProgram(string source, bool list = true, bool showReady = true, bool breakExecution = true)
    {
        if (breakExecution)
            _session.Break(silent: true);

        try
        {
            terminalMatrixControl1.ProgramLines.Clear();
            terminalMatrixControl1.SetProgramLines(source);

            if (list)
                terminalMatrixControl1.List();

            if (showReady)
                terminalMatrixControl1.WriteLine(true, "Ready.");

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool SaveProgram(string filename)
    {
        try
        {
            var file = Paths.GetUserProgramFile(filename);
            File.WriteAllText(file.FullName, terminalMatrixControl1.GetProgramAsString());
            _ = Paths.GetProgramDataPath(file);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void SessionSetFolders(FileInfo basicFileInfo)
    {
        if (!_session.SetFolders(basicFileInfo))
        {
            lblUserAction.Text = CantWriteToDisk;
            terminalMatrixControl1.WriteLine(CantWriteToDisk);
        }
    }

    private void openFrom101BASICComputerGamesToolStripMenuItem_Click(object sender, EventArgs e) =>
        OpenProgram(Paths.GetUser101GamesPath);

    private void OpenProgram(Func<DirectoryInfo?> getDirectory)
    {
        try
        {
            var path = getDirectory();
            using var x = new OpenFileDialog();
            x.InitialDirectory = path!.FullName;
            x.Filter = @"BASIC source files (*.bas)|*.bas|All files (*.*)|*.*";

            if (x.ShowDialog(this) != DialogResult.OK)
                return;

            var fileInfo = new FileInfo(x.FileName);
            var source = File.ReadAllText(fileInfo.FullName);
            _ = Paths.GetProgramDataPath(fileInfo);
            LoadProgram(source);
            SessionSetFolders(fileInfo);
        }
        catch (Exception exception)
        {
            _msgBox.Fail(exception.Message, @"Failed to open BASIC source files");
        }
    }

    internal void RunProgram()
    {
        terminalMatrixControl1.WriteLine("RUN");
        terminalMatrixControl1_TypedLine(terminalMatrixControl1, new TypedLineEventArgs("RUN"));
    }

    private void runToolStripMenuItem_Click(object sender, EventArgs e) =>
        RunProgram();

    private void btnPlay_Click(object sender, EventArgs e) =>
        runToolStripMenuItem_Click(sender, e);

    private void MainWindow_FormClosed(object sender, FormClosedEventArgs e)
    {
        try
        {
            Settings.Default.Save();
        }
        catch
        {
            // ignored
        }
    }

    private void textEditorToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var x = new SourceCodeDialog();
        x.CurrentBasicFile = _session.ProgramFile;
        x.SourceCode = terminalMatrixControl1.GetProgramAsString();

        if (x.ShowDialog(this) != DialogResult.OK)
            return;

        _session.Break();
        terminalMatrixControl1.SetProgramLines(x.SourceCode);
        ListOrRun();
    }

    private void btnTextEditor_Click(object sender, EventArgs e) =>
        textEditorToolStripMenuItem_Click(sender, e);

    private void MainWindow_Enter(object sender, EventArgs e) =>
        terminalMatrixControl1.HasFocus = true;

    private void MainWindow_Leave(object sender, EventArgs e) =>
        terminalMatrixControl1.HasFocus = false;

    private void propertiesToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var x = new ProgramPropertiesDialog();
        x.AutoClose = false;
        x.BasicSession = _session;
        x.ProgramSource = terminalMatrixControl1.GetProgramAsString();
        x.ShowDialog(this);
    }

    private void btnProgramProperties_Click(object sender, EventArgs e) =>
        propertiesToolStripMenuItem_Click(sender, e);

    private void ablProgramDirectoryToolStripMenuItem_Click(object sender, EventArgs e) =>
        Paths.OpenAblProgramDirectory(_msgBox);

    private void gamesDirectoryToolStripMenuItem_Click(object sender, EventArgs e)
    {
        try
        {
            Process.Start("explorer.exe", Paths.GetUser101GamesPath()!.FullName);
        }
        catch
        {
            _msgBox.Fail("Failed to open the source folder.");
        }
    }

    private void userProgramsDirectoryToolStripMenuItem_Click(object sender, EventArgs e)
    {
        try
        {
            Process.Start("explorer.exe", Paths.GetUserProgramsPath()!.FullName);
        }
        catch
        {
            _msgBox.Fail("Failed to open the source folder.");
        }
    }

    private void currentBASICProgramDirectoryToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (_session.ProgramFile == null)
        {
            _msgBox.Tell(@"Save or load a program first. If you are using an sample program, it needs to be saved to have a data folder.

Type SAVE ""filename""", "Current BASIC program directory");
            return;
        }

        if (!File.Exists(_session.ProgramFile.FullName))
        {
            _msgBox.Tell("Unexpected error: Program file not found.", "Current BASIC program directory");
            return;
        }

        try
        {
            var path = Paths.GetProgramDataPath(_session.ProgramFile);
            Process.Start("explorer.exe", path.FullName);
        }
        catch
        {
            _msgBox.Fail("Failed to open the program data folder.");
        }
    }

    private void newToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (!_msgBox.Ask("Are you sure you want to clear the current program from memory?"))
            return;

        _session.Break();
        terminalMatrixControl1.New();
    }

    private void btnNew_Click(object sender, EventArgs e) =>
        newToolStripMenuItem_Click(sender, e);

    private void openToolStripMenuItem_Click(object sender, EventArgs e) =>
        OpenProgram(Paths.GetUserProgramsPath);

    private void btnOpen_Click(object sender, EventArgs e) =>
        openToolStripMenuItem_Click(sender, e);

    private void saveToolStripMenuItem_Click(object sender, EventArgs e)
    {
        try
        {
            var path = Paths.GetUserProgramsPath() ?? throw new IOException("Could not open the user programs folder.");
            using var dialog = new SaveFileDialog();
            dialog.InitialDirectory = path.FullName;
            dialog.FileName = _session.ProgramFile?.Name ?? string.Empty;
            dialog.Filter = @"BASIC source files (*.bas)|*.bas|All files (*.*)|*.*";
            dialog.DefaultExt = "bas";

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            var selectedFilename = dialog.FileName;

            if (!selectedFilename.EndsWith(".bas", StringComparison.OrdinalIgnoreCase))
                selectedFilename = $@"{selectedFilename}.bas";

            var file = new FileInfo(selectedFilename);
            File.WriteAllText(file.FullName, terminalMatrixControl1.GetProgramAsString());
            SessionSetFolders(file);
        }
        catch (Exception exception)
        {
            _msgBox.Fail(exception.Message, @"Failed to save BASIC source file");
        }
    }

    private void btnSave_Click(object sender, EventArgs e) =>
        saveToolStripMenuItem_Click(sender, e);

    private void resetToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var x = new ResetDialog();

        if (x.ShowDialog(this) != DialogResult.OK)
            return;

        terminalMatrixControl1.CancelInput();
        _session.Reset(x.Hard, new TerminalAdapter(this, terminalMatrixControl1), terminalMatrixControl1.New);
    }

    private void btnFullscreen_Click(object sender, EventArgs e) =>
        fullscreenToolStripMenuItem_Click(sender, e);

    private void bouncingLineToolStripMenuItem_Click(object sender, EventArgs e) =>
        RunSampleProgram(SampleProgramConstants.BouncingLine);

    private void spaceFlightToolStripMenuItem_Click(object sender, EventArgs e) =>
        RunSampleProgram(SampleProgramConstants.SpaceFlight);

    private void sineWaveToolStripMenuItem_Click(object sender, EventArgs e) =>
        RunSampleProgram(SampleProgramConstants.SineWave);

    private void RunSampleProgram(string source)
    {
        using var x = new SourceCodeDialog();
        x.CurrentBasicFile = _session.ProgramFile;
        x.SourceCode = source;

        if (x.ShowDialog(this) != DialogResult.OK)
            return;

        _session.Break();
        terminalMatrixControl1.SetProgramLines(x.SourceCode);
        ListOrRun();
    }

    private void ListOrRun()
    {
        if (SourceCodeDialog.Run)
        {
            RunProgram();
            return;
        }

        terminalMatrixControl1.List();
        terminalMatrixControl1.WriteLine(true, "Ready.");
    }

    private void btnOnlineHelp_Click(object sender, EventArgs e) =>
        onlineHelpToolStripMenuItem_Click(sender, e);

    private void typeToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (!_session.IsRunning || (_session.IsRunning && terminalMatrixControl1.IsInInputState))
        {
            using var x = new TypeDialog();

            if (x.ShowDialog(this) != DialogResult.OK)
                return;

            terminalMatrixControl1.Focus();
            terminalMatrixControl1.TypeText(x.Code);
            return;
        }

        _msgBox.Tell("Wrong state.", "Cannot type");
    }

    private void btnType_Click(object sender, EventArgs e) =>
        typeToolStripMenuItem_Click(sender, e);

    private void lineEditToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (!_session.IsRunning)
        {
            var x = new EditLineDialog();
            x.TerminalMatrixControl = terminalMatrixControl1;

            if (x.ShowDialog(this) == DialogResult.OK)
                terminalMatrixControl1.SetProgramLine($"{x.LineNumber} {x.Code}");

            return;
        }

        _msgBox.Tell("Wrong state.", "Cannot edit line");
    }

    private void btnLineEdit_Click(object sender, EventArgs e) =>
        lineEditToolStripMenuItem_Click(sender, e);

    private void editToolStripMenuItem_DropDownOpening(object sender, EventArgs e)
    {
        typeToolStripMenuItem.Enabled = !_session.IsRunning || (_session.IsRunning && terminalMatrixControl1.IsInInputState);
        lineEditToolStripMenuItem.Enabled = !_session.IsRunning;
    }

    private void timer1_Tick(object sender, EventArgs e)
    {
        btnType.Enabled = !_session.IsRunning || (_session.IsRunning && terminalMatrixControl1.IsInInputState);
        btnLineEdit.Enabled = !_session.IsRunning;
    }

    private void toolbarToolStripMenuItem_Click(object sender, EventArgs e)
    {
        Settings.Default.ViewToolbar = !Settings.Default.ViewToolbar;
        Settings.Default.Save();
        toolStrip1.Visible = Settings.Default.ViewToolbar;
    }

    private void toolsToolStripMenuItem_DropDownOpening(object sender, EventArgs e)
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            var exePath = Path.Combine(baseDir, "AblPaint.exe");
            loadTheImageEditorToolStripMenuItem.Enabled = File.Exists(exePath);
        }
        catch
        {
            loadTheImageEditorToolStripMenuItem.Enabled = false;
        }
    }

    private void loadTheImageEditorToolStripMenuItem_Click(object sender, EventArgs e)
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            var exePath = Path.Combine(baseDir, "AblPaint.exe");

            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _msgBox.Fail(ex.Message, "Failed to launch the image editor");
        }
    }
}
