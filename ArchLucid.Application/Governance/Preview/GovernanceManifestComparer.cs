using System.Text.Json;

using ArchLucid.Contracts.Governance.Preview;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.Preview;

/// <summary>
///     Compares governance-relevant fields from <see cref = "ManifestGovernance"/> (or objects that expose it).
///     Unchanged keys are omitted from the result for a compact preview.
/// </summary>
public static class GovernanceManifestComparer
{
    /// <summary>
    ///     Compares governance snapshots. Accepts <see cref = "ManifestGovernance"/>,
    ///     <see cref = "GoldenManifest"/> (uses <c>.Governance</c>), or <see langword="null"/>.
    /// </summary>
    /// <exception cref = "ArgumentException">
    ///     Thrown when either argument is a type other than <see cref = "ManifestGovernance"/>,
    ///     <see cref = "GoldenManifest"/>, or <see langword="null"/>.
    /// </exception>
    public static List<GovernanceDiffItem> Compare(object? currentGovernance, object? previewGovernance)
    {
        ManifestGovernance? current = ToManifestGovernance(currentGovernance);
        ManifestGovernance? preview = ToManifestGovernance(previewGovernance);
        List<GovernanceDiffItem> items = [];

        AddListDiff(items, nameof(ManifestGovernance.ComplianceTags), current?.ComplianceTags, preview?.ComplianceTags);
        AddTextDiff(items, nameof(ManifestGovernance.CostClassification), current?.CostClassification, preview?.CostClassification);
        AddListDiff(items, nameof(ManifestGovernance.PolicyConstraints), current?.PolicyConstraints, preview?.PolicyConstraints);
        AddListDiff(items, nameof(ManifestGovernance.RequiredControls), current?.RequiredControls, preview?.RequiredControls);
        AddTextDiff(items, nameof(ManifestGovernance.RiskClassification), current?.RiskClassification, preview?.RiskClassification);

        return items;
    }

    private static ManifestGovernance? ToManifestGovernance(object? o)
    {
        return o switch
        {
            null => null,
            ManifestGovernance mg => mg,
            GoldenManifest gm => gm.Governance,
            _ => throw new ArgumentException(
                $"Unsupported governance type '{o.GetType().FullName}'. " + $"Pass a {nameof(ManifestGovernance)}, a {nameof(GoldenManifest)}, or null.",
                nameof(o))
        };
    }

    private static void AddListDiff(
        List<GovernanceDiffItem> items, string key, IReadOnlyList<string>? current, IReadOnlyList<string>? preview)
    {
        List<string> currentItems = NormalizeList(current);
        List<string> previewItems = NormalizeList(preview);

        if (currentItems.SequenceEqual(previewItems, StringComparer.Ordinal))
            return;

        // Keep the existing display when separators cannot be mistaken for entry content.
        bool quoteEntries = currentItems.Any(static value => value.Contains(','))
            || previewItems.Any(static value => value.Contains(','));

        AddChange(items, key, FormatList(currentItems, quoteEntries), FormatList(previewItems, quoteEntries));
    }

    private static List<string> NormalizeList(IReadOnlyList<string>? values) =>
        values is null
            ? []
            : values.Where(static value => !string.IsNullOrWhiteSpace(value))
                .Select(static value => value.Trim())
                .OrderBy(static value => value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static value => value, StringComparer.Ordinal)
                .ToList();

    private static string? FormatList(List<string> values, bool quoteEntries)
    {
        if (values.Count == 0)
            return null;

        return quoteEntries ? JsonSerializer.Serialize(values) : string.Join(", ", values);
    }

    private static void AddTextDiff(List<GovernanceDiffItem> items, string key, string? current, string? preview)
    {
        current = string.IsNullOrWhiteSpace(current) ? null : current.Trim();
        preview = string.IsNullOrWhiteSpace(preview) ? null : preview.Trim();

        if (!string.Equals(current, preview, StringComparison.Ordinal))
            AddChange(items, key, current, preview);
    }

    private static void AddChange(List<GovernanceDiffItem> items, string key, string? current, string? preview) =>
        items.Add(new GovernanceDiffItem
        {
            Key = key,
            ChangeType = current is null ? GovernanceDiffChangeType.Added
                : preview is null ? GovernanceDiffChangeType.Removed
                : GovernanceDiffChangeType.Changed,
            CurrentValue = current,
            PreviewValue = preview,
        });
}
