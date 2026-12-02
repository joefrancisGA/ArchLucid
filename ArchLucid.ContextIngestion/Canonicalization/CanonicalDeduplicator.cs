using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

namespace ArchLucid.ContextIngestion.Canonicalization;

public class CanonicalDeduplicator : ICanonicalDeduplicator
{
    private static readonly StringComparer FieldComparer = StringComparer.OrdinalIgnoreCase;

    private static readonly IEqualityComparer<DedupeKey> KeyComparer = EqualityComparer<DedupeKey>.Create(
        static (a, b) => FieldComparer.Equals(a.ObjectType, b.ObjectType)
                         && FieldComparer.Equals(a.Name, b.Name)
                         && FieldComparer.Equals(a.Fingerprint, b.Fingerprint)
                         && FieldComparer.Equals(a.Scope, b.Scope),
        static key =>
        {
            HashCode hash = new();
            hash.Add(key.ObjectType, FieldComparer);
            hash.Add(key.Name, FieldComparer);
            hash.Add(key.Fingerprint, FieldComparer);
            hash.Add(key.Scope, FieldComparer);
            return hash.ToHashCode();
        });

    private readonly record struct DedupeKey(string ObjectType, string Name, string Fingerprint, string Scope);

    public IReadOnlyList<CanonicalObject> Deduplicate(
        IEnumerable<CanonicalObject> items)
    {
        return items
            .GroupBy(
                static x => new DedupeKey(x.ObjectType, x.Name, GetDedupeFingerprint(x), GetDedupeScopeSuffix(x)),
                KeyComparer)
            .Select(g => g.First())
            .ToList();
    }

    private static string GetDedupeScopeSuffix(CanonicalObject item)
    {
        if (string.Equals(item.SourceType, "PolicyReference", StringComparison.OrdinalIgnoreCase))
            return string.Empty;

        return item.SourceId ?? string.Empty;
    }

    /// <summary>
    ///     Stable identity for deduplication. Precedence: <c>text</c> → <c>reference</c> →
    ///     <c>terraformType</c> → <c>resourceType</c> → <c>k8s.kind</c> → empty.
    /// </summary>
    internal static string GetDedupeFingerprint(CanonicalObject item)
    {
        if (item.Properties.TryGetValue("text", out string? text) && !string.IsNullOrEmpty(text))
            return text;

        if (item.Properties.TryGetValue("reference", out string? reference) && !string.IsNullOrEmpty(reference))
            return reference;

        if (item.Properties.TryGetValue("terraformType", out string? terraformType) &&
            !string.IsNullOrEmpty(terraformType))
        {
            if (item.Properties.TryGetValue("terraformOccurrence", out string? occurrence) &&
                !string.IsNullOrWhiteSpace(occurrence))
                return $"{terraformType}|occurrence:{occurrence.Trim().ToLowerInvariant()}";

            return terraformType;
        }

        if (item.Properties.TryGetValue("resourceType", out string? resourceType) &&
            !string.IsNullOrEmpty(resourceType))
        {
            if (item.Properties.TryGetValue("bicepOccurrence", out string? occurrence) &&
                !string.IsNullOrWhiteSpace(occurrence))
                return $"{InfrastructureDeclarationResourceIdentity.BuildResourceTypeFingerprint(item.Properties)}|occurrence:{occurrence.Trim().ToLowerInvariant()}";

            return InfrastructureDeclarationResourceIdentity.BuildResourceTypeFingerprint(item.Properties);
        }

        if (item.Properties.TryGetValue("k8s.kind", out string? k8sKind) &&
            !string.IsNullOrEmpty(k8sKind))
        {
            if (item.Properties.TryGetValue("k8sOccurrence", out string? occurrence) &&
                !string.IsNullOrWhiteSpace(occurrence))
                return $"{k8sKind}|occurrence:{occurrence.Trim().ToLowerInvariant()}";

            return k8sKind;
        }

        return string.Empty;
    }
}
