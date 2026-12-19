using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;

namespace A_BASIC_Language.Gui.UserControls.CodeEditor;

// A tolerant lexer, deliberately independent of parsing: incomplete code can still be edited.
public static class BasicSyntax
{
    // A caret inside a word means that word is still being edited. Loading and
    // pasting pass -1, so complete input is normalized immediately.
    internal static string UppercaseKeywords(string text, int caret = -1)
    {
        var result = new StringBuilder(text);
        foreach (Match token in Tokens.Matches(text))
        {
            var length = token.Groups["Comment"].Success ? 3 : token.Length;
            if (!token.Groups["Keyword"].Success && !token.Groups["Function"].Success &&
                !token.Groups["Comment"].Success) continue;

            var end = token.Index + length;
            // Do not change a keyword-shaped prefix of a variable name.
            if (end < text.Length && IsWordCharacter(text[end])) continue;
            if (caret >= token.Index && caret <= end) continue;
            for (var i = token.Index; i < end; i++)
                result[i] = char.ToUpperInvariant(text[i]);
        }
        return result.ToString();
    }

    private static bool IsWordCharacter(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '$' || c == '%' || c == '@';

    private static readonly Regex Tokens = new(
        "(?<String>\"[^\"\\r\\n]*(?:\"|$))|(?<Comment>REM[^\\r\\n]*)|" +
        @"(?<Label>@[\p{L}\p{Nd}_]+)|(?<Number>(?<![\p{L}\p{Nd}_$%])(?:\d+(?:\.\d*)?|\.\d+)(?:[Ee][+-]?\d+)?)|" +
        @"(?<Keyword>(?:USING|GETOBJECT)(?![A-Z0-9$%@])|" +
        @"(?:WRITERECORD|READRECORD|WRITELINE|READLINE|APPEND|RANDOM|WRITE|OPEN|CLOSE|AS)(?![A-Z0-9$%])|RELMOVEBLOCKSPRITE|CREATEBLOCKSPRITE|DELETEBLOCKSPRITE|MOVEBLOCKSPRITE|DIRECTORY|RANDOMIZE|RENUMBER|PRINTAT|GETKEY|RESTORE|GRAPHICS|SCRLOCK|SCROLL|CATALOG|RETURN|LINETO|WINDOW|CURSOR|RESET|SCNCLR|GOSUB|GOTO|(?:ILOAD|DRAW)(?![A-Z0-9$%])|BLOAD|BSAVE|INPUT|PRINT|COLOR|SLEEP|GCLS|PSET|PLOT|BOX|LINE|FAST|SLOW|LOAD|SAVE|STOP|READ|DATA|DEF|FOR|NEXT|DIM|END|GO|ON|OFF|IF|LET|CLS|POKE|THEN|ELSE|STEP|TO|SUB|AND|NOT|OR|HARD|SOFT|DIR|RENUM|FN|\?)|" +
        @"(?<Function>EXECUTE(?=[ \t]*\()|RECORDCOUNT|EOF|DATEDIFF|DATEADD\$|DATETIME\$|DATE\$|TIME\$|ROUND|TIMER|TRES|GRES|CHARAT|KEYDOWN|INKEY\$|BLOCKSPRITECOLLIDE|BLOCKSPRITEX|BLOCKSPRITEY|DATAPOINTER|RIGHT\$|LEFT\$|MID\$|CHR\$|STR\$|SRND|PEEK|GET|ABS|ASC|ATN|COS|EXP|INT|LEN|LOG|RND|SGN|SIN|SQR|TAB|TAN|VAL)|" +
        @"(?<Identifier>[\p{L}_][\p{L}\p{Nd}_]*[$%@]?)",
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
