using System.Drawing;
using System.Windows.Forms;

namespace AblPaint
{
    public class PaintViewport : Panel
    {
        // Focusing the large canvas must not reset the user's scroll position.
        protected override Point ScrollToControl(Control activeControl)
        {
            return DisplayRectangle.Location;
        }
    }
}
