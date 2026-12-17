using System.Windows.Forms;

namespace AblPaint;

public partial class NewImageDialog : Form
{
    public NewImageDialog()
    {
        InitializeComponent();
    }

    public int ImageWidth =>
        (int)widthInput.Value;

    public int ImageHeight =>
        (int)heightInput.Value;

    private void widthInput_Enter(object sender, System.EventArgs e) =>
        widthInput.Select(0, widthInput.Text.Length);

    private void heightInput_Enter(object sender, System.EventArgs e) =>
        heightInput.Select(0, heightInput.Text.Length);
}
