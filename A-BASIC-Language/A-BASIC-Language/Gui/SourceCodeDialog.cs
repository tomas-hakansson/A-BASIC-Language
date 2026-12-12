#nullable enable
using System.IO;
using System.Windows.Forms;

namespace A_BASIC_Language.Gui;

public partial class SourceCodeDialog : Form
{
    public FileInfo? CurrentBasicFile { get; set; }
    public string? SourceCode { get; set; }
    public static bool Run { get; set; }

    public SourceCodeDialog()
    {
        InitializeComponent();
    }

    private void SourceCodeDialog_Load(object sender, System.EventArgs e)
    {
        // The native multiline TextBox requires Windows (CRLF) line endings.
        basicEditorControl1.SingleLine = false;
        basicEditorControl1.Text = (SourceCode ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        basicEditorControl1.ClearUndo();
        radioList.Checked = !Run;
        radioRun.Checked = Run;
    }

    private void btnOk_Click(object sender, System.EventArgs e)
    {
        SourceCode = basicEditorControl1.Text;
        Run = radioRun.Checked;
        DialogResult = DialogResult.OK;
    }
}
