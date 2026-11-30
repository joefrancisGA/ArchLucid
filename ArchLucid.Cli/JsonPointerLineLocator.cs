using System.Globalization;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ArchLucid.Cli;

/// <summary>Resolves a schema instance pointer to a source line and column when JSON line tracking is available.</summary>
internal static class JsonPointerLineLocator
{
    internal static bool TryGetNewtonsoftSourceLine(JToken root, string instancePointer, out int lineNumber,
        out int column)
    {
        lineNumber = 0;
        column = 0;

        JToken? node = root;
        if (!string.IsNullOrWhiteSpace(instancePointer) && instancePointer != "#" && instancePointer != "(root)")
        {
            string pointer = instancePointer.StartsWith('#') ? instancePointer[1..] : instancePointer;
            if (pointer.StartsWith('/'))
                pointer = pointer[1..];

            foreach (string escaped in pointer.Split('/'))
            {
                string segment = UnescapeSegment(escaped);
                if (node is JObject obj)
                {
                    node = obj[segment];
                }
                else if (node is JArray array
                         && int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out int index)
                         && index < array.Count
                         && (segment.Length == 1 || segment[0] != '0'))
                {
                    node = array[index];
                }
                else
                {
                    return false;
                }
            }
        }

        if (node is not IJsonLineInfo lineInfo || !lineInfo.HasLineInfo())
            return false;

        lineNumber = lineInfo.LineNumber;
        column = lineInfo.LinePosition;
        return true;
    }

    private static string UnescapeSegment(string escaped)
    {
        return escaped.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
    }
}
