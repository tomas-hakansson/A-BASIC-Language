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
}
