using System;
using System.Windows.Forms;

namespace AblPaint;

public partial class ImportRatioDialog : Form
{
    public Ratio Ratio { get; set; }
    public int MaximumWidth { get; private set; }
    public int MaximumHeight { get; private set; }

    public ImportRatioDialog()
    {
        InitializeComponent();
    }

    private void ImportRatioDialog_Load(object sender, EventArgs e)
    {
        MaximumWidth = 640;
        MaximumHeight = 200;

        switch (Ratio)
        {
            case Ratio.Ratio2_1:
                radio2_1.Checked = true;
                break;
            case Ratio.Ratio1_1:
                radio1_1.Checked = true;
                break;
            case Ratio.Ratio2_3:
                radio2_3.Checked = true;
                break;
            case Ratio.Ratio1_2:
                radio1_2.Checked = true;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (radio2_1.Checked)
            Ratio = Ratio.Ratio2_1;
        else if (radio1_1.Checked)
            Ratio = Ratio.Ratio1_1;
        else if (radio2_3.Checked)
            Ratio = Ratio.Ratio2_3;
        else if (radio1_2.Checked)
            Ratio = Ratio.Ratio1_2;
        else
            throw new SystemException("I am confused!");

        MaximumWidth = (int)widthInput.Value;
        MaximumHeight = (int)heightInput.Value;
        DialogResult = DialogResult.OK;
    }
}

public enum Ratio
{
    Ratio2_1,
    Ratio1_1,
    Ratio2_3,
    Ratio1_2
}
