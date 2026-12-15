#nullable enable
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AblPaint;

public class PaintViewport : Panel
{
    public event Action<int, Point>? ZoomRequested;

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Zoom instead of also letting ScrollableControl scroll the viewport.
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;

        ZoomRequested?.Invoke(e.Delta, PointToScreen(e.Location));
    }

    // Focusing the large canvas must not reset the user's scroll position.
    protected override Point ScrollToControl(Control activeControl)
    {
        return DisplayRectangle.Location;
    }
}
