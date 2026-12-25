using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using A_BASIC_Language.IO;
using A_BASIC_Language.Language.InterpreterImplementations;
using A_BASIC_Language.Language.LanguageParts;
using A_BASIC_Language.Language.LoopInstructions;
using A_BASIC_Language.Language.SpecificExecutors;
using A_BASIC_Language.Language.ValueTypes;
using A_BASIC_Language.StringManipulation;
using A_BASIC_Language.TerminalMatrix;
using ABLExpansion;
using Directory = A_BASIC_Language.Language.InterpreterImplementations.Directory;

namespace A_BASIC_Language.Language.LanguageInterpreter;

public class Interpreter
{
    private readonly Log _log;
    private readonly bool _runtime;
    private readonly bool _empty;
    private const string TheProgramHasEnded = "The program has ended";
    private IBasicTerminal? _terminal;
    private readonly ParseResult _parseResult;
    private readonly Dictionary<string, ValueBase>? _variables; //Ponder: do the value need to be nullable?
    private readonly Dictionary<string, Dimension> _dimVariables;
    private readonly Stack<ValueBase> _data;
    private readonly Dictionary<string, AblFunctionDefinition> _functions;
    private bool EndMessageDisplayed { get; set; }
    private Random _random; //Note: For RND and SRND.
    private readonly Stack<(int Index, int LineNumber)> _subroutineCalls = new();
    private int _currentLineNumber;
    /// <summary>The current BASIC line number; direct commands use zero.</summary>
    public int CurrentLineNumber => _currentLineNumber;
    /// <summary>The current source line without its line number, or null before a line is reached.</summary>
    public string? CurrentLineCode => _parseResult.SourceLines.TryGetValue(_currentLineNumber, out var code) ? code : null;
    private readonly RuntimeState _state;
    private Type[]? _expansionClasses;
    internal Func<FileInfo?>? GetProgramFile { get; set; }
    private Resolution? _programStartResolution;
    public bool UserBreak { get; set; }
    private bool _silentBreak;
    public bool? ResetHardRequested { get; private set; }
    public bool CanContinue { get; private set; }
    private bool _resuming;
    private bool _programCursorVisible = true;
    private InstructionList? _instructions;
    private readonly Stack<LoopFrame> _loops = new();
    private readonly CallStack _calls = new();
    private Queue<ValueBase> _inputValues = new();
    private int _inputStart = -1;
    private bool _restoreFastAfterInput;
    private ValueBase[]? _inputStack;
    private int _fileRecordNumber;

    private string FileString() => (_data.Pop() as StringValue)?.Value
        ?? throw new InvalidOperationException("Text file operations require a string value.");

    private int FileRecordNumber()
    {
        var value = _data.Pop();
        var number = value switch
        {
            IntValue i => (double)i.Value,
            FloatValue f => f.Value,
            _ => double.NaN
        };
        if (double.IsNaN(number) || number < 1 || number > int.MaxValue || number != Math.Truncate(number))
            throw new InvalidOperationException("Record number must be a positive whole number.");
        return (int)number;
    }

    public Interpreter(string source, bool runtime, Log log, RuntimeState? state = null)
    {
        _log = log;
        _state = state ?? new RuntimeState();
        _runtime = runtime;
        _empty = string.IsNullOrWhiteSpace(source);
        var parser = new Parser(source, direct: !runtime);
        _parseResult = parser.Result;
        _variables = state == null ? new Dictionary<string, ValueBase>() : state.Variables;
        _dimVariables = state == null ? new Dictionary<string, Dimension>() : state.Arrays;
        _data = new Stack<ValueBase>();
        _random = new Random();
        _currentLineNumber = 0;

        _functions = state == null
            ? new Dictionary<string, AblFunctionDefinition>(StringComparer.OrdinalIgnoreCase)
            : state.Functions;
    }

    public Interpreter(Stack<ValueBase> data, Log log, ParseResult parseResult)
    {
        _log = log;
        _parseResult = parseResult;
        _data = data;
        _dimVariables = new Dictionary<string, Dimension>();
        _functions = new Dictionary<string, AblFunctionDefinition>();
        _random = new Random();
        _state = new RuntimeState();
    }

    internal void RequestSilentBreak()
    {
        _silentBreak = true;
        UserBreak = true;
        CanContinue = false;
    }

    internal void RequestReset(bool hard)
    {
        ResetHardRequested = hard;
        UserBreak = true;
    }

    public void Continue(IBasicTerminal terminal)
    {
        if (!CanContinue)
            throw new InvalidOperationException("Can't continue.");

        _resuming = true;
        UserBreak = false;

        try
        {
            Run(terminal);
        }
        finally
        {
            _resuming = false;
        }
    }

    public void Run(IBasicTerminal terminal)
    {
        CanContinue = false;
        _terminal = terminal;
        terminal.SetAutomaticScreenUpdates(true);
        if (terminal is TerminalAdapter adapter)
            adapter.AttachFontMemory(_state.Memory);

        if (!_parseResult.Success)
        {
            End("?Syntax error: " + string.Join("; ", _parseResult.Errors));
            _log.Write("Syntax error: " + string.Join("; ", _parseResult.Errors));
            return;
        }

        if (_runtime)
            _programStartResolution = terminal.ScreenResolution;

        try
        {
            if (!_resuming && _parseResult.ExpansionModule is { } module)
            {
                _currentLineNumber = module.LineNumber;
                _expansionClasses = LoadExpansion(module.FileName);
            }

            if (_runtime)
            {
                if (!_resuming)
                    _programCursorVisible = true;
                terminal.SetCursorVisible(_programCursorVisible);
            }

            (terminal as TerminalAdapter)?.BeginPagedOutput(_runtime ? () => UserBreak = true : null);
            Eval();
        }
        catch (OperationCanceledException)
        {
            _state.TextFiles.CloseAll();
            (terminal as TerminalAdapter)?.EndPagedOutput();
            CanContinue = false;
            UserBreak = false;

            if (!terminal.QuitFlag)
                End(_runtime ? "User break." : "User interrupt.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or ArithmeticException or NotImplementedException)
        {
            _state.TextFiles.CloseAll();
            CanContinue = false;
            _log.Write("Error, check terminal window.");

            End(_runtime
                ? $"?Error in line {_currentLineNumber}: {ex.Message}"
                : $"?Error: {ex.Message}");
        }
        finally
        {
            (terminal as TerminalAdapter)?.EndPagedOutput();
            if (!CanContinue && (_runtime || UserBreak || ResetHardRequested.HasValue))
                _state.TextFiles.CloseAll();
            if (_runtime)
                terminal.SetCursorVisible(true);
            RestoreScreenResolution();
            terminal.SetAutomaticScreenUpdates(true);
            _restoreFastAfterInput = false;
        }
    }

    private static void Fail(string message) =>
        throw new InvalidOperationException(message);

    private static Type[] LoadExpansion(string fileName)
    {
        try
        {
            var executableDirectory = Path.GetDirectoryName(typeof(Interpreter).Assembly.Location)!;
            var matches = System.IO.Directory.EnumerateFiles(executableDirectory)
                .Where(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase))
                .Take(2)
                .ToArray();

            if (matches.Length == 0)
                throw new InvalidOperationException($"Expansion DLL '{fileName}' was not found next to the executable.");
            if (matches.Length > 1)
                throw new InvalidOperationException($"More than one expansion DLL matches '{fileName}'.");

            var classes = Assembly.LoadFrom(matches[0]).GetExportedTypes()
                .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters &&
                    typeof(IExpansionInterface).IsAssignableFrom(type))
                .ToArray();

            if (classes.Length == 0)
                throw new InvalidOperationException($"Expansion DLL '{fileName}' contains no public, concrete IExpansionInterface classes.");

            return classes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException
            or ReflectionTypeLoadException or TypeLoadException or System.Security.SecurityException)
        {
            throw new InvalidOperationException($"Could not load expansion DLL '{fileName}': {ex.Message}", ex);
        }
    }

