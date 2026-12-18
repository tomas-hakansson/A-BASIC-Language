using System;
using System.Windows.Forms;
using A_BASIC_Language.TerminalMatrix;

namespace A_BASIC_Language.Gui.Dialogs;

public partial class EditLineDialog : Form
{
    public TerminalMatrixControl? TerminalMatrixControl { private get; set; }
    public int LineNumber { get; private set; }
    public string Code { get; private set; }

    public EditLineDialog()
    {
        Code = "";
        InitializeComponent();
    }

    private void EditLineDialog_Load(object sender, EventArgs e)
    {
        if (TerminalMatrixControl == null)
            throw new SystemException("TerminalMatrixControl is not initialized.");

        txtLineNumber.Text = LineNumber.ToString();
        basicEditorControl1.SingleLine = true;
        basicEditorControl1.Text = Code;
        basicEditorControl1.ClearUndo();
    }

    private void txtLineNumber_Validating(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (TerminalMatrixControl == null)
            throw new SystemException("TerminalMatrixControl is not initialized.");

        if (int.TryParse(txtLineNumber.Text, out var lineNumber))
        {
            if (lineNumber >= 0)
            {
                label1.Text = $@"Line Number ({lineNumber}): ";
                LineNumber = lineNumber;
                basicEditorControl1.Text = TerminalMatrixControl.GetProgramLine(LineNumber) ?? "";
            }
            else
            {
                label1.Text = @"Line Number (error - is negative): ";
                e.Cancel = true;
            }
        }
        else
        {
            label1.Text = @"Line Number (error): ";
            e.Cancel = true;
        }
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (TerminalMatrixControl == null)
            throw new SystemException("TerminalMatrixControl is not initialized.");

        if (int.TryParse(txtLineNumber.Text, out var lineNumber) && lineNumber >= 0)
        {
            LineNumber = lineNumber;
            // Don't remember why I wrote this line. May delete it later.
            // var oldCode = TerminalMatrixControl.GetProgramLine(LineNumber)?.Trim() ?? "";
            Code = basicEditorControl1.Text;
            DialogResult = DialogResult.OK;
            return;
        }

        MessageBox.Show(@"Line number must be a valid 32 bit integer.", @"Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void txtLineNumber_TextChanged(object sender, EventArgs e)
    {
        if (int.TryParse(txtLineNumber.Text, out var lineNumber))
            txtLineNumber.Text = lineNumber.ToString();
    }
}
