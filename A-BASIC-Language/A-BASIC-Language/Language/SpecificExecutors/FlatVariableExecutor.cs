using System;
using System.Collections.Generic;
using System.Reflection;
using ABLExpansion;
using A_BASIC_Language.Language.ValueTypes;

namespace A_BASIC_Language.Language.SpecificExecutors;

public class FlatVariableExecutor : VariableExecutor
{
    private readonly Dictionary<string, ValueBase> _variables;
    private readonly Dictionary<string, IExpansionInterface> _objects;

    public FlatVariableExecutor(Stack<ValueBase> data, Action<string> end, Dictionary<string, ValueBase> variables,
        Dictionary<string, IExpansionInterface>? objects = null) : base(data, end)
    {
        _variables = variables;
        _objects = objects ?? new Dictionary<string, IExpansionInterface>(StringComparer.OrdinalIgnoreCase);
    }

    public void Create(AblVariable v)
    {
        if (v.Symbol.Contains("@."))
        {
            var (instance, property) = ResolveProperty(v.Symbol, false);
            try
            {
                var result = property.GetValue(instance);
                Data.Push(result switch
                {
                    double number => new FloatValue(number),
                    int number => new IntValue(number),
                    string text => new StringValue(text),
                    _ => throw new InvalidOperationException($"Property '{v.Symbol}' returned null.")
                });
            }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException($"Property '{v.Symbol}' failed: {ex.InnerException?.Message ?? ex.Message}", ex);
            }
            return;
        }
        if (_variables.TryGetValue(v.Symbol, out var value))
        {
            value ??= ValueBase.GetDefaultValueFor(v.Symbol);
            Data.Push(value);
        }
        else
        {
            // Variable is probably not declared, get the default value for the variable.
            Data.Push(ValueBase.GetDefaultValueFor(v.Symbol));
        }
    }

    public void Write(AblAssignment a)
    {
        if (Data.Count > 0)
        {
            var value = Data.Pop();
            var symbol = a.Symbol;

            value = value.ForVariable(symbol);

            if (symbol.Contains("@."))
            {
                var (instance, property) = ResolveProperty(symbol, true);
                object result = property.PropertyType == typeof(string) ? ((StringValue)value).Value
                    : property.PropertyType == typeof(int) ? (object)((IntValue)value).Value
                    : ((FloatValue)value).Value;
                try { property.SetValue(instance, result); }
                catch (TargetInvocationException ex)
                {
                    throw new InvalidOperationException($"Property '{symbol}' failed: {ex.InnerException?.Message ?? ex.Message}", ex);
                }
            }
            else
                _variables[symbol] = value;
        }
        else
        {
            End("The stack is empty");
        }
    }

    private (object Instance, PropertyInfo Property) ResolveProperty(string symbol, bool writing)
    {
        var separator = symbol.IndexOf("@.", StringComparison.Ordinal);
        var objectName = symbol.Substring(0, separator + 1);
        if (!_objects.TryGetValue(objectName, out var instance))
            throw new InvalidOperationException($"Object variable '{objectName}' has no object. Use GETOBJECT first.");
        var name = symbol.Substring(separator + 2).TrimEnd('$', '%');
        PropertyInfo? property;
        try
        {
            property = instance.GetType().GetProperty(name,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        }
        catch (AmbiguousMatchException ex)
        {
            throw new InvalidOperationException($"Property '{symbol}' is ambiguous.", ex);
        }
        if (property == null || property.GetIndexParameters().Length != 0)
            throw new InvalidOperationException($"Property '{symbol}' was not found or is indexed.");
        var expected = symbol.EndsWith("$") ? typeof(string) : symbol.EndsWith("%") ? typeof(int) : typeof(double);
        if (property.PropertyType != expected)
            throw new InvalidOperationException($"Type mismatch for property '{symbol}': postfix must match double, int or string.");
        if ((writing ? property.GetSetMethod() : property.GetGetMethod()) == null)
            throw new InvalidOperationException($"Property '{symbol}' has no public {(writing ? "setter" : "getter")}.");
        return (instance, property);
    }
}
