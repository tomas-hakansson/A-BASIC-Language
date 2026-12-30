using AblPaint.Components;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AblPaint;

public partial class MainWindow : Form
{
    private readonly int[] _zoomLevels = [1, 2, 4, 8, 16, 32];
    private readonly Size[] _pixelRatios = [new(2, 1), new(1, 1), new(2, 3), new(1, 2)];
    private bool _updatingZoom;
    private Point _pointer;
    private Point? _panPreviousScreen;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void MainWindow_Load(object sender, EventArgs e)
    {
        // Document data is runtime state, not part of the designer layout.
        if (DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime || canvas.Document != null)
            return;
        
        canvas.Document = new PaintDocument(new PicImage(320, 200));
        pixelRatioBox.SelectedIndex = Array.IndexOf(_pixelRatios, canvas.PixelRatio);
        zoomBox.SelectedIndex = Array.IndexOf(_zoomLevels, canvas.Zoom);
        RefreshDocument();
        UpdateColors();
        UpdateSelectionControls();
    }

    private void NewMenuItem_Click(object sender, EventArgs e) =>
        NewImage();

    private void btnNew_Click(object sender, EventArgs e) =>
        NewMenuItem_Click(sender, e);

    private void OpenMenuItem_Click(object sender, EventArgs e) =>
        OpenImage();

    private void btnOpen_Click(object sender, EventArgs e) =>
        OpenMenuItem_Click(sender, e);

    private void SaveMenuItem_Click(object sender, EventArgs e) =>
        SaveImage(false);

    private void btnSave_Click(object sender, EventArgs e) =>
        SaveMenuItem_Click(sender, e);

    private void SaveAsMenuItem_Click(object sender, EventArgs e) =>
        SaveImage(true);

    private void ExitMenuItem_Click(object sender, EventArgs e) =>
        Close();
    
    private void UndoMenuItem_Click(object sender, EventArgs e)
    {
        if (canvas.Document == null)
            return;

        canvas.FinishStroke();
        canvas.Document.Undo();
        RefreshDocument();
    }

    private void btnUndo_Click(object sender, EventArgs e) =>
        UndoMenuItem_Click(sender, e);

    private void RedoMenuItem_Click(object sender, EventArgs e)
    {
        if (canvas.Document == null)
            return;

        canvas.FinishStroke();
        canvas.Document.Redo();
        RefreshDocument();
    }

    private void btnRedo_Click(object sender, EventArgs e) =>
        RedoMenuItem_Click(sender, e);

    private void GridMenuItem_CheckedChanged(object sender, EventArgs e)
    {
        canvas.Grid = gridMenuItem.Checked;
        canvas.Invalidate();
    }

    private void ZoomInMenuItem_Click(object sender, EventArgs e) =>
        StepZoom(1, CenterAnchor());

    private void toolStripButton1_Click(object sender, EventArgs e) =>
        ZoomInMenuItem_Click(sender, e);

    private void ZoomOutMenuItem_Click(object sender, EventArgs e) =>
        StepZoom(-1, CenterAnchor());

    private void btnZoomOut_Click(object sender, EventArgs e) =>
        ZoomOutMenuItem_Click(sender, e);

    private void ToolButton_CheckedChanged(object sender, EventArgs e)
    {
        var button = (RadioButton)sender;

        if (!button.Checked)
            return;
        
        canvas.FinishStroke();
        canvas.Tool = (PaintTool)Enum.Parse(typeof(PaintTool), (string)button.Tag);
        filledCheckBox.Enabled = canvas.Tool is PaintTool.Rectangle or PaintTool.Ellipse;
        EndPan();
        viewport.Cursor = canvas.Tool == PaintTool.Hand ? Cursors.Hand : Cursors.Default;
        UpdateSelectionControls();
    }

    private void CopyMenuItem_Click(object sender, EventArgs e) => canvas.CopySelection();

