using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace A_BASIC_Language.TerminalMatrix;

[TestClass]
public class WordWrapperTests
{
    [TestMethod]
    public void WrapsAtWordBoundariesAndPreservesBlankLines()
    {
        var lines = WordWrapper.WordWrap("ONE TWO THREE\r\n\r\nABCDEFG", 7);
        CollectionAssert.AreEqual(new[] { "ONE TWO", "THREE", "", "ABCDEFG" }, lines);
    }
}
