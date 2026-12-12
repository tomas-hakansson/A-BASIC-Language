using System;
using System.Threading;
using A_BASIC_Language.Gui.UserControls.CodeEditor;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace A_BASIC_Language.Tests;

[TestClass]
public class BasicEditorCapitalizationTests
{
    [TestMethod]
    public void LoadingNormalizesOnlyCompleteKeywords() => OnSta(() =>
    {
        using var editor = new EnhancedRichTextBox();
        editor.Text = "print len(a$): rem print len(a$)";
        Assert.AreEqual("PRINT LEN(a$): REM print len(a$)", editor.Text);
        editor.Text = "print \"print len\": @myLabel: printer=1: length=2";
        Assert.AreEqual("PRINT \"print len\": @myLabel: printer=1: length=2", editor.Text);
    });

    [TestMethod]
    public void TypingWaitsForDelimiterAndSharesUndoStep() => OnSta(() =>
    {
        using var editor = new EnhancedRichTextBox();
        _ = editor.Handle;
        foreach (var c in "print") editor.SelectedText = c.ToString();
        Assert.AreEqual("print", editor.Text);
        editor.SelectedText = " ";
        Assert.AreEqual("PRINT ", editor.Text);
        Assert.AreEqual(6, editor.SelectionStart);
        editor.Undo();
        Assert.AreEqual("print", editor.Text);
        editor.Redo();
        Assert.AreEqual("PRINT ", editor.Text);
        foreach (var c in "len(") editor.SelectedText = c.ToString();
        Assert.AreEqual("PRINT LEN(", editor.Text);
    });

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(15)), "Editor test timed out.");
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