    private void CutMenuItem_Click(object sender, EventArgs e) => canvas.CutSelection();

    private void DeleteSelectionMenuItem_Click(object sender, EventArgs e) => canvas.DeleteSelection();

    private void PasteMenuItem_Click(object sender, EventArgs e)
    {
        canvas.FinishStroke();
        if (canvas.HasBrush)
        {
            stampButton.Checked = true;
            canvas.Focus();
        }
    }

    private void SelectAllMenuItem_Click(object sender, EventArgs e)
    {
        selectButton.Checked = true;
        canvas.SelectAll();
        canvas.Focus();
    }

    private void DeselectMenuItem_Click(object sender, EventArgs e) => canvas.Deselect();

    private void TransparentStampCheckBox_CheckedChanged(object sender, EventArgs e) =>
        canvas.TransparentStamp = transparentStampCheckBox.Checked;

    private void Canvas_SelectionStateChanged(object sender, EventArgs e)
    {
        if (canvas.Tool == PaintTool.Select)
            selectButton.Checked = true;
        UpdateSelectionControls();
    }

    private void UpdateSelectionControls()
    {
        var selected = canvas.Document != null && !canvas.Selection.IsEmpty;
        cutMenuItem.Enabled = selected;
        copyMenuItem.Enabled = selected;
        deleteSelectionMenuItem.Enabled = selected;
        deselectMenuItem.Enabled = selected;
        pasteMenuItem.Enabled = canvas.HasBrush;
        stampButton.Enabled = canvas.HasBrush;
        transparentStampCheckBox.Enabled = canvas.Tool == PaintTool.Stamp;
        selectionHelpLabel.Visible = canvas.Tool is PaintTool.Select or PaintTool.Stamp;
        UpdateStatus();
    }

    private void PaintSurface_MouseDown(object sender, MouseEventArgs e)
    {
        if (canvas.Tool != PaintTool.Hand || canvas.Document == null || e.Button != MouseButtons.Left)
            return;

        if (canvas.Width <= viewport.ClientSize.Width && canvas.Height <= viewport.ClientSize.Height)
            return;

        _panPreviousScreen = ((Control)sender).PointToScreen(e.Location);
        viewport.Capture = true;
    }

    private void PaintSurface_MouseMove(object sender, MouseEventArgs e)
    {
        if (_panPreviousScreen is not { } previous)
            return;

        var current = ((Control)sender).PointToScreen(e.Location);
        var scroll = viewport.AutoScrollPosition;
        var maxX = Math.Max(0, canvas.Width - viewport.ClientSize.Width);
        var maxY = Math.Max(0, canvas.Height - viewport.ClientSize.Height);
        viewport.AutoScrollPosition = new Point(
            Math.Max(0, Math.Min(maxX, -scroll.X + previous.X - current.X)),
            Math.Max(0, Math.Min(maxY, -scroll.Y + previous.Y - current.Y)));
        _panPreviousScreen = current;
    }

