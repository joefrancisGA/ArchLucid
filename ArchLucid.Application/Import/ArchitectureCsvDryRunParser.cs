using Microsoft.VisualBasic.FileIO;

namespace ArchLucid.Application.Import;

/// <summary>
///     CSV parsing for architecture import dry-runs. Quoted fields are supported within one physical line.
/// </summary>
internal static class ArchitectureCsvDryRunParser
{
    internal const string ComponentNameHeader = "ComponentName";
    internal const string TypeHeader = "Type";
    internal const string DescriptionHeader = "Description";

    internal static bool TryParseRows(string text, out List<ArchitectureCsvComponentRow> rows, out string? error)
    {
        rows = [];
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "CSV is empty.";

            return false;
        }

        string normalized = text.TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        string[] lines = normalized.Split('\n', StringSplitOptions.TrimEntries);
        int headerLineIndex = Array.FindIndex(lines, line => line.Length > 0);
        int lastDataLineIndex = Array.FindLastIndex(lines, line => line.Length > 0);

        if (headerLineIndex < 0 || headerLineIndex == lastDataLineIndex)
        {
            error = "CSV must include a header row and at least one data row.";

            return false;
        }

        if (!TrySplitCsvLine(lines[headerLineIndex], out string[] headerCells))
        {
            error = InvalidQuotedRow(headerLineIndex);
            return false;
        }


        int nameIdx = IndexOfHeader(headerCells, ComponentNameHeader);
        int typeIdx = IndexOfHeader(headerCells, TypeHeader);
        int descIdx = IndexOfHeader(headerCells, DescriptionHeader);

        if (nameIdx < 0 || typeIdx < 0 || descIdx < 0)
        {
            error =
                $"CSV must include columns {ComponentNameHeader}, {TypeHeader}, and {DescriptionHeader} (case-insensitive).";

            return false;
        }

        for (int i = headerLineIndex + 1; i <= lastDataLineIndex; i++)
        {
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (!TrySplitCsvLine(line, out string[] cells))
            {
                error = InvalidQuotedRow(i);
                return false;
            }


            string name = CellAt(cells, nameIdx);
            string type = CellAt(cells, typeIdx);
            string desc = CellAt(cells, descIdx);

            if (name.Length == 0 && type.Length == 0 && desc.Length == 0)
                continue;

            if (name.Length == 0)
            {
                error = $"Row {i + 1}: {ComponentNameHeader} is required.";

                return false;
            }

            rows.Add(new ArchitectureCsvComponentRow(name, type, desc));
            continue;

            static string CellAt(string[] row, int idx) =>
                idx < row.Length ? row[idx].Trim() : string.Empty;
        }

        if (rows.Count != 0)
            return true;

        error = "CSV contained no data rows.";

        return false;
    }

    private static int IndexOfHeader(string[] headerCells, string expected)
    {
        for (int i = 0; i < headerCells.Length; i++)
        {
            string trimmed = headerCells[i].Trim();

            if (trimmed.Equals(expected, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    private static string InvalidQuotedRow(int lineIndex) =>
        $"Row {lineIndex + 1}: Invalid CSV quoting. Quoted fields must stay on one line.";

    private static bool TrySplitCsvLine(string line, out string[] cells)
    {
        if (!line.Contains('"', StringComparison.Ordinal))
        {
            cells = line.Split(',', StringSplitOptions.None);
            return true;
        }

        using StringReader reader = new(line);
        using TextFieldParser parser = new(reader)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true,
        };
        parser.SetDelimiters(",");

        try
        {
            cells = parser.ReadFields() ?? [];
            return true;
        }
        catch (MalformedLineException)
        {
            cells = [];
            return false;
        }
    }
}
