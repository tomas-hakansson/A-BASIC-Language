using A_BASIC_Language.Language.LanguageParts;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Globalization;
using System.IO;
using A_BASIC_Language.Language.ValueTypes;
using System.Text.RegularExpressions;
using System.Text;
using A_BASIC_Language.Language.LoopInstructions;

namespace A_BASIC_Language.Language.Parsing;

public class BasicParser
{
    private static readonly Regex NamedLabelRegex = new(@"\G@[\p{L}\p{Nd}_]+", RegexOptions.CultureInvariant);
    private static readonly Regex ScreenColumnsRegex = new(@"\G0*(20|40|60|80)", RegexOptions.CultureInvariant);
    private static readonly Regex NotKeywordRegex = new(@"\GNOT(?![A-Z$%])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private readonly string _source;
    private readonly bool _direct;
    private readonly SortedDictionary<int, List<AblEvalValue>> _lines;
    private readonly Dictionary<string, int> _namedLabels = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Action> _pendingJumps = [];
    private int _currentLabel;
    private readonly SortedDictionary<int, List<ValueBase>> _dataLines = new();
    private int _index;
    private readonly List<(int index, string message)> _parseErrors;
    private bool _parsingIf;
    private int? _onJumpKeywordIndex;
    private bool _parsingIfCondition;
    private int _generatedLabel;
    private List<AblEvalValue>? _expressionTarget;
    private readonly List<(int Index, int Length, int Number)>? _lineNumbers;
    public ParseResult Result { get; }

    public BasicParser(string source, bool direct = false) : this(source, direct, null)
    {
    }

    private BasicParser(string source, bool direct, List<(int Index, int Length, int Number)>? lineNumbers)
    {
        Result = new ParseResult();
        _direct = direct;
        _lineNumbers = lineNumbers;
        //Note: Initialisation:
        // Normalize once: every parser routine sees a single newline convention.
        source = source.Replace("\r\n", "\n").Replace('\r', '\n');
        _source = direct ? "0 " + source : source;
        _lines = new SortedDictionary<int, List<AblEvalValue>>();
        _parseErrors = [];

        //Note: The parsing begins:
        try
        {
            AProgram();
            if (_parseErrors.Count == 0)
            {
                foreach (var resolve in _pendingJumps)
                    resolve();
            }

            if (_parseErrors.Any())
            {
                Result.Success = false;
                Result.Errors.AddRange(_parseErrors.Select(e => e.message));
            }
            else
            {
                var evalValues = _lines.SelectMany(v => v.Value).ToList();
                Dictionary<int, int> labelIndex = new();

                for (var i = 0; i < evalValues.Count; i++)
                {
                    if (evalValues[i] is AblLabel label)
                        labelIndex.Add(label.Value, i);
                }

                Result.DataValues.AddRange(_dataLines.SelectMany(line => line.Value));
                Result.Success = true;
                Result.EvalValues = new InstructionList(evalValues);
                Result.LabelIndex = labelIndex;
                Result.NamedLabels = new ReadOnlyDictionary<string, int>(_namedLabels);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException or OverflowException or IndexOutOfRangeException or NotImplementedException)
        {
            Result.Success = false;
            Result.Errors.Add(FormatDiagnostic(ex.Message));
        }
    }

    internal static string Renumber(string source, int start, int step)
    {
        var locations = new List<(int Index, int Length, int Number)>();
        var parser = new BasicParser(source, false, locations);

        if (!parser.Result.Success)
            throw new InvalidOperationException(parser.Result.Errors.First());

        var newNumbers = new Dictionary<int, int>();
        long next = start;

        foreach (var number in parser._lines.Keys)
        {
            if (next > int.MaxValue)
                throw new InvalidOperationException("RENUMBER exceeds the line number range.");

            newNumbers.Add(number, (int)next);
            next += step;
        }

        var result = new StringBuilder(parser._source.Length);
        var position = 0;

        foreach (var (index, length, number) in locations)
        {
            if (!newNumbers.TryGetValue(number, out var replacement))
                continue;

            result.Append(parser._source, position, index - position);
            result.Append(replacement.ToString(CultureInfo.InvariantCulture));
            position = index + length;
        }

        result.Append(parser._source, position, parser._source.Length - position);
        return result.ToString();
    }

    //program => line*
    private void AProgram()
    {
        while (_index < _source.Length)
        {
            SkipWhitespace();

            if (Maybe('\n'))
                continue;

            if (_index >= _source.Length)
                break;

            if (!ALabel())
            {
                ParseError("Expected a numbered BASIC line");
                SkipLine();
                continue;
            }

            if (!TryDeclareNamedLabel() || Maybe(':'))
                OneOrMoreStatements();
            SkipWhitespace();

            if (_index >= _source.Length || _source[_index] == '\n')
                continue;

            ParseError("Unexpected text after statement");
            SkipLine();
        }
    }

    private bool ALabel()
    {
        Regex isLabel = new(@"\G(?<label>\d+)[^\S\n]*[A-Za-z?@]", RegexOptions.CultureInvariant);
        var match = isLabel.Match(_source, _index);

        if (!match.Success)
            return false;

        var matched = false;
        var mg = match.Groups.Cast<Group>().First(g => g.Name == "label");

        if (mg == null)
            return matched;

        matched = true;
        _index += mg.Length;
        _currentLabel = int.Parse(mg.Value);
        _lineNumbers?.Add((mg.Index, mg.Length, _currentLabel));
        //Note: We prime the next line by adding a new label to _lines.
        _lines.Add(_currentLabel, [new AblLabel(_currentLabel)]);
        SkipWhitespace();
        var lineEnd = _source.IndexOf('\n', _index);
        if (lineEnd < 0)
            lineEnd = _source.Length;
        Result.SourceLines[_currentLabel] = _source.Substring(_index, lineEnd - _index).Trim();
        return matched;
    }

    private bool TryDeclareNamedLabel()
    {
        if (_direct || !TryReadNamedLabel(out var name))
            return false;

        if (_namedLabels.ContainsKey(name))
            ParseError($"Duplicate label '{name}'.");
        else
            _namedLabels.Add(name, _currentLabel);

        return true;
    }

    private bool TryReadNamedLabel(out string name)
    {
        var match = NamedLabelRegex.Match(_source, _index);
        name = match.Value;
        if (!match.Success)
            return false;

        _index += match.Length;
        SkipWhitespace();
        return true;
    }

    private Func<int>? ReadNamedJumpTarget()
    {
        var start = _index;
        if (!TryReadNamedLabel(out var name))
            return null;

        var error = FormatDiagnostic($"Undefined label '{name}'.", start);
        return () =>
        {
            if (_namedLabels.TryGetValue(name, out var lineNumber))
                return lineNumber;

            _parseErrors.Add((start, error));
            return 0;
        };
    }

    private void GeneratePendingJump(Func<AblEvalValue> resolve)
    {
        var line = _lines[_currentLabel];
        var index = line.Count;
        line.Add(new AblEvalValue());
        _pendingJumps.Add(() => line[index] = resolve());
    }

    //OneOrMoreStatements => aStatementWithParts (: aStatementWithParts)*
    private void OneOrMoreStatements(Match? match = null)
    {
        AStatementPlusParts(match);

        while (Maybe(':'))
            AStatementPlusParts();
    }

    private void AStatementPlusParts(Match? isStatement = null)
    {
        //This is the tricky part.

        isStatement ??= StatementRegex().Match(_source, _index);

        if (isStatement.Success)
        {
            var match = isStatement.Groups.Cast<Group>().First(g => g.Name == "statement");

            if (match != null)
            {
                var statement = match.Value.ToUpperInvariant();
                if (statement != "GO")
                {
                    //Note: Since 'GO' is ambiguous and can be either Go or GOTO we handle this differently.
                    _index += match.Length;
                    SkipWhitespace();
                }

                switch (statement)
                {
                    case "USING":
                        Using();
                        break;
                    case "GETOBJECT":
                        GetObject();
                        break;
                    case "RESTORE":
                        Generate(new AblProcedure("RESTORE"));
                        break;
                    case "DIRECTORY":
                    case "DIR":
                    case "CATALOG":
                        if (AtStatementEnd())
                        {
                            Generate(new AblProcedure("DIRECTORY"));
                        }
                        else
                        {
                            Expression();
                            if (!AtStatementEnd())
                                throw new InvalidOperationException("DIRECTORY accepts zero arguments or one string argument.");
                            Generate(new AblProcedure("#DIRECTORY-ARGUMENT"));
                        }
                        break;
                    case "READ":
                        Read();
                        break;
                    case "DATA":
                        Data();
                        break;
                    case "DEF":
                        DefineFunction();
                        break;
                    case "FOR":
                        For();
                        break;
                    case "NEXT":
                        Next();
                        break;
                    case "DIM":
                        Dim();
                        break;
                    case "RETURN":
                        Generate(new AblProcedure("RETURN"));
                        break;
                    case "END":
                        Generate(new AblProcedure("#END-PROGRAM"));
                        break;
                    case "GO":
                        Goto();// Handles GOTO, GO TO, GOSUB and GO SUB.
                        break;
                    case "ON":
                        OnGoto();
                        break;
                    case "IF":
                        //Note: Since if statements can have statements as branches their parsing must handled differently
                        //          so these flags allow the relevant code to handle these special cases.
                        //Note: This won't work for nested ifs but that will probably not cause problems.
                        _parsingIf = true;
                        If();
                        _parsingIf = false;
                        break;
                    case "INPUT":
                        Input();
                        break;
                    case "GETKEY":
                        GetKey();
                        break;
                    case "LET":
                        Let();
                        break;
                    case "PRINT":
                    case "?":
                        Print();
                        break;
                    case "PRINTAT":
                        ParseFixedArguments(statement, 3, "#PRINTAT-WITH-COLOR");
                        break;
                    case "RELMOVEBLOCKSPRITE":
                        ParseFixedArguments(statement, 3);
                        break;
                    case "CREATEBLOCKSPRITE":
                        ParseFixedArguments(statement, 5);
                        break;
                    case "MOVEBLOCKSPRITE":
                        ParseFixedArguments(statement, 3, "#MOVEBLOCKSPRITE-WITH-CHARACTER");
                        break;
                    case "DELETEBLOCKSPRITE":
                        if (AtStatementEnd())
                            Generate(new AblProcedure("#DELETE-ALL-BLOCKSPRITES"));
                        else
                        {
                            Expression();
                            Generate(new AblProcedure(statement));
                        }
                        break;
                    case "CLS":
                    case "SCNCLR":
                        ClearScreen(statement);
                        break;
                    case "GCLS":
                        if (!AtStatementEnd())
                        {
                            ParseError("GCLS does not accept arguments.");
                            SkipStatement();
                        }
                        else
                            Generate(new AblProcedure("GCLS"));
                        break;
                    case "WINDOW":
                        Window();
                        break;
                    case "SCRLOCK":
                        ScrollLock();
                        break;
                    case "CURSOR":
                        Cursor();
                        break;
                    case "RESET":
                        Reset();
                        break;
                    case "PSET":
                    case "PLOT":
                        ParseFixedArguments("PSET", 2, "#PSET-WITH-COLOR");
                        break;
                    case "ILOAD":
                        ParseFixedArguments("ILOAD", 2);
                        break;
                    case "DRAW":
                        ParseFixedArguments("DRAW", 3, "#DRAW-WITH-TRANSPARENCY");
                        break;
                    case "BOX":
                        Box();
                        break;
                    case "LINE":
                        ParseFixedArguments("LINE", 4, "#LINE-WITH-COLOR");
                        break;
                    case "LINETO":
                        ParseFixedArguments("LINETO", 2, "#LINETO-WITH-COLOR");
                        break;
                    case "FAST":
                    case "SLOW":
                        if (_direct)
                        {
                            ParseError(statement + " is only allowed in numbered program lines");
                            SkipStatement();
                        }
                        else
                            Generate(new AblProcedure(statement));
                        break;
                    case "GRAPHICS":
                        Expression();

                        if (Maybe(','))
                            Expression();
                        else
                            Generate(new AblNumber(0));
                        
                        Generate(new AblProcedure("GRAPHICS"));
                        break;
                    case "SCROLL":
                    case "SLEEP":
                        Expression();
                        Generate(new AblProcedure(statement));
                        break;
                    case "COLOR":
                        Color();
                        break;
                    case "POKE":
                        Poke();
                        break;
                    case "OPEN":
                        OpenTextFile();
                        break;
                    case "CLOSE":
                    case "READLINE":
                    case "WRITELINE":
                    case "READRECORD":
                    case "WRITERECORD":
                        TextFileStatement(statement);
                        break;
                    case "BSAVE":
                        BinarySave();
                        break;
                    case "BLOAD":
                        Expression();

                        if (Maybe(','))
                        {
                            Expression();
                            Generate(new AblProcedure("BLOADAT"));
                        }
                        else
                        {
                            Generate(new AblProcedure("BLOAD"));
                        }

                        break;
                    case "RANDOMIZE":
                        Generate(new AblProcedure("RANDOMIZE"));
                        break;
                    case "LOAD":
                    case "SAVE":
                        if (!_direct)
                        {
                            ParseError($"{statement} is only allowed in direct mode");
                            SkipStatement();
                            break;
                        }

                        Expression();

                        if (statement == "LOAD")
                        {
                            if (Maybe(','))
                                Expression();
                            else
                                Generate(new AblNumber(0));
                        }
                        Generate(new AblProcedure(statement));
                        break;
                    case "RENUM":
                    case "RENUMBER":
                        ParseError("RENUMBER must be entered as a standalone direct command");
                        SkipStatement();
                        break;
                    case "REM":
                        SkipLine();
                        break;
                    case "STOP":
                        Generate(new AblProcedure("#STOP-PROGRAM"));
                        break;
                    default:
                        throw new NotImplementedException("the given statement has not been implemented yet.");
                }
            }
            else
            {
                //something went wrong.
            }
        }
        else if (LooksLikeAssignment())
        {
            Let();
        }
        else
        {
            var name = VariableRegex().Match(_source, _index);
            ParseError(name.Success ? $"Unknown statement '{name.Value}'" : "Expected a BASIC statement or variable assignment");
            SkipStatement();
        }
    }

    // Look ahead without consuming input or generating instructions. LET may be
    // omitted only when a scalar or indexed variable is followed by '='.
    private bool LooksLikeAssignment()
    {
        var name = VariableRegex().Match(_source, _index);

        if (!name.Success)
            return false;

        if (Regex.IsMatch(_source.Substring(_index), @"^[A-Za-z][A-Za-z0-9]*@\s*\.\s*[A-Za-z][A-Za-z0-9]*[$%]?\s*="))
            return true;

        var position = _index + name.Length;
        SkipSpaces();

        if (position < _source.Length && (_source[position] == '$' || _source[position] == '%'))
            position++;

        SkipSpaces();

        if (position < _source.Length && _source[position] == '(')
        {
            var depth = 0;
            var quoted = false;

            do
            {
                var c = _source[position++];

                if (c == '\n')
                    return false;

                if (c == '"')
                    quoted = !quoted;

                if (!quoted)
                {
                    if (c == ':')
                        return false;

                    if (c == '(')
                        depth++;

                    if (c == ')')
                        depth--;
                }
            } while (position < _source.Length && depth > 0);

            if (depth != 0 || quoted)
                return false;

            SkipSpaces();
        }

        return position < _source.Length && _source[position] == '=';

        void SkipSpaces()
        {
            while (position < _source.Length && _source[position] != '\n' && char.IsWhiteSpace(_source[position]))
                position++;
        }
    }

    private void Read()
    {
        if (_direct)
        {
            ParseError("READ is only allowed in numbered program lines");
            SkipStatement();
            return;
        }

        do
        {
            var variable = ASetVariable(true);

            if (!variable.Success)
                return;

            Generate(new AblRead(variable.FullName, variable.DimVariable));
        } while (Maybe(','));
    }

    // DATA contains literals only and never emits executable instructions.
    private void Data()
    {
        if (_direct)
        {
            ParseError("DATA is only allowed in numbered program lines");
            SkipStatement();
            return;
        }

        var values = new List<ValueBase>();

        do
        {
            if (Maybe('"', false))
            {
                if (!AString(out var text))
                    throw new InvalidOperationException("Unterminated string in DATA.");

                values.Add(new StringValue(text));
            }
            else
            {
                var negative = Maybe('-');

                if (!negative)
                    Maybe('+');

                var literal = ANumber();

                if (literal.Length == 0)
                    throw new InvalidOperationException("Expected a numeric or quoted string literal in DATA.");

                var number = double.Parse(literal, NumberStyles.Float, CultureInfo.InvariantCulture);

                if (negative)
                    number = -number;

                if (double.IsInfinity(number) || double.IsNaN(number))
                    throw new InvalidOperationException("Numeric literal in DATA is out of range.");

                values.Add(ValueBase.GetValueType(number));
            }
        } while (Maybe(','));

        if (_index < _source.Length && _source[_index] != '\n' && _source[_index] != ':' && !(_parsingIf && Maybe("ELSE", incrementIfFound: false)))
            throw new InvalidOperationException("Expected comma or end of DATA statement.");

        if (!_dataLines.TryGetValue(_currentLabel, out var lineValues))
            _dataLines.Add(_currentLabel, lineValues = []);

        lineValues.AddRange(values);
    }

    private void For()
    {
        var variable = ASetVariable(true);

        if (!variable.Success || variable.DimVariable || variable.TypeSpecifier == "$")
        {
            ParseError("FOR requires a numeric scalar variable");
            SkipStatement();
            return;
        }

        if (!Maybe('='))
        {
            ParseError("Expected = after FOR variable");
            SkipStatement();
            return;
        }

        Expression();

        if (!Maybe("TO"))
        {
            ParseError("Expected TO in FOR");
            SkipStatement();
            return;
        }

        Expression();

        if (Maybe("STEP"))
            Expression();
        else
            Generate(new AblNumber(1));

        Generate(new AblFor(variable.FullName));
    }

    private void Next()
    {
        do
        {
            var match = VariableRegex().Match(_source, _index);
            var name = "";

            if (match.Success)
            {
                var variable = ASetVariable(true);
                if (!variable.Success || variable.DimVariable || variable.TypeSpecifier == "$")
                    throw new InvalidOperationException("NEXT requires a numeric scalar variable.");
                name = variable.FullName;
            }

            Generate(new AblNext(name));
        } while (Maybe(','));
    }

    //dim => DIM unset-variable ("," unset-variable)*
    private void Dim()
    {
        UnsetVariable();

        while (Maybe(','))
            UnsetVariable();

        return;

        void UnsetVariable()
        {
            var result = ASetVariable(true);

            if (!result.Success)
                return;

            if (result.DimVariable)
                Generate(new AblDimCreation(result.FullName));
            else
                Generate(new AblVariable(result.FullName));
        }
    }

    private void Goto()
    {
        var gosub = JumpKeyword();
        JumpTargetExpression();
        Generate(new AblProcedure(gosub ? "GOSUB" : "GOTO"));
    }

    private void JumpTargetExpression()
    {
        if (ReadNamedJumpTarget() is { } resolve)
        {
            GeneratePendingJump(() => new AblNumber(resolve()));
            return;
        }

        var start = _index;
        Expression();

        if (_lineNumbers == null)
            return;

        var target = _source.Substring(start, _index - start).TrimEnd();
        
        if (Regex.IsMatch(target, @"\A[0-9]+\z") && int.TryParse(target, out var number))
            _lineNumbers.Add((start, target.Length, number));
    }

    // Shared by ordinary jumps and ON dispatch, including the spaced spellings.
    private bool JumpKeyword()
    {
        if (Maybe("GOSUB"))
            return true;

        if (Maybe("GOTO"))
            return false;

        if (Maybe("GO"))
        {
            if (Maybe("SUB"))
                return true;

            if (Maybe("TO"))
                return false;
        }

        throw new InvalidOperationException("Expected GOTO, GO TO, GOSUB or GO SUB.");
    }

    // ON expression (GOTO | GOSUB) target (, target)*
    private void OnGoto()
    {
        if (_direct)
        {
            ParseError("ON GOTO/GOSUB is only allowed in numbered program lines");
            SkipStatement();
            return;
        }

        // Bound variable names in compact selectors such as IGOTO2300.
        var previousBoundary = _onJumpKeywordIndex;
        _onJumpKeywordIndex = FindOnJumpKeyword();

        try
        {
            Expression();
        }
        finally
        {
            _onJumpKeywordIndex = previousBoundary;
        }

        var gosub = JumpKeyword();
        var targets = new List<Func<int>>();

        do
        {
            if (ReadNamedJumpTarget() is { } resolve)
            {
                targets.Add(resolve);
                continue;
            }

            var target = Regex.Match(_source.Substring(_index), @"^[0-9]+");

            if (!target.Success || !int.TryParse(target.Value, out var lineNumber))
                throw new InvalidOperationException("Expected a line number or label in ON jump list.");

            targets.Add(() => lineNumber);
            _lineNumbers?.Add((_index, target.Length, lineNumber));
            _index += target.Length;
            SkipWhitespace();
        } while (Maybe(','));

        GeneratePendingJump(() => new AblOnGoto(targets.Select(resolve => resolve()), gosub));
    }

    private int? FindOnJumpKeyword()
    {
        var depth = 0;
        var inString = false;

        var keyword = new Regex(@"\GGO[ \t]*(?:TO|SUB)(?=[ \t]*[0-9@])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        for (var i = _index; i < _source.Length; i++)
        {
            var c = _source[i];

            if (c == '\n')
                break;

            if (c == '"')
                inString = !inString;

            if (inString)
                continue;

            if (c == ':')
                break;

            if (c == '(')
                depth++;
            else if (c == ')')
                depth--;
            else if (depth == 0 && keyword.IsMatch(_source, i))
                return i;
        }

        return null;
    }

    //if         => IF boolean-expr THEN body (ELSE body)?
    //body       => numeric-expr | statements
    //statements => statement (: statement)*
    private void If()
    {
        /*
            IF expr THEN this ELSE that
            Is compiled to the following (10 and 20 are placeholder values.):
            expr #10 #IF-FALSE-GOTO this #20 GOTO 10 that 20
         */

        var falseBranchLabel = GetGeneratedLabel();
        var previousCondition = _parsingIfCondition;
        _parsingIfCondition = true;

        try
        {
            Expression();
        }
        finally
        {
            _parsingIfCondition = previousCondition;
        }

        Generate(new AblNumber(falseBranchLabel), new AblProcedure("#IF-FALSE-GOTO"));

        if (!Maybe("THEN"))
        {
            ParseError("Expected 'THEN' statement in 'IF' statement");
            //Note: Since an if statements can have multiple statements in its bodies,
            //  each separated by ':', and since we're in the test and haven't even
            //  reached either body, SkipStatement() is the wrong choice as it could
            //  skip further into the if statement even though we've return from it.
            SkipLine();
            return;
        }

        Body();
        var endBranchLabel = GetGeneratedLabel();
        Generate(new AblNumber(endBranchLabel), new AblProcedure("GOTO"));
        Generate(new AblLabel(falseBranchLabel));

        if (Maybe("ELSE"))
            Body();

        Generate(new AblLabel(endBranchLabel));
        return;

        void Body()
        {
            //Note: The body can contain either a statement, a variable or an expression.
            var isStatement = StatementRegex().Match(_source, _index);

            if (isStatement.Success)
            {
                OneOrMoreStatements(isStatement);
            }
            else
            {
                var isVariable = VariableRegex().Match(_source, _index);

                if (isVariable.Success)
                {
                    var match = isVariable.Groups.Cast<Group>().First(g => g.Name == "var");

                    if (match.Value.StartsWith("FN", StringComparison.InvariantCultureIgnoreCase))
                    {
                        //Note: this is a user defined function.
                        JumpTargetExpression();
                        Generate(new AblProcedure("GOTO"));
                    }
                    else
                    {
                        var variableEnd = _index + match.Length;

                        if (variableEnd < _source.Length && _source[variableEnd] is '$' or '%')
                            variableEnd++;

                        var index = GetNextNonWhitespaceIndex(startAt: variableEnd);

                        if (index == -1)
                        {
                            ParseError("Expected either a variable of assignment operator in 'IF' statement, got EOF");
                            return;
                        }

                        // An array reference may be an assignment or an implicit jump target.
                        if (_source[index] == '(')
                        {
                            var depth = 0;
                            var inString = false;

                            for (var i = index; i < _source.Length && _source[i] != '\n'; i++)
                            {
                                if (_source[i] == '"')
                                    inString = !inString;

                                if (inString)
                                    continue;

                                if (_source[i] == '(')
                                {
                                    depth++;
                                }
                                else if (_source[i] == ')' && --depth == 0)
                                {
                                    index = GetNextNonWhitespaceIndex(i + 1);
                                    break;
                                }
                            }
                        }

                        if (index >= 0 && _source[index] == '=')
                        {
                            OneOrMoreStatements(); //Note: Is assignment.
                        }
                        else
                        {
                            JumpTargetExpression();
                            Generate(new AblProcedure("GOTO"));
                        }
                    }
                }
                else if (_index >= _source.Length || char.IsWhiteSpace(_source[_index]))
                {
                    ParseError("Expected an IF body");
                }
                else
                {
                    JumpTargetExpression();
                    Generate(new AblProcedure("GOTO"));
                }
            }
        }
    }

    private void ParseError(string message) =>
        _parseErrors.Add((_index, FormatDiagnostic(message)));

    private void Using()
    {
        if (Result.ExpansionModule.HasValue)
            throw new InvalidOperationException("Only one USING statement is allowed per program.");

        if (!AString(out var name) || !AtStatementEnd() || string.IsNullOrWhiteSpace(name) ||
            name != name.Trim() || name.EndsWith(".", StringComparison.Ordinal) ||
            name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new InvalidOperationException("USING requires a quoted DLL file name without a path or .dll extension.");
        }

        Result.ExpansionModule = (name + ".dll", _currentLabel);
    }

    private void GetObject()
    {
        if (!Maybe('"', false))
        {
            var source = ReadObjectVariable("GETOBJECT");
            if (!Maybe(','))
                throw new InvalidOperationException("Expected a comma after the GETOBJECT source object.");
            Expression();
            if (!Maybe(','))
                throw new InvalidOperationException("Expected a comma before the GETOBJECT target object.");
            var target = ReadObjectVariable("GETOBJECT");
            if (!AtStatementEnd())
                throw new InvalidOperationException("Unexpected text after GETOBJECT variable.");
            Generate(new AblString(source), new AblString(target), new AblProcedure("#GETOBJECT-FROM-OBJECT"));
            return;
        }

        if (!AString(out var className) || string.IsNullOrWhiteSpace(className) || !Maybe(','))
            throw new InvalidOperationException("GETOBJECT requires a quoted class name followed by a comma.");

        var variable = ReadObjectVariable("GETOBJECT");

        if (!AtStatementEnd())
            throw new InvalidOperationException("Unexpected text after GETOBJECT variable.");

        Generate(new AblString(className), new AblString(variable), new AblProcedure("GETOBJECT"));
    }

    private string ReadObjectVariable(string operation)
    {
        var variable = VariableRegex().Match(_source, _index);

        if (!variable.Success || _index + variable.Length >= _source.Length || _source[_index + variable.Length] != '@')
        {
            throw new InvalidOperationException($"{operation} requires an @ variable.");
        }

        _index += variable.Length + 1;
        SkipWhitespace();
        return variable.Value + "@";
    }

    private string FormatDiagnostic(string message, int? position = null)
    {
        // Direct commands have a synthetic label used only for parsing.
        if (_direct)
            return message;

        var index = position ?? _index;
        var column = index - _source.LastIndexOf('\n', Math.Max(0, index - 1));
        return $"Line {_currentLabel}, column {column}: {message}";
    }

    //Note: Made negative because all valid BASIC labels are positive so there won't be a conflict.
    private int GetGeneratedLabel() =>
        --_generatedLabel;

    private void GetKey()
    {
        if (AtStatementEnd())
        {
            Generate(new AblProcedure("#INPUT-START"), new AblProcedure("#GETKEY-DISCARD"), new AblProcedure("#INPUT-END"));
            return;
        }

        do
        {
            // Each target is a restartable wait, including its array subscript calculation.
            Generate(new AblProcedure("#INPUT-START"));
            var variable = ASetVariable(true);

            if (!variable.Success)
                return;
            
            Generate(new AblProcedure(variable.TypeSpecifier == "$" ? "#GETKEY-STRING" : "#GETKEY-NUMBER"), ASetVariable_Helper(variable), new AblProcedure("#INPUT-END"));
        } while (Maybe(','));
    }

    //input => INPUT (prompt-string [;])? unset-variable (, unset-variable)*
    private void Input()
    {
        Generate(new AblProcedure("#VISIBLE-INPUT-START"));
        Prompt();
        Generate(new AblString("? "), new AblProcedure("#WRITE"));
        var inputInstructions = _expressionTarget ?? _lines[_currentLabel];
        var inputStart = inputInstructions.Count;
        var inputTypes = new StringBuilder();

        if (!UnsetVariable())
            return;

        while (Maybe(','))
        {
            if (!UnsetVariable())
                return;
        }

        inputInstructions.InsertRange(inputStart, [new AblString(inputTypes.ToString()), new AblProcedure("#INPUT-BEGIN")]);
        Generate(new AblProcedure("#INPUT-END"));
        return;

        void Prompt()
        {
            if (!AString(out var newString))
                return;

            if (!Maybe(';'))
            {
                ParseError("Expected semicolon in 'INPUT' statement");
                SkipStatement();
                return;
            }

            Generate(new AblString(newString), new AblProcedure("#WRITE"));
        }

        bool UnsetVariable()
        {
            var v = ASetVariable(true);

            if (!v.Success)
                return false;

            var assignmentType = ASetVariable_Helper(v);
            inputTypes.Append(v.TypeSpecifier == "$" ? '$' : v.TypeSpecifier == "%" ? '%' : 'F');

            switch (v.TypeSpecifier)
            {
                case "$":
                    Generate(new AblProcedure("#INPUT-STRING"), assignmentType);
                    break;
                case "%":
                    Generate(new AblProcedure("#INPUT-INT"), assignmentType);
                    break;
                default:
                    Generate(new AblProcedure("#INPUT-FLOAT"), assignmentType);
                    break;
            }
            return true;
        }
    }

    private string FileAlias()
    {
        SkipWhitespace();
        var match = Regex.Match(_source.Substring(_index), @"^[A-Z][A-Z0-9]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        
        if (!match.Success) throw
            new InvalidOperationException("Expected a file alias (letters and digits, starting with a letter).");
        
        _index += match.Length;
        return match.Value.ToUpperInvariant();
    }

    private void FileKeyword(string word)
    {
        SkipWhitespace();
        var match = Regex.Match(_source.Substring(_index), "^" + word + @"(?![A-Z0-9$%])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        
        if (!match.Success)
            throw new InvalidOperationException("Expected " + word + " in OPEN.");

        _index += match.Length;
    }

    private void OpenTextFile()
    {
        Expression();
        FileKeyword("FOR");
        var mode = FileAlias();

        if (mode is not ("READ" or "WRITE" or "APPEND" or "RANDOM"))
            throw new InvalidOperationException("OPEN mode must be READ, WRITE, APPEND or RANDOM.");
        
        FileKeyword("AS");
        var alias = FileAlias();
        Generate(new AblString(mode), new AblString(alias), new AblProcedure("#FILE-OPEN"));
    }

    private void TextFileStatement(string statement)
    {
        var alias = FileAlias();
        
        if (statement == "CLOSE")
        {
            Generate(new AblString(alias), new AblProcedure("#FILE-CLOSE"));
            return;
        }

        if (!Maybe(','))
            throw new InvalidOperationException("Expected comma after file alias.");
        
        if (statement is "READRECORD" or "WRITERECORD")
        {
            Expression();
            if (!Maybe(',')) throw new InvalidOperationException("Expected comma after record number.");
        }

        if (statement is "READLINE" or "READRECORD")
        {
            // Save the record number before the target emits any array subscripts.
            if (statement == "READRECORD")
                Generate(new AblProcedure("#FILE-RECORD-NUMBER"));
            
            var target = ASetVariable(true);

            if (!target.Success || target.TypeSpecifier != "$")
                throw new InvalidOperationException(statement + " requires a string variable or string array element.");
            
            Generate(new AblString(alias), new AblProcedure("#FILE-" + statement), ASetVariable_Helper(target));
        }
        else
        {
            Expression();
            Generate(new AblString(alias), new AblProcedure("#FILE-" + statement));
        }
    }

    //let => 'LET'? unset-variable = expression
    private void Let()
    {
        var v = ASetVariable(true);

        if (!v.Success)
            return;

        if (!Maybe('='))
        {
            ParseError("Expected equal sign in 'LET' statement");
            SkipStatement();
            return;
        }

        Expression();
        Generate(ASetVariable_Helper(v));
    }

    private static AblEvalValue ASetVariable_Helper(ParseResultSet r)
    {
        var fullName = r.FullName;

        if (r.DimVariable)
            return new AblDimAssignment(fullName);

        return new AblAssignment(fullName);
    }

    // set-variable => name index?
    // name         => user-defined-name type-specifier?
    // index        => '(' index-value ')'
    // index-value  => expression (',' expression)*
    /// <summary>
    /// A variable with a value.
    /// </summary>
    private ParseResultSet ASetVariable(bool assignmentMode = false)
    {
        /*
        What's a set variable? It's a variable that has a value, together with an optional index.
        Examples:
        x
        y(4)
        z(2,9)
        A set variable can have set variables in its indices:
        a(x, y)
        b(4, s)
        These set variables can have indices in turn:
        b(1, c(x, y))
        Naturally the depth is arbitrary.
        indices have the type int and floats that can be ints. This means that any expression which produces that can be found in the index position:
        x(1+2)
        Naturally this to can have arbitrary depth and complexity.
         */

        string fullName, typeSpecifier;
        var dimVariable = false;

        if (!Name() || !Index())
            return new ParseResultSet(false, "", "", false);

        return new ParseResultSet(true, fullName, typeSpecifier, dimVariable);

        bool Name()
        {
            fullName = string.Empty;
            typeSpecifier = string.Empty;

            var isVariable = _onJumpKeywordIndex is { } boundary && boundary >= _index
                ? VariableRegex().Match(_source, _index, boundary - _index)
                : VariableRegex().Match(_source, _index);

            if (_parsingIfCondition && isVariable.Success)
            {
                var keyword = Regex.Match(isVariable.Value, "AND|OR|THEN",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

                if (keyword.Success)
                    isVariable = VariableRegex().Match(_source, _index, keyword.Index);
            }

            if (!isVariable.Success)
            {
                ParseError($"Expected variable in {nameof(ASetVariable)}");
                SkipStatement();
                return false;
            }

            var varMatch = isVariable.Groups.Cast<Group>().First(g => g.Name == "var");
            _index += varMatch.Length;
            SkipWhitespace();

            if (OneOf(out var ts, "$", "%"))
                typeSpecifier = ts;

            fullName = varMatch.Value + typeSpecifier;
            if (typeSpecifier.Length == 0 && Maybe('@'))
            {
                if (!Maybe('.'))
                    throw new InvalidOperationException("Expected . after object variable.");
                var property = VariableRegex().Match(_source, _index);
                if (!property.Success)
                    throw new InvalidOperationException("Expected property name after .");
                _index += property.Length;
                SkipWhitespace();
                if (OneOf(out var propertyType, "$", "%"))
                    typeSpecifier = propertyType;
                fullName += "@." + property.Value + typeSpecifier;
                if (Maybe('(', false))
                    throw new InvalidOperationException("Indexed properties are not supported.");
            }
            SkipWhitespace();
            return true;
        }

        bool Index()
        {
            if (!Maybe('('))
            {
                if (!assignmentMode)
                    Generate(new AblVariable(fullName));

                return true;
            }

            dimVariable = true;
            IndexValue();
            
            if (!Maybe(')'))
            {
                ParseError($"Expected closing parenthesis sign in {nameof(ASetVariable)}");
                SkipStatement();
                return false;
            }
            
            if (assignmentMode)
                return true;
            
            Generate(new AblDimVariable(fullName));
            return true;

            void IndexValue()
            {
                Expression();
                var dimensionCount = 1;

                while (Maybe(','))
                {
                    Expression();
                    dimensionCount++;
                }

                Generate(new AblNumber(dimensionCount));
            }
        }
    }

    // COLOR target, color: both arguments are required numeric expressions.
    private void Color()
    {
        Expression();

        if (!Maybe(','))
            throw new InvalidOperationException("Expected comma between COLOR arguments.");

        Expression();
        Generate(new AblProcedure("COLOR"));
    }

    private void ParseFixedArguments(string statement, int argumentCount, string? procedureWithOptionalArgument = null)
    {
        for (var argument = 0; argument < argumentCount; argument++)
        {
            if (argument > 0 && !Maybe(','))
            {
                ParseError($"Expected comma between {statement} arguments.");
                SkipStatement();
                return;
            }

            Expression();
        }

        if (procedureWithOptionalArgument != null && Maybe(','))
        {
            Expression();
            Generate(new AblProcedure(procedureWithOptionalArgument));
            return;
        }

        Generate(new AblProcedure(statement));
    }

    private void Box()
    {
        int count = 0;
        do
        {
            Expression();
            count++;
        } while (count < 6 && Maybe(','));

        if (count < 4 || !AtStatementEnd())
        {
            ParseError("BOX requires four, five or six arguments.");
            SkipStatement();
            return;
        }
        Generate(new AblProcedure(count == 6 ? "#BOX-WITH-COLOR" : count == 5 ? "#BOX-WITH-FILL" : "BOX"));
    }

    private void Reset()
    {
        var hard = Maybe("HARD");
        
        if (!hard)
            Maybe("SOFT");

        if (!AtStatementEnd())
        {
            ParseError("RESET accepts SOFT or HARD.");
            SkipStatement();
            return;
        }

        Generate(new AblNumber(hard ? 1 : 0), new AblProcedure("RESET"));
    }

    private void ScrollLock()
    {
        var enabled = Maybe("ON");
        if ((!enabled && !Maybe("OFF")) || !AtStatementEnd())
        {
            ParseError("SCRLOCK requires ON or OFF.");
            SkipStatement();
            return;
        }
        Generate(new AblNumber(enabled ? 1 : 0), new AblProcedure("SCRLOCK"));
    }

    private void Cursor()
    {
        var visible = Maybe("ON");
        
        if ((!visible && !Maybe("OFF")) || !AtStatementEnd())
        {
            ParseError("CURSOR requires ON or OFF.");
            SkipStatement();
            return;
        }

        Generate(new AblNumber(visible ? 1 : 0), new AblProcedure("CURSOR"));
    }

    private void BinarySave()
    {
        Expression();
        
        for (var argument = 0; argument < 2; argument++)
        {
            if (!Maybe(','))
            {
                ParseError("Expected comma between BSAVE arguments.");
                SkipStatement();
                return;
            }

            Expression();
        }

        Generate(new AblProcedure("BSAVE"));
    }

    private void Poke()
    {
        Expression();

        if (!Maybe(','))
        {
            ParseError("Expected comma between POKE arguments.");
            SkipStatement();
            return;
        }

        Expression();
        Generate(new AblProcedure("POKE"));
    }

    private void ClearScreen(string statement)
    {
        var columns = 0;

        if (!AtStatementEnd())
        {
            if (_direct)
            {
                ParseError($"{statement} accepts a resolution argument only in numbered program lines.");
                SkipStatement();
                return;
            }

            var width = ScreenColumnsRegex.Match(_source, _index);
            
            if (width.Success)
            {
                _index += width.Length;
                SkipWhitespace();
                columns = int.Parse(width.Groups[1].Value, CultureInfo.InvariantCulture);
            }

            if (!width.Success || !AtStatementEnd())
            {
                ParseError($"{statement} requires 20, 40, 60 or 80 columns.");
                SkipStatement();
                return;
            }
        }

        Generate(new AblNumber(columns), new AblProcedure("CLS"));
    }

    private bool AtStatementEnd() =>
        _index >= _source.Length || _source[_index] == '\n' ||
        Maybe(':', false) || (_parsingIf && Maybe("ELSE", incrementIfFound: false));

    // WINDOW [expression]: the argument is the number of text rows at the bottom.
    private void Window()
    {
        if (AtStatementEnd())
            Generate(new AblNumber(25));
        else
            Expression();

        Generate(new AblProcedure("WINDOW"));
    }

    //print => (PRINT | ?) (, | ; | expression)*
    private void Print()
    {
        //todo: not completely tested.

        /* Examples:
         * PRINT "IS IT A ";RIGHT$(A$(K),LEN(A$(K))-2);
         * PRINT "I WIN BY";-D;"POINTS"
         * PRINT 4 2: REM returns 42
         * PRINT 4;2: REM returns 4  2 (note two spaces, first from 4 the second from potential minus).
         */

        var shouldPrintNewline = true;
        
        while (true)
        {
            var previous = _index;

            if (Maybe(','))
            {
                Generate(new AblProcedure("#NEXT-TAB-POSITION"));
                shouldPrintNewline = false;
            }
            else if (Maybe(';'))
            {
                shouldPrintNewline = false;
            }
            else if (_parsingIf && Maybe("ELSE", incrementIfFound: false) || _index >= _source.Length || _index < _source.Length && _source[_index] == '\n' || Maybe(':', false))
            {
                break;
            }
            else
            {
                Expression();
                Generate(new AblProcedure("#WRITE"));
                shouldPrintNewline = true;
            }

            if (_index == previous)
            {
                ParseError("Expected PRINT expression or separator");
                SkipStatement();
                break;
            }

            //If the end of the file is a whitespace, this pushes the _index over EOF.
            if (_index == _source.Length - 1 && char.IsWhiteSpace(_source[_index]))
                _index++;
        }

        if (shouldPrintNewline)
            Generate(new AblProcedure("#NEXT-LINE"));
    }

    private void DefineFunction()
    {
        if (!Maybe("FN"))
            throw new InvalidOperationException("Expected FN after DEF.");

        var name = ReadFunctionSymbol();

        if (!Maybe('('))
            throw new InvalidOperationException("Expected function parameter.");

        var parameter = ReadFunctionSymbol();

        if (!Maybe(')') || !Maybe('='))
            throw new InvalidOperationException("Expected )= in DEF FN.");

        var body = new InstructionList();
        // Compile the body once, using the ordinary expression grammar.
        _expressionTarget = body;

        try
        {
            Expression();
        }
        finally
        {
            _expressionTarget = null;
        }

        Generate(new AblFunctionDefinition(name, parameter, body));
    }

    private string ReadFunctionSymbol()
    {
        var match = VariableRegex().Match(_source, _index);

        if (!match.Success)
            throw new InvalidOperationException("Expected numeric function name or parameter.");

        _index += match.Length;
        SkipWhitespace();
        return match.Value.ToUpperInvariant();
    }

    /// <summary>Calls the operator of the lowest precedence.</summary>
    private void Expression()
    {
        AndExpression();

        while (Maybe("OR"))
        {
            AndExpression();
            Generate(new AblProcedure("OR"));
        }
    }

    private void AndExpression()
    {
        NotExpression();

        while (Maybe("AND"))
        {
            NotExpression();
            Generate(new AblProcedure("AND"));
        }
    }

    private void NotExpression()
    {
        // Both spellings bind below comparisons and above AND/OR. Keep != intact.
        if ((NotKeywordRegex.IsMatch(_source, _index) && Maybe("NOT")) ||
            (!Maybe("!=", incrementIfFound: false) && Maybe('!')))
        {
            NotExpression();
            Generate(new AblProcedure("NOT"));
        }
        else
        {
            Precedence_5_Operator();
        }
    }

    private void Precedence_5_Operator()
    {
        Precedence_4_Operator();

        while (OneOf(out var op, "=", "<>", "!=", "<", ">", "<=", ">="))
        {
            Precedence_4_Operator();

            if (op == "!=")
                Generate(new AblProcedure("<>"));
            else
                Generate(new AblProcedure(op));
        }
    }

    private void Precedence_4_Operator()
    {//Note: This method is Expression in Crenshaw's book.
        IntegerDivisionExpression();

        while (OneOf(out var op, "+", "-"))
        {
            IntegerDivisionExpression();
            Generate(new AblProcedure(op));
        }
    }

    private void IntegerDivisionExpression()
    {
        Precedence_3_Operator();
        while (Maybe('\\'))
        {
            Precedence_3_Operator();
            Generate(new AblProcedure("\\"));
        }
    }

    private void Precedence_3_Operator()
    {//Note: This method is Term in Crenshaw's book.
        Precedence_2_Operator();

        while (OneOf(out var op, "*", "/"))
        {
            Precedence_2_Operator();
            Generate(new AblProcedure(op));
        }
    }

    private void Precedence_2_Operator()
    {
        if (Maybe('-'))
        {
            Precedence_2_Operator();
            Generate(new AblProcedure("#NEGATE"));
        }
        else if (Maybe('+'))
        {
            Precedence_2_Operator();
        }
        else
        {
            Precedence_1_Operator();
        }
    }

    private void Precedence_1_Operator()
    {
        Atom();

        while (Maybe('^'))
        {
            // Exponentiation binds more tightly than unary minus.
            Precedence_2_Operator();
            Generate(new AblProcedure("^"));
        }
    }

    private void Atom() //Note: This method is Factor in Crenshaw's book.
    {
        if (_index >= _source.Length || _source[_index] == '\n')
        {
            ParseError("Expected an expression");
            return;
        }

        if (Maybe('('))
        {
            Expression();

            if (!Maybe(')'))
            {
                ParseError("Expected closing parenthesis sign in Atom");

                if (_parsingIf)
                    SkipLine();
                else
                    SkipStatement();
            }

            return;
        }
        else
        {
            if (Maybe("FN"))//Note: user defined function.
            {
                var name = ReadFunctionSymbol();

                if (!Maybe('('))
                    throw new InvalidOperationException("Expected ( in FN call.");

                Expression();

                if (!Maybe(')'))
                    throw new InvalidOperationException("Expected ) in FN call.");

                Generate(new AblFunctionCall(name));
                return;
            }
            if (Maybe('"', false))
            {
                if (AString(out var newString))
                {
                    Generate(new AblString(newString));
                }
                else
                {
                    ParseError("Unterminated string");
                    SkipStatement();
                }

                return;
            }
        }

        //Note: If function
        Regex regex = new(@"\G(?<fun>(?:EXECUTE|EOF|RECORDCOUNT)(?=[ \t]*\()|(?:DATEDIFF|DATEADD\$|DATETIME\$|DATE\$|TIME\$)(?=[ \t]*\()|ROUND(?=[ \t]*\()|TIMER(?=[ \t]*\()|(?:TRES|GRES)(?=[ \t]*\()|CHARAT(?=[ \t]*\()|KEYDOWN(?=[ \t]*\()|INKEY\$(?![A-Z0-9$%])|GET(?![A-Z0-9$%])|BLOCKSPRITECOLLIDE(?=[ \t]*\()|BLOCKSPRITEX(?=[ \t]*\()|BLOCKSPRITEY(?=[ \t]*\()|DATAPOINTER|ABS|ASC|ATN|CHR\$|COS|EXP|INT|LEFT\$|LEN|LOG|MID\$|PEEK(?=[ \t]*\()|RND|RIGHT\$|SGN|SIN|SQR|SRND(?=[ \t]*\()|STR\$|TAB|TAN|VAL)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var isFunction = regex.Match(_source, _index);

        if (isFunction.Success) //e.g. sqr(n)
        {
            var match = isFunction.Groups.Cast<Group>().First(g => g.Name == "fun");
            _index += match.Length;
            var functionName = match.Value.ToUpperInvariant();
            SkipWhitespace();

            if (functionName is "INKEY$" or "GET")
            {
                if (Maybe('(') && !Maybe(')'))
                    throw new InvalidOperationException($"{functionName} takes no arguments.");
                Generate(new AblProcedure(functionName));
                return;
            }

            if (!Maybe('('))
            {
                // Bare RND uses the same default argument as RND(1).
                if (functionName == "RND")
                {
                    Generate(new AblNumber(1), new AblProcedure("RND"));
                    return;
                }

                ParseError("Expected opening parenthesis sign in Atom");

                if (_parsingIf)
                    SkipLine();
                else
                    SkipStatement();
                return;
            }

            if (functionName is "EOF" or "RECORDCOUNT")
            {
                Generate(new AblString(FileAlias()));
                if (!Maybe(')')) throw new InvalidOperationException("Expected closing parenthesis after file alias.");
                Generate(new AblProcedure("#FILE-" + functionName));
                return;
            }

            if (functionName == "EXECUTE")
            {
                var variable = ReadObjectVariable("EXECUTE");
                if (!Maybe(','))
                    throw new InvalidOperationException("Expected a comma after the EXECUTE object variable.");
                Expression();
                if (!Maybe(')'))
                    throw new InvalidOperationException("Expected closing parenthesis after the EXECUTE string argument.");
                Generate(new AblString(variable), new AblProcedure("EXECUTE"));
                return;
            }

            if (functionName is not ("DATAPOINTER" or "TIMER" or "DATETIME$" or "DATE$" or "TIME$"))
                Expression();

            if (functionName is "DATEADD$" or "DATEDIFF")
            {
                if (!Maybe(','))
                    throw new InvalidOperationException($"Expected a second argument in {functionName}.");
                Expression();
                if (!Maybe(','))
                    throw new InvalidOperationException($"Expected a third argument in {functionName}.");
                Expression();
            }

            if (functionName is "LEFT$" or "RIGHT$" or "MID$" or "SRND" or "BLOCKSPRITECOLLIDE" or "CHARAT")
            {
                if (!Maybe(','))
                    throw new InvalidOperationException($"Expected a second argument in {functionName}.");

                Expression();
                
                if (functionName is "MID$" or "CHARAT")
                {
                    if (Maybe(','))
                        Expression();
                    else
                        Generate(new AblNumber(functionName == "CHARAT" ? 1 : int.MaxValue));
                }
            }

            if (!Maybe(')'))
            {
                ParseError("Expected closing parenthesis sign in Atom");

                if (_parsingIf)
                    SkipLine();
                else
                    SkipStatement();

                return;
            }

            Generate(new AblProcedure(functionName));
            return;
        }

        var isVariable = VariableRegex().Match(_source, _index);

        if (isVariable.Success)
        {
            if (ASetVariable().Success)
            {
                //Note: We do nothing because ASetVariable() handles everything.
            }
            else
            {
                //ToDo: Handle error.
            }

            return;
        }

        var maybeNumber = ANumber();
        if (maybeNumber == string.Empty)
        {
            ParseError("Expected a number Atom");

            if (_parsingIf)
                SkipLine();
            else
                SkipStatement();
        }
        else
        {
            Generate(new AblNumber(maybeNumber));
        }
    }

    // ANumber => digit* '.'? digit+
    private string ANumber()
    {
        var match = Regex.Match(_source.Substring(_index, _source.Length - _index), @"^(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[Ee][+-]?[0-9]+)?");

        if (!match.Success)
            return "";

        _index += match.Length;
        SkipWhitespace();
        return match.Value;
    }

    private bool AString(out string value)
    {
        value = string.Empty;
        Regex regex = new(@"\G""(?<string>.*?)""", RegexOptions.CultureInvariant);
        var isString = regex.Match(_source, _index);

        if (!isString.Success)
            return false;

        var match = isString.Groups.Cast<Group>().First(g => g.Name == "string");
        value = match.Value;
        _index += match.Length + 2;
        SkipWhitespace();
        return true;

        //ToDo: Implement string parsing properly.
        //for (; _index < _source.Length; _index++)
        //{
        //    //ToDo: string parsing.
        //}

        //return result;
    }

    private void Generate(params AblEvalValue[] values)
    {
        if (_expressionTarget != null)
        {
            _expressionTarget.AddRange(values);
            return;
        }

        List<AblEvalValue> evalValues = [];
        evalValues.AddRange(values);
        var v = _lines[_currentLabel];
        v.AddRange(evalValues);
        _lines[_currentLabel] = v;
    }

    /// <summary>
    /// Skips all whitespace but newline.
    /// </summary>
    private void SkipWhitespace()
    {
        while (_index < _source.Length && _source[_index] != '\n' && char.IsWhiteSpace(_source[_index]))
            _index++;
    }

    private int GetNextNonWhitespaceIndex(int? startAt = null)
    {
        var index = startAt ?? _index;

        while (index < _source.Length && _source[index] != '\n' && char.IsWhiteSpace(_source[index]))
            index++;

        return index < _source.Length ? index : -1;
    }

    private void SkipStatement()
    {
        while (_index < _source.Length && _source[_index] != '\n' && _source[_index] != ':')
            _index++;
    }

    private void SkipLine()
    {
        while (_index < _source.Length && _source[_index] != '\n')
            _index++;
    }

    /// <summary>
    /// Compares the source with the given string at the current index. Returns true and updates index if matching.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="skipWhitespace"></param>
    /// <param name="incrementIfFound"></param>
    /// <returns></returns>
    private bool Maybe(string value, bool skipWhitespace = true, bool incrementIfFound = true)
    {
        var rsl = _source.Length - _index; //Note: Remaining source length.
        if (rsl < value.Length) return false; //Note: If the remaining source is too short to fit the given string.

        Regex regex = new($@"\G(?<value>{value})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var isValue = regex.Match(_source, _index);

        if (!isValue.Success)
            return false;

        var match = isValue.Groups.Cast<Group>().First(g => g.Name == "value");

        if (incrementIfFound)
            _index += match.Length;

        if (skipWhitespace && incrementIfFound)
            SkipWhitespace();

        return match.Success;
    }

    /// <summary>
    /// Tries to parse source at the current index with the given value. Skips whitespace after match.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="incrementIfFound"></param>
    /// <returns></returns>
    private bool Maybe(char value, bool incrementIfFound = true)
    {
        if (_index >= _source.Length)
            return false;

        if (_source[_index] == value)
        {
            if (incrementIfFound)
                _index++;

            if (incrementIfFound)
                SkipWhitespace();

            return true;
        }

        return false;
    }

    private bool OneOf(out string outValue, params string[] values)
    {
        outValue = string.Empty;
        var orderedValues = values.OrderByDescending(v => v.Length);

        foreach (var value in orderedValues)
        {
            if (value.Length == 1)
            {
                if (Maybe(value[0]))
                {
                    outValue = value;
                    return true;
                }
            }
            else if (Maybe(value))
            {
                outValue = value;
                return true;
            }
        }

        return false;
    }

    private static Regex StatementRegex() =>
        new(@"\G(?<statement>(?:USING|GETOBJECT)(?![A-Z0-9$%@])|(?:DIRECTORY|DIR|CATALOG)(?![A-Z0-9$%])|(?:OPEN|CLOSE|READLINE|WRITELINE|READRECORD|WRITERECORD)(?![A-Z0-9$%])|RESTORE|READ|DATA|DEF|FOR|NEXT|DIM|END|GO|ON|IF|GETKEY(?![A-Z0-9$%])|INPUT|LET|(?:PRINTAT|CREATEBLOCKSPRITE|MOVEBLOCKSPRITE|RELMOVEBLOCKSPRITE|DELETEBLOCKSPRITE)(?![A-Z0-9$%])|PRINT|\?|(?:CLS|GCLS|SCNCLR|SCRLOCK|SCROLL|FAST|SLOW|GRAPHICS|BOX|PSET|PLOT|LINETO|LINE|SLEEP|CURSOR|RESET|RENUMBER|LOAD)(?![A-Z0-9$%])|WINDOW|COLOR|(?:ILOAD|DRAW)(?![A-Z0-9$%])|BLOAD(?![A-Z0-9$%])|BSAVE(?![A-Z0-9$%])|POKE(?![A-Z0-9$%])|RANDOMIZE|RETURN|REM|SAVE|STOP)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static Regex VariableRegex() =>
        new(@"\G(?<var>[A-Za-z][A-Za-z0-9]*)", RegexOptions.CultureInvariant);
}
