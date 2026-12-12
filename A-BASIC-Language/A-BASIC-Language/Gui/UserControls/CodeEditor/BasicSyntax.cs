#nullable enable
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;

namespace A_BASIC_Language.Gui.UserControls.CodeEditor;

// A tolerant lexer, deliberately independent of parsing: incomplete code can still be edited.
public static class BasicSyntax
{
    private static readonly Regex Tokens = new(
        "(?<String>\"[^\"\\r\\n]*(?:\"|$))|(?<Comment>REM[^\\r\\n]*)|" +
        @"(?<Label>@[\p{L}\p{Nd}_]+)|(?<Number>(?<![\p{L}\p{Nd}_$%])(?:\d+(?:\.\d*)?|\.\d+)(?:[Ee][+-]?\d+)?)|" +
        @"(?<Keyword>" +
        @"RELMOVEBLOCKSPRITE|CREATEBLOCKSPRITE|DELETEBLOCKSPRITE|MOVEBLOCKSPRITE|DIRECTORY|RANDOMIZE|RENUMBER|PRINTAT|GETKEY|RESTORE|GRAPHICS|SCRLOCK|SCROLL|CATALOG|RETURN|LINETO|WINDOW|CURSOR|RESET|SCNCLR|GOSUB|GOTO|BLOAD|BSAVE|INPUT|PRINT|COLOR|SLEEP|GCLS|PSET|PLOT|LINE|FAST|SLOW|LOAD|SAVE|STOP|READ|DATA|DEF|FOR|NEXT|DIM|END|GO|ON|OFF|IF|LET|CLS|POKE|THEN|ELSE|STEP|TO|SUB|AND|NOT|OR|HARD|SOFT|DIR|RENUM|FN|\?)|" +
        @"(?<Function>DATEDIFF|DATEADD\$|DATETIME\$|DATE\$|TIME\$|ROUND|TIMER|TRES|GRES|CHARAT|KEYDOWN|INKEY\$|BLOCKSPRITECOLLIDE|BLOCKSPRITEX|BLOCKSPRITEY|DATAPOINTER|RIGHT\$|LEFT\$|MID\$|CHR\$|STR\$|SRND|PEEK|GET|ABS|ASC|ATN|COS|EXP|INT|LEN|LOG|RND|SGN|SIN|SQR|TAB|TAN|VAL)|" +
        @"(?<Identifier>[\p{L}_][\p{L}\p{Nd}_]*[$%]?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline);

    internal static IEnumerable<(int Start, int Length, Color Color)> GetSpans(string text)
    {
        // Like BasicParser, recognize compact forms such as FORI=1TO10 and PRINTA$.
        // Strings and REM consume their contents before any keyword matching occurs.
        foreach (Match token in Tokens.Matches(text))
        {
            if (token.Groups["Identifier"].Success) continue;
            var color = token.Groups["Comment"].Success ? Color.ForestGreen
                : token.Groups["String"].Success ? Color.Brown
                : token.Groups["Number"].Success ? Color.DarkCyan
                : token.Groups["Label"].Success ? Color.DarkMagenta
                : token.Groups["Function"].Success ? Color.Teal
                : Color.Blue;
            yield return (token.Index, token.Length, color);
        }
    }
}
