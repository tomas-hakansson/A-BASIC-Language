using System.Windows.Forms;

namespace AblPaint
{
    public partial class NewImageDialog : Form
    {
        public NewImageDialog()
        {
            InitializeComponent();
        }

        public int ImageWidth { get { return (int)widthInput.Value; } }
        public int ImageHeight { get { return (int)heightInput.Value; } }
    }
}
