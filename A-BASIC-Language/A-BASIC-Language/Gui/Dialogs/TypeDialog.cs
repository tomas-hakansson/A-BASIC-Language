#nullable enable
using System;
using System.Windows.Forms;

namespace A_BASIC_Language.Gui.Dialogs;

public partial class TypeDialog : Form
{
    public string Code { get; private set; }

    public TypeDialog()
    {
        InitializeComponent();
        Code = "";
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (txtCode.Text.Length <= 0)
        {
            MessageBox.Show(@"There are no characters to type.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Code = txtCode.Text;
        DialogResult = DialogResult.OK;
    }
}
