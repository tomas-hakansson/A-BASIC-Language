# ABL Paint

Pixel editor for ABL, using WinForms and .NET Framework 4.8. The palette source
is shared with ABL through linked compile items; no reference to the ABL executable
is needed.

## Build and run

Build `AblPaint.csproj` in Visual Studio with the .NET Framework 4.8 targeting pack,
or run `MSBuild AblPaint.csproj /p:Configuration=Release` in a developer shell.
Start `bin/Release/AblPaint.exe`.

## Editing

- New: Ctrl+N, Open: Ctrl+O, Save: Ctrl+S, Save As: Ctrl+Shift+S.
- Undo: Ctrl+Z, Redo: Ctrl+Y. History keeps the last 100 operations.
- Left-click a palette color to select foreground; right-click to select background.
- Left mouse draws with foreground, right mouse with background.
- Eraser uses background; picker selects a color using either mouse button.
- Pencil, eraser, flood fill, line, rectangle and ellipse are available.
- Shapes have a live preview and an optional filled mode. Escape cancels a stroke.
- Zoom with the wheel over the canvas or viewport, or the zoom selector (100–3200%).
  Ctrl+Plus/Minus zooms around the viewport center. Scrollbars pan the image.
- Enable the pixel grid in the View menu; it appears at 800% and above.
- New images start black. Dimensions are 1–640 by 1–200 pixels.

## PIC binary format

| Offset | Value |
| --- | --- |
| 0–1 | Unsigned 16-bit width, little-endian (1–640) |
| 2 | Unsigned 8-bit height (1–200) |
| 3 onward | One byte per pixel, palette index 0–15 |

Pixels are row-major, left to right and top to bottom. Exact file length is
`3 + width * height`. There is no magic signature, compression, palette,
transparency or padding. Invalid dimensions, colors, truncated files and trailing
bytes are rejected. Saving writes and flushes a temporary file in the destination
directory before replacing the target, preserving the previous file on failure.
