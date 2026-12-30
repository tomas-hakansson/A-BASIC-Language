namespace AblPaint
{
    partial class MainWindow
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                exportImageDialog?.Dispose();
                importImageDialog?.Dispose();
            }

            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainWindow));
            this.openImageDialog = new System.Windows.Forms.OpenFileDialog();
            this.saveImageDialog = new System.Windows.Forms.SaveFileDialog();
            this.exportImageDialog = new System.Windows.Forms.SaveFileDialog();
            this.importImageDialog = new System.Windows.Forms.OpenFileDialog();
            this.menuStrip = new System.Windows.Forms.MenuStrip();
            this.fileMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.newMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.openMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.saveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.saveAsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.fileSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.exportToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.importToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem1 = new System.Windows.Forms.ToolStripSeparator();
            this.exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.editMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.undo = new System.Windows.Forms.ToolStripMenuItem();
            this.redo = new System.Windows.Forms.ToolStripMenuItem();
            this.selectionSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.cutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.copyMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.pasteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.deleteSelectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.selectAllMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.deselectMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.viewMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.gridMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.zoomInMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.zoomOutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aboutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolsPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.pencilButton = new System.Windows.Forms.RadioButton();
            this.eraserButton = new System.Windows.Forms.RadioButton();
            this.fillButton = new System.Windows.Forms.RadioButton();
            this.pickerButton = new System.Windows.Forms.RadioButton();
            this.lineButton = new System.Windows.Forms.RadioButton();
            this.rectangleButton = new System.Windows.Forms.RadioButton();
            this.ellipseButton = new System.Windows.Forms.RadioButton();
            this.selectButton = new System.Windows.Forms.RadioButton();
            this.stampButton = new System.Windows.Forms.RadioButton();
            this.transparentStampCheckBox = new System.Windows.Forms.CheckBox();
            this.selectionHelpLabel = new System.Windows.Forms.Label();
            this.filledCheckBox = new System.Windows.Forms.CheckBox();
            this.zoomLabel = new System.Windows.Forms.Label();
            this.zoomBox = new System.Windows.Forms.ComboBox();
            this.pixelRatioLabel = new System.Windows.Forms.Label();
            this.pixelRatioBox = new System.Windows.Forms.ComboBox();
            this.palettePanel = new System.Windows.Forms.FlowLayoutPanel();
            this.color0Button = new System.Windows.Forms.Button();
            this.color1Button = new System.Windows.Forms.Button();
            this.color2Button = new System.Windows.Forms.Button();
            this.color3Button = new System.Windows.Forms.Button();
            this.color4Button = new System.Windows.Forms.Button();
            this.color5Button = new System.Windows.Forms.Button();
            this.color6Button = new System.Windows.Forms.Button();
            this.color7Button = new System.Windows.Forms.Button();
            this.color8Button = new System.Windows.Forms.Button();
            this.color9Button = new System.Windows.Forms.Button();
            this.color10Button = new System.Windows.Forms.Button();
            this.color11Button = new System.Windows.Forms.Button();
            this.color12Button = new System.Windows.Forms.Button();
            this.color13Button = new System.Windows.Forms.Button();
            this.color14Button = new System.Windows.Forms.Button();
            this.color15Button = new System.Windows.Forms.Button();
            this.colors = new System.Windows.Forms.Label();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.status = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStrip1 = new System.Windows.Forms.ToolStrip();
            this.btnNew = new System.Windows.Forms.ToolStripButton();
            this.btnOpen = new System.Windows.Forms.ToolStripButton();
            this.btnSave = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.btnUndo = new System.Windows.Forms.ToolStripButton();
            this.btnRedo = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator3 = new System.Windows.Forms.ToolStripSeparator();
            this.toolStripButton1 = new System.Windows.Forms.ToolStripButton();
            this.btnZoomOut = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.btnAbout = new System.Windows.Forms.ToolStripButton();
            this.viewport = new AblPaint.PaintViewport();
            this.canvas = new AblPaint.PaintCanvas();
            this.radioHand = new System.Windows.Forms.RadioButton();
            this.menuStrip.SuspendLayout();
            this.toolsPanel.SuspendLayout();
            this.palettePanel.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.toolStrip1.SuspendLayout();
            this.viewport.SuspendLayout();
            this.SuspendLayout();
            // 
            // openImageDialog
            // 
            this.openImageDialog.Filter = "ABL Images (*.pic)|*.pic";
            this.openImageDialog.Title = "Open Image";
            // 
            // saveImageDialog
            // 
            this.saveImageDialog.DefaultExt = "pic";
            this.saveImageDialog.FileName = "image.pic";
            this.saveImageDialog.Filter = "ABL Images (*.pic)|*.pic";
            this.saveImageDialog.Title = "Save Image";
            // 
            // exportImageDialog
            // 
            this.exportImageDialog.DefaultExt = "png";
            this.exportImageDialog.Filter = "PNG Images (*.png)|*.png";
            this.exportImageDialog.RestoreDirectory = true;
            this.exportImageDialog.Title = "Export PNG";
            // 
            // importImageDialog
            // 
            this.importImageDialog.Filter = "PNG and JPEG Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg";
            this.importImageDialog.RestoreDirectory = true;
            this.importImageDialog.Title = "Import Image";
            // 
            // menuStrip
            // 
            this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileMenuItem,
            this.editMenuItem,
            this.viewMenuItem,
            this.helpToolStripMenuItem});
            this.menuStrip.Location = new System.Drawing.Point(0, 0);
            this.menuStrip.Name = "menuStrip";
            this.menuStrip.Size = new System.Drawing.Size(1100, 24);
            this.menuStrip.TabIndex = 0;
            // 
            // fileMenuItem
            // 
            this.fileMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.newMenuItem,
            this.openMenuItem,
            this.saveMenuItem,
            this.saveAsMenuItem,
            this.fileSeparator,
            this.exportToolStripMenuItem,
            this.importToolStripMenuItem,
            this.toolStripMenuItem1,
            this.exitMenuItem});
            this.fileMenuItem.Name = "fileMenuItem";
            this.fileMenuItem.Size = new System.Drawing.Size(37, 20);
            this.fileMenuItem.Text = "File";
            // 
            // newMenuItem
            // 
            this.newMenuItem.Image = global::AblPaint.Properties.Resources.NewDocumentHS;
            this.newMenuItem.Name = "newMenuItem";
            this.newMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N)));
            this.newMenuItem.Size = new System.Drawing.Size(195, 22);
            this.newMenuItem.Text = "New…";
            this.newMenuItem.Click += new System.EventHandler(this.NewMenuItem_Click);
            // 
            // openMenuItem
            // 
            this.openMenuItem.Image = global::AblPaint.Properties.Resources.openHS;
            this.openMenuItem.Name = "openMenuItem";
            this.openMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O)));
            this.openMenuItem.Size = new System.Drawing.Size(195, 22);
            this.openMenuItem.Text = "Open…";
            this.openMenuItem.Click += new System.EventHandler(this.OpenMenuItem_Click);
            // 
            // saveMenuItem
            // 
            this.saveMenuItem.Image = global::AblPaint.Properties.Resources.saveHS;
            this.saveMenuItem.Name = "saveMenuItem";
            this.saveMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S)));
            this.saveMenuItem.Size = new System.Drawing.Size(195, 22);
            this.saveMenuItem.Text = "Save";
            this.saveMenuItem.Click += new System.EventHandler(this.SaveMenuItem_Click);
            // 
            // saveAsMenuItem
            // 
            this.saveAsMenuItem.Image = global::AblPaint.Properties.Resources.SaveAsWebPageHS;
            this.saveAsMenuItem.Name = "saveAsMenuItem";
            this.saveAsMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)(((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift) 
            | System.Windows.Forms.Keys.S)));
            this.saveAsMenuItem.Size = new System.Drawing.Size(195, 22);
            this.saveAsMenuItem.Text = "Save As…";
            this.saveAsMenuItem.Click += new System.EventHandler(this.SaveAsMenuItem_Click);
            // 
            // fileSeparator
            // 
            this.fileSeparator.Name = "fileSeparator";
            this.fileSeparator.Size = new System.Drawing.Size(192, 6);
            // 
            // exportToolStripMenuItem
            // 
            this.exportToolStripMenuItem.Name = "exportToolStripMenuItem";
            this.exportToolStripMenuItem.Size = new System.Drawing.Size(195, 22);
            this.exportToolStripMenuItem.Text = "Export...";
            this.exportToolStripMenuItem.Click += new System.EventHandler(this.exportToolStripMenuItem_Click);
            // 
            // importToolStripMenuItem
            // 
            this.importToolStripMenuItem.Name = "importToolStripMenuItem";
            this.importToolStripMenuItem.Size = new System.Drawing.Size(195, 22);
            this.importToolStripMenuItem.Text = "Import...";
            this.importToolStripMenuItem.Click += new System.EventHandler(this.importToolStripMenuItem_Click);
            // 
            // toolStripMenuItem1
            // 
            this.toolStripMenuItem1.Name = "toolStripMenuItem1";
            this.toolStripMenuItem1.Size = new System.Drawing.Size(192, 6);
            // 
            // exitMenuItem
            // 
            this.exitMenuItem.Name = "exitMenuItem";
            this.exitMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F4)));
            this.exitMenuItem.Size = new System.Drawing.Size(195, 22);
            this.exitMenuItem.Text = "Exit";
            this.exitMenuItem.Click += new System.EventHandler(this.ExitMenuItem_Click);
            // 
            // editMenuItem
            // 
            this.editMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.undo,
            this.redo,
            this.selectionSeparator,
            this.cutMenuItem,
            this.copyMenuItem,
            this.pasteMenuItem,
            this.deleteSelectionMenuItem,
            this.selectAllMenuItem,
            this.deselectMenuItem});
            this.editMenuItem.Name = "editMenuItem";
            this.editMenuItem.Size = new System.Drawing.Size(39, 20);
            this.editMenuItem.Text = "Edit";
            //
            // selection commands
            //
            this.selectionSeparator.Name = "selectionSeparator";
            this.cutMenuItem.Enabled = false;
            this.cutMenuItem.Name = "cutMenuItem";
            this.cutMenuItem.Text = "Cut";
            this.cutMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.X;
            this.cutMenuItem.Click += new System.EventHandler(this.CutMenuItem_Click);
            this.copyMenuItem.Enabled = false;
            this.copyMenuItem.Name = "copyMenuItem";
            this.copyMenuItem.Text = "Copy";
            this.copyMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C;
            this.copyMenuItem.Click += new System.EventHandler(this.CopyMenuItem_Click);
            this.pasteMenuItem.Enabled = false;
            this.pasteMenuItem.Name = "pasteMenuItem";
            this.pasteMenuItem.Text = "Paste as Stamp";
            this.pasteMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V;
            this.pasteMenuItem.Click += new System.EventHandler(this.PasteMenuItem_Click);
            this.deleteSelectionMenuItem.Enabled = false;
            this.deleteSelectionMenuItem.Name = "deleteSelectionMenuItem";
            this.deleteSelectionMenuItem.Text = "Clear Selection";
            this.deleteSelectionMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Delete;
            this.deleteSelectionMenuItem.Click += new System.EventHandler(this.DeleteSelectionMenuItem_Click);
            this.selectAllMenuItem.Name = "selectAllMenuItem";
            this.selectAllMenuItem.Text = "Select All";
            this.selectAllMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.A;
            this.selectAllMenuItem.Click += new System.EventHandler(this.SelectAllMenuItem_Click);
            this.deselectMenuItem.Enabled = false;
            this.deselectMenuItem.Name = "deselectMenuItem";
            this.deselectMenuItem.Text = "Deselect";
            this.deselectMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.A;
            this.deselectMenuItem.Click += new System.EventHandler(this.DeselectMenuItem_Click);
            // 
            // undo
            // 
            this.undo.Enabled = false;
            this.undo.Image = global::AblPaint.Properties.Resources._112_ArrowReturnLeft_Blue_16x16_72;
            this.undo.Name = "undo";
            this.undo.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z)));
            this.undo.Size = new System.Drawing.Size(144, 22);
            this.undo.Text = "Undo";
            this.undo.Click += new System.EventHandler(this.UndoMenuItem_Click);
            // 
            // redo
            // 
            this.redo.Enabled = false;
            this.redo.Image = global::AblPaint.Properties.Resources._112_ArrowReturnRight_Blue_16x16_72;
            this.redo.Name = "redo";
            this.redo.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y)));
            this.redo.Size = new System.Drawing.Size(144, 22);
            this.redo.Text = "Redo";
            this.redo.Click += new System.EventHandler(this.RedoMenuItem_Click);
            // 
            // viewMenuItem
            // 
            this.viewMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.gridMenuItem,
            this.zoomInMenuItem,
            this.zoomOutMenuItem});
            this.viewMenuItem.Name = "viewMenuItem";
            this.viewMenuItem.Size = new System.Drawing.Size(44, 20);
            this.viewMenuItem.Text = "View";
            // 
            // gridMenuItem
            // 
            this.gridMenuItem.CheckOnClick = true;
            this.gridMenuItem.Name = "gridMenuItem";
            this.gridMenuItem.Size = new System.Drawing.Size(222, 22);
            this.gridMenuItem.Text = "Pixel Grid (800% and above)";
            this.gridMenuItem.CheckedChanged += new System.EventHandler(this.GridMenuItem_CheckedChanged);
            // 
            // zoomInMenuItem
            // 
            this.zoomInMenuItem.Image = global::AblPaint.Properties.Resources.ZoomInHS;
            this.zoomInMenuItem.Name = "zoomInMenuItem";
            this.zoomInMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Oemplus)));
            this.zoomInMenuItem.Size = new System.Drawing.Size(222, 22);
            this.zoomInMenuItem.Text = "Zoom In";
            this.zoomInMenuItem.Click += new System.EventHandler(this.ZoomInMenuItem_Click);
            // 
            // zoomOutMenuItem
            // 
            this.zoomOutMenuItem.Image = global::AblPaint.Properties.Resources.ZoomOutHS;
            this.zoomOutMenuItem.Name = "zoomOutMenuItem";
            this.zoomOutMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.OemMinus)));
            this.zoomOutMenuItem.Size = new System.Drawing.Size(222, 22);
            this.zoomOutMenuItem.Text = "Zoom Out";
            this.zoomOutMenuItem.Click += new System.EventHandler(this.ZoomOutMenuItem_Click);
            // 
            // helpToolStripMenuItem
            // 
            this.helpToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.aboutToolStripMenuItem});
            this.helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            this.helpToolStripMenuItem.Size = new System.Drawing.Size(44, 20);
            this.helpToolStripMenuItem.Text = "&Help";
            // 
            // aboutToolStripMenuItem
            // 
            this.aboutToolStripMenuItem.Image = global::AblPaint.Properties.Resources.Help;
            this.aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            this.aboutToolStripMenuItem.Size = new System.Drawing.Size(116, 22);
            this.aboutToolStripMenuItem.Text = "About...";
            this.aboutToolStripMenuItem.Click += new System.EventHandler(this.aboutToolStripMenuItem_Click);
            // 
            // toolsPanel
            // 
            this.toolsPanel.AutoScroll = true;
            this.toolsPanel.Controls.Add(this.radioHand);
            this.toolsPanel.Controls.Add(this.selectButton);
            this.toolsPanel.Controls.Add(this.stampButton);
            this.toolsPanel.Controls.Add(this.pencilButton);
            this.toolsPanel.Controls.Add(this.eraserButton);
            this.toolsPanel.Controls.Add(this.fillButton);
            this.toolsPanel.Controls.Add(this.pickerButton);
            this.toolsPanel.Controls.Add(this.lineButton);
            this.toolsPanel.Controls.Add(this.rectangleButton);
            this.toolsPanel.Controls.Add(this.ellipseButton);
            this.toolsPanel.Controls.Add(this.filledCheckBox);
            this.toolsPanel.Controls.Add(this.transparentStampCheckBox);
            this.toolsPanel.Controls.Add(this.zoomLabel);
            this.toolsPanel.Controls.Add(this.zoomBox);
            this.toolsPanel.Controls.Add(this.pixelRatioLabel);
            this.toolsPanel.Controls.Add(this.pixelRatioBox);
            this.toolsPanel.Controls.Add(this.selectionHelpLabel);
            this.toolsPanel.Dock = System.Windows.Forms.DockStyle.Left;
            this.toolsPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.toolsPanel.Location = new System.Drawing.Point(0, 49);
            this.toolsPanel.Margin = new System.Windows.Forms.Padding(2, 2, 0, 0);
            this.toolsPanel.Name = "toolsPanel";
            this.toolsPanel.Padding = new System.Windows.Forms.Padding(2, 2, 1, 1);
            this.toolsPanel.Size = new System.Drawing.Size(118, 583);
            this.toolsPanel.TabIndex = 2;
            this.toolsPanel.WrapContents = false;
            //
            // selectButton
            //
            this.selectButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.selectButton.Location = new System.Drawing.Point(5, 38);
            this.selectButton.Name = "selectButton";
            this.selectButton.Size = new System.Drawing.Size(87, 27);
            this.selectButton.TabIndex = 12;
            this.selectButton.Tag = "Select";
            this.selectButton.Text = "Select";
            this.selectButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.selectButton.UseVisualStyleBackColor = true;
            this.selectButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            //
            // stampButton
            //
            this.stampButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.stampButton.Enabled = false;
            this.stampButton.Location = new System.Drawing.Point(5, 71);
            this.stampButton.Name = "stampButton";
            this.stampButton.Size = new System.Drawing.Size(87, 27);
            this.stampButton.TabIndex = 13;
            this.stampButton.Tag = "Stamp";
            this.stampButton.Text = "Stamp";
            this.stampButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.stampButton.UseVisualStyleBackColor = true;
            this.stampButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            //
            // transparentStampCheckBox
            //
            this.transparentStampCheckBox.AutoSize = true;
            this.transparentStampCheckBox.Checked = true;
            this.transparentStampCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            this.transparentStampCheckBox.Enabled = false;
            this.transparentStampCheckBox.Margin = new System.Windows.Forms.Padding(3, 6, 3, 3);
            this.transparentStampCheckBox.Name = "transparentStampCheckBox";
            this.transparentStampCheckBox.TabIndex = 14;
            this.transparentStampCheckBox.Text = "Transparent";
            this.transparentStampCheckBox.UseVisualStyleBackColor = true;
            this.transparentStampCheckBox.CheckedChanged += new System.EventHandler(this.TransparentStampCheckBox_CheckedChanged);
            //
            // selectionHelpLabel
            //
            this.selectionHelpLabel.AutoSize = true;
            this.selectionHelpLabel.Margin = new System.Windows.Forms.Padding(3, 10, 3, 3);
            this.selectionHelpLabel.MaximumSize = new System.Drawing.Size(87, 0);
            this.selectionHelpLabel.Name = "selectionHelpLabel";
            this.selectionHelpLabel.TabIndex = 15;
            this.selectionHelpLabel.Text = "Drag to select.\r\nCtrl+C / Ctrl+X\r\nCtrl+V to stamp.\r\nEsc to cancel.";
            this.selectionHelpLabel.Visible = false;
            // 
            // pencilButton
            // 
            this.pencilButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.pencilButton.Checked = true;
            this.pencilButton.Location = new System.Drawing.Point(5, 38);
            this.pencilButton.Name = "pencilButton";
            this.pencilButton.Size = new System.Drawing.Size(87, 27);
            this.pencilButton.TabIndex = 1;
            this.pencilButton.Tag = "Pencil";
            this.pencilButton.Text = "Pencil";
            this.pencilButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.pencilButton.UseVisualStyleBackColor = true;
            this.pencilButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // eraserButton
            // 
            this.eraserButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.eraserButton.Location = new System.Drawing.Point(5, 71);
            this.eraserButton.Name = "eraserButton";
            this.eraserButton.Size = new System.Drawing.Size(87, 26);
            this.eraserButton.TabIndex = 2;
            this.eraserButton.Tag = "Eraser";
            this.eraserButton.Text = "Eraser";
            this.eraserButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.eraserButton.UseVisualStyleBackColor = true;
            this.eraserButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // fillButton
            // 
            this.fillButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.fillButton.Location = new System.Drawing.Point(5, 103);
            this.fillButton.Name = "fillButton";
            this.fillButton.Size = new System.Drawing.Size(87, 26);
            this.fillButton.TabIndex = 3;
            this.fillButton.Tag = "Fill";
            this.fillButton.Text = "Fill";
            this.fillButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.fillButton.UseVisualStyleBackColor = true;
            this.fillButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // pickerButton
            // 
            this.pickerButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.pickerButton.Location = new System.Drawing.Point(5, 135);
            this.pickerButton.Name = "pickerButton";
            this.pickerButton.Size = new System.Drawing.Size(87, 26);
            this.pickerButton.TabIndex = 4;
            this.pickerButton.Tag = "Picker";
            this.pickerButton.Text = "Color Picker";
            this.pickerButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.pickerButton.UseVisualStyleBackColor = true;
            this.pickerButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // lineButton
            // 
            this.lineButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.lineButton.Location = new System.Drawing.Point(5, 167);
            this.lineButton.Name = "lineButton";
            this.lineButton.Size = new System.Drawing.Size(87, 26);
            this.lineButton.TabIndex = 5;
            this.lineButton.Tag = "Line";
            this.lineButton.Text = "Line";
            this.lineButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lineButton.UseVisualStyleBackColor = true;
            this.lineButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // rectangleButton
            // 
            this.rectangleButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.rectangleButton.Location = new System.Drawing.Point(5, 199);
            this.rectangleButton.Name = "rectangleButton";
            this.rectangleButton.Size = new System.Drawing.Size(87, 26);
            this.rectangleButton.TabIndex = 6;
            this.rectangleButton.Tag = "Rectangle";
            this.rectangleButton.Text = "Rectangle";
            this.rectangleButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.rectangleButton.UseVisualStyleBackColor = true;
            this.rectangleButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // ellipseButton
            // 
            this.ellipseButton.Appearance = System.Windows.Forms.Appearance.Button;
            this.ellipseButton.Location = new System.Drawing.Point(5, 231);
            this.ellipseButton.Name = "ellipseButton";
            this.ellipseButton.Size = new System.Drawing.Size(87, 26);
            this.ellipseButton.TabIndex = 7;
            this.ellipseButton.Tag = "Ellipse";
            this.ellipseButton.Text = "Ellipse";
            this.ellipseButton.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.ellipseButton.UseVisualStyleBackColor = true;
            this.ellipseButton.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // filledCheckBox
            // 
            this.filledCheckBox.AutoSize = true;
            this.filledCheckBox.Enabled = false;
            this.filledCheckBox.Location = new System.Drawing.Point(8, 266);
            this.filledCheckBox.Margin = new System.Windows.Forms.Padding(6, 6, 3, 3);
            this.filledCheckBox.Name = "filledCheckBox";
            this.filledCheckBox.Size = new System.Drawing.Size(84, 17);
            this.filledCheckBox.TabIndex = 8;
            this.filledCheckBox.Text = "Filled Shape";
            this.filledCheckBox.UseVisualStyleBackColor = true;
            this.filledCheckBox.CheckedChanged += new System.EventHandler(this.FilledCheckBox_CheckedChanged);
            // 
            // zoomLabel
            // 
            this.zoomLabel.AutoSize = true;
            this.zoomLabel.Location = new System.Drawing.Point(5, 296);
            this.zoomLabel.Margin = new System.Windows.Forms.Padding(3, 10, 3, 3);
            this.zoomLabel.Name = "zoomLabel";
            this.zoomLabel.Size = new System.Drawing.Size(37, 13);
            this.zoomLabel.TabIndex = 9;
            this.zoomLabel.Text = "Zoom:";
            // 
            // zoomBox
            // 
            this.zoomBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.zoomBox.FormattingEnabled = true;
            this.zoomBox.Items.AddRange(new object[] {
            "100 %",
            "200 %",
            "400 %",
            "800 %",
            "1600 %",
            "3200 %",
            "Fit to View"});
            this.zoomBox.Location = new System.Drawing.Point(5, 315);
            this.zoomBox.Name = "zoomBox";
            this.zoomBox.Size = new System.Drawing.Size(87, 21);
            this.zoomBox.TabIndex = 10;
            this.zoomBox.SelectedIndexChanged += new System.EventHandler(this.ZoomBox_SelectedIndexChanged);
            // 
            // pixelRatioLabel
            // 
            this.pixelRatioLabel.AutoSize = true;
            this.pixelRatioLabel.Location = new System.Drawing.Point(5, 349);
            this.pixelRatioLabel.Margin = new System.Windows.Forms.Padding(3, 10, 3, 3);
            this.pixelRatioLabel.Name = "pixelRatioLabel";
            this.pixelRatioLabel.Size = new System.Drawing.Size(55, 13);
            this.pixelRatioLabel.TabIndex = 11;
            this.pixelRatioLabel.Text = "Pixel ratio:";
            // 
            // pixelRatioBox
            // 
            this.pixelRatioBox.AccessibleName = "Pixel ratio";
            this.pixelRatioBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.pixelRatioBox.FormattingEnabled = true;
            this.pixelRatioBox.Items.AddRange(new object[] {
            "2:1",
            "1:1",
            "2:3",
            "1:2"});
            this.pixelRatioBox.Location = new System.Drawing.Point(5, 368);
            this.pixelRatioBox.Name = "pixelRatioBox";
            this.pixelRatioBox.Size = new System.Drawing.Size(87, 21);
            this.pixelRatioBox.TabIndex = 12;
            this.pixelRatioBox.SelectedIndexChanged += new System.EventHandler(this.PixelRatioBox_SelectedIndexChanged);
            // 
            // palettePanel
            // 
            this.palettePanel.Controls.Add(this.color0Button);
            this.palettePanel.Controls.Add(this.color1Button);
            this.palettePanel.Controls.Add(this.color2Button);
            this.palettePanel.Controls.Add(this.color3Button);
            this.palettePanel.Controls.Add(this.color4Button);
            this.palettePanel.Controls.Add(this.color5Button);
            this.palettePanel.Controls.Add(this.color6Button);
            this.palettePanel.Controls.Add(this.color7Button);
            this.palettePanel.Controls.Add(this.color8Button);
            this.palettePanel.Controls.Add(this.color9Button);
            this.palettePanel.Controls.Add(this.color10Button);
            this.palettePanel.Controls.Add(this.color11Button);
            this.palettePanel.Controls.Add(this.color12Button);
            this.palettePanel.Controls.Add(this.color13Button);
            this.palettePanel.Controls.Add(this.color14Button);
            this.palettePanel.Controls.Add(this.color15Button);
            this.palettePanel.Controls.Add(this.colors);
            this.palettePanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.palettePanel.Location = new System.Drawing.Point(0, 632);
            this.palettePanel.Name = "palettePanel";
            this.palettePanel.Padding = new System.Windows.Forms.Padding(6);
            this.palettePanel.Size = new System.Drawing.Size(1100, 46);
            this.palettePanel.TabIndex = 3;
            this.palettePanel.WrapContents = false;
            // 
            // color0Button
            // 
            this.color0Button.AccessibleName = "Color 0";
            this.color0Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.color0Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color0Button.Location = new System.Drawing.Point(7, 7);
            this.color0Button.Margin = new System.Windows.Forms.Padding(1);
            this.color0Button.Name = "color0Button";
            this.color0Button.Size = new System.Drawing.Size(32, 32);
            this.color0Button.TabIndex = 0;
            this.color0Button.TabStop = false;
            this.color0Button.Tag = "0";
            this.color0Button.UseVisualStyleBackColor = false;
            this.color0Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color1Button
            // 
            this.color1Button.AccessibleName = "Color 1";
            this.color1Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.color1Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color1Button.Location = new System.Drawing.Point(41, 7);
            this.color1Button.Margin = new System.Windows.Forms.Padding(1);
            this.color1Button.Name = "color1Button";
            this.color1Button.Size = new System.Drawing.Size(32, 32);
            this.color1Button.TabIndex = 1;
            this.color1Button.TabStop = false;
            this.color1Button.Tag = "1";
            this.color1Button.UseVisualStyleBackColor = false;
            this.color1Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color2Button
            // 
            this.color2Button.AccessibleName = "Color 2";
            this.color2Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.color2Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color2Button.Location = new System.Drawing.Point(75, 7);
            this.color2Button.Margin = new System.Windows.Forms.Padding(1);
            this.color2Button.Name = "color2Button";
            this.color2Button.Size = new System.Drawing.Size(32, 32);
            this.color2Button.TabIndex = 2;
            this.color2Button.TabStop = false;
            this.color2Button.Tag = "2";
            this.color2Button.UseVisualStyleBackColor = false;
            this.color2Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color3Button
            // 
            this.color3Button.AccessibleName = "Color 3";
            this.color3Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(238)))));
            this.color3Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color3Button.Location = new System.Drawing.Point(109, 7);
            this.color3Button.Margin = new System.Windows.Forms.Padding(1);
            this.color3Button.Name = "color3Button";
            this.color3Button.Size = new System.Drawing.Size(32, 32);
            this.color3Button.TabIndex = 3;
            this.color3Button.TabStop = false;
            this.color3Button.Tag = "3";
            this.color3Button.UseVisualStyleBackColor = false;
            this.color3Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color4Button
            // 
            this.color4Button.AccessibleName = "Color 4";
            this.color4Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(204)))), ((int)(((byte)(68)))), ((int)(((byte)(204)))));
            this.color4Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color4Button.Location = new System.Drawing.Point(143, 7);
            this.color4Button.Margin = new System.Windows.Forms.Padding(1);
            this.color4Button.Name = "color4Button";
            this.color4Button.Size = new System.Drawing.Size(32, 32);
            this.color4Button.TabIndex = 4;
            this.color4Button.TabStop = false;
            this.color4Button.Tag = "4";
            this.color4Button.UseVisualStyleBackColor = false;
            this.color4Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color5Button
            // 
            this.color5Button.AccessibleName = "Color 5";
            this.color5Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(184)))), ((int)(((byte)(5)))));
            this.color5Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color5Button.Location = new System.Drawing.Point(177, 7);
            this.color5Button.Margin = new System.Windows.Forms.Padding(1);
            this.color5Button.Name = "color5Button";
            this.color5Button.Size = new System.Drawing.Size(32, 32);
            this.color5Button.TabIndex = 5;
            this.color5Button.TabStop = false;
            this.color5Button.Tag = "5";
            this.color5Button.UseVisualStyleBackColor = false;
            this.color5Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color6Button
            // 
            this.color6Button.AccessibleName = "Color 6";
            this.color6Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(170)))));
            this.color6Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color6Button.Location = new System.Drawing.Point(211, 7);
            this.color6Button.Margin = new System.Windows.Forms.Padding(1);
            this.color6Button.Name = "color6Button";
            this.color6Button.Size = new System.Drawing.Size(32, 32);
            this.color6Button.TabIndex = 6;
            this.color6Button.TabStop = false;
            this.color6Button.Tag = "6";
            this.color6Button.UseVisualStyleBackColor = false;
            this.color6Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color7Button
            // 
            this.color7Button.AccessibleName = "Color 7";
            this.color7Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(119)))));
            this.color7Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color7Button.Location = new System.Drawing.Point(245, 7);
            this.color7Button.Margin = new System.Windows.Forms.Padding(1);
            this.color7Button.Name = "color7Button";
            this.color7Button.Size = new System.Drawing.Size(32, 32);
            this.color7Button.TabIndex = 7;
            this.color7Button.TabStop = false;
            this.color7Button.Tag = "7";
            this.color7Button.UseVisualStyleBackColor = false;
            this.color7Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color8Button
            // 
            this.color8Button.AccessibleName = "Color 8";
            this.color8Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(136)))), ((int)(((byte)(85)))));
            this.color8Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color8Button.Location = new System.Drawing.Point(279, 7);
            this.color8Button.Margin = new System.Windows.Forms.Padding(1);
            this.color8Button.Name = "color8Button";
            this.color8Button.Size = new System.Drawing.Size(32, 32);
            this.color8Button.TabIndex = 8;
            this.color8Button.TabStop = false;
            this.color8Button.Tag = "8";
            this.color8Button.UseVisualStyleBackColor = false;
            this.color8Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color9Button
            // 
            this.color9Button.AccessibleName = "Color 9";
            this.color9Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(68)))), ((int)(((byte)(0)))));
            this.color9Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color9Button.Location = new System.Drawing.Point(313, 7);
            this.color9Button.Margin = new System.Windows.Forms.Padding(1);
            this.color9Button.Name = "color9Button";
            this.color9Button.Size = new System.Drawing.Size(32, 32);
            this.color9Button.TabIndex = 9;
            this.color9Button.TabStop = false;
            this.color9Button.Tag = "9";
            this.color9Button.UseVisualStyleBackColor = false;
            this.color9Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color10Button
            // 
            this.color10Button.AccessibleName = "Color 10";
            this.color10Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(119)))), ((int)(((byte)(119)))));
            this.color10Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color10Button.Location = new System.Drawing.Point(347, 7);
            this.color10Button.Margin = new System.Windows.Forms.Padding(1);
            this.color10Button.Name = "color10Button";
            this.color10Button.Size = new System.Drawing.Size(32, 32);
            this.color10Button.TabIndex = 10;
            this.color10Button.TabStop = false;
            this.color10Button.Tag = "10";
            this.color10Button.UseVisualStyleBackColor = false;
            this.color10Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color11Button
            // 
            this.color11Button.AccessibleName = "Color 11";
            this.color11Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(51)))), ((int)(((byte)(51)))), ((int)(((byte)(51)))));
            this.color11Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color11Button.Location = new System.Drawing.Point(381, 7);
            this.color11Button.Margin = new System.Windows.Forms.Padding(1);
            this.color11Button.Name = "color11Button";
            this.color11Button.Size = new System.Drawing.Size(32, 32);
            this.color11Button.TabIndex = 11;
            this.color11Button.TabStop = false;
            this.color11Button.Tag = "11";
            this.color11Button.UseVisualStyleBackColor = false;
            this.color11Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color12Button
            // 
            this.color12Button.AccessibleName = "Color 12";
            this.color12Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(119)))), ((int)(((byte)(119)))));
            this.color12Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color12Button.Location = new System.Drawing.Point(415, 7);
            this.color12Button.Margin = new System.Windows.Forms.Padding(1);
            this.color12Button.Name = "color12Button";
            this.color12Button.Size = new System.Drawing.Size(32, 32);
            this.color12Button.TabIndex = 12;
            this.color12Button.TabStop = false;
            this.color12Button.Tag = "12";
            this.color12Button.UseVisualStyleBackColor = false;
            this.color12Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color13Button
            // 
            this.color13Button.AccessibleName = "Color 13";
            this.color13Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(215)))), ((int)(((byte)(42)))));
            this.color13Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color13Button.Location = new System.Drawing.Point(449, 7);
            this.color13Button.Margin = new System.Windows.Forms.Padding(1);
            this.color13Button.Name = "color13Button";
            this.color13Button.Size = new System.Drawing.Size(32, 32);
            this.color13Button.TabIndex = 13;
            this.color13Button.TabStop = false;
            this.color13Button.Tag = "13";
            this.color13Button.UseVisualStyleBackColor = false;
            this.color13Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color14Button
            // 
            this.color14Button.AccessibleName = "Color 14";
            this.color14Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(136)))), ((int)(((byte)(255)))));
            this.color14Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color14Button.Location = new System.Drawing.Point(483, 7);
            this.color14Button.Margin = new System.Windows.Forms.Padding(1);
            this.color14Button.Name = "color14Button";
            this.color14Button.Size = new System.Drawing.Size(32, 32);
            this.color14Button.TabIndex = 14;
            this.color14Button.TabStop = false;
            this.color14Button.Tag = "14";
            this.color14Button.UseVisualStyleBackColor = false;
            this.color14Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // color15Button
            // 
            this.color15Button.AccessibleName = "Color 15";
            this.color15Button.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(187)))), ((int)(((byte)(187)))), ((int)(((byte)(187)))));
            this.color15Button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.color15Button.Location = new System.Drawing.Point(517, 7);
            this.color15Button.Margin = new System.Windows.Forms.Padding(1);
            this.color15Button.Name = "color15Button";
            this.color15Button.Size = new System.Drawing.Size(32, 32);
            this.color15Button.TabIndex = 15;
            this.color15Button.TabStop = false;
            this.color15Button.Tag = "15";
            this.color15Button.UseVisualStyleBackColor = false;
            this.color15Button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaletteButton_MouseDown);
            // 
            // colors
            // 
            this.colors.AutoSize = true;
            this.colors.Location = new System.Drawing.Point(562, 18);
            this.colors.Margin = new System.Windows.Forms.Padding(12, 12, 0, 0);
            this.colors.Name = "colors";
            this.colors.Size = new System.Drawing.Size(152, 13);
            this.colors.TabIndex = 16;
            this.colors.Text = "Foreground: 1   Background: 0";
            // 
            // statusStrip
            // 
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.status});
            this.statusStrip.Location = new System.Drawing.Point(0, 678);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(1100, 22);
            this.statusStrip.TabIndex = 4;
            // 
            // status
            // 
            this.status.Name = "status";
            this.status.Size = new System.Drawing.Size(174, 17);
            this.status.Text = "320 × 200   |   X: 0  Y: 0   |   200 %";
            // 
            // toolStrip1
            // 
            this.toolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.btnNew,
            this.btnOpen,
            this.btnSave,
            this.toolStripSeparator1,
            this.btnUndo,
            this.btnRedo,
            this.toolStripSeparator3,
            this.toolStripButton1,
            this.btnZoomOut,
            this.toolStripSeparator2,
            this.btnAbout});
            this.toolStrip1.Location = new System.Drawing.Point(0, 24);
            this.toolStrip1.Name = "toolStrip1";
            this.toolStrip1.Size = new System.Drawing.Size(1100, 25);
            this.toolStrip1.TabIndex = 5;
            this.toolStrip1.Text = "toolStrip1";
            // 
            // btnNew
            // 
            this.btnNew.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnNew.Image = global::AblPaint.Properties.Resources.NewDocumentHS;
            this.btnNew.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(23, 22);
            this.btnNew.Text = "New...";
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            // 
            // btnOpen
            // 
            this.btnOpen.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnOpen.Image = global::AblPaint.Properties.Resources.openHS;
            this.btnOpen.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(23, 22);
            this.btnOpen.Text = "Open...";
            this.btnOpen.Click += new System.EventHandler(this.btnOpen_Click);
            // 
            // btnSave
            // 
            this.btnSave.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnSave.Image = global::AblPaint.Properties.Resources.saveHS;
            this.btnSave.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(23, 22);
            this.btnSave.Text = "Save";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // toolStripSeparator1
            // 
            this.toolStripSeparator1.Name = "toolStripSeparator1";
            this.toolStripSeparator1.Size = new System.Drawing.Size(6, 25);
            // 
            // btnUndo
            // 
            this.btnUndo.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnUndo.Image = global::AblPaint.Properties.Resources._112_ArrowReturnLeft_Blue_16x16_72;
            this.btnUndo.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnUndo.Name = "btnUndo";
            this.btnUndo.Size = new System.Drawing.Size(23, 22);
            this.btnUndo.Text = "Undo";
            this.btnUndo.Click += new System.EventHandler(this.btnUndo_Click);
            // 
            // btnRedo
            // 
            this.btnRedo.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnRedo.Image = global::AblPaint.Properties.Resources._112_ArrowReturnRight_Blue_16x16_72;
            this.btnRedo.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnRedo.Name = "btnRedo";
            this.btnRedo.Size = new System.Drawing.Size(23, 22);
            this.btnRedo.Text = "toolStripButton2";
            this.btnRedo.Click += new System.EventHandler(this.btnRedo_Click);
            // 
            // toolStripSeparator3
            // 
            this.toolStripSeparator3.Name = "toolStripSeparator3";
            this.toolStripSeparator3.Size = new System.Drawing.Size(6, 25);
            // 
            // toolStripButton1
            // 
            this.toolStripButton1.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.toolStripButton1.Image = global::AblPaint.Properties.Resources.ZoomInHS;
            this.toolStripButton1.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButton1.Name = "toolStripButton1";
            this.toolStripButton1.Size = new System.Drawing.Size(23, 22);
            this.toolStripButton1.Text = "btnZoomIn";
            this.toolStripButton1.Click += new System.EventHandler(this.toolStripButton1_Click);
            // 
            // btnZoomOut
            // 
            this.btnZoomOut.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnZoomOut.Image = global::AblPaint.Properties.Resources.ZoomOutHS;
            this.btnZoomOut.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnZoomOut.Name = "btnZoomOut";
            this.btnZoomOut.Size = new System.Drawing.Size(23, 22);
            this.btnZoomOut.Text = "Zoom out";
            this.btnZoomOut.Click += new System.EventHandler(this.btnZoomOut_Click);
            // 
            // toolStripSeparator2
            // 
            this.toolStripSeparator2.Name = "toolStripSeparator2";
            this.toolStripSeparator2.Size = new System.Drawing.Size(6, 25);
            // 
            // btnAbout
            // 
            this.btnAbout.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnAbout.Image = global::AblPaint.Properties.Resources.Help;
            this.btnAbout.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnAbout.Name = "btnAbout";
            this.btnAbout.Size = new System.Drawing.Size(23, 22);
            this.btnAbout.Text = "About...";
            this.btnAbout.Click += new System.EventHandler(this.btnAbout_Click);
            // 
            // viewport
            // 
            this.viewport.AutoScroll = true;
            this.viewport.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(65)))), ((int)(((byte)(65)))), ((int)(((byte)(65)))));
            this.viewport.Controls.Add(this.canvas);
            this.viewport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewport.Location = new System.Drawing.Point(118, 49);
            this.viewport.Name = "viewport";
            this.viewport.Size = new System.Drawing.Size(982, 583);
            this.viewport.TabIndex = 1;
            this.viewport.ZoomRequested += new System.Action<int, System.Drawing.Point>(this.PaintSurface_ZoomRequested);
            this.viewport.SizeChanged += new System.EventHandler(this.Viewport_SizeChanged);
            this.viewport.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseDown);
            this.viewport.MouseMove += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseMove);
            this.viewport.MouseUp += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseUp);
            this.viewport.MouseCaptureChanged += new System.EventHandler(this.Viewport_MouseCaptureChanged);
            // 
            // canvas
            // 
            this.canvas.BackColor = System.Drawing.Color.Black;
            this.canvas.Background = ((byte)(0));
            this.canvas.Cursor = System.Windows.Forms.Cursors.Cross;
            this.canvas.Filled = false;
            this.canvas.Foreground = ((byte)(1));
            this.canvas.Grid = false;
            this.canvas.Location = new System.Drawing.Point(0, 0);
            this.canvas.Name = "canvas";
            this.canvas.Size = new System.Drawing.Size(640, 400);
            this.canvas.TabIndex = 0;
            this.canvas.Tool = AblPaint.PaintTool.Pencil;
            this.canvas.Changed += new System.EventHandler(this.Canvas_Changed);
            this.canvas.ColorsChanged += new System.EventHandler(this.Canvas_ColorsChanged);
            this.canvas.SelectionStateChanged += new System.EventHandler(this.Canvas_SelectionStateChanged);
            this.canvas.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseDown);
            this.canvas.MouseMove += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseMove);
            this.canvas.MouseUp += new System.Windows.Forms.MouseEventHandler(this.PaintSurface_MouseUp);
            this.canvas.PointerMoved += new System.Action<System.Drawing.Point>(this.Canvas_PointerMoved);
            this.canvas.ZoomRequested += new System.Action<int, System.Drawing.Point>(this.PaintSurface_ZoomRequested);
            // 
            // radioHand
            // 
            this.radioHand.Appearance = System.Windows.Forms.Appearance.Button;
            this.radioHand.Location = new System.Drawing.Point(5, 5);
            this.radioHand.Name = "radioHand";
            this.radioHand.Size = new System.Drawing.Size(87, 27);
            this.radioHand.TabIndex = 0;
            this.radioHand.Tag = "Hand";
            this.radioHand.Text = "Hand";
            this.radioHand.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.radioHand.UseVisualStyleBackColor = true;
            this.radioHand.CheckedChanged += new System.EventHandler(this.ToolButton_CheckedChanged);
            // 
            // MainWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1100, 700);
            this.Controls.Add(this.viewport);
            this.Controls.Add(this.toolsPanel);
            this.Controls.Add(this.palettePanel);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.toolStrip1);
            this.Controls.Add(this.menuStrip);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip;
            this.MinimumSize = new System.Drawing.Size(780, 480);
            this.Name = "MainWindow";
            this.Text = "ABL Paint";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainWindow_FormClosing);
            this.Load += new System.EventHandler(this.MainWindow_Load);
            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();
            this.toolsPanel.ResumeLayout(false);
            this.toolsPanel.PerformLayout();
            this.palettePanel.ResumeLayout(false);
            this.palettePanel.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            this.viewport.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem fileMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveAsMenuItem;
        private System.Windows.Forms.ToolStripSeparator fileSeparator;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenuItem;
        private System.Windows.Forms.ToolStripMenuItem undo;
        private System.Windows.Forms.ToolStripMenuItem redo;
        private System.Windows.Forms.ToolStripMenuItem viewMenuItem;
        private System.Windows.Forms.ToolStripMenuItem gridMenuItem;
        private System.Windows.Forms.ToolStripMenuItem zoomInMenuItem;
        private System.Windows.Forms.ToolStripMenuItem zoomOutMenuItem;
        private AblPaint.PaintViewport viewport;
        private AblPaint.PaintCanvas canvas;
        private System.Windows.Forms.FlowLayoutPanel toolsPanel;
        private System.Windows.Forms.RadioButton pencilButton;
        private System.Windows.Forms.RadioButton eraserButton;
        private System.Windows.Forms.RadioButton fillButton;
        private System.Windows.Forms.RadioButton pickerButton;
        private System.Windows.Forms.RadioButton lineButton;
        private System.Windows.Forms.RadioButton rectangleButton;
        private System.Windows.Forms.RadioButton ellipseButton;
        private System.Windows.Forms.CheckBox filledCheckBox;
        private System.Windows.Forms.Label zoomLabel;
        private System.Windows.Forms.ComboBox zoomBox;
        private System.Windows.Forms.Label pixelRatioLabel;
        private System.Windows.Forms.ComboBox pixelRatioBox;
        private System.Windows.Forms.FlowLayoutPanel palettePanel;
        private System.Windows.Forms.Button color0Button;
        private System.Windows.Forms.Button color1Button;
        private System.Windows.Forms.Button color2Button;
        private System.Windows.Forms.Button color3Button;
        private System.Windows.Forms.Button color4Button;
        private System.Windows.Forms.Button color5Button;
        private System.Windows.Forms.Button color6Button;
        private System.Windows.Forms.Button color7Button;
        private System.Windows.Forms.Button color8Button;
        private System.Windows.Forms.Button color9Button;
        private System.Windows.Forms.Button color10Button;
        private System.Windows.Forms.Button color11Button;
        private System.Windows.Forms.Button color12Button;
        private System.Windows.Forms.Button color13Button;
        private System.Windows.Forms.Button color14Button;
        private System.Windows.Forms.Button color15Button;
        private System.Windows.Forms.Label colors;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel status;
        private System.Windows.Forms.OpenFileDialog openImageDialog;
        private System.Windows.Forms.SaveFileDialog saveImageDialog;
        private System.Windows.Forms.SaveFileDialog exportImageDialog;
        private System.Windows.Forms.OpenFileDialog importImageDialog;
        private System.Windows.Forms.ToolStripMenuItem helpToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aboutToolStripMenuItem;
        private System.Windows.Forms.ToolStrip toolStrip1;
        private System.Windows.Forms.ToolStripButton btnNew;
        private System.Windows.Forms.ToolStripButton btnOpen;
        private System.Windows.Forms.ToolStripButton btnSave;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripButton btnUndo;
        private System.Windows.Forms.ToolStripButton btnRedo;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator2;
        private System.Windows.Forms.ToolStripButton btnAbout;
        private System.Windows.Forms.ToolStripMenuItem exportToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripMenuItem1;
        private System.Windows.Forms.ToolStripMenuItem importToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator3;
        private System.Windows.Forms.ToolStripButton toolStripButton1;
        private System.Windows.Forms.ToolStripButton btnZoomOut;
        private System.Windows.Forms.RadioButton radioHand;
        private System.Windows.Forms.ToolStripSeparator selectionSeparator;
        private System.Windows.Forms.ToolStripMenuItem cutMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyMenuItem;
        private System.Windows.Forms.ToolStripMenuItem pasteMenuItem;
        private System.Windows.Forms.ToolStripMenuItem deleteSelectionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem selectAllMenuItem;
        private System.Windows.Forms.ToolStripMenuItem deselectMenuItem;
        private System.Windows.Forms.RadioButton selectButton;
        private System.Windows.Forms.RadioButton stampButton;
        private System.Windows.Forms.CheckBox transparentStampCheckBox;
        private System.Windows.Forms.Label selectionHelpLabel;
    }
}