    private void GetObject(string className, string variableName)
    {
        if (_expansionClasses == null)
            throw new InvalidOperationException("GETOBJECT requires a USING statement in the program.");

        var matches = _expansionClasses.Where(type =>
                string.Equals(type.Name, className, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(type.FullName, className, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        if (matches.Length == 0)
            throw new InvalidOperationException($"Expansion class '{className}' was not found.");
        if (matches.Length > 1)
            throw new InvalidOperationException($"Expansion class '{className}' is ambiguous. Use its fully qualified name.");

        var constructor = matches[0].GetConstructor(Type.EmptyTypes);
        if (constructor == null)
            throw new InvalidOperationException($"Expansion class '{className}' requires a public parameterless constructor.");

        try
        {
            var instance = (IExpansionInterface)constructor.Invoke(null);
            _state.ObjectVariables[variableName] = instance;
        }
        catch (TargetInvocationException ex)
        {
            throw new InvalidOperationException(
                $"Could not create expansion class '{className}': {ex.InnerException?.Message ?? ex.Message}", ex);
        }
    }

    private void GetObjectFromObject(string source, ValueBase argument, string target)
    {
        if (argument is not StringValue text)
            throw new InvalidOperationException("GETOBJECT requires a string as its second argument.");
        if (!_state.ObjectVariables.TryGetValue(source, out var instance))
            throw new InvalidOperationException($"Object variable '{source}' has no object. Use GETOBJECT first.");

        IExpansionInterface result;
        try
        {
            result = instance.GetObject(text.Value);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"GETOBJECT failed for '{source}': {ex.Message}", ex);
        }

        if (result is null)
            throw new InvalidOperationException($"GETOBJECT for '{source}' returned null. GetObject must return an object; return this if unused.");

        _state.ObjectVariables[target] = result;
    }

    private void ExecuteObject(string variableName, ValueBase argument)
    {
        if (argument is not StringValue text)
            throw new InvalidOperationException("EXECUTE requires a string as its second argument.");
        if (!_state.ObjectVariables.TryGetValue(variableName, out var instance))
            throw new InvalidOperationException($"Object variable '{variableName}' has no object. Use GETOBJECT first.");

        int result;
        try
        {
            result = instance.Execute(text.Value);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"EXECUTE failed for '{variableName}': {ex.Message}", ex);
        }

        _data.Push(new IntValue(result));
    }

    private void Load(string fileName, int fileType)
    {
        InterpreterFunctions.FailTerminalIsNull(_terminal);

        switch (fileType)
        {
            case 0:
            {
                var fileInfo = Paths.GetUserProgramFile(fileName);

                if (!fileInfo.Exists)
                {
                    _terminal!.WriteLine("?File not found error");
                    return;
                }

                InterpreterFunctions.Load(fileInfo, _terminal!);
            }
            break;
            default:
                _terminal!.WriteLine($"?Invalid file type: {fileType}");
                break;
        }
    }

    private Queue<ValueBase> ReadInputValues(string types)
    {
        var values = new Queue<ValueBase>();
        while (!_terminal!.QuitFlag && !UserBreak)
        {
            var line = _terminal.InputString("");
            if (_terminal.QuitFlag || UserBreak)
                return values;

            var valid = TrySplitInput(line, out var fields);
            if (valid)
            {
                foreach (var field in fields)
                {
                    if (values.Count == types.Length)
                    {
                        _terminal.WriteLine("?Extra ignored");
                        break;
                    }

                    var type = types[values.Count];
                    if (type == '$')
                    {
                        values.Enqueue(new StringValue(field.Text));
                        continue;
                    }

                    var text = field.Text.Length == 0 ? "0" : field.Text;
                    if (field.Quoted || !text.ParseDouble(out var number) || number.NanOrInfinity())
                    {
                        valid = false;
                        break;
                    }

                    if (type == '%')
                    {
                        if (Math.Truncate(number) < int.MinValue || Math.Truncate(number) > int.MaxValue)
                        {
                            valid = false;
                            break;
                        }
                        values.Enqueue(new IntValue((int)number));
                    }
                    else
                        values.Enqueue(new FloatValue(number));
                }
            }

            if (!valid)
            {
                values.Clear();
                _terminal.WriteLine("?Redo from start");
                _terminal.Write("? ");
            }
            else if (values.Count == types.Length)
                return values;
            else
                _terminal.Write("?? ");
        }
        return values;
    }

    private static bool TrySplitInput(string line, out List<(string Text, bool Quoted)> fields)
    {
        fields = [];
        var position = 0;
        while (true)
        {
            while (position < line.Length && char.IsWhiteSpace(line[position]))
                position++;
            var quoted = position < line.Length && line[position] == '"';
            string text;
            if (quoted)
            {
                position++;
                var value = new System.Text.StringBuilder();
                var closed = false;
                while (position < line.Length)
                {
                    var c = line[position++];
                    if (c != '"')
                        value.Append(c);
                    else if (position < line.Length && line[position] == '"')
                    {
                        value.Append('"');
                        position++;
                    }
                    else
                    {
                        closed = true;
                        break;
                    }
                }
                if (!closed)
                    return false;
                text = value.ToString();
                while (position < line.Length && char.IsWhiteSpace(line[position]))
                    position++;
                if (position < line.Length && line[position] != ',')
                    return false;
            }
            else
            {
                var start = position;
                while (position < line.Length && line[position] != ',')
                    position++;
                text = line.Substring(start, position - start).Trim();
            }
            fields.Add((text, quoted));
            if (position == line.Length)
                return true;
            position++;
        }
    }

    void Eval()
    {
        var sleepClock = Stopwatch.StartNew();
        EndMessageDisplayed = false;
        if (!_resuming)
        {
            _subroutineCalls.Clear();
            _loops.Clear();
            _calls.Clear();
            _inputValues.Clear();
            _inputStart = -1;
            _inputStack = null;
            _instructions = _parseResult.EvalValues;
            _instructions.NextInstruction = 0;

            if (_runtime)
                _state.DataPointer = 0;
        }

        if (_terminal == null)
            throw new SystemException("Terminal not initialized.");

        _terminal.PumpEvents();

        var addExecutor = new AddExecutor(_data);
        var subtractExecutor = new SubtractExecutor(_data);
        var comparisonExecutor = new ComparisonExecutor(_data);
        var flatVariableExecutor = new FlatVariableExecutor(_data, Fail, _variables ?? new Dictionary<string, ValueBase>(), _state.ObjectVariables);
        var dimExecutor = new DimExecutor(_data, Fail, _dimVariables);

        _terminal.PumpEvents();

        var endProgram = false;
        var loops = _loops;
        var inputValues = _inputValues;

        var instructions = _instructions!;
        var eventPumpWatch = Stopwatch.StartNew();
        // Switch instruction streams on FN calls; return with one numeric result.
        var calls = _calls;
        
        for (var i = instructions.NextInstruction; i < instructions.Count || calls.Count > 0; i++)
        {
            if (i >= instructions.Count)
            {
                var frame = calls.Pop();
                
                if (_data.Count != frame.StackDepth + 1)
                    throw new InvalidOperationException("Invalid FN result stack.");
                
                Number(_data.Peek());
                instructions = new(frame.Instructions);
                i = frame.Index;
                continue;
            }

            // Keep the UI responsive without pumping Windows messages for every stack operation.
            if (eventPumpWatch.ElapsedMilliseconds >= 16)
            {
                _terminal.PumpEvents();
                eventPumpWatch.Restart();
            }

            if (endProgram || _terminal.QuitFlag)
            {
                _log.Write("Program ended.");
                break;
            }

            if (UserBreak)
            {
                if (_silentBreak)
                    break;
                Pause(instructions, i);
                _log.Write("User break.");
                break;
            }

            var e = instructions[i];

            if (_log.TraceEnabled)
                _log.Write(e.ToString());

            switch (e)
            {
                case AblOnGoto branch:
                {
                    var selector = Number(_data.Pop());
                    
                    if (selector.NanOrInfinityOrNegative())
                        throw new OverflowException(branch.IsSubroutine ? "ON GOSUB index is out of range." : "ON GOTO index is out of range.");

                    var selected = Math.Floor(selector);
                    
                    if (selected >= 1 && selected <= branch.Targets.Count)
                    {
                        var target = branch.Targets[(int)selected - 1];
                        
                        if (!_parseResult.LabelIndex.TryGetValue(target, out var targetIndex))
                            throw new InvalidOperationException($"Undefined line {target}.");
                        
                        if (branch.IsSubroutine)
                            _subroutineCalls.Push((i + 1, _currentLineNumber));
                        
                        i = targetIndex - 1;
                    }
                    break;
                }
                case AblFunctionDefinition definition:
                    _functions[definition.Name] = definition;
                    break;
                case AblFunctionCall call:
                {
                    if (!_functions.TryGetValue(call.Name, out var function))
                        throw new InvalidOperationException($"Undefined function FN {call.Name}.");
                    if (calls.Count >= 256)
                        throw new InvalidOperationException("FN call nesting limit exceeded.");
                    
                    var argument = new FloatValue(Number(_data.Pop()));
                    calls.Push((instructions, i, function.Parameter, argument, _data.Count));
                    instructions = function.Body;
                    i = -1;
                    break;
                }
                case AblFor loop:
                {
                    var step = Number(_data.Pop());
                    var limit = Number(_data.Pop());
                    var initial = Number(_data.Pop());

                    if (step == 0)
                        throw new InvalidOperationException("FOR STEP must not be zero.");

                    if (loop.Symbol.Contains("@."))
                    {
                        _data.Push(new FloatValue(initial));
                        flatVariableExecutor.Write(new AblAssignment(loop.Symbol));
                    }
                    else
                        _variables?[loop.Symbol] = new FloatValue(initial);

                    // Reusing a FOR variable replaces that loop and any inner loops.
                    if (System.Linq.Enumerable.Any(loops, frame => frame.Symbol == loop.Symbol))
                    {
                        while (loops.Pop().Symbol != loop.Symbol)
                        {
                        }
                    }

                    if (step > 0 ? initial > limit : initial < limit)
                        i = FindNext(i);
                    else
                        loops.Push(new LoopFrame(loop.Symbol, limit, step, i, _currentLineNumber));
                    break;
                }
                case AblNext next:
                {
                    if (loops.Count == 0)
                        throw new InvalidOperationException("NEXT without FOR.");
                    
                    // Named NEXT can resume an outer loop, including via a backward GOTO.
                    if (next.Symbol.Length > 0)
                    {
                        while (loops.Count > 0 && loops.Peek().Symbol != next.Symbol)
                            loops.Pop();

                        if (loops.Count == 0)
                            throw new InvalidOperationException("NEXT without matching FOR.");
                    }

                    var frame = loops.Peek();
                    double value;
                    if (frame.Symbol.Contains("@."))
                    {
                        flatVariableExecutor.Create(new AblVariable(frame.Symbol));
                        value = Number(_data.Pop()) + frame.Step;
                        _data.Push(new FloatValue(value));
                        flatVariableExecutor.Write(new AblAssignment(frame.Symbol));
                    }
                    else
                    {
                        value = Number(_variables?[frame.Symbol]!) + frame.Step;
                        _variables?[frame.Symbol] = new FloatValue(value);
                    }
                    
                    if (frame.Step > 0 ? value <= frame.Limit : value >= frame.Limit)
                    {
                        i = frame.Start;
                        _currentLineNumber = frame.LineNumber;
                    }
                    else
                        loops.Pop();

                    break;
                }
                case AblLabel lbl:
                    // Negative labels are internal IF branch targets, not source lines.
                    if (lbl.Value >= 0)
                        _currentLineNumber = lbl.Value;
                    break;
                case AblNumber n:
                    _data.Push(ValueBase.GetValueType(n.Value));
                    break;
                case AblString s:
                    _data.Push(new StringValue(s.Value));
                    break;
                case AblRead read:
                {
                    if (_state.DataPointer >= _parseResult.DataValues.Count)
                        throw new InvalidOperationException("Out of DATA.");

                    var value = _parseResult.DataValues[_state.DataPointer];
                    // Numeric strings are accepted by READ; assignment still applies
                    // the ordinary integer conversion and overflow rules.
                    if (!read.Symbol.EndsWith("$") && value is StringValue text)
                    {
                        if (!text.Value.ParseDouble(out var number) || number.NanOrInfinityOrNegative())
                            throw new InvalidOperationException($"Type mismatch: cannot read string \"{text.Value}\" into numeric variable {read.Symbol}.");
                        
                        value = ValueBase.GetValueType(number);
                    }
                    
                    value = value.ForVariable(read.Symbol);
                    _data.Push(value);

                    if (read.IsArray)
                        dimExecutor.Write(new AblDimAssignment(read.Symbol));
                    else
                        flatVariableExecutor.Write(new AblAssignment(read.Symbol));
                    
                    _state.DataPointer++;
                    break;
                }
                case AblDimCreation dc:
                    dimExecutor.Create(dc);
                    break;
                case AblVariable v:
                    // Only the current function's parameter shadows a global variable.
                    if (calls.Count > 0 && calls.Peek().Parameter == v.Symbol)
                        _data.Push(calls.Peek().Argument);
                    else
                        flatVariableExecutor.Create(v);
                    break;
                case AblDimVariable dv:
                    dimExecutor.Read(dv);
                    break;
                case AblAssignment a:
                    flatVariableExecutor.Write(a);
                    break;
                case AblDimAssignment da:
                    dimExecutor.Write(da); //Note: E.g. 10 dimvariable(1, 2) = 42.
                    break;
                case AblProcedure p:
                    switch (p.Name)
                    {
                        case "#GETOBJECT-FROM-OBJECT":
                        {
                            var target = ((StringValue)_data.Pop()).Value;
                            var source = ((StringValue)_data.Pop()).Value;
                            GetObjectFromObject(source, _data.Pop(), target);
                            break;
                        }
                        case "GETOBJECT":
                            var variableName = ((StringValue)_data.Pop()).Value;
                            var className = ((StringValue)_data.Pop()).Value;
                            GetObject(className, variableName);
                            break;
                        case "EXECUTE":
                            ExecuteObject(((StringValue)_data.Pop()).Value, _data.Pop());
                            break;
                        case "RESTORE":
                            _state.DataPointer = 0;
                            break;
                        case "DIRECTORY":
                            Directory.Do(_terminal);
                            break;
                        case "#DIRECTORY-ARGUMENT":
                            {
                                var argument = _data.Pop() as StringValue
                                    ?? throw new InvalidOperationException("DIRECTORY requires a string argument.");
                                Directory.Do(_terminal, argument.Value);
                            }
                            break;
                        case "TIMER":
                            _data.Push(new FloatValue(Program.ElapsedMilliseconds));
                            break;
                        case "DATAPOINTER":
                            _data.Push(new IntValue(_state.DataPointer));
                            break;
                        case "INKEY$":
                        case "GET":
                            {
                                var key = _terminal.ReadKey();
                                if (p.Name == "INKEY$")
                                    _data.Push(new StringValue(key));
                                else
                                    _data.Push(new IntValue(key.Length == 0 ? 0 :
                                        key[0] < 32 || key[0] == '\\' ? key[0] : Petscii.Encode(key[0])));
                            }
                            break;
                        case "TRES":
                        case "GRES":
                            {
                                var axis = Number(_data.Pop());
                                if (!axis.IsInt(0, 1))
                                    throw new InvalidOperationException($"{p.Name} requires 0 (width) or 1 (height).");
                                var size = p.Name == "TRES"
                                    ? ResolutionHelper.GetCharacterMapSize(_terminal.ScreenResolution)
                                    : ResolutionHelper.GetPixelSize(_terminal.ScreenResolution, 0, 0);
                                _data.Push(new IntValue(axis == 0 ? size.Width : size.Height));
                            }
                            break;
                        case "KEYDOWN":
                            {
                                var code = Number(_data.Pop());
                                if (!code.IsInt(0, 262))
                                    throw new ArgumentException("KEYDOWN requires a whole-number code from 0 to 262.");
                                _data.Push(new IntValue(_terminal.IsKeyDown((int)code) ? -1 : 0));
                            }
                            break;
                        case "CHARAT":
                            {
                                var layerValue = _data.Pop();
                                var layer = layerValue is StringValue ? double.NaN : Number(layerValue);
                                
                                if (layer != 0 && !layer.EqualsInt(1))
                                {
                                    End("?Argument out of range");
                                    return;
                                }

                                var y = Number(_data.Pop());
                                var x = Number(_data.Pop());
                                var size = ResolutionHelper.GetCharacterMapSize(_terminal.ScreenResolution);
                                var valid = x.IsInt(0, size.Width - 1) && y.IsInt(0, size.Height - 1);
                                _data.Push(new IntValue(valid ? _terminal.CharacterAt((int)x, (int)y, Math.Abs(layer - 1) < 0.0001) : -1));
                            }
                            break;
                        case "#NEGATE":
                            _data.Push(new FloatValue(-Number(_data.Pop())));
                            break;
                        case "^":
                            {
                                if (_data.Count >= 2)
                                {
                                    var x = _data.Pop();
                                    var y = _data.Pop();

                                    //TODO: Type checking
                                    var result = Math.Pow((double)y.GetValueAsType<FloatValue>(), (double)x.GetValueAsType<FloatValue>());
                                    _data.Push(new FloatValue(result));
                                }
                                else
                                    Fail("Insufficient items on the stack");
                            }
                            break;
                        case "*":
                            {
                                if (_data.Count >= 2)
                                {
                                    var x = _data.Pop();
                                    var y = _data.Pop();

                                    //TODO: Type checking
                                    var result = (double)y.GetValueAsType<FloatValue>() * (double)x.GetValueAsType<FloatValue>();
                                    _data.Push(new FloatValue(result));
                                }
                                else
                                    Fail("Insufficient items on the stack");
                            }
                            break;
                        case "/":
                            {
                                if (_data.Count >= 2)
                                {
                                    var x = _data.Pop();
                                    var y = _data.Pop();
                                    //TODO: Type checking
                                    var divisor = Number(x);
                                    
                                    if (divisor == 0)
                                        throw new DivideByZeroException("Division by zero.");
                                    
                                    var result = Number(y) / divisor;
                                    _data.Push(new FloatValue(result));
                                }
                                else
                                {
                                    Fail("Insufficient items on the stack");
                                }
                            }
                            break;
                        case "\\":
                            {
                                var right = IntegerDivisionOperand(_data.Pop());
                                var left = IntegerDivisionOperand(_data.Pop());

                                if (right == 0)
                                    throw new DivideByZeroException("Division by zero.");
                                
                                // The one overflowing signed division must report a BASIC error.
                                
                                if (left == int.MinValue && right == -1)
                                    throw new OverflowException("Integer division overflow.");
                                
                                _data.Push(new IntValue(left / right));
                            }
                            break;
                        case "+":
                            addExecutor.Run(_currentLineNumber);
                            break;
                        case "-":
                            subtractExecutor.Run(_currentLineNumber);
                            break;
                        case ">":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => a > b);
                            break;
                        case ">=":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => a >= b);
                            break;
                        case "<":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => a < b);
                            break;
                        case "<=":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => a <= b);
                            break;
                        case "=":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => Math.Abs(a - b) < 0.00001);
                            break;
                        case "!=":
                        case "<>":
                            comparisonExecutor.Run(_currentLineNumber, (a, b) => Math.Abs(a - b) > 0.00001);
                            break;
                        case "NOT":
                            {
                                var operand = Math.Truncate(Number(_data.Pop()));
                                
                                if (!operand.IsInt(int.MinValue, int.MaxValue))
                                    throw new ArithmeticException("NOT requires a number in the 32-bit integer range.");
                                
                                _data.Push(new IntValue(~(int)operand));
                            }
                            break;
                        case "OR":
                            {
                                var right = (int)Number(_data.Pop());
                                var left = (int)Number(_data.Pop());
                                _data.Push(new IntValue(left | right));
                            }
                            break;
                        case "AND":
                            {
                                var right = (int)Number(_data.Pop());
                                var left = (int)Number(_data.Pop());
                                _data.Push(new IntValue(left & right));
                            }
                            break;
                        case "DATEDIFF":
                            {
                                if (_data.Pop() is not StringValue interval
                                    || _data.Pop() is not StringValue second || _data.Pop() is not StringValue first)
                                    throw new InvalidOperationException("Type mismatch: DATEDIFF requires date and interval strings.");
                                var today = DateTime.Today;
                                var date1 = ParseCalendarDate(first.Value, today, "DATEDIFF");
                                var date2 = ParseCalendarDate(second.Value, today, "DATEDIFF");
                                var elapsed = date2 - date1;
                                double result = interval.Value.ToUpperInvariant() switch
                                {
                                    "YEAR" => date2.Year - date1.Year,
                                    "MONTH" => (date2.Year - date1.Year) * 12 + date2.Month - date1.Month,
                                    "DAY" => elapsed.TotalDays,
                                    "HOUR" => elapsed.TotalHours,
                                    "MINUTE" => elapsed.TotalMinutes,
                                    "SECOND" => elapsed.TotalSeconds,
                                    _ => throw new InvalidOperationException("Illegal function call: DATEDIFF interval must be YEAR, MONTH, DAY, HOUR, MINUTE or SECOND.")
                                };
                                _data.Push(new FloatValue(result));
                            }
                            break;
                        case "DATEADD$":
                            {
                                var amount = Number(_data.Pop());
                                if (!amount.IsInt(int.MinValue, int.MaxValue))
                                    throw new InvalidOperationException("Illegal function call: DATEADD$ requires a 32-bit integer VALUE.");
                                if (_data.Pop() is not StringValue interval || _data.Pop() is not StringValue dateText)
                                    throw new InvalidOperationException("Type mismatch: DATEADD$ requires date and interval strings.");
                                var culture = CultureInfo.InvariantCulture;
                                var date = ParseCalendarDate(dateText.Value, DateTime.Today, "DATEADD$");
                                var count = (int)amount;
                                var result = interval.Value.ToUpperInvariant() switch
                                {
                                    "YEAR" => date.AddYears(count),
                                    "MONTH" => date.AddMonths(count),
                                    "DAY" => date.AddDays(count),
                                    "HOUR" => date.AddHours(count),
                                    "MINUTE" => date.AddMinutes(count),
                                    "SECOND" => date.AddSeconds(count),
                                    _ => throw new InvalidOperationException("Illegal function call: DATEADD$ interval must be YEAR, MONTH, DAY, HOUR, MINUTE or SECOND.")
                                };
                                _data.Push(new StringValue(result.ToString("yyyy-MM-dd HH:mm:ss", culture)));
                            }
                            break;
                        case "DATETIME$":
                        case "DATE$":
                        case "TIME$":
                            {
                                var format = p.Name == "DATETIME$" ? "yyyy-MM-dd HH:mm:ss"
                                    : p.Name == "DATE$" ? "yyyy-MM-dd" : "HH:mm:ss";
                                _data.Push(new StringValue(DateTime.Now.ToString(format, CultureInfo.InvariantCulture)));
                            }
                            break;
                        case "LEFT$":
                        case "RIGHT$":
                        case "MID$":
                            {
                                var length = StringPosition(_data.Pop(), 0);
                                var start = p.Name == "MID$" ? StringPosition(_data.Pop(), 1) - 1 : 0;

                                if (_data.Pop() is not StringValue text)
                                    throw new InvalidOperationException("Type mismatch: expected a string.");

                                if (p.Name == "RIGHT$")
                                    start = Math.Max(0, text.Value.Length - length);

                                start = Math.Min(start, text.Value.Length);
                                length = Math.Min(length, text.Value.Length - start);
                                _data.Push(new StringValue(text.Value.Substring(start, length)));
                            }
                            break;
                        case "LEN":
                            {
                                if (_data.Pop() is not StringValue text)
                                    throw new InvalidOperationException("Type mismatch: expected a string.");

                                _data.Push(new IntValue(text.Value.Length));
                            }
                            break;
                        case "ASC":
                            {
                                if (_data.Pop() is not StringValue text)
                                    throw new InvalidOperationException("Type mismatch: expected a string.");
                                if (text.Value.Length == 0)
                                    throw new InvalidOperationException("Illegal function call: ASC requires a non-empty string.");

                                _data.Push(new IntValue(Petscii.Encode(text.Value[0])));
                            }
                            break;
                        case "CHR$":
                            {
                                var code = Number(_data.Pop());
                                if (!code.IsByte())
                                    throw new InvalidOperationException("Illegal function call: CHR$ requires an integer from 0 to 255.");

                                var character = Petscii.Decode((byte)code);
                                if (_terminal is TerminalAdapter adapter)
                                    adapter.EnsureGlyph(character);

                                _data.Push(new StringValue(character.ToString()));
                            }
                            break;
                        case "VAL":
                            {
                                if (_data.Pop() is not StringValue text)
                                    throw new InvalidOperationException("Type mismatch: expected a string.");

                                if (int.TryParse(text.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
                                    _data.Push(new IntValue(integer));
                                else if (text.Value.ParseDouble(out var number) && !number.NanOrInfinity())
                                    _data.Push(new FloatValue(number));
                                else
                                    throw new InvalidOperationException("Illegal function call: VAL requires a numeric string.");
                            }
                            break;
                        case "STR$":
                            {
                                var value = _data.Pop();
                                if (value is not (IntValue or FloatValue))
                                    throw new InvalidOperationException("Type mismatch: expected a number.");

                                value.TryGetAsStringValue(out var text);
                                _data.Push(text);
                            }
                            break;
                        case "ABS":
                            {
                                if (_data.Count > 0)
                                {
                                    var number = _data.Pop();
                                    var asDouble = (double)number.GetValueAsType<FloatValue>();
                                    _data.Push(new FloatValue(Math.Abs(asDouble)));
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }
                            break;
                        case "ATN":
                            _data.Push(new FloatValue(Math.Atan(Number(_data.Pop()))));
                            break;
                        case "COS":
                            _data.Push(new FloatValue(Math.Cos(Number(_data.Pop()))));
                            break;
                        case "SGN":
                            {
                                var argument = Number(_data.Pop());
                                if (double.IsNaN(argument))
                                    throw new InvalidOperationException("Illegal function call: SGN requires a number other than NaN.");

                                _data.Push(new IntValue(Math.Sign(argument)));
                            }
                            break;
                        case "SIN":
                            _data.Push(new FloatValue(Math.Sin(Number(_data.Pop()))));
                            break;
                        case "TAN":
                            _data.Push(new FloatValue(Math.Tan(Number(_data.Pop()))));
                            break;
                        case "EXP":
                            _data.Push(new FloatValue(Math.Exp(Number(_data.Pop()))));
                            break;
                        case "LOG":
                            {
                                var argument = Number(_data.Pop());
                                if (double.IsNaN(argument) || argument <= 0)
                                    throw new InvalidOperationException("Illegal function call: LOG requires a positive argument.");
                                _data.Push(new FloatValue(Math.Log(argument)));
                            }
                            break;
                        case "#END-PROGRAM":
                            endProgram = true;
                            break;
                        case "#STOP-PROGRAM":
                            Pause(instructions, i + 1);
                            endProgram = true;
                            break;
                        case "RETURN":
                            {
                                if (_subroutineCalls.Count == 0)
                                    throw new InvalidOperationException("RETURN without GOSUB.");

                                var returnPoint = _subroutineCalls.Pop();
                                _currentLineNumber = returnPoint.LineNumber;
                                i = returnPoint.Index - 1;
                            }
                            break;
                        case "GOSUB":
                            {
                                var target = Number(_data.Pop());

                                if (target.NanOrInfinityOrNegative() || target > int.MaxValue)
                                    throw new InvalidOperationException("GOSUB line number is out of range.");
                                
                                if (!_parseResult.LabelIndex.TryGetValue((int)target, out var targetIndex))
                                    throw new InvalidOperationException($"Undefined line {(int)target}.");
                                
                                _subroutineCalls.Push((i + 1, _currentLineNumber));
                                i = targetIndex - 1;
                            }
                            break;
                        case "GOTO":
                            {
                                if (_data.Count > 0)
                                {
                                    var label = _data.Pop();
                                    //TODO: Type checking
                                    if (_parseResult.LabelIndex.TryGetValue((int)label.GetValueAsType<IntValue>(), out var newIndex))
                                    {
                                        i = newIndex;
                                        i--;//HACK: come up with something better.
                                    }
                                    else
                                    {
                                        Fail($"Undefined line {(int)label.GetValueAsType<IntValue>()}.");
                                    }
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }
                            break;
                        case "#IF-FALSE-GOTO":
                            {
                                if (_data.Count >= 2)
                                {
                                    var label = _data.Pop();
                                    var boolean = _data.Pop();
                                    //TODO: Type checking
                                    if ((double)boolean.GetValueAsType<FloatValue>() == 0)//Note: if it's false.
                                    {
                                        if (_parseResult.LabelIndex.TryGetValue((int)label.GetValueAsType<IntValue>(), out var newIndex))
                                        {
                                            i = newIndex;
                                            i--;//HACK: come up with something better.
                                        }
                                        else
                                        {
                                            Fail($"Undefined line {(int)label.GetValueAsType<IntValue>()}.");
                                        }
                                    }
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }
                            break;
                        case "#GETKEY-DISCARD":
                        case "#GETKEY-STRING":
                        case "#GETKEY-NUMBER":
                            {
                                var key = WaitForKey(p.Name == "#GETKEY-NUMBER");
                                if (key != null && p.Name != "#GETKEY-DISCARD")
                                    _data.Push(p.Name == "#GETKEY-STRING" ? new StringValue(key) : new IntValue(key[0] - '0'));
                            }
                            break;
                        case "#VISIBLE-INPUT-START":
                        case "#INPUT-START":
                            _restoreFastAfterInput = p.Name == "#VISIBLE-INPUT-START" && !_terminal.AutomaticScreenUpdates;
                            if (p.Name == "#VISIBLE-INPUT-START")
                                _terminal.SetAutomaticScreenUpdates(true);
                            _inputStart = i;
                            _inputStack = _data.ToArray();
                            break;
                        case "#INPUT-END":
                            if (_restoreFastAfterInput)
                                _terminal.SetAutomaticScreenUpdates(false);
                            _restoreFastAfterInput = false;
                            _inputStart = -1;
                            _inputStack = null;
                            break;
                        case "#INPUT-BEGIN":
                            inputValues = ReadInputValues(((StringValue)_data.Pop()).Value);
                            // Let the execution loop handle cancellation and display the normal break message.
                            break;
                        case "#INPUT-INT":
                        case "#INPUT-FLOAT":
                        case "#INPUT-STRING":
                            _data.Push(inputValues.Dequeue());
                            break;
                        case "ROUND":
                            {
                                var number = Number(_data.Pop());
                                if (number.NanOrInfinity())
                                    throw new ArithmeticException("Illegal function call: ROUND requires a finite number.");
                                _data.Push(new FloatValue(Math.Round(number, MidpointRounding.AwayFromZero)));
                            }
                            break;
                        case "INT":
                            {
                                var number = Number(_data.Pop());
                                if (number.NanOrInfinity())
                                    throw new ArithmeticException("Illegal function call: INT requires a finite number.");
                                _data.Push(ValueBase.GetValueType(Math.Floor(number)));
                            }
                            break;
                        case "#NEXT-LINE":
                            _terminal.WriteLine("");
                            break;
                        case "#NEXT-TAB-POSITION":
                            _terminal.Write(new string(' ', 14 - _terminal.OutputColumn % 14));
                            break;
                        case "PRINTAT":
                        case "#PRINTAT-WITH-COLOR":
                            {
                                int? cellColor = null;
                                if (p.Name == "#PRINTAT-WITH-COLOR")
                                {
                                    var color = Number(_data.Pop());
                                    if (!color.IsInt(1, 16))
                                        throw new InvalidOperationException("PRINTAT requires a whole number from 1 to 16 for the color.");
                                    cellColor = (int)color;
                                }
                                var characterCode = _data.Pop();
                                var y = Number(_data.Pop());
                                var x = Number(_data.Pop());
                                var size = ResolutionHelper.GetCharacterMapSize(_terminal.ScreenResolution);

                                if (!x.IsInt(0, size.Width - 1) || !y.IsInt(0, size.Height - 1))
                                    break;

                                var code = Number(characterCode);
                                if (!code.IsByte())
                                    throw new InvalidOperationException("PRINTAT requires a whole number from 0 to 255 for the character code.");

                                _terminal.WriteCharacterAt((int)x, (int)y, Petscii.Decode((byte)code), cellColor);
                            }
                            break;
                        case "CREATEBLOCKSPRITE":
                            {
                                var color = CommandInteger(_data.Pop(), "CREATEBLOCKSPRITE", "color", 1, 16);
                                var code = CommandInteger(_data.Pop(), "CREATEBLOCKSPRITE", "asc", 0, 255);
                                var y = CommandInteger(_data.Pop(), "CREATEBLOCKSPRITE", "y");
                                var x = CommandInteger(_data.Pop(), "CREATEBLOCKSPRITE", "x");
                                var number = CommandInteger(_data.Pop(), "CREATEBLOCKSPRITE", "num");
                                _terminal.CreateBlockSprite(number, x, y, Petscii.Decode((byte)code), color);
                            }
                            break;
                        case "BLOCKSPRITEX":
                        case "BLOCKSPRITEY":
                            {
                                var position = _terminal.GetBlockSpritePosition(CommandInteger(_data.Pop(), p.Name, "num"));
                                _data.Push(new IntValue(p.Name == "BLOCKSPRITEX" ? position?.X ?? -1 : position?.Y ?? -1));
                            }
                            break;
                        case "DELETEBLOCKSPRITE":
                            _terminal.DeleteBlockSprite(CommandInteger(_data.Pop(), p.Name, "num"));
                            break;
                        case "BLOCKSPRITECOLLIDE":
                            {
                                var secondNumber = CommandInteger(_data.Pop(), p.Name, "second sprite number");
                                var firstNumber = CommandInteger(_data.Pop(), p.Name, "first sprite number");
                                var first = _terminal.GetBlockSpritePosition(firstNumber);
                                var second = _terminal.GetBlockSpritePosition(secondNumber);
                                _data.Push(new IntValue(first.HasValue && second.HasValue && first.Value == second.Value ? -1 : 0));
                            }
                            break;
                        case "#DELETE-ALL-BLOCKSPRITES":
                            _terminal.DeleteBlockSprite(null);
                            break;
                        case "MOVEBLOCKSPRITE":
                        case "#MOVEBLOCKSPRITE-WITH-CHARACTER":
                        case "RELMOVEBLOCKSPRITE":
                            {
                                var relative = p.Name == "RELMOVEBLOCKSPRITE";
                                var command = relative ? "RELMOVEBLOCKSPRITE" : "MOVEBLOCKSPRITE";
                                char? character = p.Name == "#MOVEBLOCKSPRITE-WITH-CHARACTER"
                                    ? Petscii.Decode((byte)CommandInteger(_data.Pop(), command, "asc", 0, 255))
                                    : null;
                                var y = CommandInteger(_data.Pop(), command, "y");
                                var x = CommandInteger(_data.Pop(), command, "x");
                                var number = CommandInteger(_data.Pop(), command, "num");
                                if (relative)
                                    _terminal.MoveBlockSpriteRelative(number, x, y);
                                else
                                    _terminal.MoveBlockSprite(number, x, y, character);
                            }
                            break;
                        case "PEEK":
                            {
                                var address = MemoryAddress(_data.Pop());
                                _data.Push(new IntValue(_state.Memory[address]));
                            }
                            break;
                        case "#FILE-OPEN":
                            {
                                var alias = FileString();
                                var mode = FileString();
                                _state.TextFiles.Open(FileString(), mode, alias, GetProgramFile?.Invoke());
                            }
                            break;
                        case "#FILE-CLOSE": _state.TextFiles.Close(FileString()); break;
                        case "#FILE-EOF": _data.Push(new IntValue(_state.TextFiles.Eof(FileString()) ? -1 : 0)); break;
                        case "#FILE-RECORDCOUNT": _data.Push(new IntValue(_state.TextFiles.Count(FileString()))); break;
                        case "#FILE-RECORD-NUMBER": _fileRecordNumber = FileRecordNumber(); break;
                        case "#FILE-READLINE": _data.Push(new StringValue(_state.TextFiles.ReadLine(FileString()))); break;
                        case "#FILE-READRECORD": _data.Push(new StringValue(_state.TextFiles.ReadRecord(FileString(), _fileRecordNumber))); break;
                        case "#FILE-WRITELINE":
                            {
                                var alias = FileString();
                                _state.TextFiles.WriteLine(alias, FileString());
                            }
                            break;
                        case "#FILE-WRITERECORD":
                            {
                                var alias = FileString();
                                var text = FileString();
                                _state.TextFiles.WriteRecord(alias, FileRecordNumber(), text);
                            }
                            break;
                        case "ILOAD":
                            {
                                var name = _data.Pop() as StringValue ?? throw new InvalidOperationException("ILOAD requires a string file name.");
                                var number = CommandInteger(_data.Pop(), "ILOAD", "image number");
                                LoadImage(number, name.Value);
                            }

                            break;
                        case "DRAW":
                        case "#DRAW-WITH-TRANSPARENCY":
                            {
                                var transparentColor = p.Name == "#DRAW-WITH-TRANSPARENCY"
                                    ? CommandInteger(_data.Pop(), "DRAW", "transparent color", 0, 16)
                                    : 0;
                                int? transparentIndex = transparentColor == 0 ? null : transparentColor - 1;

                                var y = CommandInteger(_data.Pop(), "DRAW", "y");
                                var x = CommandInteger(_data.Pop(), "DRAW", "x");
                                var number = CommandInteger(_data.Pop(), "DRAW", "image number");
                                
                                if (!_state.Images.TryGetValue(number, out var image))
                                    throw new InvalidOperationException($"DRAW image {number} is not loaded.");

                                _terminal.DrawImage(image, x, y, transparentIndex);
                            }

                            break;
                        case "BLOAD":
                        case "BLOADAT":
                            {
                                int? start = null;
                                if (p.Name == "BLOADAT")
                                    start = MemoryAddress(_data.Pop());
                                var name = _data.Pop() as StringValue
                                    ?? throw new InvalidOperationException("BLOAD requires a string file name.");
                                BinaryLoad(name.Value, start);
                            }
                            break;
                        case "BSAVE":
                            {
                                var end = Number(_data.Pop());
                                var start = Number(_data.Pop());
                                var name = _data.Pop() as StringValue
                                    ?? throw new InvalidOperationException("BSAVE requires a string file name.");
                                if (!start.IsInt(0, ushort.MaxValue - 1))
                                    throw new InvalidOperationException("BSAVE requires a whole start address from 0 to 65534.");
                                if (!end.IsInt((int)start + 1, ushort.MaxValue))
                                    throw new InvalidOperationException("BSAVE requires a whole end address greater than the start address and at most 65535.");
                                BinarySave.Do(name.Value, (int)start, (int)end, GetProgramFile, _state);
                            }
                            break;
                        case "POKE":
                            {
                                var value = Number(_data.Pop());
                                var address = MemoryAddress(_data.Pop());

                                if (!value.IsByte())
                                    throw new InvalidOperationException("POKE requires a whole number from 0 to 255 for the value.");

                                _state.Memory[address] = (byte)value;
                                
                                if (_terminal is TerminalAdapter adapter)
                                    adapter.UpdateFontMemory(address, (byte)value);
                            }
                            break;
                        case "COLOR":
                            {
                                var color = Number(_data.Pop());
                                var target = Number(_data.Pop());

                                if (!target.IsInt(0, 3))
                                    throw new InvalidOperationException("COLOR requires a whole number from 0 to 3 for the target.");
                                
                                if (!color.IsInt(1, 16))
                                    throw new InvalidOperationException("COLOR requires a whole number from 1 to 16 for the color.");

                                switch ((int)target)
                                {
                                    case 0:
                                        _terminal.SetBackgroundColor((int)color);
                                        break;
                                    case 1:
                                        _terminal.SetTextColor((int)color);
                                        break;
                                    case 2:
                                        _terminal.SetBorderColor((int)color);
                                        break;
                                    case 3:
                                        _terminal.SetGraphicsColor((int)color);
                                        break;
                                }
                            }
                            break;
                        case "CLS":
                            ClearScreen.Go(_terminal, (int)Number(_data.Pop()));
                            break;
                        case "GCLS":
                            _terminal.ClearGraphics();
                            break;
                        case "RESET":
                            ResetHardRequested = Number(_data.Pop()) != 0;
                            return;
                        case "CURSOR":
                            {
                                var visible = Number(_data.Pop()) != 0;
                                if (_runtime)
                                {
                                    _programCursorVisible = visible;
                                    _terminal.SetCursorVisible(visible);
                                }
                            }
                            break;
                        case "SCRLOCK":
                            var scrollLock = Number(_data.Pop()) != 0;

                            if (_terminal is TerminalAdapter lockingTerminal)
                                lockingTerminal.SetScrollLock(scrollLock);
                            break;
                        case "PSET":
                        case "#PSET-WITH-COLOR":
                            {
                                var y = CommandInteger(_data.Pop(), "PSET", "y");
                                var x = CommandInteger(_data.Pop(), "PSET", "x");
                                int? color = p.Name == "#PSET-WITH-COLOR"
                                    ? CommandInteger(_data.Pop(), "PSET", "color", 1, 16)
                                    : null;
                                _terminal.PlotPixel(x, y, color);
                            }
                            break;
                        case "BOX":
                        case "#BOX-WITH-FILL":
                        case "#BOX-WITH-COLOR":
                            {
                                var filled = p.Name == "BOX" ? 0 : CommandInteger(_data.Pop(), "BOX", "filled", 0, 1);
                                var y2 = CommandInteger(_data.Pop(), "BOX", "y2");
                                var x2 = CommandInteger(_data.Pop(), "BOX", "x2");
                                var y1 = CommandInteger(_data.Pop(), "BOX", "y1");
                                var x1 = CommandInteger(_data.Pop(), "BOX", "x1");
                                int? color = p.Name == "#BOX-WITH-COLOR"
                                    ? CommandInteger(_data.Pop(), "BOX", "color", 1, 16) : null;
                                _terminal.DrawBox(x1, y1, x2, y2, filled == 1, color);
                            }
                            break;
                        case "LINE":
                        case "#LINE-WITH-COLOR":
                        case "LINETO":
                        case "#LINETO-WITH-COLOR":
                            {
                                var y2 = CommandInteger(_data.Pop(), "PSET", "y2");
                                var x2 = CommandInteger(_data.Pop(), "PSET", "x2");
                                var fromCursor = p.Name == "LINETO" || p.Name == "#LINETO-WITH-COLOR";
                                var y1 = fromCursor ? (int?)null : CommandInteger(_data.Pop(), "PSET", "y1");
                                var x1 = fromCursor ? (int?)null : CommandInteger(_data.Pop(), "PSET", "x1");
                                int? color = p.Name.EndsWith("-WITH-COLOR")
                                    ? CommandInteger(_data.Pop(), "PSET", "color", 1, 16)
                                    : null;
                                _terminal.DrawLine(x1, y1, x2, y2, color);
                            }
                            break;
                        case "FAST":
                        case "SLOW":
                            if (!_runtime)
                                throw new InvalidOperationException(p.Name + " is only allowed in numbered program lines.");
                            _terminal.SetAutomaticScreenUpdates(p.Name == "SLOW");
                            break;
                        case "GRAPHICS":
                            {
                                var clearValue = _data.Pop();
                                var enabled = Number(_data.Pop());

                                if (!enabled.IsInt(0, 1))
                                    throw new InvalidOperationException("GRAPHICS requires 0 or 1 for the mode.");
                                
                                var clear = enabled.EqualsInt(1) ? Number(clearValue) : 0;

                                if (enabled.EqualsInt(1) && !clear.IsInt(0, 1))
                                    throw new InvalidOperationException("GRAPHICS requires 0 or 1 for the clear flag.");
                                
                                _terminal.SetGraphics(enabled.EqualsInt(1), enabled.EqualsInt(1) && clear.EqualsInt(1));
                            }
                            break;
                        case "SCROLL":
                            {
                                var mode = Number(_data.Pop());

                                if (!mode.IsInt(0, 5))
                                    throw new InvalidOperationException("SCROLL requires a whole number from 0 to 5.");

                                if (_terminal is TerminalAdapter scrollingTerminal)
                                    scrollingTerminal.Scroll((int)mode);
                            }

                            break;
                        case "WINDOW":
                            {
                                var rows = Number(_data.Pop());

                                if (!rows.IsInt(2, 25))
                                    throw new InvalidOperationException("WINDOW requires a whole number of text rows from 2 to 25.");
                                
                                _terminal.ClearScreen();
                                _terminal.SetTextRenderLimit(25 - (int)rows);
                            }

                            break;
                        case "SLEEP":
                            {
                                var milliseconds = Number(_data.Pop());

                                if (!milliseconds.IsInt(0, int.MaxValue))
                                    throw new InvalidOperationException("SLEEP requires a whole number from 0 to 2147483647 milliseconds.");

                                while (!UserBreak && !_terminal.QuitFlag && sleepClock.Elapsed.TotalMilliseconds < milliseconds)
                                {
                                    _terminal.PumpEvents();
                                    if (UserBreak || _terminal.QuitFlag)
                                        break;

                                    var remaining = milliseconds - sleepClock.Elapsed.TotalMilliseconds;
                                    if (remaining > 0)
                                        Thread.Sleep((int)Math.Ceiling(Math.Min(remaining, 10)));
                                }

                                sleepClock.Restart();
                            }
                            break;
                        case "RANDOMIZE":
                            _random = new Random();
                            break;
                        case "LOAD":
                        {
                            if (_runtime)
                                throw new InvalidOperationException("LOAD is only allowed in direct mode.");

                            if (_data.Count < 2)
                                throw new InvalidOperationException("LOAD requires an integer file type.");

                            var fileType = Number(_data.Pop());

                            if (!fileType.IsInt(int.MinValue, int.MaxValue))
                                throw new InvalidOperationException("LOAD requires an integer file type.");

                            if (_data.Pop() is not StringValue fileName)
                                throw new InvalidOperationException("LOAD requires a string file name.");

                            Load(fileName.Value, (int)fileType);
                            break;
                        }
                        case "SAVE":
                        {
                            if (_runtime)
                                throw new InvalidOperationException("SAVE is only allowed in direct mode.");
                            
                            if (_data.Count == 0 || _data.Pop() is not StringValue fileName)
                                throw new InvalidOperationException("SAVE requires a string argument.");

                            InterpreterFunctions.Save(_terminal, fileName.Value);
                            break;
                        }
                        case "RND":
                            //ToDo: implement this properly.
                            {
                                if (_data.Count > 0)
                                {
                                    _ = _data.Pop();//Note: We are currently not using this value but probably will later.
                                    var result = _random.NextDouble();
                                    _data.Push(new FloatValue(result));
                                }
                                else
                                    Fail("The stack is empty");
                            }
                            break;
                        case "SRND":
                            {
                                var max = Number(_data.Pop());
                                var min = Number(_data.Pop());

                                if (!min.IsInt(int.MinValue, int.MaxValue) || !max.IsInt(int.MinValue, int.MaxValue))
                                    throw new InvalidOperationException("Illegal function call: SRND requires two 32-bit integers.");

                                if (min >= max)
                                    throw new InvalidOperationException("Illegal function call: SRND requires Min to be less than Max.");

                                _data.Push(new IntValue(_random.Next((int)min, (int)max)));
                            }
                            break;
                        case "SQR":
                            {
                                if (_data.Count > 0)
                                {
                                    var x = _data.Pop();
                                    //TODO: Type checking
                                    var result = Math.Sqrt((double)x.GetValueAsType<FloatValue>());
                                    _data.Push(new FloatValue(result));
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }

                            break;
                        case "TAB":
                            {
                                if (_data.Count > 0)
                                {
                                    var x = _data.Pop();
                                    //TODO: Type checking
                                    var count = (int)x.GetValueAsType<IntValue>();
                                    // BASIC TAB uses one-based absolute columns.
                                    var targetColumn = Math.Max(0, count - 1);

                                    if (targetColumn < _terminal.OutputColumn)
                                        _terminal.WriteLine("");
                                    
                                    var result = new string(' ', targetColumn - _terminal.OutputColumn);
                                    _data.Push(new StringValue(result));
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }

                            break;
                        case "#WRITE":
                            {
                                if (_data.Count > 0)
                                {
                                    var value = _data.Pop();
                                    var text = value.ToString();
                                    
                                    if (value is IntValue or FloatValue)
                                        text = (text.StartsWith("-", StringComparison.Ordinal) ? "" : " ") + text + " ";
                                    
                                    _terminal.Write(text);
                                }
                                else
                                {
                                    Fail("The stack is empty");
                                }
                            }
                            break;
                        default:
                            //todo :error handling.
                            throw new NotImplementedException($"Unsupported BASIC function: {p.Name}");
                    }
                    break;
                default:
                    //todo: error handling or remove this.
                    throw new NotImplementedException("The operation has either not been implemented or there's another bug");
            }
        }

        if (ResetHardRequested.HasValue || _silentBreak)
            return;

        // A break inside the final blocking instruction must also leave a continuation.
        if (UserBreak && !CanContinue && !_terminal.QuitFlag)
            Pause(instructions, instructions.Count);

        _inputValues = inputValues;
        if (!EndMessageDisplayed && !_empty && !_terminal.QuitFlag)
        {
            if (UserBreak)
            {
                UserBreak = false;
                End(_runtime ? "User break." : "User interrupt.");
            }
            else if (CanContinue)
            {
                End("Stopped.");
            }
            else if (_runtime)
            {
                End("Program has run through.", showReady: false);
            }
            else
            {
                End("");
            }
        }

        if (!_empty)
            return;

        _terminal.WriteLine(true, "Ready.");
    }

    private void Pause(List<AblEvalValue> instructions, int nextInstruction)
    {
        if (!_runtime)
            return;

        CanContinue = true;
        _instructions = new(instructions);
        _instructions.NextInstruction = nextInstruction;
        
        if (_inputStart >= 0)
        {
            _instructions = _parseResult.EvalValues;
            _instructions.NextInstruction = _inputStart;
            _calls.Clear();
            _data.Clear();

            for (var i = _inputStack!.Length - 1; i >= 0; i--)
                _data.Push(_inputStack[i]);
            
            _inputValues.Clear();
        }
    }

    private sealed record LoopFrame
    {
        public string Symbol { get; }
        public double Limit { get; }
        public double Step { get; }
        public int Start { get; }

        public int LineNumber { get; }

        public LoopFrame(string symbol, double limit, double step, int start, int lineNumber)
        {
            Symbol = symbol;
            Limit = limit;
            Step = step;
            Start = start;
            LineNumber = lineNumber;
        }
    }

    // Only an initially empty loop needs a forward NEXT to skip its body.
    // Other loops are paired dynamically: classic BASIC permits shared NEXTs.
    private int FindNext(int startIndex)
    {
        var pending = new Stack<string>();
        pending.Push(((AblFor)_parseResult.EvalValues[startIndex]).Symbol);

        for (var i = startIndex + 1; i < _parseResult.EvalValues.Count; i++)
        {
            if (_parseResult.EvalValues[i] is AblFor start)
                pending.Push(start.Symbol);

            else if (_parseResult.EvalValues[i] is AblNext end)
            {
                if (end.Symbol.Length > 0)
                {
                    if (!pending.Contains(end.Symbol))
                        continue;

                    while (pending.Peek() != end.Symbol)
                        pending.Pop();
                }

                pending.Pop();
                
                if (pending.Count == 0)
                    return i;
            }
        }

        throw new InvalidOperationException("FOR without NEXT.");
    }

    private static int StringPosition(ValueBase value, int minimum)
    {
        var number = Number(value);

        if (!number.IsInt(minimum, int.MaxValue))
            throw new InvalidOperationException("Illegal function call: string position or length is out of range.");

        return (int)number;
    }

    private void LoadImage(int number, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !fileName.EndsWith(".pic", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("ILOAD requires a valid .pic file name.");

        var programFile = GetProgramFile?.Invoke()
            ?? throw new InvalidOperationException("Save or load a program before using ILOAD.");
        try
        {
            var directory = Paths.GetProgramDataPath(programFile, create: false);
            AblPaint.Components.PicImage image;
            using (var file = File.OpenRead(Path.Combine(directory.FullName, fileName)))
                image = AblPaint.Components.PicFile.Read(file);
            _state.Images[number] = image;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new InvalidOperationException("ILOAD failed: " + ex.Message, ex);
        }
    }

    private void BinaryLoad(string fileName, int? start)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || fileName.EndsWith(".", StringComparison.Ordinal) || fileName.EndsWith(" ", StringComparison.Ordinal))
            throw new InvalidOperationException("BLOAD requires a valid file name.");

        var programFile = GetProgramFile?.Invoke() ?? throw new InvalidOperationException("Save or load a program before using BLOAD.");
        try
        {
            var directory = Paths.GetProgramDataPath(programFile);
            using var file = File.OpenRead(Path.Combine(directory.FullName, fileName + ".bin"));

            if (file.Length < 2)
                throw new InvalidOperationException("BLOAD requires a binary file with a two-byte address header.");

            var low = file.ReadByte();
            var high = file.ReadByte();
            var address = start ?? (low | (high << 8));
            var length = file.Length - 2;
            
            if (length > _state.Memory.Length - address)
                throw new InvalidOperationException("BLOAD data does not fit in memory at the start address.");

            // Read everything before changing memory, including when disk reads fail.
            var bytes = new byte[(int)length];
            var read = 0;
            
            while (read < bytes.Length)
            {
                var count = file.Read(bytes, read, bytes.Length - read);

                if (count == 0)
                    throw new IOException("Unexpected end of binary file.");
                
                read += count;
            }

            Array.Copy(bytes, 0, _state.Memory, address, bytes.Length);
            
            if (_terminal is TerminalAdapter adapter)
            {
                for (var i = 0; i < bytes.Length; i++)
                    adapter.UpdateFontMemory(address + i, bytes[i]);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new InvalidOperationException("BLOAD failed: " + ex.Message, ex);
        }
    }

    private static int MemoryAddress(ValueBase value)
    {
        var address = Number(value);

        address.IsInt(0, ushort.MaxValue).ElseThrowInvalidOperationException("The memory address must be a whole number from 0 to 65535.");

        return (int)address;
    }

    private static int CommandInteger(ValueBase value, string command, string argument, int min = int.MinValue, int max = int.MaxValue)
    {
        var number = Number(value);

        if (!number.IsInt(min, max))
            throw new InvalidOperationException($"{command} requires {argument} to be a whole number from {min} to {max}.");

        return (int)number;
    }

    private string? WaitForKey(bool numeric)
    {
        while (!UserBreak && !_terminal!.QuitFlag)
        {
            _terminal.PumpEvents();
            if (UserBreak || _terminal.QuitFlag)
                return null;
            var key = _terminal.ReadKey();
            if (UserBreak || _terminal.QuitFlag)
                return null;
            if (key.Length == 0)
            {
                Thread.Sleep(2);
                continue;
            }
            if (!numeric || (key.Length == 1 && key[0] >= '0' && key[0] <= '9'))
                return key;
            _terminal.WriteLine("?Redo from start");
        }
        return null;
    }

    private static int IntegerDivisionOperand(ValueBase value)
    {
        var number = Math.Truncate(Number(value));

        if (number.NanOrInfinity() || number < int.MinValue || number > int.MaxValue)
            throw new OverflowException("Integer division requires operands in the 32-bit integer range.");
        
        return (int)number;
    }

    private static DateTime ParseCalendarDate(string text, DateTime today, string function)
    {
        const string dateFormat = "yyyy-MM-dd";
        const string timeFormat = "HH:mm:ss";
        const string dateTimeFormat = $"{dateFormat} {timeFormat}";

        if (!DateTime.TryParseExact(text, [dateTimeFormat, dateFormat, timeFormat], CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var date))
            throw new InvalidOperationException($"Illegal function call: {function} requires {dateTimeFormat}, {dateFormat} or {timeFormat}.");

        return text.Length == 8 ? today.Add(date.TimeOfDay) : date;
    }

    private static double Number(ValueBase value)
    {
        if (value is StringValue || !value.CanGetAsType<FloatValue>())
            throw new InvalidOperationException("Type mismatch: expected a number.");

        return (double)value.GetValueAsType<FloatValue>();
    }

    private void RestoreScreenResolution()
    {
        if (_terminal == null || _programStartResolution is not { } resolution)
            return;

        _programStartResolution = null;

        if (_terminal.ScreenResolution != resolution)
            _terminal.SetScreenResolution(resolution, preserveContents: true);
    }

    private void End(string message, bool showReady = true)
    {
        (_terminal as TerminalAdapter)?.EndPagedOutput();
        EndMessageDisplayed = true;

        if (_runtime)
            _terminal?.SetCursorVisible(true);
        
        RestoreScreenResolution();

        if (_terminal == null)
            return;

        if (!message.IsEmpty())
            _terminal.WriteLine(true, string.IsNullOrWhiteSpace(message) ? TheProgramHasEnded : message);

        if (showReady)
            _terminal.WriteLine(true, "Ready.");
    }
}
