using System;
using System.Windows.Forms;

namespace A_BASIC_Language.Gui.Dialogs;

public partial class ResetDialog : Form
{
    public bool Hard { get; private set; }

    public ResetDialog()
    {
        InitializeComponent();
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        Hard = radioHard.Checked;
        DialogResult = DialogResult.OK;
    }
}
