using System.Drawing;
using System.IO;
using A_BASIC_Language.TerminalMatrix;

namespace A_BASIC_Language.Language;

/// <summary>Text operations needed by BASIC; Write appends at the current output position.</summary>
public interface IBasicTerminal
{
    bool QuitFlag { get; }
    int OutputColumn { get; }
    Resolution ScreenResolution { get; }
    void SetScreenResolution(Resolution resolution, bool preserveContents = false);
    void Write(string text);
    void WriteCharacterAt(int x, int y, char character, int? color = null);
    int CharacterAt(int x, int y, bool includeSprites = true);
    void CreateBlockSprite(int number, int x, int y, char character, int color);
    void MoveBlockSprite(int number, int x, int y, char? character);
    void MoveBlockSpriteRelative(int number, int relativeX, int relativeY);
    void DeleteBlockSprite(int? number);
    Point? GetBlockSpritePosition(int number);
    void WriteLine(string text);
    void WriteLine(bool blankLineFirst, string text);
    string InputString(string prompt);
    string ReadKey();
    bool IsKeyDown(int code);
    void SetKeyboardPolling(bool enabled);
    void PumpEvents();
    void ClearScreen();
    void SetGraphics(bool enabled, bool clear);
    bool AutomaticScreenUpdates { get; }
    void SetAutomaticScreenUpdates(bool enabled);
    void ResetGraphics();
    void ClearGraphics();
    void PlotPixel(int x, int y, int? color = null);
    void DrawImage(AblPaint.Components.PicImage image, int x, int y, int? transparentIndex);
    void DrawBox(int x1, int y1, int x2, int y2, bool filled, int? color = null);
    void DrawLine(int? x1, int? y1, int x2, int y2, int? color = null);
    void SetTextRenderLimit(int limit);
    void SetCursorVisible(bool visible);
    void ResetAppearance();
    void SetTextColor(int color);
    void SetGraphicsColor(int color);
    void SetBackgroundColor(int color);
    void SetBorderColor(int color);
    void MainWindowLoadProgram(string source);
    bool MainWindowSaveProgram(string source);
    void MainWindowSessionSetFolders(FileInfo basicFileInfo);
}
