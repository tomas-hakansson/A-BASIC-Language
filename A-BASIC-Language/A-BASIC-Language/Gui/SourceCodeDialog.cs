using System.Windows.Forms;

namespace A_BASIC_Language.Gui;

public partial class SourceCodeDialog : Form
{
    public string? SourceCode { get; set; }
    public static bool Run { get; set; }

    public SourceCodeDialog()
    {
        InitializeComponent();
    }

    private void SourceCodeDialog_Load(object sender, System.EventArgs e)
    {
        // The native multiline TextBox requires Windows (CRLF) line endings.
        textBox1.Text = (SourceCode ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        textBox1.SelectionStart = 0;
        textBox1.SelectionLength = 0;
        chkRun.Checked = Run;
    }

    private void btnOk_Click(object sender, System.EventArgs e)
    {
        SourceCode = textBox1.Text;
        Run = chkRun.Checked;
        DialogResult = DialogResult.OK;
    }
}
