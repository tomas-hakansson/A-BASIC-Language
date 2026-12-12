#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace A_BASIC_Language.Gui.UserControls.CodeEditor;

public class EnhancedRichTextBox : RichTextBox
{
    private readonly List<(string Text, int Start, int Length)> _history = new();
    private int _historyIndex;
    private bool _updating;
    private bool _singleLine;
    private const int WmPaste = 0x302;

    public EnhancedRichTextBox()
    {
        AcceptsTab = true;
        DetectUrls = false;
        WordWrap = false;
        _history.Add(("", 0, 0));
    }

    [DefaultValue(false)]
    public bool SingleLine
    {
        get => _singleLine;
        set
        {
            _singleLine = value;
            // Keep the native control multiline so its height stays under layout control.
            AcceptsTab = !value;
            if (value) Text = Normalize(Text);
        }
    }

    public override string Text
    {
        get => base.Text;
        set => base.Text = BasicSyntax.UppercaseKeywords(Normalize(value ?? ""));
    }

    private string Normalize(string value) => _singleLine
        ? value.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\n', ' ')
        : value;

    public new bool CanUndo => _historyIndex > 0;
    public new bool CanRedo => _historyIndex + 1 < _history.Count;
    public event EventHandler? HistoryChanged;

    public new void Undo() => Restore(_historyIndex - 1);
    public new void Redo() => Restore(_historyIndex + 1);
    public new void ClearUndo()
    {
        _history.Clear();
        _history.Add((Text, SelectionStart, SelectionLength));
        _historyIndex = 0;
        base.ClearUndo();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Restore(int index)
    {
        if (ReadOnly || index < 0 || index >= _history.Count)
            return;

        _updating = true;

        try
        {
            _historyIndex = index;
            var state = _history[index];
            base.Text = state.Text;
            Select(state.Start, state.Length);
        }

        finally
        {
            _updating = false;
        }

        Highlight();
        base.ClearUndo();
        base.OnTextChanged(EventArgs.Empty);
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnSelectionChanged(EventArgs e)
    {
        if (!_updating && _history.Count > 0 && _history[_historyIndex].Text == Text)
            _history[_historyIndex] = (Text, SelectionStart, SelectionLength);
        
        base.OnSelectionChanged(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        if (_updating)
            return;

        var normalized = BasicSyntax.UppercaseKeywords(Normalize(base.Text), SelectionStart);
        
        if (normalized != base.Text)
        {
            var start = SelectionStart;
            var length = SelectionLength;
            var scroll = new Point();
            if (IsHandleCreated) SendMessage(Handle, 0x4DD, IntPtr.Zero, ref scroll);
            _updating = true;

            try
            {
                base.Text = normalized;
                Select(Math.Min(start, TextLength), Math.Min(length, TextLength - Math.Min(start, TextLength)));
                if (IsHandleCreated) SendMessage(Handle, 0x4DE, IntPtr.Zero, ref scroll);
            }
            finally
            {
                _updating = false;
            }
        }

        if (_history.Count == 0 || _history[_historyIndex].Text != Text)
        {
            _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
            _history.Add((Text, SelectionStart, SelectionLength));
            
            if (_history.Count > 200)
                _history.RemoveAt(0);

            _historyIndex = _history.Count - 1;
        }

        Highlight();
        base.ClearUndo();
        base.OnTextChanged(e);
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z))
        {
            Undo();
            return true;
        }

        if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z))
        {
            Redo();
            return true;
        }

        if (_singleLine && (keyData & Keys.KeyCode) == Keys.Enter)
            return true;

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void WndProc(ref Message m)
    {
        // Always paste plain text: external RTF must not override BASIC styling.
        if (m.Msg == WmPaste && !ReadOnly)
        {
            if (Clipboard.ContainsText())
            {
                // Normalize in the document's lexical context, including strings
                // and comments that start before the pasted text.
                var input = Normalize(Clipboard.GetText());
                var document = Text.Remove(SelectionStart, SelectionLength).Insert(SelectionStart, input);
                var normalized = BasicSyntax.UppercaseKeywords(document);
                SelectedText = normalized.Substring(SelectionStart, input.Length);
            }
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Highlight();
    }

    private void Highlight()
    {
        if (!IsHandleCreated || _updating)
            return;

        var start = SelectionStart;
        var length = SelectionLength;
        var modified = Modified;
        var scroll = new Point();
        SendMessage(Handle, 0x4DD, IntPtr.Zero, ref scroll); // EM_GETSCROLLPOS
        _updating = true;
        SendMessage(Handle, 0xB, IntPtr.Zero, IntPtr.Zero); // WM_SETREDRAW
        
        try
        {
            SelectAll();
            SelectionColor = ForeColor;
            
            foreach (var span in BasicSyntax.GetSpans(Text))
            {
                Select(span.Start, span.Length);
                SelectionColor = span.Color;
            }
            
            Select(start, length);
            
            if (length == 0)
                SelectionColor = ForeColor;
            
            Modified = modified;
        }
        finally
        {
            SendMessage(Handle, 0x4DE, IntPtr.Zero, ref scroll); // EM_SETSCROLLPOS
            SendMessage(Handle, 0xB, new IntPtr(1), IntPtr.Zero);
            _updating = false;
            Invalidate();
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, ref Point lParam);
}
