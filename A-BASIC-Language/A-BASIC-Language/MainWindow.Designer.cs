using System.Drawing;
using System.Windows.Forms;
using A_BASIC_Language.TerminalMatrix;
using A_BASIC_Language.TerminalMatrix.Events;

namespace A_BASIC_Language
{
    partial class MainWindow
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainWindow));
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.newToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.openToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.saveToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem1 = new System.Windows.Forms.ToolStripSeparator();
            this.resetToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.openFrom101BASICComputerGamesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.sampleProgramsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.bouncingLineToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.spaceFlightToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.sineWaveToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem3 = new System.Windows.Forms.ToolStripSeparator();
            this.shellToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.programDirectoryToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.gamesDirectoryToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.userProgramsDirectoryToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.currentBASICProgramDirectoryToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem4 = new System.Windows.Forms.ToolStripSeparator();
            this.exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.editToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.typeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.lineEditToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.viewToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.fullscreenToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolbarToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.debugOutputToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.resolutionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.highQualityRenderingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.programToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.runToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem2 = new System.Windows.Forms.ToolStripSeparator();
            this.propertiesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.textEditorToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.optionsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.loadTheImageEditorToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.onlineHelpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.versionHistoryToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aboutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStrip1 = new System.Windows.Forms.ToolStrip();
            this.btnNew = new System.Windows.Forms.ToolStripButton();
            this.btnOpen = new System.Windows.Forms.ToolStripButton();
            this.btnSave = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator5 = new System.Windows.Forms.ToolStripSeparator();
            this.btnType = new System.Windows.Forms.ToolStripButton();
            this.btnLineEdit = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator3 = new System.Windows.Forms.ToolStripSeparator();
            this.btnFullscreen = new System.Windows.Forms.ToolStripButton();
            this.btnDebug = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.btnPlay = new System.Windows.Forms.ToolStripButton();
            this.btnProgramProperties = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.btnTextEditor = new System.Windows.Forms.ToolStripButton();
            this.btnOptions = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator4 = new System.Windows.Forms.ToolStripSeparator();
            this.btnOnlineHelp = new System.Windows.Forms.ToolStripButton();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.lblCursPos = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblUserAction = new System.Windows.Forms.ToolStripStatusLabel();
            this.terminalMatrixControl1 = new A_BASIC_Language.TerminalMatrix.TerminalMatrixControl();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.menuStrip1.SuspendLayout();
            this.toolStrip1.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileToolStripMenuItem,
            this.editToolStripMenuItem,
            this.viewToolStripMenuItem,
            this.programToolStripMenuItem,
            this.toolsToolStripMenuItem,
            this.helpToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Padding = new System.Windows.Forms.Padding(5, 2, 0, 2);
            this.menuStrip1.Size = new System.Drawing.Size(824, 24);
            this.menuStrip1.TabIndex = 1;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.newToolStripMenuItem,
            this.openToolStripMenuItem,
            this.saveToolStripMenuItem,
            this.toolStripMenuItem1,
            this.resetToolStripMenuItem,
            this.openFrom101BASICComputerGamesToolStripMenuItem,
            this.sampleProgramsToolStripMenuItem,
            this.toolStripMenuItem3,
            this.shellToolStripMenuItem,
            this.toolStripMenuItem4,
            this.exitToolStripMenuItem});
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Size = new System.Drawing.Size(37, 20);
            this.fileToolStripMenuItem.Text = "&File";
            // 
            // newToolStripMenuItem
            // 
            this.newToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.NewDocumentHS;
            this.newToolStripMenuItem.Name = "newToolStripMenuItem";
            this.newToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.newToolStripMenuItem.Text = "New";
            this.newToolStripMenuItem.Click += new System.EventHandler(this.newToolStripMenuItem_Click);
            // 
            // openToolStripMenuItem
            // 
            this.openToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.openfolderHS;
            this.openToolStripMenuItem.Name = "openToolStripMenuItem";
            this.openToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.openToolStripMenuItem.Text = "Open...";
            this.openToolStripMenuItem.Click += new System.EventHandler(this.openToolStripMenuItem_Click);
            // 
            // saveToolStripMenuItem
            // 
            this.saveToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.saveHS;
            this.saveToolStripMenuItem.Name = "saveToolStripMenuItem";
            this.saveToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.saveToolStripMenuItem.Text = "Save...";
            this.saveToolStripMenuItem.Click += new System.EventHandler(this.saveToolStripMenuItem_Click);
            // 
            // toolStripMenuItem1
            // 
            this.toolStripMenuItem1.Name = "toolStripMenuItem1";
            this.toolStripMenuItem1.Size = new System.Drawing.Size(290, 6);
            // 
            // resetToolStripMenuItem
            // 
            this.resetToolStripMenuItem.Name = "resetToolStripMenuItem";
            this.resetToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.resetToolStripMenuItem.Text = "Reset...";
            this.resetToolStripMenuItem.Click += new System.EventHandler(this.resetToolStripMenuItem_Click);
            // 
            // openFrom101BASICComputerGamesToolStripMenuItem
            // 
            this.openFrom101BASICComputerGamesToolStripMenuItem.Name = "openFrom101BASICComputerGamesToolStripMenuItem";
            this.openFrom101BASICComputerGamesToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.openFrom101BASICComputerGamesToolStripMenuItem.Text = "Open from 101 BASIC Computer Games...";
            this.openFrom101BASICComputerGamesToolStripMenuItem.Click += new System.EventHandler(this.openFrom101BASICComputerGamesToolStripMenuItem_Click);
            // 
            // sampleProgramsToolStripMenuItem
            // 
            this.sampleProgramsToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.bouncingLineToolStripMenuItem,
            this.spaceFlightToolStripMenuItem,
            this.sineWaveToolStripMenuItem});
            this.sampleProgramsToolStripMenuItem.Name = "sampleProgramsToolStripMenuItem";
            this.sampleProgramsToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.sampleProgramsToolStripMenuItem.Text = "Sample programs";
            // 
            // bouncingLineToolStripMenuItem
            // 
            this.bouncingLineToolStripMenuItem.Name = "bouncingLineToolStripMenuItem";
            this.bouncingLineToolStripMenuItem.Size = new System.Drawing.Size(147, 22);
            this.bouncingLineToolStripMenuItem.Text = "Bouncing line";
            this.bouncingLineToolStripMenuItem.Click += new System.EventHandler(this.bouncingLineToolStripMenuItem_Click);
            // 
            // spaceFlightToolStripMenuItem
            // 
            this.spaceFlightToolStripMenuItem.Name = "spaceFlightToolStripMenuItem";
            this.spaceFlightToolStripMenuItem.Size = new System.Drawing.Size(147, 22);
            this.spaceFlightToolStripMenuItem.Text = "Space flight";
            this.spaceFlightToolStripMenuItem.Click += new System.EventHandler(this.spaceFlightToolStripMenuItem_Click);
            // 
            // sineWaveToolStripMenuItem
            // 
            this.sineWaveToolStripMenuItem.Name = "sineWaveToolStripMenuItem";
            this.sineWaveToolStripMenuItem.Size = new System.Drawing.Size(147, 22);
            this.sineWaveToolStripMenuItem.Text = "Sine wave";
            this.sineWaveToolStripMenuItem.Click += new System.EventHandler(this.sineWaveToolStripMenuItem_Click);
            // 
            // toolStripMenuItem3
            // 
            this.toolStripMenuItem3.Name = "toolStripMenuItem3";
            this.toolStripMenuItem3.Size = new System.Drawing.Size(290, 6);
            // 
            // shellToolStripMenuItem
            // 
            this.shellToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.programDirectoryToolStripMenuItem,
            this.gamesDirectoryToolStripMenuItem,
            this.userProgramsDirectoryToolStripMenuItem,
            this.currentBASICProgramDirectoryToolStripMenuItem});
            this.shellToolStripMenuItem.Name = "shellToolStripMenuItem";
            this.shellToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.shellToolStripMenuItem.Text = "Shell";
            // 
            // programDirectoryToolStripMenuItem
            // 
            this.programDirectoryToolStripMenuItem.Name = "programDirectoryToolStripMenuItem";
            this.programDirectoryToolStripMenuItem.Size = new System.Drawing.Size(257, 22);
            this.programDirectoryToolStripMenuItem.Text = "ABL program directory...";
            this.programDirectoryToolStripMenuItem.Click += new System.EventHandler(this.ablProgramDirectoryToolStripMenuItem_Click);
            // 
            // gamesDirectoryToolStripMenuItem
            // 
            this.gamesDirectoryToolStripMenuItem.Name = "gamesDirectoryToolStripMenuItem";
            this.gamesDirectoryToolStripMenuItem.Size = new System.Drawing.Size(257, 22);
            this.gamesDirectoryToolStripMenuItem.Text = "101 games directory...";
            this.gamesDirectoryToolStripMenuItem.Click += new System.EventHandler(this.gamesDirectoryToolStripMenuItem_Click);
            // 
            // userProgramsDirectoryToolStripMenuItem
            // 
            this.userProgramsDirectoryToolStripMenuItem.Name = "userProgramsDirectoryToolStripMenuItem";
            this.userProgramsDirectoryToolStripMenuItem.Size = new System.Drawing.Size(257, 22);
            this.userProgramsDirectoryToolStripMenuItem.Text = "User programs directory...";
            this.userProgramsDirectoryToolStripMenuItem.Click += new System.EventHandler(this.userProgramsDirectoryToolStripMenuItem_Click);
            // 
            // currentBASICProgramDirectoryToolStripMenuItem
            // 
            this.currentBASICProgramDirectoryToolStripMenuItem.Name = "currentBASICProgramDirectoryToolStripMenuItem";
            this.currentBASICProgramDirectoryToolStripMenuItem.Size = new System.Drawing.Size(257, 22);
            this.currentBASICProgramDirectoryToolStripMenuItem.Text = "Current BASIC program directory...";
            this.currentBASICProgramDirectoryToolStripMenuItem.Click += new System.EventHandler(this.currentBASICProgramDirectoryToolStripMenuItem_Click);
            // 
            // toolStripMenuItem4
            // 
            this.toolStripMenuItem4.Name = "toolStripMenuItem4";
            this.toolStripMenuItem4.Size = new System.Drawing.Size(290, 6);
            // 
            // exitToolStripMenuItem
            // 
            this.exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            this.exitToolStripMenuItem.Size = new System.Drawing.Size(293, 22);
            this.exitToolStripMenuItem.Text = "&Exit";
            this.exitToolStripMenuItem.Click += new System.EventHandler(this.exitToolStripMenuItem_Click);
            // 
            // editToolStripMenuItem
            // 
            this.editToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.typeToolStripMenuItem,
            this.lineEditToolStripMenuItem});
            this.editToolStripMenuItem.Name = "editToolStripMenuItem";
            this.editToolStripMenuItem.Size = new System.Drawing.Size(39, 20);
            this.editToolStripMenuItem.Text = "&Edit";
            this.editToolStripMenuItem.DropDownOpening += new System.EventHandler(this.editToolStripMenuItem_DropDownOpening);
            // 
            // typeToolStripMenuItem
            // 
            this.typeToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.key;
            this.typeToolStripMenuItem.Name = "typeToolStripMenuItem";
            this.typeToolStripMenuItem.Size = new System.Drawing.Size(128, 22);
            this.typeToolStripMenuItem.Text = "Type...";
            this.typeToolStripMenuItem.Click += new System.EventHandler(this.typeToolStripMenuItem_Click);
            // 
            // lineEditToolStripMenuItem
            // 
            this.lineEditToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.edit16;
            this.lineEditToolStripMenuItem.Name = "lineEditToolStripMenuItem";
            this.lineEditToolStripMenuItem.Size = new System.Drawing.Size(128, 22);
            this.lineEditToolStripMenuItem.Text = "Line edit...";
            this.lineEditToolStripMenuItem.Click += new System.EventHandler(this.lineEditToolStripMenuItem_Click);
            // 
            // viewToolStripMenuItem
            // 
            this.viewToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fullscreenToolStripMenuItem,
            this.toolbarToolStripMenuItem,
            this.debugOutputToolStripMenuItem,
            this.resolutionToolStripMenuItem,
            this.highQualityRenderingToolStripMenuItem});
            this.viewToolStripMenuItem.Name = "viewToolStripMenuItem";
            this.viewToolStripMenuItem.Size = new System.Drawing.Size(44, 20);
            this.viewToolStripMenuItem.Text = "&View";
            // 
            // fullscreenToolStripMenuItem
            // 
            this.fullscreenToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.monitor_16;
            this.fullscreenToolStripMenuItem.Name = "fullscreenToolStripMenuItem";
            this.fullscreenToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F11;
            this.fullscreenToolStripMenuItem.Size = new System.Drawing.Size(193, 22);
            this.fullscreenToolStripMenuItem.Text = "Fullscreen";
            this.fullscreenToolStripMenuItem.Click += new System.EventHandler(this.fullscreenToolStripMenuItem_Click);
            // 
            // toolbarToolStripMenuItem
            // 
            this.toolbarToolStripMenuItem.Name = "toolbarToolStripMenuItem";
            this.toolbarToolStripMenuItem.Size = new System.Drawing.Size(193, 22);
            this.toolbarToolStripMenuItem.Text = "Toolbar";
            this.toolbarToolStripMenuItem.Click += new System.EventHandler(this.toolbarToolStripMenuItem_Click);
            // 
            // debugOutputToolStripMenuItem
            // 
            this.debugOutputToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.debug;
            this.debugOutputToolStripMenuItem.Name = "debugOutputToolStripMenuItem";
            this.debugOutputToolStripMenuItem.Size = new System.Drawing.Size(193, 22);
            this.debugOutputToolStripMenuItem.Text = "Debug output";
            this.debugOutputToolStripMenuItem.Click += new System.EventHandler(this.debugOutputToolStripMenuItem_Click);
            // 
            // resolutionToolStripMenuItem
            // 
            this.resolutionToolStripMenuItem.Name = "resolutionToolStripMenuItem";
            this.resolutionToolStripMenuItem.Size = new System.Drawing.Size(193, 22);
            this.resolutionToolStripMenuItem.Text = "Resolution";
            // 
            // highQualityRenderingToolStripMenuItem
            // 
            this.highQualityRenderingToolStripMenuItem.Checked = true;
            this.highQualityRenderingToolStripMenuItem.CheckState = System.Windows.Forms.CheckState.Checked;
            this.highQualityRenderingToolStripMenuItem.Name = "highQualityRenderingToolStripMenuItem";
            this.highQualityRenderingToolStripMenuItem.Size = new System.Drawing.Size(193, 22);
            this.highQualityRenderingToolStripMenuItem.Text = "High quality rendering";
            this.highQualityRenderingToolStripMenuItem.Click += new System.EventHandler(this.highQualityRenderingToolStripMenuItem_Click);
            // 
            // programToolStripMenuItem
            // 
            this.programToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.runToolStripMenuItem,
            this.toolStripMenuItem2,
            this.propertiesToolStripMenuItem});
            this.programToolStripMenuItem.Name = "programToolStripMenuItem";
            this.programToolStripMenuItem.Size = new System.Drawing.Size(65, 20);
            this.programToolStripMenuItem.Text = "Program";
            // 
            // runToolStripMenuItem
            // 
            this.runToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.PlayHS;
            this.runToolStripMenuItem.Name = "runToolStripMenuItem";
            this.runToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
            this.runToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            this.runToolStripMenuItem.Text = "Run";
            this.runToolStripMenuItem.Click += new System.EventHandler(this.runToolStripMenuItem_Click);
            // 
            // toolStripMenuItem2
            // 
            this.toolStripMenuItem2.Name = "toolStripMenuItem2";
            this.toolStripMenuItem2.Size = new System.Drawing.Size(152, 6);
            // 
            // propertiesToolStripMenuItem
            // 
            this.propertiesToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.PropertiesHS;
            this.propertiesToolStripMenuItem.Name = "propertiesToolStripMenuItem";
            this.propertiesToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F4;
            this.propertiesToolStripMenuItem.Size = new System.Drawing.Size(155, 22);
            this.propertiesToolStripMenuItem.Text = "Properties...";
            this.propertiesToolStripMenuItem.Click += new System.EventHandler(this.propertiesToolStripMenuItem_Click);
            // 
            // toolsToolStripMenuItem
            // 
            this.toolsToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.textEditorToolStripMenuItem,
            this.optionsToolStripMenuItem,
            this.loadTheImageEditorToolStripMenuItem});
            this.toolsToolStripMenuItem.Name = "toolsToolStripMenuItem";
            this.toolsToolStripMenuItem.Size = new System.Drawing.Size(47, 20);
            this.toolsToolStripMenuItem.Text = "&Tools";
            this.toolsToolStripMenuItem.DropDownOpening += new System.EventHandler(this.toolsToolStripMenuItem_DropDownOpening);
            // 
            // textEditorToolStripMenuItem
            // 
            this.textEditorToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.TextboxHS;
            this.textEditorToolStripMenuItem.Name = "textEditorToolStripMenuItem";
            this.textEditorToolStripMenuItem.Size = new System.Drawing.Size(199, 22);
            this.textEditorToolStripMenuItem.Text = "Text editor...";
            this.textEditorToolStripMenuItem.Click += new System.EventHandler(this.textEditorToolStripMenuItem_Click);
            // 
            // optionsToolStripMenuItem
            // 
            this.optionsToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.settings;
            this.optionsToolStripMenuItem.Name = "optionsToolStripMenuItem";
            this.optionsToolStripMenuItem.Size = new System.Drawing.Size(199, 22);
            this.optionsToolStripMenuItem.Text = "Options...";
            this.optionsToolStripMenuItem.Click += new System.EventHandler(this.optionsToolStripMenuItem_Click);
            // 
            // loadTheImageEditorToolStripMenuItem
            // 
            this.loadTheImageEditorToolStripMenuItem.Name = "loadTheImageEditorToolStripMenuItem";
            this.loadTheImageEditorToolStripMenuItem.Size = new System.Drawing.Size(199, 22);
            this.loadTheImageEditorToolStripMenuItem.Text = "Load the image editor...";
            this.loadTheImageEditorToolStripMenuItem.Click += new System.EventHandler(this.loadTheImageEditorToolStripMenuItem_Click);
            // 
            // helpToolStripMenuItem
            // 
            this.helpToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.onlineHelpToolStripMenuItem,
            this.versionHistoryToolStripMenuItem,
            this.aboutToolStripMenuItem});
            this.helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            this.helpToolStripMenuItem.Size = new System.Drawing.Size(44, 20);
            this.helpToolStripMenuItem.Text = "&Help";
            // 
            // onlineHelpToolStripMenuItem
            // 
            this.onlineHelpToolStripMenuItem.Image = global::A_BASIC_Language.Properties.Resources.Help;
            this.onlineHelpToolStripMenuItem.Name = "onlineHelpToolStripMenuItem";
            this.onlineHelpToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F1;
            this.onlineHelpToolStripMenuItem.Size = new System.Drawing.Size(163, 22);
            this.onlineHelpToolStripMenuItem.Text = "Online help...";
            this.onlineHelpToolStripMenuItem.Click += new System.EventHandler(this.onlineHelpToolStripMenuItem_Click);
            // 
            // versionHistoryToolStripMenuItem
            // 
            this.versionHistoryToolStripMenuItem.Name = "versionHistoryToolStripMenuItem";
            this.versionHistoryToolStripMenuItem.Size = new System.Drawing.Size(163, 22);
            this.versionHistoryToolStripMenuItem.Text = "Version history...";
            this.versionHistoryToolStripMenuItem.Click += new System.EventHandler(this.versionHistoryToolStripMenuItem_Click);
            // 
            // aboutToolStripMenuItem
            // 
            this.aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            this.aboutToolStripMenuItem.Size = new System.Drawing.Size(163, 22);
            this.aboutToolStripMenuItem.Text = "About...";
            this.aboutToolStripMenuItem.Click += new System.EventHandler(this.aboutToolStripMenuItem_Click);
            // 
            // toolStrip1
            // 
            this.toolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.btnNew,
            this.btnOpen,
            this.btnSave,
            this.toolStripSeparator5,
            this.btnType,
            this.btnLineEdit,
            this.toolStripSeparator3,
            this.btnFullscreen,
            this.btnDebug,
            this.toolStripSeparator2,
            this.btnPlay,
            this.btnProgramProperties,
            this.toolStripSeparator1,
            this.btnTextEditor,
            this.btnOptions,
            this.toolStripSeparator4,
            this.btnOnlineHelp});
            this.toolStrip1.Location = new System.Drawing.Point(0, 24);
            this.toolStrip1.Name = "toolStrip1";
            this.toolStrip1.Size = new System.Drawing.Size(824, 25);
            this.toolStrip1.TabIndex = 2;
            this.toolStrip1.Text = "toolStrip1";
            // 
            // btnNew
            // 
            this.btnNew.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnNew.Image = global::A_BASIC_Language.Properties.Resources.NewDocumentHS;
            this.btnNew.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(23, 22);
            this.btnNew.Text = "New";
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            // 
            // btnOpen
            // 
            this.btnOpen.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnOpen.Image = global::A_BASIC_Language.Properties.Resources.openfolderHS;
            this.btnOpen.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(23, 22);
            this.btnOpen.Text = "Open...";
            this.btnOpen.Click += new System.EventHandler(this.btnOpen_Click);
            // 
            // btnSave
            // 
            this.btnSave.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnSave.Image = global::A_BASIC_Language.Properties.Resources.saveHS;
            this.btnSave.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(23, 22);
            this.btnSave.Text = "Save...";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // toolStripSeparator5
            // 
            this.toolStripSeparator5.Name = "toolStripSeparator5";
            this.toolStripSeparator5.Size = new System.Drawing.Size(6, 25);
            // 
            // btnType
            // 
            this.btnType.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnType.Image = global::A_BASIC_Language.Properties.Resources.key;
            this.btnType.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnType.Name = "btnType";
            this.btnType.Size = new System.Drawing.Size(23, 22);
            this.btnType.Text = "Type...";
            this.btnType.Click += new System.EventHandler(this.btnType_Click);
            // 
            // btnLineEdit
            // 
            this.btnLineEdit.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnLineEdit.Image = global::A_BASIC_Language.Properties.Resources.edit16;
            this.btnLineEdit.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnLineEdit.Name = "btnLineEdit";
            this.btnLineEdit.Size = new System.Drawing.Size(23, 22);
            this.btnLineEdit.Text = "Line edit...";
            this.btnLineEdit.Click += new System.EventHandler(this.btnLineEdit_Click);
            // 
            // toolStripSeparator3
            // 
            this.toolStripSeparator3.Name = "toolStripSeparator3";
            this.toolStripSeparator3.Size = new System.Drawing.Size(6, 25);
            // 
            // btnFullscreen
            // 
            this.btnFullscreen.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnFullscreen.Image = global::A_BASIC_Language.Properties.Resources.monitor_16;
            this.btnFullscreen.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnFullscreen.Name = "btnFullscreen";
            this.btnFullscreen.Size = new System.Drawing.Size(23, 22);
            this.btnFullscreen.Text = "Fullscreen";
            this.btnFullscreen.Click += new System.EventHandler(this.btnFullscreen_Click);
            // 
            // btnDebug
            // 
            this.btnDebug.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnDebug.Image = global::A_BASIC_Language.Properties.Resources.debug;
            this.btnDebug.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnDebug.Name = "btnDebug";
            this.btnDebug.Size = new System.Drawing.Size(23, 22);
            this.btnDebug.Text = "Debug output";
            this.btnDebug.Click += new System.EventHandler(this.btnDebug_Click);
            // 
            // toolStripSeparator2
            // 
            this.toolStripSeparator2.Name = "toolStripSeparator2";
            this.toolStripSeparator2.Size = new System.Drawing.Size(6, 25);
            // 
            // btnPlay
            // 
            this.btnPlay.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnPlay.Image = global::A_BASIC_Language.Properties.Resources.PlayHS;
            this.btnPlay.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(23, 22);
            this.btnPlay.Text = "Run";
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
            // 
            // btnProgramProperties
            // 
            this.btnProgramProperties.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnProgramProperties.Image = global::A_BASIC_Language.Properties.Resources.PropertiesHS;
            this.btnProgramProperties.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnProgramProperties.Name = "btnProgramProperties";
            this.btnProgramProperties.Size = new System.Drawing.Size(23, 22);
            this.btnProgramProperties.Text = "Program properties...";
            this.btnProgramProperties.Click += new System.EventHandler(this.btnProgramProperties_Click);
            // 
            // toolStripSeparator1
            // 
            this.toolStripSeparator1.Name = "toolStripSeparator1";
            this.toolStripSeparator1.Size = new System.Drawing.Size(6, 25);
            // 
            // btnTextEditor
            // 
            this.btnTextEditor.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnTextEditor.Image = global::A_BASIC_Language.Properties.Resources.TextboxHS;
            this.btnTextEditor.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnTextEditor.Name = "btnTextEditor";
            this.btnTextEditor.Size = new System.Drawing.Size(23, 22);
            this.btnTextEditor.Text = "Text editor...";
            this.btnTextEditor.Click += new System.EventHandler(this.btnTextEditor_Click);
            // 
            // btnOptions
            // 
            this.btnOptions.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnOptions.Image = global::A_BASIC_Language.Properties.Resources.settings;
            this.btnOptions.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnOptions.Name = "btnOptions";
            this.btnOptions.Size = new System.Drawing.Size(23, 22);
            this.btnOptions.Text = "Options...";
            this.btnOptions.Click += new System.EventHandler(this.btnOptions_Click);
            // 
            // toolStripSeparator4
            // 
            this.toolStripSeparator4.Name = "toolStripSeparator4";
            this.toolStripSeparator4.Size = new System.Drawing.Size(6, 25);
            // 
            // btnOnlineHelp
            // 
            this.btnOnlineHelp.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.btnOnlineHelp.Image = global::A_BASIC_Language.Properties.Resources.Help;
            this.btnOnlineHelp.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnOnlineHelp.Name = "btnOnlineHelp";
            this.btnOnlineHelp.Size = new System.Drawing.Size(23, 22);
            this.btnOnlineHelp.Text = "Online help...";
            this.btnOnlineHelp.Click += new System.EventHandler(this.btnOnlineHelp_Click);
            // 
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblCursPos,
            this.toolStripStatusLabel1,
            this.lblUserAction});
            this.statusStrip1.Location = new System.Drawing.Point(0, 599);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Padding = new System.Windows.Forms.Padding(1, 0, 12, 0);
            this.statusStrip1.Size = new System.Drawing.Size(824, 22);
            this.statusStrip1.TabIndex = 3;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // lblCursPos
            // 
            this.lblCursPos.BorderStyle = System.Windows.Forms.Border3DStyle.Sunken;
            this.lblCursPos.Name = "lblCursPos";
            this.lblCursPos.Size = new System.Drawing.Size(25, 17);
            this.lblCursPos.Text = "0, 0";
            // 
            // toolStripStatusLabel1
            // 
            this.toolStripStatusLabel1.BorderStyle = System.Windows.Forms.Border3DStyle.Sunken;
            this.toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            this.toolStripStatusLabel1.Size = new System.Drawing.Size(69, 17);
            this.toolStripStatusLabel1.Text = "User action:";
            // 
            // lblUserAction
            // 
            this.lblUserAction.BorderStyle = System.Windows.Forms.Border3DStyle.Sunken;
            this.lblUserAction.Name = "lblUserAction";
            this.lblUserAction.Size = new System.Drawing.Size(16, 17);
            this.lblUserAction.Text = "   ";
            // 
            // terminalMatrixControl1
            // 
            this.terminalMatrixControl1.AutoProgramManagement = true;
            this.terminalMatrixControl1.BorderHeight = 10;
            this.terminalMatrixControl1.BorderWidth = 10;
            this.terminalMatrixControl1.ControlOverlayPainter = null;
            this.terminalMatrixControl1.CurrentCursorColor = ((byte)(1));
            this.terminalMatrixControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.terminalMatrixControl1.HasFocus = true;
            this.terminalMatrixControl1.Location = new System.Drawing.Point(0, 49);
            this.terminalMatrixControl1.Name = "terminalMatrixControl1";
            this.terminalMatrixControl1.RenderingMode = A_BASIC_Language.TerminalMatrix.RenderingMode.HighQuality;
            this.terminalMatrixControl1.Size = new System.Drawing.Size(824, 550);
            this.terminalMatrixControl1.TabIndex = 0;
            this.terminalMatrixControl1.UnlimitedInput = false;
            this.terminalMatrixControl1.Use32BitForeground = false;
            this.terminalMatrixControl1.UseBackground24Bit = false;
            this.terminalMatrixControl1.TypedLine += new A_BASIC_Language.TerminalMatrix.Events.TypedLineDelegate(this.terminalMatrixControl1_TypedLine);
            this.terminalMatrixControl1.InputCompleted += new A_BASIC_Language.TerminalMatrix.Events.InputCompletedDelegate(this.terminalMatrixControl1_InputCompleted);
            this.terminalMatrixControl1.UserBreak += new A_BASIC_Language.TerminalMatrix.Events.UserBreakDelegate(this.terminalMatrixControl1_UserBreak);
            this.terminalMatrixControl1.RequestToggleFullscreen += new A_BASIC_Language.TerminalMatrix.Events.RequestToggleFullscreenDelegate(this.terminalMatrixControl1_RequestToggleFullscreen);
            this.terminalMatrixControl1.Tick += new A_BASIC_Language.TerminalMatrix.Events.TickDelegate(this.terminalMatrixControl1_Tick);
            this.terminalMatrixControl1.Paint += new System.Windows.Forms.PaintEventHandler(this.terminalMatrixControl1_Paint);
            this.terminalMatrixControl1.Leave += new System.EventHandler(this.terminalMatrixControl1_Leave);
            // 
            // timer1
            // 
            this.timer1.Enabled = true;
            this.timer1.Interval = 2000;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // MainWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(824, 621);
            this.Controls.Add(this.terminalMatrixControl1);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.toolStrip1);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainWindow";
            this.Text = "A-BASIC-Language";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainWindow_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.MainWindow_FormClosed);
            this.Load += new System.EventHandler(this.MainWindow_Load);
            this.Shown += new System.EventHandler(this.MainWindow_Shown);
            this.Enter += new System.EventHandler(this.MainWindow_Enter);
            this.Leave += new System.EventHandler(this.MainWindow_Leave);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private MenuStrip menuStrip1;
        private ToolStrip toolStrip1;
        private StatusStrip statusStrip1;
        private ToolStripMenuItem fileToolStripMenuItem;
        private ToolStripMenuItem exitToolStripMenuItem;
        private TerminalMatrixControl terminalMatrixControl1;
        private ToolStripMenuItem viewToolStripMenuItem;
        public ToolStripMenuItem debugOutputToolStripMenuItem;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private ToolStripStatusLabel lblUserAction;
        private ToolStripStatusLabel lblCursPos;
        private ToolStripMenuItem resolutionToolStripMenuItem;
        public ToolStripMenuItem highQualityRenderingToolStripMenuItem;
        public ToolStripMenuItem fullscreenToolStripMenuItem;
        private ToolStripMenuItem helpToolStripMenuItem;
        private ToolStripMenuItem onlineHelpToolStripMenuItem;
        private ToolStripMenuItem aboutToolStripMenuItem;
        private ToolStripMenuItem versionHistoryToolStripMenuItem;
        private ToolStripButton btnDebug;
        private ToolStripMenuItem toolsToolStripMenuItem;
        private ToolStripMenuItem optionsToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator1;
        private ToolStripButton btnOptions;
        private ToolStripSeparator toolStripMenuItem1;
        private ToolStripMenuItem openFrom101BASICComputerGamesToolStripMenuItem;
        private ToolStripMenuItem programToolStripMenuItem;
        private ToolStripMenuItem runToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator2;
        private ToolStripButton btnPlay;
        private ToolStripMenuItem textEditorToolStripMenuItem;
        private ToolStripButton btnTextEditor;
        private ToolStripSeparator toolStripMenuItem2;
        private ToolStripMenuItem propertiesToolStripMenuItem;
        private ToolStripSeparator toolStripMenuItem3;
        private ToolStripMenuItem shellToolStripMenuItem;
        private ToolStripMenuItem programDirectoryToolStripMenuItem;
        private ToolStripMenuItem gamesDirectoryToolStripMenuItem;
        private ToolStripMenuItem userProgramsDirectoryToolStripMenuItem;
        private ToolStripButton btnProgramProperties;
        private ToolStripMenuItem newToolStripMenuItem;
        private ToolStripMenuItem openToolStripMenuItem;
        private ToolStripMenuItem saveToolStripMenuItem;
        private ToolStripSeparator toolStripMenuItem4;
        private ToolStripButton btnNew;
        private ToolStripButton btnOpen;
        private ToolStripButton btnSave;
        private ToolStripSeparator toolStripSeparator3;
        private ToolStripMenuItem sampleProgramsToolStripMenuItem;
        private ToolStripMenuItem spaceFlightToolStripMenuItem;
        private ToolStripMenuItem resetToolStripMenuItem;
        private ToolStripButton btnFullscreen;
        private ToolStripMenuItem sineWaveToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator4;
        private ToolStripButton btnOnlineHelp;
        private ToolStripMenuItem editToolStripMenuItem;
        private ToolStripMenuItem typeToolStripMenuItem;
        private ToolStripMenuItem lineEditToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator5;
        private ToolStripButton btnType;
        private ToolStripButton btnLineEdit;
        private Timer timer1;
        private ToolStripMenuItem bouncingLineToolStripMenuItem;
        private ToolStripMenuItem toolbarToolStripMenuItem;
        private ToolStripMenuItem currentBASICProgramDirectoryToolStripMenuItem;
        private ToolStripMenuItem loadTheImageEditorToolStripMenuItem;
    }
}