    private void PaintSurface_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            EndPan();
    }

    private void Viewport_MouseCaptureChanged(object sender, EventArgs e)
    {
        if (!viewport.Capture)
            EndPan();
    }

    private void EndPan()
    {
        if (!_panPreviousScreen.HasValue)
            return;

        _panPreviousScreen = null;
        viewport.Capture = false;
    }

    private void FilledCheckBox_CheckedChanged(object sender, EventArgs e)
    {
        canvas.Filled = filledCheckBox.Checked;
    }

    private void ZoomBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (canvas.Document == null || _updatingZoom || zoomBox.SelectedIndex < 0)
            return;

        if (zoomBox.SelectedIndex == _zoomLevels.Length)
            ChangeView(canvas.Zoom, canvas.PixelRatio, CenterAnchor(), fit: true);
        else
            ChangeZoom(_zoomLevels[zoomBox.SelectedIndex], CenterAnchor());
    }

    private void PixelRatioBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (canvas.Document != null && pixelRatioBox.SelectedIndex >= 0)
            ChangeView(canvas.Zoom, _pixelRatios[pixelRatioBox.SelectedIndex], CenterAnchor(), canvas.FitsWindow);
    }

    private void Viewport_SizeChanged(object sender, EventArgs e)
    {
        if (canvas.Document != null && canvas.FitsWindow && !_updatingZoom)
            ChangeView(canvas.Zoom, canvas.PixelRatio, Point.Empty, fit: true);
    }

    private void PaletteButton_MouseDown(object sender, MouseEventArgs e)
    {
        var index = byte.Parse((string)((Button)sender).Tag, System.Globalization.CultureInfo.InvariantCulture);
        
        if (e.Button == MouseButtons.Left)
            canvas.Foreground = index;
        else if (e.Button == MouseButtons.Right)
            canvas.Background = index;
        
        UpdateColors();
    }

    private void Canvas_Changed(object sender, EventArgs e)
    {
        UpdateState();
    }

    private void Canvas_ColorsChanged(object sender, EventArgs e)
    {
        UpdateColors();
    }

    private void Canvas_PointerMoved(Point point)
    {
        _pointer = point;
        UpdateStatus();
    }
    
    private void PaintSurface_ZoomRequested(int delta, Point screen)
    {
        if (canvas.Document == null)
            return;

        StepZoom(Math.Sign(delta), viewport.PointToClient(screen));
    }

    private void MainWindow_FormClosing(object sender, FormClosingEventArgs e)
    {
        canvas.FinishStroke();
        e.Cancel = canvas.Document != null && !ConfirmDiscard();
    }

    private Point CenterAnchor() =>
        new(viewport.ClientSize.Width / 2, viewport.ClientSize.Height / 2);
    
    private void StepZoom(int direction, Point anchor)
    {
        if (direction == 0)
            return;

        if (canvas.FitsWindow)
        {
            var zoom = direction > 0
                ? Array.Find(_zoomLevels, level => level > canvas.ViewScale)
                : Array.FindLast(_zoomLevels, level => level < canvas.ViewScale);

            if (zoom != 0)
                ChangeZoom(zoom, anchor);

            return;
        }

        var index = Array.IndexOf(_zoomLevels, canvas.Zoom);
        ChangeZoom(_zoomLevels[Math.Max(0, Math.Min(_zoomLevels.Length - 1, index + direction))], anchor);
    }

    private void ChangeZoom(int zoom, Point anchor) =>
        ChangeView(zoom, canvas.PixelRatio, anchor, fit: false);

    private void ChangeView(int zoom, Size ratio, Point anchor, bool fit)
    {
        if (canvas.Document == null || _updatingZoom)
            return;

        _updatingZoom = true;

        try
        {
            EndPan();
            canvas.FinishStroke();
            var x = (anchor.X - canvas.Left) / (double)Math.Max(1, canvas.Width);
            var y = (anchor.Y - canvas.Top) / (double)Math.Max(1, canvas.Height);
            // The borderless viewport's outer size is the area available once scrollbars disappear.
            canvas.SetView(zoom, ratio, fit ? viewport.Size : null);
            viewport.PerformLayout();

            viewport.AutoScrollPosition = fit
                ? Point.Empty
                : new Point(Math.Max(0, (int)Math.Round(x * canvas.Width - anchor.X)), Math.Max(0, (int)Math.Round(y * canvas.Height - anchor.Y)));
            
            zoomBox.SelectedIndex = fit ? _zoomLevels.Length : Array.IndexOf(_zoomLevels, zoom);
        }
        finally
        {
            _updatingZoom = false;
        }

        UpdateStatus();
    }

    private void UpdateColors()
    {
        foreach (Control control in palettePanel.Controls)
        {
            if (control is not Button button)
                continue;
            
            var index = byte.Parse((string)button.Tag, System.Globalization.CultureInfo.InvariantCulture);
            button.FlatAppearance.BorderSize = index == canvas.Foreground || index == canvas.Background ? 3 : 1;
            button.FlatAppearance.BorderColor = index == canvas.Foreground ? Color.DeepSkyBlue : index == canvas.Background ? Color.OrangeRed : Color.DimGray;
        }

        colors.Text = $@"Foreground: {canvas.Foreground}   Background: {canvas.Background}";
    }

    private void UpdateStatus()
    {
        if (canvas.Document == null)
        {
            status.Text = @"No image loaded";
            return;
        }

        var zoomValue = canvas.Zoom * 100;
        var zoom = canvas.FitsWindow ? "Fit to Window" : $"{zoomValue} %";
        var w = canvas.Document.Image.Width;
        var h = canvas.Document.Image.Height;
        var rw = canvas.PixelRatio.Width;
        var rh = canvas.PixelRatio.Height;
        status.Text = $@"{w} × {h}   |   X: {_pointer.X}  Y: {_pointer.Y}   |   {rw}:{rh}   |   {zoom}";
        if (canvas.Tool == PaintTool.Stamp && canvas.HasBrush)
            status.Text += $"   |   Stamp {canvas.BrushSize.Width} × {canvas.BrushSize.Height}";
        else if (!canvas.Selection.IsEmpty)
            status.Text += $"   |   Selection {canvas.Selection.Width} × {canvas.Selection.Height}";
    }
    
    private void UpdateState()
    {
        if (canvas.Document == null)
            return;

        Text = $@"ABL Paint - {(canvas.Document.FileName == null ? "Untitled" : Path.GetFileName(canvas.Document.FileName))}{(canvas.Document.IsDirty ? "* " : "")}";
        undo.Enabled = canvas.Document.CanUndo; redo.Enabled = canvas.Document.CanRedo; UpdateStatus();
    }

    private void RefreshDocument()
    {
        canvas.RefreshImage();
        UpdateState();
    }

    private bool ConfirmDiscard()
    {
        if (canvas.Document == null)
            return true;

        if (!canvas.Document.IsDirty)
            return true;

        var answer = MessageBox.Show(this, @"Do you want to save your changes?", @"Exit ABL Paint", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

        return answer == DialogResult.No || (answer == DialogResult.Yes && SaveImage(false));
    }
    private void NewImage()
    {
        canvas.FinishStroke();
        using var dialog = new NewImageDialog();

        if (dialog.ShowDialog(this) != DialogResult.OK || !ConfirmDiscard())
            return;
        
        canvas.Document = new PaintDocument(new PicImage(dialog.ImageWidth, dialog.ImageHeight));
        viewport.AutoScrollPosition = Point.Empty; _pointer = Point.Empty; RefreshDocument();
    }

    private void OpenImage()
    {
        canvas.FinishStroke();

        var path = canvas.Document?.FileName;

        if (path == null)
        {
            using var x = new SuggestPathDialog();
            x.Text = @"Open image";

            if (x.ShowDialog(this) != DialogResult.OK)
                return;

            if (x is { SelectionType: PathSelectionType.Selected, SelectedPath: not null })
                openImageDialog.InitialDirectory = x.SelectedPath.FullName;
        }

        if (openImageDialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            PicImage image;
            using (var stream = File.OpenRead(openImageDialog.FileName)) image = PicFile.Read(stream);

            if (!ConfirmDiscard())
                return;
            
            canvas.Document = new PaintDocument(image, openImageDialog.FileName);
            viewport.AutoScrollPosition = Point.Empty;
            _pointer = Point.Empty;
            RefreshDocument();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            ShowError("Could not open the image", ex);
        }
    }

    private bool SaveImage(bool saveAs)
    {
        if (canvas.Document == null)
            return false;

        canvas.FinishStroke();
        var path = canvas.Document.FileName;

        if (saveAs || path == null)
        {
            if (path == null)
            {
                using var x = new SuggestPathDialog();
                x.Text = @"Save image";

                if (x.ShowDialog(this) != DialogResult.OK)
                    return false;

                if (x is { SelectionType: PathSelectionType.Selected, SelectedPath: not null })
                    path = Path.Combine(x.SelectedPath.FullName, "image.pic");
            }
            
            var dialog = saveImageDialog;

            if (string.IsNullOrWhiteSpace(path))
            {
                dialog.FileName = Path.GetFileName("image.pic");
            }
            else
            {
                var fi = new FileInfo(path);
                dialog.InitialDirectory = fi.DirectoryName;
                dialog.FileName = fi.Name;
            }

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return false;

            path = dialog.FileName;
        }

        try
        {
            PicFile.Save(path!, canvas.Document.Image);
            canvas.Document.MarkSaved(path!);
            UpdateState();
            return true;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            ShowError("Could not save the image", ex); return false;
        }
    }

    private void ShowError(string message, Exception ex)
    {
        MessageBox.Show(this, $@"{message}.

{ex.Message}", @"ABL Paint", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
    {
        var asm = Assembly.GetExecutingAssembly();
        var vInfo = FileVersionInfo.GetVersionInfo(asm.Location);
        var v = vInfo.ProductVersion!.Split('.', '+');
        var version = $"{v[0]}.{v[1]}";
        MessageBox.Show($@"ABL Paint version {version} by Anders Hesselbom. Icon by Vincent Le Moign.", @"About ABL Paint", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void btnAbout_Click(object sender, EventArgs e) =>
        aboutToolStripMenuItem_Click(sender, e);

    private void exportToolStripMenuItem_Click(object sender, EventArgs e)
    {
        var document = canvas.Document;

        if (document == null)
            return;

        canvas.FinishStroke();

        exportImageDialog.FileName = document.FileName == null
            ? "image.png"
            : Path.ChangeExtension(Path.GetFileName(document.FileName), ".png");

        if (exportImageDialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var image = document.Image;
            using var bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format24bppRgb);

            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    bitmap.SetPixel(x, y, PaintCanvas.Palette.GetColor(image.Pixels[y * image.Width + x]));
                }
            }

            bitmap.Save(exportImageDialog.FileName, ImageFormat.Png);
        }
        catch (Exception ex) when (ex is ExternalException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            ShowError("Could not export the image", ex);
        }
    }

    private void importToolStripMenuItem_Click(object sender, EventArgs e)
    {
        canvas.FinishStroke();

        using var importRatioDialog = new ImportRatioDialog();
        importRatioDialog.Ratio = Array.IndexOf(_pixelRatios, canvas.PixelRatio) switch
        {
            0 => Ratio.Ratio2_1,
            1 => Ratio.Ratio1_1,
            2 => Ratio.Ratio2_3,
            3 => Ratio.Ratio1_2,
            _ => throw new ArgumentOutOfRangeException()
        };

        if (importRatioDialog.ShowDialog(this) != DialogResult.OK)
            return;

        var ratioIndex = (int)importRatioDialog.Ratio;
        var ratio = _pixelRatios[ratioIndex];
        var maximumSize = new Size(importRatioDialog.MaximumWidth, importRatioDialog.MaximumHeight);

        if (importImageDialog.ShowDialog(this) != DialogResult.OK)
            return;

        PicImage image;

        try
        {
            using var stream = File.OpenRead(importImageDialog.FileName);
            image = ImageImport.Read(stream, PaintCanvas.Palette.GetColor(canvas.Background), ratio, maximumSize);
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or InvalidDataException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            ShowError("Could not import the image", ex);
            return;
        }

        if (!ConfirmDiscard())
            return;

        canvas.Document = new PaintDocument(image, unsaved: true);
        pixelRatioBox.SelectedIndex = ratioIndex;
        viewport.AutoScrollPosition = Point.Empty;
        _pointer = Point.Empty;
        RefreshDocument();
    }
}
