using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using A_BASIC_Language.Properties;
using A_BASIC_Language.TerminalMatrix.Definitions;
using A_BASIC_Language.TerminalMatrix.Events;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.SpriteManagement;
using A_BASIC_Language.TerminalMatrix.TerminalColor;

namespace A_BASIC_Language.TerminalMatrix;

[Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
public class KeyboardPollingTests
{
    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void TypeTextReplaysNamedKeysAndEscapesLiteralBraces()
    {
        using var terminal = new KeyboardTerminal();
        var lines = new List<string>();
        terminal.TypedLine += (_, e) => lines.Add(e.InputValue);
        terminal.TypeText("ABC{left}{backspace}{delete}D{EnTeR}{{enter}} {foo} {unfinished");
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("AD", lines[0]);
        terminal.TypeText("{enter}");
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("{enter} {foo} {unfinished", lines[1]);
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void TypeTextNamedKeysUsePollingAndReleaseKeys()
    {
        using var terminal = new KeyboardTerminal();
        terminal.SetKeyboardPolling(true);
        terminal.TypeText("{enter}{tab}{backspace}{escape}{left}{right}{up}{down}{home}{end}{delete}");
        foreach (var expected in new[] { "\r", "\t", "\b", "\u001b", "" })
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(expected, terminal.ReadKey());
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(256));
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void TypeTextSubmitsEachNewlineOnceAndLeavesLastLineEditable()
    {
        using var terminal = new KeyboardTerminal();
        var lines = new List<string>();
        terminal.TypedLine += (_, e) => lines.Add(e.InputValue);
        terminal.TypeText("HELLO\r\nWORLD\nLAST\rTAIL");
        Microsoft.VisualStudio.TestTools.UnitTesting.CollectionAssert.AreEqual(
            new[] { "HELLO", "WORLD", "LAST" }, lines);
        terminal.Press(Keys.Enter);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("TAIL", lines[3]);
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void TypeTextCompletesInputThroughNormalKeyboardHandling()
    {
        using var terminal = new KeyboardTerminal();
        string value = null;
        terminal.InputCompleted += (_, e) => value = e.InputValue;
        terminal.BeginInput("? ", "", 1, 1);
        terminal.TypeText("AB\bC\n");
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("AC", value);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsInInputState);
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void CharAtUsesCurrentResolutionAndVisibleSpriteOrderWithoutMovingCursor()
    {
        using var terminal = new KeyboardTerminal();

        foreach (var resolution in new[] { Resolution.Pixels160X200Characters20X25,
            Resolution.Pixels320X200Characters40X25, Resolution.Pixels480X200Characters60X25,
            Resolution.Pixels640X200Characters80X25 })
        {
            terminal.SetResolution(resolution);
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(32, terminal.CharacterAt(0, 0));
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(-1, terminal.CharacterAt(-1, 0));
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(-1, terminal.CharacterAt(0, -1));
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(-1, terminal.CharacterAt(terminal.CharacterWidth, 0));
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(-1, terminal.CharacterAt(0, 25));
            terminal.WriteCharacterAt(terminal.CharacterWidth - 1, 24, 'ö');
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(133, terminal.CharacterAt(terminal.CharacterWidth - 1, 24));
        }
        terminal.WriteCharacterAt(2, 3, 'a');
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(65, terminal.CharacterAt(2, 3));
        terminal.WriteCharacterAt(2, 3, '\\');
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(92, terminal.CharacterAt(2, 3));
        terminal.WriteCharacterAt(2, 3, Language.Petscii.Decode(250));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(250, terminal.CharacterAt(2, 3));
        terminal.CreateBlockSprite(2, 2, 3, 'Å', 1);
        terminal.CreateBlockSprite(1, 2, 3, 'X', 1);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(128, terminal.CharacterAt(2, 3));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(128, terminal.CharacterAt(2, 3, true));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(250, terminal.CharacterAt(2, 3, false));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(-1, terminal.CharacterAt(-1, 0, false));
        terminal.MoveBlockSprite(2, -1, 3, null);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(88, terminal.CharacterAt(2, 3));
        terminal.DeleteBlockSprite(1);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(250, terminal.CharacterAt(2, 3));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(0, terminal.CursorPosition.X);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(0, terminal.CursorPosition.Y);
    }

    private sealed class KeyboardTerminal : TerminalMatrixControl
    {
        public KeyboardTerminal() => SetResolution(Resolution.Pixels320X200Characters40X25);
        public void Press(Keys key) => OnKeyDown(new KeyEventArgs(key));
        public void Release(Keys key) => OnKeyUp(new KeyEventArgs(key));
        public void LoseFocus() => OnLostFocus(EventArgs.Empty);
        public void Type(char character) => OnKeyPress(new KeyPressEventArgs(character));
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void PollingCapturesCharactersAndControlKeysWithoutEditingOrExecutingLines()
    {
        using var terminal = new KeyboardTerminal();
        var typedLines = 0;
        var breaks = 0;
        terminal.TypedLine += (_, _) => typedLines++;
        terminal.UserBreak += (_, _) => breaks++;
        terminal.SetKeyboardPolling(true);
        var cursorX = terminal.CursorPosition.X;
        var cursorY = terminal.CursorPosition.Y;
        terminal.Type('a');
        terminal.Type('å');
        terminal.Press(Keys.Enter);
        terminal.Press(Keys.Back);
        terminal.Press(Keys.Tab);
        terminal.Press(Keys.Escape);
        terminal.Press(Keys.Left);
        terminal.Press(Keys.Control | Keys.C);

        foreach (var expected in new[] { "a", "å", "\r", "\b", "\t", "\u001b", "" })
            Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(expected, terminal.ReadKey());
        
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(cursorX, terminal.CursorPosition.X);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(cursorY, terminal.CursorPosition.Y);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(0, typedLines);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(1, breaks);
        terminal.Type('X');
        terminal.SetKeyboardPolling(false);
        terminal.SetKeyboardPolling(true);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("", terminal.ReadKey());
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void HeldKeysSupportSimultaneousPressesReleaseAndFocusLossWithoutConsumingCharacters()
    {
        using var terminal = new KeyboardTerminal();
        terminal.SetKeyboardPolling(true);
        terminal.Press(Keys.A);
        terminal.Press(Keys.Left);
        terminal.Press(Keys.ShiftKey);
        terminal.Type('A');
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(65));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(97));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(256));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(260));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(66));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("A", terminal.ReadKey());
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(65));
        terminal.Press(Keys.A); // Auto-repeat must not require multiple releases.
        terminal.Release(Keys.A);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(65));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(terminal.IsKeyDown(256));
        terminal.LoseFocus();
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(256));
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(260));
        terminal.Press(Keys.B);
        terminal.SetKeyboardPolling(false);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsFalse(terminal.IsKeyDown(66));
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void InputStillUsesTheLineEditorWhilePollingIsEnabled()
    {
        using var terminal = new KeyboardTerminal();
        terminal.SetKeyboardPolling(true);
        terminal.BeginInput("VALUE? ", "", 1, 1);
        var completed = false;
        terminal.InputCompleted += (_, _) => completed = true;
        terminal.Type('7');
        terminal.Press(Keys.Enter);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(completed);
        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual("", terminal.ReadKey());
    }
}
