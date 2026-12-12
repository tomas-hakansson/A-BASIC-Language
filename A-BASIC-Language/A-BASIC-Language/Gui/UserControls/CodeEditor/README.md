# BASIC editor

Place `BasicEditorControl` in a form. `TextChanged` is forwarded from the editor;
`Text` is available in the WinForms designer and supports binding.

```csharp
basicEditor.SingleLine = true; // false for a complete program
basicEditor.Text = code;
basicEditor.ClearUndo(); // document loading is not an edit to undo
```

`ReadOnly`, `WordWrap`, `CanUndo`, `CanRedo`, `Undo()`, and `Redo()` are also
exposed. The toolbar follows history and read-only state. Ctrl+Z, Ctrl+Y and
Ctrl+Shift+Z use the same history as the toolbar.

Single-line mode consumes Enter (including modified Enter), and replaces line
breaks with spaces when assigning or pasting text. Pasting always uses plain
text. Keep the control tall enough for its toolbar and one text line.

`BasicSyntax` is a tolerant lexer based on the statements and functions in
`BasicParser`. It recognizes compact BASIC forms, named labels, numbers,
strings, and REM through the end of the line. It does not validate code or
report syntax errors. Update the syntax vocabulary when adding language features.

Highlighting restores selection, scroll position and Modified. Text history is
kept separately from native RTF history, so formatting does not pollute undo or
remove redo. Up to 200 text snapshots are retained; typing currently creates
one history entry per text change. Whole-document coloring and snapshots are
intended for dialog-sized source files; larger editors may need incremental
coloring and edit grouping.

Commands and built-in functions are uppercased when a delimiter completes the
word, or immediately when Text is assigned or plain text is pasted. String
contents, REM comment text, labels and variable names retain their case. The
REM introducer itself is uppercased. Keyword-shaped prefixes of longer names
are left unchanged. Normalization is part of the text edit, not a separate
undo step, and preserves selection and scroll position.
