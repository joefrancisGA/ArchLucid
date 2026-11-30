using System.Diagnostics.CodeAnalysis;

namespace ArchLucid.Cli.Stack;

internal static class StackOptionValueReader
{
    internal static bool TryRead(
        string[] args,
        ref int index,
        [NotNullWhen(true)] out string? value,
        out string? error)
    {
        value = null;
        error = null;
        if (index + 1 >= args.Length
            || args[index + 1].StartsWith("--", StringComparison.Ordinal)
            || args[index + 1] is "-h" or "/?")
        {
            error = $"Missing value after {args[index]}.";
            return false;
        }

        string candidate = args[index + 1];
        if (string.IsNullOrWhiteSpace(candidate))
        {
            error = $"Empty value after {args[index]}.";
            return false;
        }

        index++;
        value = candidate;
        return true;
    }
}
