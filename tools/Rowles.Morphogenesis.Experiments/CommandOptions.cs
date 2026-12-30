using System.Globalization;

namespace Rowles.Morphogenesis.Experiments.Tool;

/// <summary>Splits command arguments into positional values, options with a value, and flags.</summary>
internal sealed class CommandOptions
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private readonly HashSet<string> _flags = new(StringComparer.Ordinal);

    internal CommandOptions(ReadOnlySpan<string> args, int positionalCount, string[] valueOptions, params string[] flags)
    {
        if (args.Length < positionalCount || args[..positionalCount].ContainsAnyPrefix("--"))
        {
            throw new ArgumentException($"Expected {positionalCount} file name(s) before the options.");
        }

        Positional = args[..positionalCount].ToArray();
        for (int index = positionalCount; index < args.Length; index++)
        {
            string name = args[index];
            bool added = flags.Contains(name)
                ? _flags.Add(name)
                : valueOptions.Contains(name) && index + 1 < args.Length
                    ? _values.TryAdd(name, args[++index])
                    : throw new ArgumentException($"Unknown or incomplete option '{name}'.");
            if (!added)
            {
                throw new ArgumentException($"Option '{name}' was given more than once.");
            }
        }
    }

    internal string[] Positional { get; }

    internal bool HasFlag(string name) => _flags.Contains(name);

    internal string? Get(string name) => _values.GetValueOrDefault(name);

    internal string? GetPath(string name) => Get(name) is { } path ? Path.GetFullPath(path) : null;

    internal int? GetCount(string name, int maximum = int.MaxValue)
    {
        if (Get(name) is not { } text)
        {
            return null;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < 1 || value > maximum)
        {
            throw new ArgumentException(maximum == int.MaxValue
                ? $"{name} requires a positive whole number."
                : $"{name} requires a number from 1 to {maximum}.");
        }

        return value;
    }
}

file static class ArgumentSpanExtensions
{
    internal static bool ContainsAnyPrefix(this ReadOnlySpan<string> args, string prefix)
    {
        foreach (string argument in args)
        {
            if (argument.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
