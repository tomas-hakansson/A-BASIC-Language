using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AblPaint;

public partial class MainWindow : Form
{
    private readonly PaintCanvas canvas = new PaintCanvas();
    private readonly Panel viewport = new PaintViewport { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(65, 65, 65) };
    private readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    private readonly ToolStripComboBox zoomBox = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 90 };
    private readonly ToolStripMenuItem undo = new ToolStripMenuItem("Undo");
    private readonly ToolStripMenuItem redo = new ToolStripMenuItem("Redo");
    private readonly Label colors = new Label { AutoSize = true, Margin = new Padding(12, 12, 0, 0) };
    private readonly Button[] swatches = new Button[16];
    private readonly int[] zoomLevels = { 1, 2, 4, 8, 16 };
    private bool updatingZoom;
    private Point pointer;

    private sealed class PaintViewport : Panel
    {
        // Focusing the large canvas must not reset the user's scroll position.
        protected override Point ScrollToControl(Control activeControl) { return DisplayRectangle.Location; }
    }

    public MainWindow()
    {
        InitializeComponent();
        Text = "AblPaint"; ClientSize = new Size(1100, 700); MinimumSize = new Size(780, 480);
        StartPosition = FormStartPosition.CenterScreen;
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("File");
        file.DropDownItems.Add(MenuItem("New…", Keys.Control | Keys.N, (s, e) => NewImage()));
        file.DropDownItems.Add(MenuItem("Open…", Keys.Control | Keys.O, (s, e) => OpenImage()));
        file.DropDownItems.Add(MenuItem("Save", Keys.Control | Keys.S, (s, e) => SaveImage(false)));
        file.DropDownItems.Add(MenuItem("Save As…", Keys.Control | Keys.Shift | Keys.S, (s, e) => SaveImage(true)));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MenuItem("Exit", Keys.Alt | Keys.F4, (s, e) => Close()));
        var edit = new ToolStripMenuItem("Edit");
        undo.ShortcutKeys = Keys.Control | Keys.Z;
        undo.Click += (s, e) => { canvas.FinishStroke(); canvas.Document.Undo(); RefreshDocument(); };
        redo.ShortcutKeys = Keys.Control | Keys.Y;
        redo.Click += (s, e) => { canvas.FinishStroke(); canvas.Document.Redo(); RefreshDocument(); };
        edit.DropDownItems.AddRange(new ToolStripItem[] { undo, redo });
        var view = new ToolStripMenuItem("View");
        var grid = new ToolStripMenuItem("Pixel Grid (800% and above)") { CheckOnClick = true };
        grid.CheckedChanged += (s, e) => { canvas.Grid = grid.Checked; canvas.Invalidate(); };
        view.DropDownItems.Add(grid);
        view.DropDownItems.Add(MenuItem("Zoom In", Keys.Control | Keys.Oemplus, (s, e) => StepZoom(1, CenterAnchor())));
        view.DropDownItems.Add(MenuItem("Zoom Out", Keys.Control | Keys.OemMinus, (s, e) => StepZoom(-1, CenterAnchor())));
        menu.Items.AddRange(new ToolStripItem[] { file, edit, view }); MainMenuStrip = menu;
        var tools = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 125, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(6) };
        string[] names = { "Pencil", "Eraser", "Fill", "Color Picker", "Line", "Rectangle", "Ellipse" };
        for (int i = 0; i < names.Length; i++)
        {
            var tool = (PaintTool)i;
            var button = new RadioButton { Text = names[i], Appearance = Appearance.Button, TextAlign = ContentAlignment.MiddleCenter, Width = 105, Height = 34, Checked = i == 0 };
            button.CheckedChanged += (s, e) => { if (button.Checked) { canvas.FinishStroke(); canvas.Tool = tool; } };
            tools.Controls.Add(button);
        }
        var filled = new CheckBox { Text = "Filled Shape", Width = 110, Margin = new Padding(3, 12, 3, 3) };
        filled.CheckedChanged += (s, e) => canvas.Filled = filled.Checked;
        tools.Controls.Add(filled);
        tools.Controls.Add(new Label { Text = "Zoom", AutoSize = true, Margin = new Padding(3, 20, 3, 3) });
        var zoomStrip = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, AutoSize = false, Size = new Size(112, 30) };
        foreach (int level in zoomLevels) zoomBox.Items.Add((level * 100) + " %");
        zoomBox.SelectedIndex = 1;
        zoomBox.SelectedIndexChanged += (s, e) => { if (!updatingZoom && zoomBox.SelectedIndex >= 0) ChangeZoom(zoomLevels[zoomBox.SelectedIndex], CenterAnchor()); };
        zoomStrip.Items.Add(zoomBox); tools.Controls.Add(zoomStrip);
        tools.Controls.Add(new Label { Text = "Mouse wheel: zoom\nRight mouse button:\nbackground color\nEsc: cancel stroke", AutoSize = true, Margin = new Padding(3, 20, 3, 3) });
        var palette = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(6), WrapContents = false };
        for (byte i = 0; i < 16; i++)
        {
            byte index = i;
            var button = new Button { Width = 32, Height = 32, Margin = new Padding(1), BackColor = PaintCanvas.Palette.GetColor(i), FlatStyle = FlatStyle.Flat, TabStop = false };
            button.AccessibleName = "Color " + i;
            button.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) canvas.Foreground = index;
                else if (e.Button == MouseButtons.Right) canvas.Background = index;
                UpdateColors();
            };
            swatches[i] = button; palette.Controls.Add(button);
        }
        palette.Controls.Add(colors);
        var bar = new StatusStrip(); bar.Items.Add(status);
        viewport.Controls.Add(canvas);
        Controls.Add(viewport); Controls.Add(tools); Controls.Add(palette); Controls.Add(bar); Controls.Add(menu);
        canvas.Document = new PaintDocument(new PicImage(320, 200));
        canvas.Changed += (s, e) => UpdateState();
        canvas.ColorsChanged += (s, e) => UpdateColors();
        canvas.PointerMoved += p => { pointer = p; UpdateStatus(); };
        canvas.ZoomRequested += (delta, screen) => StepZoom(Math.Sign(delta), viewport.PointToClient(screen));
        FormClosing += (s, e) => { canvas.FinishStroke(); e.Cancel = !ConfirmDiscard(); };
        RefreshDocument(); UpdateColors();
    }
    private static ToolStripMenuItem MenuItem(string text, Keys shortcut, EventHandler action)
    { var item = new ToolStripMenuItem(text) { ShortcutKeys = shortcut }; item.Click += action; return item; }
    private Point CenterAnchor() { return new Point(viewport.ClientSize.Width / 2, viewport.ClientSize.Height / 2); }
    private void StepZoom(int direction, Point anchor)
    {
        int index = Array.IndexOf(zoomLevels, canvas.Zoom);
        ChangeZoom(zoomLevels[Math.Max(0, Math.Min(zoomLevels.Length - 1, index + direction))], anchor);
    }
    private void ChangeZoom(int zoom, Point anchor)
    {
        canvas.FinishStroke();
        Point scroll = viewport.AutoScrollPosition;
        double x = (anchor.X - scroll.X) / (double)canvas.Zoom, y = (anchor.Y - scroll.Y) / (double)canvas.Zoom;
        canvas.SetZoom(zoom);
        viewport.PerformLayout();
        viewport.AutoScrollPosition = new Point(Math.Max(0, (int)Math.Round(x * zoom - anchor.X)), Math.Max(0, (int)Math.Round(y * zoom - anchor.Y)));
        updatingZoom = true; zoomBox.SelectedIndex = Array.IndexOf(zoomLevels, zoom); updatingZoom = false;
        UpdateStatus();
    }
    private void UpdateColors()
    {
        for (int i = 0; i < swatches.Length; i++)
        {
            swatches[i].FlatAppearance.BorderSize = i == canvas.Foreground || i == canvas.Background ? 3 : 1;
            swatches[i].FlatAppearance.BorderColor = i == canvas.Foreground ? Color.DeepSkyBlue : i == canvas.Background ? Color.OrangeRed : Color.DimGray;
        }
        colors.Text = "Foreground: " + canvas.Foreground + "   Background: " + canvas.Background;
    }
    private void UpdateStatus()
    { status.Text = string.Format("{0} × {1}   |   X: {2}  Y: {3}   |   {4} %", canvas.Document.Image.Width, canvas.Document.Image.Height, pointer.X, pointer.Y, canvas.Zoom * 100); }
    private void UpdateState()
    {
        Text = (canvas.Document.IsDirty ? "* " : "") + (canvas.Document.FileName == null ? "Untitled" : Path.GetFileName(canvas.Document.FileName)) + " – AblPaint";
        undo.Enabled = canvas.Document.CanUndo; redo.Enabled = canvas.Document.CanRedo; UpdateStatus();
    }
    private void RefreshDocument() { canvas.RefreshImage(); UpdateState(); }
    private bool ConfirmDiscard()
    {
        if (!canvas.Document.IsDirty) return true;
        var answer = MessageBox.Show(this, "Do you want to save your changes?", "AblPaint", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return answer == DialogResult.No || (answer == DialogResult.Yes && SaveImage(false));
    }
    private void NewImage()
    {
        canvas.FinishStroke();
        using (var dialog = new Form { Text = "New Image", ClientSize = new Size(280, 150), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false })
        {
            var width = new NumericUpDown { Minimum = 1, Maximum = 640, Value = 320, Location = new Point(105, 15), Width = 140 };
            var height = new NumericUpDown { Minimum = 1, Maximum = 200, Value = 200, Location = new Point(105, 50), Width = 140 };
            var ok = new Button { Text = "Create", DialogResult = DialogResult.OK, Location = new Point(80, 105) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(170, 105) };
            dialog.Controls.AddRange(new Control[] { new Label { Text = "Width", Location = new Point(15, 18) }, width, new Label { Text = "Height", Location = new Point(15, 53) }, height, ok, cancel });
            dialog.AcceptButton = ok; dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) != DialogResult.OK || !ConfirmDiscard()) return;
            canvas.Document = new PaintDocument(new PicImage((int)width.Value, (int)height.Value));
            viewport.AutoScrollPosition = Point.Empty; pointer = Point.Empty; RefreshDocument();
        }
    }
    private void OpenImage()
    {
        canvas.FinishStroke();
        using (var dialog = new OpenFileDialog { Filter = "ABL Images (*.pic)|*.pic", Title = "Open Image" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                PicImage image;
                using (var stream = File.OpenRead(dialog.FileName)) image = PicFile.Read(stream);
                if (!ConfirmDiscard()) return;
                canvas.Document = new PaintDocument(image, dialog.FileName);
                viewport.AutoScrollPosition = Point.Empty; pointer = Point.Empty; RefreshDocument();
            }
            catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            { ShowError("Could not open the image", ex); }
        }
    }
    private bool SaveImage(bool saveAs)
    {
        canvas.FinishStroke();
        string path = canvas.Document.FileName;
        if (saveAs || path == null)
        {
            using (var dialog = new SaveFileDialog { Filter = "ABL Images (*.pic)|*.pic", DefaultExt = "pic", AddExtension = true, FileName = path == null ? "image.pic" : Path.GetFileName(path), Title = "Save Image" })
            { if (dialog.ShowDialog(this) != DialogResult.OK) return false; path = dialog.FileName; }
        }
        try
        { PicFile.Save(path, canvas.Document.Image); canvas.Document.MarkSaved(path); UpdateState(); return true; }
        catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
        { ShowError("Could not save the image", ex); return false; }
    }
    private void ShowError(string message, Exception ex)
    { MessageBox.Show(this, message + ".\n\n" + ex.Message, "AblPaint", MessageBoxButtons.OK, MessageBoxIcon.Error); }
}