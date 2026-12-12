#nullable enable
using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace A_BASIC_Language.Gui.UserControls.CodeEditor;

[DefaultProperty(nameof(Text))]
[DefaultEvent(nameof(TextChanged))]
public partial class BasicEditorControl : UserControl
{
    public BasicEditorControl()
    {
        InitializeComponent();
        t.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
        t.HistoryChanged += (_, _) => UpdateButtons();
        t.ReadOnlyChanged += (_, _) => UpdateButtons();
        UpdateButtons();
    }

    [Browsable(true), Bindable(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text
    {
        get => t == null ? base.Text : t.Text;
        set { if (t == null) base.Text = value; else t.Text = value; }
    }

    [DefaultValue(false)]
    public bool SingleLine { get => t.SingleLine; set => t.SingleLine = value; }

    [DefaultValue(false)]
    public bool ReadOnly { get => t.ReadOnly; set => t.ReadOnly = value; }

    [DefaultValue(false)]
    public bool WordWrap { get => t.WordWrap; set => t.WordWrap = value; }

    [Browsable(false)]
    public bool CanUndo => t.CanUndo;
    [Browsable(false)]
    public bool CanRedo => t.CanRedo;

    public void Undo() { t.Undo(); t.Focus(); }
    public void Redo() { t.Redo(); t.Focus(); }
    // Call after loading a document to establish the initial undo state.
    public void ClearUndo() => t.ClearUndo();

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        t.Focus();
    }

    private void UpdateButtons()
    {
        btnUndo.Enabled = !ReadOnly && CanUndo;
        btnRedo.Enabled = !ReadOnly && CanRedo;
    }

    private void btnUndo_Click(object sender, EventArgs e) => Undo();
    private void btnRedo_Click(object sender, EventArgs e) => Redo();
}
